#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

// The table where taxes are paid.
public class Desk56Tests : Wire48Base
{
    long nonce=5000;
    [OneTimeSetUp] public void Before() { HamletServer.Market56Wanted=true; }
    [OneTimeTearDown] public void After() { HamletServer.Market56Wanted=null; }
    [UnityTest,Explicit] public IEnumerator Scout()
    {
        yield return new WaitForSeconds(2); var hits=new Collider[32];
        foreach(var a in host.Registry.All.Where(x=>x.deed==Deed56.Inn))
        {
            var gate=new Vector3(a.gate.x,0,a.gate.y); var mid=new Vector3(a.at.x,0,a.at.y); var way=(gate-mid).normalized; var side=Vector3.Cross(Vector3.up,way); string best=null; float least=1e9f;
            for(float x=-13;x<=13;x+=.5f) for(float z=-1;z<=11;z+=.5f) foreach(int q in new[]{0,90,-90})
            {
                var at=host.land.Rest(gate+side*x+way*z); float turn=Mathf.Atan2(way.x,way.z)*Mathf.Rad2Deg+q; var r=Quaternion.Euler(0,turn,0); float slope=0;
                foreach(var c in new[]{new Vector3(1.2f,0,.5f),new Vector3(-1.2f,0,.5f),new Vector3(1.2f,0,-1.3f),new Vector3(-1.2f,0,-1.3f),new Vector3(0,0,1.5f)}) slope=Mathf.Max(slope,Mathf.Abs(host.land.Rest(at+r*c).y-at.y));
                if(slope>.16f || Mathf.Abs(x)<2.2f) continue;
                int n=Physics.OverlapBoxNonAlloc(at+r*new Vector3(0,1.35f,.1f),new Vector3(1.75f,1.05f,1.75f),hits,r,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore); if(Enumerable.Range(0,n).Any(i=>!(hits[i] is CharacterController) && !(hits[i] is TerrainCollider))) continue;
                // What is drawn without a collider counts too.
                var box=new Bounds(at+r*new Vector3(0,1.35f,-.3f),new Vector3(3.6f,2,2.9f)); if(Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Any(m=>m.bounds.size.x<30 && m.bounds.size.z<30 && m.bounds.Intersects(box))) continue;
                var front=at+r*new Vector3(0,0,1.3f); if(!NavMesh.SamplePosition(front,out var f,.5f,NavMesh.AllAreas) || !NavMesh.SamplePosition(host.land.Rest(gate+way*1.5f),out var g,2,NavMesh.AllAreas)) continue;
                var path=new NavMeshPath(); if(!NavMesh.CalculatePath(g.position,f.position,NavMesh.AllAreas,path) || path.status!=NavMeshPathStatus.PathComplete) continue;
                float cost=Mathf.Abs(Mathf.Abs(x)-5)+Mathf.Abs(z-2.5f)+slope*8+(q==0?0:1.5f); if(cost<least) { least=cost; best=string.Format(System.Globalization.CultureInfo.InvariantCulture,"[\"{0}\"]=new({1:0.0}f,{2:0.0}f,{3:0}f),",a.id,at.x,at.z,turn); }
            }
            Debug.Log("DESK56 "+(best ?? a.id+" NONE")); yield return null;
        }
    }
    Said Ask(Visitor v,EstateAct a,string id="",int x=0,int y=0) { host.Calm56(v.Key); return host.ServeEstate(v.Fighter,a,id,x,y,"",nonce++); }
    void Days(double n) { var b=host.Registry; for(int i=0;i<n*48;i++) b.Tick(b.D.day/48); }
    [UnityTest] public IEnumerator EverythingIsPaidAtOneTable()
    {
        Assert.AreEqual(10,host.Desks56.Count); Assert.AreEqual(5,host.Desks56.GroupBy(d=>d.inn.side).Count(g=>g.Count()==2));
        yield return new WaitForSeconds(1); foreach(var d in host.Desks56) Assert.True(NavMesh.SamplePosition(host.BeforeDesk(d),out _,1,NavMesh.AllAreas),d.inn.id);
        var g=Guest("anna",side:Side.Host); yield return Until(()=>host.Visitors.Exists(v=>v.Name=="anna"),15); var a=host.Visitors.Find(v=>v.Name=="anna"); var book=host.Registry; var h=book.ByKey(a.Key); a.Bag.Add(Item.Coin,9000);
        var yard=book.All.First(x=>x.deed==Deed56.Yard && x.side==Side.Host && !host.Taken(x.lot) && ((IEstateWorld)host).House(x)); Put(a,host.land.Rest(new Vector3(yard.gate.x,0,yard.gate.y))); Assert.True(Ask(a,EstateAct.Buy,yard.id,book.Price(yard)).ok);
        Days(7.1); int owed=book.BillsOf(h).Sum(b=>b.left); Assert.AreEqual(book.Due(yard),owed,4); Assert.AreEqual(book.Cap(yard),200*book.Due(yard)/168,1); int had=a.Bag[Item.Coin];
        var far=Ask(a,EstateAct.Pay,"",owed); Assert.False(far.ok); Assert.AreEqual(had,a.Bag[Item.Coin]); StringAssert.Contains("касі",far.text);
        // Any table will do, also in another country.
        var desk=host.Desks56.First(d=>d.inn.side==Side.Crown); Put(a,host.BeforeDesk(desk)); var said=Ask(a,EstateAct.Pay,"",owed); Assert.True(said.ok,said.text); Assert.AreEqual(had-owed,a.Bag[Item.Coin]); Assert.AreEqual(0,book.BillsOf(h).Length); Assert.False(Ask(a,EstateAct.Pay,"",owed).ok,"once");
        // Nobody pays for the absent: every hour adds its coin, and at the limit the yard is anybody's.
        Assert.False(Ask(a,EstateAct.Auto,"",1).ok); Days(7.1); Assert.AreEqual(owed,book.BillsOf(h).Sum(b=>b.left),4); Assert.NotNull(book.YardOf(h)); Days(1.4); Assert.Null(book.YardOf(h)); Assert.AreEqual("free",book.StateOf(yard));
    }

