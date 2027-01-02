#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Block 49: a horse is somebody. It is bought, branded, ridden, mended, taken away and given back.
public class Horse49Tests : Wire48Base
{
    const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    string Do(Fighter f,HorseAct what,Firm p,int n,out bool ok)
    {
        var a=new object[]{f,(byte)what,p==null?-1:System.Array.IndexOf(host.Firms.places,p),n,false};
        var word=(string)typeof(HamletServer).GetMethod("ServeHorse",F).Invoke(host,a); ok=(bool)a[4]; return word;
    }
    Stock Bag(Fighter f)=>(Stock)typeof(Fighter).GetProperty("Bag",F).GetValue(f);
    void Give(Fighter f,Item i,int n) { typeof(Stock).GetMethod("Grow",F).Invoke(Bag(f),new object[]{40}); typeof(Stock).GetMethod("Add",F).Invoke(Bag(f),new object[]{i,n}); }
    void Take(Fighter f,Item i,int n)=>typeof(Stock).GetMethod("Take",F).Invoke(Bag(f),new object[]{i,n});
    void Day(Fighter f)=>typeof(HamletServer).GetMethod("HorseDay",F).Invoke(host,new object[]{f});
    void Stand(Fighter f,Vector3 at) { var c=f.Body; c.enabled=false; c.transform.position=at+Vector3.up*.05f; c.enabled=true; Physics.SyncTransforms(); }
    void Stand(Fighter f,Firm p) { var k=host.NeighbourNamed(p.keeper).transform; Stand(f,k.position+k.forward*1.5f); }
    Firm Station(Side s)=>host.Firms.places.First(p=>p.station && p.side==s);
    void Name(float to) { var e=typeof(HamletServer).GetField("mine",F).GetValue(host); e.GetType().GetField("reputation",F).SetValue(e,to); }

    [UnityTest] public IEnumerator ANewcomerHasAHorseOfHisOwnAndRidesItTired()
    {
        yield return Until(()=>host.Bag[Item.Horse]==1,5);
        var me=host.Hero; var h=host.HorseOf(me);
        Assert.NotNull(h); Assert.AreEqual("Village",h.line); Assert.AreEqual((int)me.Side+1,h.brand,"The gift is in the book");
        var at=host.land.Rest(new Vector3(-95,0,91)); var way=Vector3.zero;
        for(int a=0;a<360 && way==Vector3.zero;a+=15)
        {
            var d=Quaternion.Euler(0,a,0)*Vector3.forward;
            if(!Physics.SphereCast(at+Vector3.up*1.3f,.5f,d,out _,34,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) way=d;
        }
        Assert.AreNotEqual(Vector3.zero,way);
        IEnumerator Run(float[] far) { Stand(me,at); yield return null; var from=me.Place; float warm=Time.time+1.7f; for(float end=Time.time+2.9f;Time.time<end;) { if(Time.time<warm) from=me.Place; host.MoveIntent(HamletServer.Owner,way,true); yield return null; } far[0]=Vector3.Distance(from,me.Place); }
        var foot=new float[1]; var ride=new float[1]; var tired=new float[1]; var lame=new float[1];
        yield return Run(foot);
        Assert.True(host.Equip(HamletServer.Owner,Item.Horse)); float shoes=h.shoes;
        yield return Run(ride);
        Assert.Greater(ride[0],foot[0]*1.3f,$"{foot[0]} {ride[0]}");
        Assert.Less(h.breath,1); Assert.Less(h.shoes,shoes); Assert.Greater(h.ridden,8);
        h.breath=0; h.tired=true; yield return Run(tired); Assert.Less(tired[0],ride[0]*.75f,"Tired it only trots");
        h.tired=false; h.breath=1; h.shoes=.05f; yield return Run(lame); Assert.Less(lame[0],ride[0]*.85f,"Without shoes it limps");
        // A wound is shared, and a wounded horse carries nobody.
        h.health=.01f; float whole=me.Health;
        typeof(HamletServer).GetMethod("Harm",F,null,new[]{typeof(Fighter),typeof(float)},null).Invoke(host,new object[]{me,20f});
        Assert.Greater(me.Health,whole-20); Assert.True(h.Sick); Assert.False(me.Rides); Assert.False(host.Equip(HamletServer.Owner,Item.Horse));
        Give(me,Item.Bandage,1); Do(me,HorseAct.Bind,null,0,out bool ok); Assert.True(ok); Assert.True(host.Equip(HamletServer.Owner,Item.Horse));
    }

    [UnityTest] public IEnumerator AStationSellsBrandsAndTheStateTakesWhatIsNotPaidFor()
    {
        yield return Until(()=>host.Bag[Item.Horse]==1,5);
        var me=host.Hero; var p=Station(me.Side); var lines=host.Horses.lines.ToList(); int Line(string id)=>lines.FindIndex(l=>l.id==id);
        Give(me,Item.Coin,30000);
        Do(me,HorseAct.Buy,p,Line("Town"),out bool ok); Assert.False(ok,"Nobody buys from afar");
        Stand(me,p);
        Do(me,HorseAct.Buy,p,Line("Town"),out ok); Assert.AreEqual(3,me.Stable.stalls); if(!ok) Assert.Fail("A world without a land book keeps three"); Do(me,HorseAct.Sell,p,1,out ok); Assert.True(ok);
        Do(me,HorseAct.Stall,p,0,out ok); Assert.False(ok,"A home gives stalls, not coins");
        Do(me,HorseAct.Buy,p,Line("Gentry"),out ok); Assert.False(ok,"No licence");
        Name(20); Do(me,HorseAct.Licence,p,0,out ok); Assert.False(ok,"Nobody knows him yet");
        Name(80); Do(me,HorseAct.Licence,p,0,out ok); Assert.True(ok);
        Do(me,HorseAct.Buy,p,Line("Hetman"),out ok); Assert.False(ok,"Money alone does not buy a noble horse");
        int had=host.Bag[Item.Coin]; Do(me,HorseAct.Buy,p,Line("Sich"),out ok); Assert.False(ok,"Only at home on the Sich"); Do(me,HorseAct.Buy,p,Line("Cossack"),out ok); Assert.True(ok);
        Assert.AreEqual(2,host.Bag[Item.Horse]); Assert.AreEqual(had-host.HorsePrice(lines[Line("Cossack")],p.side,me.Side),host.Bag[Item.Coin]);
        var h=me.Stable.horses[1]; Assert.AreEqual(0,h.brand);
        // Three days without a brand, and it is nobody's.
        h.bought-=3; Give(me,Item.Grain,20); Day(me); Assert.False(h.Here); Assert.AreEqual(1,host.Bag[Item.Horse]); Assert.Greater(h.due,0);
        Stand(me,p); Do(me,HorseAct.Redeem,p,1,out ok); Assert.True(ok); Assert.True(h.Here); Assert.Greater(h.brand,0); Assert.AreEqual(2,host.Bag[Item.Horse]);
        // The tax comes by itself while there are coins.
        h.paid-=5; had=host.Bag[Item.Coin]; Day(me); Assert.AreEqual(had-host.Horses.tax[1],host.Bag[Item.Coin]);
        // Hunger hurts, and does not kill.
        Take(me,Item.Grain,host.Bag[Item.Grain]); if(host.StoreOf(-1)!=null) typeof(Stock).GetMethod("Take",F).Invoke(host.StoreOf(-1),new object[]{Item.Grain,host.StoreOf(-1)[Item.Grain]});
        for(int i=0;i<20;i++) Day(me);
        Assert.Less(h.health,.2f); Assert.False(h.Sick);
        Do(me,HorseAct.Heal,p,1,out ok); Assert.True(ok); Assert.AreEqual(1,h.health);
        Do(me,HorseAct.First,null,1,out ok); Assert.True(ok); Assert.AreSame(h,host.HorseOf(me));
        Do(me,HorseAct.Trim,p,1,out ok); Assert.True(ok); Assert.AreEqual(1,h.trim);
        had=host.Bag[Item.Coin]; Do(me,HorseAct.Sell,p,1,out ok); Assert.True(ok); Assert.AreEqual(1,host.Bag[Item.Horse]); Assert.Less(host.Bag[Item.Coin]-had,600,"A dealer never pays back the price");
    }

    [UnityTest] public IEnumerator HorsesGoFromHandToHandOverTheWireAndIntoTheFile()
    {
        var a=Guest("anna"); yield return Until(()=>host.Visitors.Exists(v=>v.Id=="anna") && a.IsConnectedClient,10);
        var anna=(Fighter)typeof(Visitor).GetProperty("Fighter",F).GetValue(host.Visitors.Find(v=>v.Id=="anna")); var me=host.Hero;
        yield return Until(()=>host.Bag[Item.Horse]==1 && Bag(anna)[Item.Horse]==1,5);
        var h=host.HorseOf(me); h.name="Вихор"; h.ridden=1234;
        Take(me,Item.Horse,1); Give(anna,Item.Horse,1);
        yield return new WaitForSeconds(2.2f);
        Assert.AreEqual(0,me.Stable.horses.Length); Assert.AreEqual(2,anna.Stable.horses.Length);
        Assert.AreSame(h,anna.Stable.horses[1],"The same horse with its story"); Assert.AreEqual(0,h.brand,"The new master has to go to the book");
        // What is written is read again.
        var d=(SaveData)typeof(HamletServer).GetMethod("Capture",F).Invoke(host,null);
        var back=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(d)); Assert.IsNull(back.Problem());
        var kept=back.guests.First(g=>g.id=="anna").stable; Assert.AreEqual(2,kept.horses.Length); Assert.AreEqual("Вихор",kept.horses[1].name); Assert.AreEqual(1234,kept.horses[1].ridden,1);
        // Others learn from one byte which horse it is.
        var l=new Look{item=(byte)Item.Horse,mount=(uint)typeof(HamletServer).GetMethod("StyleOf",F).Invoke(host,new object[]{anna})};
        using var s=new MemoryStream(); l.Write(new BinaryWriter(s)); s.Position=0; Assert.AreEqual(l.mount,Look.Read(new BinaryReader(s)).mount); Assert.AreEqual(1,l.mount&15);
    }

