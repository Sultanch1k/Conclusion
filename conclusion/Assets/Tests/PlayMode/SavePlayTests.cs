using System;
using System.Collections;
using System.IO;
using System.Linq;
using Conclusion.AI;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

// Tests in this assembly never read or write the player's own game.
[SetUpFixture]
public class NoRealSaves
{
    public static bool Ran;
    bool before;
    [OneTimeSetUp] public void Off() { Ran=true; before=SaveFiles.Automatic; SaveFiles.Automatic=false; }
    [OneTimeTearDown] public void Back() => SaveFiles.Automatic=before;
}

public class SavePlayTests
{
    HamletServer host;
    string folder, usual;
    const string Owner=HamletServer.Owner;

    [UnitySetUp] public IEnumerator Load()
    {
        usual=SaveFiles.Folder;
        SaveFiles.Folder=folder=Path.Combine(Path.GetTempPath(),"conclusion-play-"+Guid.NewGuid().ToString("N"));
        SaveFiles.Automatic=true;
        yield return Open();
    }
    [TearDown] public void Drop()
    {
        SaveFiles.Automatic=false;
        SaveFiles.Folder=usual;
        if(Directory.Exists(folder)) Directory.Delete(folder,true);
    }
    IEnumerator Open()
    {
        yield return SceneManager.LoadSceneAsync("MainWorld");
        yield return null;
        host=Object.FindAnyObjectByType<HamletServer>();
        host.player.GetComponent<PlayerView>().enabled=false;
    }
    Relative Man(string id)=>host.family.First(r=>r.id==id);
    WorldSite Site(string n)=>host.sites.First(s=>s.name==n);

    [UnityTest] public IEnumerator TheForestRemembersWhatWasCut()
    {
        var ids=new System.Collections.Generic.List<int>();
        host.Woods.Collect(SiteKind.Timber,Vector3.zero,60,ids);
        WorldSite felled=host.Wild(ids[0]), begun=host.Wild(ids[1]);
        var pile=new Stock(200,20);
        Assert.True(felled.TryReserve("t",Act.Work,out _));
        while(felled.units>0) Assert.True(felled.Extract("t",pile));
        felled.Release("t",Act.Work);
        Assert.True(begun.TryReserve("t",Act.Work,out _));
        Assert.True(begun.Extract("t",pile));
        begun.Release("t",Act.Work);
        int units=begun.units;
        yield return null;
        Assert.IsNull(host.Capture().Problem());
        Assert.True(host.Save(Owner));
        yield return Open();
        Assert.True(host.Restored);
        Assert.AreEqual(1,host.Woods.Felled);
        Assert.True(host.Woods.Gone(ids[0]));
        Assert.AreEqual(units,host.Wild(ids[1]).units);
        // It grows on after the pause, not from the beginning.
        host.Advance(host.Woods.Of(ids[0]).hours*3600+300);
        Assert.False(host.Woods.Gone(ids[0]));
        Assert.AreEqual(host.Woods.Of(ids[0]).units,host.Wild(ids[0]).units);
    }

    [UnityTest] public IEnumerator BuildingsComeBack()
    {
        var rule=host.farm.build.list.First(b=>b.id=="Storage");
        var at=Vector3.zero;
        bool put=false;
        for(int x=-16;x<=16 && !put;x+=2) for(int z=-8;z<=2 && !put;z+=2)
        {
            at=new Vector3(x,0,z);
            host.player.enabled=false;
            host.player.transform.position=at+new Vector3(0,.05f,-4);
            host.player.enabled=true;
            Physics.SyncTransforms();
            put=host.Build(Owner,"Storage",at,0)==null;
        }
        Assert.True(put);
        host.Stack(host.Buildings.Last(),host.Store,1,int.MaxValue);
        while(!host.Buildings.All(b=>b.Ready)) host.Advance(600);
        int all=host.Buildings.Count;
        host.Store.Add(Item.Stone,20*(host.Store.Capacity-host.Store.Used));
        int stone=host.Store[Item.Stone], room=host.Store.Capacity;
        Assert.True(host.Save(Owner));
        yield return Open();
        Assert.True(host.Restored);
        Assert.AreEqual(room,host.Store.Capacity);
        Assert.AreEqual(stone,host.Store[Item.Stone]);
        Assert.AreEqual(all,host.Buildings.Count);
        var b=host.Buildings.Single(x=>x.Rule.id=="Storage");
        Assert.True(b.Ready);
        Assert.Less(Vector3.Distance(at,b.transform.position),.01f);
        Assert.True(host.sites.Contains(b.Site));
    }

