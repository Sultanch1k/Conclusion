using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

// Block 33: every thing is made somewhere and serves something, tools open what bare hands cannot, houses and stores get better on the spot.
public class CraftPlayTests : WirePlay
{
    const string Owner=HamletServer.Owner;
    const byte Settle=12, Make=14, Build=15, Better=28;
    FarmConfig Farm=>host.farm;
    House Home=>House.All.First(h=>h.Lot==-1);
    Vector3 In(float x,float z)=>Home.transform.TransformPoint(new Vector3(x,0,z));
    Buildable Rule(string id)=>Farm.build.list.First(b=>b.id==id);
    int Recipe(Item i,SiteKind at)=>Array.FindIndex(Farm.recipes,r=>r.product==i && r.station==at);
    void Stand(Vector3 at)
    {
        host.player.enabled=false;
        host.player.transform.position=host.land.Rest(at)+Vector3.up*.05f;
        host.player.enabled=true;
        Physics.SyncTransforms();
    }
    void Give(IEnumerable<Price> cost) { foreach(var p in cost) host.Store.Add(p.item,p.n); }
    void Until(Func<bool> done,string what) { for(int i=0;i<600 && !done();i++) host.Advance(600); Assert.True(done(),what); }
    // Puts a building on the first free place of the old yard.
    IEnumerator Raise(string id)
    {
        Give(Rule(id).Cost);
        for(int x=-20;x<=20;x+=2) for(int z=-22;z<=20;z+=2)
        {
            Stand(new Vector3(x,0,z-3.6f));
            if(host.CheckPlace(Rule(id),new Vector3(x,0,z),0)!=null) continue;
            Assert.IsNull(host.Build(Owner,id,new Vector3(x,0,z),0),id);
            var b=host.Buildings.Last();
            Fill(b);
            Until(()=>b.Ready,id);
            yield return null;
            yield break;
        }
        Assert.Fail("No room for "+id);
    }
    IEnumerator Reopen(SaveData data)
    {
        Assert.IsNull(data.Problem());
        Link.Close();
        yield return Until(()=>!Link.Current && !GameObject.Find("Link"),5);
        var folder=Path.Combine(Application.temporaryCachePath,"craft-"+Guid.NewGuid().ToString("N"));
        string usual=SaveFiles.Folder;
        SaveFiles.Automatic=false;
        SaveFiles.Folder=folder;
        new SaveFiles(folder).Write(data);
        SaveFiles.Automatic=true;
        yield return Load();
        SaveFiles.Automatic=false;
        SaveFiles.Folder=usual;
        Assert.True(host.Restored);
        Directory.Delete(folder,true);
    }

