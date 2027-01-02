using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Conclusion.AI;
using Conclusion.World;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

// Block 37: what is built is carried there, relatives help, the house takes the yard in, and every tree can be felled.
public class HomePlayTests : WirePlay
{
    const string Owner=HamletServer.Owner;
    const byte Settle=12, Build=15, Demolish=16, Bring=34;
    Buildable Rule(string id)=>host.farm.build.list.First(b=>b.id==id);
    void Stand(Vector3 at)
    {
        host.player.enabled=false;
        host.player.transform.position=host.land.Rest(at)+Vector3.up*.05f;
        host.player.enabled=true;
        Physics.SyncTransforms();
    }
    void Hours(Func<bool> done,string what) { for(int i=0;i<900 && !done();i++) host.Advance(600); Assert.True(done(),what); }
    void Give(IEnumerable<Price> cost) { foreach(var p in cost) host.Store.Add(p.item,p.n); }
    // A lot of one's own, as a new player begins.
    IEnumerator Own()
    {
        Link.Close();
        yield return Until(()=>!Link.Current && !GameObject.Find("Link"),5);
        HamletServer.Chosen=new Beginning{side=host.land.lots[0].side,lot=0};
        yield return Load();
        Assert.AreEqual(0,host.HomeLot);
        host.Store.Grow(2000);
    }
    // Marks the first free place of the lot. Nothing is in the backpack, so nothing begins.
    IEnumerator Mark(string id)
    {
        var rule=Rule(id);
        var c=host.HomeLot<0?Vector3.zero:new Vector3(host.land.lots[host.HomeLot].at.x,0,host.land.lots[host.HomeLot].at.y);
        for(int x=-16;x<=16;x+=2) for(int z=-14;z<=14;z+=2)
        {
            var at=c+new Vector3(x,0,z);
            Stand(at+Vector3.back*(rule.size.z/2+1.6f));
            if(host.CheckPlace(rule,at,0)!=null) continue;
            Assert.IsNull(host.Build(Owner,id,at,0),id);
            yield return null;
            yield break;
        }
        Assert.Fail("No room for "+id);
    }
    IEnumerator Raise(string id)
    {
        Give(Rule(id).Cost);
        yield return Mark(id);
        var b=host.Buildings.Last();
        Fill(b);
        Hours(()=>b.Ready,id);
        yield return null;
    }

