using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

// The settlement by the well: five families with a day of their own, work for visitors, needs and a memory of who helped.
public class SettlementPlayTests : WirePlay
{
    const string Owner=HamletServer.Owner;
    FolkRules Rules=>host.farm.folk;
    Neighbour Who(string n)=>host.NeighbourNamed(n);
    // The army in its camp and the town over the river have tests of their own.
    Neighbour[] People=>host.folk.Where(n=>host.HomeOf(n).Rule is {army:false,side:Side.Host}).ToArray();
    FolkHouse[] Homes=>host.Houses.Where(h=>h.Rule is {army:false,side:Side.Host}).ToArray();
    static bool Ours(Component c) { for(var t=c.transform;t;t=t.parent) if(t.name=="Krynychne") return true; return false; }
    FolkHouse Of(string id)=>host.Houses.First(h=>h.Rule.id==id);
    int Service(string home,string id)=>Array.FindIndex(Of(home).Rule.services,s=>s.id==id);
    int Want(string home,Item i)=>Array.FindIndex(Of(home).Rule.wants,w=>w.item==i);
    float Clock=>(float)((host.Seconds/3600+8)%24);
    Item[] All=>Enumerable.Range(0,(int)Item.Count).Select(i=>(Item)i).ToArray();
    void Stand(Vector3 at)
    {
        host.player.enabled=false;
        host.player.transform.position=at+Vector3.up*.05f;
        host.player.enabled=true;
        Physics.SyncTransforms();
    }
    // The clock goes on in short steps, everybody is at once where he should be.
    IEnumerator Hour(float h)
    {
        for(int i=0;i<600 && Mathf.Abs(Mathf.DeltaAngle(Clock*15,h*15))>1.3f;i++) host.Advance(300);
        Stand(new Vector3(300,0,300));
        yield return Until(()=>host.folk.All(n=>!n.isActiveAndEnabled || !n.Seen && n.At==n.Planned(host.Seconds)),5);
        foreach(var n in host.folk) if(n.isActiveAndEnabled) Assert.AreEqual(n.Planned(host.Seconds),n.At,n.called);
    }
    IEnumerator Visit(string who)
    {
        var t=Who(who).transform;
        Stand(t.position+Quaternion.Euler(0,Who(who).At.act==Doing.Stand?t.eulerAngles.y:t.eulerAngles.y+100,0)*Vector3.forward*1.6f);
        yield return Until(()=>Who(who).Seen,5);
        yield return null;
    }

    [UnityTest] public IEnumerator EverybodyHasADayOfHisOwn()
    {
        Assert.AreEqual(10,People.Length);
        Assert.AreEqual(5,Homes.Length);
        foreach(var h in Homes) Assert.AreEqual(2,People.Count(n=>n.home==h.Rule.id),h.Rule.id);
        Assert.AreEqual(10,People.Select(n=>n.called).Distinct().Count());
        Assert.AreEqual(10,People.Select(n=>n.GetComponent<VillagerPose>().visual.outfit).Distinct().Count(),"Ten faces");
        // Twenty days in steps of ten minutes: never two in one place, everybody sleeps before dawn, works by day.
        for(double at=0;at<20*86400;at+=600)
        {
            float hour=(float)((at/3600+8)%24);
            var spots=People.Select(n=>n.Planned(at)).ToArray();
            Assert.False(spots.Any(s=>!s));
            Assert.AreEqual(10,spots.Distinct().Count(),"Hour "+hour+" "+string.Join(", ",spots.Select(s=>s.name)));
            if(hour is >1.9f and <5) Assert.True(spots.All(s=>s.act==Doing.Sleep),"Hour "+hour);
            if(hour is >8 and <11.4f) Assert.AreEqual(Doing.Forge,Who("Гордій").Planned(at).act);
            // Somebody of every family is awake while they are open.
            foreach(var h in Homes) if(hour>=h.Rule.opens && hour<h.Rule.closes) Assert.True(People.Any(n=>n.home==h.Rule.id && n.Planned(at).act!=Doing.Sleep),h.Rule.id+" "+hour);
        }
        foreach(var n in host.folk) for(int i=1;i<n.day.Length;i++) Assert.Greater(n.day[i].from-n.day[i-1].from,.5f,n.called);
        // Every bed and bench belongs to somebody, every talk has another side.
        foreach(var s in Object.FindObjectsByType<Standing>(FindObjectsSortMode.None))
        {
            Assert.AreEqual(s.act is Doing.Sleep or Doing.Sit or Doing.Dine or Doing.Talk or Doing.Read,(bool)s.rest,s.name);
            if(s.act==Doing.Talk) Assert.AreEqual(s.transform,s.rest.GetComponent<Standing>().rest,s.name);
        }
        yield break;
    }

