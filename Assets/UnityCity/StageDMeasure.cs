using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;
namespace UnityCity
{
    public class StageDMeasure : MonoBehaviour
    {
        public StageDStreet street;
        public static bool Options(out int radius,out bool lod)
        {
            var args=Environment.GetCommandLineArgs();
            int i=Array.IndexOf(args,"-stageD");
            radius=0; lod=Array.IndexOf(args,"-distant")>=0;
            return !Application.isEditor && i>0 && i+1<args.Length && int.TryParse(args[i+1],out radius) && radius>=0 && radius<=3;
        }
        struct Sample
        {
            public double frame,cpu,gpu;
            public long draws,tris,gc,mem;
            public int visible,far,active,created;
        }
        readonly FrameTiming[] timing=new FrameTiming[1];
        readonly List<string> lines=new();
        ProfilerRecorder draws,tris,gc;
        Camera eye;
        RenderTexture target;
        WalkPlayer player;
        InteriorTour tour;
        string prefix;
        Renderer[] renderers;
        static string F(double value)=>value.ToString("F4",CultureInfo.InvariantCulture);
        void OnDestroy()
        {
            draws.Dispose(); tris.Dispose(); gc.Dispose();
            if(target) { if(eye) eye.targetTexture=null; target.Release(); Destroy(target); }
        }
        void Pose(Vector3 position,Vector3 look)
        {
            eye.transform.position=position;
            eye.transform.LookAt(look);
            street.Refresh(position);
        }
        void Update()
        {
            if(Time.realtimeSinceStartup>120) Application.Quit(2);
        }
        void Move(Vector3 position)
        {
            var motor=player.GetComponent<CharacterController>();
            motor.enabled=false;
            player.transform.position=position;
            motor.enabled=true;
            eye.transform.localPosition=new Vector3(0,1.86f,0);
            eye.transform.localRotation=Quaternion.identity;
            Physics.SyncTransforms();
        }
        IEnumerator Frames(string label,int warm,int count,bool step=false,bool screenshot=false)
        {
            bool entering=label=="first" || label=="revisit";
            if(entering) warm=12;
            var samples=new Sample[count];
            renderers=FindObjectsByType<Renderer>(label=="first"?FindObjectsInactive.Exclude:FindObjectsInactive.Include,FindObjectsSortMode.None);
            for(int i=-warm;i<count;i++)
            {
                // Keep allocation and formatting of the previous trace outside the entry window.
                if(step && (!entering || i>=0)) player.Step(Vector3.zero,1f/60);
                eye.Render();
                FrameTimingManager.CaptureFrameTimings();
                yield return null;
                if(i<0) continue;
                bool valid=FrameTimingManager.GetLatestTimings(1,timing)>0;
                int visible=0;
                foreach(var r in renderers) if(r && r.enabled && r.isVisible) visible++;
                if(label=="first")
                    foreach(var item in tour.active.Values)
                        visible+=tour.VisibleCount(item);
                samples[i]=new Sample{frame=Time.unscaledDeltaTime*1000,cpu=valid?timing[0].cpuFrameTime:0,gpu=valid?timing[0].gpuFrameTime:0,
                    draws=draws.Valid?draws.LastValue:-1,tris=tris.Valid?tris.LastValue:-1,gc=gc.Valid?gc.LastValue:-1,
                    mem=Profiler.GetTotalAllocatedMemoryLong(),visible=visible,far=street.FarCount,active=tour.active.Count,created=tour.Created};
            }
            for(int i=0;i<count;i++)
            {
                var s=samples[i];
                lines.Add(string.Join(",",street.blocks.Count,street.simplify?1:0,label,i,F(s.frame),F(s.cpu),F(s.gpu),s.draws,s.tris,
                    s.visible,s.mem,s.gc,s.far,s.active,s.created));
            }
            if(screenshot && street.radius==3)
            {
                var previous=RenderTexture.active;
                RenderTexture.active=target;
                var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
                image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
                image.Apply();
                File.WriteAllBytes(prefix+"-"+label+".png",image.EncodeToPNG());
                RenderTexture.active=previous;
                Destroy(image);
                for(int i=0;i<15;i++) yield return null;
            }
        }
        IEnumerator Start()
        {
            Application.runInBackground=true;
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=-1;
            player=street.player;
            eye=player.eyes.GetComponent<Camera>();
            tour=player.tour;
            prefix=Path.Combine(Directory.GetParent(Application.dataPath).FullName,"D"+street.blocks.Count+(street.simplify?"lod":"full"));
            draws=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
            tris=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Triangles Count");
            gc=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame");
            lines.Add("houses,lod,view,frame,ms,cpu_ms,gpu_ms,draws,triangles,visible,unity_bytes,gc_bytes,far,interior,created");
            eye.fieldOfView=60;
            eye.enabled=false;
            target=new RenderTexture(1280,720,24);
            eye.targetTexture=target;
            Pose(new Vector3(24,52,-92),new Vector3(0,3,0));
            yield return Frames("skyline",100,120,false,true);
            Pose(new Vector3(1,15,-2),new Vector3(0,5,39));
            yield return Frames("rooftop",35,120,false,true);
            Pose(new Vector3(9,1.8f,-9),new Vector3(9,2,25));
            yield return Frames("alley",35,120,false,true);
            Move(new Vector3(0,.04f,-11));
            yield return Frames("street",35,120,true);
            Move(new Vector3(0,.04f,-8));
            yield return Frames("first",0,45,true);
            if(!tour.Current || tour.active.Count!=6) throw new InvalidOperationException("Entry failed");
            Move(new Vector3(-3,.04f,-2.7f));
            yield return Frames("inside",35,120,true,true);
            if(!tour.Interact("crate",player.transform.position)) throw new InvalidOperationException("Crate interaction failed");
            Move(new Vector3(-3,.04f,-.5f));
            if(!tour.Interact("token",player.transform.position)) throw new InvalidOperationException("Pickup failed");
            Move(new Vector3(-3,.04f,-2.7f));
            yield return new WaitForSeconds(.6f);
            yield return Frames("cleared",35,120,true);
            Move(new Vector3(0,.04f,-11));
            yield return Frames("outside",42,60,true);
            if(tour.Current || tour.active.Count!=0) throw new InvalidOperationException("Exit failed");
            Move(new Vector3(0,.04f,-8));
            yield return Frames("revisit",0,45,true);
            if(!tour.Current || tour.active.Count!=4 || tour.Created!=6 || tour.Collected!=1) throw new InvalidOperationException("Pool failed");
            File.WriteAllLines(prefix+".csv",lines);
            File.WriteAllText(prefix+".txt",string.Join("\n",Application.unityVersion,SystemInfo.operatingSystem,SystemInfo.processorType,
                SystemInfo.graphicsDeviceName,SystemInfo.graphicsDeviceType,Screen.width+"x"+Screen.height,QualitySettings.names[QualitySettings.GetQualityLevel()],
                "setup_ms="+F(street.spawnMs),"far_triangles="+street.FarTriangles,"timeStats="+FrameTimingManager.IsFeatureEnabled()));
            Application.Quit();
        }
    }
}
