#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Horses and homes: nobody loses a horse, nobody gets one place too many.
public class Stall58PlayTests : Wire48Base
{
    long nonce=9000;
    [OneTimeSetUp] public void Before() { HamletServer.Market56Wanted=true; HamletServer.TestPlusWanted=true; }
    [OneTimeTearDown] public void After() { HamletServer.Market56Wanted=null; HamletServer.TestPlusWanted=null; }
    Registry Book=>host.Registry;
    void Stand(Fighter f,Vector3 at) { var c=f.Body; c.enabled=false; c.transform.position=at+Vector3.up*.05f; c.enabled=true; Physics.SyncTransforms(); }
    int At(Side s)=>System.Array.FindIndex(host.Firms.places,p=>p.station && p.side==s);
    void ToKeeper(Fighter f,int at) { var k=host.NeighbourNamed(host.Firms.places[at].keeper).transform; Stand(f,k.position+k.forward*1.5f); }
    bool Do(Fighter f,HorseAct a,int at,int n,out string said) { said=host.ServeHorse(f,(byte)a,at,n,out bool ok); Debug.Log($"STALL58 {a} {n} {ok}: {said}"); return ok; }
    Address Free(Grade g)=>Book.All.First(x=>x.deed==Deed56.Yard && x.grade==g && !host.Taken(x.lot) && Book.StateOf(x)=="free");
    Said Act(Visitor v,EstateAct a,string id="",int x=0) { host.Calm56(v.Key); return host.ServeEstate(v.Fighter,a,id,x,0,"",nonce++); }
    Said Buy(Visitor v,Grade g) { var a=Free(g); Put(v,host.land.Rest(new Vector3(a.gate.x,0,a.gate.y))); return Act(v,EstateAct.Buy,a.id,Book.Price(a)); }
    int Home(Fighter f)=>f.Stable.horses.Count(h=>h.Here && !h.lent);

