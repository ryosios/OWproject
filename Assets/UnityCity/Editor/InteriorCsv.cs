using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace UnityCity
{
    public static class InteriorCsv
    {
        [Serializable] class Metadata
        {
            public int SchemaVersion, Revision;
            public string BuildingID;
        }
        const string Header = "placementId,assetId,parentId,surfaceId,x,y,z,yaw,materialId,rust,dirt,locked";
        static string Number(float n) => n.ToString("R", CultureInfo.InvariantCulture);
        static float Read(string s) => float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);

        public static void Export(string path, InteriorLayout layout)
        {
            var text = new StringBuilder(Header).AppendLine();
            foreach (var p in layout.rows)
                text.AppendLine(string.Join(",", p.placementId, p.assetId, p.parentId, p.surfaceId,
                    Number(p.position.x), Number(p.position.y), Number(p.position.z), Number(p.yaw),
                    p.materialId, Number(p.rust), Number(p.dirt), p.locked ? "true" : "false"));
            File.WriteAllText(path, text.ToString(), new UTF8Encoding(false));
            File.WriteAllText(Path.ChangeExtension(path, ".json"), JsonUtility.ToJson(new Metadata {
                SchemaVersion = 1, BuildingID = layout.buildingId, Revision = layout.revision }, true));
        }

        public static List<Placement> Import(string path, InteriorRoom room)
        {
            var meta = new Metadata { Revision = -1 };
            JsonUtility.FromJsonOverwrite(File.ReadAllText(Path.ChangeExtension(path, ".json")), meta);
            if (meta == null || meta.SchemaVersion != 1 || meta.BuildingID != room.buildingId ||
                meta.Revision != room.layout.revision) throw new InvalidDataException("SchemaVersion / BuildingID / Revision 不一致");
            var lines = File.ReadAllLines(path, new UTF8Encoding(false, true));
            if (lines.Length == 0 || lines[0] != Header) throw new InvalidDataException("1行 ヘッダー不一致");
            var rows = new List<Placement>();
            for (int i = 1; i < lines.Length; i++)
            {
                var c = lines[i].Split(',');
                try
                {
                    if (c.Length != 12) throw new FormatException("12列必要です");
                    var p = new Placement { placementId=c[0], assetId=c[1], parentId=c[2], surfaceId=c[3],
                        position=new Vector3(Read(c[4]),Read(c[5]),Read(c[6])), yaw=Read(c[7]),
                        materialId=c[8], rust=Read(c[9]), dirt=Read(c[10]), locked=bool.Parse(c[11]) };
                    var old = room.layout.rows.Find(x => x.placementId == p.placementId);
                    p.protectPose = old.protectPose;
                    p.protectMaterial = old.protectMaterial;
                    rows.Add(p);
                }
                catch (Exception e) { throw new InvalidDataException($"{i+1}行 {e.Message}"); }
            }
            return rows;
        }

        public static string Preview(InteriorRoom room, List<Placement> rows, bool csv, out string diff)
        {
            var errors = InteriorRules.Validate(room, rows);
            var changes = new List<string>();
            var original = room.layout.rows;
            foreach (var p in original)
            {
                int i = rows.FindIndex(x => x.placementId == p.placementId);
                bool removed = i < 0;
                var next = removed ? default : rows[i];
                bool moved = removed || !p.SamePose(next);
                bool replaced = removed || next.assetId != p.assetId;
                bool finish = removed || !p.SameFinish(next);
                if (removed) changes.Add("削除 " + p.placementId);
                else if (moved || replaced || finish || p.locked != next.locked ||
                    p.protectPose != next.protectPose || p.protectMaterial != next.protectMaterial)
                    changes.Add((moved ? "移動 " : "変更 ") + p.placementId);
                if (!csv) continue;
                bool poseConflict = moved || replaced;
                if (!poseConflict && (p.locked || p.protectPose) && !string.IsNullOrEmpty(p.parentId))
                {
                    var parent = p.parentId;
                    for (int depth=0; depth<original.Count && !string.IsNullOrEmpty(parent); depth++)
                    {
                        var before = original.Find(x => x.placementId == parent);
                        var after = rows.Find(x => x.placementId == parent);
                        if (!before.SamePose(after) || before.assetId != after.assetId) { poseConflict=true; break; }
                        parent = before.parentId;
                    }
                }
                if ((p.locked && (poseConflict || finish || !next.locked)) ||
                    (p.protectPose && poseConflict) || (p.protectMaterial && (finish || replaced)))
                    errors += $"\n{(removed ? "欠落" : (i+2)+"行")} {p.placementId} ロック競合";
            }
            foreach (var p in rows)
                if (!original.Exists(x => x.placementId == p.placementId)) changes.Add("追加 " + p.placementId);
            diff = string.Join("\n", changes);
            return errors.Trim();
        }

        public static void Commit(InteriorRoom room, List<Placement> rows, int revision, bool csv)
        {
            if (revision != room.layout.revision) throw new InvalidOperationException("版が変わりました。再読込してください");
            foreach (var other in UnityEngine.Object.FindObjectsByType<InteriorRoom>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (other != room && (other.buildingId == room.buildingId || other.layout == room.layout))
                    throw new InvalidOperationException("建物IDまたは配置データが重複しています");
            var errors = Preview(room, rows, csv, out _);
            if (errors.Length > 0) throw new InvalidDataException(errors);
            Undo.RegisterCompleteObjectUndo(room.layout, "Save Interior");
            room.layout.rows = new List<Placement>(rows);
            room.layout.revision++;
            EditorUtility.SetDirty(room.layout);
            AssetDatabase.SaveAssetIfDirty(room.layout);
        }
    }
}