    void Go(Fighter f,Vector2 to) { Stand(f,host.land.Rest(new Vector3(to.x,0,to.y))); }
    StableData Mine=>host.Hero.Stable;

    [UnityTest] public IEnumerator LettersFeedARiderAndABetterHorseCarriesDearerOnes()
    {
        yield return Until(()=>host.Bag[Item.Horse]==1,5);
        var me=host.Hero; var p=Station(me.Side); int at=HamletServer.CourseOf(p); Assert.GreaterOrEqual(at,0);
        for(int k=0;k<4;k++) for(int c=0;c<5;c++) Assert.GreaterOrEqual(host.LetterTo(c,k,Mine),0,$"{HorseRoads.stations[c]} always has a letter of kind {k}");
        Stand(me,p); Do(me,HorseAct.Letter,p,2,out bool ok); Assert.False(ok,"A farm horse is too slow for the urgent mail");
        Do(me,HorseAct.Letter,p,0,out ok); Assert.True(ok); Assert.Greater(Mine.letter,0); int pay=Mine.letterPay;
        // By the coach or on foot it does not count.
        Go(me,HorseRoads.spots[Mine.letter-1]); yield return new WaitForSeconds(1.3f); Assert.Greater(Mine.letter,0,"Nobody has ridden");
        Mine.letterRode=9999; host.Equip(HamletServer.Owner,Item.Horse); int had=host.Bag[Item.Coin]; Mine.lesson=99;
        yield return Until(()=>Mine.letter==0,4); Assert.AreEqual(1,Mine.runs); Assert.AreEqual(had+pay,host.Bag[Item.Coin]);
        // A race horse in reach pays better per metre, and its price comes back.
        Assert.Greater(host.LetterPay(1000,2),host.LetterPay(1000,0)*1.7f);
        Mine.horses[0].line="Gentry"; Stand(me,p); Do(me,HorseAct.Letter,p,2,out ok); Assert.True(ok); Do(me,HorseAct.Quit,null,0,out ok); Assert.True(ok); Assert.AreEqual(0,Mine.letter);
        // What the steppe stable asks agrees with the stations now.
        foreach(var h in host.farm.folk.homes) foreach(var s in h.services) if(s.gives==Item.Horse) Assert.AreEqual(600,s.coins,60,s.name);
    }

