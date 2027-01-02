using System;
using System.Collections;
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

// The own house: walls and a door, furniture in its place, rest that is worth something, and the same for guests.
public class HousePlayTests : WirePlay
{
    const string Owner=HamletServer.Owner;
    House Home=>House.All.First(h=>h.Lot==-1);
    Vector3 In(float x,float z)=>Home.transform.TransformPoint(new Vector3(x,0,z));
    Buildable Rule(string id)=>host.farm.build.list.First(b=>b.id==id);
    Building Of(string id)=>host.Buildings.LastOrDefault(b=>b.Lot<0 && b.Rule.id==id);
    WorldSite Site(string id)=>Of(id).Site;
    void Stand(Vector3 at)
    {
        host.player.enabled=false;
        host.player.transform.position=at+Vector3.up*.05f;
        host.player.enabled=true;
        Physics.SyncTransforms();
    }
    void Stock(params (Item i,int n)[] all) { foreach(var (i,n) in all) host.Store.Add(i,n); }
    Building Make(string id,float x,float z,float turn=0)
    {
        Assert.IsNull(host.Build(Owner,id,In(x,z),turn),id);
        var b=Of(id);
        Fill(b);
        for(int i=0;i<200 && !b.Ready;i++) host.Advance(600);
        Assert.True(b.Ready,id);
        return b;
    }
    IEnumerator Reopen(SaveData data)
    {
        Assert.IsNull(data.Problem());
        Link.Close();
        yield return Until(()=>!Link.Current && !GameObject.Find("Link"),5);
        var folder=Path.Combine(Application.temporaryCachePath,"house-"+Guid.NewGuid().ToString("N"));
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
    static IEnumerator Wait(float s) { for(float end=Time.time+s;Time.time<end;) yield return null; }

    [UnityTest] public IEnumerator WallsStopAndTheDoorLetsIn()
    {
        Assert.AreEqual(3,host.Buildings.Count(b=>b.Rule.id=="Bed" && House.Around(b.transform.position)));
        // Straight on through the door.
        Stand(In(0,-5));
        for(int i=0;i<240 && !Home.Inside(host.player.transform.position);i++) { host.player.Move(Home.transform.forward*.05f); if(i%4==0) yield return null; }
        Assert.True(Home.Inside(host.player.transform.position),"In at the door");
        yield return Wait(.6f);
        Assert.Greater(Home.Ajar,.5f);
        // A step to the side there is only the wall, outside and inside.
        Stand(In(2,-5));
        for(int i=0;i<120;i++) host.player.Move(Home.transform.forward*.05f);
        Assert.False(Home.Inside(host.player.transform.position));
        Stand(In(0,.2f));
        for(int i=0;i<200;i++) host.player.Move(Home.transform.right*.05f);
        Assert.True(Home.Inside(host.player.transform.position),"Out only by the door");
        // Relatives find the same way.
        yield return null;
        var path=new NavMeshPath();
        foreach(var b in host.Buildings.Where(b=>b.Rule.id=="Bed"))
        {
            Assert.True(NavMesh.SamplePosition(In(0,-6),out var from,1,NavMesh.AllAreas));
            Assert.True(NavMesh.SamplePosition(b.Site.access.position,out var to,.5f,NavMesh.AllAreas),b.name);
            NavMesh.CalculatePath(from.position,to.position,NavMesh.AllAreas,path);
            Assert.AreEqual(NavMeshPathStatus.PathComplete,path.status,b.name);
            Assert.False(NavMesh.Raycast(In(0,-3.6f),In(0,-1.6f),out _,NavMesh.AllAreas),"The doorway is open");
            Assert.True(NavMesh.Raycast(In(2,-3.6f),In(2,-1.2f),out _,NavMesh.AllAreas),"The wall is closed");
        }
        yield return Wait(1.4f);
        Stand(In(0,-9));
        yield return Wait(1.5f);
        Assert.Less(Home.Ajar,.5f,"It closes behind us");
    }

    [UnityTest] public IEnumerator FurnitureKnowsItsPlaceMovesAndGivesBack()
    {
        Stock((Item.Board,60),(Item.Stone,60),(Item.Leather,6),(Item.Hide,6),(Item.Ingot,3));
        Stand(In(0,-1));
        yield return null;
        Assert.IsNotNull(host.CheckPlace(Rule("Table"),In(0,-7),0),"A table does not stand in the yard");
        Assert.IsNotNull(host.CheckPlace(Rule("Storage"),In(0,0),0),"A store does not stand in the room");
        Assert.AreEqual("Затулить двері",host.CheckPlace(Rule("Trunk"),In(0,-1.9f),0));
        Assert.IsNotNull(host.CheckPlace(Rule("Hearth"),In(-3.6f,1.75f),0),"Not through the wall");
        Assert.IsNotNull(host.CheckPlace(Rule("Cupboard"),In(-.15f,1.75f),0),"Not on the table");
        int cosy=host.Comfort(-1), room=host.Store.Capacity;
        var trunk=Make("Trunk",3.4f,0,90);
        Assert.AreEqual(room+25,host.Store.Capacity);
        Assert.AreEqual(cosy+8,host.Comfort(-1));
        // A rug may lie under everything else.
        Make("Rug",.1f,.6f);
        Assert.AreEqual(cosy+20,host.Comfort(-1));
        int boards=host.Store[Item.Board];
        Assert.IsNotNull(host.Shift(Owner,trunk,In(-2.65f,-1.94f),0),"There is a bed");
        Assert.AreEqual(0,Vector3.Distance(trunk.transform.position,In(3.4f,0)),.01f);
        Assert.IsNull(host.Shift(Owner,trunk,In(-3.4f,.2f),270));
        Assert.AreEqual(0,Vector3.Distance(trunk.transform.position,In(-3.4f,.2f)),.4f);
        Assert.AreEqual(boards,host.Store[Item.Board],"Moving is free");
        Assert.True(host.IsPantry(trunk.transform));
        // A house with people and things in it is not taken down, the furniture is.
        Assert.IsNull(host.Demolish(Owner,trunk));
        Assert.AreEqual(room,host.Store.Capacity);
        Assert.AreEqual(cosy+12,host.Comfort(-1));
    }

    [UnityTest] public IEnumerator RestAndDinnerMakeTheHandsQuicker()
    {
        host.Bag.Take(Item.Food,host.Bag[Item.Food]);
        var seat=Site("Seat");
        Stand(seat.access.position);
        yield return null;
        Assert.False(host.Dines(seat),"The food is in the chest");
        host.Bag.Add(Item.Food,4);
        Assert.True(host.Dines(seat));
        int food=host.Bag[Item.Food];
        Assert.AreEqual("Смачного!",host.Interact(Owner,seat.transform));
        Assert.AreEqual(seat,host.Hero.Seat);
        yield return Wait(.4f);
        Assert.AreEqual(VillagerPose.Motion.Dine,host.player.GetComponent<VillagerPose>().Current);
        yield return Wait(host.farm.comfort.eating+.5f);
        Assert.LessOrEqual(host.Bag[Item.Food],food-host.farm.comfort.meal);
        Assert.Greater(host.Hero.Full,500);
        Assert.Greater(host.Hero.Fresh,250);
        Assert.Greater(host.Vigour(host.Hero),1.25);
        Assert.AreEqual(VillagerPose.Motion.Sit,host.player.GetComponent<VillagerPose>().Current);
        Assert.False(host.Dines(seat),"Full for now");
        // Any step gets him up, and the strength stays.
        host.MoveIntent(Owner,Vector3.back,false);
        yield return null;
        yield return null;
        Assert.IsNull(host.Hero.Seat);
        Assert.IsNull(seat.Occupant);
        Assert.Greater(host.Hero.Fresh,250);
        // Saved with the world.
        var data=host.Capture();
        Assert.IsNull(data.Problem());
        Assert.Greater(data.hero.fresh,200);
        Assert.Greater(data.hero.full,400);
        Assert.True(data.furnished);
    }

    // With friends about, the clock is the same for all. One sleeper hurries nobody and does not have to wait for the morning.
    [UnityTest] public IEnumerator OneSleeperHurriesNobodyButAllTogetherDo()
    {
        var g=Guest("ivan");
        yield return Until(()=>host.Company.Count==1 && g.IsConnectedClient,8);
        yield return new WaitForSecondsRealtime(.3f);
        var v=host.Visitors.Find(x=>x.Id=="ivan");
        for(int i=0;i<60 && (host.Seconds/3600+8)%24<21;i++) host.Advance(1200);
        host.SetPace(Owner,2); host.Pace(Owner,true,false);
        Assert.AreEqual(host.farm.normal,host.Speed,"A host with friends cannot hurry the clock");
        var beds=host.Buildings.Where(b=>b.Rule.id=="Bed").Select(b=>b.Site).ToArray();
        var bed=beds.First(b=>b.CanReserve(Owner,Act.Sleep,out _));
        Stand(bed.access.position);
        yield return null;
        host.Interact(Owner,bed.transform);
        yield return Wait(2.6f);
        Assert.AreEqual(1,host.Abed); Assert.AreEqual(2,host.Playing); Assert.False(host.Slumbers); Assert.AreEqual(host.farm.normal,host.Speed);
        yield return Until(()=>host.Hero.Fresh>0,8);
        Assert.Greater(host.Hero.Fresh,0,"He has slept well in some seconds and may get up");
        var other=beds.First(b=>b!=bed && b.CanReserve(v.Fighter.Key,Act.Sleep,out _));
        Put(v,other.access.position);
        host.Settle(v.Fighter,other);
        yield return Until(()=>host.Slumbers,5);
        Assert.True(host.Slumbers); Assert.AreEqual(host.farm.comfort.night,host.Speed);
        host.StandUp(v.Fighter);
        yield return Until(()=>!host.Slumbers,2);
        Assert.False(host.Slumbers,"Somebody is up again"); Assert.AreEqual(host.farm.normal,host.Speed);
    }

    [UnityTest] public IEnumerator TheNightPassesWhileTheOnlyPlayerSleeps()
    {
        Link.Close();
        yield return Until(()=>!Link.Current,5);
        for(int i=0;i<60 && (host.Seconds/3600+8)%24<21;i++) host.Advance(1200);
        var bed=host.Buildings.First(b=>b.Rule.id=="Bed" && b.Site.CanReserve(Owner,Act.Sleep,out _)).Site;
        Stand(bed.access.position);
        yield return null;
        host.Interact(Owner,bed.transform);
        Assert.AreEqual(bed,host.Hero.Seat);
        yield return Wait(2.4f);
        Assert.True(host.Slumbers);
        double before=host.Seconds;
        yield return Until(()=>!host.Slumbers,40);
        Assert.False(host.Slumbers);
        Assert.AreEqual(6,(host.Seconds/3600+8)%24,.6f,"He wakes at dawn, not at noon");
        Assert.Greater(host.Seconds,before+3600*6);
        Assert.AreEqual(bed,host.Hero.Seat,"Until he gets up himself");
        host.Interact(Owner,bed.transform);
        Assert.IsNull(host.Hero.Seat);
    }

    [UnityTest] public IEnumerator AnOldWorldGetsItsBedsOnce()
    {
        var data=host.Capture();
        data.furnished=false;
        data.buildings=data.buildings.Where(x=>x.kind is not ("Bed" or "Table" or "Seat")).ToArray();
        yield return Reopen(data);
        Assert.AreEqual(3,host.Buildings.Count(b=>b.Rule.id=="Bed"));
        yield return Reopen(host.Capture());
        Assert.AreEqual(3,host.Buildings.Count(b=>b.Rule.id=="Bed"),"Nothing twice after a load");
        Assert.AreEqual(1,host.Buildings.Count(b=>b.Rule.id=="Table"));
    }

    // ---------------------------------------------------------------- guests
    const byte Shift=24;
    string note;
    IEnumerator Wish(NetworkManager g,Action<BinaryWriter> fill)
    {
        yield return new WaitForSecondsRealtime(.12f);
        note=null;
        Tell(g,fill,"ask");
        yield return Until(()=>note!=null,.6f);
    }
    IEnumerator Put(NetworkManager g,string id,Vector3 at,float turn=0) => Wish(g,w=>{ w.Write((byte)15); w.Write(id); w.Write(at.x); w.Write(at.y); w.Write(at.z); w.Write(turn); });

    [UnityTest] public IEnumerator AGuestBuildsHisHouseAndLivesInIt()
    {
        NetworkManager a=Guest("anna"), b=Guest("borys");
        yield return Until(()=>host.Company.Count==2 && a.IsConnectedClient && b.IsConnectedClient,10);
        foreach(var g in new[]{a,b}) g.CustomMessagingManager.RegisterNamedMessageHandler("note",(_,data)=>
        {
            var x=new byte[data.Length-data.Position];
            data.ReadBytesSafe(ref x,x.Length);
            note=new BinaryReader(new MemoryStream(x)).ReadString();
        });
        Visitor anna=host.Visitors.Find(v=>v.Id=="anna"), borys=host.Visitors.Find(v=>v.Id=="borys");
        var mid=new Vector3(host.land.lots[4].at.x,0,host.land.lots[4].at.y);
        Put(anna,mid);
        yield return null;
        yield return Wish(a,w=>{ w.Write((byte)12); w.Write((byte)4); });
        var home=host.EstateOf(anna);
        Assert.IsNotNull(home,note);
        foreach(var (i,n) in new[]{(Item.Wood,90),(Item.Stone,60),(Item.Board,40)}) Assert.True(home.Store.Add(i,n));
        Building House(string id)=>host.Buildings.LastOrDefault(x=>x.Lot==4 && x.Rule.id==id);
        Assert.IsNull(House("House"));
        string why="";
        var rule=Rule("House");
        for(int i=0;i<49 && !House("House");i++)
        {
            var at=mid+new Vector3(i%7*2-6,0,i/7*2-6);
            Put(anna,at+Vector3.back*6);
            yield return null;
            if(home.Store[Item.Wood]<rule.a || home.Store[Item.Stone]<rule.b) { Assert.Fail("Not enough: "+home.Store[Item.Wood]+" wood, "+home.Store[Item.Stone]+" stone of "+home.Store.Capacity); }
            yield return Put(a,"House",at);
            why=note;
        }
        var house=House("House");
        Assert.IsNotNull(house,why);
        Fill(house);
        for(int i=0;i<200 && !house.Ready;i++) host.Advance(600);
        Assert.True(house.Ready);
        var hall=house.House;
        Assert.IsNotNull(hall);
        Assert.AreEqual(4,hall.Lot);
        Vector3 At(float x,float z)=>hall.transform.TransformPoint(new Vector3(x,0,z));
        home.Store.Take(Item.Wood,home.Store[Item.Wood]);
        Assert.True(home.Store.Add(Item.Board,20));
        Put(anna,At(0,0));
        yield return null;
        yield return Put(a,"Seat",At(-2,2),0);
        var seat=House("Seat");
        Assert.IsNotNull(seat,note);
        Fill(seat);
        for(int i=0;i<100 && !seat.Ready;i++) host.Advance(600);
        // Somebody else may sit, but not move the furniture.
        Put(borys,At(-1,0));
        yield return null;
        var was=seat.transform.position;
        yield return Wish(b,w=>{ w.Write(Shift); w.Write(seat.name); var p=At(2,2); w.Write(p.x); w.Write(p.y); w.Write(p.z); w.Write(0f); });
        Assert.AreEqual(was,seat.transform.position);
        yield return Wish(a,w=>{ w.Write(Shift); w.Write(seat.name); var p=At(2,2); w.Write(p.x); w.Write(p.y); w.Write(p.z); w.Write(0f); });
        Assert.AreEqual(0,Vector3.Distance(seat.transform.position,At(2,2)),.4f,note);
        Put(borys,seat.Site.access.position);
        yield return null;
        yield return Wish(b,w=>{ w.Write((byte)0); w.Write(seat.name); });
        Assert.AreEqual(seat.Site,borys.Fighter.Seat,note);
        yield return Wait(host.farm.comfort.rest+.6f);
        Assert.Greater(borys.Fighter.Fresh,200);
        yield return Wait(.3f);
        Assert.AreEqual(VillagerPose.Motion.Sit,borys.GetComponent<VillagerPose>().Current);
        Assert.IsNull(host.Capture().Problem());
        // Not while somebody lives there.
        yield return Wish(a,w=>{ w.Write((byte)16); w.Write(house.name); });
        Assert.IsNotNull(House("House"),"A furnished house stays");
        b.Shutdown();
        yield return Until(()=>host.Company.Count==1,8);
        Assert.IsNull(seat.Site.Occupant,"Whoever leaves sets the bench free");
    }

    // ---------------------------------------------------------------- what the review of the last block has found
    [UnityTest] public IEnumerator TornArmourStaysTornInAHeap()
    {
        host.Bag.Add(Item.Armour,1);
        Stand(In(0,-9));
        yield return null;
        host.Hero.ArmourLeft=.3f;
        int packs=host.Packs.Count;
        Assert.True(host.Drop(Owner,Item.Armour,1));
        Assert.AreEqual(packs+1,host.Packs.Count);
        var heap=host.Packs.Last();
        Assert.AreEqual(.3f,heap.Wear,.001f);
        Assert.AreEqual(1,host.Hero.ArmourLeft,"The next one is whole");
        var data=host.Capture();
        Assert.IsNull(data.Problem());
        yield return Reopen(data);
        Assert.AreEqual(.3f,host.Packs.Last().Wear,.001f);
    }
}
