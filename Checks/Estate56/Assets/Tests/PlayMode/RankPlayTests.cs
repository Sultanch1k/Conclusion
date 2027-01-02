using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

// Service in the army: a man of the camp holds every rank until a player earns it. The paper, the score, the days, the warnings and the decrees.
public class RankPlayTests : WirePlay
{
    const string Owner=HamletServer.Owner, Hetman="Богдан Хмельницький", Scribe="Іван Виговський", Stores="Іван Чорнота";
    RankRules Rules=>host.farm.ranks;
    Rank Called(string id)=>Array.Find(Rules.list,k=>k.id==id);
    RankNews News(string id)=>host.NewsOf(Called(id));
    Neighbour Who(string n)=>host.NeighbourNamed(n);
    FolkHouse Of(string id)=>host.Houses.First(h=>h.Rule.id==id);
    float Clock=>(float)((host.Seconds/3600+8)%24);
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
    // From ten in the morning to ten in the next one.
    IEnumerator NextDay(string who) { for(int i=0;i<24;i++) host.Advance(3600); yield return Hour(10); yield return Visit(who); }
    void Learn(StudyData s,params Course[] all) { s.passed=all.Select(c=>c.ToString()).ToArray(); s.days=new int[all.Length]; }
    Regard Regarded(Ties t,string home,float opinion,int done=0) { var r=host.RegardOf(t,home); r.opinion=opinion; r.done=done; return r; }
    // An errand for this leader is brought to its end.
    void Errand(string home,Fighter f,string from="")=>host.Serviced(f,Of(home),new Quest{by=home,from=from});
    // The scribe takes the hero into his service.
    IEnumerator Serve()
    {
        yield return Hour(10);
        yield return Visit(Scribe);
        Learn(host.StudyOf(host.Hero),Course.Diplomacy);
        Regarded(host.Ties,"Scribe",70,10);
        Assert.True(host.Speak(Owner,Parley.Plead,Who(Scribe)));
        host.Advance(3600*Rules.thinks+60);
        Assert.True(News("Penman").mine);
    }

    // The ladder has a test of its own, see PowersPlayTests. Here it is about the service.
    void Easy() { Rules.proven=Rules.sureties=Rules.feast=0; Rules.rival=43; host.InitRanks(); }
    [UnityTest] public IEnumerator AtFirstTheMenOfTheCampServe()
    {
        Easy();
        yield return Hour(10);
        Assert.AreEqual(3,Rules.list.Count(k=>host.SideOf(k)==Side.Host));
        Assert.AreEqual(3,Rules.list.Count(k=>host.SideOf(k)==Side.Crown));
        CollectionAssert.AreEquivalent(Rules.list.Select(k=>k.id),host.Ranks.Select(n=>n.id));
        Assert.AreEqual(2,host.townRoad.Length);
        CollectionAssert.AllItemsAreNotNull(host.townRoad);
        foreach(var k in Rules.list)
        {
            var n=host.NewsOf(k);
            Assert.False(n.player); Assert.False(n.mine); Assert.AreEqual(k.man,n.name);
            Assert.AreEqual(k.name,host.TitleOf(Who(k.man)));
            Assert.That(n.rival,Is.InRange(Rules.rival-Rules.spread-.1f,Rules.rival+Rules.spread+.1f));
            CollectionAssert.Contains(host.Choices(k),n.pick,"He has decided something sensible");
            Assert.IsNotEmpty(host.DecreeLine(k,n.pick)); Assert.IsNotEmpty(host.NameOf(k,n.pick));
            Assert.True(HamletServer.Leads(host.Houses.First(h=>h.Rule.id==k.home)),k.home);
        }
        Assert.IsNull(host.MyRank);
        // Two places at the bridge, at the yard and at every lot.
        Assert.AreEqual((2+host.land.lots.Length)*2,host.watch.Length); CollectionAssert.AllItemsAreNotNull(host.watch);
        // The patrol stands where it is sent, by day and by night.
        foreach(var (pick,at) in new[]{(HamletServer.Road,0),(HamletServer.Yard,1),("lot3",5)})
        {
            host.Order("Otaman",pick);
            Assert.AreEqual(host.watch[at*2],Who("Данило").Planned(host.Seconds),pick);
            var night=host.Seconds+12*3600;
            Assert.AreEqual(host.watch[at*2+1],Who("Грицько").Planned(night),pick);
            Assert.False(Array.IndexOf(host.watch,Who("Яків").Planned(night))>=0,"The gate is kept");
        }
        // The signs of service are at the belts.
        yield return Visit("Семен");
        yield return new WaitForSecondsRealtime(.8f);
        Assert.AreEqual("Penman",host.WornBy(Who("Семен").transform)); Assert.AreEqual("Otaman",host.WornBy(Who("Данило").transform)); Assert.AreEqual("Steward",host.WornBy(Who("Яків").transform));
        Assert.IsNull(host.WornBy(host.player.transform));
        // Three mornings give three sensible days, the same in every world with this number.
        for(int i=0;i<3;i++)
        {
            yield return NextDay("Семен");
            foreach(var k in Rules.list) CollectionAssert.Contains(host.Choices(k),host.NewsOf(k).pick);
        }
    }

