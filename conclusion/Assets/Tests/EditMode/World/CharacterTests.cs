using System;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

public class CharacterTests
{
    const string Dir="Assets/Art/Characters/";
    static readonly string[] looks={"Hero","Oksana","Ostap","Mykyta"};
    static CharacterOutfit Outfit(string n)=>AssetDatabase.LoadAssetAtPath<CharacterOutfit>(Dir+"Outfits/"+n+".asset");

    [Test] public void SharedHumanoidAvatarAndClips()
    {
        var avatar=AssetDatabase.LoadAllAssetsAtPath(Dir+"Villager.fbx").OfType<Avatar>().Single();
        Assert.True(avatar.isValid && avatar.isHuman);
        var states=AssetDatabase.LoadAssetAtPath<AnimatorController>(Dir+"Villager.controller").layers[0].stateMachine.states;
        foreach(var m in Enum.GetNames(typeof(VillagerPose.Motion)))
            Assert.NotNull(states.Single(s=>s.state.name==m).state.motion,m);
    }

    [TestCaseSource(nameof(looks))] public void OutfitIsComplete(string look)
    {
        var outfit=Outfit(look);
        var go=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Villager.prefab"));
        try
        {
            var visual=go.GetComponent<CharacterVisual>();
            var parts=outfit.parts.Select(visual.Find).ToArray();
            CollectionAssert.AllItemsAreNotNull(parts);
            Assert.AreEqual(parts.Length,parts.Select(p=>p.slot).Distinct().Count(),"One part per slot");
            foreach(var slot in new[]{WearSlot.Head,WearSlot.Hair,WearSlot.Hands,WearSlot.Shirt,WearSlot.Legs,WearSlot.Feet})
                Assert.True(parts.Any(p=>p.slot==slot),slot.ToString());
            visual.Apply(outfit);
            foreach(var p in visual.wardrobe)
            {
                Assert.AreEqual(parts.Contains(p),p.near.gameObject.activeSelf,p.name);
                if(parts.Contains(p)) CollectionAssert.AllItemsAreNotNull(p.near.sharedMaterials,p.name);
                Assert.Less(p.far.sharedMesh.vertexCount,p.near.sharedMesh.vertexCount,p.name);
            }
            visual.Hold("Tool_Axe");
            Assert.True(visual.Find("Tool_Axe").near.gameObject.activeSelf);
            visual.Hold(null);
            Assert.False(visual.Find("Tool_Axe").near.gameObject.activeSelf);
            long tris=parts.Sum(p=>Enumerable.Range(0,p.near.sharedMesh.subMeshCount).Sum(i=>(long)p.near.sharedMesh.GetIndexCount(i)/3));
            TestContext.WriteLine(look+" triangles "+tris);
        }
        finally { Object.DestroyImmediate(go); }
    }

    [Test] public void SceneActorsKeepLogicAndWearOutfits()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        var host=Object.FindAnyObjectByType<HamletServer>();
        var actors=host.family.Select(r=>r.gameObject).Append(host.player.gameObject).Append(host.trader.gameObject).ToArray();
        CollectionAssert.AreEquivalent(looks,actors.Select(a=>a.GetComponent<VillagerPose>().visual.outfit.name));
        foreach(var a in actors)
        {
            var pose=a.GetComponent<VillagerPose>();
            Assert.False(pose.animator.applyRootMotion);
            Assert.True(pose.figure.IsChildOf(a.transform) && pose.figure!=a.transform);
            Assert.IsEmpty(pose.figure.GetComponentsInChildren<Collider>(true),"The view must not block the simulation");
        }
        Assert.NotNull(host.marketConfig);
        Assert.AreEqual(SiteKind.Merchant,host.trader.kind);
        CollectionAssert.Contains(host.sites,host.trader);
    }
}
