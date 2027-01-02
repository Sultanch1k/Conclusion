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

// Block 34: a shop, a tavern and a school of one's own. People of the settlements come by themselves and pay what they find fair.
public class VenuePlayTests : WirePlay
{
    const string Owner=HamletServer.Owner;
    FarmConfig Farm=>host.farm;
    Buildable Rule(string id)=>Farm.build.list.First(b=>b.id==id);
    float Clock=>(float)((host.Seconds/3600+8)%24);
    void Stand(Vector3 at)
    {
        host.player.enabled=false;
        host.player.transform.position=host.land.Rest(at)+Vector3.up*.05f;
        host.player.enabled=true;
        Physics.SyncTransforms();
    }
    void Give(IEnumerable<Price> cost) { foreach(var p in cost) host.Store.Add(p.item,p.n); }
    void Until(Func<bool> done,string what) { for(int i=0;i<900 && !done();i++) host.Advance(600); Assert.True(done(),what); }
    void Hour(float h) { for(int i=0;i<600 && Mathf.Abs(Mathf.DeltaAngle(Clock*15,h*15))>1.3f;i++) host.Advance(240); }
    IEnumerator Raise(string id,Action<Venue> done)
    {
        Give(Rule(id).Cost);
        float back=Rule(id).size.z*.5f+1.6f;
        var why=new Dictionary<string,int>();
        var home=host.land.lots[host.HomeLot];
        for(int turn=0;turn<360;turn+=90) for(int x=-16;x<=16;x+=1) for(int z=-14;z<=14;z+=1)
        {
            var at=new Vector3(home.at.x+x,0,home.at.y+z);
            Stand(at+Quaternion.Euler(0,turn,0)*Vector3.back*back);
            if(host.CheckPlace(Rule(id),at,turn) is {} no) { why[no]=why.TryGetValue(no,out int c)?c+1:1; continue; }
            Assert.IsNull(host.Build(Owner,id,at,turn),id);
            var b=host.Buildings.Last();
            Fill(b);
            Until(()=>b.Ready,id);
            yield return null;
            host.Advance(60);
            yield return new WaitForSecondsRealtime(.3f);
            Assert.IsNotNull(host.VenueAt(b),id);
            done(host.VenueAt(b));
            yield break;
        }
        Assert.Fail("No room for "+id+": "+string.Join(", ",why.Select(w=>w.Key+" "+w.Value)));
    }
    // On a lot of his own with a house and a field, as a new player begins.
    IEnumerator Settle()
    {
        Link.Close();
        yield return Until(()=>!Link.Current && !GameObject.Find("Link"),5);
        HamletServer.Chosen=new Beginning{side=host.land.lots[0].side,lot=0};
        yield return Load();
        Assert.AreEqual(0,host.HomeLot);
        OpenEverything();
    }
    // The hero himself behind the counter for one day of work.
    IEnumerator Serve(Venue v)
    {
        Hour(host.Opens(v.Kind)+.15f);
        yield return null;
        Stand(v.At.Premises.keeper.transform.position);
        for(int i=0;i<200 && host.OpenNow(v.Kind);i++) { host.Advance(300); if(i%20==0) { Rested(); yield return null; Stand(v.At.Premises.keeper.transform.position); } }
    }
    void Rested() { host.Bag.Add(Item.Food,2); }
    void AtDesk(Venue v) { Stand(v.At.Premises.desk.position); }

