#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// The second market: no coin and no horse is ever in two places or in none.
public class Deal59Tests : Wire48Base
{
    [OneTimeSetUp] public void Before() { HamletServer.Market56Wanted=true; HamletServer.TestPlusWanted=true; }
    [OneTimeTearDown] public void After() { HamletServer.Market56Wanted=null; HamletServer.TestPlusWanted=null; }
    Visitor va, vb; Fighter a, b; int at; static readonly WaitForSeconds second=new(1.3f);
    void Stand(Fighter f,Vector3 p) { var c=f.Body; c.enabled=false; c.transform.position=p+Vector3.up*.05f; c.enabled=true; Physics.SyncTransforms(); }
    bool Do(Fighter f,HorseAct x,int n,out string said) { said=host.ServeHorse(f,(byte)x,at,n,out bool ok); Debug.Log($"DEAL59 {f.Name} {x} {n} {ok}: {said}"); return ok; }
    bool Deal(Fighter f,DealAct x,int arg,int n,out string said) { said=host.ServeHorse(f,(byte)HorseAct.Deal,HamletServer.Op(x,arg),n,out bool ok); Debug.Log($"DEAL59 {f.Name} {x} {arg} {n} {ok}: {said}"); return ok; }
    HorseData Own(Fighter f,string line="Village") { Assert.True(Do(f,HorseAct.Buy,System.Array.FindIndex(host.Horses.lines,l=>l.id==line),out var w),w); var h=f.Stable.horses[^1]; Assert.True(Do(f,HorseAct.Register,f.Stable.horses.Length-1,out w),w); h.until=host.Registry.D.clock+1e6; return h; }
    // Every coin of the two, in bags, in offers, in bonds and on the way.
    FirmsData Land=>(FirmsData)typeof(HamletServer).GetField("firmLand",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(host);
    int Coins=>va.Bag[Item.Coin]+vb.Bag[Item.Coin]+Land.offers.Sum(o=>o.coins)+Land.rents.Sum(r=>r.bond)+Land.dues.Sum(d=>d.coins);
    int Horses59=>a.Stable.horses.Length+b.Stable.horses.Length+Land.lots.Length;
    IEnumerator Two()
    {
        yield return new WaitForSeconds(2); Guest("anna",side:Side.Host); Guest("borys",side:Side.Host); yield return Until(()=>host.Visitors.Count(v=>v.Name is "anna" or "borys")==2,20);
        va=host.Visitors.Find(v=>v.Name=="anna"); vb=host.Visitors.Find(v=>v.Name=="borys"); a=va.Fighter; b=vb.Fighter; va.Bag.Add(Item.Coin,60000); vb.Bag.Add(Item.Coin,60000);
        at=System.Array.FindIndex(host.Firms.places,p=>p.station && p.side==Side.Host); var k=host.NeighbourNamed(host.Firms.places[at].keeper).transform; Stand(a,k.position+k.forward*1.5f); Stand(b,k.position+k.forward*1.5f+k.right*1.4f); yield return second;
        // Free stalls for both, so that the test is about the market.
        host.Horses.stalls=new[]{4,4,4,5,4,4}; yield return second;
    }

    [UnityTest,Timeout(300000)] public IEnumerator ALoadFillsTheBags()
    {
        yield return Two(); var h=Own(a,"Town"); Assert.False(Do(a,HorseAct.Letter,4,out var w)); StringAssert.Contains("сак",w); h.bags=true; va.Bag.Add(Item.Grain,5); h.cargo=new int[(int)Item.Count]; h.cargo[(int)Item.Grain]=1; Assert.False(Do(a,HorseAct.Letter,4,out _),"the bags are not empty"); h.cargo=System.Array.Empty<int>();
        Assert.True(Do(a,HorseAct.Letter,4,out w),w); Assert.True(a.Stable.haul); Assert.Greater(a.Stable.letterPay,0); var s=a.Stable;
        host.ServeHorse(a,(byte)HorseAct.Pack,0,HamletServer.PackCode(0,Item.Grain,true,1),out bool ok); Assert.False(ok,"no place for his own things"); Assert.Greater(host.LetterPay(800,4,host.Horses.Of("Cossack")),host.LetterPay(800,4,host.Horses.Of("Town")),"a stronger horse earns more"); Assert.True(Do(a,HorseAct.Quit,0,out _)); Assert.AreEqual(0,s.letter);
    }

    // How the windows of the market look. Only to be looked at.
    [UnityTest,Explicit,Timeout(300000)] public IEnumerator Windows()
    {
        const System.Reflection.BindingFlags F=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Instance; yield return Two(); var hud=Object.FindAnyObjectByType<GameHud>(); var doc=Object.FindAnyObjectByType<UnityEngine.UIElements.UIDocument>(); var rt=new RenderTexture(1600,900,24); var was=doc.panelSettings.targetTexture; doc.panelSettings.targetTexture=rt;
        var me=host.Hero; host.Bag.Add(Item.Coin,40000); var k=host.NeighbourNamed(host.Firms.places[at].keeper).transform; Stand(me,k.position+k.forward*1.5f-k.right*1.2f); yield return second;
        var mine=Own(me,"Town"); var his=Own(a); Own(b); mine.past=new[]{"Остап, день 3, 240 монет","Марія, день 9, 300 монет"}; mine.cups=new[]{2,1,0}; mine.ridden=48200; mine.runs=31; Assert.True(Do(me,HorseAct.Number,777,out _)); Assert.True(Deal(me,DealAct.PlateOff,0,mine.id,out _)); Assert.True(Do(me,HorseAct.Number,1000,out _));
        me.Stable.licences=31; Assert.True(Deal(me,DealAct.Loan,0,System.Array.FindIndex(host.Horses.lines,l=>l.id=="Cossack"),out var w),w); Assert.True(Do(me,HorseAct.Register,1,out _)); Assert.True(Deal(a,DealAct.PlateOff,0,his.id,out _)); Assert.True(Deal(a,DealAct.PlateSell,Land.plates[^1].code,1800,out _));
        var extra=Own(me); int lot; Assert.True(Do(me,HorseAct.Offer,2*HorseRules.Asks+320,out _)); lot=Land.lots[^1].id; Assert.True(Deal(b,DealAct.Haggle,lot,250,out _)); Assert.True(Do(a,HorseAct.Offer,0*HorseRules.Asks+280,out w),w); lot=Land.lots[^1].id; Assert.True(Deal(me,DealAct.Haggle,lot,200,out _)); Assert.True(Deal(a,DealAct.Ask,Land.offers[^1].id,240,out _));
        Assert.True(Deal(b,DealAct.Propose,0,0,out w),w); Assert.True(Deal(b,DealAct.Mine,0,b.Stable.horses[0].id,out _)); Assert.True(Deal(me,DealAct.Mine,0,mine.id,out _)); Assert.True(Deal(b,DealAct.Coins,0,700,out _)); Assert.True(Deal(b,DealAct.Agree,0,host.DealOf(me).version,out _)); Assert.True(Deal(me,DealAct.Test,0,System.Array.FindIndex(host.Horses.lines,l=>l.id=="Onyx"),out _));
        typeof(GameHud).GetField("compareA",F).SetValue(hud,1); typeof(GameHud).GetField("compareB",F).SetValue(hud,4); typeof(GameHud).GetField("deedOf",F).SetValue(hud,mine.id); Assert.True(hud.Open(k));
        for(int t=0;t<8;t++)
        {
            typeof(GameHud).GetField("stationTab",F).SetValue(hud,t); for(int j=0;j<12;j++) yield return null;
            for(int page=0;page<(t is 2 or 3 ? 4:2);page++)
            {
                foreach(var s in UnityEngine.UIElements.UQueryExtensions.Query<UnityEngine.UIElements.ScrollView>(doc.rootVisualElement).ToList()) s.scrollOffset=new Vector2(0,page*620); for(int j=0;j<6;j++) yield return null;
                var image=new Texture2D(1600,900,TextureFormat.RGB24,false); RenderTexture.active=rt; image.ReadPixels(new Rect(0,0,1600,900),0,0); image.Apply(); RenderTexture.active=null; System.IO.File.WriteAllBytes($"D:/CONCLUSION/Checks/Look59/m{t}{page}.png",image.EncodeToPNG()); Object.Destroy(image);
            }
        }
        doc.panelSettings.targetTexture=was;
    }

    [UnityTest,Timeout(300000)] public IEnumerator HagglingHoldsTheCoins()
    {
        yield return Two(); var h=Own(a); Own(b,"Town"); int all=Coins, horses=Horses59, number=h.number;
        Assert.True(Do(a,HorseAct.Offer,0*HorseRules.Asks+400,out _)); int lot=Land.lots[^1].id; Assert.AreEqual(horses,Horses59); Assert.False(Deal(a,DealAct.Haggle,lot,300,out _),"his own"); Assert.False(Deal(b,DealAct.Haggle,lot,400,out _),"no less than the price"); Assert.False(Deal(b,DealAct.Haggle,lot,-5,out _));
        int had=vb.Bag[Item.Coin]; Assert.True(Deal(b,DealAct.Haggle,lot,300,out _)); Assert.AreEqual(had-300,vb.Bag[Item.Coin]); Assert.AreEqual(all,Coins); Assert.False(Deal(b,DealAct.Haggle,lot,310,out _),"one at a time"); int id=Land.offers[0].id;
        // The seller asks for more, the buyer agrees only to what he sees.
        Assert.False(Deal(b,DealAct.Ask,id,350,out _)); Assert.True(Deal(a,DealAct.Ask,id,350,out _)); Assert.False(Deal(b,DealAct.Yes,340,id,out _)); Assert.True(Deal(b,DealAct.Yes,350,id,out _)); Assert.AreEqual(had-350,vb.Bag[Item.Coin]); Assert.AreEqual(all-18,Coins,"the state takes its part once");
        Assert.False(Deal(a,DealAct.Yes,300,id,out _)); Assert.False(Do(a,HorseAct.Take,lot,out _),"it is not his any more"); Assert.True(Do(b,HorseAct.Take,lot,out _)); Assert.AreEqual(had-350,vb.Bag[Item.Coin]); Assert.AreEqual(horses,Horses59); Assert.AreSame(h,b.Stable.horses[^1]); Assert.AreEqual(number,h.number); Assert.AreEqual(1,h.past.Length); StringAssert.Contains("350",h.past[0]); Assert.AreEqual(0,h.brand);
        // Taken back by the seller: the coins of the buyer come home by themselves.
        Assert.True(Do(b,HorseAct.Register,1,out _)); h.until=host.Registry.D.clock+1e6; Assert.True(Do(b,HorseAct.Offer,1*HorseRules.Asks+500,out var w),w); lot=Land.lots[^1].id; all=Coins; Assert.True(Deal(a,DealAct.Haggle,lot,100,out _)); Assert.True(Do(b,HorseAct.Take,lot,out _)); yield return second; Assert.AreEqual(0,Land.offers.Length); Assert.AreEqual(all,Coins);
    }

    [UnityTest,Timeout(300000)] public IEnumerator TwoPeopleExchange()
    {
        yield return Two(); var x=Own(a); var y=Own(b,"Town"); int all=Coins, slot=vb.Slot; Assert.True(Deal(a,DealAct.Propose,0,slot,out var w),w); var d=host.DealOf(a); Assert.NotNull(d); Assert.False(Deal(b,DealAct.Propose,0,va.Slot,out _),"one talk at a time");
        Assert.True(Deal(a,DealAct.Mine,0,x.id,out _)); Assert.False(Deal(b,DealAct.Mine,0,x.id,out _),"somebody else's horse"); Assert.True(Deal(b,DealAct.Mine,0,y.id,out _)); Assert.True(Deal(a,DealAct.Coins,0,500,out _)); int seen=d.version; Assert.True(Deal(b,DealAct.Agree,0,seen,out _));
        // He changes the sum after the other has agreed: the word is taken back.
        Assert.True(Deal(a,DealAct.Coins,0,5,out _)); Assert.False(d.okB); Assert.False(Deal(a,DealAct.Agree,0,seen,out _)); Assert.True(Deal(a,DealAct.Agree,0,d.version,out _)); Assert.AreSame(x,a.Stable.horses[0]);
        Assert.True(Deal(b,DealAct.Agree,0,d.version,out _)); Assert.Null(host.DealOf(a)); Assert.AreSame(y,a.Stable.horses.Single()); Assert.AreSame(x,b.Stable.horses.Single()); Assert.AreEqual(1,va.Bag[Item.Horse]); Assert.AreEqual(1,vb.Bag[Item.Horse]); Assert.AreEqual(all-1,Coins);
        // The horse goes to the stand while they talk: nothing happens.
        Assert.True(Deal(a,DealAct.Propose,0,slot,out _)); d=host.DealOf(a); Assert.True(Deal(a,DealAct.Mine,0,y.id,out _)); Assert.True(Do(a,HorseAct.Register,0,out _)); y.until=host.Registry.D.clock+1e6; Assert.True(Do(a,HorseAct.Offer,0*HorseRules.Asks+90,out w),w); Assert.True(Deal(a,DealAct.Agree,0,d.version,out _)); Assert.False(Deal(b,DealAct.Agree,0,d.version,out _)); Assert.AreEqual(1,b.Stable.horses.Length);
        Stand(a,a.Place+new Vector3(60,0,0)); yield return second; Assert.Null(host.DealOf(b),"they went apart");
    }

    [UnityTest,Timeout(300000)] public IEnumerator ALeaseComesHome()
    {
        yield return Two(); var x=Own(a); int all=Coins; x.ridden=1234; Assert.True(Deal(a,DealAct.Propose,1,vb.Slot,out _)); var d=host.DealOf(a); Assert.True(Deal(a,DealAct.Mine,0,x.id,out _)); Assert.True(Deal(a,DealAct.Bond,0,100,out _)); Assert.True(Deal(a,DealAct.Days,0,2,out _)); Assert.False(Deal(a,DealAct.Coins,0,5,out _)); Assert.True(Deal(b,DealAct.Coins,0,40,out _));
        Assert.True(Deal(a,DealAct.Agree,0,d.version,out _)); Assert.True(Deal(b,DealAct.Agree,0,d.version,out _)); Assert.AreSame(x,b.Stable.horses.Single()); Assert.AreEqual(0,a.Stable.horses.Length); Assert.AreEqual(1,host.OwnedHorses(a),"his stall waits for it"); Assert.AreEqual(all-2,Coins);
        // The tenant does not own it.
        Assert.False(Do(b,HorseAct.Sell,0,out _)); Assert.False(Do(b,HorseAct.Offer,500,out _)); Assert.False(Do(b,HorseAct.Number,777,out _)); Assert.False(Do(b,HorseAct.Tune,3,out _)); Assert.AreEqual(0,host.HorseOwed(x));
        x.ridden=5000; Assert.True(Deal(b,DealAct.Return,0,x.id,out _)); Assert.AreSame(x,a.Stable.horses.Single()); Assert.AreEqual(5000,x.ridden); Assert.AreEqual(0,x.rent); Assert.AreEqual(all-2,Coins); Assert.AreEqual(1,va.Bag[Item.Horse]); Assert.AreEqual(0,vb.Bag[Item.Horse]);
        // The term runs out and the tenant is away: the owner has it all the same, and the copy of the tenant is worth nothing.
        Assert.True(Deal(a,DealAct.Propose,1,vb.Slot,out _)); d=host.DealOf(a); Deal(a,DealAct.Mine,0,x.id,out _); Deal(a,DealAct.Bond,0,100,out _); Assert.True(Deal(a,DealAct.Agree,0,d.version,out _)); Assert.True(Deal(b,DealAct.Agree,0,d.version,out _)); var r=Land.rents.Single(); string tenant=r.tenant; r.tenant="nobody"; r.until=host.Seconds-5; yield return second; yield return second;
        Assert.AreEqual(0,Land.rents.Length); Assert.AreEqual(1,a.Stable.horses.Length); Assert.AreEqual(x.id,a.Stable.horses[0].id); Assert.AreEqual(0,b.Stable.horses.Length,"the copy is gone"); Assert.AreEqual(all-2,Coins);
    }

    [UnityTest,Timeout(300000)] public IEnumerator NumbersPartsAndTheTestShop()
    {
        yield return Two(); var x=Own(a); int was=x.number; Assert.True(Do(a,HorseAct.Number,777,out var w),w); Assert.True(Deal(a,DealAct.PlateOff,0,x.id,out _)); Assert.AreNotEqual(777,x.number); Assert.True(Land.plates.Single().code==777); Assert.AreEqual(Land.numbers.Length,Land.numbers.Distinct().Count());
        var y=Own(b,"Town"); Assert.False(Do(b,HorseAct.Number,777,out _),"it is in a drawer"); Assert.False(Deal(b,DealAct.PlateOn,777,y.id,out _),"somebody else's"); Assert.True(Deal(a,DealAct.PlateSell,777,9000,out _)); Assert.False(Deal(a,DealAct.PlateOn,777,x.id,out _),"it is on the stand"); Assert.False(Deal(b,DealAct.PlateTake,777,8000,out _)); int all=Coins;
        Assert.True(Deal(b,DealAct.PlateTake,777,9000,out _)); Assert.AreEqual(all-450,Coins); Assert.False(Deal(b,DealAct.PlateTake,777,9000,out _)); Assert.True(Deal(b,DealAct.PlateOn,777,y.id,out _)); Assert.AreEqual(777,y.number); Assert.AreEqual(0,Land.plates.Length); Assert.AreEqual(1,Land.numbers.Count(n=>n==777));
        // By parts: it is his, but he sells it only when it is paid.
        a.Stable.licences=31; int sich=System.Array.FindIndex(host.Horses.lines,l=>l.id=="Cossack"); Assert.True(Deal(a,DealAct.Loan,0,sich,out w),w); var z=a.Stable.horses[^1]; Assert.Greater(z.loan,0); Assert.False(Deal(a,DealAct.Loan,0,sich,out _)); int i=a.Stable.horses.Length-1; Assert.False(Do(a,HorseAct.Sell,i,out _)); Assert.False(Do(a,HorseAct.Offer,i*HorseRules.Asks+5000,out _)); Assert.True(Do(a,HorseAct.Register,i,out _));
        Assert.AreEqual(0,host.LoanOwed(z)); z.loanDue=host.Registry.D.clock-1; Assert.AreEqual(z.loanPart,host.LoanOwed(z)); z.loanDue=host.Registry.D.clock-8*host.Registry.D.day; yield return second; Assert.True(z.Taken); Assert.AreEqual(0,z.loan); Assert.Greater(z.due,1000);
        // The test shop: no stall, no receipt; the same receipt twice gives nothing.
        int onyx=System.Array.FindIndex(host.Horses.lines,l=>l.id=="Onyx"); host.Horses.stalls=new[]{1,1,1,1,1,1}; yield return second; Assert.False(Deal(b,DealAct.Test,0,onyx,out w)); StringAssert.Contains("Оплату не почато",w); host.Horses.stalls=new[]{4,4,4,5,4,4}; yield return second; int coins=Coins; Assert.True(Deal(b,DealAct.Test,0,onyx,out _)); var t=b.Stable.horses[^1]; Assert.True(t.test); Assert.AreEqual(1,t.serial); Assert.AreEqual(coins,Coins);
        host.Receipt59(b,Land.royals[0],out bool twice); Assert.False(twice); Assert.False(Do(b,HorseAct.Sell,b.Stable.horses.Length-1,out _)); Assert.False(Do(b,HorseAct.Offer,(b.Stable.horses.Length-1)*HorseRules.Asks+5,out _)); Assert.True(Deal(b,DealAct.Refund,0,t.id,out _)); Assert.False(b.Stable.horses.Contains(t)); Assert.False(Deal(b,DealAct.Refund,0,t.id,out _));
        // The file knows all of it.
        var back=JsonUtility.FromJson<FirmsData>(JsonUtility.ToJson(Land)); Assert.AreEqual(Land.royals.Length,back.royals.Length); Assert.AreEqual(Land.numbers.Length,back.numbers.Length);
    }
}
#endif