    // From empty hands to a horse of one's own, as every newcomer goes.
    [UnityTest] public IEnumerator TheHorseIsEarned()
    {
        yield return new WaitForSeconds(2); var f=host.Hero; var s=f.Stable; Assert.AreEqual(0,host.Bag[Item.Horse]); Assert.AreEqual(0,s.horses.Length); Assert.AreEqual(10,host.Posts56.Count);
        void Stand(Vector3 at) { var c=f.Body; c.enabled=false; c.transform.position=at+Vector3.up*.05f; c.enabled=true; Physics.SyncTransforms(); }
        bool Do(HorseAct a,int at=-1,int n=0) { bool ok=host.Stabling(HamletServer.Owner,a,at,n); Debug.Log($"NAG56 {a} {ok}: {host.Notice}"); return ok; }
        Assert.False(Do(HorseAct.Nag),"not in the room"); var post=host.Posts56[0]; var front=post.transform.position+post.transform.forward*1.6f; Assert.True(NavMesh.SamplePosition(front,out _,1,NavMesh.AllAreas)); Stand(front);
        Assert.AreSame(post.transform,host.Nearby()); Assert.True(Do(HorseAct.Nag)); Assert.AreEqual(1,host.Bag[Item.Horse]); Assert.True(s.horses[0].lent); Assert.False(Do(HorseAct.Nag),"one is enough"); Assert.True(host.Equip(HamletServer.Owner,Item.Horse)); Assert.True(f.Rides);
        var p=host.NearestStation(f.Place); int at=System.Array.IndexOf(host.Firms.places,p); var to=host.NeighbourNamed(p.keeper).transform; Debug.Log($"NAG56 inn to station {Vector3.Distance(front,to.position):0} m");
        foreach(var a in new[]{HorseAct.Sell,HorseAct.Free,HorseAct.Register}) { Stand(to.position+to.forward*1.5f); Assert.False(Do(a,at,0)); } Assert.False(Do(HorseAct.Offer,at,50)); Assert.False(Do(HorseAct.Race,at));
        // The first letter opens the way to a horse of one's own. Nobody gives it for nothing: 150 and the brand and the tax.
        int price=host.Horses.lines[0].price; Assert.AreEqual(150,price); Assert.False(host.OwnGoal); Assert.True(Do(HorseAct.Letter,at,0)); s.letter=0; s.runs++; Assert.AreEqual(price,host.PriceFor(f,host.Horses.lines[0],host.MySide)); host.Bag.Take(Item.Coin,host.Bag[Item.Coin]); host.Bag.Add(Item.Coin,price-1); Stand(to.position+to.forward*1.5f); Assert.False(Do(HorseAct.Buy,at,0)); Assert.AreEqual(price-1,host.Bag[Item.Coin]); Assert.True(s.horses[0].lent);
        yield return new WaitForSeconds(1.5f); Assert.True(host.OwnGoal); Assert.AreEqual(0,s.own); Assert.Null(host.OwnSpot()); host.Bag.Add(Item.Coin,host.OwnNeed(host.MySide)-price+1); yield return new WaitForSeconds(1.5f); Assert.AreEqual(1,s.own); Assert.NotNull(host.OwnSpot()); int had=host.Bag[Item.Coin];
        Stand(to.position+to.forward*1.5f); Assert.True(Do(HorseAct.Buy,at,0)); Assert.AreEqual(had-price,host.Bag[Item.Coin]); Assert.AreEqual(1,host.Bag[Item.Horse]); Assert.AreEqual(1,s.horses.Length); Assert.False(s.horses[0].lent); Assert.Less(host.DealerGives(s.horses[0]),price/2,"never sold for more than paid");
        Assert.AreEqual(0,host.HorseOwed(s.horses[0])); Assert.True(Do(HorseAct.Register,at,0)); int tax=host.HorseOwed(s.horses[0]); Assert.AreEqual(host.Horses.week[1],tax); had=host.Bag[Item.Coin];
        host.Calm56(HamletServer.Owner); Assert.False(host.Realtor(EstateAct.Pay,"",tax),"far from the desk"); Stand(host.BeforeDesk(host.Desks56[3])); host.Calm56(HamletServer.Owner); Assert.True(host.Realtor(EstateAct.Pay,"",tax),host.Notice); Assert.AreEqual(had-tax,host.Bag[Item.Coin]); Assert.AreEqual(0,host.HorseOwed(s.horses[0]));
        // A week, seven days of waiting, and the horse is taken. The inn has another one, now for money.
        Days(7.1); Assert.AreEqual(tax,host.HorseOwed(s.horses[0])); host.HorseDay(f); Assert.True(s.horses[0].Here); Days(7); host.HorseDay(f); Assert.False(s.horses[0].Here); Assert.AreEqual(0,host.Bag[Item.Horse]); yield return null;
        host.Bag.Add(Item.Coin,90); had=host.Bag[Item.Coin]; Stand(front); Assert.True(Do(HorseAct.Nag)); Assert.AreEqual(had-host.Horses.nag,host.Bag[Item.Coin]); Stand(to.position+to.forward*1.5f); int own=System.Array.FindIndex(s.horses,h=>!h.lent); Assert.True(Do(HorseAct.Redeem,at,own)); Assert.AreEqual(1,s.horses.Length); Assert.AreEqual(1,host.Bag[Item.Horse]);
    }
    // A ruler receives people at night too, and robbers leave alone whoever has not yet been taught to fight.
    [UnityTest,Timeout(300000)] public IEnumerator ANewcomerIsSpared()
    {
        yield return new WaitForSeconds(1); double night=(23-8)*3600; int rulers=0;
        foreach(Side s in new[]{Side.Host,Side.Crown,Side.Free,Side.Tsar,Side.Khan}) { var n=host.folk.FirstOrDefault(x=>x && x.home==HamletServer.Ruler(s)); Assert.NotNull(n,s+" has a ruler"); var at=n.Ordinary(night,out _); Assert.True(at && at.act!=Doing.Sleep,$"{n.called} sleeps at night, audience {n.audience48}"); rulers++; }
        Assert.AreEqual(5,rulers); var f=host.Hero; var t=f.Stable.tale; t.begun=true; t.off=false; t.step=3; f.rash=-100; f.graceUntil=0;
        yield return new WaitForSeconds(2); Assert.True(f.Spared,"a newcomer is spared"); f.graceUntil=-1; yield return new WaitForSeconds(2); Assert.False(f.Spared,"whoever strikes is on his own");
        f.rash=-100; t.step=System.Array.FindIndex(HamletServer.taleNew,x=>x.key=="hunt"); f.graceUntil=0; yield return new WaitForSeconds(2); Assert.False(f.Spared,"the lesson of the sabre has begun");
    }
}
#endif
