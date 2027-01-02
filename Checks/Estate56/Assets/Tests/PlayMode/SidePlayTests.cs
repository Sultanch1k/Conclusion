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

// Two countries: the town over the river, its toll and its market days, a homestead on any lot, an oath to the other side.
public class SidePlayTests : WirePlay
{
    const string Owner=HamletServer.Owner;
    SideRules Rules=>host.farm.sides;
    Neighbour Who(string n)=>host.NeighbourNamed(n);
    FolkHouse Of(string id)=>host.Houses.First(h=>h.Rule.id==id);
    Rank Called(string id)=>Array.Find(host.farm.ranks.list,k=>k.id==id);
    Neighbour[] People=>host.folk.Where(n=>host.HomeOf(n).Rule.side==Side.Crown).ToArray();
    Neighbour[] Residents=>People.Where(n=>!n.passing).ToArray();
    int Service(string home,string id)=>Array.FindIndex(Of(home).Rule.services,s=>s.id==id);
    int Want(string home,Item i)=>Array.FindIndex(Of(home).Rule.wants,w=>w.item==i);
    float Clock=>(float)((host.Seconds/3600+8)%24);
    static Item[] All=>Enumerable.Range(0,(int)Item.Count).Select(i=>(Item)i).ToArray();
    void Stand(Vector3 at)
    {
        host.player.enabled=false;
        host.player.transform.position=host.land.Rest(at)+Vector3.up*.05f;
        host.player.enabled=true;
        Physics.SyncTransforms();
    }
    IEnumerator Hour(float h)
    {
        for(int i=0;i<600 && Mathf.Abs(Mathf.DeltaAngle(Clock*15,h*15))>1.3f;i++) host.Advance(300);
        Stand(new Vector3(-190,0,-190));
        yield return new WaitForSecondsRealtime(.7f);
        yield return Until(()=>host.folk.All(n=>!n.isActiveAndEnabled || !n.Seen && n.At==n.Planned(host.Seconds)),5);
    }
    IEnumerator Day(bool fair) { for(int i=0;i<8 && host.Fair!=fair;i++) for(int k=0;k<24;k++) host.Advance(3600); Assert.AreEqual(fair,host.Fair); yield return Hour(10); }
    IEnumerator Visit(string who)
    {
        var t=Who(who).transform;
        Stand(t.position+Quaternion.Euler(0,t.eulerAngles.y+100,0)*Vector3.forward*1.5f);
        yield return Until(()=>Who(who).Seen,5);
        yield return null;
    }
    void Empty(Fighter f) { foreach(var i in All) f.Bag.Take(i,f.Bag[i]); }

    [UnityTest] public IEnumerator EverybodyOfTheTownHasHisDay()
    {
        Assert.AreEqual(11,Residents.Length); Assert.AreEqual(15,People.Length);
        Assert.AreEqual(15,People.Select(n=>n.called).Distinct().Count()); Assert.AreEqual(15,People.Select(n=>n.GetComponent<VillagerPose>().visual.outfit).Distinct().Count(),"Every face is another one");
        foreach(var h in host.Houses.Where(h=>h.Rule.side==Side.Crown)) Assert.AreEqual(1,(Residents.Any(n=>n.home==h.Rule.id)?1:0)+People.Count(n=>n.passing && n.home==h.Rule.id),h.Rule.id);
        for(double at=0;at<14*86400;at+=600)
        {
            float hour=(float)((at/3600+8)%24);
            var spots=Residents.Select(n=>n.Planned(at)).ToArray();
            Assert.False(spots.Any(s=>!s));
            Assert.AreEqual(11,spots.Distinct().Count(),"Hour "+hour+" "+string.Join(", ",spots.Select(s=>s.name)));
            if(hour is >1.5f and <5) Assert.AreEqual(2,spots.Count(s=>s.act!=Doing.Sleep),"Only the guards of the night are up, hour "+hour);
            foreach(var h in host.Houses.Where(h=>h.Rule.side==Side.Crown && Residents.Any(n=>n.home==h.Rule.id))) if(hour>=h.Rule.opens && hour<h.Rule.closes) Assert.True(Residents.Any(n=>n.home==h.Rule.id && n.Planned(at).act!=Doing.Sleep),h.Rule.id+" "+hour);
        }
        foreach(var n in Residents) foreach(var s in n.day.SelectMany(d=>d.spots).Where(s=>s.act is Doing.Sleep or Doing.Dine)) Assert.True(host.InYard(s.transform.position),s.name);
        // The names the ranks know belong to people who live here.
        foreach(var k in host.farm.ranks.list) Assert.IsNotNull(Who(k.man),k.man);
        // By day and by night one of the haiduks goes where the patrol of the town is sent.
        Assert.AreEqual(host.townRoad[0],Who("Стефан").Planned(2*3600)); Assert.AreEqual(host.townRoad[1],Who("Андрій").Planned(15*3600));
        host.Order("Sergeant","lot5");
        Assert.AreEqual(host.watch[(2+5)*2],Who("Стефан").Planned(2*3600)); Assert.AreEqual(host.watch[(2+5)*2+1],Who("Андрій").Planned(15*3600));
        yield break;
    }

