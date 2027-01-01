using UnityEditor;
using UnityEngine;
using System.Collections.Generic;

namespace UnityCity
{
    public static class PathInstances
    {
        public static void Build(Transform root,IEnumerable<PrefabPlacement> items,string label)
        {
            foreach(var item in items)
            {
                var instance=(GameObject)PrefabUtility.InstantiatePrefab(item.prefab,root);
                Undo.RegisterCreatedObjectUndo(instance,label);
                Undo.RecordObject(instance.transform,label);
                item.Apply(instance.transform);
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
            }
        }
    }
}
