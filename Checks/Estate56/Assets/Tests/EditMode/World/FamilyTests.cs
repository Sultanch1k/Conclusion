using Conclusion.World;
using Conclusion.AI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

public class FamilyTests
{
    [Test] public void SceneReferences()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        var server=Object.FindAnyObjectByType<HamletServer>();
        Assert.AreEqual(2,server.family.Length);
        Assert.NotNull(server.needsConfig);
        Assert.NotNull(server.brainConfig);
        Assert.NotNull(server.player.GetComponent<PlayerView>());
        Assert.AreNotEqual(server.family[0].id,server.family[1].id);
    }

    [Test] public void ExclusiveReservation()
    {
        var g=new GameObject();
        try
        {
            var site=g.AddComponent<WorldSite>();
            site.access=g.transform;
            site.kind=SiteKind.Pantry;
            site.units=1;
            Assert.True(site.TryReserve("a",Act.Eat,out _));
            Assert.False(site.TryReserve("b",Act.Eat,out _));
            site.Release("b",Act.Eat);
            Assert.False(site.TryTakePortion("b"));
            Assert.True(site.TryTakePortion("a"));
            Assert.False(site.TryTakePortion("a"));
            site.Release("a",Act.Eat);
            Assert.False(site.TryReserve("b",Act.Eat,out _));
        }
        finally { Object.DestroyImmediate(g); }
    }
}
