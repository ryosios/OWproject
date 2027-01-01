using System;
using System.Linq;
using System.IO;
using System.Diagnostics;
using System.Globalization;
using System.Collections.Generic;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace UnityCity
{
    public static class GenerationBench
    {
        public static void Before()=>Run(StageC613Setup.Path,"Before");
        public static void After()=>Run(StageC613Setup.Path,"After");
        public static void Prefabs()=>Run("Assets/UnityCity/StageC614/StageC614.unity","Prefabs");

        public static void Run(string path,string label)
        {
            var scene=EditorSceneManager.OpenScene(path);
            var houses=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<CityBlock>()).OrderBy(o=>o.name).ToArray();
            if(houses.Length!=3) throw new InvalidOperationException(path);
            var rows=new List<string>{"house,run,capture_ms,geometry_ms,mesh_ms,total_ms,allocated_bytes,parts,vertices,triangles,collider_triangles"};
            string Ms(long n)=>(1000d*n/Stopwatch.Frequency).ToString("F4",CultureInfo.InvariantCulture);
            foreach(var b in houses)
            for(int i=-2;i<11;i++)
            {
                long memory=GC.GetAllocatedBytesForCurrentThread(),start=Stopwatch.GetTimestamp();
                var p=FloorLayoutGroup.Resolve(b,b.design);
                var s=ShellSettings.Capture(b,p);
                long captured=Stopwatch.GetTimestamp();
                var shell=new ShellGeometry(p,b.generated.contacts,s);
                shell.Build();
                var leaf=new ShellGeometry(p,b.generated.contacts,s);
                leaf.BuildParts(s.leafParts);
                long built=Stopwatch.GetTimestamp();
                var surface=shell.Mesh(false);
                var collision=shell.Mesh(true);
                var door=leaf.Mesh(false);
                long end=Stopwatch.GetTimestamp(),allocated=GC.GetAllocatedBytesForCurrentThread()-memory;
                try
                {
                    if(i>=0) rows.Add(string.Join(",",b.name,i,Ms(captured-start),Ms(built-captured),Ms(end-built),Ms(end-start),
                        allocated,s.parts.Count+s.leafParts.Count+s.contours.Count,surface.vertexCount+door.vertexCount,
                        (surface.GetIndexCount(0)+door.GetIndexCount(0))/3,collision.GetIndexCount(0)/3));
                }
                finally { Object.DestroyImmediate(surface); Object.DestroyImmediate(collision); Object.DestroyImmediate(door); }
            }
            File.WriteAllLines("Docs/StageC614"+label+".csv",rows);
            File.WriteAllText("Docs/StageC614Environment.txt",Application.unityVersion+" / "+SystemInfo.operatingSystem+" / "+SystemInfo.processorType+" / "+SystemInfo.graphicsDeviceName);
        }
    }
}
