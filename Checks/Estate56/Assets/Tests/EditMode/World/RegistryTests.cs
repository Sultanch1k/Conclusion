using System;
using System.Collections.Generic;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;

public sealed class RegistryTests
{
    // A world of paper: purses, treasuries, and what stands on the yards.
    sealed class Paper : IEstateWorld
    {
        public readonly Dictionary<string,int> purse=new(), state=new(), stamp=new(); public readonly HashSet<string> houses=new(), away=new();
        public readonly List<string> moves=new(); public string ruler; public bool archive=true; public int kept;
        public int Coins(string k)=>away.Contains(k)?0:purse.GetValueOrDefault(k);
        public bool Charge(string k,int n) { if(away.Contains(k) || purse.GetValueOrDefault(k)<n) return false; purse[k]-=n; return true; }
        public string Ruler(Address a)=>ruler ?? a.side.ToString();
        public void Collect(string s,int n)=>state[s]=state.GetValueOrDefault(s)+n;
        public string[] Works(Address a)=>houses.Contains(a.id)?new[]{"хата"}:new string[0];
        public int Stamp(Address a)=>stamp.GetValueOrDefault(a.id);
        public bool House(Address a)=>houses.Contains(a.id);
        public void Leave(Title56 t,Household56 h,bool bare)=>moves.Add("-"+h.id+t.address);
        public void Enter(Title56 t,Household56 h)=>moves.Add("+"+h.id+t.address);
        public string Describe(Title56 t)=>archive?"{\"yard\":\""+t.address+"\"}":"";
        public bool Tell(string k,string text)=>!away.Contains(k);
        public void Keep()=>kept++;
        public string Barred(Address a)=>null;
        public long All=>purse.Values.Sum(x=>(long)x)+state.Values.Sum(x=>(long)x);
    }
    Paper w; RealtyData d; RealtyRules r; Registry g; Address[] map; long total;
    [SetUp] public void Begin()
    {
        var l=new List<Address>(); int lot=0;
        foreach(Side s in Enum.GetValues(typeof(Side)))
        {
            for(int i=0;i<4;i++) { l.Add(new Address{id="Д-"+(lot+1),name="Двір "+(lot+1),deed=Deed56.Yard,grade=Grade.Cottage,side=s,lot=lot}); lot++; }
            l.Add(new Address{id="К-"+s,name="Дім "+s,deed=Deed56.Flats,grade=Grade.Flat,side=s}); l.Add(new Address{id="З-"+s,name="Заїзд "+s,deed=Deed56.Inn,grade=Grade.Room,side=s});
            l.Add(new Address{id="П-"+s,name="Поле "+s,deed=Deed56.Field,grade=Grade.Acre,side=s,lot=Lands.Acre+(int)s});
        }
        map=l.ToArray(); w=new Paper(); d=new RealtyData{market=true,day=86400}; r=new RealtyRules{personal=false,hourly=false}; g=new Registry(d,r,map,w);
        for(int i=0;i<6;i++) { w.purse["p"+i]=10000; g.Enrol("p"+i,"Гравець "+i,Side.Host); }
        total=Sum();
    }
    long Sum()=>w.All+g.Balance();
    Household56 H(int i)=>g.ByKey("p"+i);
    Title56 Take(int who,string yard="Д-1") { var s=g.Buy(H(who),yard,g.Price(g.Of(yard))); Assert.IsTrue(s.ok,s.text); return g.TitleAt(yard); }
    void Days(double n) { for(double left=n*24;left>1e-6;left-=1) g.Tick(Math.Min(1,left)*3600); }
    void Work(int i) { g.Act("p"+i,Effort.Harvest,"жито"+d.clock); g.Act("p"+i,Effort.Craft,"лава"+d.clock); }
    void Again() { var json=JsonUtility.ToJson(d); d=JsonUtility.FromJson<RealtyData>(json); g=new Registry(d,r,map,w); }