    [UnityTest] public IEnumerator TheyWalkToWorkOnTheirOwnFeet()
    {
        // Every place of the day can be reached from the square, through the real doors.
        yield return null; yield return null;
        var path=new NavMeshPath();
        Assert.True(NavMesh.SamplePosition(new Vector3(-16,0,70),out var from,1,NavMesh.AllAreas));
        foreach(var s in People.SelectMany(n=>n.day).SelectMany(d=>d.spots).Distinct())
        {
            float slack=s.act==Doing.Forge?1.3f:.45f;
            Assert.True(NavMesh.SamplePosition(s.transform.position,out var to,slack,NavMesh.AllAreas),s.name);
            Assert.True(NavMesh.CalculatePath(from.position,to.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete,s.name);
        }
        yield return Hour(6.5f);
        Stand(new Vector3(-20,0,64));
        yield return Until(()=>People.All(n=>n.Seen),5);
        // Seven o'clock: he leaves the yard and goes to his anvil.
        var smith=Who("Гордій");
        Assert.AreEqual("Smith yard",smith.At.name);
        var before=smith.transform.position;
        for(int i=0;i<30 && smith.Planned(host.Seconds).act!=Doing.Forge;i++) host.Advance(300);
        yield return Until(()=>!smith.At,3);
        Assert.True(!smith.At && smith.Goal.act==Doing.Forge);
        yield return Until(()=>(smith.transform.position-before).magnitude>1,6);
        Assert.Less((smith.transform.position-before).magnitude,3,"He walks, he does not fly");
        Time.timeScale=4;
        yield return Until(()=>smith.At,20);
        Assert.True(smith.At,"He has arrived");
        yield return Until(()=>(smith.transform.position-smith.At.transform.position).magnitude<.02f,5);
        yield return Until(()=>smith.GetComponent<VillagerPose>().Current==VillagerPose.Motion.Forge,5);
        Assert.AreEqual(VillagerPose.Motion.Forge,smith.GetComponent<VillagerPose>().Current);
        Assert.True(smith.GetComponentsInChildren<Transform>().Any(t=>t.name=="Hammer"),"With the hammer in his hand");
        Time.timeScale=1;
        // Nobody near: he is simply where he should be and costs nothing.
        Stand(new Vector3(300,0,300));
        yield return Until(()=>!smith.Seen,3);
        for(int i=0;i<200 && smith.Planned(host.Seconds).act!=Doing.Dine;i++) host.Advance(300);
        yield return Until(()=>smith.At==smith.Planned(host.Seconds),3);
        Assert.AreEqual(smith.Goal.transform.position,smith.transform.position);
        Assert.False(smith.Agent.enabled);
    }

    [UnityTest] public IEnumerator TheSmithWorksForVisitors()
    {
        yield return Hour(10);
        yield return Visit("Гордій");
        var smith=Who("Гордій"); var home=Of("Smith"); var bag=host.Hero.Bag;
        foreach(var i in All) bag.Take(i,bag[i]);
        int edge=Service("Smith","Edge"), smelt=Service("Smith","Smelt"), sabre=Service("Smith","Sabre");
        Assert.AreEqual("Немає ні сокири, ні кайла",host.Refuses(home,edge));
        bag.Add(Item.Axe,1);
        Assert.AreEqual("Бракує монет",host.Refuses(home,edge));
        Assert.False(host.Speak(Owner,Parley.Serve,smith,edge));
        bag.Add(Item.Coin,30);
        Assert.IsNull(host.Refuses(home,edge));
        var tree=host.sites.First(s=>s.kind==SiteKind.Timber); var berries=host.sites.First(s=>s.kind==SiteKind.Berries);
        double plain=host.Vigour(host.Hero,tree);
        Assert.True(host.Speak(Owner,Parley.Serve,smith,edge));
        Assert.AreEqual(22,bag[Item.Coin]);
        Assert.AreEqual(plain+Rules.edgeGain,host.Vigour(host.Hero,tree),.001);
        Assert.AreEqual(plain,host.Vigour(host.Hero,berries),.001,"Berries need no edge");
        Assert.AreEqual("Лезо ще гостре",host.Refuses(home,edge));
        // Iron: what we bring is gone, what he makes is here, his own coal burns.
        bag.Add(Item.Ore,2); bag.Add(Item.Coal,1);
        int coal=home.Has(Item.Coal);
        Assert.True(host.Speak(Owner,Parley.Serve,smith,smelt));
        Assert.AreEqual(2,bag[Item.Ingot]); Assert.AreEqual(0,bag[Item.Ore]); Assert.AreEqual(0,bag[Item.Coal]); Assert.AreEqual(19,bag[Item.Coin]);
        Assert.AreEqual(coal-1,home.Has(Item.Coal));
        // Only so many times a day.
        bag.Add(Item.Ore,20); bag.Add(Item.Coal,10);
        for(int i=0;i<5;i++) Assert.True(host.Speak(Owner,Parley.Serve,smith,smelt),"Time "+i);
        StringAssert.StartsWith("На сьогодні досить",host.Refuses(home,smelt));
        // The best blade is for friends.
        StringAssert.StartsWith("Потрібна приязнь",host.Refuses(home,sabre));
        // Too far, or a stranger's order.
        Assert.False(host.Speak("guest-1",Parley.Talk,smith));
        Stand(smith.transform.position+new Vector3(9,0,0));
        Assert.False(host.Speak(Owner,Parley.Talk,smith));
    }

    [UnityTest] public IEnumerator HelpIsRememberedAndFriendsPayLess()
    {
        yield return Hour(9);
        yield return Visit("Гордій");
        var smith=Who("Гордій"); var home=Of("Smith"); var bag=host.Hero.Bag;
        foreach(var i in All) bag.Take(i,bag[i]);
        Assert.AreEqual(Rules.start,host.OpinionOf(home));
        Assert.True(host.Speak(Owner,Parley.Talk,smith));
        Assert.AreEqual(Rules.start+Rules.talk,host.OpinionOf(home),.01f);
        Assert.IsNotEmpty(host.Ties.Words); Assert.AreEqual("Гордій",host.Ties.Speaker);
        var first=host.Ties.Words;
        Assert.True(host.Speak(Owner,Parley.Talk,smith));
        Assert.AreEqual(Rules.start+Rules.talk,host.OpinionOf(home),.01f,"One good word a day");
        Assert.AreNotEqual(first,host.Ties.Words);
        // Coal for the forge, no more than there is room for.
        int want=Want("Smith",Item.Coal), room=host.Room(home,home.Rule.wants[want]), pay=home.Rule.wants[want].pay;
        Assert.Greater(room,2);
        bag.Add(Item.Coal,room+5);
        Assert.True(host.Speak(Owner,Parley.Give,smith,want,100));
        Assert.AreEqual(5,bag[Item.Coal]); Assert.AreEqual(room*pay,bag[Item.Coin]);
        Assert.AreEqual(0,host.Room(home,home.Rule.wants[want]));
        Assert.False(host.Speak(Owner,Parley.Give,smith,want,1));
        float after=Rules.start+Rules.talk+Mathf.Min(Rules.goodsMost,room*pay*Rules.perCoin);
        Assert.AreEqual(after,host.OpinionOf(home),.01f);
        // Other families have heard nothing of it.
        Assert.AreEqual(Rules.start,host.OpinionOf(Of("Tanner")));
        // Days go by, the store empties, friendship grows and prices fall.
        int edge=Service("Smith","Edge");
        int usual=host.PriceOf(home,home.Rule.services[edge]);
        for(int day=0;day<12 && host.OpinionOf(home)<80;day++)
        {
            int left=home.Has(Item.Coal);
            for(int i=0;i<24;i++) host.Advance(3600);
            yield return Hour(9);
            yield return Visit("Гордій");
            bag.Take(Item.Coal,bag[Item.Coal]); bag.Add(Item.Coal,20);
            Assert.True(host.Speak(Owner,Parley.Talk,smith));
            host.Speak(Owner,Parley.Give,smith,want,20);
            Assert.AreEqual(home.Rule.wants[want].full,home.Has(Item.Coal));
        }
        Assert.GreaterOrEqual(host.OpinionOf(home),80);
        Assert.Less(host.PriceOf(home,home.Rule.services[edge]),usual);
        int sabre=Service("Smith","Sabre");
        bag.Take(Item.Coal,bag[Item.Coal]); bag.Add(Item.Ingot,2); bag.Add(Item.Coin,60);
        Assert.IsNull(host.Refuses(home,sabre));
        Assert.True(host.Speak(Owner,Parley.Serve,smith,sabre));
        Assert.AreEqual(1,bag[Item.Sabre]);
    }

    [UnityTest] public IEnumerator SupperHerbsAndTheHoursOfWork()
    {
        yield return Hour(11);
        yield return Visit("Секлета");
        var bag=host.Hero.Bag;
        foreach(var i in All) bag.Take(i,bag[i]);
        bag.Add(Item.Coin,60);
        var hero=host.Hero;
        hero.Health=30;
        Assert.True(host.Speak(Owner,Parley.Serve,Who("Секлета"),Service("Keeper","Supper")));
        Assert.AreEqual(30+Rules.supperHealth,hero.Health,.5f);
        Assert.Greater(hero.Full,Rules.supper-5);
        Assert.AreEqual(54,bag[Item.Coin]);
        Assert.True(host.Speak(Owner,Parley.News,Who("Секлета")));
        Assert.IsNotEmpty(host.Ties.Words);
        yield return Visit("Палажка");
        Assert.False(host.Speak(Owner,Parley.News,Who("Палажка")),"She has better things to do than to gossip");
        int cure=Service("Healer","Cure"), brew=Service("Healer","Brew");
        int price=host.PriceOf(Of("Healer"),Of("Healer").Rule.services[cure]);
        Assert.AreEqual(3,price,1);
        Assert.True(host.Speak(Owner,Parley.Serve,Who("Палажка"),cure));
        Assert.AreEqual(host.hunt.health,hero.Health,.5f);
        Assert.AreEqual("Ви здорові",host.Refuses(Of("Healer"),cure));
        // A brew has a strength of its own, whatever was slept away before.
        hero.FreshGain=.3f; hero.Fresh=.05f;
        yield return Until(()=>hero.Fresh<=0,2);
        Assert.AreEqual(0,hero.FreshGain);
        Assert.True(host.Speak(Owner,Parley.Serve,Who("Палажка"),brew));
        Assert.Greater(hero.Fresh,Rules.brew-5);
        Assert.AreEqual(Rules.brewGain,hero.FreshGain,.001f);
        // A sack of grain takes a sack out of the store. A sharp axe helps only while there is an axe.
        yield return Visit("Свирид");
        var mill=Of("Miller"); int sack=Service("Miller","Grain");
        mill.stock[(int)Item.Grain]=9;
        StringAssert.StartsWith("Самим забракло",host.Refuses(mill,sack));
        mill.stock[(int)Item.Grain]=12;
        Assert.True(host.Speak(Owner,Parley.Serve,Who("Свирид"),sack));
        Assert.AreEqual(2,mill.Has(Item.Grain)); Assert.AreEqual(10,bag[Item.Grain]);
        var tree=host.sites.First(s=>s && s.kind==SiteKind.Timber);
        double plain=host.Vigour(hero,tree);
        hero.Keen=100;
        Assert.AreEqual(plain,host.Vigour(hero,tree),.001f);
        bag.Add(Item.Axe,1);
        Assert.AreEqual(plain+Rules.edgeGain,host.Vigour(hero,tree),.001f);
        // At night they sleep and do not want to be woken.
        // Some sit on at the inn, and dice roll there till one.
        yield return Hour(23.7f);
        Assert.False(People.Where(n=>n.home=="Keeper").Any(n=>n.Asleep)); Assert.True(People.Where(n=>n.home!="Keeper").Any(n=>n.Asleep));
        yield return Visit(People.First(n=>n.home=="Keeper").called);
        bag.Add(Item.Coin,200); int dice=Service("Keeper","Dice"), wins=0;
        for(int i=0;i<12;i++)
        {
            int purse=bag[Item.Coin];
            Assert.True(host.Speak(Owner,Parley.Serve,People.First(n=>n.home=="Keeper"),dice));
            int gain=bag[Item.Coin]-purse; Assert.True(gain is 10 or -10,gain.ToString()); if(gain>0) wins++;
        }
        Assert.Greater(wins,0); Assert.Less(wins,12);
        yield return Hour(2.6f);
        Assert.True(People.All(n=>n.Asleep));
        yield return Visit("Палажка");
        Assert.False(host.Speak(Owner,Parley.Talk,Who("Палажка")));
        StringAssert.StartsWith("Працюють з",host.Refuses(Of("Healer"),brew));
        // In the evening the smith sits at the inn and does not work any more.
        yield return Hour(19.4f);
        Assert.AreEqual(Doing.Dine,Who("Гордій").At.act);
        yield return Visit("Гордій");
        Assert.True(host.Speak(Owner,Parley.Talk,Who("Гордій")));
        StringAssert.StartsWith("Працюють з",host.Refuses(Of("Smith"),Service("Smith","Edge")));
    }

    [UnityTest] public IEnumerator BenchesHousesAndTheMap()
    {
        // Benches of the settlement are for everybody.
        var seats=host.sites.Where(s=>s.kind==SiteKind.Seat && s.Lot==House.Foreign && Ours(s)).ToArray();
        Assert.AreEqual(7,seats.Length);
        foreach(var s in seats)
        {
            Stand(s.access.position);
            yield return null;
            host.Interact(Owner,s.transform);
            Assert.AreEqual(s,host.Hero.Seat,s.name);
            yield return null; yield return null;
            var pose=host.player.GetComponent<VillagerPose>();
            Assert.AreEqual(VillagerPose.Motion.Sit,pose.Current,s.name);
            Assert.Less(Vector3.Distance(pose.figure.position,s.transform.position),.4f);
            host.Interact(Owner,s.transform);
            Assert.IsNull(host.Hero.Seat);
        }
        // Their houses are open for a visitor, but nobody builds in them.
        var homes=House.All.Where(h=>h.Lot==House.Foreign && h.name!="Adit").ToArray();
        Assert.AreEqual(5,homes.Count(Ours),"Village");
        Assert.AreEqual(6+15,homes.Count(h=>!Ours(h)),"The town and the four places beyond");
        foreach(var h in homes)
        {
            Stand(h.transform.TransformPoint(new Vector3(0,0,-4.6f)));
            for(int i=0;i<240 && !h.Inside(host.player.transform.position,-.5f);i++) { host.player.Move(h.transform.forward*.05f); if(i%8==0) yield return null; }
            Assert.True(h.Inside(host.player.transform.position),h.name);
            Assert.IsNotNull(host.Build(Owner,"Vase",h.transform.TransformPoint(new Vector3(.4f,0,.4f)),0),h.name);
        }
        var place=host.land.places.Single(p=>p.name=="Криничне");
        Assert.True(place.chart);
        Assert.AreEqual(place,host.land.At(new Vector3(-20,0,70)));
        foreach(var n in People) Assert.Less(n.day.SelectMany(d=>d.spots).Min(s=>Vector2.Distance(place.at,new Vector2(s.transform.position.x,s.transform.position.z))),place.radius,n.called);
        // The linden and the roofs step aside when they hide the hero.
        var linden=Object.FindObjectsByType<Shelter>(FindObjectsSortMode.None).Where(Ours).ToArray();
        Assert.AreEqual(3,linden.Length);
        foreach(var s in linden)
        {
            var under=s.transform.TransformPoint(new Vector3(0,1.3f,0));
            Assert.True(s.Hides(under+new Vector3(3,7,3),under),s.name);
            Assert.False(s.Hides(under+new Vector3(30,2,0),under+new Vector3(24,0,0)),s.name);
        }
    }

    [UnityTest] public IEnumerator TheRoadToThemIsNoBearsDen()
    {
        yield return null;
        var path=new NavMeshPath();
        Assert.True(NavMesh.SamplePosition(new Vector3(-10,0,3.6f),out var a,1,NavMesh.AllAreas));
        Assert.True(NavMesh.SamplePosition(new Vector3(-20,0,66),out var b,1,NavMesh.AllAreas));
        Assert.True(NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete);
        foreach(var bear in host.wild.Where(p=>p.bear))
            foreach(var corner in path.corners) Assert.Greater(Vector3.Distance(corner,bear.transform.position),40,bear.name);
        // Animals leave everybody alone between the houses, as in the yard.
        foreach(var h in House.All.Where(h=>h.Lot==House.Foreign && h.name!="Adit")) Assert.True(host.InYard(h.transform.position),h.name);
        foreach(var n in host.folk) foreach(var s in n.day.SelectMany(d=>d.spots).Where(s=>s.act is Doing.Sleep or Doing.Dine)) Assert.True(host.InYard(s.transform.position),s.name);
        Assert.False(host.InYard(new Vector3(-16,0,25)));
    }

    [UnityTest] public IEnumerator TheWorldRemembersThem()
    {
        yield return Hour(10);
        yield return Visit("Гордій");
        var bag=host.Hero.Bag;
        foreach(var i in All) bag.Take(i,bag[i]);
        bag.Add(Item.Axe,1); bag.Add(Item.Coin,40); bag.Add(Item.Coal,3); bag.Add(Item.Ore,2);
        var smith=Who("Гордій");
        host.Speak(Owner,Parley.Talk,smith);
        host.Speak(Owner,Parley.Serve,smith,Service("Smith","Edge"));
        host.Speak(Owner,Parley.Serve,smith,Service("Smith","Smelt"));
        host.Speak(Owner,Parley.Give,smith,Want("Smith",Item.Coal),2);
        float opinion=host.OpinionOf(Of("Smith")), keen=host.Hero.Keen;
        int coal=Of("Smith").Has(Item.Coal);
        var data=host.Capture();
        Assert.IsNull(data.Problem());
        Assert.AreEqual(host.Houses.Count,data.folk.homes.Length);
        yield return Reopen(data);
        Assert.AreEqual(opinion,host.OpinionOf(Of("Smith")),.01f);
        Assert.AreEqual(coal,Of("Smith").Has(Item.Coal));
        Assert.AreEqual(1,Of("Smith").Sold(Service("Smith","Smelt")));
        Assert.AreEqual(keen,host.Hero.Keen,5);
        // A world saved before the settlement was there opens as well.
        data=host.Capture();
        data.folk=new FolkData();
        yield return Reopen(data);
        Assert.AreEqual(Rules.start,host.OpinionOf(Of("Smith")));
        foreach(var h in host.Houses) foreach(var w in h.Rule.wants) Assert.AreEqual(w.full/2,h.Has(w.item));
        // Nonsense does not.
        data=host.Capture();
        data.folk.regards=new[]{new Regard{home="Smith",opinion=float.NaN}};
        Assert.IsNotNull(data.Problem());
    }
    IEnumerator Reopen(SaveData data)
    {
        Assert.IsNull(data.Problem());
        Link.Close();
        yield return Until(()=>!Link.Current && !GameObject.Find("Link"),5);
        var folder=Path.Combine(Application.temporaryCachePath,"folk-"+Guid.NewGuid().ToString("N"));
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

    [UnityTest] public IEnumerator AGuestIsServedLikeTheHost()
    {
        yield return Hour(10);
        var g=Guest("ivan");
        yield return Until(()=>host.Company.Count==1,8);
        Assert.AreEqual(1,host.Company.Count);
        var v=host.Visitors.Find(x=>x.Id=="ivan");
        var smith=Who("Гордій"); var home=Of("Smith");
        string letter=null;
        g.CustomMessagingManager.RegisterNamedMessageHandler("folk",(_,r)=>{ letter="come"; });
        void Ask(Parley act,string who,int index=0,int n=0)=>Tell(g,w=>{ w.Write((byte)25); w.Write((byte)act); w.Write(who); w.Write((byte)index); w.Write(n); },"ask");
        yield return Until(()=>letter!=null,5);
        Assert.IsNotNull(letter,"He is told how they live");
        // From afar nobody hears him.
        Ask(Parley.Talk,"Гордій");
        yield return new WaitForSecondsRealtime(.6f);
        Assert.IsEmpty(v.Ties.Words);
        Put(v,smith.transform.position+smith.transform.right*1.8f);
        foreach(var i in All) v.Fighter.Bag.Take(i,v.Fighter.Bag[i]);
        v.Fighter.Bag.Add(Item.Axe,1); v.Fighter.Bag.Add(Item.Coin,20); v.Fighter.Bag.Add(Item.Coal,4);
        Ask(Parley.Talk,"Гордій");
        yield return Until(()=>v.Ties.Words!="",4);
        Assert.IsNotEmpty(v.Ties.Words);
        Assert.IsEmpty(host.Ties.Words,"The host has not talked to anybody");
        Ask(Parley.Serve,"Гордій",Service("Smith","Edge"));
        yield return Until(()=>v.Fighter.Keen>0,4);
        Assert.Greater(v.Fighter.Keen,0);
        Assert.AreEqual(0,host.Hero.Keen);
        Assert.AreEqual(12,v.Fighter.Bag[Item.Coin]);
        int coal=home.Has(Item.Coal);
        Ask(Parley.Give,"Гордій",Want("Smith",Item.Coal),4);
        yield return Until(()=>home.Has(Item.Coal)==coal+4,4);
        Assert.AreEqual(coal+4,home.Has(Item.Coal),"One store for everybody");
        Assert.AreEqual(Rules.start,host.OpinionOf(home),"But the thanks are his");
        // Nobody ends the talk of another one.
        smith.Attend(host.player.transform,30);
        Ask(Parley.Leave,"Гордій");
        yield return new WaitForSecondsRealtime(.6f);
        Assert.AreEqual(host.player.transform,smith.Listener);
        // Nonsense from the wire changes nothing.
        Ask((Parley)77,"Гордій"); Ask(Parley.Serve,"Гордій",200); Ask(Parley.Give,"Гордій",0,-50); Ask(Parley.Serve,"Нема такого",1);
        yield return new WaitForSecondsRealtime(.8f);
        Assert.AreEqual(coal+4,home.Has(Item.Coal));
        Assert.AreEqual(1,host.Company.Count);
        Assert.True(host.Active);
    }
}
