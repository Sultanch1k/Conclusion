using System.Collections;
using System.Linq;
using UnityEngine;

namespace Conclusion.World
{
    // The same players in a world with the land book: a room first, then work, then a home of their own when there is money for it.
    sealed partial class Career50
    {
        bool crossed; float nextDeal=60; int deals;
        bool Landless=>host.Market56 && (host.Realty==null || !host.Realty.yard && !host.Realty.old);
        // A room has no way to it on the map: to its door, through it, and then straight on.
        IEnumerator Doors56(Vector3 to,float stop)
        {
            crossed=false; int here=Lands.RoomAt(Here), want=Lands.RoomAt(to);
            if(here<0 && want<0) yield break;
            if(here>=0 && here!=want)
            {
                yield return Straight(Lands.CellOf(here)+new Vector3(0,0,-2.2f),.5f);
                host.Realtor(EstateAct.Exit); yield return Heed(2);
                if(Lands.RoomAt(Here)>=0) { First("noexit","cannot leave the room: "+host.Notice); crossed=true; ok=false; yield break; }
            }
            if(want<0) yield break;
            if(here!=want)
            {
                var room=host.Realty?.rooms.FirstOrDefault(r=>r.lot==want); var door=room==null?null:host.Doors56.FirstOrDefault(d=>d && !d.Out && d.home.id==room.door);
                if(!door) { First("nodoor","no door to room "+want); crossed=true; ok=false; yield break; }
                yield return Go(door.transform.position,1.3f); if(!ok) { crossed=true; yield break; }
                // The server may still see him a step behind: a person would press the key again.
                for(int k=0;k<4 && Lands.RoomAt(Here)!=want;k++) { if(k>0) yield return Straight(door.transform.position,.9f); host.Realtor(EstateAct.Enter,room.door,want); yield return Heed(2); }
                if(Lands.RoomAt(Here)!=want) { First("noenter","cannot enter: "+host.Notice); crossed=true; ok=false; yield break; }
                First("room","is in the room "+want);
            }
            yield return Straight(to,stop); crossed=true; ok=Flat(Here,to)<=stop+.7f;
        }
        IEnumerator Straight(Vector3 to,float stop)
        {
            for(float end=Time.time+7;Flat(Here,to)>stop && Time.time<end && !host.Helpless;) { var d=to-Here; d.y=0; if(Time.time>end-4 && Time.time<end-3) d=Quaternion.Euler(0,70,0)*d; host.MoveIntent(Me,d.normalized,false); yield return null; }
            host.MoveIntent(Me,Vector3.zero,false);
        }
        IEnumerator CommonField()
        {
            doing="common field";
            for(int k=0;k<2;k++)
            {
                var f=host.sites.Where(s=>s && s.Plot!=null && HamletServer.IsShared(s.Lot) && s.Plot.Stage!=Phase.Growing && !host.Busy56(s)).OrderBy(s=>Flat(s.access.position,Here)).FirstOrDefault();
                if(!f) { First("nostrip","no free strip on the common field"); yield break; }
                if(f.Plot.Stage==Phase.Empty && host.Sowable(host.Bag).FirstOrDefault()==null) { if(host.Store[Item.Seeds]>0) yield return Fetch(Item.Seeds,20); else { yield return ToMarket(); if(ok) yield return Buy(Item.Seeds,10); } }
                yield return Go(f.access.position,1.2f); if(!ok) yield break; if(host.Nearby()!=f.transform) yield return Face(f.transform); yield return Wait(1);
                string word; if(f.Plot.Stage==Phase.Empty) { var c=host.Sowable(host.Bag).FirstOrDefault(); if(c==null) { First("noseed","nothing to sow"); yield break; } word=host.Sow(Me,f,c.item); } else { word=Touch(f.transform); reaped++; }
                yield return Heed(); First("strip"+f.Plot.Stage,"works on the common field: "+(word ?? host.Notice)); for(float end=Time.time+400;host.Work && Time.time<end;) yield return null;
            }
        }
        // Once in a while he looks into the book. Nothing is bought on the last coin.
        // From the horse of the inn to his own with a brand and a paid tax, the way every newcomer goes.
        IEnumerator Mounted()
        {
            if(!host.Market56) yield break;
            if(!S.horses.Any(h=>h.Here)) { doing="horse of the inn"; if(host.NearestPost is not {} post) yield break; yield return Go(post.transform.position+post.transform.forward*1.6f,1.2f); if(!ok) yield break; host.Stabling(Me,HorseAct.Nag); yield return Heed(); Tell("HORSE lent: "+host.Notice); }
            int raw=System.Array.FindIndex(S.horses,h=>!h.lent && h.Here && h.brand==0);
            bool buys=host.OwnGoal && S.own<2 && Coins>=host.OwnNeed(host.MySide);
            if(buys || raw>=0)
            {
                doing="own horse"; var p=Station(); int at=System.Array.IndexOf(host.Firms.places,p); yield return AtStation(p); if(!ok) yield break;
                if(raw<0) { host.Stabling(Me,HorseAct.Buy,at,0); yield return Heed(); Tell("HORSE own: "+host.Notice); raw=System.Array.FindIndex(S.horses,h=>!h.lent && h.Here && h.brand==0); if(raw<0) yield break; }
                host.Stabling(Me,HorseAct.Register,at,raw); yield return Heed(); Tell("HORSE brand: "+host.Notice); host.Stabling(Me,HorseAct.Feed,at,raw); yield return Heed();
            }
            int due=S.horses.Sum(h=>host.HorseDue(h)); if(due==0 || host.NearestDesk is not {} till || host.Realty==null || host.Realty.means<due) yield break;
            doing="taxes"; yield return Go(host.BeforeDesk(till),1.2f); if(!ok) yield break; host.Realtor(EstateAct.Pay,"",due+host.Realty.bills.Sum(b=>b.left)); yield return Heed(); Tell("HORSE tax: "+host.Notice);
        }
        IEnumerator Property()
        {
            yield return Mounted();
            var m=host.Realty; if(m==null || Time.time<nextDeal) yield break; nextDeal=Time.time+60;
            if(m.coins>0) { host.Realtor(EstateAct.Cash); yield return Heed(); }
            if(m.bills.Sum(x=>x.left) is var owed and >0 && host.NearestDesk is {} till) { doing="taxes"; yield return Go(host.BeforeDesk(till),1.2f); if(ok) { host.Realtor(EstateAct.Pay,"",Mathf.Min(owed,m.means)); yield return Heed(); Tell($"MARKET pays {owed} at the desk: {host.Notice}"); } }
            if(m.yard || m.old || host.Bag[Item.Coin]<1) yield break;
            var at=host.Outer(Here);
            // A lot under the hammer first, then the cheapest yard of his country, then a flat.
            var best=host.Rows.Select(r=>(r,a:host.Addressed(r.id))).Where(x=>x.a!=null && x.a.deed==Deed56.Yard && x.a.side==host.MySide && (x.r.state is "free" or "sale" && x.r.price+250<m.means || x.r.state=="auction" && x.r.least+250<m.means)).OrderBy(x=>x.r.state=="auction"?x.r.least:x.r.price).ThenBy(x=>(x.a.at-new Vector2(at.x,at.z)).sqrMagnitude).FirstOrDefault();
            if(best.a==null && !m.rights.Any() && m.means>400) best=host.Rows.Where(r=>r.state=="free").Select(r=>(r,a:host.Addressed(r.id))).Where(x=>x.a!=null && x.a.deed==Deed56.Flats && x.a.side==host.MySide).OrderBy(x=>(x.a.at-new Vector2(at.x,at.z)).sqrMagnitude).FirstOrDefault();
            if(best.a==null) yield break;
            doing="property"; yield return Go(host.land.Rest(new Vector3(best.a.gate.x,0,best.a.gate.y)),2.5f); if(!ok) yield break;
            var r0=host.RowOf(best.a.id,best.r.unit); if(r0==null) yield break; int rights=host.Realty.rights.Length; bool sent=r0.state=="auction"?host.Realtor(EstateAct.Bid,r0.deal,r0.version,r0.least):best.a.deed==Deed56.Yard?host.Realtor(EstateAct.Buy,best.a.id,r0.price):host.Realtor(EstateAct.Rent,best.a.id,r0.unit,r0.rent);
            yield return Heed(4); deals++; Tell($"MARKET {(r0.state=="auction"?"bids":best.a.deed==Deed56.Yard?"buys":"rents")} {best.a.id} {best.a.name}: {host.Notice}; rights {rights}->{host.Realty.rights.Length}, lives on {host.Abode}");
        }
    }
}