    [UnityTest] public IEnumerator NothingIsWithoutAPurpose()
    {
        var kit=Resources.Load<UiKit>("UiKit");
        Assert.AreEqual((int)Item.Count,kit.items.Length);
        var got=Farm.recipes.Select(r=>r.product).Concat(host.sites.Select(s=>s.Product)).Concat(host.Houses.SelectMany(h=>h.Rule.services).Select(s=>s.gives)).ToHashSet();
        if(host.Woods.kinds.Any(k=>k.gives==SiteKind.Oak && k.units>0)) got.Add(Item.Oak);
        if(Farm.build.list.Any(b=>b.kind==SiteKind.Hive)) got.Add(Item.Comb);
        var used=Farm.recipes.SelectMany(FarmConfig.CostOf).Concat(Farm.build.list.SelectMany(b=>b.Cost)).Concat(Farm.build.list.SelectMany(b=>b.steps).SelectMany(s=>s.cost)).Select(p=>p.item).Concat(Gear.Worn).Append(Item.Sickle).Concat(Farm.venues.fare.Concat(Farm.venues.everyday).Select(g=>g.item)).ToHashSet();
        // A horse comes from the fair and from the stables, and he is ridden.
        got.Add(Item.Horse); used.Add(Item.Horse);
        // The crumbs call the fish.
        used.Add(Item.Crumbs); used.Add(Item.Bandage); used.Add(Item.Compost); foreach(var h in host.Houses) foreach(var w in h.Rule.wants) used.Add(w.item);
        // The fish is caught with the rod.
        got.Add(Item.Fish); got.Add(Item.BigFish); used.Add(Item.Rod);
        for(var i=Item.Clay;i<Item.Count;i++)
        {
            Assert.IsNotEmpty(Labels.Name(i)); Assert.IsNotEmpty(Labels.Note(i),i.ToString()); Assert.IsNotNull(kit.Of(i),i.ToString());
            Assert.True(got.Contains(i),"Nobody can get "+i); Assert.True(used.Contains(i) || Meals.Is(i),"Nobody needs "+i);
        }
        foreach(var r in Farm.recipes)
        {
            Assert.True(r.station==SiteKind.Hands || Farm.build.list.Any(b=>b.station && b.kind==r.station),"No place to make "+r.product);
            foreach(var p in FarmConfig.CostOf(r)) Assert.True(p.n>0 && p.item<Item.Count,r.product.ToString());
        }
        foreach(var b in Farm.build.list)
        {
            Assert.True(b.look,b.id); Assert.IsNotNull(kit.Of(b.icon),b.icon);
            foreach(var p in b.Cost) Assert.True(p.n>0 && p.item<Item.Count,b.id);
            foreach(var s in b.steps)
            {
                Assert.True(s.look,s.name); Assert.IsNotNull(kit.Of(s.icon),s.icon); Assert.Greater(s.hours,0); Assert.IsNotEmpty(s.cost);
                Assert.True(s.cost.All(p=>p.n>0 && p.item<Item.Count && p.n<=Farm.stack*Farm.build.estate.chest),s.name);
            }
        }
        foreach(var r in host.Stages.SelectMany(s=>s.rungs)) Assert.True(kit.Of(r.icon) || r.item!=Item.Count && kit.Of(r.item),r.icon);
        Assert.AreEqual(host.sites.Length,host.sites.Select(s=>s.name).Distinct().Count(),"Two places with one name are one in a save file");
        yield break;
    }

    [UnityTest] public IEnumerator ToolsOpenTheGroundAndWearOut()
    {
        OpenEverything();
        foreach(var i in Gear.Worn) host.Bag.Take(i,host.Bag[i]);
        var pit=host.sites.First(s=>s.kind==SiteKind.Clay);
        var vein=host.sites.First(s=>s.kind==SiteKind.Vein && s.Product==Item.Ore);
        Stand(vein.access.position);
        yield return null;
        Assert.AreEqual(vein.transform,host.Nearby());
        Assert.That(host.Interact(Owner,vein.transform),Does.Contain("кайло"));
        Assert.IsNull(host.Work);
        double bare=host.Rate(pit);
        host.Bag.Add(Item.Pick,1);
        double iron=host.Rate(pit);
        host.Bag.Add(Item.SteelPick,1);
        double steel=host.Rate(pit);
        Assert.Less(bare*1.3,iron); Assert.Less(iron*1.3,steel);
        host.Bag.Take(Item.SteelPick,1);
        // Three pieces, and then it is only a piece of metal again.
        int life=Farm.tools.iron, ore=host.Bag[Item.Ore], metal=host.Bag[Item.Ingot];
        try
        {
            Farm.tools.iron=3;
            host.Interact(Owner,vein.transform);
            Assert.AreEqual(vein,host.Work);
            for(int i=0;i<400 && host.Bag[Item.Pick]>0;i++) host.Advance(120);
            Assert.AreEqual(0,host.Bag[Item.Pick]);
            Assert.AreEqual(ore+3,host.Bag[Item.Ore]); Assert.AreEqual(metal+1,host.Bag[Item.Ingot]);
            for(int i=0;i<40;i++) host.Advance(120);
            Assert.AreEqual(ore+3,host.Bag[Item.Ore],"Bare hands take nothing from a deep vein");
            Assert.IsNull(host.Work);
        }
        finally { Farm.tools.iron=life; }
        // At the anvil of the yard a blunt one is made like new for a piece of iron.
        var forge=host.sites.First(s=>s.kind==SiteKind.Forge && s.Lot<0);
        host.Bag.Take(Item.Ingot,host.Bag[Item.Ingot]);
        host.Bag.Add(Item.Pick,1);
        host.Hero.Hone(Item.Pick,.3f);
        Assert.IsNotNull(host.Fix(Owner,Item.Pick),"Too far from the forge");
        Stand(forge.access.position);
        yield return null;
        Assert.IsNotNull(host.Fix(Owner,Item.Pick),"Without iron");
        Assert.AreEqual(.3f,host.Hero.ToolLeft(Item.Pick),.01f);
        host.Bag.Add(Item.Ingot,1);
        Assert.IsNull(host.Fix(Owner,Item.Pick));
        Assert.AreEqual(1,host.Hero.ToolLeft(Item.Pick),.001f);
        Assert.AreEqual(0,host.Bag[Item.Ingot]);
        // Iron is made here and nowhere else.
        foreach(var p in FarmConfig.CostOf(Farm.recipes[Recipe(Item.Ingot,SiteKind.Forge)])) host.Bag.Add(p.item,p.n);
        Assert.True(host.Craft(Owner,Recipe(Item.Ingot,SiteKind.Forge)));
        Until(()=>host.Bag[Item.Ingot]==1,"iron");
    }

