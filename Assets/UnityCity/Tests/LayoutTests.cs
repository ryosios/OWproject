using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UnityCity
{
    public class LayoutTests
    {
        [Test]
        public void DoorOverhangAndFixedHeight()
        {
            var block = new BlockRect {
                anchorMax = Vector3.right, pivot = Vector3.one * .5f,
                sizeDelta = new Vector3(.6f, .2f, 1)
            };
            var result = block.Resolve(new Bounds(Vector3.right, Vector3.one * 2));
            Assert.That(result.min.x, Is.EqualTo(-.3f).Within(.0001));
            Assert.That(result.max.x, Is.EqualTo(2.3f).Within(.0001));
            Assert.That(result.size.y, Is.EqualTo(.2f).Within(.0001));
        }

        [Test]
        public void SlotsAndInvalidDimensions()
        {
            var parent = new Bounds(Vector3.zero, Vector3.one * 12);
            for (int i = 0; i < 3; i++)
            {
                var slot = BlockLayout.Horizontal(parent, i, 3, .5f, 1);
                Assert.AreEqual(3, slot.size.x);
                Assert.AreEqual(4 * (i - 1), slot.center.x);
            }
            Assert.Throws<System.ArgumentException>(() => BlockLayout.Plan(new Vector3(3.5f, 3, 8)));
        }

        static void Check(BuildingDefinition root, float width)
        {
            for (int i = 4; i < 7; i++)
                Assert.That(root.Part(i).localScale.x, Is.EqualTo(width).Within(.0001));
        }

        [Test]
        public void ResizeUndoRedoAndReload()
        {
            var path = AssetDatabase.GenerateUniqueAssetPath("Assets/UnityCity/LayoutTest.unity");
            var original = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(original.path) &&
                (!Application.isBatchMode || original.isDirty || SceneManager.sceneCount != 1))
                Assert.Ignore("Save the untitled scene before running the reload test.");
            bool single = string.IsNullOrEmpty(original.path);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,
                single ? NewSceneMode.Single : NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                BuildingEditor.CreateBuilding();
                var root = scene.GetRootGameObjects()[0].GetComponent<BuildingDefinition>();
                Check(root, 2.8f);
                var ids = new string[7];
                for (int i = 0; i < 7; i++) ids[i] = BuildingEditor.PartId(root, i);
                Undo.IncrementCurrentGroup();
                BuildingEditor.Rebuild(root, new Vector3(15, 3, 8));
                Undo.IncrementCurrentGroup();
                Check(root, 3.8f);
                Undo.PerformUndo();
                Check(root, 2.8f);
                Assert.AreEqual(12, root.Size.x);
                Undo.PerformRedo();
                Check(root, 3.8f);
                var local = root.Part(4).localPosition;
                root.transform.SetPositionAndRotation(Vector3.one * 5, Quaternion.Euler(0, 37, 0));
                var manual = new GameObject("Manual");
                manual.transform.SetParent(root.transform);
                for (int i = 0; i < 3; i++) BuildingEditor.Rebuild(root, root.Size);
                Assert.AreEqual(8, root.transform.childCount);
                Assert.IsTrue(manual);
                Assert.IsTrue(EditorSceneManager.SaveScene(scene, path));
                if (!single) EditorSceneManager.CloseScene(scene, true);
                scene = EditorSceneManager.OpenScene(path, single ? OpenSceneMode.Single : OpenSceneMode.Additive);
                root = scene.GetRootGameObjects()[0].GetComponent<BuildingDefinition>();
                Check(root, 3.8f);
                Assert.AreEqual(8, root.transform.childCount);
                Assert.Less(Vector3.Distance(root.transform.TransformPoint(local), root.Part(4).position), .0001f);
                for (int i = 0; i < 7; i++)
                {
                    Assert.AreEqual(ids[i], BuildingEditor.PartId(root, i));
                    Assert.AreSame(root.transform, root.Part(i).parent);
                }
            }
            finally
            {
                if (single) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                else
                {
                    SceneManager.SetActiveScene(original);
                    if (scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
                }
                if (System.IO.File.Exists(path)) AssetDatabase.DeleteAsset(path);
            }
        }
    }
}