    [UnityTest] public IEnumerator EveryPlaceCanBeReachedOnEveryStep()
    {
        yield return Settle();
        foreach(var id in new[]{"Shop","Tavern","School"})
        {
            Venue v=null;
            yield return Raise(id,x=>v=x);
            for(int level=0;level<3;level++)
            {
                if(level>0)
                {
                    Give(v.At.Next.cost);
                    AtDesk(v);
                    Assert.IsNull(host.Improve(Owner,v.At),id+level);
                    Fill(v.At);
                    Until(()=>v.At.Level==level,id+level);
                    yield return new WaitForSecondsRealtime(.4f);
                }
                var p=v.At.Premises;
                Assert.True(p,id+level);
                int seats=v.Kind==SiteKind.Tavern?Farm.venues.seats[level]:v.Kind==SiteKind.School?Farm.venues.pupils[level]:3;
                Assert.GreaterOrEqual(v.Kind==SiteKind.School?p.pupils.Length:p.guests.Length,seats,id+level);
                if(v.Kind==SiteKind.Shop) Assert.AreEqual(Farm.venues.shelves[level],p.wares.Length);
                var bad=new List<string>();
                var from=v.At.transform.position-v.At.transform.forward*(v.At.Rule.size.z*.5f+1.2f);
                Assert.True(NavMesh.SamplePosition(from,out var start,1.5f,NavMesh.AllAreas));
                foreach(var t in p.guests.Append(p.keeper).Select(s=>s.transform).Append(p.desk))
                {
                    var path=new NavMeshPath();
                    if(!NavMesh.SamplePosition(t.position,out var to,.6f,NavMesh.AllAreas)) bad.Add(t.name+" has no ground");
                    else if(!NavMesh.CalculatePath(start.position,to.position,NavMesh.AllAreas,path) || path.status!=NavMeshPathStatus.PathComplete) bad.Add(t.name+" has no way");
                }
                // The hero walks in the same places.
                foreach(var t in p.guests.Append(p.keeper).Select(s=>s.transform).Append(p.desk))
                    if(Physics.CheckCapsule(t.position+Vector3.up*.45f,t.position+Vector3.up*1.5f,.28f,~0,QueryTriggerInteraction.Ignore) &&
                       Physics.OverlapCapsule(t.position+Vector3.up*.45f,t.position+Vector3.up*1.5f,.28f,~0,QueryTriggerInteraction.Ignore).Any(c=>c.name=="Block")) bad.Add(t.name+" stands in a block");
                Assert.IsEmpty(bad,id+" step "+(level+1)+": "+string.Join(", ",bad));
            }
            Assert.IsNull(v.At.Next);
            Assert.IsNull(host.Demolish(Owner,v.At),id);
            yield return null;
            host.Advance(60);
            Assert.IsFalse(host.Venues.Contains(v),"Nothing is left of it");
        }
    }

    [UnityTest] public IEnumerator PeopleBuyWhatLiesOnTheShelves()
    {
        yield return Settle();
        Venue v=null;
        yield return Raise("Shop",x=>v=x);
        Assert.IsEmpty(v.Data.shelves);
        foreach(var i in new[]{Item.Food,Item.Nails,Item.Candle,Item.Board}) host.Store.Add(i,60);
        AtDesk(v);
        Assert.IsNotNull(host.Counter(Owner,v,Ledger.Put,Item.Coin,0,1),"Money is not a ware");
        foreach(var i in new[]{Item.Food,Item.Nails,Item.Candle,Item.Board}) Assert.IsNull(host.Counter(Owner,v,Ledger.Put,i,10,host.Expected(v,i)),i.ToString());
        Assert.IsNotNull(host.Counter(Owner,v,Ledger.Put,Item.Wood,0,3),"Four shelves are full");
        int before=new[]{Item.Food,Item.Nails,Item.Candle,Item.Board}.Sum(i=>host.Store[i]), days=0;
        while(v.Data.till==0 && days++<3) yield return Serve(v);
        Assert.Greater(v.Data.till,0,"Nobody has bought anything");
        var sold=v.Data.book.Where(b=>b.How==Outcome.Sold).ToArray();
        Assert.IsNotEmpty(sold);
        Assert.AreEqual(v.Data.till,sold.Sum(b=>b.coins),"The book and the box agree");
        Assert.AreEqual(sold.Sum(b=>b.n),before-new[]{Item.Food,Item.Nails,Item.Candle,Item.Board}.Sum(i=>host.Store[i]));
        Assert.True(sold.All(b=>host.NeighbourNamed(b.who)),"Only people who live here");
        foreach(var s in v.Data.shelves) Assert.GreaterOrEqual(host.Store[s.What],10,"What is kept for home stays");
        Debug.Log($"VENUE shop day {days}: {v.Data.till} coins, {v.Data.guests} guests, {v.Data.missed} left with nothing, fame {v.Data.fame:0.0}");
        AtDesk(v);
        int coins=host.Bag[Item.Coin], till=v.Data.till;
        Assert.IsNull(host.Counter(Owner,v,Ledger.Take));
        Assert.AreEqual(coins+till,host.Bag[Item.Coin]); Assert.AreEqual(0,v.Data.till);
        // Ten times the price: they look and go away.
        foreach(var s in v.Data.shelves.ToArray()) Assert.IsNull(host.Counter(Owner,v,Ledger.Put,s.What,0,s.price*10));
        yield return Serve(v);
        yield return Serve(v);
        Assert.AreEqual(0,v.Data.till);
        Assert.True(v.Data.book.Any(b=>b.How is Outcome.Dear or Outcome.Missing));
        // A locked door costs fame.
        float fame=v.Data.fame;
        Stand(new Vector3(-190,0,-190));
        for(int d=0;d<3;d++) for(int k=0;k<24;k++) host.Advance(3600);
        Assert.Less(v.Data.fame,fame+.01f); Assert.IsFalse(v.Kept);
    }

