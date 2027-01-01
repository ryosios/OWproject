using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace UnityCity
{
    [Serializable] public struct LayoutPart
    {
        public Bounds bounds;
        public Color color;
        public bool collision;
        public int maskSet,sides;
        public float yaw;
        public Matrix4x4 placement;
    }

    [Serializable] public class PartMaskSet
    {
        public VertexMask[] layers;
    }

    // Resolve authoring nodes into values only. Repeated instances never enter the hierarchy.
    public sealed class LayoutTree
    {
        public const int Limit=16384;
        readonly ShellSettings output;
        readonly BlockDesign plan;
        readonly List<Bounds> cuts=new();
        readonly Dictionary<BlockTransform,int> paint=new();
        readonly Dictionary<Transform,BlockTransform[]> childrenCache=new();
        // One cache per capture. Never reuse Unity component state across edits or Undo.
        sealed class Components
        {
            public FacadeAnchor anchor;
            public ArrayModifier array;
            public MirrorModifier mirror;
            public OpeningModifier opening;
            public BlockGenerator generator;
            public BlockLayoutGroup group;
            public ReferenceLayoutGroup link;
            public ExcludeModifier[] exclusions;
        }
        readonly Dictionary<BlockTransform,Components> components=new();
        Components Read(BlockTransform block)
        {
            if(components.TryGetValue(block,out var c)) return c;
            c=new Components();
            block.TryGetComponent(out c.anchor);
            block.TryGetComponent(out c.array);
            block.TryGetComponent(out c.mirror);
            block.TryGetComponent(out c.opening);
            block.TryGetComponent(out c.generator);
            block.TryGetComponent(out c.group);
            block.TryGetComponent(out c.link);
            c.exclusions=block.GetComponents<ExcludeModifier>();
            components.Add(block,c);
            return c;
        }
        int visits;
        WallFrame frame;
        Matrix4x4 placement=Matrix4x4.identity;
        readonly Dictionary<BlockLayoutGroup,(Bounds rect,int axis,List<Bounds> cells)> tracks=new();
        readonly List<(BlockLayoutGroup group,Action resolve)> pending=new();
        readonly HashSet<BlockLayoutGroup> ambiguous=new();

        void Record(BlockLayoutGroup group,Bounds rect,int axis,List<Bounds> cells)
        {
            if(tracks.TryGetValue(group,out var previous))
            {
                if(previous.cells.Count!=cells.Count || !Mathf.Approximately(previous.rect.size[axis],rect.size[axis]))
                    ambiguous.Add(group);
                return;
            }
            tracks[group]=(rect,axis,cells);
        }

        Bounds FloorSlot(Bounds cell)
        {
            if(!plan.useSetback || plan.LowerWidth<=0 || frame.Side || cell.min.y<plan.Storey(0)-.001f) return cell;
            float width=plan.LowerWidth;
            cell.center+=Vector3.right*(frame.edge==WallFace.Back?width/2:-width/2);
            cell.size-=Vector3.right*width;
            BlockLayout.Validate(cell.size);
            return cell;
        }

        void Reference(ReferenceLayoutGroup link,Bounds target,BlockTransform[] children,Color color,int depth)
        {
            if(!link.source || !link.source.isActiveAndEnabled || link.source.GetComponentInParent<CityBlock>()!=link.Owner)
                throw new ArgumentException(link.name+" の参照元は同じ建物の有効なグループを選択してください");
            void Expand(Bounds rect,int axis,List<Bounds> cells)
            {
                foreach(var cell in link.Cells(target,rect,axis,cells))
                {
                    var slot=link.source is FloorLayoutGroup?FloorSlot(cell):cell;
                    foreach(var child in children) Visit(child,slot,color,depth+1);
                }
            }
            if(link.source is FloorLayoutGroup floors && floors.transform.parent==link.Owner.transform)
            {
                var cells=new List<Bounds>();
                for(int i=0;i<plan.Levels;i++)
                    cells.Add(new Bounds(Vector3.up*(plan.Base(i)+plan.Storey(i)/2),Vector3.up*plan.Storey(i)));
                Expand(new Bounds(Vector3.up*plan.Height/2,Vector3.up*plan.Height),1,cells);
                return;
            }
            if(link.source is not BlockLayoutGroup group) throw new ArgumentException("参照元は Floor Layout Group または Block Layout Group です");
            var savedFrame=frame;
            var savedPlacement=placement;
            var savedCuts=cuts.ToArray();
            pending.Add((group,()=>{
                if(ambiguous.Contains(group)) throw new ArgumentException(link.name+" の参照元に複数の異なる寸法があります");
                var track=tracks[group];
                frame=savedFrame;
                placement=savedPlacement;
                cuts.Clear();
                cuts.AddRange(savedCuts);
                Expand(track.rect,track.axis,track.cells);
            }));
        }

        public LayoutTree(ShellSettings settings,BlockDesign design)
        {
            output=settings;
            plan=design;
        }

        public void Wall(CityBlock owner)
        {
            var walls=owner.GetComponentsInChildren<WallGenerator>(true)
                .Where(w=>w.transform.parent==owner.transform).ToArray();
            foreach(var edge in WallFrame.All(plan))
            {
                frame=edge;
                var wall=walls.FirstOrDefault(w=>w.edge==edge.edge);
                if(wall)
                {
                    var block=wall.GetComponent<BlockTransform>();
                    new GeneratorContext(new LayoutRange(edge.Slot,block.tint),output,0,edge.Yaw).Run(wall);
                    if(wall.isActiveAndEnabled && block.enabled)
                        Arrange(block,edge.Slot,block.tint,-1);
                }
                if(edge.edge==WallFace.Front)
                    foreach(var root in Children(owner.transform)) Visit(root,edge.Slot,Color.white,0);
            }
            while(pending.Count>0)
            {
                bool progress=false;
                var batch=pending.ToArray();
                pending.Clear();
                foreach(var item in batch)
                {
                    if(!tracks.ContainsKey(item.group)) { pending.Add(item); continue; }
                    item.resolve();
                    progress=true;
                }
                if(!progress) throw new ArgumentException(pending[0].group.name+" の参照区画が未解決です。循環や配置先を確認してください");
            }
        }

        public void Windows(OpeningModifier opening,int start)
        {
            int end=output.windows.Count;
            var children=Children(opening.transform);
            if(children.Length==0) return;
            for(int i=start;i<end;i++)
            {
                var w=output.windows[i];
                frame=WallFrame.All(plan).First(e=>e.edge==w.face);
                var slot=new Bounds(new Vector3(frame.Local(w.x),plan.Base(w.level)+(w.Top+w.Bottom)/2,.1f),
                    new Vector3(w.width/frame.Scale,w.Top-w.Bottom,.2f));
                foreach(var child in children)
                {
                    var area=slot;
                    if(child.TryGetComponent<FacadeAnchor>(out var anchor) && anchor.slot==FacadeSlot.WindowDetails)
                    {
                        if(!anchor.enabled) continue;
                        w.customDetails=true;
                        output.windows[i]=w;
                        if(anchor.includeCrown)
                        {
                            float h=w.Crown-w.Top;
                            area.center+=Vector3.up*(h/2);
                            area.size+=Vector3.up*h;
                        }
                    }
                    Visit(child,area,Color.white,0);
                }
            }
        }

        BlockTransform[] Children(Transform parent)
        {
            if(childrenCache.TryGetValue(parent,out var cached)) return cached;
            var nodes=new List<BlockTransform>();
            foreach(Transform child in parent)
                if(child.TryGetComponent<BlockTransform>(out var node) && node.isActiveAndEnabled && !node.Driven) nodes.Add(node);
            return childrenCache[parent]=nodes.ToArray();
        }

        void Visit(BlockTransform node,Bounds slot,Color inherited,int depth)
        {
            if(++visits>Limit || depth>=48) throw new ArgumentException(node.name+" レイアウトの展開上限を超えました");
            bool leaf=false;
            var info=Read(node);
            var anchor=info.anchor;
            if(anchor && !anchor.enabled) return;
            if(anchor && anchor.slot!=FacadeSlot.WindowDetails)
            {
                if(frame.edge!=WallFace.Front || !node.transform.parent.GetComponent<WallGenerator>())
                    throw new ArgumentException(node.name+" は正面壁の直下に置いてください");
                float h=plan.Storey(0);
                if(anchor.slot==FacadeSlot.Pillar)
                {
                    if(output.customPillar) throw new ArgumentException("付柱の基準が重複しています");
                    output.customPillar=true;
                    slot=new Bounds(new Vector3(plan.Column,h/2,0),new Vector3(.3f,h,.22f));
                }
                else if(anchor.slot==FacadeSlot.Entrance)
                {
                    if(output.customEntrance) throw new ArgumentException("玄関の基準が重複しています");
                    output.customEntrance=true;
                    slot=new Bounds(new Vector3(plan.entry,h/2,0),new Vector3(1,h,.22f));
                }
                else
                {
                    if(output.customLeaf) throw new ArgumentException("扉の基準が重複しています");
                    output.customLeaf=leaf=true;
                    slot=new Bounds(new Vector3(plan.entry,1.1f,plan.opensIn?.23f:-.03f),new Vector3(1,2.2f,.05f));
                }
            }
            int begin=output.parts.Count,contours=output.contours.Count;
            LayoutRange range;
            try { range=new LayoutRange(slot,inherited).Child(node); }
            catch(ArgumentException e) { throw new ArgumentException(node.name+" の寸法が不正です。"+e.Message); }
            var rect=range.bounds;
            var array=info.array;
            var mirror=info.mirror;
            bool repeat=array && array.enabled;
            bool reflect=mirror && mirror.enabled;
            int count=repeat?array.count:1;
            if(count<1 || count>Limit) throw new ArgumentException(node.name+" の反復数が不正です");
            var parent=placement;
            for(int side=reflect && !mirror.keepOriginal?1:0;side<=(reflect?1:0);side++)
            for(int i=0;i<count;i++)
            {
                if((side!=0 || i!=0) && ++visits>Limit) throw new ArgumentException("反復上限を超えました");
                placement=parent;
                if(leaf && plan.hingeRight)
                {
                    var reverse=Matrix4x4.Scale(new Vector3(-1,1,1));
                    reverse.m03=2*plan.entry;
                    placement*=reverse;
                }
                if(side==1) placement*=mirror.Reflection(slot.center);
                if(repeat) placement*=ArrayModifier.Step(i,array.offset,array.rotation,array.scale,rect.center+array.pivot);
                if(node.partRotation!=Vector3.zero)
                    placement*=Matrix4x4.Translate(rect.center)*Matrix4x4.Rotate(Quaternion.Euler(node.partRotation))*Matrix4x4.Translate(-rect.center);
                GenerateNode(node,rect,range.tint,depth,info);
            }
            placement=parent;
            if(leaf)
            {
                if(output.contours.Count!=contours || node.GetComponentInChildren<ReferenceLayoutGroup>() || node.GetComponentInChildren<OpeningModifier>())
                    throw new ArgumentException("可動扉は Box / Cylinder と通常の Layout Group を使用してください");
                output.leafParts.AddRange(output.parts.GetRange(begin,output.parts.Count-begin));
                output.parts.RemoveRange(begin,output.parts.Count-begin);
            }
        }

        void GenerateNode(BlockTransform node,Bounds rect,Color inherited,int depth,Components info)
        {
            var box=info.generator;
            var opening=info.opening;
            bool generate=box && box.enabled;
            bool createsHole=opening && opening.enabled && opening is not BooleanModifier{surfaceOperand:true};
            if(generate || opening)
                foreach(var mask in cuts) if(mask.Intersects(rect)) return;
            if(!output.instances.TryGetValue(node,out var list)) output.instances[node]=list=new List<Bounds>();
            var mapped=frame.Map(rect.center);
            if(frame.edge==WallFace.Right && rect.min.y>=plan.Storey(0)-.001f) mapped.x-=plan.LowerWidth;
            var extent=Vector3.Max(frame.axis,-frame.axis)*rect.size.x+Vector3.up*rect.size.y+
                Vector3.Max(frame.Inward,-frame.Inward)*rect.size.z;
            var matrix=Matrix4x4.identity;
            if(!placement.isIdentity)
            {
                if(createsHole)
                    throw new ArgumentException(node.name+" 壁開口の複製は Layout Group を使用してください");
                var basis=Matrix4x4.TRS(mapped-frame.Map(rect.center)+frame.origin,Quaternion.Euler(0,frame.Yaw,0),Vector3.one);
                matrix=basis*placement*basis.inverse;
                var bounds=new Bounds(matrix.MultiplyPoint3x4(mapped),Vector3.zero);
                for(int i=0;i<8;i++)
                {
                    var corner=Vector3.Scale(rect.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
                    bounds.Encapsulate(matrix.MultiplyPoint3x4(mapped+basis.MultiplyVector(corner)));
                }
                list.Add(bounds);
            }
            else list.Add(new Bounds(mapped,extent));
            Color color=inherited;
            int before=cuts.Count;
            foreach(var area in info.exclusions)
            {
                if(!area.enabled) continue;
                BlockLayout.Validate(area.size);
                cuts.Add(new Bounds(rect.center+area.offset,area.size));
            }
            if(createsHole) Place(opening,rect,frame,plan,output);
            if(generate)
            {
                if(!paint.TryGetValue(node,out int index))
                {
                    var layers=node.GetComponentsInParent<VertexColorModifier>()
                        .Where(m=>m.enabled && m.GetComponent<BlockTransform>()).OrderBy(m=>m.priority).ToArray();
                    if(layers.Length>0)
                    {
                        foreach(var layer in layers)
                        {
                            layer.ValidateMask();
                            if(layer.mask.source!=MaskSource.Ground)
                                throw new ArgumentException(layer.name+" 部材のマスクは Ground（部材の下端）を指定してください");
                        }
                        output.partMasks.Add(new PartMaskSet{layers=layers.Select(m=>m.mask).ToArray()});
                        index=output.partMasks.Count;
                    }
                    paint[node]=index;
                }
                output.contourScale=frame.Scale;
                int partStart=output.parts.Count,contourStart=output.contours.Count;
                new GeneratorContext(new LayoutRange(new Bounds(mapped,rect.size),color),output,index,frame.Yaw).Run(box);
                if(!matrix.isIdentity)
                {
                    for(int i=partStart;i<output.parts.Count;i++)
                    {
                        var part=output.parts[i]; part.placement=matrix; output.parts[i]=part;
                    }
                    for(int i=contourStart;i<output.contours.Count;i++) output.contours[i].placement=matrix;
                }
            }
            Arrange(node,rect,color,depth);
            cuts.RemoveRange(before,cuts.Count-before);
        }

        void Arrange(BlockTransform node,Bounds rect,Color color,int depth)
        {
            var children=Children(node.transform);
            var info=Read(node);
            var group=info.group;
            var link=info.link;
            if(link && link.enabled)
            {
                if(group && group.enabled) throw new ArgumentException(node.name+" の配置グループが重複しています");
                Reference(link,rect,children,color,depth);
                return;
            }
            if(group && group.enabled)
            {
                var slots=new List<Bounds>();
                
                if(group.mode==Distribution.Storeys)
                {
                    int end=group.lastFloor==0?plan.Levels:Mathf.Min(plan.Levels,group.lastFloor);
                    for(int f=group.firstFloor-1;f<end;f++)
                    {
                        var cell=rect;
                        cell.center=new Vector3(rect.center.x,plan.Base(f)+plan.Storey(f)/2,rect.center.z);
                        cell.size=new Vector3(rect.size.x,plan.Storey(f),rect.size.z);
                        cell=FloorSlot(cell);
                        slots.Add(cell);
                        foreach(var child in children) Visit(child,cell,color,depth+1);
                    }
                    Record(group,rect,1,slots);
                    return;
                }
                if(group.mode==Distribution.Elements)
                {
                    int k=(int)group.axis;
                    float span=rect.size[k]-2*group.padding;
                    if(span<=0) throw new ArgumentException(node.name+" の余白が大きすぎます");
                    float pos=-span/2;
                    foreach(var row in BlockLayoutElement.Solve(node.transform,k,span,group.gap))
                    {
                        var center=rect.center;
                        var size=rect.size;
                        size[k]=row.size;
                        center[k]+=(group.reverse?-1:1)*(pos+row.size/2);
                        if(!row.child.TryGetComponent<BlockTransform>(out var element))
                            throw new ArgumentException(row.child.name+" に Block Transform が必要です");
                        slots.Add(new Bounds(center,size));
                        if(element.enabled) Visit(element,new Bounds(center,size),color,depth+1);
                        pos+=row.size+group.gap;
                    }
                    Record(group,rect,k,slots);
                    foreach(var child in children)
                        if(!child.TryGetComponent<BlockLayoutElement>(out var e) || !e.enabled || e.ignoreLayout)
                            Visit(child,rect,color,depth+1);
                    return;
                }
                int index=0;
                foreach(var cell in group.Slots(rect,children.Length))
                {
                    slots.Add(cell);
                    if(group.mode==Distribution.Children) Visit(children[index++],cell,color,depth+1);
                    else foreach(var child in children) Visit(child,cell,color,depth+1);
                }
                Record(group,rect,(int)group.axis,slots);
            }
            else foreach(var child in children) Visit(child,rect,color,depth+1);
        }


        public static void Place(OpeningModifier item,Bounds b,WallFrame frame,BlockDesign plan,ShellSettings output,
            WindowDetail detail=0,Color accent=default)
        {
            int level=plan.LevelAt(b.min.y);
            float x=frame.U(b.center.x),width=b.size.x*frame.Scale,r=width*.5f+.12f;
            bool front=frame.edge==WallFace.Front;
            bool right=frame.axis.z>0;
            if(frame.Side && (right?plan.fixedRight || plan.right==WindowPolicy.NoWindows:
                plan.fixedLeft || plan.left==WindowPolicy.NoWindows))
                throw new ArgumentException(item.name+" 固定窓または開口禁止面です");
            float sill=b.min.y-plan.Base(level);
            if(level<0 || level>=plan.Levels || sill<.12f || b.size.x<.2f || b.size.y<.1f ||
               b.max.z<0 || b.min.z>.2f ||
               Mathf.Abs(b.center.x)+b.extents.x+(frame.Side?.32f:.12f)>frame.length*.5f+.0001f ||
               (!frame.Side && x+r>plan.Half(frame.origin.z)-plan.Inset(level)) ||
               (front && level==0 && (Mathf.Abs(x-plan.entry)<r+.83f || Mathf.Abs(x-plan.Column)<r+.15f)) ||
               output.windows.Exists(w=>w.level==level && w.face==frame.edge &&
                   Mathf.Abs(w.x-x)<r+w.width/2+((w.detail&WindowDetail.Shutters)!=0?.43f:.12f)))
                throw new ArgumentException(item.name+" / "+frame.edge+" の開口が壁外、または窓・玄関・柱と干渉しています");
            Vector2[] contour=null;
            if(item is BooleanModifier boolean)
            {
                if(boolean.operation!=ShapeOperation.Difference) throw new ArgumentException("壁開口は Difference を指定してください。和・交差は面の子で使えます");
                if(item.kind==OpeningKind.Through)
                    contour=Array.ConvertAll(item.GetComponent<BlockTransform>().Path(b.size,frame.Scale),
                        v=>new Vector2(x+v.x*frame.Scale,sill+b.extents.y+v.y));
            }
            output.windows.Add(new FrontWindow{contour=contour,customContour=contour!=null && ContourGeometry.Shape(item.GetComponent<BlockTransform>()) is BlockShape.Circle or BlockShape.Polygon,level=level,x=x,width=width,sill=sill,height=b.size.y,
                arch=item.TryGetComponent<BlockTransform>(out var node)?ContourGeometry.Shape(node)==BlockShape.Arch:item.arch,
                customFrame=item.GetComponentsInChildren<ProfileGenerator>().Any(g=>g.enabled),kind=item.kind,depth=item.depth,face=frame.edge,detail=detail,accent=accent});
        }
    }
}
