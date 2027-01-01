using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace UnityCity
{
    public class StageC611Tests
    {
        CityBlock house;
        [SetUp] public void Open()
        {
            house=EditorSceneManager.OpenScene(StageC611Setup.Path).GetRootGameObjects()
                .SelectMany(root=>root.GetComponentsInChildren<CityBlock>()).Single(b=>b.name=="Maison");
        }
        [TearDown] public void Close()=>EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);

        [Test] public void ShuttersAndSchedule()
        {
            var p=house.design;
            Assert.AreEqual(27,p.Steps(0));
            var data=ShellSettings.Capture(house,p,false);
            var slats=house.GetComponentsInChildren<ArrayModifier>().Single(a=>a.name=="Slats");
            var boxes=data.instances[slats.GetComponent<BlockTransform>()];
            Assert.AreEqual(16*2*12,boxes.Count);
            Assert.AreEqual(.108f,boxes[1].center.y-boxes[0].center.y,.0001f);
            Assert.AreEqual(boxes[0].center.y,boxes[12].center.y,.0001f);
            Assert.Greater(boxes[12].center.x,boxes[0].center.x);
            Assert.AreEqual(16*15,data.parts.Count(x=>x.placement.determinant<0));
            var schedule=house.GetComponentInChildren<FloorLayoutGroup>();
            schedule.totalHeight=20;
            p=FloorLayoutGroup.Resolve(house,p);
            data=ShellSettings.Capture(house,p,false);
            var rows=data.instances[slats.GetComponent<BlockTransform>()];
            Assert.AreEqual(4,rows[96].center.y-rows[0].center.y,.001f);
            Assert.AreEqual(20,p.Height);
        }

        [Test] public void ReferenceUsesResolvedSlotsEvenWhenSourceIsLater()
        {
            var wall=house.GetComponentsInChildren<WallGenerator>().Single(w=>w.edge==WallFace.Front);
            var dest=LayoutTools.Node(wall.transform,"Follower");
            var link=dest.gameObject.AddComponent<ReferenceLayoutGroup>();
            var box=LayoutTools.Node(dest.transform,"Sample");
            var source=LayoutTools.Node(wall.transform,"Source");
            var group=source.gameObject.AddComponent<BlockLayoutGroup>();
            group.mode=Distribution.FixedCount;
            group.count=4;
            group.gap=.2f;
            LayoutTools.Node(source.transform,"Template");
            link.source=group;
            link.first=2;
            link.last=3;
            var cells=ShellSettings.Capture(house,house.design,false).instances[box];
            Assert.AreEqual(2,cells.Count);
            Assert.AreEqual((house.design.width-.6f)/4,cells[0].size.x,.0001f);
            source.transform.SetParent(dest.transform,false);
            Assert.Throws<ArgumentException>(()=>ShellSettings.Capture(house,house.design,false));
        }

        [Test] public void RotationScaleAndLimits()
        {
            var m=ArrayModifier.Step(2,Vector3.right,Vector3.forward*45,Vector3.one*2,Vector3.zero);
            Assert.Less((m.MultiplyPoint3x4(Vector3.right)-new Vector3(2,4,0)).magnitude,.0001f);
            Assert.Throws<ArgumentException>(()=>ArrayModifier.Step(1,Vector3.zero,Vector3.zero,Vector3.zero,Vector3.zero));
            var stairs=house.GetComponentInChildren<FloorGenerator>().GetComponent<ArrayModifier>();
            stairs.maxPitch=.1f;
            var proposal=FloorLayoutGroup.Resolve(house,house.design);
            Assert.Throws<ArgumentException>(()=>proposal.Check());
        }
    }
}