    [UnityTest] public IEnumerator TheHouseGrowsAroundWhatStandsInIt()
    {
        OpenEverything();
        yield return Until(()=>host.MyStage==1,2);
        Assert.AreEqual(1,host.MyStage,"The ready homestead has the first step");
        var home=host.Buildings.Single(b=>b.Lot<0 && b.Rule.id=="House");
        int Inside()=>host.Buildings.Count(b=>b.Lot<0 && b!=home && House.Around(b.transform.position)==home.House);
        int things=Inside(), cosy=host.Comfort(-1), room=host.Store.Capacity;
        double pace=host.CraftPace;
        Assert.Greater(things,3);
        Stand(In(0,-5));
        yield return null;
        for(int level=1;level<=3;level++)
        {
            Give(home.Next.cost);
            int boards=host.Store[Item.Board];
            int stone=home.Next.comfort;
            Assert.IsNull(host.Improve(Owner,home));
            Assert.False(home.Improving,"Nothing has been brought yet"); Assert.IsNotNull(host.Improve(Owner,home));
            Fill(home);
            Assert.True(home.Improving); Assert.AreEqual(level-1,home.Level); Assert.AreEqual(things,Inside(),"People live in it during the work");
            Assert.IsNotNull(host.Improve(Owner,home),"One work at a time");
            Until(()=>home.Level==level,"step "+level);
            yield return null;
            yield return null;
            Assert.False(home.Improving);
            Assert.AreEqual(things,Inside()); Assert.AreEqual(cosy+=stone,host.Comfort(-1));
            Assert.True(Physics.Raycast(In(2,-6)+Vector3.up,Home.transform.forward,out var wall,4) && wall.transform.IsChildOf(home.transform),"The new walls are walls");
            Assert.False(Physics.Raycast(In(0,-4.4f)+Vector3.up,Home.transform.forward,3),"And the door is a door");
        }
        Assert.IsNull(home.Next);
        Assert.IsNotNull(host.Improve(Owner,home));

        // The rest of the second step, and what it gives.
        host.Store.Add(Item.Pick,1);
        yield return Raise("Trestle");
        yield return Raise("Kiln");
        yield return Until(()=>host.MyStage==2,2);
        Assert.AreEqual(2,host.MyStage,string.Join(" ",host.Stages[1].rungs.Where(r=>!host.Reached(r)).Select(r=>r.key)));
        Assert.AreEqual(room+host.Stages[1].slots+home.Slots,host.Store.Capacity,"The palace has cellars");
        Assert.Greater(host.CraftPace,pace*1.1);
        yield return Raise("Storage");
        var store=host.Buildings.Last(b=>b.Rule.id=="Storage");
        int before=host.Store.Capacity;
        Give(store.Next.cost);
        Stand(store.transform.position-store.transform.forward*3.5f);
        yield return null;
        Assert.IsNull(host.Improve(Owner,store));
        Fill(store);
        Until(()=>store.Level==1,"the store of brick");
        Assert.AreEqual(before+200,host.Store.Capacity);

        // The same after the game is opened again.
        int places=host.Store.Capacity;
        yield return Reopen(host.Capture());
        home=host.Buildings.Single(b=>b.Lot<0 && b.Rule.id=="House");
        Assert.AreEqual(3,home.Level); Assert.AreEqual("Палац",home.Name);
        Assert.AreEqual(things,Inside()); Assert.AreEqual(2,host.MyStage);
        Assert.AreEqual(places,host.Store.Capacity);
        Assert.AreEqual(1,House.All.Count(h=>h.Lot==-1),"One house, not two");
    }

