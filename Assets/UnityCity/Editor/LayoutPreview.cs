using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace UnityCity
{
    public static class LayoutPreview
    {
        public static ShellSettings Check(CityBlock b,BlockDesign plan)
        {
            plan=FloorLayoutGroup.Resolve(b,plan);
            var changes=CityBuilder.Changes(b,plan,CityBuilder.Street(b));
            ShellSettings result=null;
            foreach(var pair in changes)
            {
                var p=pair.Key==b?plan:pair.Key.design;
                var rules=ShellSettings.Capture(pair.Key,p);
                new ShellGeometry(p,pair.Value,rules).Build();
                if(pair.Key==b) result=rules;
            }
            return result;
        }

        public static void Draw(CityBlock b,BlockDesign p)
        {
            using var scope=new Handles.DrawingScope(b.transform.localToWorldMatrix);
            try
            {
                p=FloorLayoutGroup.Resolve(b,p);
                var rules=ShellSettings.Capture(b,p,false);
                Handles.color=new Color(.12f,.94f,.78f,.95f);
                foreach(var w in rules.windows)
                {
                    var f=WallFrame.All(p).First(e=>e.edge==w.face);
                    var origin=f.origin-(w.face==WallFace.Right?Vector3.right*p.Inset(w.level):Vector3.zero);
                    using var faceScope=new Handles.DrawingScope(b.transform.localToWorldMatrix*
                        Matrix4x4.TRS(origin,Quaternion.Euler(0,f.Yaw,0),Vector3.one));
                    var center=new Vector3(f.Local(w.x),p.Base(w.level)+(w.Bottom+w.Top)/2,-.14f);
                    Handles.DrawWireCube(center,new Vector3(w.width/f.Scale,w.Top-w.Bottom,.02f));
                    if(w.arch) Handles.DrawWireArc(new Vector3(center.x,p.Base(w.level)+w.Top,-.14f),
                        Vector3.forward,Vector3.right,180,w.width/2);
                }
                foreach(var bounds in rules.exclusions)
                {
                    Handles.color=new Color(1,.5f,.1f,.18f);
                    var c=bounds.center;
                    var u=Vector3.right*bounds.extents.x;
                    var v=Vector3.forward*bounds.extents.z;
                    Handles.DrawAAConvexPolygon(c-u-v,c+u-v,c+u+v,c-u+v);
                    Handles.color=new Color(1,.5f,.1f,.95f);
                    Handles.DrawWireCube(bounds.center,bounds.size);
                }
                if(rules.lower.mode!=RoofFit.None)
                {
                    float x=p.width/2;
                    Handles.DrawAAPolyLine(4,new Vector3(x-p.LowerWidth,p.Storey(0)+rules.lower.offset+rules.lower.rise,p.Front),
                        new Vector3(x,p.Storey(0)+rules.lower.offset,p.Front));
                }
                var shape=rules.overrideRoof?rules.roof:p.style.roofShape;
                if(rules.roofPath?.Length>=3 || p.HasWing || shape==RoofShape.Hip || shape==RoofShape.Mansard)
                {
                    p.Check();
                    if(Event.current.type==EventType.Repaint)
                        new ShellGeometry(p,Array.Empty<Contact>(),rules).PreviewRoof((a,b,c)=>
                        {
                            Handles.DrawLine(a,b);
                            Handles.DrawLine(b,c);
                            Handles.DrawLine(c,a);
                        });
                }
                else if(rules.overrideRoof)
                {
                    float x=p.width/2-p.LowerWidth,z=-p.Front;
                    float h=p.Height+rules.profile.offset;
                    Handles.DrawAAPolyLine(4,new Vector3(x,h,-z),
                        new Vector3(x-p.taper/2,h+(rules.roof==RoofShape.Gable?rules.profile.rise:0),0),
                        new Vector3(x-p.taper,h,z));
                }
            }
            catch(ArgumentException e) { Error(p,e.Message); }
        }

        public static void Error(BlockDesign p,string message)
        {
            Handles.color=Color.red;
            Handles.DrawWireCube(Vector3.up*p.Height/2,new Vector3(p.width,p.Height,p.depth));
            Handles.Label(Vector3.up*(p.Height+1),message,EditorStyles.helpBox);
        }
    }

    [CustomEditor(typeof(FacadeLayoutGroup))]
    public class FacadeInspector : Editor
    {
        CityBlock House=>((FacadeLayoutGroup)target).GetComponentInParent<CityBlock>();
        string error;
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            if(!House) { EditorGUILayout.HelpBox("CityBlock の下に置いてください",MessageType.Warning); return; }
            var row=(FacadeLayoutGroup)target;
            if(!row.GetComponentInChildren<OpeningModifier>())
            {
                EditorGUILayout.HelpBox("子に Opening Modifier を置いてください",MessageType.Warning);
                return;
            }
            using var locked=new EditorGUI.DisabledScope(Application.isPlaying || EditorUtility.IsPersistent(row));
            try
            {
                var data=ShellSettings.Capture(House,House.design,false);
                int Count(int level)=>data.windows.FindAll(w=>w.face==WallFace.Front && w.level==level).Count;
                for(int i=0;i<House.design.Levels;i++) EditorGUILayout.LabelField($"{i+1}階の正面手動窓  {Count(i)}");
                if(GUI.changed) error=null;
                if(GUILayout.Button("全体の干渉を検査"))
                {
                    LayoutPreview.Check(House,House.design);
                    error=null;
                    Debug.Log("干渉なし",House);
                }
                if(GUILayout.Button("建物を再生成"))
                {
                    CityBuilder.Apply(House,House.design,CityBuilder.Street(House));
                    error=null;
                }
            }
            catch(ArgumentException e) { error=e.Message; }
            if(error!=null) EditorGUILayout.HelpBox(error,MessageType.Error);
        }
        void OnSceneGUI()
        {
            if(!House || Application.isPlaying) return;
            LayoutPreview.Draw(House,House.design);
            using var scope=new Handles.DrawingScope(House.transform.localToWorldMatrix);
            if(error!=null) LayoutPreview.Error(House.design,error);
        }
    }
}