    [UnityTest] public IEnumerator TheTavernFeedsAndTheSchoolTeaches()
    {
        yield return Settle();
        Venue t=null, s=null;
        yield return Raise("Tavern",x=>t=x);
        host.Store.Add(Item.Beer,80); host.Store.Add(Item.Mead,30); host.Store.Add(Item.Food,60);
        int days=0;
        while(t.Data.till==0 && days++<3) yield return Serve(t);
        Assert.Greater(t.Data.till,0,$"Nobody drinks here: {t.Data.visits.Length} on the way, {t.Data.missed} missed, "+string.Join(", ",t.Data.book.Select(b=>b.who+" "+b.How+" "+b.What)));
        Assert.True(t.Data.book.Any(b=>b.How==Outcome.Sold && b.What is Item.Beer or Item.Mead or Item.Food));
        Debug.Log($"VENUE tavern day {days}: {t.Data.till} coins, {t.Data.guests} guests, fame {t.Data.fame:0.0}");

        yield return Raise("School",x=>s=x);
        yield return Raise("Shop",_=>{});
        host.Store.Add(Item.Candle,20);
        AtDesk(s);
        Assert.IsNull(host.Counter(Owner,s,Ledger.Poor,n:1));
        int candles=host.Store[Item.Candle];
        for(int d=0;d<6;d++) yield return Serve(s);
        Assert.Greater(s.Data.pupils,0,"Nobody learns here"); Assert.Greater(s.Data.till,0);
        Assert.Less(host.Store[Item.Candle],candles,"Lessons are lit"); Assert.Greater(s.Data.fame,10);
        Debug.Log($"VENUE school six days: {s.Data.till} coins, {s.Data.pupils} pupils, {s.Data.graduates} graduates, fame {s.Data.fame:0.0}");
        Hour(9);
        Stand(s.At.Premises.keeper.transform.position);
        host.Advance(30);
        yield return new WaitForSecondsRealtime(1);
        Assert.AreEqual(s.Data.pupils,s.At.Premises.pupils.Count(p=>p.activeSelf),"As many children on the benches as there are pupils");

        // The same after the game is opened again.
        string all=JsonUtility.ToJson(s.Data)+JsonUtility.ToJson(t.Data);
        var data=host.Capture();
        Assert.IsNull(data.Problem());
        Link.Close();
        yield return Until(()=>!Link.Current && !GameObject.Find("Link"),5);
        var folder=Path.Combine(Application.temporaryCachePath,"venue-"+Guid.NewGuid().ToString("N"));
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
        Assert.AreEqual(3,host.Venues.Count,"A house, a field, a shop, a tavern and a school stand on one lot");
        Assert.AreEqual(all.Length,(JsonUtility.ToJson(host.Venues.First(v=>v.Kind==SiteKind.School).Data)+JsonUtility.ToJson(host.Venues.First(v=>v.Kind==SiteKind.Tavern).Data)).Length);
    }