    [UnityTest] public IEnumerator TheWorldComesBack()
    {
        Assert.False(host.Restored);
        // Field 1 grows, the workshop is busy, a tree is felled, a boar lies in the forest, one is hurt.
        host.Bag.Add(Item.Hide,3);
        host.Store.Take(Item.Wood,4);
        Assert.True(host.Fields[0].Plot.Begin(true,host.Store));
        Assert.True(host.Fields[0].Plot.Work(host.Seconds,1e6,host.Store,1));
        Assert.True(host.Shop.Start(host.Store,host.farm.recipes[1],host.Seconds));
        var tree=Site("Timber 11");
        var pile=new Stock(200,20);
        Assert.True(tree.TryReserve("t",Act.Work,out _));
        while(tree.units>0) Assert.True(tree.Extract("t",pile));
        tree.Release("t",Act.Work);
        host.wild[0].Wound(1000,true);
        host.wild[1].Wound(30,true);
        host.Harm(35,null);
        Assert.True(host.Command(Owner,Man("Остап"),"Stone"));
        Assert.True(host.Command(Owner,Man("Оксана"),"Follow"));
        host.Equip(Owner,Item.Hide);
        host.player.enabled=false;
        host.player.transform.position=new Vector3(3,.05f,-5);
        host.player.enabled=true;
        yield return null;
        var a=host.Capture();
        Assert.True(host.Save(Owner));

        yield return Open();
        Assert.True(host.Restored);
        var b=host.Capture();
        Assert.AreEqual(a.worldId,b.worldId);
        Assert.AreEqual(a.seconds,b.seconds,200);
        Assert.AreEqual(3,host.Bag[Item.Hide]);
        Assert.AreEqual(Item.Hide,host.InHand);
        foreach(var i in new[]{Item.Wood,Item.Seeds,Item.Bow,Item.Arrow}) Assert.AreEqual(Of(a.store,i),host.Store[i],1,i.ToString());
        Assert.AreEqual(Phase.Growing,host.Fields[0].Plot.Stage);
        Assert.AreEqual(a.plots[0].ripeAt,b.plots[0].ripeAt,.001);
        Assert.True(host.Shop.Busy);
        Assert.AreEqual(Item.Board,host.Shop.Current.product);
        Assert.AreEqual(a.craft.finish,b.craft.finish,.001);
        Assert.AreEqual(0,Site("Timber 11").units);
        Assert.False(Site("Timber 11").transform.Find("Fir").gameObject.activeSelf);
        Assert.False(host.wild[0].Alive);
        Assert.AreEqual(8,host.wild[0].Loot);
        Assert.AreEqual(70,host.wild[1].Health,.01f);
        Assert.AreEqual(65,host.Health,1);
        Assert.Less(Vector3.Distance(new Vector3(3,0,-5),host.player.transform.position),.6f);
        Assert.AreEqual(SiteKind.Stone,Man("Остап").job);
        Assert.AreEqual("Follow",Man("Оксана").Brain.Orders.Get(Kind.Situational)?.TargetId);
        foreach(var p in a.family)
        {
            var r=Man(p.id);
            Assert.AreEqual(p.energy,r.State.Energy,1);
            Assert.AreEqual(p.satiety,r.State.Satiety,1);
            Assert.Less(Vector3.Distance(p.at,r.transform.position),1.5f);
        }
        // Life goes on after loading.
        double was=host.Seconds;
        yield return new WaitForSeconds(2);
        Assert.Greater(host.Seconds,was+100);
        Assert.AreNotEqual(Act.None,Man("Остап").Brain.Current);
    }

    [UnityTest] public IEnumerator AFallenHeroIsStillRescued()
    {
        Assert.True(NoRealSaves.Ran,"Saving must be off for the other tests");
        host.Harm(1000,null);
        Assert.True(host.Downed);
        yield return new WaitForSeconds(1);
        Assert.True(host.Save(Owner));
        yield return Open();
        Assert.True(host.Downed);
        for(float end=Time.time+40;host.Downed;) { Assert.Less(Time.time,end); yield return null; }
        Assert.Greater(host.Health,0);
        foreach(var r in host.family) Assert.IsNull(r.Brain.Orders.Get(Kind.Situational));
    }
    static int Of(Amount[] list,Item i)=>(int)list.FirstOrDefault(x=>x.item==i.ToString()).n;

    [UnityTest] public IEnumerator SleepAndMarketSurvive()
    {
        var man=Man("Остап");
        host.player.enabled=false;
        host.player.transform.position=host.trader.access.position+Vector3.up*.03f;
        host.player.enabled=true;
        Physics.SyncTransforms();
        int wood=Array.FindIndex(host.marketConfig.goods,g=>g.item==Item.Wood);
        host.Bag.Add(Item.Wood,10);
        Assert.IsNull(host.Trade(Owner,wood,false,5,host.Market.Revision));
        int cash=host.Market.Cash, left=host.Market.Remaining(wood,false), coins=host.Bag[Item.Coin];
        Assert.True(host.Command(Owner,man,"Sleep"));
        for(float end=Time.time+25;man.State.ActivityMode!=NPCActivityMode.Sleeping;) { Assert.Less(Time.time,end); yield return null; }
        // The trade asked for a save by itself, a few seconds later.
        for(float end=Time.time+8;host.SavedAt==null;) { Assert.Less(Time.time,end); yield return null; }
        Assert.True(host.Save(Owner));
        yield return Open();
        Assert.AreEqual((cash,left,coins),(host.Market.Cash,host.Market.Remaining(wood,false),host.Bag[Item.Coin]));
        Assert.True(host.HasSold);
        man=Man("Остап");
        for(float end=Time.time+8;man.State.ActivityMode!=NPCActivityMode.Sleeping;) { Assert.Less(Time.time,end,man.Problem); yield return null; }
    }

    [UnityTest] public IEnumerator NewGameStartsOver()
    {
        host.Bag.Add(Item.Hide,2);
        Assert.False(host.Save("other"));
        Assert.True(host.Save(Owner));
        Assert.False(host.NewGame("other"));
        Assert.True(host.NewGame(Owner));
        yield return null;
        yield return null;
        yield return null;
        host=Object.FindAnyObjectByType<HamletServer>();
        Assert.False(host.Restored);
        Assert.AreEqual(0,host.Bag[Item.Hide]);
        Assert.True(Directory.Exists(Path.Combine(folder,"Previous")));
    }
}
