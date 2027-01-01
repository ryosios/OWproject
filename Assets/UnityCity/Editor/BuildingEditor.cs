using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UnityCity
{
    [CustomEditor(typeof(BuildingDefinition))]
    public class BuildingEditor : Editor
    {
        static readonly string[] Keys = { "Front", "Right", "Back", "Left", "Panel1", "Panel2", "Panel3" };
        const string Label = "Change building layout";
        string error;

        public static string PartId(BuildingDefinition root, int index) => root.Id + "/" + Keys[index];

        public static void Rebuild(BuildingDefinition root, Vector3 size)
        {
            var plan = BlockLayout.Plan(size);
            if (string.IsNullOrEmpty(root.Id)) throw new InvalidOperationException("Missing building ID.");
            foreach (var other in UnityEngine.Object.FindObjectsByType<BuildingDefinition>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (other != root && other.Id == root.Id)
                    throw new InvalidOperationException("Duplicate building ID: " + root.Id);

            var targets = new Transform[Keys.Length];
            for (int i = 0; i < targets.Length; i++)
            {
                targets[i] = root.Part(i);
                if (targets[i] && targets[i].parent != root.transform)
                    throw new InvalidOperationException("Moved generated part: " + PartId(root, i));
            }

            Undo.RegisterCompleteObjectUndo(root, Label);
            for (int i = 0; i < targets.Length; i++)
            {
                if (!targets[i])
                {
                    var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    cube.name = Keys[i];
                    Undo.RegisterCreatedObjectUndo(cube, Label);
                    Undo.SetTransformParent(cube.transform, root.transform, Label);
                    targets[i] = cube.transform;
                }
                Undo.RegisterCompleteObjectUndo(targets[i], Label);
            }
            root.Apply(size, plan, targets);
        }

        [MenuItem("Tools/UnityCity/Create Stage 0 Building")]
        public static void CreateBuilding()
        {
            var go = new GameObject("Building");
            Undo.RegisterCreatedObjectUndo(go, "Create building");
            var root = Undo.AddComponent<BuildingDefinition>(go);
            root.Initialize();
            Rebuild(root, root.Size);
            Selection.activeGameObject = go;
        }

        public static void CreateDemoScene()
        {
            const string path = "Assets/UnityCity/Stage0.unity";
            if (System.IO.File.Exists(path)) throw new InvalidOperationException(path);
            if (!Application.isBatchMode) throw new InvalidOperationException("Batch only");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            SceneManager.SetActiveScene(scene);
            CreateBuilding();
            if (!EditorSceneManager.SaveScene(scene, path)) throw new InvalidOperationException(path);
        }

        void Change(BuildingDefinition root, Vector3 size)
        {
            try { Rebuild(root, size); error = null; }
            catch (Exception e) { error = e.Message; }
            Repaint();
        }

        public override void OnInspectorGUI()
        {
            var root = (BuildingDefinition)target;
            EditorGUILayout.SelectableLabel(root.Id, GUILayout.Height(18));
            var size = root.Size;
            EditorGUI.BeginChangeCheck();
            size.x = EditorGUILayout.DelayedFloatField("Width (m)", size.x);
            size.y = EditorGUILayout.DelayedFloatField("Height (m)", size.y);
            size.z = EditorGUILayout.DelayedFloatField("Depth (m)", size.z);
            bool changed = EditorGUI.EndChangeCheck();
            if (GUILayout.Button("Rebuild") || changed) Change(root, size);
            if (root.Part(4)) EditorGUILayout.LabelField("Panel width", $"{root.Part(4).localScale.x:F3} m");
            if (error != null) EditorGUILayout.HelpBox(error, MessageType.Warning);
        }

        void OnSceneGUI()
        {
            var root = (BuildingDefinition)target;
            var size = root.Size;
            using (new Handles.DrawingScope(Color.cyan, root.transform.localToWorldMatrix))
            {
                var point = size * .5f;
                Handles.Label(point, $"Width {size.x:F2} m");
                EditorGUI.BeginChangeCheck();
                var moved = Handles.Slider(point, Vector3.right);
                if (EditorGUI.EndChangeCheck())
                {
                    size.x = Mathf.Round(moved.x * 200) / 100;
                    Change(root, size);
                }
            }
        }
    }
}
