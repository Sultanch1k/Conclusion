using System;
using System.Collections;
using System.IO;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

// The camp by the Southern road: the hetman, his scribe, the master of stores and four guards. Errands, letters, bands and the trust of the army.
public class CampPlayTests : WirePlay
{
    const string Owner=HamletServer.Owner, Hetman="Богдан Хмельницький", Scribe="Іван Виговський", Stores="Іван Чорнота";
    CampRules Camp=>host.farm.camp;
    Neighbour Who(string n)=>host.NeighbourNamed(n);
    FolkHouse Of(string id)=>host.Houses.First(h=>h.Rule.id==id);
    Neighbour[] People=>host.folk.Where(n=>host.HomeOf(n).Rule.army && host.HomeOf(n).Rule.side==Side.Host).ToArray();
    float Clock=>(float)((host.Seconds/3600+8)%24);
    Bandit[] Robbers=>Object.FindObjectsByType<Bandit>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(b=>b is not Trooper).ToArray();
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
        Stand(new Vector3(300,0,300));
        yield return Until(()=>host.folk.All(n=>!n.isActiveAndEnabled || !n.Seen && n.At==n.Planned(host.Seconds)),5);
    }
    IEnumerator Visit(string who)
    {
        var t=Who(who).transform;
        Stand(t.position+Quaternion.Euler(0,t.eulerAngles.y+100,0)*Vector3.forward*1.5f);
        yield return Until(()=>Who(who).Seen,5);
        yield return null;
    }
    void Empty() { foreach(var i in All) host.Hero.Bag.Take(i,host.Hero.Bag[i]); }
    void Regarded(Ties t,float opinion,params string[] homes) { foreach(var h in homes) host.RegardOf(t,h).opinion=opinion; }
    // Whoever asks again after a refusal hears of something else, so a wanted kind of errand comes sooner or later.
    Quest Ask(Neighbour n,Func<Quest,bool> wanted)
    {
        var h=host.HomeOf(n);
        for(int i=0;i<60;i++)
        {
            host.Speak(Owner,Parley.Talk,n);
            var q=host.OfferOf(h);
            if(q==null) return null;
            if(wanted(q)) return q;
            Assert.True(host.Speak(Owner,Parley.Decline,n));
            host.RegardOf(host.Ties,h.Rule.id).served=0;
            host.RegardOf(host.Ties,h.Rule.id).done++;
        }
        return null;
    }

    [UnityTest] public IEnumerator SevenPeopleAndTheirOffices()
    {
        Assert.AreEqual(7,People.Length);
        Assert.AreEqual(7,People.Select(n=>n.GetComponent<VillagerPose>().visual.outfit).Distinct().Count());
        Assert.AreEqual("гетьман",Who(Hetman).craft); Assert.AreEqual("писар",Who(Scribe).craft); Assert.AreEqual("обозний",Who(Stores).craft);
        foreach(var id in new[]{"Hetman","Scribe","Quarter"}) Assert.True(HamletServer.Leads(Of(id)),id);
        Assert.False(HamletServer.Leads(Of("Guard"))); Assert.False(HamletServer.Leads(Of("Smith")));
        for(double at=0;at<20*86400;at+=600)
        {
            float hour=(float)((at/3600+8)%24);
            var spots=People.Select(n=>n.Planned(at)).ToArray();
            for(int i=0;i<spots.Length;i++) for(int j=0;j<i;j++)
                Assert.Greater(Vector3.Distance(spots[i].transform.position,spots[j].transform.position),.5f,$"Hour {hour}: {spots[i].name} and {spots[j].name}");
            // The gate is never left alone, and the patrol is always out.
            Assert.GreaterOrEqual(spots.Count(s=>s.name.StartsWith("Gate") || s.name.StartsWith("Night")),1,"Hour "+hour);
            Assert.GreaterOrEqual(spots.Count(s=>host.watch.Contains(s)),1,"Patrol, hour "+hour);
            foreach(var h in host.Houses) if(h.Rule.army && h.Rule.side==Side.Host && hour>=h.Rule.opens && hour<h.Rule.closes) Assert.True(People.Any(n=>n.home==h.Rule.id && n.Planned(at).act!=Doing.Sleep),h.Rule.id+" "+hour);
        }
        // They live in the clearing and can walk everywhere they have to. Nobody is hunted there.
        var place=host.land.places.Single(p=>p.name=="Військовий табір");
        Assert.True(place.chart);
        var path=new NavMeshPath();
        Assert.True(NavMesh.SamplePosition(host.land.Rest(new Vector3(11,0,-73)),out var gate,2,NavMesh.AllAreas));
        // The hetman holds his court at the Sich, the rest of the army stays in the camp.
        var kish=host.land.places.Single(p=>p.name=="Кіш"); var chair=Who(Hetman);
        Assert.True(NavMesh.SamplePosition(chair.day[0].spots[0].transform.position,out var court,.45f,NavMesh.AllAreas));
        foreach(var s in chair.day.SelectMany(d=>d.spots).Distinct())
        {
            Assert.Less(Vector2.Distance(kish.at,new Vector2(s.transform.position.x,s.transform.position.z)),kish.radius,s.name); Assert.True(host.InYard(s.transform.position),s.name);
            Assert.True(NavMesh.SamplePosition(s.transform.position,out var seat,.6f,NavMesh.AllAreas) && NavMesh.CalculatePath(court.position,seat.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete,s.name);
        }
        foreach(var s in People.Where(n=>n!=chair).SelectMany(n=>n.day).Where(d=>!d.duty).SelectMany(d=>d.spots).Distinct())
        {
            Assert.Less(Vector2.Distance(place.at,new Vector2(s.transform.position.x,s.transform.position.z)),place.radius,s.name);
            Assert.True(host.InYard(s.transform.position),s.name);
            Assert.AreEqual(s.act is Doing.Sleep or Doing.Sit or Doing.Dine or Doing.Talk or Doing.Read,(bool)s.rest,s.name);
            Assert.True(NavMesh.SamplePosition(s.transform.position,out var to,.45f,NavMesh.AllAreas),s.name);
            Assert.True(NavMesh.CalculatePath(gate.position,to.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete,s.name);
        }
        // The road from the hamlet to the gate is open.
        Assert.True(NavMesh.SamplePosition(new Vector3(-2,0,-6),out var home,3,NavMesh.AllAreas));
        Assert.True(NavMesh.CalculatePath(home.position,gate.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete);
        // What they carry: a mace, a feather on the hat, pikes at the gate, a book at the desk.
        yield return Hour(10);
        Stand(new Vector3(-2,0,-70));
        yield return Until(()=>People.All(n=>n==chair || n.Seen),5);
        yield return null; yield return null;
        bool Shows(string who,string thing)=>Who(who).GetComponentsInChildren<Transform>().Any(t=>t.name==thing);
        yield return Visit(Hetman); yield return null;
        Assert.True(Shows(Hetman,"Plume")); Assert.False(Shows(Hetman,"Mace"),"He sits on the high seat");
        Stand(new Vector3(-2,0,-70)); yield return Until(()=>People.All(n=>n==chair || n.Seen),5); yield return null;
        foreach(var n in People.Where(n=>n.At.name.StartsWith("Gate"))) Assert.True(Shows(n.called,"Pike"),n.called);
        yield return Hour(6.6f);
        yield return Visit(Hetman);
        yield return Until(()=>Shows(Hetman,"Mace"),5);
        Assert.True(Shows(Hetman,"Mace"));
        yield return Hour(14.3f);
        Stand(new Vector3(-2,0,-66));
        yield return Until(()=>Who(Scribe).GetComponent<VillagerPose>().Current==VillagerPose.Motion.Read,5);
        Assert.AreEqual(VillagerPose.Motion.Read,Who(Scribe).GetComponent<VillagerPose>().Current);
    }

    [UnityTest] public IEnumerator ALetterGoesThereAndBack()
    {
        yield return Hour(9);
        yield return Visit(Scribe);
        Empty();
        var scribe=Who(Scribe); var home=Of("Scribe");
        Assert.False(host.MetArmy);
        Assert.IsNull(host.OfferOf(home));
        Assert.True(host.Speak(Owner,Parley.Talk,scribe));
        Assert.True(host.MetArmy);
        var q=Ask(scribe,x=>x.target=="Гордій");
        Assert.IsNotNull(q); Assert.AreEqual(QuestKind.Letter,q.kind); Assert.Greater(q.reward,Camp.letter);
        Assert.AreEqual(q,host.OfferOf(home),"The same errand until it is taken or refused");
        float before=host.OpinionOf(home), village=host.Reputation;
        Assert.True(host.Speak(Owner,Parley.Accept,scribe));
        Assert.AreEqual(q,host.ChargeOf(home)); Assert.IsNull(host.OfferOf(home));
        Assert.False(host.Speak(Owner,Parley.Accept,scribe),"One errand of a leader at a time");
        Assert.False(host.Speak(Owner,Parley.Account,scribe),"Not yet");
        Assert.AreEqual(0,q.have);
        // The board by the stall has nothing to do with it.
        Assert.AreEqual(0,host.Quests.Count(x=>x.taken && x.Board));
        yield return Visit("Гордій");
        yield return Until(()=>q.have==1,5);
        Assert.AreEqual(1,q.have);
        Assert.IsNotEmpty(host.Ties.Words); Assert.AreEqual("Гордій",host.Ties.Speaker);
        Assert.AreEqual(scribe.transform.position,host.Whereto(q),"Back to the one who sent it");
        yield return Visit(Scribe);
        int coins=host.Hero.Bag[Item.Coin];
        Assert.True(host.Speak(Owner,Parley.Account,scribe));
        Assert.AreEqual(coins+q.reward,host.Hero.Bag[Item.Coin]);
        Assert.IsNull(host.ChargeOf(home));
        Assert.AreEqual(before+host.TrustBy(q),host.OpinionOf(home),.01f);
        Assert.AreEqual(village,host.Reputation,"The village has heard nothing of it");
    }

    [UnityTest] public IEnumerator StoresAreBroughtInParts()
    {
        yield return Hour(9);
        yield return Visit(Stores);
        Empty();
        var man=Who(Stores); var home=Of("Quarter"); var bag=host.Hero.Bag;
        var q=Ask(man,x=>x.kind==QuestKind.Goods && x.need>2);
        Assert.IsNotNull(q);
        var item=Enum.Parse<Item>(q.target);
        Assert.True(host.Speak(Owner,Parley.Accept,man));
        bag.Add(item,q.need-1);
        Assert.True(host.Speak(Owner,Parley.Account,man));
        Assert.AreEqual(q.need-1,q.have); Assert.AreEqual(0,bag[item]); Assert.AreEqual(0,bag[Item.Coin]);
        // Half of the way is kept when the world is closed.
        var data=host.Capture();
        Assert.IsNull(data.Problem());
        yield return Reopen(data);
        q=host.ChargeOf(Of("Quarter"));
        Assert.IsNotNull(q); Assert.AreEqual(q.need-1,q.have); Assert.AreEqual("Quarter",q.by);
        yield return Visit(Stores);
        host.Hero.Bag.Add(item,3);
        int coins=host.Hero.Bag[Item.Coin];
        Assert.True(host.Speak(Owner,Parley.Account,Who(Stores)));
        Assert.AreEqual(2,host.Hero.Bag[item]);
        Assert.AreEqual(coins+q.reward,host.Hero.Bag[Item.Coin]);
    }

    [UnityTest] public IEnumerator OnlySoManyInADayAndAPromiseIsAPromise()
    {
        yield return Hour(9);
        yield return Visit(Stores);
        Empty();
        var man=Who(Stores); var home=Of("Quarter");
        for(int i=0;i<Camp.daily;i++)
        {
            host.Speak(Owner,Parley.Talk,man);
            Assert.IsNotNull(host.OfferOf(home),"Errand "+i);
            Assert.True(host.Speak(Owner,Parley.Decline,man));
            Assert.IsNull(host.OfferOf(home));
        }
        float opinion=host.OpinionOf(home);
        host.Speak(Owner,Parley.Talk,man);
        Assert.IsNull(host.OfferOf(home),"Enough for today");
        Assert.AreEqual(opinion,host.OpinionOf(home),.01f,"A refusal costs nothing");
        for(int i=0;i<24;i++) host.Advance(3600);
        yield return Hour(9);
        yield return Visit(Stores);
        host.Speak(Owner,Parley.Talk,man);
        Assert.IsNotNull(host.OfferOf(home));
        Assert.True(host.Speak(Owner,Parley.Accept,man));
        opinion=host.OpinionOf(home);
        float village=host.Reputation;
        for(int i=0;i<Camp.days*24+1;i++) host.Advance(3600);
        yield return null; yield return null;
        Assert.IsNull(host.ChargeOf(home),"Too late");
        Assert.Less(host.OpinionOf(home),opinion);
        Assert.AreEqual(village,host.Reputation);
    }

    [UnityTest] public IEnumerator TheHetmanListensToThoseWhomHisMenTrust()
    {
        yield return Hour(9.5f);
        yield return Visit(Hetman);
        Empty();
        var chief=Who(Hetman); var home=Of("Hetman"); var office=home.Rule.office;
        Assert.Less(host.WordFor(home),office.trust);
        Assert.True(host.Speak(Owner,Parley.Talk,chief));
        Assert.IsNull(host.OfferOf(home));
        StringAssert.Contains("писар",host.Ties.Words);
        Regarded(host.Ties,office.trust+5,"Scribe","Quarter");
        Assert.GreaterOrEqual(host.WordFor(home),office.trust);
        host.Speak(Owner,Parley.Talk,chief);
        Assert.IsNotNull(host.OfferOf(home));
        // The writ is for those he trusts himself. It is given once and for ever.
        int writ=Array.FindIndex(home.Rule.services,s=>s.kind==Favour.Writ);
        Assert.IsNotNull(host.Refuses(home,writ));
        Regarded(host.Ties,home.Rule.services[writ].trust,"Hetman");
        Assert.IsNull(host.Refuses(home,writ));
        float bold=host.Boldness(-1); Assert.False(host.HasWrit);
        Assert.True(host.Speak(Owner,Parley.Serve,chief,writ));
        Assert.True(host.HasWrit); Assert.AreEqual(Camp.writ*bold,host.Boldness(-1),.001f);
        Assert.IsNotNull(host.Refuses(home,writ));
        var data=host.Capture();
        Assert.IsNull(data.Problem());
        yield return Reopen(data);
        Assert.True(host.HasWrit);
        // Nonsense in a file is found.
        data.folk.regards.First(r=>r.home=="Hetman").served=-3;
        Assert.IsNotNull(data.Problem());
    }

    [UnityTest] public IEnumerator ABandIsFoundAndScattered()
    {
        yield return Hour(9.5f);
        yield return Visit(Hetman);
        Empty();
        var chief=Who(Hetman); var home=Of("Hetman");
        Regarded(host.Ties,70,"Hetman","Scribe","Quarter");
        var q=Ask(chief,x=>x.Band && x.need==2);
        Assert.IsNotNull(q);
        Assert.True(host.Speak(Owner,Parley.Accept,chief));
        Assert.False(host.Lurking,"Nobody is there while nobody looks for them");
        var way=(host.land.Rest(Vector3.zero)-q.at).normalized;
        Stand(q.at+way*(Camp.wake-6));
        yield return Until(()=>host.Lurking,6);
        Assert.True(host.Lurking);
        var band=Robbers.Where(b=>b.gameObject.activeSelf && b.Alive).ToArray();
        Assert.AreEqual(2,band.Length);
        foreach(var b in band) Assert.Less(Vector3.Distance(b.transform.position,q.at),6);
        yield return new WaitForSecondsRealtime(1);
        foreach(var b in band) Assert.Less(Vector3.Distance(b.transform.position,q.at),6,"They sit and wait");
        Assert.False(host.StartRaid(2),"The same men do not rob the yard");
        // Far away again, and they are gone. Nothing has been counted.
        Stand(q.at+way*(Camp.sleep+30));
        yield return Until(()=>!host.Lurking,6);
        Assert.False(host.Lurking); Assert.AreEqual(0,q.have);
        Stand(q.at+way*(Camp.wake-6));
        yield return Until(()=>host.Lurking,6);
        band=Robbers.Where(b=>b.gameObject.activeSelf && b.Alive).ToArray();
        // A man comes near and they rise.
        Stand(q.at+way*(Camp.notice-3));
        yield return Until(()=>band.All(b=>b.Fights),6);
        Assert.True(band.All(b=>b.Fights),"They have seen him");
        foreach(var b in band) { b.Wound(1000,true); yield return null; }
        yield return Until(()=>q.have==2,6);
        Assert.AreEqual(2,q.have);
        yield return Until(()=>!host.Lurking,8);
        yield return Visit(Hetman);
        int coins=host.Hero.Bag[Item.Coin];
        Assert.True(host.Speak(Owner,Parley.Account,chief));
        Assert.AreEqual(coins+q.reward,host.Hero.Bag[Item.Coin]);
        Assert.IsNull(host.ChargeOf(home));
    }

    [UnityTest] public IEnumerator WhoeverWaitsAtTheHideoutSeesThemCome()
    {
        yield return Hour(9.5f);
        yield return Visit(Hetman);
        Empty();
        var chief=Who(Hetman);
        Regarded(host.Ties,70,"Hetman","Scribe","Quarter");
        var q=Ask(chief,x=>x.Band && x.need==2);
        Assert.IsNotNull(q);
        Assert.True(host.Speak(Owner,Parley.Accept,chief));
        Guest("ivan");
        yield return Until(()=>host.Company.Count==1,8);
        var friend=host.Visitors.Find(x=>x.Id=="ivan");
        Put(friend,host.land.Rest(q.at+Vector3.right*2));
        Stand(q.at);
        yield return Until(()=>host.Lurking,6);
        Assert.True(host.Lurking);
        var band=Robbers.Where(b=>b.gameObject.activeSelf && b.Alive).ToArray();
        Assert.AreEqual(2,band.Length);
        foreach(var b in band) Assert.Greater(Vector3.Distance(b.transform.position,q.at),20,"Nobody grows out of the ground");
        // The road is free, and it does not matter whose hand it was. The learning is his who struck.
        foreach(var b in band) { b.Wound(1000,friend.Fighter); yield return null; }
        yield return Until(()=>q.have==2,4);
        Assert.AreEqual(2,q.have);
        Assert.True(band.All(b=>b.Hands.SetEquals(new[]{friend.Fighter.Key})));
    }

    [UnityTest] public IEnumerator OffersEndAndStrangeTasksAreLeftOut()
    {
        yield return Hour(9);
        yield return Visit(Scribe);
        var scribe=Who(Scribe); var home=Of("Scribe");
        host.Speak(Owner,Parley.Talk,scribe);
        Assert.IsNotNull(host.OfferOf(home));
        int served=host.RegardOf(host.Ties,"Scribe").served;
        host.Advance(3600*6); host.Advance(3600*6+60);
        yield return null; yield return null;
        Assert.IsNull(host.OfferOf(home)); Assert.IsFalse(host.Ties.offers.ContainsKey("Scribe"));
        Assert.AreEqual(served,host.RegardOf(host.Ties,"Scribe").served,"An offer nobody answered is not a refusal");
        yield return Hour(9);
        yield return Visit(Scribe);
        host.Speak(Owner,Parley.Talk,scribe);
        Assert.True(host.Speak(Owner,Parley.Accept,scribe));
        var data=host.Capture();
        var good=data.quests.Single(x=>x.taken);
        // Somebody this world does not know has asked, or is asked for. Such a task would never end.
        var a=good.Shift(0); a.id="a"; a.by="Nobody";
        var b=good.Shift(0); b.id="b"; b.target="Нема такого";
        var old=good.Shift(0); old.id="c"; old.by=null; old.kind=QuestKind.Goods; old.target="Wood";
        data.quests=data.quests.Concat(new[]{a,b,old}).ToArray();
        yield return Reopen(data);
        CollectionAssert.AreEquivalent(new[]{good.id,"c"},host.Quests.Where(x=>x.taken).Select(x=>x.id));
        Assert.True(host.Quests.Single(x=>x.id=="c").Board);
        var bad=good.Shift(0); bad.have=bad.need+1; Assert.False(bad.Good());
        bad=good.Shift(0); bad.until=double.PositiveInfinity; Assert.False(bad.Good());
        bad=good.Shift(0); bad.at.y=float.NaN; Assert.False(bad.Good());
    }

    IEnumerator Reopen(SaveData data)
    {
        Assert.IsNull(data.Problem());
        Link.Close();
        yield return Until(()=>!Link.Current && !GameObject.Find("Link"),5);
        var folder=Path.Combine(Application.temporaryCachePath,"camp-"+Guid.NewGuid().ToString("N"));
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

    [UnityTest] public IEnumerator AGuestHasErrandsOfHisOwn()
    {
        yield return Hour(9);
        var g=Guest("ivan");
        yield return Until(()=>host.Company.Count==1 && g.IsConnectedClient,8);
        yield return new WaitForSecondsRealtime(.3f);
        var v=host.Visitors.Find(x=>x.Id=="ivan");
        var scribe=Who(Scribe); var home=Of("Scribe");
        void Say(Parley act,string who,int index=0)=>Tell(g,w=>{ w.Write((byte)25); w.Write((byte)act); w.Write(who); w.Write((byte)index); w.Write(0); },"ask");
        Put(v,host.land.Rest(scribe.transform.position+scribe.transform.right*1.6f));
        Say(Parley.Talk,Scribe);
        yield return Until(()=>v.Ties.offers.ContainsKey("Scribe"),4);
        Assert.True(v.Ties.offers.ContainsKey("Scribe"));
        Assert.IsNull(host.OfferOf(home),"It is not for the host");
        Say(Parley.Accept,Scribe);
        yield return Until(()=>v.Errands.taken.Count==1,4);
        var q=v.Errands.taken.Single();
        Assert.AreEqual("Scribe",q.by); Assert.AreEqual(QuestKind.Letter,q.kind);
        Assert.IsNull(host.ChargeOf(home));
        // Nobody reports what is not done, and nonsense changes nothing.
        Say(Parley.Account,Scribe); Say(Parley.Accept,Scribe); Say(Parley.Accept,"Данило"); Say(Parley.Account,"Нема такого");
        yield return new WaitForSecondsRealtime(.8f);
        Assert.AreEqual(1,v.Errands.taken.Count); Assert.AreEqual(0,q.have);
        var to=Who(q.target)?Who(q.target).transform.position:q.at;
        Put(v,host.land.Rest(to+Vector3.right*1.4f));
        yield return Until(()=>q.have==1,5);
        Assert.AreEqual(1,q.have,q.target);
        Put(v,host.land.Rest(scribe.transform.position+scribe.transform.right*1.6f));
        int coins=v.Fighter.Bag[Item.Coin];
        float mine=host.RegardOf(host.Ties,"Scribe").opinion, his=host.RegardOf(v.Ties,"Scribe").opinion;
        Say(Parley.Account,Scribe);
        yield return Until(()=>v.Errands.taken.Count==0,4);
        Assert.AreEqual(0,v.Errands.taken.Count);
        Assert.AreEqual(coins+q.reward,v.Fighter.Bag[Item.Coin]);
        Assert.Greater(host.RegardOf(v.Ties,"Scribe").opinion,his);
        Assert.AreEqual(mine,host.RegardOf(host.Ties,"Scribe").opinion);
        // What he has promised waits for him when he comes back.
        Assert.AreEqual(1,host.Company.Count);
        Assert.IsNull(host.Capture().Problem());
    }
}
