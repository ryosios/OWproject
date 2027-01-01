using UnityEngine;
using UnityEditor;
namespace UnityCity
{
    [CustomEditor(typeof(RoofGenerator))]
    public class RoofGeneratorEditor:Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            var roof=(RoofGenerator)target;
            bool independent=roof.GetComponent<RoofMesh>();
            if(!independent) EditorGUILayout.PropertyField(serializedObject.FindProperty("useContour"));
            if(independent || serializedObject.FindProperty("useContour").boolValue)
            {
                if(roof.TryGetComponent<ExtrudeModifier>(out var extrusion) && extrusion.enabled)
                    EditorGUILayout.LabelField("厚み (Extrude Modifier)",roof.Thickness.ToString("F3")+" m");
                else EditorGUILayout.PropertyField(serializedObject.FindProperty("thickness"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("overhang"));
            }
            serializedObject.ApplyModifiedProperties();
        }
    }
    [CustomEditor(typeof(RoofMesh))]
    public class RoofMeshEditor:Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            if(GUILayout.Button("屋根を再生成")) ((RoofMesh)target).Rebuild();
        }
    }
    [CustomEditor(typeof(SetbackModifier))]
    public class SetbackEditor:Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("distance"));
            var mod=(SetbackModifier)target;
            var owner=mod.GetComponent<CityBlock>();
            if(owner) EditorGUILayout.HelpBox("2階以上の右側を後退します。無効にすると City Block の設定を使います。",MessageType.Info);
            else EditorGUILayout.PropertyField(serializedObject.FindProperty("edge"));
            serializedObject.ApplyModifiedProperties();
            if(owner && !Application.isPlaying && GUILayout.Button("建物を再生成"))
                CityBuilder.Apply(owner,owner.design,CityBuilder.Street(owner));
        }
    }
}
