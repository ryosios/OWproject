using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace UnityCity
{
    public interface ISpatialGenerator
    {
        void Generate(in GeneratorContext context);
    }

    public sealed class PathOutput
    {
        public IEnumerable<float> stations;
        public Predicate<float> skip;
        public Action<Vector3,Vector3,Vector3,Vector3,Color,bool> quad;
        public Action<PathLayoutGroup,float,float,Vector3,Quaternion,Bounds> place;
    }

    public readonly struct GeneratorContext
    {
        public readonly LayoutRange range;
        public readonly ShellSettings shell;
        public readonly int maskSet;
        public readonly float yaw;
        public readonly PathOutput output;

        public GeneratorContext(LayoutRange range,ShellSettings shell,int maskSet,float yaw)
        {
            this.range=range; this.shell=shell; this.maskSet=maskSet; this.yaw=yaw; output=null;
        }
        public GeneratorContext(LayoutRange range,PathOutput output)
        {
            this.range=range; this.output=output; shell=null; maskSet=0; yaw=0;
        }

        public void Run(ISpatialGenerator generator)=>generator.Generate(this);

        // Resolve each ancestor once. Keep the modifier priority order across sibling groups.
        public void GeneratePathChildren<T>(T root) where T:BlockModifier
        {
            var cache=new Dictionary<Transform,LayoutRange>();
            var initial=range;
            LayoutRange Resolve(Transform tr)
            {
                if(cache.TryGetValue(tr,out var cached)) return cached;
                var parent=tr==root.transform?initial:Resolve(tr.parent);
                if(tr.TryGetComponent<PathTransform>(out var node) && node.enabled) parent=parent.Child(node);
                cache.Add(tr,parent);
                return parent;
            }
            foreach(var part in root.GetComponentsInChildren<BlockModifier>()
                .Where(m=>m.isActiveAndEnabled && m!=root && m is ISpatialGenerator &&
                    m.Owner==root.Owner && m.GetComponentInParent<T>()==root).OrderBy(m=>m.priority))
                new GeneratorContext(Resolve(part.transform),output).Run((ISpatialGenerator)part);
        }
    }
}
