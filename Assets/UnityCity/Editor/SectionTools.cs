using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace UnityCity.Roads
{
    public static class SectionTools
    {
        public const string Scene="Assets/UnityCity/StageC3/StageE3.unity";
        public static void Convert(RoadSectionLayoutGroup section)
        {
            if(section.custom) return;
            var bands=section.Bands();
            if(bands.Any(b=>b.transform.parent!=section.transform))
                throw new ArgumentException("3帯を断面の直下に移してください");
            const string label="Convert road section";
            Undo.RegisterCompleteObjectUndo(section,label);
            section.custom=true;
            section.totalWidth=0;
            foreach(var b in bands)
            {
                if(b.TryGetComponent<BlockLayoutElement>(out _)) continue;
                var e=Undo.AddComponent<BlockLayoutElement>(b.gameObject);
                Undo.RecordObject(e,label);
                e.preferred=b.width>0?b.width:1.5f;
                e.ignoreLayout=b.width==0;
                if(b.band==RoadBand.Lane)
                {
                    e.mode=ElementSize.Flexible;
                    e.min=Mathf.Min(1,b.width);
                }
            }
            EditorUtility.SetDirty(section);
        }

        public static RoadBandGenerator Add(RoadSectionLayoutGroup section,RoadBand kind,float width)
        {
            var go=new GameObject(kind.ToString());
            go.transform.SetParent(section.transform,false);
            var band=go.AddComponent<RoadBandGenerator>();
            band.band=kind;band.width=width;
            var e=go.AddComponent<BlockLayoutElement>();
            e.preferred=width;
            if(kind==RoadBand.Lane) { e.mode=ElementSize.Flexible;e.min=1; }
            var right=section.Bands().FirstOrDefault(b=>b.band==RoadBand.Right);
            if(kind==RoadBand.Left) go.transform.SetAsFirstSibling();
            else if(right && kind!=RoadBand.Right) go.transform.SetSiblingIndex(right.transform.GetSiblingIndex());
            Undo.RegisterCreatedObjectUndo(go,"Add road band");
            return band;
        }

        public static void Draw(RoadSectionLayoutGroup section)
        {
            if(!section.custom)
            {
                if(GUILayout.Button("自由断面に変換")) Convert(section);
                return;
            }
            EditorGUILayout.HelpBox("直下の帯を左から順に配置。Total Width が0なら希望幅の合計。幅は各帯の Block Layout Element で指定します。",MessageType.Info);
            using(new EditorGUILayout.HorizontalScope())
            {
                if(GUILayout.Button("＋ 車道")) Add(section,RoadBand.Lane,3);
                if(GUILayout.Button("＋ 中央分離帯")) Add(section,RoadBand.Median,1);
                if(GUILayout.Button("＋ 植栽帯")) Add(section,RoadBand.Planting,1);
            }
            using(new EditorGUILayout.HorizontalScope())
            {
                if(GUILayout.Button("＋ 自転車道")) Add(section,RoadBand.Cycle,1.5f);
                if(GUILayout.Button("＋ 側溝")) Add(section,RoadBand.Gutter,.4f);
                if(GUILayout.Button("＋ 任意の帯")) Add(section,RoadBand.Custom,1);
            }
            try
            {
                var slots=section.Resolve(new RoadStyle());
                float total=slots.Sum(s=>s.Width);
                EditorGUILayout.LabelField($"解決後の合計幅  {total:0.###} m");
                var strip=EditorGUILayout.GetControlRect(false,32);
                var origin=strip.xMin-slots[0].left*strip.width/total;
                EditorGUI.DrawRect(strip,Color.black);
                foreach(var slot in slots)
                {
                    float x=origin+slot.left*strip.width/total;
                    var area=new Rect(x,strip.y,slot.Width*strip.width/total,strip.height);
                    var fill=area;fill.width=Mathf.Max(0,fill.width-1);
                    EditorGUI.DrawRect(fill,RoadPlanner.BandColor(slot.source));
                    if(GUI.Button(area,new GUIContent("",$"{slot.source.name}  {slot.Width:0.###} m"),GUIStyle.none))
                        Selection.activeGameObject=slot.source.gameObject;
                }
                EditorGUI.DrawRect(new Rect(origin-1,strip.y,2,strip.height),Color.white);
                EditorGUILayout.LabelField("白線は路線の中心。色の帯をクリックして編集");
                foreach(var slot in slots.Take(32))
                    EditorGUILayout.LabelField(slot.source.name,$"{slot.Width:0.###} m   中心 {slot.Center:0.###} m");
                if(slots.Length>32) EditorGUILayout.LabelField($"ほか {slots.Length-32} 帯");
            }
            catch(ArgumentException ex){EditorGUILayout.HelpBox(ex.Message,MessageType.Error);}
        }

        public static void Sample()
        {
            if(!Application.isBatchMode || System.IO.File.Exists(Scene)) throw new InvalidOperationException(Scene);
            var scene=EditorSceneManager.OpenScene(RoadHierarchy.Sample);
            var net=UnityEngine.Object.FindFirstObjectByType<RoadNetwork>();
            var section=net.GetComponentsInChildren<RoadSectionLayoutGroup>().Single(s=>s.routeId==net.plan.roads[0].id);
            Convert(section);
            section.totalWidth=12;
            var lane=section.Bands()[1].GetComponent<BlockLayoutElement>();
            lane.preferred=3;lane.min=2;
            Add(section,RoadBand.Planting,.8f).transform.SetSiblingIndex(1);
            Add(section,RoadBand.Median,1);
            Add(section,RoadBand.Lane,3).GetComponent<BlockLayoutElement>().min=2;
            RoadBuilder.Apply(net,net.plan);
            if(!EditorSceneManager.SaveScene(scene,Scene)) throw new InvalidOperationException(Scene);
        }
    }
}