    [UnityTest] public IEnumerator ARankIsEarnedAndEveryRefusalHasAReason()
    {
        Easy();
        yield return Hour(10);
        yield return Visit(Scribe);
        var man=Who(Scribe); var k=Called("Penman");
        Assert.False(host.Speak(Owner,Parley.Plead,man));
        StringAssert.Contains("дипломатія",host.Unfit(k));
        Learn(host.StudyOf(host.Hero),Course.Tactics);
        StringAssert.Contains("дипломатія",host.Unfit(k),"It is not the right paper");
        Learn(host.StudyOf(host.Hero),Course.Administration);
        StringAssert.Contains("приязнь",host.Unfit(k));
        Regarded(host.Ties,"Scribe",Rules.asks);
        Assert.IsNull(host.Unfit(k));
        // LOGIC 11.2, by hand: one paper, the mean of three leaders, his own regard.
        float start=host.farm.folk.start, trust=(Rules.asks+start*2)/3;
        Assert.AreEqual(10+.3f*trust+.2f*Rules.asks,host.MeritOf(k).Total,.01f);
        Assert.Less(host.MeritOf(k).Total,News("Penman").rival);
        Assert.True(host.Speak(Owner,Parley.Plead,man));
        Assert.False(host.Speak(Owner,Parley.Plead,man),"Once is enough");
        Assert.Greater(News("Penman").answer,host.Seconds);
        host.Advance(600);
        Assert.Greater(News("Penman").answer,0,"He thinks");
        host.Advance(3600*Rules.thinks);
        Assert.AreEqual(-1,News("Penman").answer); Assert.False(News("Penman").player);
        StringAssert.Contains("Відмовлено",host.Ties.Regards["Scribe"].verdict); StringAssert.Contains("Семен",host.Ties.Regards["Scribe"].verdict); StringAssert.Contains("бракує",host.Ties.Regards["Scribe"].verdict);

        // More errands, and the word of the hetman.
        Regarded(host.Ties,"Scribe",60,6); Regarded(host.Ties,"Hetman",Rules.allied);
        var m=host.MeritOf(k);
        Assert.AreEqual(Rules.skill*4,m.skill); Assert.AreEqual(Rules.ally,m.ally);
        Assert.Greater(m.Total,News("Penman").rival);
        Assert.True(host.Speak(Owner,Parley.Plead,man));
        host.Advance(3600*Rules.thinks+60);
        Assert.True(News("Penman").mine); Assert.AreEqual(k,host.MyRank); Assert.IsNull(host.TitleOf(Who("Семен")));
        StringAssert.Contains("призначено",host.Ties.Regards["Scribe"].verdict);
        yield return new WaitForSecondsRealtime(.8f);
        Assert.AreEqual("Penman",host.WornBy(host.player.transform)); Assert.IsNull(host.WornBy(Who("Семен").transform));
        // One rank for one man.
        Regarded(host.Ties,"Quarter",90,10);
        Learn(host.StudyOf(host.Hero),Course.Administration,Course.Supply);
        yield return Visit(Stores);
        Assert.False(host.Speak(Owner,Parley.Plead,Who(Stores)));
        StringAssert.Contains("на службі",host.Unfit(Called("Steward")));
        // It is still his when the world is opened again.
        yield return Reopen(host.Capture());
        Assert.True(News("Penman").mine); Assert.False(News("Steward").player); Assert.False(News("Otaman").player);
    }