    [Test] public void FirstYardCostsItsPriceAndOnlyOnce()
    {
        var t=Take(0); Assert.AreEqual(9100,w.purse["p0"]); Assert.AreEqual(900,w.state["Host"]); Assert.AreEqual(total,Sum());
        Assert.IsFalse(g.Buy(H(0),"Д-2",900).ok,"one yard for a household"); Assert.IsFalse(g.Buy(H(1),"Д-1",900).ok);
        Assert.AreEqual(0,g.Seat(H(0))); Assert.AreEqual(Lands.Room+1,g.Seat(H(1))); Assert.AreEqual("",t.busy);
    }
    [Test] public void RequestRepeatedIsAnsweredOnce()
    {
        for(int i=0;i<3;i++) Assert.IsTrue(g.Once("p0",77,()=>g.Buy(H(0),"Д-1",900)).ok);
        Assert.AreEqual(9100,w.purse["p0"]); Again(); Assert.IsTrue(g.Once("p0",77,()=>"знову").ok);
        Assert.IsFalse(g.Once("p0",78,()=>g.Buy(H(0),"Д-1",900)).ok);
    }
    [Test] public void SaleMovesTheRightAndCancelsOldKeys()
    {
        var t=Take(0); g.Invite(H(0),H(2).id,Leave56.Enter|Leave56.Store); Assert.AreEqual(Leave56.Enter|Leave56.Store,g.RightsOn(0,"p2"));
        int old=t.version; Assert.IsTrue(g.Sell(H(0),t.id,old,2000).ok); var o=g.OfferOn("Д-1");
        Assert.IsFalse(g.Accept(H(0),o.id,o.version,2000).ok,"his own yard");
        Assert.IsFalse(g.Accept(H(1),o.id,o.version,1999).ok); w.stamp["Д-1"]=5; Assert.IsFalse(g.Accept(H(1),o.id,o.version,2000).ok,"rebuilt");
        Assert.IsTrue(g.Accept(H(1),o.id,o.version,2000).ok); Assert.IsFalse(g.Accept(H(2),o.id,o.version,2000).ok,"the second buyer");
        Assert.AreEqual(H(1).id,t.who); Assert.AreNotEqual(old,t.version); Assert.AreEqual(Leave56.None,g.RightsOn(0,"p2"));
        Assert.AreEqual(1900,H(0).coins); Assert.AreEqual(total,Sum()); Assert.IsFalse(g.MoveOut(H(0),t.id,old).ok);
    }
    [Test] public void DebtOfTheSellerIsPaidOutOfThePrice()
    {
        var t=Take(0); Work(0); Days(8); Assert.AreEqual(40,g.Debt(t)); g.Sell(H(0),t.id,t.version,1000); var o=g.OfferOn("Д-1");
        Assert.AreEqual(910,g.Net(t,1000)); Assert.IsTrue(g.Accept(H(1),o.id,o.version,1000).ok);
        Assert.AreEqual(910,H(0).coins); Assert.AreEqual(0,g.Debt(t)); Assert.AreEqual(total,Sum());
    }
    [Test] public void EveryStepOfADealSurvivesAStop([Values(0,1,2,3,4)] int step)
    {
        var t=Take(0); g.Sell(H(0),t.id,t.version,3000); var o=g.OfferOn("Д-1"); g.StopAfter=step;
        Assert.Throws<Registry.Stopped>(()=>g.Accept(H(1),o.id,o.version,3000)); Assert.AreEqual(total,Sum(),"nothing is lost half way");
        Again(); Assert.AreEqual(1,g.Recover()); Assert.AreEqual(0,g.Recover()); t=g.TitleAt("Д-1");
        Assert.AreEqual(total,Sum()); Assert.AreEqual("",t.busy); Assert.AreEqual(step==0?H(0).id:H(1).id,t.who);
        Assert.AreEqual(step==0?0:2850,H(0).coins); Assert.AreEqual(step==0?10000:7000,w.purse["p1"]);
        Assert.AreEqual(step==0?0:1,w.moves.Count(m=>m=="+"+H(1).id+"Д-1")); Assert.AreEqual(1,d.titles.Count(x=>x.address=="Д-1"));
    }
    [Test] public void BillsHaveOnePeriodEach()
    {
        var t=Take(0); H(0).active=1e9; Days(15); Assert.AreEqual(2,g.BillsOf(H(0)).Length); Again(); Days(1); Assert.AreEqual(2,g.BillsOf(H(0)).Length);
        double late=g.Late(g.TitleAt("Д-1")); g.Pay(H(0),"",10); Assert.AreEqual(late,g.Late(g.TitleAt("Д-1")),1e-9,"a part does not make the debt younger");
        Assert.IsTrue(g.Pay(H(0),"",70).ok); Assert.AreEqual(0,g.Debt(g.TitleAt("Д-1"))); Assert.IsFalse(g.Pay(H(0),"",5).ok); Assert.IsFalse(g.Pay(H(0),"",-5).ok); Assert.AreEqual(total,Sum());
    }
    [Test] public void TaxGoesToTheOneWhoRulesNow() { Take(0); Days(7.5); w.ruler="Tsar"; g.Pay(H(0),"",40); Assert.AreEqual(40,w.state["Tsar"]); }
    [Test] public void LimitsOfTheTwoClocks()
    {
        r.period=1000; var t=Take(0); Days(4.9); Assert.AreEqual(Stage56.Held,g.RungOf(t)); Days(.2); Assert.AreEqual(Stage56.Warning,g.RungOf(t));
        Days(2); Assert.AreEqual(Stage56.Grace,g.RungOf(t)); Days(2.8); Assert.IsNull(g.AuctionOn(t.id)); Days(.4); Assert.IsNotNull(g.AuctionOn(t.id));
        Assert.IsTrue(Registry.Sound(d.archives[0])); Assert.GreaterOrEqual(d.notices.Count(n=>n.who==H(0).id),3);
    }
    [Test] public void PaymentDoesNotStandForWork()
    {
        var t=Take(0); H(0).auto=true; Days(8); Assert.AreEqual(0,g.Debt(t)); Assert.AreEqual(Stage56.Grace,g.RungOf(t)); g.Act("p0",Effort.Craft,"a"); g.Act("p0",Effort.Craft,"a"); Assert.AreEqual(Stage56.Grace,g.RungOf(t),"the same work twice");
        g.Act("p0",Effort.Craft,"b"); Assert.AreEqual(Stage56.Held,g.RungOf(t));
    }
    [Test] public void WorkDoesNotStandForPayment() { var t=Take(0); for(int i=0;i<15;i++) { Days(1); Work(0); } Assert.AreEqual(Stage56.Warning,g.RungOf(t)); }
    [Test] public void WhoPaysInPersonKeepsAndWhoDoesNotLoses()
    {
        r.personal=true; var t=Take(0); H(0).auto=true; Assert.IsFalse(g.Auto(H(0),true).ok);
        for(int i=0;i<4;i++) { Days(7.5); Assert.AreEqual(Stage56.Held,g.RungOf(t),"week "+i); Assert.IsTrue(g.Pay(H(0),"",40).ok); }
        Days(7); Assert.Greater(g.Debt(t),0,"nobody pays for him"); Days(1.6); Assert.AreEqual(Stage56.Warning,g.RungOf(t)); Days(2); Assert.AreEqual(Stage56.Grace,g.RungOf(t)); Assert.IsNull(g.AuctionOn(t.id)); Days(3.2); Assert.IsNotNull(g.AuctionOn(t.id));
        Days(2.1); Assert.IsNull(g.TitleAt("Д-1")); Assert.AreEqual(total,Sum());
    }
    void ByHour() { r.hourly=r.personal=true; }
    [Test] public void EveryHourAddsACoin()
    {
        ByHour(); var t=Take(0); Days(1); Assert.AreEqual(24,g.Debt(t),1); Days(6); Assert.AreEqual(168,g.Debt(t),1); Assert.AreEqual(1,d.bills.Length,"one running bill"); Assert.AreEqual(Stage56.Warning,g.RungOf(t),"a week is not yet the end");
        Assert.IsTrue(g.Pay(H(0),"",100).ok); Assert.AreEqual(68,g.Debt(t),1); Assert.AreEqual(Stage56.Held,g.RungOf(t)); Assert.IsTrue(g.Pay(H(0),"",500).ok); Assert.AreEqual(0,g.Debt(t)); Again(); Days(2); Assert.AreEqual(48,g.Debt(g.TitleAt("Д-1")),1); Assert.AreEqual(total,Sum());
    }
    [Test] public void WhoComesOnceAWeekKeepsTheYard() { ByHour(); var t=Take(0); for(int i=0;i<10;i++) { Days(7.25); Assert.IsNotNull(g.TitleAt("Д-1"),"week "+i); Assert.IsTrue(g.Pay(H(0),"",1000).ok); } Assert.AreEqual(total,Sum()); }
    [Test] public void AtTheLimitAnybodyBuysForTheUsualPrice()
    {
        ByHour(); w.houses.Add("Д-1"); int price=g.Price(g.Of("Д-1")); var t=Take(0); double end=g.Deadline(t); Assert.AreEqual(200/24d,(end-d.clock)/d.day,.05); Days(8.2); Assert.AreEqual(Stage56.Grace,g.RungOf(t)); Assert.AreEqual(end,g.Deadline(t),3700); Days(.3);
        Assert.IsNull(g.TitleAt("Д-1")); Assert.IsEmpty(d.auctions); Assert.AreEqual("free",g.StateOf(g.Of("Д-1"))); Assert.AreEqual(Lands.Room,g.Seat(H(0))); Assert.AreEqual(0,g.BillsOf(H(0)).Length); Assert.IsTrue(d.notices.Any(n=>n.who==H(0).id && n.text.Contains("борг дійшов")));
        Assert.AreEqual(price,g.Price(g.Of("Д-1"))); Assert.IsTrue(g.Buy(H(1),"Д-1",price).ok); Assert.AreEqual(0,g.Debt(g.TitleAt("Д-1"))); Assert.AreEqual(total,Sum());
    }
    [Test] public void APauseAndAShorterDayAddNothing()
    {
        ByHour(); var t=Take(0); Days(2); int had=g.Debt(t); g.Halt(t.id,true,"збій","адмін"); Days(20); Assert.AreEqual(had,g.Debt(t)); g.Halt(t.id,false,"усунено","адмін"); Days(.9/24); Assert.AreEqual(had,g.Debt(t));
        g.SetDay(1200,"адмін"); Assert.AreEqual(had,g.Debt(t)); for(int i=0;i<1200;i++) g.Tick(1); Assert.AreEqual(had+24,g.Debt(t),1);
    }
    [Test] public void AFieldTakesACoinInFourHoursAndAFlatBeginsAfterTheFirstWeek()
    {
        ByHour(); g.FieldLimit=h=>1; Assert.IsTrue(g.Rent(H(0),"П-Host",-1,42).ok); Assert.IsTrue(g.Rent(H(1),"К-Host",0,168).ok); var f=g.Of(H(0)).First(); Days(7); Assert.AreEqual(0,g.Debt(f)); Assert.AreEqual(0,g.Debt(g.FlatOf(H(1)))); Days(4);
        Assert.AreEqual(24,g.Debt(f),1); Assert.AreEqual(96,g.Debt(g.FlatOf(H(1))),1); Days(5); Assert.IsNull(g.FlatOf(H(1))); Assert.IsEmpty(g.Of(H(0)).Where(x=>x.address=="П-Host")); Assert.AreEqual(total,Sum());
    }
    [Test] public void OldWeeklyPapersAreNotCountedAgain() { r.personal=true; var t=Take(0); Days(8); int old=g.Debt(t); g.Pay(H(0),"",1000); r.hourly=true; Again(); Days(1); Assert.Greater(old,0); Assert.AreEqual(24,g.Debt(g.TitleAt("Д-1")),1); }
    [Test] public void BothFaultsRule() { r.both=true; var t=Take(0); H(0).auto=true; Days(30); Assert.AreEqual(Stage56.Held,g.RungOf(t)); }
    [Test] public void NothingRunsOutsideTheMarket() { var t=Take(0); d.market=false; Days(60); Assert.AreEqual(0,d.clock); Assert.AreEqual(0,g.Debt(t)); }
    Auction56 Lost() { r.period=1000; var t=Take(0); Days(10.2); return g.AuctionOn(t.id); }
    [Test] public void BidsAreKeptAndReturnedOnce()
    {
        var x=Lost(); Assert.IsFalse(g.Bid(H(0),x.id,x.version,5000).ok,"his own yard"); Assert.IsFalse(g.Bid(H(1),x.id,x.version,x.start-1).ok);
        Assert.IsTrue(g.Bid(H(1),x.id,x.version,x.start).ok); Assert.IsFalse(g.Bid(H(1),x.id,x.version,x.start+500).ok);
        Assert.IsFalse(g.Bid(H(2),x.id,x.version,x.start).ok,"an equal bid is late"); Assert.IsTrue(g.Bid(H(2),x.id,x.version,x.start+x.step).ok);
        Assert.AreEqual(x.start,H(1).coins); Assert.AreEqual(total,Sum()); Again(); Days(2.1);
        var t=g.TitleAt("Д-1"); Assert.AreEqual(H(2).id,t.who); Assert.AreEqual(total,Sum()); Assert.AreEqual(Lands.Room,g.Seat(H(0))); Assert.Greater(H(0).coins,0);
        Assert.IsFalse(g.Bid(H(3),d.auctions[0].id,d.auctions[0].version,9000).ok,"after the end");
    }
    [Test] public void AuctionWithoutABuyerFreesTheYard() { Lost(); Days(2.1); Assert.IsNull(g.TitleAt("Д-1")); Assert.AreEqual("free",g.StateOf(g.Of("Д-1"))); Assert.IsTrue(g.Buy(H(0),"Д-1",900).ok,"he may buy it again"); }
    [Test] public void WinnerWithAYardGoesToReview()
    {
        var x=Lost(); g.Bid(H(1),x.id,x.version,x.start); d.titles=d.titles.Append(new Title56{id="T-x",address="Д-3",who=H(1).id,since=d.clock}).ToArray(); Days(2.1);
        var t=g.TitleAt("Д-1"); Assert.AreEqual(Stage56.Review,g.RungOf(t)); Assert.AreEqual(x.start,H(1).coins); Assert.AreEqual(total,Sum());
        Assert.IsFalse(g.Judge(t.id,"back","","адмін").ok); Assert.IsTrue(g.Judge(t.id,"back","помилка","адмін").ok); Assert.AreEqual(Stage56.Held,g.RungOf(t));
    }
    [Test] public void NoArchiveNoAuction() { w.archive=false; r.period=1000; var t=Take(0); Days(11); Assert.IsNull(g.AuctionOn(t.id)); Assert.AreEqual(Stage56.Review,g.RungOf(t)); }
    [Test] public void LodgerWhoWorksStopsTheHammer() { r.period=1000; var t=Take(0); g.Invite(H(0),H(1).id,Leave56.Live); for(int i=0;i<11;i++) { Days(1); Work(1); } Assert.AreEqual(Stage56.Review,g.RungOf(t)); }
    [Test] public void PauseStopsTheClocks() { r.period=1000; var t=Take(0); Days(6); g.Halt(t.id,true,"збій","адмін"); Days(30); Assert.AreEqual(Stage56.Held,g.RungOf(t)); g.Halt(t.id,false,"усунено","адмін"); Assert.Less(g.Age(t),5.1); }
    [Test] public void FlatIsLetExtendedAndReturned()
    {
        Assert.IsTrue(g.Rent(H(0),"К-Host",3,60).ok); Assert.IsFalse(g.Rent(H(1),"К-Host",3,60).ok); Assert.IsFalse(g.Rent(H(0),"К-Host",4,60).ok); Assert.IsFalse(g.Rent(H(1),"К-Host",8,60).ok);
        var t=g.FlatOf(H(0)); Assert.AreEqual(Lands.Flat+3,g.Seat(H(0))); double end=t.until; Assert.IsTrue(g.Extend(H(0),t.id,t.version).ok); Assert.Greater(t.until,end);
        Assert.AreEqual(0,g.Debt(t)); Days(7.1); Assert.AreEqual(60,g.Debt(t)); g.Pay(H(0),t.id,60); Assert.IsTrue(g.GiveUp(H(0),t.id,t.version).ok); Assert.IsNull(g.FlatOf(H(0))); Assert.AreEqual(Lands.Room,g.Seat(H(0))); Assert.AreEqual(total,Sum());
    }
    [Test] public void FlatNeverGoesUnderTheHammer() { g.Rent(H(0),"К-Host",0,60); Days(11); Assert.IsEmpty(d.auctions); Assert.IsNull(g.FlatOf(H(0))); }
    [Test] public void LeaseEndsWhenItsTermIsOver() { g.Rent(H(0),"К-Host",0,60); H(0).auto=true; for(int i=0;i<30;i++) { Days(1); Work(0); } Assert.IsNull(g.FlatOf(H(0))); }
    [Test] public void LodgerPaysTheHostAndHisDebtHurtsNobody()
    {
        var t=Take(0); g.Invite(H(0),H(1).id,Leave56.Live|Leave56.Enter,100,4); for(int i=0;i<12;i++) { Days(1); Work(0); Work(1); }
        Assert.AreEqual(100,g.BillsOf(H(1)).Sum(b=>b.left)); g.Pay(H(0),"",40); Assert.AreEqual(0,g.Late(t)); g.Pay(H(1),"",100); Assert.AreEqual(100,H(0).coins); Assert.AreEqual(total,Sum());
    }
    [Test] public void FieldNeedsTheRightAndTheHouse() { g.FieldLimit=h=>g.YardOf(h)==null?0:1; Assert.IsFalse(g.Rent(H(0),"П-Host",-1,25).ok); Take(0); Assert.IsTrue(g.Rent(H(0),"П-Host",-1,25).ok); Assert.IsFalse(g.Rent(H(0),"П-Crown",-1,25).ok); }
    [Test] public void StripOfTheCommonField() { for(int i=0;i<2;i++) Assert.IsTrue(g.Strip(H(0),"Л/"+i).ok); Assert.IsFalse(g.Strip(H(0),"Л/2").ok); Assert.IsFalse(g.Strip(H(1),"Л/0").ok); Days(.1); Assert.IsTrue(g.Strip(H(1),"Л/0").ok); g.Reaped(H(1),"Л/0"); Assert.AreEqual(1,H(1).tally); }
    [Test] public void OldWorldIsMovedOnceAndOwesNothing()
    {
        var old=new[]{new Registry.Settler(0,"own","Господар",Side.Host,new[]{1}),new Registry.Settler(5,"a","А",Side.Crown),new Registry.Settler(5,"b","Б",Side.Crown),new Registry.Settler(900,"c","В",Side.Free)};
        var dry=g.Adopt(old,true); Assert.IsEmpty(d.titles); Assert.AreEqual(2,dry.Count(m=>m.state=="перенесено")); Assert.AreEqual(2,dry.Count(m=>m.state.StartsWith("розгляд")));
        g.Adopt(old,false); Assert.AreEqual(2,d.titles.Length); int n=d.moved.Length; var again=g.Adopt(old.Take(2),false); Assert.IsTrue(again.All(m=>m.state=="уже перенесено")); Assert.AreEqual(2,d.titles.Length); Assert.AreEqual(n,d.moved.Length); Assert.IsEmpty(d.bills); Assert.AreEqual(total,Sum());
    }
    [Test] public void FastClockKeepsTheOrder() { d.day=60; r.period=1000; var t=Take(0); for(int i=0;i<610*2;i++) g.Tick(.5); Assert.IsNotNull(g.AuctionOn(t.id)); }
    [Test] public void WishIsAnsweredWhenAPlaceIsFree() { var t=Take(0); g.Want(H(1),"Д-1"); g.MoveOut(H(0),t.id,t.version); Assert.IsTrue(d.notices.Any(n=>n.who==H(1).id && n.text.Contains("Звільнилося"))); }
    [Test] public void GreatSumsDoNotOverflow() { w.purse["p1"]=int.MaxValue; H(0).coins=int.MaxValue-10; var t=Take(0,"Д-1"); g.Sell(H(0),t.id,t.version,1000000); var o=g.OfferOn("Д-1"); Assert.IsTrue(g.Accept(H(1),o.id,o.version,1000000).ok); Assert.Greater(H(0).coins,0); Assert.IsFalse(g.Sell(H(1),t.id,t.version,int.MaxValue).ok); }
}
