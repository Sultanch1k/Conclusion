using System.Collections;
using System.Linq;
using Conclusion.World;
using Conclusion.AI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class FarmPlayTests
{
    HamletServer host;
    const string Owner=HamletServer.Owner;
    [UnitySetUp] public IEnumerator Load()
    {
        yield return SceneManager.LoadSceneAsync("MainWorld");
        yield return null;
        host=Object.FindAnyObjectByType<HamletServer>();
    }

    [UnityTest] public IEnumerator PlayerGatherTransferAndCraft()
    {
        var controller=host.player;
        var view=controller.GetComponent<PlayerView>();
        view.enabled=false;
        void Approach(WorldSite site)
        {
            controller.enabled=false;
            controller.transform.position=site.access.position+Vector3.up*.03f;
            controller.enabled=true;
            Physics.SyncTransforms();
        }
        Assert.AreEqual(host.farm.normal,host.Speed);
        Assert.AreEqual(50,host.Bag[Item.Coin]);
        Assert.AreEqual(30,host.Store[Item.Wood]);
        Assert.AreEqual(20,host.Bag[Item.Arrow]);
        Assert.False(host.Transfer(Owner,Item.Wood,false,1));
        Assert.False(host.Craft(Owner,1));
        var site=host.sites.First(s=>s.kind==SiteKind.Stone);
        Approach(site);
        int start=site.units;
        host.Interact(Owner,site.transform);
        host.Advance(900/(host.farm.workPace*host.farm.handPace));
        Assert.AreEqual(0,host.Bag[Item.Stone]);
        host.StopWork();
        host.Interact(Owner,site.transform);
        host.Advance((1801/host.farm.noTool-900)/(host.farm.workPace*host.farm.handPace)); // bare hands are slower
        Assert.AreEqual(1,host.Bag[Item.Stone]);
        Assert.AreEqual(start-1,site.units);
        Approach(host.Pantry);
        host.Advance(1);
        Assert.IsNull(host.Work);
        Assert.False(host.Transfer("other",Item.Stone,true,1));
        Assert.True(host.Transfer(Owner,Item.Stone,true,1));
        Assert.False(host.Transfer(Owner,Item.Stone,true,1));
        Assert.AreEqual(1,host.Store[Item.Stone]);
        host.Bag.Add(Item.Wood,2);
        Approach(host.sites.Single(s=>s.kind==SiteKind.Bench));
        Assert.True(host.Craft(Owner,1));
        Assert.False(host.Craft(Owner,1));
        host.Advance(1801/host.farm.workPace+2);
        Assert.AreEqual(1,host.Bag[Item.Board]);
        Assert.AreEqual(0,host.Bag[Item.Wood]);
        Assert.AreEqual(30,host.Store[Item.Wood],"The chest is only for keeping");
        yield return null;
    }

    [UnityTest] public IEnumerator OrdersAndRealPaths()
    {
        var r=host.family[1];
        Assert.Greater(r.State.Energy,70);
        Assert.False(host.Command("stranger",r,"Follow"));
        Assert.False(host.Command(Owner,r,"Reap1"));
        Assert.True(host.Command(Owner,r,"Follow"));
        yield return new WaitForSeconds(.15f);
        Assert.AreEqual(Act.Escort,r.Brain.Current,r.Problem);
        Assert.True(host.Command(Owner,r,"Guard"));
        yield return new WaitForSeconds(.15f);
        Assert.AreEqual(Act.Guard,r.Brain.Current,r.Problem);
        Assert.True(host.Command(Owner,r,"Sow1"));
        float until=Time.realtimeSinceStartup+22;
        while(r.ActiveSite!=host.Fields[1])
        {
            Assert.Less(Time.realtimeSinceStartup,until,r.Problem);
            yield return null;
        }
        Assert.AreEqual(5,host.Store[Item.Seeds]);
        host.Advance(7202/(host.farm.workPace*host.farm.helperPace));
        Assert.AreEqual(Phase.Growing,host.Fields[1].Plot.Stage);
        Assert.True(host.Fields[1].crop.gameObject.activeSelf);
        Assert.IsNull(r.Brain.Orders.Get(Kind.Forced));
        Assert.True(host.Command(Owner,r,"Retreat"));
        yield return new WaitForSeconds(.15f);
        Assert.AreEqual(Act.Retreat,r.Brain.Current,r.Problem);
        Assert.True(host.Command(Owner,r,"Resume"));
        Assert.True(host.Command(Owner,r,"Snare"));
        until=Time.realtimeSinceStartup+30;
        while(!r.ActiveSite || r.ActiveSite.kind!=SiteKind.Snare)
        {
            Assert.Less(Time.realtimeSinceStartup,until,r.Problem);
            yield return null;
        }
        host.Advance(7202/(host.farm.workPace*host.farm.helperPace));
        Assert.Greater(host.Store[Item.Hide],0);
    }

    [UnityTest] public IEnumerator BothPlotsAndOven()
    {
        host.player.GetComponent<PlayerView>().enabled=false;
        void Approach(WorldSite site)
        {
            host.player.enabled=false;
            host.player.transform.position=site.access.position+Vector3.up*.03f;
            host.player.enabled=true;
            Physics.SyncTransforms();
        }
        Assert.AreEqual("У наплічнику бракує насіння",Try(host.Fields[0]));
        string Try(WorldSite f) { host.Bag.Take(Item.Seeds,host.Bag[Item.Seeds]); Approach(f); return host.Interact(Owner,f.transform); }
        host.Bag.Add(Item.Seeds,2*host.farm.seedCost);
        foreach(var field in host.Fields)
        {
            Approach(field);
            Assert.AreEqual("Посів",host.Interact(Owner,field.transform));
            host.Advance(7202/host.farm.workPace);
            Assert.AreEqual(Phase.Growing,field.Plot.Stage);
            Assert.True(field.crop.gameObject.activeSelf);
        }
        Assert.AreEqual(0,host.Bag[Item.Seeds]);
        // Advance the crop clock only. The three-day duration itself is covered in FarmTests.
        foreach(var field in host.Fields)
        {
            field.Plot.Tick(field.Plot.RipeAt);
            Approach(field);
            Assert.AreEqual("Жнива",host.Interact(Owner,field.transform));
            host.Advance(7202/host.farm.workPace);
            Assert.AreEqual(Phase.Empty,field.Plot.Stage);
            Assert.False(field.crop.gameObject.activeSelf);
        }
        Assert.AreEqual(60,host.Bag[Item.Grain]);
        Assert.That(host.Bag[Item.Seeds],Is.InRange(10,20));
        Assert.False(host.Craft(Owner,0));
        Approach(host.sites.Single(s=>s.kind==SiteKind.Oven));
        int food=host.Bag[Item.Food];
        Assert.True(host.Craft(Owner,0));
        host.Advance(901/host.farm.workPace+2);
        Assert.AreEqual(food+1,host.Bag[Item.Food]);
        Assert.AreEqual(58,host.Bag[Item.Grain]);
        yield return null;
    }

    [UnityTest] public IEnumerator TempoAndManualRest()
    {
        var r=host.family[1];
        Assert.AreEqual(host.farm.normal,host.Speed);
        host.Pace(Owner,false,true);
        Assert.AreEqual(host.farm.fast,host.Speed);
        host.Pace(Owner,true,false);
        Assert.AreEqual(host.farm.wait,host.Speed);
        host.Pace(Owner,false,true);
        Assert.AreEqual(host.farm.faster,host.Speed);
        host.SetPace("other",0);
        Assert.AreEqual(host.farm.faster,host.Speed);
        host.SetPace(Owner,0);
        Assert.AreEqual(host.farm.normal,host.Speed);
        Assert.True(host.Command(Owner,r,"Sleep"));
        float until=Time.realtimeSinceStartup+20;
        while(r.State.ActivityMode!=NPCActivityMode.Sleeping)
        {
            Assert.Less(Time.realtimeSinceStartup,until,r.Problem);
            yield return null;
        }
        host.Advance(3600);
        Assert.Greater(r.State.Energy,89);
        Assert.IsNull(r.Brain.Orders.Get(Kind.Situational));
    }
}