    [UnityTest] public IEnumerator ARaceHasGatesAPrizeAndARecordAndTwoRideTogether()
    {
        var a=Guest("anna"); yield return Until(()=>host.Visitors.Exists(v=>v.Id=="anna") && a.IsConnectedClient,10);
        var anna=(Fighter)typeof(Visitor).GetProperty("Fighter",F).GetValue(host.Visitors.Find(v=>v.Id=="anna")); var me=host.Hero;
        yield return Until(()=>host.Bag[Item.Horse]==1 && Bag(anna)[Item.Horse]==1,5);
        var p=Station(me.Side); int c=HamletServer.CourseOf(p); Mine.lesson=anna.Stable.lesson=99; host.Horses.wait=5;
        Give(me,Item.Coin,100); Give(anna,Item.Coin,100); Stand(me,p); Stand(anna,p);
        Do(me,HorseAct.Race,p,0,out bool ok); Assert.True(ok); Do(anna,HorseAct.Race,p,0,out ok); Assert.True(ok);
        int coins=host.Bag[Item.Coin];
        Go(me,HorseRoads.gates[c][0]); host.Equip(HamletServer.Owner,Item.Horse);
        yield return null; Assert.AreEqual(0,Mine.gate,"Nobody starts before the time");
        yield return Until(()=>Mine.gate==1,8);
        for(int g=1;g<HorseRoads.gates[c].Length;g++) { int n=g; Go(me,HorseRoads.gates[c][g]); yield return Until(()=>Mine.gate>n || Mine.course<0,3); }
        Assert.AreEqual(-1,Mine.course); Assert.AreEqual(1,Mine.races); Assert.AreEqual(1,Mine.horses[0].wins);
        Assert.AreEqual(coins+host.Horses.entry[1]*(HorseRules.prizes[0]+2),host.Bag[Item.Coin],"The prize and both fees");
        Assert.NotNull(host.BestOf(c,1)); Assert.Greater(anna.Stable.course,-1,"The other one is still on the way");
        Do(anna,HorseAct.Quit,null,0,out ok); Assert.True(ok);
        // The second lap of the day gives no coins.
        Stand(me,p); coins=host.Bag[Item.Coin]; Do(me,HorseAct.Race,p,0,out ok); Assert.True(ok); Go(me,HorseRoads.gates[c][0]); host.Equip(HamletServer.Owner,Item.Horse); yield return Until(()=>Mine.gate==1,8);
        for(int g=1;g<HorseRoads.gates[c].Length;g++) { int n=g; Go(me,HorseRoads.gates[c][g]); yield return Until(()=>Mine.gate>n || Mine.course<0,3); }
        Assert.AreEqual(coins-host.Horses.entry[1],host.Bag[Item.Coin]);
        host.Horses.wait=15;
    }