    [UnityTest] public IEnumerator DaysOfServiceArePaidAndIdleOnesAreCounted()
    {
        Easy();
        yield return Serve();
        var man=Who(Scribe); var r=host.Ties.Regards["Scribe"]; var k=Called("Penman"); var bag=host.Hero.Bag;
        Assert.False(host.Speak(Owner,Parley.Wage,man),"Nothing is earned yet");
        for(int day=1;day<=Rules.days;day++)
        {
            Assert.False(News("Penman").did);
            Errand("Quarter",host.Hero); Assert.False(News("Penman").did,"That was for somebody else");
            Errand("Scribe",host.Hero); Errand("Scribe",host.Hero);
            Assert.True(News("Penman").did);
            yield return NextDay(Scribe);
            Assert.AreEqual(day*k.pay+(day==Rules.days?Rules.bonus:0),r.owed); Assert.AreEqual(day%Rules.days,News("Penman").served);
        }
        Assert.AreEqual(1,r.terms); Assert.True(News("Penman").mine);
        Assert.AreEqual(Rules.term,host.MeritOf(k).terms);
        int coins=bag[Item.Coin];
        Assert.True(host.Speak(Owner,Parley.Wage,man));
        Assert.AreEqual(coins+Rules.days*k.pay+Rules.bonus,bag[Item.Coin]); Assert.AreEqual(0,r.owed);

        // A day without a deed is a warning, a deed wipes it out, three in a row are the end.
        yield return NextDay(Scribe);
        Assert.AreEqual(1,News("Penman").strikes); StringAssert.Contains("Попередження 1",r.verdict);
        Errand("Scribe",host.Hero);
        yield return NextDay(Scribe);
        Assert.AreEqual(0,News("Penman").strikes);
        for(int i=1;i<Rules.warnings;i++) { yield return NextDay(Scribe); Assert.AreEqual(i,News("Penman").strikes); }
        yield return NextDay(Scribe);
        Assert.False(News("Penman").player); Assert.AreEqual("Семен",News("Penman").name); Assert.AreEqual(1,r.scandals);
        StringAssert.Contains("звільнено",r.verdict);
        Assert.AreEqual(Rules.scandal,host.MeritOf(k).scandals);
        // What he has earned before is still his, and he may ask again.
        Assert.AreEqual(k.pay,r.owed);
        Assert.IsNull(host.Unfit(k));
        r.opinion=100; r.done=20;
        Assert.True(host.Speak(Owner,Parley.Plead,man));
        host.Advance(3600*Rules.thinks+60);
        Assert.True(News("Penman").mine,r.verdict);
        // Leaving in peace is no scandal.
        Assert.True(host.Speak(Owner,Parley.Resign,man));
        Assert.False(News("Penman").player); Assert.AreEqual(1,r.scandals);
        Assert.False(host.Speak(Owner,Parley.Resign,man));
        // Whoever leaves and comes back in one day is paid for one day. The decree of that day stays.
        yield return NextDay(Scribe);
        r.owed=0;
        void Again() { Assert.True(host.Speak(Owner,Parley.Plead,man),host.Unfit(k)); host.Advance(3600*Rules.thinks+60); Assert.True(News("Penman").mine,r.verdict); }
        Again();
        Assert.True(host.Speak(Owner,Parley.Decree,man,0));
        Errand("Scribe",host.Hero);
        Assert.True(host.Speak(Owner,Parley.Resign,man)); Assert.AreEqual(k.pay,r.owed);
        Assert.AreEqual(host.Choices(k)[0],News("Penman").pick);
        Again();
        Assert.False(host.Speak(Owner,Parley.Decree,man,1),"One decree a day, whoever gives it");
        Errand("Scribe",host.Hero);
        // It is past noon already, so one morning comes till ten.
        yield return Hour(10); yield return Visit(Scribe);
        Assert.AreEqual(k.pay,r.owed); Assert.AreEqual(0,News("Penman").served); Assert.AreEqual(0,News("Penman").strikes);
        // The coins wait for him even when he does not serve any more.
        Assert.True(host.Speak(Owner,Parley.Resign,man));
        coins=bag[Item.Coin];
        Assert.True(host.Speak(Owner,Parley.Wage,man)); Assert.AreEqual(coins+k.pay,bag[Item.Coin]);
    }

