using System.Collections;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class HamletPlayTests
{
    HamletServer server;

    [UnitySetUp] public IEnumerator Load()
    {
        // Exercise the original exhausted spawn only for the sleep regression test.
        void OnLoad(Scene scene,LoadSceneMode mode)
        {
            if(scene.name=="MainWorld" && NUnit.Framework.TestContext.CurrentContext.Test.Name==nameof(WalkEatSleepAndReturn))
                Object.FindAnyObjectByType<HamletServer>().family[1].initialEnergy=24;
        }
        SceneManager.sceneLoaded+=OnLoad;
        try { yield return SceneManager.LoadSceneAsync("MainWorld"); }
        finally { SceneManager.sceneLoaded-=OnLoad; }
        yield return null;
        server=Object.FindAnyObjectByType<HamletServer>();
        Assert.IsNotNull(server);
    }

    [UnityTest] public IEnumerator WalkEatSleepAndReturn()
    {
        var a=server.family[0];
        var b=server.family[1];
        Assert.True(a.Agent.isOnNavMesh && b.Agent.isOnNavMesh);
        Assert.AreEqual(20,server.Pantry.units);
        float start=Time.realtimeSinceStartup;
        while(a.State.ActivityMode!=NPCActivityMode.Working || b.State.ActivityMode!=NPCActivityMode.Sleeping)
        {
            Assert.Less(Time.realtimeSinceStartup-start,35,
                $"{a.Problem} {a.transform.position} {a.Brain.Current}, {b.Problem} {b.transform.position} {b.Brain.Current}");
            yield return null;
        }
        Assert.AreEqual(18,server.Pantry.units);
        Assert.Greater(a.State.Satiety,70);
        Assert.IsTrue(server.sites.Any(s=>s.Occupant==b.id && s.kind==SiteKind.Bed));
        Assert.IsTrue(server.sites.Any(s=>s.Occupant==a.id && s.kind==SiteKind.Berries));
        float peak=0;
        server.Needs.Events.NeedChanged += e =>
        {
            if(e.CharacterId==b.id && e.NeedType==NPCNeedType.Energy) peak=Mathf.Max(peak,e.NewValue);
        };
        server.Advance(7*3600);
        Assert.Greater(a.Collected,0);
        Assert.GreaterOrEqual(peak,server.needsConfig.Thresholds.EnergyTarget);
        Assert.Less(b.State.Energy,peak);
        Assert.IsFalse(server.sites.Any(s=>s.Occupant==b.id && s.kind==SiteKind.Bed));
        start=Time.realtimeSinceStartup;
        while(b.State.ActivityMode!=NPCActivityMode.Working)
        {
            Assert.Less(Time.realtimeSinceStartup-start,30,b.Problem);
            yield return null;
        }
        server.Advance(1050);
        Assert.Greater(b.Collected,0);
    }

    [UnityTest] public IEnumerator InspectNearbyBush()
    {
        var view=server.player.GetComponent<PlayerView>();
        view.enabled=false;
        var from=server.player.transform.position;
        var bush=server.sites.Where(s=>s.kind==SiteKind.Berries)
            .OrderBy(s=>Vector3.Distance(from,s.access.position)).First();
        Assert.AreEqual("Підійдіть ближче",server.Interact(HamletServer.Owner,bush.transform));
        float start=Time.realtimeSinceStartup;
        while(server.Nearby()!=bush.transform)
        {
            Assert.Less(Time.realtimeSinceStartup-start,5);
            server.MoveIntent(HamletServer.Owner,bush.access.position-server.player.transform.position,false);
            yield return null;
        }
        StringAssert.Contains("ресурсу",server.Interact(HamletServer.Owner,bush.transform));
    }

    [UnityTest] public IEnumerator LocalControllerAndCamera()
    {
        var player=server.player;
        var view=player.GetComponent<PlayerView>();
        Assert.AreEqual(Camera.main,view.view);
        var before=player.transform.position;
        var eye=view.view.transform.position;
        view.enabled=false;
        server.MoveIntent("other",Vector3.right,true);
        yield return null;
        Assert.AreEqual(before.x,player.transform.position.x,.01f);
        var start=Time.time;
        while(Time.time-start<.6f)
        {
            server.MoveIntent(HamletServer.Owner,Vector3.right,true);
            yield return null;
        }
        view.enabled=true;
        yield return null;
        yield return null;
        Assert.Greater(player.transform.position.x-before.x,2);
        Assert.Greater(view.view.transform.position.x-eye.x,2);
        Assert.AreEqual("Підійдіть ближче",server.Interact("other",server.Pantry.transform));
    }
}
