using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityCity
{
    public static class InteriorRules
    {
        const float Epsilon = .001f;
        public struct Box
        {
            public Vector3 bottom, size;
            public Quaternion rotation;
            public Vector3 Center => bottom + Vector3.up * (size.y / 2);
            public Vector3 Right => rotation * Vector3.right;
            public Vector3 Forward => rotation * Vector3.forward;
            public float Radius(Vector3 axis) => (Mathf.Abs(Vector3.Dot(axis, Right)) * size.x +
                Mathf.Abs(Vector3.Dot(axis, Forward)) * size.z) / 2;

            public bool Contains(Box child)
            {
                var d = child.Center - Center;
                return Mathf.Abs(Vector3.Dot(d, Right)) + child.Radius(Right) <= size.x / 2 + Epsilon &&
                       Mathf.Abs(Vector3.Dot(d, Forward)) + child.Radius(Forward) <= size.z / 2 + Epsilon;
            }

            public bool Intersects(Box other)
            {
                var d = other.Center - Center;
                if (Mathf.Abs(d.y) >= (size.y + other.size.y) / 2 - Epsilon) return false;
                foreach (var axis in new[] { Right, Forward, other.Right, other.Forward })
                    if (Mathf.Abs(Vector3.Dot(d, axis)) >= Radius(axis) + other.Radius(axis) - Epsilon)
                        return false;
                return true;
            }
        }

        public static Box Resolve(InteriorRoom room, List<Placement> rows, Placement p,BlockDesign? proposed=null)
        {
            proposed??=room.GetComponent<CityBlock>()?.design;
            var box = new Box { bottom = p.position, rotation = p.Rotation, size = room.catalog.ItemFor(p.assetId).size };
            var seen = new HashSet<string> { p.placementId };
            while (!string.IsNullOrEmpty(p.parentId))
            {
                if (!seen.Add(p.parentId)) throw new ArgumentException("親が循環しています");
                int i = rows.FindIndex(x => x.placementId == p.parentId);
                if (i < 0) throw new ArgumentException("親がありません " + p.parentId);
                p = rows[i];
                box.bottom = p.position + Vector3.up * room.catalog.ItemFor(p.assetId).size.y + p.Rotation * box.bottom;
                box.rotation = p.Rotation * box.rotation;
            }
            if(p.surfaceId!=null && p.surfaceId.StartsWith("Floor") &&
               int.TryParse(p.surfaceId.Substring(5),out int story) && story>=1 && story<=12)
                box.bottom+=Vector3.up*(proposed?.Base(story-1)??3*(story-1));
            return box;
        }

        public static string Validate(InteriorRoom room, List<Placement> rows, HousePlan? proposal=null,BlockDesign? block=null)
        {
            var errors = new List<string>();
            if (room.layout.buildingId != room.buildingId || string.IsNullOrEmpty(room.buildingId))
                errors.Add("建物IDが一致しません");
            if (room.transform.lossyScale != Vector3.one) errors.Add("建物のScaleを1にしてください");
            if (!proposal.HasValue && room.TryGetComponent<PlotHouse>(out var house)) proposal=house.plan;
            var shell = new Box { size = proposal?.Clear ?? room.clearSize, rotation = Quaternion.identity };
            if (!block.HasValue && room.TryGetComponent<CityBlock>(out var city)) block=city.design;
            if (block.HasValue) shell.size=new Vector3(block.Value.width-.4f,3,block.Value.depth-.4f);
            if(block.HasValue && block.Value.HasWing)
            {
                shell.bottom.z=block.Value.wingDepth/2;
                shell.size.z+=block.Value.wingDepth;
            }
            var boxes = new Dictionary<string, Box>();
            for (int i = 0; i < rows.Count; i++)
            {
                var p = rows[i];
                string prefix = $"{i + 2}行 {p.placementId} ";
                try
                {
                    if (string.IsNullOrWhiteSpace(p.placementId) || p.placementId.IndexOfAny(new[]{',','\r','\n','"'}) >= 0 ||
                        boxes.ContainsKey(p.placementId)) throw new ArgumentException("配置IDが空、不正または重複");
                    foreach (float f in new[] { p.position.x, p.position.y, p.position.z, p.yaw, p.rust, p.dirt })
                        if (float.IsNaN(f) || float.IsInfinity(f)) throw new ArgumentException("非有限数");
                    if (p.rust < 0 || p.rust > 1 || p.dirt < 0 || p.dirt > 1)
                        throw new ArgumentException("劣化値は0〜1");
                    room.catalog.Finish(p.materialId);
                    var model=room.catalog.ItemFor(p.assetId).prefab;
                    if(model && (!model.activeSelf || model.scene.IsValid() || model.GetComponentInChildren<Rigidbody>(true)))
                        throw new ArgumentException("家具は有効な Rigidbody なしの Prefab を指定してください");
                    var b = Resolve(room, rows, p,block);
                    BlockLayout.Validate(b.size);
                    if (proposal.HasValue && proposal.Value.Blocks(b)) errors.Add(prefix+"玄関の配置禁止範囲");
                    int level=block?.LevelAt(b.bottom.y+.001f)??Mathf.FloorToInt((b.bottom.y+.001f)/3);
                    int levels=block?.Levels??1;
                    var local=b;
                    local.bottom.y-=block?.Base(level)??3*level;
                    if (block.HasValue && block.Value.Forbidden(local,level)) errors.Add(prefix+"斜め壁・玄関・階段の禁止範囲");
                    if (Mathf.Abs(p.position.y) > Epsilon) errors.Add(prefix + "接地していません");
                    if (string.IsNullOrEmpty(p.parentId))
                    {
                        if (level<0 || level>=levels || p.surfaceId!="Floor"+(level+1)) errors.Add(prefix + "床ID不正");
                    }
                    else
                    {
                        var parent = rows.Find(x => x.placementId == p.parentId);
                        if (p.surfaceId != "Top" || !room.catalog.ItemFor(parent.assetId).hasTop ||
                            !Resolve(room, rows, parent,block).Contains(b)) errors.Add(prefix + "天板の支持範囲外");
                    }
                    float ceiling=(block?.Storey(level)??shell.size.y)-(level<levels-1?.2f:0);
                    if(block.HasValue) shell.size.y=block.Value.Storey(level);
                    if (!shell.Contains(local) || local.bottom.y + local.size.y > ceiling + Epsilon)
                        errors.Add(prefix + "壁・天井と干渉");
                    foreach (var pair in boxes)
                        if (b.Intersects(pair.Value)) errors.Add(prefix + "重なり " + pair.Key);
                    boxes.Add(p.placementId, b);
                }
                catch (ArgumentException e) { errors.Add(prefix + e.Message); }
            }
            return string.Join("\n", errors);
        }
    }
}