    [UnityTest] public IEnumerator ADecreeChangesTheDayForEverybody()
    {
        Easy();
        yield return Serve();
        var man=Who(Scribe); var k=Called("Penman"); var market=host.Market;
        var choices=host.Choices(k);
        int salt=choices.IndexOf(Item.Saltpeter.ToString());
        Assert.GreaterOrEqual(salt,0);
        Assert.False(host.Speak(Owner,Parley.Decree,man,choices.Count),"Nonsense");
        Assert.True(host.Speak(Owner,Parley.Decree,man,salt));
        Assert.False(host.Speak(Owner,Parley.Decree,man,0),"One decree a day");
        Assert.True(News("Penman").chosen); Assert.AreEqual("Saltpeter",News("Penman").pick);
        // The cart brings what the letter asks for, even when the shelf is full enough and the way is not worth it.
        while(market.Goods[Item.Saltpeter]>0) market.Goods.Take(Item.Saltpeter,1);
        market.Goods.Add(Item.Saltpeter,market.Target(salt));
        for(int i=0;i<96 && !market.Away;i++) host.Advance(900);
        Assert.True(market.Away,"The cart has left");
        Assert.True(market.Trip.goods.Any(a=>a.item=="Saltpeter" && a.n>0));
        // A guarded road is a safe road.
        yield return Hour(10);
        host.Order("Otaman",HamletServer.Road);
        market.Trip.back=host.Seconds+60;
        for(int i=0;i<market.Trip.goods.Length;i++) market.Trip.goods[i].n=2;
        int had=market.Goods[Item.Saltpeter];
        host.marketConfig.trade.risk=1;
        try { host.Advance(300); } finally { host.marketConfig.trade.risk=.06f; }
        Assert.False(market.Away); Assert.AreEqual(had+2,market.Goods[Item.Saltpeter]);

        // The army pays more and takes more.
        var home=Of("Quarter"); var want=home.Rule.wants[0]; var other=home.Rule.wants[1];
        host.Order("Steward",other.item.ToString());
        Assert.AreEqual(want.pay,host.PayFor(home,want));
        host.Order("Steward",want.item.ToString());
        Assert.AreEqual(Mathf.CeilToInt(want.pay*Rules.dear),host.PayFor(home,want)); Assert.AreEqual(want.full*Rules.more,host.Hold(home,want));
        foreach(var h in host.Houses.Where(h=>h.Rule.side==Side.Host && !HamletServer.Leads(h))) foreach(var w in h.Rule.wants) Assert.AreEqual(w.pay,host.PayFor(h,w),"The village pays as before");
        yield return Visit(Stores);
        var bag=host.Hero.Bag;
        foreach(var i in Enumerable.Range(0,(int)Item.Count).Select(i=>(Item)i)) bag.Take(i,bag[i]);
        bag.Add(want.item,1);
        Assert.True(host.Speak(Owner,Parley.Give,Who(Stores),0,1));
        Assert.AreEqual(Mathf.CeilToInt(want.pay*Rules.dear),bag[Item.Coin]);
        // What was bought above the usual measure does not vanish when the decree is over.
        home.stock[(int)want.item]=want.full*2-5;
        host.Order("Steward",other.item.ToString());
        yield return NextDay(Stores);
        Assert.GreaterOrEqual(home.Has(want.item),want.full*2-5-want.use); Assert.AreEqual(0,host.Room(home,want));
    }

    [UnityTest] public IEnumerator TheWatchTurnsRobbersAway()
    {
        Easy();
        yield return Hour(10);
        host.Order("Otaman",HamletServer.Yard);
        var raid=host.Capture().raid;
        raid.at=host.Seconds+30; raid.day=host.Days;
        var data=host.Capture();
        data.raid=raid;
        yield return Reopen(data);
        Assert.True(host.Guarded(HamletServer.Yard));
        host.Advance(60);
        yield return null; yield return null; yield return null;
        Assert.False(host.Raiding,"The watch has met them");
        Assert.Less(host.Capture().raid.at,0); Assert.AreEqual(host.Days,host.Capture().raid.last);
        // The same day without the watch.
        data.folk.ranks.First(x=>x.id=="Otaman").pick=HamletServer.Road;
        yield return Reopen(data);
        host.Advance(60);
        yield return Until(()=>host.Raiding,3);
        Assert.True(host.Raiding);
    }