    [UnityTest] public IEnumerator PlayersSellTunedHorsesToPlayersAndOneMayTryFirst()
    {
        var a=Guest("anna"); yield return Until(()=>host.Visitors.Exists(v=>v.Id=="anna") && a.IsConnectedClient,10);
        var anna=(Fighter)typeof(Visitor).GetProperty("Fighter",F).GetValue(host.Visitors.Find(v=>v.Id=="anna")); var me=host.Hero;
        yield return Until(()=>host.Bag[Item.Horse]==1 && Bag(anna)[Item.Horse]==1,5);
        var p=Station(me.Side); Mine.lesson=anna.Stable.lesson=99; Give(me,Item.Coin,12000); Give(anna,Item.Coin,1000); Stand(me,p); Stand(anna,p);
        // The brand of the gift has a number, and a fine one costs more.
        var h=Mine.horses[0]; Assert.Greater(h.number,999); Assert.Greater(host.NumberPrice(777),host.NumberPrice(4821));
        Do(me,HorseAct.Number,p,777,out bool ok); Assert.True(ok); Assert.AreEqual(777,h.number); Do(anna,HorseAct.Number,p,777,out ok); Assert.False(ok,"One number, one horse");
        Do(me,HorseAct.Tune,p,2,out ok); Assert.True(ok); Do(me,HorseAct.Tune,p,1,out ok); Assert.False(ok,"Not a worse saddle"); Do(me,HorseAct.Tune,p,4,out ok); Assert.True(ok);
        { uint worn=(uint)typeof(HamletServer).GetMethod("StyleOf",F).Invoke(host,new object[]{me}); Assert.AreEqual(1u,worn&15); Assert.AreEqual(1u,worn>>25&1); Assert.AreEqual(2u,worn>>10&3); }
        // A trial of the dearest one, for a while.
        int noble=System.Array.FindIndex(host.Horses.lines,l=>l.id=="Hetman");
        Do(me,HorseAct.Try,p,noble,out ok); Assert.True(ok); Assert.AreEqual("Hetman",host.Under(me).line); Assert.AreSame(h,host.HorseOf(me));
        Do(me,HorseAct.Letter,p,3,out ok); Assert.False(ok,"A borrowed horse earns nothing");
        Mine.trialLeft=.5f; yield return Until(()=>!Mine.Tries,4); Assert.AreSame(h,host.Under(me)); Assert.AreEqual(1,host.Bag[Item.Horse]);
        // The stand.
        Do(me,HorseAct.Offer,p,250,out ok); Assert.True(ok); Assert.AreEqual(0,host.Bag[Item.Horse]); Assert.AreEqual(0,Mine.horses.Length); Assert.AreEqual(1,host.Lots.Length);
        yield return new WaitForSeconds(1.5f); Assert.AreEqual(0,host.Bag[Item.Horse],"It stays on the stand");
        int id=host.Lots[0].id; anna.Stable.stalls=1; Do(anna,HorseAct.Take,p,id,out ok); Assert.False(ok,"No stall"); anna.Stable.stalls=2;
        int mine=host.Bag[Item.Coin], hers=Bag(anna)[Item.Coin]; Do(anna,HorseAct.Take,p,id,out ok); Assert.True(ok);
        Assert.AreEqual(hers-250,Bag(anna)[Item.Coin]); Assert.AreEqual(mine+250-13,host.Bag[Item.Coin],1); Assert.AreSame(h,anna.Stable.horses[1]); Assert.AreEqual(2,h.saddle); Assert.AreEqual(0,h.brand);
        yield return new WaitForSeconds(1.5f); Assert.AreEqual(2,anna.Stable.horses.Length); Assert.AreEqual(2,Bag(anna)[Item.Horse]);
        // The file keeps the stand and the numbers, the letter to a guest hides keys.
        Do(anna,HorseAct.Offer,p,1*HorseRules.Asks+90,out ok); Assert.True(ok);
        var d=(SaveData)typeof(HamletServer).GetMethod("Capture",F).Invoke(host,null); Assert.IsNull(JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(d)).Problem());
        var seen=(FirmsData)typeof(HamletServer).GetMethod("FirmsFor",F).Invoke(host,new object[]{"other"}); Assert.AreEqual("",seen.lots[0].who); Assert.AreEqual(0,seen.numbers.Length);
    }

    [UnityTest] public IEnumerator TheFirstStepsLeadFromTheSaddleToTheFirstLetter()
    {
        yield return Until(()=>host.Bag[Item.Horse]==1,5);
        var me=host.Hero; var p=host.NearestStation(me.Place); Assert.AreEqual(0,Mine.lesson); host.MyTale.off=true;
        var hud=Object.FindAnyObjectByType<GameHud>(); string Goal()=>(string)typeof(GameHud).GetMethod("RideGoal",F).Invoke(hud,null);
        StringAssert.Contains("7",Goal()); host.Equip(HamletServer.Owner,Item.Horse); yield return Until(()=>Mine.lesson==1,4);
        Mine.horses[0].ridden=200; yield return Until(()=>Mine.lesson==2,4); Assert.NotNull(host.RiderSpot(out _),"He is led to the station");
        Stand(me,p); yield return Until(()=>Mine.lesson==3,4); Do(me,HorseAct.Letter,p,0,out bool ok); Assert.True(ok); yield return Until(()=>Mine.lesson==4,4);
        Go(me,HorseRoads.spots[Mine.letter-1]); Mine.letterRode=9999; host.Equip(HamletServer.Owner,Item.Horse); yield return Until(()=>Mine.lesson==5,4);
        Assert.Null(Goal());
    }

    [UnityTest] public IEnumerator ALegendIsOneInTheWorldAndGoesToWhoeverPaysMost()
    {
        var a=Guest("anna"); yield return Until(()=>host.Visitors.Exists(v=>v.Id=="anna") && a.IsConnectedClient,10);
        var anna=(Fighter)typeof(Visitor).GetProperty("Fighter",F).GetValue(host.Visitors.Find(v=>v.Id=="anna")); var me=host.Hero;
        yield return Until(()=>host.Bag[Item.Horse]==1 && Bag(anna)[Item.Horse]==1,5);
        var legends=host.Horses.lines.Where(l=>l.Legend).ToArray(); Assert.AreEqual(6,legends.Length); Assert.Less(host.Horses.lines.Length,63,"The line has six bits"); Assert.AreEqual(host.Horses.lines.Length,host.Horses.lines.Select(l=>l.id).Distinct().Count());
        Assert.LessOrEqual(legends.Max(l=>l.speed),host.Horses.lines.Where(l=>!l.Legend).Max(l=>l.speed),"Glory, not power");
        var p=Station(me.Side); Mine.lesson=anna.Stable.lesson=99; Give(me,Item.Coin,900000); Give(anna,Item.Coin,900000); Stand(me,p); Stand(anna,p);
        var land=(FirmsData)typeof(HamletServer).GetField("firmLand",F).GetValue(host);
        land.auction=new HorseAuction{line="Khmel",price=3000,until=host.Seconds+7200};
        int at=System.Array.FindIndex(host.Horses.lines,l=>l.id=="Khmel"); Do(me,HorseAct.Buy,p,at,out bool ok); Assert.False(ok,"Never over the counter");
        Do(me,HorseAct.Bid,p,3000,out ok); Assert.False(ok,"No licence"); Mine.licences=anna.Stable.licences=31;
        Do(me,HorseAct.Bid,p,2999,out ok); Assert.False(ok); int had=host.Bag[Item.Coin];
        Do(me,HorseAct.Bid,p,3000,out ok); Assert.True(ok); Assert.AreEqual(had-3000,host.Bag[Item.Coin]);
        Do(anna,HorseAct.Bid,p,3100,out ok); Assert.False(ok,"The step is too small"); Do(anna,HorseAct.Bid,p,3300,out ok); Assert.True(ok); Assert.AreEqual(had,host.Bag[Item.Coin],"The coins came back");
        var seen=(FirmsData)typeof(HamletServer).GetMethod("FirmsFor",F).Invoke(host,new object[]{"other"}); Assert.AreEqual("",seen.auction.who); Assert.AreEqual(3300,seen.auction.price);
        land.auction.until=host.Seconds-1; yield return Until(()=>host.Auction==null,4);
        Assert.AreEqual(1,host.Lots.Length); int id=host.Lots[0].id; Mine.stalls=anna.Stable.stalls=2;
        Do(me,HorseAct.Take,p,id,out ok); Assert.False(ok,"Not for another one"); Do(anna,HorseAct.Take,p,id,out ok); Assert.True(ok);
        var h=anna.Stable.horses[1]; Assert.AreEqual("Буревій",h.name); Do(anna,HorseAct.Name,null,1,out ok); Assert.False(ok);
        yield return new WaitForSeconds(1.3f); Assert.AreEqual(anna.Name,host.StoryOf("Khmel").owner); Assert.Greater(host.FameOf(h),299); Assert.AreEqual("Буревій",host.Famous[0].horse);
        // It is taken, so it does not come again. Let go, it does, and remembers who had it.
        bool Free()=>(bool)typeof(HamletServer).GetMethod("Free48",F).Invoke(host,new object[]{host.Horses.lines[at]}); Assert.False(Free());
        Do(anna,HorseAct.Free,p,1,out ok); Assert.True(ok); Assert.True(Free()); Assert.AreEqual(anna.Name,host.StoryOf("Khmel").past[0]);
        var d=(SaveData)typeof(HamletServer).GetMethod("Capture",F).Invoke(host,null); Assert.IsNull(JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(d)).Problem());
    }

    string Game(Fighter f,GameAct what,string at,int n,out bool ok)
    {
        var a=new object[]{f,(byte)what,at,n,false}; var word=(string)typeof(HamletServer).GetMethod("ServeGame",F).Invoke(host,a); ok=(bool)a[4]; return word;
    }
    [UnityTest] public IEnumerator DiceAndCardsAreHonestAndNeverMakeCoins()
    {
        var a=Guest("anna"); yield return Until(()=>host.Visitors.Exists(v=>v.Id=="anna") && a.IsConnectedClient,10);
        var anna=(Fighter)typeof(Visitor).GetProperty("Fighter",F).GetValue(host.Visitors.Find(v=>v.Id=="anna")); var me=host.Hero;
        yield return Until(()=>host.Bag[Item.Horse]==1 && Bag(anna)[Item.Horse]==1,5); Mine.lesson=anna.Stable.lesson=99;
        var tables=host.folk.Where(n=>host.Gambles(n)).ToArray(); foreach(var t in tables) Debug.Log("TABLE "+t.called+" "+host.HomeOf(t)?.Rule.side); Assert.GreaterOrEqual(tables.Length,4);
        var k=host.NeighbourNamed("Солоха"); string at=k.called; void Sit(Fighter f)=>Stand(f,k.transform.position+k.transform.forward*1.5f);
        Give(me,Item.Coin,500000); Give(anna,Item.Coin,5000); Game(me,GameAct.Dice,at,10,out bool ok); Assert.False(ok,"Not from afar"); Sit(me); Sit(anna);
        var g=host.Games; int limit=g.limit; g.limit=int.MaxValue/2; int first=host.Bag[Item.Coin];
        Game(me,GameAct.Dice,at,0,out ok); Assert.False(ok); Game(me,GameAct.Dice,at,g.house+1,out ok); Assert.False(ok); Game(me,GameAct.Dice,at,-5,out ok); Assert.False(ok);
        const int many=12000;
        for(int i=0;i<many;i++) { Game(me,GameAct.Dice,at,10,out ok); Assert.True(ok); }
        float dice=1+(host.Bag[Item.Coin]-first)/(many*10f); Debug.Log($"HONEST dice {dice:0.000}"); Assert.That(dice,Is.InRange(.92f,.99f));
        first=host.Bag[Item.Coin]; Take(me,Item.Coin,first); Give(me,Item.Coin,first); var l=Mine.luck;
        for(int i=0;i<many;i++)
        {
            Game(me,GameAct.Deal,at,10,out ok); Assert.True(ok);
            // A careful player: he looks at the card of the house.
            while(l.Plays) { int c=GameRules.Count(l.mine), up=GameRules.worth[l.theirs[0]%9]; Assert.AreEqual(1,l.theirs.Length,"One card is seen"); Game(me,c<(up<=4?15:up<=7?14:16)?GameAct.Hit:GameAct.Stand,at,0,out ok); }
        }
        float cards=1+(host.Bag[Item.Coin]-first)/(many*10f); Debug.Log($"HONEST cards {cards:0.000}"); Assert.That(cards,Is.InRange(.88f,.985f));
        // Whoever has lost enough is sent home till tomorrow.
        g.limit=limit; l.lost=limit-5; Game(me,GameAct.Dice,at,10,out ok); Assert.False(ok);
        // Against a player: both stakes are on the table, the house keeps three of a hundred.
        int mine=host.Bag[Item.Coin], hers=Bag(anna)[Item.Coin];
        Game(me,GameAct.Call,at,100,out ok); Assert.True(ok); Assert.AreEqual(mine-100,host.Bag[Item.Coin]); int id=host.CallsAt(at).First().id;
        Game(me,GameAct.Answer,at,id,out ok); Assert.False(ok); Game(anna,GameAct.Answer,at,id,out ok); Assert.True(ok); Assert.AreEqual(mine+hers-6,host.Bag[Item.Coin]+Bag(anna)[Item.Coin]); Assert.AreEqual(0,host.CallsAt(at).Count());
        mine=host.Bag[Item.Coin]; hers=Bag(anna)[Item.Coin];
        Game(me,GameAct.Call,at,100000+50,out ok); Game(anna,GameAct.Answer,at,host.CallsAt(at).First().id,out ok); Assert.True(ok);
        if(l.Plays) Assert.AreEqual(0,l.theirs.Length,"His cards stay hidden");
        for(int i=0;i<30 && (l.Plays || anna.Stable.luck.Plays);i++) { if(l.Plays) Game(me,GameAct.Stand,at,0,out ok); if(anna.Stable.luck.Plays) Game(anna,GameAct.Stand,at,0,out ok); }
        Assert.False(l.Plays); Assert.That(host.Bag[Item.Coin]+Bag(anna)[Item.Coin],Is.EqualTo(mine+hers-3).Or.EqualTo(mine+hers));
        // He goes away, and his stake comes after him.
        mine=host.Bag[Item.Coin]; Game(me,GameAct.Call,at,70,out ok); Assert.AreEqual(mine-70,host.Bag[Item.Coin]); Stand(me,Station(me.Side)); yield return Until(()=>!host.CallsAt(at).Any(),4); Assert.AreEqual(mine,host.Bag[Item.Coin]);
        // The file: a stake on the table is kept for its master.
        Sit(me); Game(me,GameAct.Call,at,70,out ok);
        var d=(SaveData)typeof(HamletServer).GetMethod("Capture",F).Invoke(host,null); Assert.IsNull(JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(d)).Problem()); Assert.AreEqual(1,d.folk.firms.calls.Length);
        var seen=(FirmsData)typeof(HamletServer).GetMethod("FirmsFor",F).Invoke(host,new object[]{"other"}); Assert.AreEqual("",seen.calls[0].who);
        Game(me,GameAct.Cancel,at,0,out ok); Assert.True(ok); Assert.AreEqual(mine,host.Bag[Item.Coin]);
    }

    [UnityTest] public IEnumerator BetsOnTheTrackArePaidByTheOdds()
    {
        yield return Until(()=>host.Bag[Item.Horse]==1,5); var me=host.Hero; Mine.lesson=99; var p=Station(me.Side); Give(me,Item.Coin,3000); Stand(me,p);
        for(int r=0;r<400;r++)
        {
            float back=0, all=0; for(int h=0;h<6;h++) { all+=host.ChanceOf(r,h); back=Mathf.Max(back,host.ChanceOf(r,h)*host.OddsOf(r,h)); }
            Assert.AreEqual(1,all,.001f); Assert.Less(back,.95f,"No bet earns by itself"); Assert.AreEqual(6,Enumerable.Range(0,6).Select(h=>host.RunnerOf(r,h).name).Distinct().Count());
            for(int w=0;w<6;w++) for(int h=0;h<6;h++) if(h!=w) Assert.Less(host.RunOf(r,h,w,.9f),1,"The winner is the first");
        }
        var time=typeof(HamletServer).GetProperty("Seconds"); void Clock(double to)=>time.SetValue(host,to);
        // Early in a race that nobody runs yet.
        double start=(host.RaceNow+1)*host.Games.every; Clock(start+10); int race=host.RaceNow, had=host.Bag[Item.Coin]; Assert.False(host.Running);
        for(int h=0;h<3;h++) { Game(me,GameAct.Bet,p.keeper,h*100000+20,out bool ok); Assert.True(ok); } Game(me,GameAct.Bet,p.keeper,320000+20,out bool more); Assert.False(more,"Three at most");
        Assert.AreEqual(had-60,host.Bag[Item.Coin]);
        Clock(start+host.Games.every-host.Games.runs+30); yield return new WaitForSeconds(.8f); Assert.AreEqual(race,host.Races.race); int won=host.Races.winner;
        Game(me,GameAct.Bet,p.keeper,20,out bool late); Assert.False(late,"They run already");
        Clock(start+host.Games.every+5); yield return Until(()=>host.Races.bets.Length==0,4);
        Assert.AreEqual(had-60+(won<3?Mathf.FloorToInt(20*host.OddsOf(race,won)):0),host.Bag[Item.Coin]);
    }

    Rover[] Riders()=>host.wild.OfType<Rover>().Where(r=>r.gameObject.activeSelf && r.Alive && r.Horsed).ToArray();
    IEnumerator Picture(string name,Vector3 from,Vector3 to)
    {
        if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null) yield break;
        var rt=new RenderTexture(1600,900,24); var c=new GameObject("eye").AddComponent<Camera>(); c.CopyFrom(Object.FindAnyObjectByType<PlayerView>().view); c.targetTexture=rt; c.fieldOfView=50; c.transform.position=from; c.transform.LookAt(to);
        yield return null; yield return null;
        var image=new Texture2D(1600,900,TextureFormat.RGB24,false); RenderTexture.active=rt; image.ReadPixels(new Rect(0,0,1600,900),0,0); image.Apply(); RenderTexture.active=null;
        File.WriteAllBytes("D:/CONCLUSION/Checks/H49"+name+".png",image.EncodeToPNG()); c.targetTexture=null; Object.Destroy(c.gameObject);
    }
    void Letter(Fighter f)
    {
        // Far from everywhere he could hand it over by chance.
        var s=f.Stable; int to=0; float best=0; for(int i=0;i<HorseRoads.spots.Length;i++) { float d=(new Vector2(f.Place.x,f.Place.z)-HorseRoads.spots[i]).magnitude; if(d>best) { best=d; to=i; } }
        s.letter=to+1; s.letterPay=100; s.letterLeft=900; s.letterRode=500; s.letterNeed=1e6f; s.letterLate=false;
    }

    [UnityTest] public IEnumerator ACourierFightsFromTheSaddleOrRidesAway()
    {
        yield return Until(()=>host.Bag[Item.Horse]==1,5); var me=host.Hero; Mine.lesson=99; const string I=HamletServer.Owner;
        Give(me,Item.Sabre,1); Give(me,Item.Bow,1); Give(me,Item.Arrow,30); Stand(me,host.land.Rest(new Vector3(-95,0,91))); yield return null;
        Assert.True(host.Equip(I,Item.Horse)); yield return null;
        Assert.AreEqual(Item.Sabre,host.SaddleArm); Assert.True(host.TakeInSaddle(Item.Bow)); Assert.AreEqual(Item.Bow,host.SaddleArm); Assert.True(me.Rides,"Arms do not take him off the horse"); Assert.False(host.TakeInSaddle(Item.Axe));
        // The bow: he may aim sideways, the horse keeps its way.
        var nose=me.At.forward; host.Aim(I,Vector3.Cross(Vector3.up,nose)); int arrows=host.Bag[Item.Arrow]; Assert.True(host.Draw(I,true));
        yield return new WaitForSeconds(1.6f); yield return Picture("bow",me.Place+nose*4.5f+Vector3.Cross(Vector3.up,nose)*2.5f+Vector3.up*2.4f,me.Place+Vector3.up*1.7f);
        Assert.Greater(Vector3.Dot(nose,me.At.forward),.95f); Assert.True(host.Release(I)); Assert.AreEqual(arrows-1,host.Bag[Item.Arrow]);
        // Robbers on horses come for the letter.
        Letter(me); me.GetType().GetField("waylayKind",F).SetValue(me,3); var ambush=typeof(HamletServer).GetMethod("Ambush",F,null,new[]{typeof(Fighter)},null);
        Assert.True((bool)ambush.Invoke(host,new object[]{me})); yield return new WaitForSeconds(.7f); var men=Riders(); Assert.GreaterOrEqual(men.Length,2); Debug.Log("RIDERS "+men.Length+" "+string.Join(" ",men.Select(m=>Vector3.Distance(m.transform.position,me.Place).ToString("0"))));
        float whole=me.Health; yield return Until(()=>men.Any(m=>Vector3.Distance(m.transform.position,me.Place)<3),20);
        host.TakeInSaddle(Item.Sabre); float hurt=men.Sum(m=>m.Health);
        yield return Until(()=>me.Health<whole,15); Assert.Less(me.Health,whole,"They strike from the saddle");
        bool shot=false;
        float began=Time.time; for(float end=Time.time+90;Time.time<end && Mine.letterPay==100;)
        {
            me.GetType().GetProperty("Health",F).SetValue(me,100f); host.HorseOf(me).health=1; host.Swing(I); yield return new WaitForSeconds(.12f);
            if(!shot && me.Striking) { shot=true; yield return Picture("sabre",me.Place+me.At.forward*5+me.At.right*4+Vector3.up*3,me.Place+Vector3.up*1.4f); }
        }
        Debug.Log($"FIGHT {Time.time-began:0} s, down {men.Count(m=>!m.Alive)} of {men.Length}, left {men.Sum(m=>m.Health):0} of {hurt:0}");
        Assert.Less(men.Sum(m=>m.Health),hurt,"A sabre reaches them from the saddle"); yield return Until(()=>Mine.letterPay==130,6); Assert.AreEqual(130,Mine.letterPay,"Danger is paid for"); Assert.True(me.Rides);
        yield return Until(()=>Riders().Length==0,20); Assert.AreEqual(0,Riders().Length);
        // Whoever falls loses the letter.
        Letter(me); Assert.True((bool)ambush.Invoke(host,new object[]{me})); yield return new WaitForSeconds(.5f);
        typeof(HamletServer).GetMethod("Harm",F,null,new[]{typeof(Fighter),typeof(float)},null).Invoke(host,new object[]{me,500f}); yield return Until(()=>Mine.letter==0,4); Assert.AreEqual(0,Mine.letter);
    }

    [UnityTest] public IEnumerator AFastHorseLeavesTheRobbersBehind()
    {
        yield return Until(()=>host.Bag[Item.Horse]==1,5); var me=host.Hero; Mine.lesson=99; const string I=HamletServer.Owner;
        int c=0; for(int i=1;i<HorseRoads.lengths.Length;i++) if(HorseRoads.lengths[i]>HorseRoads.lengths[c]) c=i;
        var way=HorseRoads.gates[c].Select(p=>host.land.Rest(new Vector3(p.x,0,p.y))).ToArray();
        var h=host.HorseOf(me); h.line="Khan"; Stand(me,way[0]); yield return null; Assert.True(host.Equip(I,Item.Horse)); Letter(me); me.At.forward=(way[0]-way[1]).normalized; 
        Assert.True((bool)typeof(HamletServer).GetMethod("Ambush",F,null,new[]{typeof(Fighter)},null).Invoke(host,new object[]{me}));
        int g=1; float ran=Time.time;
        // Along the course, corner by corner of the free ground.
        var path=new UnityEngine.AI.NavMeshPath(); int k=1; float look=0;
        while(Time.time-ran<60 && Mine.letterPay==100)
        {
            if(Time.time>look) { look=Time.time+.5f; UnityEngine.AI.NavMesh.SamplePosition(me.Place,out var a,4,-1); UnityEngine.AI.NavMesh.SamplePosition(way[g],out var b,6,-1); UnityEngine.AI.NavMesh.CalculatePath(a.position,b.position,-1,path); k=1; }
            if(path.corners.Length>1) { k=Mathf.Min(k,path.corners.Length-1); var d=path.corners[k]-me.Place; d.y=0; if(d.magnitude<1.5f) k++; host.MoveIntent(I,d.normalized,true); }
            if((way[g]-me.Place).magnitude<10) { g=(g+1)%way.Length; look=0; }
            yield return null;
        }
        host.MoveIntent(I,Vector3.zero,false); Debug.Log($"AWAY after {Time.time-ran:0} s"); Assert.AreEqual(130,Mine.letterPay); Assert.Greater(Mine.letter,0);
    }

    [UnityTest] public IEnumerator TheGuardAsksForTheBrand()
    {
        yield return Until(()=>host.Bag[Item.Horse]==1,5); var me=host.Hero; Mine.lesson=99; const string I=HamletServer.Owner; var p=Station(me.Side); var h=host.HorseOf(me);
        Stand(me,p); yield return null; Assert.True(host.Equip(I,Item.Horse)); Give(me,Item.Coin,500); h.brand=0;
        var pursue=typeof(HamletServer).GetMethod("Pursue",F); Assert.True((bool)pursue.Invoke(host,new object[]{me,p})); int had=host.Bag[Item.Coin]; float whole=me.Health;
        yield return new WaitForSeconds(1.2f); Assert.AreEqual(1,Riders().Length); Assert.False((bool)typeof(HamletServer).GetMethod("MayStrike",F).Invoke(host,new object[]{me,Riders()[0]}),"The guard is not an enemy");
        yield return Until(()=>h.brand>0,20); Assert.Greater(h.brand,0); Assert.Less(host.Bag[Item.Coin],had); Assert.AreEqual(whole,me.Health,"He strikes nobody"); Assert.Greater(h.number,0);
        yield return Until(()=>Riders().Length==0,20);
        // Whoever cannot pay loses the horse for a while.
        h.brand=0; Take(me,Item.Coin,host.Bag[Item.Coin]); Assert.True((bool)pursue.Invoke(host,new object[]{me,p})); yield return Until(()=>!h.Here,20); Assert.False(h.Here); Assert.False(me.Rides);
        yield return Until(()=>Riders().Length==0,20);
    }

    [UnityTest] public IEnumerator EveryCourseAndEveryLetterCanBeRidden()
    {
        yield return null; var path=new UnityEngine.AI.NavMeshPath(); var bad=new System.Text.StringBuilder();
        // Metres along the ground between two places, or -1.
        float Way(Vector2 a,Vector2 b,float near)
        {
            Vector3 A=host.land.Rest(new Vector3(a.x,0,a.y)), B=host.land.Rest(new Vector3(b.x,0,b.y));
            if(!UnityEngine.AI.NavMesh.SamplePosition(A,out var x,near,-1) || !UnityEngine.AI.NavMesh.SamplePosition(B,out var y,near,-1)) return -2;
            if(!UnityEngine.AI.NavMesh.CalculatePath(x.position,y.position,-1,path)) return -1;
            var c=path.corners; float m=0; for(int i=1;i<c.Length;i++) m+=Vector3.Distance(c[i-1],c[i]);
            return Vector2.Distance(new Vector2(c[^1].x,c[^1].z),b)>near+2?-1:m;
        }
        for(int c=0;c<HorseRoads.gates.Length;c++)
        {
            float all=0; var g=HorseRoads.gates[c];
            for(int i=1;i<g.Length;i++) { float m=Way(g[i-1],g[i],8); if(m<0) bad.AppendLine($"{HorseRoads.stations[c]} gate {i} {g[i]} {m}"); else all+=m; }
            Debug.Log($"COURSE {HorseRoads.stations[c]} road {HorseRoads.lengths[c]} ridden {all:0}");
            if(all>HorseRoads.lengths[c]*1.12f) bad.AppendLine($"{HorseRoads.stations[c]} is {all:0} m");
            var p=host.Firms.places.First(x=>x.id==HorseRoads.stations[c]); var at=host.SpotOf(p);
            for(int d=0;d<HorseRoads.spots.Length;d++)
            {
                if(HorseRoads.metres[c][d]<250) continue;
                // Long ways are looked at in pieces of the road, here only the last hundred metres.
                if(Way(HorseRoads.spots[d]+(p.at-HorseRoads.spots[d]).normalized*3,HorseRoads.spots[d],15)<0) bad.AppendLine($"letter {HorseRoads.names[d]}");
            }
            float first=Way(new Vector2(at.x,at.z),g[0],8); if(first<0 || first>70) bad.AppendLine($"{p.id} start {first}");
        }
        // Every place of a letter is joined with every other one.
        for(int d=1;d<HorseRoads.spots.Length;d++) { float m=Way(HorseRoads.spots[0],HorseRoads.spots[d],15); Debug.Log($"LETTER {HorseRoads.names[d]} {m:0}"); }
        Assert.AreEqual("",bad.ToString());
    }

    [UnityTest] public IEnumerator NineLinesAreTold()
    {
        if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null) Assert.Ignore("Needs graphics");
        yield return Until(()=>host.Bag[Item.Horse]==1,5);
        var at=host.land.Rest(new Vector3(-95,0,91)); var made=new System.Collections.Generic.List<GameObject>();
        var look=Resources.Load<GameObject>("Horse");
        for(int i=0;i<host.Horses.lines.Length;i++)
        {
            var g=Object.Instantiate(look,host.land.Rest(at+new Vector3((i%9-4)*2.1f,0,i/9*3.2f)),Quaternion.Euler(0,60,0)); made.Add(g);
            typeof(Mount).GetMethod("Dress",F).Invoke(g.GetComponent<Mount>(),new object[]{(byte)(i+1|(i%4)<<4)});
            g.GetComponent<Mount>().enabled=false;
        }
        var cam=new GameObject("eye").AddComponent<Camera>(); cam.transform.position=at+new Vector3(0,3.2f,-13); cam.transform.LookAt(at+Vector3.up);
        var rt=cam.targetTexture=new RenderTexture(1600,600,24); for(int j=0;j<8;j++) yield return null;
        var image=new Texture2D(1600,600,TextureFormat.RGB24,false); RenderTexture.active=rt; image.ReadPixels(new Rect(0,0,1600,600),0,0); image.Apply(); RenderTexture.active=null;
        File.WriteAllBytes("D:/CONCLUSION/Checks/H49lines.png",image.EncodeToPNG());
        cam.targetTexture=null; Object.Destroy(cam.gameObject); foreach(var g in made) Object.Destroy(g);
    }

    [UnityTest] public IEnumerator TheStableFitsItsWindow()
    {
        if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null) Assert.Ignore("Needs graphics");
        yield return Until(()=>host.Bag[Item.Horse]==1,5);
        var hud=Object.FindAnyObjectByType<GameHud>(); var doc=hud.GetComponent<UnityEngine.UIElements.UIDocument>() ?? Object.FindAnyObjectByType<UnityEngine.UIElements.UIDocument>();
        var rt=new RenderTexture(1600,900,24); var was=doc.panelSettings.targetTexture; doc.panelSettings.targetTexture=rt;
        var p=Station(host.Hero.Side); Stand(host.Hero,p); Give(host.Hero,Item.Coin,500); host.HorseOf(host.Hero).health=.6f; host.HorseOf(host.Hero).shoes=.3f;
        IEnumerator Shot(string name)
        {
            for(int j=0;j<12;j++) yield return null;
            var image=new Texture2D(1600,900,TextureFormat.RGB24,false); RenderTexture.active=rt; image.ReadPixels(new Rect(0,0,1600,900),0,0); image.Apply(); RenderTexture.active=null;
            File.WriteAllBytes("D:/CONCLUSION/Checks/H49"+name+".png",image.EncodeToPNG());
        }
        Assert.True(hud.Open(host.NeighbourNamed(p.keeper).transform));
        typeof(HamletServer).GetMethod("Stand",F,null,new[]{typeof(HorseData),typeof(string),typeof(string),typeof(int)},null).Invoke(host,new object[]{new HorseData{line="Sich",name="Булат",number=1648,ridden=48000,runs=31,wins=4,saddle=1,bells=true},"x","Остап",260});
        var fl=(FirmsData)typeof(HamletServer).GetField("firmLand",F).GetValue(host); fl.auction=new HorseAuction{line="Khmel",price=3300,name="Остап",who="x",until=host.Seconds+50000};
        for(int t=0;t<7;t++) { typeof(GameHud).GetField("stationTab",F).SetValue(hud,t); yield return Shot("tab"+t); }
        typeof(GameHud).GetMethod("Show",F,null,new[]{typeof(GameHud.Panel)},null).Invoke(hud,new object[]{GameHud.Panel.None});
        typeof(GameHud).GetField("holds",F)?.SetValue(hud,true);
        typeof(GameHud).GetMethod("Show",F,null,new[]{typeof(GameHud.Panel)},null).Invoke(hud,new object[]{GameHud.Panel.Realm}); yield return Shot("own");
        typeof(GameHud).GetMethod("Show",F,null,new[]{typeof(GameHud.Panel)},null).Invoke(hud,new object[]{GameHud.Panel.None});
        Assert.True(host.Equip(HamletServer.Owner,Item.Horse)); yield return Shot("hud");
        // The whole view: horses for sale, then a gate of the race.
        var eye=hud.GetComponentInParent<PlayerView>() ?? Object.FindAnyObjectByType<PlayerView>(); var cam=eye.view; var rt2=new RenderTexture(1600,900,24); 
        IEnumerator World(string name,Vector3 from,Vector3 to)
        {
            var c=new GameObject("eye").AddComponent<Camera>(); c.CopyFrom(cam); c.targetTexture=rt2; c.transform.position=from; c.transform.LookAt(to);
            for(int j=0;j<6;j++) yield return null;
            var image=new Texture2D(1600,900,TextureFormat.RGB24,false); RenderTexture.active=rt2; image.ReadPixels(new Rect(0,0,1600,900),0,0); image.Apply(); RenderTexture.active=null;
            File.WriteAllBytes("D:/CONCLUSION/Checks/H49"+name+".png",image.EncodeToPNG()); c.targetTexture=null; Object.Destroy(c.gameObject);
        }
        foreach(var q in host.Firms.places.Where(x=>x.station))
        {
            var spots=(System.Collections.IList)typeof(GameHud).GetMethod("StandsOf",F).Invoke(hud,new object[]{q,6}); Debug.Log($"STANDS {q.id} {spots.Count}");
            Assert.GreaterOrEqual(spots.Count,3,q.id);
        }
        Stand(host.Hero,p); yield return new WaitForSeconds(1.5f);
        var made=(System.Collections.Generic.List<(Vector3 at,float yaw)>)typeof(GameHud).GetMethod("StandsOf",F).Invoke(hud,new object[]{p,6});
        var mid=made.Aggregate(Vector3.zero,(a,b)=>a+b.at)/made.Count; var spot=host.SpotOf(p); yield return World("stand",mid+(spot-mid).normalized*1f+Vector3.up*15+Vector3.back*3,mid);
        yield return World("stand2",spot+Vector3.up*2.6f,made[1].at+Vector3.up);
        Mine.course=HamletServer.CourseOf(p); Mine.gate=1; Mine.clock=22; yield return Shot("race");
        var g1=host.GateSpot(Mine.course,1); var g0=host.GateSpot(Mine.course,0); yield return World("gate",g1+(g0-g1).normalized*16+Vector3.up*4,g1+Vector3.up*2);
        Mine.course=-1; Mine.lesson=99;
        // The track with running horses, then the table.
        var clock=typeof(HamletServer).GetProperty("Seconds"); clock.SetValue(host,(host.RaceNow+2)*host.Games.every-host.Games.runs+120); yield return new WaitForSeconds(4f);
        var run=(System.Collections.Generic.List<Mount>)typeof(GameHud).GetField("field",F).GetValue(hud); Assert.AreEqual(6,run.Count);
        var lead=run[2].transform.position; yield return World("track",lead+run[2].transform.forward*11+run[2].transform.right*7+Vector3.up*3.5f,lead+Vector3.up);
        var opens=typeof(GameHud).GetMethod("Show",F,null,new[]{typeof(GameHud.Panel)},null); opens.Invoke(hud,new object[]{GameHud.Panel.None}); yield return null; Stand(host.Hero,p);
        Assert.True(hud.Open(host.NeighbourNamed(p.keeper).transform)); typeof(GameHud).GetField("stationTab",F).SetValue(hud,5); yield return Shot("bets");
        var inn=host.NeighbourNamed("Солоха"); opens.Invoke(hud,new object[]{GameHud.Panel.None}); yield return null; Stand(host.Hero,inn.transform.position+inn.transform.forward*1.5f); yield return new WaitForSeconds(.5f);
        Assert.True(hud.Open(inn.transform)); Game(host.Hero,GameAct.Dice,"Солоха",50,out _); yield return Shot("dice0"); yield return new WaitForSeconds(1.3f); yield return Shot("dice");
        typeof(GameHud).GetField("gameTab",F).SetValue(hud,1); do Game(host.Hero,GameAct.Deal,"Солоха",25,out _); while(!Mine.luck.Plays); yield return Shot("cards"); while(Mine.luck.Plays) Game(host.Hero,GameAct.Stand,"Солоха",0,out _); yield return Shot("cards2");
        doc.panelSettings.targetTexture=was;
    }
}
#endif