    [UnityTest] public IEnumerator MaterialsComeInPartsOutOfTheBackpack()
    {
        host.Bag.Take(Item.Wood,host.Bag[Item.Wood]);
        host.Store.Add(Item.Wood,50);
        int home=host.Store[Item.Wood];
        yield return Mark("Storage");
        var b=host.Buildings.Last();
        Assert.True(b.Planned); Assert.AreEqual(30,b.Lacks(Item.Wood)); Assert.AreEqual(home,host.Store[Item.Wood]);
        Assert.True(b.GetComponent<BoxCollider>().isTrigger); Assert.IsNull(b.GetComponent<NavMeshObstacle>(),"People walk over a mark");
        host.Advance(3600*8);
        Assert.False(b.Ready,"Nothing grows out of nothing");
        Assert.IsNotNull(host.Supply(Owner,b));
        host.Bag.Add(Item.Wood,12);
        Assert.AreEqual(b.transform,host.Nearby(),"E brings it");
        host.Interact(Owner,host.Nearby());
        Assert.AreEqual(18,b.Lacks(Item.Wood)); Assert.AreEqual(0,host.Bag[Item.Wood]); Assert.True(b.Planned);
        // It lives through a save, half full as it is.
        var d=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(host.Capture()));
        Assert.IsNull(d.Problem());
        var x=d.buildings.Single(k=>k.id==b.name);
        Assert.True(x.planned); Assert.AreEqual(18,x.owed.Single().n);
        // A mark that is given up gives everything back.
        home=host.Store[Item.Wood];
        Assert.IsNull(host.Demolish(Owner,b));
        Assert.AreEqual(home+12,host.Store[Item.Wood]);
        yield return Mark("Storage");
        b=host.Buildings.Last();
        host.Bag.Add(Item.Wood,40);
        Assert.IsNull(host.Supply(Owner,b));
        Assert.AreEqual(10,host.Bag[Item.Wood],"No more than it needs");
        Assert.False(b.Waits); Assert.False(b.GetComponent<BoxCollider>().isTrigger); Assert.True(b.GetComponent<NavMeshObstacle>());
        Hours(()=>b.Ready,"the store");
    }

    [UnityTest] public IEnumerator WallsWaitUntilTheHeroStepsAside()
    {
        yield return Mark("Storage");
        var b=host.Buildings.Last();
        Stand(b.transform.position);
        host.Bag.Add(Item.Wood,40);
        Assert.IsNull(host.Supply(Owner,b));
        host.Advance(60);
        Assert.True(b.Planned,"He stands inside"); Assert.AreEqual(0,b.Owed.Count);
        Stand(b.transform.position-b.transform.forward*(b.Rule.size.z/2+1.6f));
        host.Advance(60);
        Assert.False(b.Planned);
    }

    [UnityTest] public IEnumerator RelativesFindMakeAndCarryWhatIsMissing()
    {
        var r=host.family[0];
        host.Store.Take(Item.Board,host.Store[Item.Board]);
        host.Store.Take(Item.Wood,host.Store[Item.Wood]);
        Assert.False(host.Command(Owner,r,"Supply"),"Nothing waits for anybody");
        yield return Mark("Bench");
        var b=host.Buildings.Last();
        Assert.IsInstanceOf<GatherTarget>(host.Chore(r,out var why),why);
        host.Store.Add(Item.Wood,40);
        Assert.IsInstanceOf<MakeTarget>(host.Chore(r,out why),why);
        foreach(var p in b.Rule.Cost) host.Store.Add(p.item,p.n);
        Assert.IsInstanceOf<HaulTarget>(host.Chore(r,out why),why);
        var job=r.job;
        int boards=host.Store[Item.Board];
        Assert.True(host.Command(Owner,r,"Supply"));
        Assert.AreEqual(SiteKind.Supply,r.job);
        Assert.IsNull(host.Capture().Problem());
        Time.timeScale=6;
        yield return Until(()=>!b.Waits,40);
        Time.timeScale=1;
        Assert.False(b.Waits,r.Problem+" "+host.StateOf(r));
        Assert.Less(host.Store[Item.Board],boards);
        host.Advance(60);
        Assert.AreEqual(job,r.job,"Back to the old work");
        // What is sold only on the market is said aloud.
        b.Owe(new[]{new Price(Item.Glass,2)});
        Assert.IsNull(host.Chore(r,out why)); Assert.That(why,Does.Contain("скло").IgnoreCase);
        b.Owe(Array.Empty<Price>());
    }

    [UnityTest] public IEnumerator TheHouseTakesTheYardInAndOpensNewThings()
    {
        yield return Own();
        var home=host.Buildings.Single(b=>b.Lot==0 && b.Rule.id=="House");
        Assert.AreEqual(1,host.MyHouse);
        Stand(home.transform.position-home.transform.forward*6);
        Assert.IsNotNull(host.Locked(Rule("Shop").house)); Assert.IsNull(host.Locked(Rule("Forge").house));
        Assert.That(host.CheckPlace(Rule("Shop"),home.transform.position+Vector3.right*9,0),Does.Contain("2"));
        string Front() { Stand(home.transform.position-home.transform.forward*5.2f); return host.Improve(Owner,home); }
        if(!host.Has("Bench") || !host.Has("Oven")) Assert.That(Front(),Does.Contain("Ще не збудовано"));
        foreach(var id in new[]{"Bench","Oven"}) if(!host.Has(id)) yield return Raise(id);
        for(int level=2;level<=4;level++)
        {
            foreach(var id in home.Next.takes) if(!host.Has(id)) yield return Raise(id);
            var yard=home.Next.takes.ToDictionary(id=>id,id=>host.Buildings.Count(b=>b.Lot==0 && b.Rule.id==id));
            var takes=home.Next.takes;
            Give(home.Next.cost);
            Assert.IsNull(Front(),"level "+level);
            Assert.IsNotNull(host.Demolish(Owner,home));
            Fill(home);
            Hours(()=>home.Level==level-1,"level "+level);
            yield return null;
            Assert.AreEqual(level,host.MyHouse);
            foreach(var (id,n) in yard) Assert.AreEqual(Mathf.Max(0,n-1),host.Buildings.Count(b=>b.Lot==0 && b.Rule.id==id),id+" left the yard");
        }
        Assert.IsNull(home.Next);
        Assert.IsNull(host.Locked(Rule("School").house));
        // Every workshop stands in the room as a thing of its own, and one has to come up to it.
        var made=new[]{SiteKind.Bench,SiteKind.Oven,SiteKind.Trestle,SiteKind.Forge,SiteKind.Kiln,SiteKind.Brew};
        Assert.True(home.House.Loft,"The palace has an upper room");
        Assert.AreEqual(0,home.Rooms.Count,"There was room for all of them");
        var stood=new List<Building>();
        foreach(var k in made)
        {
            var b=host.Buildings.Single(x=>x.Lot==0 && x.Rule.id.StartsWith("Room") && x.Site.kind==k);
            stood.Add(b);
            Assert.True(home.House.Inside(b.transform.position),k+" is under the roof");
            Assert.IsNotNull(host.Demolish(Owner,b));
            Put(b.Site.access.position);
            yield return null;
            Assert.AreEqual(b.Site,host.StationFor(k),k.ToString());
        }
        void Put(Vector3 at) { host.player.enabled=false; host.player.transform.position=at+Vector3.up*.05f; host.player.enabled=true; Physics.SyncTransforms(); }
        // Up the stairs on foot, and a bed can be put there. The family finds the way as well.
        var h=home.House.transform;
        Put(h.TransformPoint(new Vector3(1.05f,0,2.05f)));
        for(int i=0;i<150;i++) { host.player.Move((h.TransformDirection(Vector3.left)*2+Vector3.down*3)*.02f); }
        Assert.Greater(host.player.transform.position.y,2.7f,"The stairs lead up");
        for(int i=0;i<60;i++) host.player.Move((h.TransformDirection(Vector3.back)*2+Vector3.down*3)*.02f);
        Assert.Greater(host.player.transform.position.y,2.7f,"The floor holds");
        yield return null;
        var upper=Vector3.zero;
        for(float x=-2.4f;x<2.6f && upper==Vector3.zero;x+=.2f) for(float z=-1.8f;z<1.8f && upper==Vector3.zero;z+=.2f)
        {
            var spot=h.TransformPoint(new Vector3(x,2.9f,z));
            if((spot-host.player.transform.position).magnitude<host.farm.build.reach && host.CheckPlace(Rule("Bed"),spot,h.eulerAngles.y+180)==null) upper=spot;
        }
        Assert.AreNotEqual(Vector3.zero,upper,"Room for a bed upstairs");
        Give(Rule("Bed").Cost);
        Assert.IsNull(host.Build(Owner,"Bed",upper,h.eulerAngles.y+180));
        var bed=host.Buildings.Last();
        Assert.Greater(bed.transform.position.y,2.7f);
        yield return null;
        var way=new NavMeshPath();
        Assert.True(NavMesh.SamplePosition(h.TransformPoint(new Vector3(1.4f,2.9f,.4f)),out var up,.6f,NavMesh.AllAreas));
        Assert.True(NavMesh.SamplePosition(h.TransformPoint(new Vector3(0,0,-4.5f)),out var yardSpot,1.5f,NavMesh.AllAreas));
        NavMesh.CalculatePath(yardSpot.position,up.position,NavMesh.AllAreas,way);
        Assert.AreEqual(NavMeshPathStatus.PathComplete,way.status,"The family can go upstairs "+string.Join(" ",way.corners.Select(c=>h.InverseTransformPoint(c).ToString("F2")))+" to "+h.InverseTransformPoint(up.position));
        Put(stood[0].Site.access.position);
        yield return null;
        int board=Array.FindIndex(host.farm.recipes,r=>r.product==Item.Board && r.station==SiteKind.Bench);
        host.Bag.Add(Item.Wood,20);
        Assert.True(host.Craft(Owner,board));
        var d=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(host.Capture()));
        Assert.IsNull(d.Problem());
        Assert.True(d.crafts.Any(c=>c.place==home.name+" Bench"),"The queue of the inner bench is kept");
        int have=host.Bag[Item.Board];
        host.Advance(3600*4);
        Assert.Greater(host.Bag[Item.Board],have);
        var back=d.buildings.Single(x=>x.id==home.name+" Bench"); Assert.AreEqual("RoomBench",back.kind);
        Stand(home.transform.position-home.transform.forward*9);
        yield return null;
        Assert.False(host.StationFor(SiteKind.Kiln));
    }

    [UnityTest] public IEnumerator EveryTreeByTheHousesCanBeFelled()
    {
        var land=host.Woods;
        Assert.AreEqual(15419,land.Count);
        int bad=0, tried=0;
        for(int id=6021;id<6114;id++)
        {
            Assert.AreEqual(SiteKind.Timber,land.Of(id).gives,id.ToString());
            if(id%6!=0) continue;
            tried++;
            var at=land.Place(id);
            bool near=false;
            for(int i=0;i<12 && !near;i++)
            {
                var from=at+Quaternion.Euler(0,i*30,0)*Vector3.back*(land.Girth(id)+.5f);
                if(!NavMesh.SamplePosition(from,out var foot,.35f,NavMesh.AllAreas)) continue;
                Stand(foot.position);
                near=host.Nearby() is {} t && t.TryGetComponent<WorldSite>(out var s) && s.Wild==id;
            }
            if(!near) bad++;
        }
        Assert.LessOrEqual(bad,tried/5,"Nearly all of them can be reached");
        Assert.AreEqual(0,Object.FindObjectsByType<Transform>().Count(t=>t.name.StartsWith("Fir_A") && !t.GetComponentInParent<WorldSite>()),"No tree is only a picture");
        yield return null;
    }

    [UnityTest] public IEnumerator AGuestBringsMaterialsToo()
    {
        var a=Guest("anna");
        yield return Until(()=>host.Company.Count==1 && a.IsConnectedClient,10);
        var anna=host.Visitors.Find(v=>v.Id=="anna");
        var middle=new Vector3(host.land.lots[3].at.x,0,host.land.lots[3].at.y);
        IEnumerator Wish(Action<BinaryWriter> fill) { yield return new WaitForSecondsRealtime(.12f); Tell(a,fill,"ask"); yield return new WaitForSecondsRealtime(.35f); }
        Put(anna,host.land.Rest(middle));
        yield return null;
        yield return Wish(w=>{ w.Write(Settle); w.Write((ushort)3); });
        Building Of(string id)=>host.Buildings.LastOrDefault(b=>b.Lot==3 && b.Rule.id==id);
        anna.Bag.Take(Item.Wood,anna.Bag[Item.Wood]);
        anna.Bag.Add(Item.Wood,10);
        for(int x=-10;x<=10 && !Of("Storage");x+=5) for(int z=-6;z<=8 && !Of("Storage");z+=7)
        {
            var at=middle+new Vector3(x,0,z);
            Put(anna,host.land.Rest(at+Vector3.back*3.6f));
            yield return null;
            yield return Wish(w=>{ w.Write(Build); w.Write("Storage"); w.Write(at.x); w.Write(0f); w.Write(at.z); w.Write(0f); });
        }
        var b=Of("Storage");
        Assert.True(b && b.Planned); Assert.AreEqual(20,b.Lacks(Item.Wood));
        Assert.That(JsonUtility.ToJson(host.Survey()),Does.Contain("\"planned\":true"));
        anna.Bag.Add(Item.Wood,30);
        // Somebody else's building is no business of hers.
        yield return Mark("Oven");
        var foreign=host.Buildings.Last();
        yield return Wish(w=>{ w.Write(Bring); w.Write(foreign.name); });
        Assert.True(foreign.Planned); Assert.AreEqual(30,anna.Bag[Item.Wood]);
        yield return Wish(w=>{ w.Write(Bring); w.Write(b.name); });
        Assert.False(b.Waits); Assert.AreEqual(10,anna.Bag[Item.Wood]);
    }
}