    [UnityTest] public IEnumerator ARelativeKeepsTheShopAndBuyersWalkIn()
    {
        yield return Settle();
        Venue v=null;
        yield return Raise("Shop",x=>v=x);
        foreach(var i in new[]{Item.Food,Item.Nails,Item.Candle}) { host.Store.Add(i,60); AtDesk(v); Assert.IsNull(host.Counter(Owner,v,Ledger.Put,i,0,host.Expected(v,i))); }
        Hour(9);
        var r=host.family.First(f=>f.Lot==host.HomeLot);
        Assert.True(host.Command(Owner,r,"Shop"));
        Time.timeScale=3;
        yield return Until(()=>r.Keeps && v.Data.keeper==r.Name,60);
        Assert.AreEqual(r.Name,v.Data.keeper,"He has not come to the counter");
        yield return new WaitForSecondsRealtime(.4f);
        Assert.Less(Vector3.Distance(r.transform.position,v.At.Premises.keeper.transform.position),1.2f);
        // Somebody of the settlement comes on his own feet and stands before the counter.
        Neighbour guest=null;
        yield return Until(()=>(guest=host.folk.FirstOrDefault(n=>n && n.At && v.At.Premises.guests.Contains(n.At))) || Clock>17.5f,240);
        Assert.IsNotNull(guest,"No buyer has come by "+Clock+", visits "+v.Data.visits.Length);
        Debug.Log($"VENUE {guest.called} came at {Clock:0.0}");
        Time.timeScale=1;
        // The door is open in the morning too: he goes to bed after the evening's work, tired as he is.
        Hour(21);
        Assert.Less(r.State.Energy,Farm.venues.weary,"A day of work tires");
        yield return Until(()=>r.State.ActivityMode==NPCActivityMode.Sleeping,40);
        Assert.AreEqual(NPCActivityMode.Sleeping,r.State.ActivityMode,"He does not go to bed at "+Clock);
        Hour(12);
        yield return Until(()=>r.Keeps,40);
        Assert.IsNotNull(r.Keeps,"Still away at noon, energy "+r.State.Energy);
        Hour(18.4f);
        yield return Until(()=>!r.Keeps,20);
        Assert.IsNull(r.Keeps,"The shop is closed, he goes about his work"); Assert.IsFalse(v.Kept);
    }

    [UnityTest] public IEnumerator AnotherPlayerBuysAndSeesNoMoneyOfOthers()
    {
        yield return Settle();
        foreach(var s in host.States) s.tax=0;
        Venue v=null;
        yield return Raise("Shop",x=>v=x);
        host.Store.Add(Item.Food,30);
        AtDesk(v);
        Assert.IsNull(host.Counter(Owner,v,Ledger.Put,Item.Food,0,4));
        Hour(10);
        Stand(v.At.Premises.keeper.transform.position);
        host.Advance(5);
        Assert.True(v.Kept);
        var g=Guest("Hanna");
        yield return Until(()=>g.IsConnectedClient && host.Visitors.Count==1,8);
        var who=host.Visitors.Single();
        Put(who,v.At.Premises.desk.position);
        who.Fighter.Bag.Add(Item.Coin,50);
        int food=who.Fighter.Bag[Item.Food], coins=who.Fighter.Bag[Item.Coin], ours=host.Store[Item.Food], till=v.Data.till;
        void Ask(Ledger act,Item item,int n,int price) => Tell(g,w=>{ w.Write((byte)30); w.Write((byte)act); w.Write(v.At.name); w.Write((byte)item); w.Write(n); w.Write(price); },"ask");
        Ask(Ledger.Take,Item.Count,0,0); Ask(Ledger.Put,Item.Food,0,1); Ask(Ledger.Buy,Item.Food,3,1); Ask(Ledger.Buy,Item.Food,99,4); Ask(Ledger.Buy,Item.Food,-3,4);
        yield return new WaitForSecondsRealtime(1);
        Assert.AreEqual(coins,who.Fighter.Bag[Item.Coin]); Assert.AreEqual(4,v.Of(Item.Food).price); Assert.AreEqual(ours,host.Store[Item.Food]);
        Ask(Ledger.Buy,Item.Food,3,4);
        yield return Until(()=>who.Fighter.Bag[Item.Food]==food+3,5);
        Assert.AreEqual(food+3,who.Fighter.Bag[Item.Food]); Assert.AreEqual(coins-12,who.Fighter.Bag[Item.Coin]); Assert.AreEqual(till+12,v.Data.till); Assert.AreEqual(ours-3,host.Store[Item.Food]);
    }
}