    [UnityTest] public IEnumerator TwoWantOneRankAndOneSendsTheOther()
    {
        Easy();
        yield return Hour(10);
        var g=Guest("ivan");
        yield return Until(()=>host.Company.Count==1 && g.IsConnectedClient,8);
        yield return new WaitForSecondsRealtime(.3f);
        var v=host.Visitors.Find(x=>x.Id=="ivan");
        var man=Who(Scribe); var k=Called("Penman");
        void Say(Parley act,int index=0)=>Tell(g,w=>{ w.Write((byte)25); w.Write((byte)act); w.Write(Scribe); w.Write((byte)index); w.Write(0); },"ask");
        // Without a paper nobody listens to him.
        Put(v,host.land.Rest(man.transform.position+man.transform.right*1.6f));
        Say(Parley.Plead); Say(Parley.Decree); Say(Parley.PassOn); Say(Parley.Wage); Say(Parley.Resign);
        yield return new WaitForSecondsRealtime(.8f);
        Assert.AreEqual(0,News("Penman").others); Assert.False(News("Penman").player);
        // Both ask, the better one gets it.
        Learn(v.Study,Course.Diplomacy); Learn(host.StudyOf(host.Hero),Course.Diplomacy);
        Regarded(v.Ties,"Scribe",70,6); Regarded(host.Ties,"Scribe",80,10);
        yield return Visit(Scribe);
        Assert.True(host.Speak(Owner,Parley.Plead,man));
        Say(Parley.Plead);
        yield return Until(()=>News("Penman").others==1,4);
        Assert.AreEqual(1,News("Penman").others);
        host.Advance(3600*Rules.thinks+60);
        Assert.True(News("Penman").mine);
        StringAssert.Contains("Відмовлено",v.Ties.Regards["Scribe"].verdict); StringAssert.Contains(News("Penman").name,v.Ties.Regards["Scribe"].verdict);
        // The guest sees who holds it, and no letter says who that is for the host.
        var letter=host.LetterFor(v);
        var his=letter.ranks.First(x=>x.id=="Penman");
        Assert.True(his.player); Assert.False(his.mine); Assert.AreEqual(0,his.slot); Assert.AreEqual(0,his.served);
        Assert.AreEqual(0,letter.now.ranks.Length);
        StringAssert.DoesNotContain("guest-",JsonUtility.ToJson(letter));

        // An errand goes from hand to hand, and both have something from it.
        host.Speak(Owner,Parley.Talk,man);
        var q=host.OfferOf(Of("Scribe"));
        Assert.IsNotNull(q);
        int reward=q.reward;
        Assert.True(host.Speak(Owner,Parley.PassOn,man));
        Assert.True(News("Penman").posted); Assert.IsNull(host.OfferOf(Of("Scribe")));
        Assert.False(host.Speak(Owner,Parley.PassOn,man));
        Regarded(v.Ties,"Scribe",12);
        Say(Parley.Talk);
        yield return Until(()=>v.Ties.offers.ContainsKey("Scribe"),4);
        var passed=v.Ties.offers["Scribe"];
        Assert.True(passed.Passed); Assert.AreEqual(Mathf.RoundToInt(reward*Rules.passed),passed.reward);
        Say(Parley.Accept);
        yield return Until(()=>v.Errands.taken.Count==1,4);
        Assert.AreEqual(1,v.Errands.taken.Count); Assert.False(News("Penman").posted);
        var t=v.Errands.taken[0];
        t.have=t.need;
        float regard=host.Ties.Regards["Scribe"].opinion;
        Put(v,host.land.Rest(man.transform.position+man.transform.right*1.6f));
        Say(Parley.Account);
        yield return Until(()=>v.Errands.taken.Count==0,4);
        Assert.AreEqual(0,v.Errands.taken.Count);
        Assert.True(News("Penman").did,"His day of service is done by the hands of another");
        Assert.AreEqual(Mathf.Min(100,regard+Rules.credit),host.Ties.Regards["Scribe"].opinion,.01f);

        // A namesake in the same rank does not get the deeds of the one before him.
        int term=host.Capture().folk.ranks.First(x=>x.id=="Penman").tenure;
        Assert.AreEqual(term,t.tenure);
        regard=host.Ties.Regards["Scribe"].opinion;
        host.Serviced(v.Fighter,Of("Scribe"),new Quest{by="Scribe",from=News("Penman").name,tenure=term-1});
        Assert.AreEqual(regard,host.Ties.Regards["Scribe"].opinion,.001f);

        // Even the hetman listens to a beginner when his otaman has sent him.
        var chief=Who("Богдан Хмельницький");
        Regarded(v.Ties,"Hetman",20); Regarded(v.Ties,"Quarter",20);
        var ranks=host.Capture().folk.ranks;
        ranks.First(x=>x.id=="Otaman").order=new[]{new Quest{id="sent",kind=QuestKind.Goods,target="Food",need=5,reward=90,by="Hetman",from="Данило",until=host.Seconds+9000}};
        Put(v,host.land.Rest(chief.transform.position+chief.transform.right*1.6f));
        Tell(g,w=>{ w.Write((byte)25); w.Write((byte)Parley.Talk); w.Write(chief.called); w.Write((byte)0); w.Write(0); },"ask");
        yield return Until(()=>v.Ties.offers.ContainsKey("Hetman"),4);
        Assert.AreEqual("sent",v.Ties.offers["Hetman"].id);
        v.Ties.offers.Clear();
        Put(v,host.land.Rest(man.transform.position+man.transform.right*1.6f));

        // The guest becomes better. At the end of the term the rank goes over to him with honour.
        Regarded(v.Ties,"Scribe",100,20); Regarded(v.Ties,"Hetman",70); Regarded(host.Ties,"Scribe",50,2);
        Say(Parley.Plead);
        yield return Until(()=>News("Penman").others==1,4);
        host.Advance(3600*Rules.thinks+60);
        Assert.True(News("Penman").mine,"Not before the term is over");
        for(int i=0;i<Rules.days;i++) { Errand("Scribe",host.Hero); yield return NextDay(Scribe); }
        Assert.True(News("Penman").player); Assert.False(News("Penman").mine); Assert.AreEqual(v.Slot,News("Penman").slot);
        Assert.AreEqual(1,host.Ties.Regards["Scribe"].terms); Assert.AreEqual(0,host.Ties.Regards["Scribe"].scandals);
        Assert.AreEqual(k.name,host.TitleOf(v.Slot));
        yield return new WaitForSecondsRealtime(.8f);
        Assert.AreEqual("Penman",host.WornBy(v.transform));

        // He goes away. The rank waits for him in the file, with a score nobody has to count again.
        g.Shutdown();
        yield return Until(()=>host.Company.Count==0,8);
        Assert.True(News("Penman").player); Assert.AreEqual(-1,News("Penman").slot);
        var data=host.Capture();
        yield return Reopen(data);
        Assert.True(News("Penman").player); Assert.False(News("Penman").mine);
        yield return NextDay(Scribe);
        Assert.AreEqual(0,data.folk.ranks.First(x=>x.id=="Penman").strikes);
        Assert.True(News("Penman").player,"Whoever is away is not idle");
        // Nobody waits for ever when somebody else asks.
        Regarded(host.Ties,"Scribe",80,10);
        Assert.True(host.Speak(Owner,Parley.Plead,Who(Scribe)));
        double asked=host.Seconds;
        for(int i=0;i<(Rules.waits+2)*8 && !News("Penman").mine;i++) host.Advance(10800);
        Assert.Less(host.Seconds-asked,(Rules.waits+1)*86400); Assert.Greater(host.Seconds-asked,(Rules.waits-2)*86400);
        Assert.True(News("Penman").mine,host.Ties.Regards["Scribe"].verdict);
        // Nonsense in a file is found.
        data=host.Capture();
        data.folk.ranks[0].strikes=-1; Assert.IsNotNull(data.Problem());
        data.folk.ranks[0].strikes=0; Assert.IsNull(data.Problem());
        data.folk.ranks[0].pleas=new[]{new Plea{who="x",score=float.NaN}}; Assert.IsNotNull(data.Problem());
    }

    IEnumerator Reopen(SaveData data)
    {
        Assert.IsNull(data.Problem());
        Link.Close();
        yield return Until(()=>!Link.Current && !GameObject.Find("Link"),5);
        var folder=Path.Combine(Application.temporaryCachePath,"rank-"+Guid.NewGuid().ToString("N"));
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