    [UnityTest] public IEnumerator EveryHomesteadHasClayAndOaksAndAWayIntoTheAdit()
    {
        yield return null;
        yield return null;
        var path=new NavMeshPath();
        void Way(string what,Vector3 a,Vector3 b)
        {
            Assert.True(NavMesh.SamplePosition(host.land.Rest(a),out var from,1.5f,NavMesh.AllAreas),what);
            Assert.True(NavMesh.SamplePosition(b,out var to,.6f,NavMesh.AllAreas),what);
            Assert.True(NavMesh.CalculatePath(from.position,to.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete,what);
        }
        var pits=host.sites.Where(s=>s.kind==SiteKind.Clay).ToArray();
        foreach(var (name,at) in host.land.lots.Select(l=>(l.name,new Vector3(l.at.x,0,l.at.y))).Append(("yard",new Vector3(0,0,2))))
        {
            var pit=pits.OrderBy(s=>(s.transform.position-at).sqrMagnitude).First();
            Assert.Less(Vector3.Distance(pit.transform.position,at),100,name);
            Way(name+" clay",at,pit.access.position);
            var oaks=new List<int>();
            // The one in the pines has the longest way to them.
            host.Woods.Collect(SiteKind.Oak,at,160,oaks);
            Assert.GreaterOrEqual(oaks.Count,6,name);
        }
        var veins=host.sites.Where(s=>s.kind==SiteKind.Vein).ToArray();
        Assert.AreEqual(5,veins.Length);
        foreach(var v in veins)
        {
            Way(v.name,new Vector3(146,0,108),v.access.position);
            Assert.True(House.Around(v.access.position).dark,v.name);
        }
        Assert.AreEqual("Стара штольня",host.land.At(veins[0].transform.position).name);
        // The rock is rock from every side but one.
        var room=House.Around(veins[0].access.position).transform;
        foreach(var way in new[]{Vector3.left,Vector3.right,Vector3.forward}) Assert.True(Physics.RaycastAll(room.position+way*12+Vector3.up,-way,11).Any(h=>h.transform.IsChildOf(room)),way.ToString());
        Assert.False(Physics.Raycast(room.position+Vector3.back*8+Vector3.up*1.4f,Vector3.forward,5),"The entrance is open");
    }

    [UnityTest] public IEnumerator AnOldOakAsksForSteel()
    {
        foreach(var i in Gear.Worn) host.Bag.Take(i,host.Bag[i]);
        host.Bag.Add(Item.Axe,1);
        var near=new List<int>();
        host.Woods.Collect(SiteKind.Oak,new Vector3(58,0,-42),80,near);
        int id=-1;
        foreach(int i in near)
        {
            if(!NavMesh.SamplePosition(host.Woods.Place(i)+Vector3.back*(host.Woods.Girth(i)+.5f),out var foot,.4f,NavMesh.AllAreas)) continue;
            Stand(foot.position);
            yield return null;
            if(host.Nearby() is {} t && t.TryGetComponent<WorldSite>(out var s) && s.Wild==i) { id=i; break; }
        }
        Assert.GreaterOrEqual(id,0);
        var oak=host.Nearby();
        // An ordinary axe takes only firewood out of it, a steel one whole beams.
        Assert.AreEqual(Item.Wood,Gear.Yield(oak.GetComponent<WorldSite>(),Item.Axe));
        host.Bag.Take(Item.Axe,1);
        Assert.That(host.Interact(Owner,oak),Does.Contain("сокира"));
        host.Bag.Add(Item.Axe,1);
        host.Bag.Add(Item.SteelAxe,1);
        host.Interact(Owner,oak);
        Assert.IsNotNull(host.Work);
        for(int i=0;i<800 && !host.Woods.Gone(id);i++) host.Advance(120);
        Assert.True(host.Woods.Gone(id));
        Assert.AreEqual(6,host.Bag[Item.Oak]);
        Assert.Less(host.Hero.ToolLeft(Item.SteelAxe),1); Assert.AreEqual(1,host.Hero.ToolLeft(Item.Axe),"The better one does the work");
    }

    [UnityTest] public IEnumerator AGuestGrowsHisHomesteadTheSameWay()
    {
        OpenEverything();
        var a=Guest("anna");
        yield return Until(()=>host.Company.Count==1 && a.IsConnectedClient,10);
        var anna=host.Visitors.Find(v=>v.Id=="anna");
        var lot=host.land.lots[3];
        var middle=new Vector3(lot.at.x,0,lot.at.y);
        IEnumerator Wish(Action<BinaryWriter> fill) { yield return new WaitForSecondsRealtime(.12f); Tell(a,fill,"ask"); yield return new WaitForSecondsRealtime(.35f); }
        Put(anna,host.land.Rest(middle));
        yield return null;
        yield return Wish(w=>{ w.Write(Settle); w.Write((ushort)3); });
        var home=host.EstateOf(anna);
        Assert.IsNotNull(home);
        Building Of(string id)=>host.Buildings.LastOrDefault(b=>b.Lot==3 && b.Rule.id==id);
        IEnumerator Erect(string id)
        {
            foreach(var p in Rule(id).Cost) home.Store.Add(p.item,p.n);
            for(int x=-10;x<=10 && !Of(id);x+=5) for(int z=-6;z<=8 && !Of(id);z+=7)
            {
                var at=middle+new Vector3(x,0,z);
                Put(anna,host.land.Rest(at+Vector3.back*3.4f));
                yield return null;
                yield return Wish(w=>{ w.Write(Build); w.Write(id); w.Write(at.x); w.Write(0f); w.Write(at.z); w.Write(0f); });
            }
            Assert.IsNotNull(Of(id),id);
            Fill(Of(id));
            Until(()=>Of(id).Ready,id);
        }
        yield return Erect("Forge");
        var pick=Farm.recipes[Recipe(Item.Pick,SiteKind.Forge)];
        foreach(var p in FarmConfig.CostOf(pick)) anna.Fighter.Bag.Add(p.item,p.n);
        int picks=anna.Fighter.Bag[Item.Pick];
        Put(anna,Of("Forge").Site.access.position);
        yield return null;
        yield return Wish(w=>{ w.Write(Make); w.Write((byte)Recipe(Item.Pick,SiteKind.Forge)); w.Write((byte)1); });
        Assert.True(Of("Forge").Site.Shop.Busy);
        Until(()=>anna.Fighter.Bag[Item.Pick]==picks+1,"her pick");
        yield return Erect("Storage");
        int room=home.Store.Capacity;
        foreach(var p in Of("Storage").Next.cost) home.Store.Add(p.item,p.n);
        yield return Wish(w=>{ w.Write(Better); w.Write(Of("Storage").name); });
        Fill(Of("Storage"));
        Assert.True(Of("Storage").Improving);
        Until(()=>Of("Storage").Level==1,"her store");
        Assert.AreEqual(room+200,home.Store.Capacity);
        yield return new WaitForSecondsRealtime(.7f);
        Assert.That(home.Rungs,Does.Contain("Forge")); Assert.That(home.Rungs,Does.Contain("Pick")); Assert.That(home.Rungs,Does.Contain("Storage2"));
        Assert.That(JsonUtility.ToJson(host.Survey()),Does.Contain("\"level\":1"));
        // Nobody else makes it better for her.
        var data=host.Capture();
        Assert.IsNull(data.Problem());
        Assert.True(data.estates.Single(e=>e.lot==3).rungs.Contains("Forge"));
    }
}