    [UnityTest] public IEnumerator TheTownIsReachedOnFoot()
    {
        var path=new NavMeshPath();
        void Way(string what,Vector3 a,Vector3 b)
        {
            Assert.True(NavMesh.SamplePosition(host.land.Rest(a),out var from,1.2f,NavMesh.AllAreas),what); Assert.True(NavMesh.SamplePosition(host.land.Rest(b),out var to,1.2f,NavMesh.AllAreas),what);
            Assert.True(NavMesh.CalculatePath(from.position,to.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete,what);
        }
        yield return null;
        Vector3 bridge=new(85,0,11), square=host.square.position;
        Way("yard to bridge",new(12,0,2),bridge); Way("bridge to square",bridge,square);
        foreach(var h in House.All.Where(h=>host.town.Contains(new Vector2(h.transform.position.x,h.transform.position.z)))) Way(h.name,square,h.transform.TransformPoint(new Vector3(.4f,0,.2f)));
        for(int i=0;i<host.land.lots.Length;i++) if(host.land.lots[i].side==Side.Crown) { var l=host.land.lots[i]; Way(l.name,bridge,new(l.at.x,0,l.at.y)); }
        // Neither animals nor trees stand between the houses, and the land is known by its name.
        Assert.False(host.wild.Any(p=>p is not Bandit && host.InYard(p.transform.position)),"Animals between the houses");
        Assert.AreEqual("Мостище",host.land.At(square).name); Assert.AreEqual(Side.Crown,host.land.At(square).side);
        var near=new List<int>();
        host.Woods.Collect(SiteKind.Timber,square,14,near);
        Assert.IsEmpty(near);
        // A wall is a wall: nobody jumps into the castle from outside.
        Assert.True(Physics.Raycast(host.land.Rest(new Vector3(143,0,18))+Vector3.up*2.6f,Vector3.forward,9));
    }

    [UnityTest] public IEnumerator TradersComeOnMarketDays()
    {
        var fair=Object.FindAnyObjectByType<Fairground>();
        yield return Day(false);
        Assert.False(fair.Open); Assert.True(People.Where(n=>n.passing).All(n=>!n.isActiveAndEnabled)); Assert.True(fair.things.All(g=>!g.activeSelf));
        var h=Of("Stall"); var w=h.Rule.wants[0];
        Assert.AreEqual(w.pay,host.PayFor(h,w)); Assert.AreEqual(w.full,host.Hold(h,w));
        Assert.False(host.Speak(Owner,Parley.Greet,Who("Панас")),"He is not here");
        yield return Day(true);
        yield return Until(()=>fair.Open,3);
        Assert.True(fair.Open); Assert.True(People.All(n=>n.isActiveAndEnabled));
        yield return Until(()=>People.All(n=>n.At),3);
        Assert.AreEqual(15,People.Select(n=>n.At).Distinct().Count());
        Assert.AreEqual(Mathf.CeilToInt(w.pay*Rules.dear-.001f),host.PayFor(h,w)); Assert.Greater(host.Hold(h,w),w.full);
        // The families of the hamlet know no market day.
        var smith=Of("Smith"); Assert.AreEqual(smith.Rule.wants[0].pay,host.PayFor(smith,smith.Rule.wants[0]));
        yield return Visit("Панас");
        Assert.True(host.Speak(Owner,Parley.Talk,Who("Панас")));
        // In the evening they are gone, but not from under the eyes of a buyer.
        for(int i=0;i<60 && Clock<18.8f;i++) host.Advance(600);
        yield return new WaitForSecondsRealtime(1.2f);
        Assert.True(fair.Open);
        Stand(new Vector3(-190,0,-190));
        yield return Until(()=>!fair.Open,3);
        Assert.False(fair.Open);
    }

    [UnityTest] public IEnumerator TownBookChargesTheQuotedPriceOnlyOnce()
    {
        yield return Day(false);
        host.Order("Councillor",HamletServer.Heavy);
        yield return Visit("Сидір");
        var house=Of("Reeve");
        var regard=host.RegardOf(host.Ties,"Reeve");
        int right=Service("Reeve","Citizen");
        var service=house.Rule.services[right];
        var clerk=Who("Сидір");
        var bag=host.Hero.Bag;
        Empty(host.Hero);
        bag.Add(Item.Coin,service.coins);
        Assert.Greater(host.Toll(house),0);
        regard.opinion=service.trust-1;
        Assert.False(host.Speak(Owner,Parley.Serve,clerk,right));
        Assert.AreEqual(service.coins,bag[Item.Coin]);
        Assert.False(host.IsCitizen);
        regard.opinion=service.trust;
        Assert.AreEqual(service.coins,host.PriceOf(house,service),"No toll on the town book");
        regard.opinion=100;
        int quote=host.PriceOf(house,service);
        Assert.AreEqual(Mathf.CeilToInt(service.coins*(1-host.farm.folk.cheapMost)-.001f),quote);
        Assert.True(bag.Take(Item.Coin,service.coins-quote+1));
        Assert.False(host.Speak(Owner,Parley.Serve,clerk,right),"One coin short");
        Assert.AreEqual(quote-1,bag[Item.Coin]);
        Assert.False(host.IsCitizen);
        bag.Add(Item.Coin,1);
        Assert.True(host.Speak(Owner,Parley.Serve,clerk,right));
        Assert.AreEqual(0,bag[Item.Coin]);
        Assert.True(host.IsCitizen);
        Assert.AreEqual(0,host.Toll(Of("Stall")));
        bag.Add(Item.Coin,service.coins);
        Assert.False(host.Speak(Owner,Parley.Serve,clerk,right));
        Assert.AreEqual(service.coins,bag[Item.Coin],"No second charge even with enough money");
    }

    [UnityTest] public IEnumerator StrangersPayTheTollOfTheDay()
    {
        yield return Day(false);
        host.State("Crown").tax=0;
        host.Order("Councillor",HamletServer.Usual);
        yield return Visit("Томаш");
        var h=Of("Stall"); int leather=Want("Stall",Item.Leather), bow=Service("Stall","Bow");
        var s=h.Rule.services[bow]; var w=h.Rule.wants[leather];
        Empty(host.Hero); host.Hero.Bag.Add(Item.Leather,2);
        Assert.AreEqual(Rules.toll,host.Toll(h),.001f); Assert.AreEqual(0,host.Toll(Of("Smith")),"Only the town takes a toll");
        int earned=Mathf.FloorToInt(2*w.pay*(1-Rules.toll)+.001f);
        Assert.AreEqual(earned,host.EarnedFor(h,w,2));
        Assert.True(host.Speak(Owner,Parley.Give,Who("Томаш"),leather,2));
        Assert.AreEqual(earned,host.Hero.Bag[Item.Coin]);
        Assert.Greater(host.PriceOf(h,s),s.coins);
        // A heavy hand and an open gate.
        host.Order("Councillor",HamletServer.Heavy); Assert.AreEqual(Rules.toll*Rules.heavy,host.Toll(h),.001f);
        host.Order("Councillor",HamletServer.Free); Assert.AreEqual(0,host.Toll(h)); Assert.AreEqual(s.coins,host.PriceOf(h,s));
        host.Order("Councillor",HamletServer.Usual);
        // Whoever is written into the book of the town pays no more, and his page is kept.
        yield return Visit("Сидір");
        int right=Service("Reeve","Citizen");
        host.Hero.Bag.Add(Item.Coin,300);
        Assert.False(host.Speak(Owner,Parley.Serve,Who("Сидір"),right),"Not a stranger");
        host.RegardOf(host.Ties,"Reeve").opinion=60;
        Assert.True(host.Speak(Owner,Parley.Serve,Who("Сидір"),right));
        Assert.True(host.IsCitizen); Assert.AreEqual(0,host.Toll(h));
        Assert.False(host.Speak(Owner,Parley.Serve,Who("Сидір"),right),"Once is enough");
        Assert.IsNull(host.Capture().Problem());
    }

    [UnityTest] public IEnumerator TheCouncillorHasHisPartEvenWhenHeIsDismissed()
    {
        yield return Day(false);
        host.State("Crown").tax=0;
        host.Order("Councillor",HamletServer.Usual);
        var g=Guest("bohdan",side:Side.Crown);
        yield return Until(()=>host.Company.Count==1 && g.IsConnectedClient,8);
        var v=host.Visitors.Find(x=>x.Id=="bohdan");
        var study=host.StudyOf(v.Fighter);
        study.passed=new[]{"Trade"}; study.days=new[]{0}; v.Bag.Add(Item.Coin,host.farm.ranks.feast);
        foreach(var id in new[]{"Castle","Reeve","Stores","Stall"}) host.RegardOf(v.Ties,id).opinion=90;
        host.RegardOf(v.Ties,"Reeve").done=9;
        yield return Visit("Сидір");
        HamletServer.Place(v.GetComponent<CharacterController>(),host.player.transform.position+Vector3.up*.05f);
        Physics.SyncTransforms();
        host.ServeFolk(v,Parley.Plead,"Сидір",0,0);
        host.Advance(3600*host.farm.ranks.thinks+60);
        Assert.AreEqual("bohdan",host.NewsOf(Called("Councillor")).name);
        host.Order("Councillor",HamletServer.Usual);
        // The host is a stranger here and buys three baskets.
        yield return Visit("Томаш");
        Empty(host.Hero); host.Hero.Bag.Add(Item.Coin,400);
        var h=Of("Stall"); int basket=Service("Stall","Basket"), toll=0;
        for(int i=0;i<3;i++) { toll+=host.PriceOf(h,h.Rule.services[basket])-h.Rule.services[basket].coins; Assert.True(host.Speak(Owner,Parley.Serve,Who("Томаш"),basket)); }
        int part=Mathf.FloorToInt(toll*Rules.share+.001f), had=host.RegardOf(v.Ties,"Reeve").owed;
        Assert.Greater(part,1);
        // He goes away for too long, in the middle of a day.
        float away=host.farm.ranks.away;
        host.farm.ranks.away=.01f;
        try
        {
            string key=v.Key;
            g.Shutdown();
            yield return Until(()=>host.Company.Count==0,8);
            host.Advance(300); host.Advance(900);
            Assert.False(host.NewsOf(Called("Councillor")).player);
            Assert.AreEqual(had+part,host.RegardOf(key,"Reeve").owed,"His part waits for him");
        }
        finally { host.farm.ranks.away=away; }
    }

    [UnityTest] public IEnumerator AGuestSeesTheFairOfTheHost()
    {
        yield return Day(false);
        var fair=Object.FindAnyObjectByType<Fairground>();
        var g=Guest("anna",side:Side.Crown);
        yield return Until(()=>host.Company.Count==1 && g.IsConnectedClient,8);
        var v=host.Visitors.Find(x=>x.Id=="anna");
        Assert.False(host.LetterFor(v).fair);
        // She stands in the middle of the square, so nothing is built around her, and she does not see any trader either.
        for(int i=0;i<8*24 && !(host.Fair && Clock is >9 and <10.5f);i++) host.Advance(3600);
        yield return new WaitForSecondsRealtime(1.2f);
        Assert.True(host.Fair); Assert.False(fair.Open); Assert.False(host.LetterFor(v).fair); Assert.False(Who("Панас").Seen);
        HamletServer.Place(v.GetComponent<CharacterController>(),host.land.Rest(new Vector3(-190,0,-190))+Vector3.up*.05f);
        yield return Until(()=>fair.Open,3);
        Assert.True(host.LetterFor(v).fair);
        // What a guest does with it.
        var told=host.LetterFor(v);
        told.fair=false; host.Own(told); Assert.False(host.FairOpen);
        told.fair=true; host.Own(told); Assert.True(host.FairOpen);
    }

    [UnityTest] public IEnumerator AnOathOpensOneDoorAndShutsTheOther()
    {
        yield return Day(false);
        var ties=host.Ties;
        host.RegardOf(ties,"Hetman").opinion=70; host.RegardOf(ties,"Hetman").writ=true; host.RegardOf(ties,"Scribe").opinion=70; host.RegardOf(ties,"Castle").opinion=40;
        Assert.AreEqual(Side.Host,host.MySide);
        yield return Visit("Павло Загорський");
        int oath=Service("Castle","Oath"), letter=Service("Castle","Letter");
        Assert.False(host.Speak(Owner,Parley.Serve,Who("Павло Загорський"),oath),"Not yet trusted");
        host.RegardOf(ties,"Castle").opinion=65;
        Assert.False(host.Speak(Owner,Parley.Serve,Who("Павло Загорський"),letter),"The letter is for subjects");
        Assert.True(host.Speak(Owner,Parley.Serve,Who("Павло Загорський"),oath));
        Assert.AreEqual(Side.Crown,host.MySide); Assert.AreEqual(0,host.Toll(Of("Stall")));
        Assert.AreEqual(70-Rules.breach,host.RegardOf(ties,"Hetman").opinion,.01f); Assert.False(host.RegardOf(ties,"Hetman").writ);
        Assert.False(host.Speak(Owner,Parley.Serve,Who("Павло Загорський"),oath),"He has sworn already");
        Assert.True(host.Speak(Owner,Parley.Serve,Who("Павло Загорський"),letter));
        yield return Visit("Іван Виговський");
        host.StudyOf(host.Hero).passed=new[]{"Diplomacy"}; host.StudyOf(host.Hero).days=new[]{0};
        host.RegardOf(ties,"Scribe").opinion=90; host.RegardOf(ties,"Scribe").done=9;
        Assert.False(host.Speak(Owner,Parley.Plead,Who("Іван Виговський")),"The army takes only its own");
        var data=host.Capture();
        yield return Reopen(data);
        Assert.AreEqual(Side.Crown,host.MySide);
        // The old yard is still his home: there he wakes after a defeat, not among strangers.
        host.Lose(host.Hero);
        Assert.Less(new Vector2(host.player.transform.position.x,host.player.transform.position.z).magnitude,25);
    }

    [UnityTest] public IEnumerator AHostSettlesOnAnyLot()
    {
        foreach(int lot in new[]{0,3,10,14,18,20,24,5})
        {
            Link.Close();
            yield return Until(()=>!Link.Current && !GameObject.Find("Link"),5);
            HamletServer.Chosen=new Beginning{side=host.land.lots[lot].side,lot=lot};
            yield return Load();
            var l=host.land.lots[lot];
            string what=l.name;
            Assert.AreEqual(lot,host.HomeLot,what); Assert.AreEqual(lot,host.Abode); Assert.AreEqual(lot,host.HouseOf(host.Hero.Plight),"His own family looks after him"); Assert.AreEqual(l.side,host.MySide,what);
            Assert.True(l.Holds(host.player.transform.position),what);
            var mine=host.Buildings.Where(b=>b.Lot==lot).ToArray();
            var home=mine.FirstOrDefault(b=>b.Rule.id=="House");
            Assert.IsNotNull(home,what+": no room for a house"); Assert.True(home.House,what); Assert.AreEqual(l.side==Side.Crown,home.House.name.StartsWith("HouseTown"),what);
            Assert.True(mine.Any(b=>b.Rule.id=="Bed"),what+": no bed"); Assert.AreEqual(1,host.FieldsOf(lot).Length,what+": no field");
            foreach(var g in Rules.gifts) Assert.AreEqual(g.n,host.Store[g.item],what+" "+g.item);
            Assert.AreEqual(2,host.family.Count(r=>r.gameObject.activeSelf && r.Lot==lot),what+": his relatives");
        }
        // The last one is kept as it is.
        int last=host.HomeLot;
        host.Hero.Bag.Add(Item.Wood,3);
        var data=host.Capture();
        int built=host.Buildings.Count, food=host.Store[Item.Food];
        yield return Reopen(data);
        Assert.AreEqual(last,host.HomeLot); Assert.AreEqual(Side.Crown,host.MySide); Assert.AreEqual(built,host.Buildings.Count); Assert.AreEqual(food,host.Store[Item.Food]);
    }

    [UnityTest] public IEnumerator ANewWorldAsksFirst()
    {
        var folder=Path.Combine(Application.temporaryCachePath,"begin-"+Guid.NewGuid().ToString("N"));
        string usual=SaveFiles.Folder;
        Link.Close();
        yield return Until(()=>!Link.Current && !GameObject.Find("Link"),5);
        SaveFiles.Folder=folder; SaveFiles.Automatic=true; HamletServer.Asks=true;
        try
        {
            yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("MainWorld");
            yield return null;
            host=Object.FindAnyObjectByType<HamletServer>();
            host.player.GetComponent<PlayerView>().enabled=false;
            Assert.True(host.Choosing);
            double before=host.Seconds;
            yield return new WaitForSecondsRealtime(.6f);
            Assert.AreEqual(before,host.Seconds,"Time waits"); Assert.False(Directory.Exists(folder) && Directory.GetFiles(folder,"*",SearchOption.AllDirectories).Length>0,"Nothing is kept yet");
            Assert.IsNotNull(Link.Open(host,"127.0.0.1",Port),"Nobody is let into a world without a master");
            Assert.False(host.Begin("somebody",Side.Host,-1)); Assert.False(host.Begin(Owner,Side.Crown,-1)); Assert.False(host.Begin(Owner,Side.Crown,0)); Assert.False(host.Begin(Owner,Side.Host,5)); Assert.False(host.Begin(Owner,Side.Crown,99)); Assert.False(host.Begin(Owner,(Side)7,-1));
            Assert.False(host.Begin(Owner,Side.Host,-2),"Only -1 denotes the original yard");
            Assert.True(host.Choosing);
            Assert.True(host.Begin(Owner,Side.Host,-1));
            Assert.False(host.Choosing); Assert.AreEqual(-1,host.HomeLot); Assert.False(host.Begin(Owner,Side.Host,-1),"Once");
            yield return new WaitForSecondsRealtime(.4f);
            Assert.Greater(host.Seconds,before);
        }
        finally { SaveFiles.Automatic=false; SaveFiles.Folder=usual; HamletServer.Asks=false; if(Directory.Exists(folder)) Directory.Delete(folder,true); }
    }

    [UnityTest] public IEnumerator GuestsSettleInTheirOwnCountry()
    {
        var a=Guest("anna",side:Side.Crown);
        yield return Until(()=>host.Company.Count==1 && a.IsConnectedClient,8);
        var b=Guest("bohdan");
        yield return Until(()=>host.Company.Count==2 && b.IsConnectedClient,8);
        Visitor A=host.Visitors.Find(v=>v.Id=="anna"), B=host.Visitors.Find(v=>v.Id=="bohdan");
        Assert.AreEqual(Side.Crown,A.Fighter.Side); Assert.AreEqual(Side.Host,B.Fighter.Side);
        Assert.Less(Vector3.Distance(A.transform.position,host.square.position),7,"She arrives in the town"); Assert.Less(Vector3.Distance(B.transform.position,host.player.transform.position),8,"He arrives beside the host");
        string Try(Visitor v,int lot) { HamletServer.Place(v.GetComponent<CharacterController>(),host.land.Rest(new Vector3(host.land.lots[lot].at.x,0,host.land.lots[lot].at.y))+Vector3.up*.05f); Physics.SyncTransforms(); return host.ServeSettle(v,lot); }
        StringAssert.Contains(Labels.Name(Side.Host),Try(A,0)); StringAssert.Contains(Labels.Name(Side.Crown),Try(B,5));
        Try(A,5); Assert.AreEqual("anna",host.EstateAt(5)?.Owner); Try(B,0); Assert.AreEqual("bohdan",host.EstateAt(0)?.Owner);
        // Where a country is full, its people may ask the other one.
        Assert.False(host.Allows((Side)7,1),"An unknown country cannot claim a free lot");
        Assert.False(host.Allows(Side.Crown,1));
        for(int i=0;i<host.land.lots.Length;i++) if(host.land.lots[i].side==Side.Crown && host.EstateAt(i)==null) host.Found(i,"x"+i,"x");
        Assert.True(host.Allows(Side.Crown,1)); Assert.False(host.Allows(Side.Crown,5));
    }

    IEnumerator Reopen(SaveData data)
    {
        Assert.IsNull(data.Problem());
        Link.Close();
        yield return Until(()=>!Link.Current && !GameObject.Find("Link"),5);
        var folder=Path.Combine(Application.temporaryCachePath,"side-"+Guid.NewGuid().ToString("N"));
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
}