    [UnityTest,Timeout(400000)] public IEnumerator TheHomeKeepsTheHorses()
    {
        yield return new WaitForSeconds(2); Guest("anna",side:Side.Host); Guest("borys",side:Side.Host); yield return Until(()=>host.Visitors.Count(v=>v.Name is "anna" or "borys")==2,20);
        var va=host.Visitors.Find(v=>v.Name=="anna"); var vb=host.Visitors.Find(v=>v.Name=="borys"); Fighter a=va.Fighter, b=vb.Fighter; var ha=Book.ByKey(va.Key); var hb=Book.ByKey(vb.Key); va.Bag.Add(Item.Coin,40000); vb.Bag.Add(Item.Coin,40000);
        int at=At(Side.Host), village=0, town=1; var wait=new WaitForSeconds(1.6f); yield return wait;
        // The room of an inn: one, with or without the subscription.
        Assert.AreEqual(1,a.Stable.stalls); Assert.AreEqual((int)Grade.Room,a.Stable.grade); ToKeeper(a,at); Assert.True(Do(a,HorseAct.Buy,at,village,out _)); int had=va.Bag[Item.Coin]; Assert.False(Do(a,HorseAct.Buy,at,town,out _)); Assert.AreEqual(had,va.Bag[Item.Coin],"a refusal costs nothing");
        Assert.False(Do(a,HorseAct.Stall,at,0,out var no)); StringAssert.Contains("житло",no); Assert.AreEqual(had,va.Bag[Item.Coin]); host.Subscribe(ha,30,"test"); yield return wait; Assert.AreEqual(1,a.Stable.stalls,"a subscription does not make a house of a room"); host.Subscribe(ha,0,"test");
        // A town house: two, and three with the subscription.
        var said=Buy(va,Grade.TownHouse); Assert.True(said.ok,said.text); yield return wait; Assert.AreEqual(2,a.Stable.stalls); Assert.False(a.Stable.plus); ToKeeper(a,at); Assert.True(Do(a,HorseAct.Buy,at,town,out _)); Assert.False(Do(a,HorseAct.Buy,at,village,out no)); StringAssert.Contains("підписка",no);
        host.Subscribe(ha,30,"test"); host.Subscribe(ha,30,"test"); yield return wait; Assert.AreEqual(1,Book.D.plus.Count(p=>p.who==ha.id)); Assert.AreEqual(3,a.Stable.stalls); Assert.AreEqual(2,a.Stable.horses.Length,"it opens a place, it brings no horse"); ToKeeper(a,at); Assert.True(Do(a,HorseAct.Buy,at,village,out _)); Assert.False(Do(a,HorseAct.Buy,at,village,out _)); yield return wait;
        var ids=a.Stable.horses.Select(h=>h.id).ToArray(); Assert.AreEqual(3,ids.Distinct().Count()); Assert.False(ids.Contains(0)); var names=a.Stable.horses.Select(h=>h.name).ToArray();
        // The provider does not answer: nothing is taken away.
        Assert.True(host.Doubt58(ha,true)); yield return wait; Assert.AreEqual(3,a.Stable.stalls); Assert.AreEqual(3,Home(a)); Assert.True(host.Doubt58(ha,false));
        // It ends while he rides: he stays in the saddle, and only then the last one goes under guard.
        Stand(a,host.land.Rest(new Vector3(host.Firms.places[at].at.x+9,0,host.Firms.places[at].at.y+9))); Assert.Null(host.Serve(va,Item.Horse)); Assert.True(a.Rides); host.Subscribe(ha,0,"test"); yield return wait; Assert.AreEqual(2,a.Stable.stalls); Assert.True(a.Rides); Assert.AreEqual(3,Home(a)); a.Dismount(); yield return wait; Assert.AreEqual(2,Home(a)); Assert.AreEqual(2,va.Bag[Item.Horse]);
        var kept=a.Stable.horses.Single(h=>h.stored); Assert.AreEqual(ids[2],kept.id); kept.ridden=777; int left=System.Array.IndexOf(a.Stable.horses,kept); ToKeeper(a,at); Assert.False(Do(a,HorseAct.First,-1,left,out _)); Assert.False(Do(a,HorseAct.Shoe,at,left,out _));
        for(int i=0;i<30;i++) host.HorseDay(a); Assert.AreEqual(1,a.Stable.horses.Count(h=>h.stored),"no day takes it away"); va.Bag.Add(Item.Grain,20);
        // He chooses himself who is at home.
        Assert.True(Do(a,HorseAct.Home,at,left,out _)); Assert.AreSame(kept,a.Stable.horses[0]); Assert.True(kept.Here); Assert.AreEqual(777,kept.ridden); Assert.AreEqual(2,Home(a)); Assert.AreEqual(2,va.Bag[Item.Horse]); Assert.AreEqual(1,a.Stable.horses.Count(h=>h.stored));
        host.Subscribe(ha,30,"test"); yield return wait; Assert.AreEqual(3,Home(a)); CollectionAssert.AreEquivalent(ids,a.Stable.horses.Select(h=>h.id)); CollectionAssert.AreEquivalent(names,a.Stable.horses.Select(h=>h.name));
        // The yard is given back: one at home, two under guard.
        host.Subscribe(ha,0,"test"); var t=Book.YardOf(ha); said=Act(va,EstateAct.MoveOut,t.id,t.version); Assert.True(said.ok,said.text); yield return wait; yield return wait; Assert.AreEqual(1,a.Stable.stalls); Assert.AreEqual(1,Home(a)); Assert.AreEqual(2,a.Stable.horses.Count(h=>h.stored)); Assert.AreSame(kept,host.HorseOf(a)); CollectionAssert.AreEquivalent(ids,a.Stable.horses.Select(h=>h.id));

        // A mansion: five and never six. One on the stand, one seized, one wounded still take their places.
        said=Buy(vb,Grade.Mansion); Assert.True(said.ok,said.text); yield return wait; Assert.AreEqual(5,b.Stable.stalls); host.Subscribe(hb,30,"test"); yield return wait; Assert.AreEqual(5,b.Stable.stalls); ToKeeper(b,at);
        for(int i=0;i<5;i++) Assert.True(Do(b,HorseAct.Buy,at,i%2,out _)); Assert.False(Do(b,HorseAct.Buy,at,0,out _)); Assert.True(Do(b,HorseAct.Offer,at,4*100000+50,out _)); Assert.False(Do(b,HorseAct.Buy,at,0,out _)); Assert.AreEqual(5,host.OwnedHorses(b));
        // Two press at the same moment: the second asks a world where there is no place any more. Anna has no place at all.
        int id=host.Lots[^1].id; ToKeeper(a,at); had=va.Bag[Item.Coin]; Assert.False(Do(a,HorseAct.Take,at,id,out _)); Assert.AreEqual(had,va.Bag[Item.Coin]); Assert.True(Do(b,HorseAct.Take,at,id,out _)); Assert.AreEqual(5,host.OwnedHorses(b)); yield return wait; Assert.AreEqual(5,vb.Bag[Item.Horse]);
        // A horse is not a thing for the chest, and nobody trades one into a full stable.
        Assert.False(va.Bag[Item.Horse]==0); int sum=va.Bag[Item.Horse]+vb.Bag[Item.Horse]; yield return wait; Assert.AreEqual(sum,va.Bag[Item.Horse]+vb.Bag[Item.Horse]);
        // Everything of it is in the file.
        var back=JsonUtility.FromJson<StableData>(JsonUtility.ToJson(a.Stable)).Sound(host.Horses); CollectionAssert.AreEqual(a.Stable.horses.Select(h=>(h.id,h.stored,h.name)),back.horses.Select(h=>(h.id,h.stored,h.name)));
    }
    [UnityTest] public IEnumerator BoughtStallsArePaidBackOnce()
    {
        yield return new WaitForSeconds(2); var f=host.Hero; f.Stable.settled=false; f.Stable.stalls=3; int had=host.Bag[Item.Coin]; yield return new WaitForSeconds(1.5f); Assert.AreEqual(had+1200,host.Bag[Item.Coin]); Assert.AreEqual(1,f.Stable.stalls); yield return new WaitForSeconds(1.5f); Assert.AreEqual(had+1200,host.Bag[Item.Coin]);
    }
    [UnityTest] public IEnumerator EveryYardHasItsStable()
    {
        yield return new WaitForSeconds(1); var all=StableYard.All; Debug.Log("STABLE59 in the world "+all.Count); Assert.Greater(all.Count,285); Assert.AreEqual(all.Count,all.Select(s=>s.lot).Distinct().Count());
        foreach(var s in all) { var a=Book.All.First(x=>x.lot==s.lot && x.deed==Deed56.Yard); Assert.AreEqual(host.Horses.StallsAt(a.grade,true),s.places,a.id); Assert.AreEqual(s.places,s.bays.Length); Assert.AreEqual(a.grade==Grade.TownHouse,s.shut!=null,a.id); Assert.True(host.land.At(a.lot).Holds(s.transform.position),a.id); }
    }
    // The town house as he sees it: two open places and the third locked, then the same with the subscription. Needs a screen: -executeMethod runs it with graphics.
    [UnityTest,Explicit,Timeout(400000)] public IEnumerator Pictures()
    {
        yield return new WaitForSeconds(2); var f=host.Hero; var h=Book.ByKey(HamletServer.Owner); host.Bag.Add(Item.Coin,40000); int n=0; System.IO.Directory.CreateDirectory("../Look59");
        foreach(var (g,side) in new[]{(Grade.Cottage,Side.Host),(Grade.TownHouse,Side.Crown),(Grade.Mansion,Side.Tsar),(Grade.Farmstead,Side.Khan),(Grade.Cottage,Side.Free)})
        {
            var s=StableYard.All.First(x=>Book.All.Any(a=>a.lot==x.lot && a.deed==Deed56.Yard && a.grade==g && a.side==side && !host.Taken(a.lot))); var a=Book.All.First(x=>x.lot==s.lot && x.deed==Deed56.Yard);
            if(Book.YardOf(h) is {} t) { host.Calm56(HamletServer.Owner); host.ServeEstate(f,EstateAct.MoveOut,t.id,t.version,0,"",nonce++); }
            Stand(f,host.land.Rest(new Vector3(a.gate.x,0,a.gate.y))); host.Calm56(HamletServer.Owner); var said=host.ServeEstate(f,EstateAct.Buy,a.id,Book.Price(a),0,"",nonce++); Assert.True(said.ok,said.text); yield return new WaitForSeconds(1.5f);
            while(f.Stable.horses.Length<f.Stable.stalls) { int i=f.Stable.horses.Length; string line=new[]{"Village","Sich","Gentry","Khan","Town"}[i%5]; System.Array.Resize(ref f.Stable.horses,i+1); f.Stable.horses[i]=new HorseData{line=line,name="К"+i,brand=1,bought=host.FolkDays,paid=host.FolkDays}; host.Bag.Add(Item.Horse,1); }
            foreach(bool plus in g==Grade.TownHouse?new[]{false,true}:new[]{false})
            {
                host.Subscribe(h,plus?30:0,"test"); Stand(f,s.transform.TransformPoint(new Vector3(-1,0,-7))); yield return new WaitForSeconds(3); var home=host.HomeLot; var chest=host.Buildings.First(b=>b.Lot==home && b.Rule.gift); Debug.Log($"LOOK59 chest in {(House.Around(chest.transform.position)?"house":"yard")}, beds outside {host.Buildings.Count(b=>b.Lot==home && b.Rule.id=="Bed" && !House.Around(b.transform.position))}"); Debug.Log($"LOOK59 {a.id} {g} standing {s.Standing}");
                var c=new GameObject("eye").AddComponent<Camera>(); c.CopyFrom(Camera.main); foreach(float far in new[]{7.5f,6,4.5f}) foreach(float x in new[]{-s.places*.9f,s.places*.9f,0}) { c.transform.position=s.transform.TransformPoint(new Vector3(x,2.3f,-far)); if(!Physics.Linecast(c.transform.position,s.transform.TransformPoint(new Vector3(0,1.3f,-2)),Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && !Physics.CheckSphere(c.transform.position,1.2f)) goto seen; } seen: c.transform.LookAt(s.transform.TransformPoint(new Vector3(0,1.1f,0))); c.fieldOfView=50;
                var rt=new RenderTexture(1280,720,24); c.targetTexture=rt; c.Render(); RenderTexture.active=rt; var p=new Texture2D(1280,720); p.ReadPixels(new Rect(0,0,1280,720),0,0); p.Apply(); System.IO.File.WriteAllBytes($"../Look59/{n++}_{g}{(plus?"_plus":"")}.png",p.EncodeToPNG()); RenderTexture.active=null; Object.Destroy(c.gameObject);
            }
        }
    }
}
#endif
