using UnityEditor;
using UnityEngine;
namespace UnityCity
{
    [CustomEditor(typeof(ArrayModifier))]
    public class ArrayInspector : Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            bool stairs=((ArrayModifier)target).GetComponent<FloorGenerator>();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("count"),new GUIContent(stairs?"最小段数":"個数"));
            if(stairs)
            {
                EditorGUILayout.PropertyField(serializedObject.FindProperty("maxPitch"),new GUIContent("最大蹴上げ (m)"));
                EditorGUILayout.HelpBox("各階の高さと吹き抜けから移動量を自動計算します。最小18段、踏面0.28m以上。",MessageType.Info);
            }
            else foreach(string key in new[]{"offset","rotation","scale","pivot"})
                EditorGUILayout.PropertyField(serializedObject.FindProperty(key));
            serializedObject.ApplyModifiedProperties();
        }
    }
}
