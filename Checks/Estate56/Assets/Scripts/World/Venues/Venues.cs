using System;
using System.Collections.Generic;
using UnityEngine;
using Conclusion.AI;

namespace Conclusion.World
{
    // Shops, taverns and schools of the players. The world decides who comes, what he wants and what he agrees to pay.
    public sealed partial class HamletServer
    {
        VenueRules Counters=>farm.venues;
        readonly List<Venue> venues=new();
        public IReadOnlyList<Venue> Venues=>venues;
        public int VenueRevision { get; private set; }
        int venueHour=-1;
        internal System.Random fate=new(1648);

        public static bool Keeps(SiteKind k)=>k is SiteKind.Shop or SiteKind.Tavern or SiteKind.School;
        static int Sort(SiteKind k)=>k==SiteKind.Shop?0:k==SiteKind.Tavern?1:2;
        public Venue VenueAt(Building b)=>b?venues.Find(v=>v.At==b):null;
        public Venue VenueAt(WorldSite s)=>s?venues.Find(v=>v.At && v.At.Site==s):null;
        public Venue VenueNamed(string place)=>venues.Find(v=>v.At && v.At.name==place);
        // The counter of this household, or null.
        internal WorldSite CounterOf(int lot,SiteKind kind)=>buildings.Find(b=>b.Ready && b.Lot==lot && b.Site && b.Site.kind==kind)?.Site;
        public string OwnerOf(int lot)=>lot<0?HomeLot<0 && Hosted && !Visiting?Link.PlayerName:"громада":EstateAt(lot)?.Name ?? "";
        public SiteKind WorkBefore(Relative r)=>Spare(r);
        public bool HeroNear(Venue v)=>v!=null && v.At && (v.At.Closest(player.transform.position)-player.transform.position).sqrMagnitude<interactionRange*interactionRange;
        public bool Owns(SiteKind kind)=>CounterOf(Here.lot,kind);
        public float Opens(SiteKind k)=>Counters.opens[Sort(k)];
        public float Closes(SiteKind k)=>Counters.closes[Sort(k)];
        public bool OpenNow(SiteKind k)=>Hour>=Opens(k) && Hour<Closes(k);
        internal bool OpenSoon(SiteKind k)=>Hour>=Opens(k)-.6f && Hour<Closes(k);
        public bool Holiday=>Fair || Weekday==6;
        public int ShelvesOf(Venue v)=>v.Kind==SiteKind.Shop?Counters.shelves[Step(v)]:v.Kind==SiteKind.Tavern?Counters.fare.Length:0;
        public int SeatsOf(Venue v)=>v.Kind==SiteKind.School?Counters.pupils[Step(v)]:Counters.seats[Step(v)];
        static int Step(Venue v)=>Mathf.Clamp(v.Level,0,2);
        public int FairFee(Venue v)=>Counters.fee+Counters.feeStep*Step(v);
        public bool Sells(Venue v,Item i)=>i!=Item.Coin && i!=Item.Count && (v.Kind==SiteKind.Shop?Worth(i)>0:v.Kind==SiteKind.Tavern && Array.Exists(Counters.fare,f=>f.item==i));

        // The work he goes back to outside the hours of his counter.
        internal static SiteKind Spare(Relative r)=>r.Before is SiteKind.Berries or SiteKind.Timber or SiteKind.Stone or SiteKind.Ore or SiteKind.Snare or SiteKind.Clay or SiteKind.Coal or SiteKind.Hive?r.Before.Value:r.feminine?SiteKind.Berries:SiteKind.Timber;

        // ------------------------------------------------------------ prices
        // What the thing is worth to everybody, before any haggling.
        public int Worth(Item i)
        {
            foreach(var g in marketConfig.goods) if(g.item==i) return g.price;
            return 0;
        }
        // What most people would give here now. The haggling around it is a matter of taste.
        public int Expected(Venue v,Item i)=>Mathf.Max(1,Mathf.FloorToInt(Limit(v,i,0,0)));
        float Limit(Venue v,Item i,float taste,float need)
        {
            float whole=Worth(i)*(v.Kind==SiteKind.Tavern?Counters.table:1)*(1+taste+Counters.praise*v.Data.fame/100+Counters.need*need+Counters.skill*v.skill);
            // The same thing lies on the shelf of Mykyta.
            int there=v.Kind==SiteKind.Shop?Market.Asks(i):0;
            return there>0?Mathf.Min(whole,there*(Counters.merchant+Counters.praise*v.Data.fame/100)):whole;
        }
        int OnShelf(Venue v,Ware s)=>Mathf.Max(0,(StoreOf(v.Lot)?[s.What] ?? s.has)-s.keep);

        // ------------------------------------------------------------ the day
        void VenueTick(double elapsed)
        {
            foreach(var b in buildings)
                if(b.Ready && b.Site && Keeps(b.Rule.kind) && VenueAt(b)==null)
                {
                    var data=new VenueData{place=b.name,fame=Counters.start,fee=Counters.fee,day=FolkDays};
                    if(b.Rule.kind==SiteKind.Tavern) data.shelves=Array.ConvertAll(Counters.fare,f=>new Ware{item=f.item.ToString(),price=Mathf.Max(1,Mathf.FloorToInt(Worth(f.item)*Counters.table))});
                    venues.Add(new Venue{At=b,Data=data});
                    VenueRevision++;
                }
            if(venues.RemoveAll(v=>!v.At || !v.At.gameObject.activeSelf)>0) VenueRevision++;
            if(venues.Count==0) return;
            Nights();
            int hour=Mathf.FloorToInt((float)(Seconds/3600));
            bool struck=hour!=venueHour;
            venueHour=hour;
            foreach(var v in venues)
            {
                Watch(v);
                foreach(var s in v.Data.shelves) { int n=OnShelf(v,s); if(n!=s.has) { s.has=n; VenueRevision++; } }
                if(v.Data.day!=FolkDays) Dawn(v);
                if(struck) { if(v.Kind==SiteKind.School) Lesson(v); else Invite(v); }
                Welcome(v);
                if(v.Data.order.who!="" && Seconds>=v.Data.order.until) { Herald(v.Lot,"Строк замовлення минув:  "+Labels.Name(v.Data.order.What).ToLower()); v.Data.order=new(); VenueRevision++; }
            }
        }
        // Whoever keeps a counter goes to bed in time, so that the door is open in the morning.
        void Nights()
        {
            if(Hour>=5 && Hour<20.5f) return;
            foreach(var r in family)
            {
                if(!r.gameObject.activeSelf || r.Brain==null || r.Plight.Down || !Keeps(r.job) || OpenSoon(r.job) || r.State.Energy>Counters.weary || r.Brain.Orders.Get(Kind.Situational)!=null) continue;
                var q=r.Brain.Orders;
                q.RequestGiveOrder(r.Household,"night-"+(++sequence),Kind.Situational,"Sleep",q.Revision,Seconds);
            }
        }
        void Watch(Venue v)
        {
            var post=v.At.Premises?v.At.Premises.keeper:null;
            v.kin=null;
            v.master=null;
            v.skill=0;
            if(post && OpenNow(v.Kind))
            {
                v.kin=Array.Find(family,r=>r.Keeps && r.Keeps==v.At.Site);
                string whose=HouseholdOf(v.Lot);
                if(!v.kin) v.master=Fighters.Find(f=>!f.Gone && !f.Helpless && f.Key==whose && Vector3.Scale(f.Place-post.transform.position,new Vector3(1,0,1)).sqrMagnitude<1.9f);
                v.skill=v.kin?LevelOf(v.kin,Skill.Trade):v.master!=null?TradeOf(v.master):0;
            }
            string who=v.kin?v.kin.Name:v.master!=null?v.master.Name:"";
            if(who==v.Data.keeper) return;
            v.Data.keeper=who;
            VenueRevision++;
        }
        int TradeOf(Fighter f)=>f.guest?farm.Level(f.guest.Trade[0]):Market.Skill;

        void Dawn(Venue v)
        {
            var d=v.Data;
            if(v.Kind!=SiteKind.School && d.guests==0) Praise(v,Counters.forgotten);
            d.day=FolkDays;
            d.coinsBefore=d.coins;
            d.guestsBefore=d.guests;
            d.guests=d.missed=d.coins=0;
            d.lit=false;
            v.today.Clear();
            d.book=Array.FindAll(d.book,b=>b.at>Seconds-36*3600);
            if(v.Level>0 && v.Kind!=SiteKind.School && d.order.who=="" && fate.NextDouble()<Counters.orderChance) Bespeak(v);
            VenueRevision++;
        }
        void Praise(Venue v,float by)=>v.Data.fame=Mathf.Clamp(v.Data.fame+by,0,100);

        void Bespeak(Venue v)
        {
            var list=v.Kind==SiteKind.Tavern?Counters.feasts:Counters.orders;
            var what=list[fate.Next(list.Length)];
            var who=Array.FindAll(folk,n=>n && !n.passing && HomeOf(n)!=null && Near(v,n));
            if(who.Length==0 || Worth(what.item)==0) return;
            var n1=who[fate.Next(who.Length)];
            int n=Mathf.Max(1,Mathf.RoundToInt(what.n*(.8f+.4f*(float)fate.NextDouble())*(v.Level>1?1.5f:1)));
            v.Data.order=new Bespoke{who=n1.called,item=what.item.ToString(),n=n,pay=Mathf.CeilToInt(n*Worth(what.item)*Counters.orderPay*(1+Counters.praise*v.Data.fame/100)),until=Seconds+Counters.orderDays*24*3600};
            Herald(v.Lot,$"{v.Name}  •  велике замовлення: {Labels.Name(what.item).ToLower()} ×{n}");
        }

        // ------------------------------------------------------------ who comes
        bool Near(Venue v,Neighbour n) { var at=n.Ordinary(Seconds,out _); return at && (at.transform.position-v.At.transform.position).sqrMagnitude<Counters.reach*Counters.reach; }
        // Where a neighbour is because of a visit, or null.
        internal Standing CallOf(Neighbour n,double seconds)
        {
            foreach(var v in venues)
                foreach(var s in v.Data.visits)
                    if(s.who==n.called && seconds>=s.from && seconds<s.until && v.At && v.At.Premises is {} p && p && p.guests.Length>0) return p.guests[s.spot%p.guests.Length];
            return null;
        }
        bool Called(string who)=>venues.Exists(v=>Array.Exists(v.Data.visits,s=>s.who==who && Seconds<s.until));

        void Invite(Venue v)
        {
            var premises=v.At.Premises;
            if(!premises || premises.guests.Length==0) return;
            float close=Closes(v.Kind);
            int rivals=venues.FindAll(o=>o!=v && o.Kind==v.Kind && (o.At.transform.position-v.At.transform.position).sqrMagnitude<Counters.rivalNear*Counters.rivalNear).Count;
            float many=(v.Kind==SiteKind.Shop?Counters.shoppers:Counters.drinkers)[Step(v)]*(1+Counters.pull*v.Data.fame/100)*(Holiday?Counters.holiday:1)/(1+Counters.rival*rivals);
            // People soon know a door that is always locked.
            if(!v.Kept) many*=.35f;
            int come=Mathf.FloorToInt(many+(float)fate.NextDouble());
            for(int i=0;i<come;i++)
            {
                var n=Pick(v,close,out double from,out double at,out double until);
                if(!n) continue;
                int spot=Array.FindIndex(premises.guests,g=>!Array.Exists(v.Data.visits,s=>Seconds<s.until && premises.guests[s.spot%premises.guests.Length]==g));
                if(spot<0 || v.Kind==SiteKind.Tavern && spot>=SeatsOf(v)) return;
                v.today.Add(n.called);
                v.Data.visits=Append(v.Data.visits,new Visit{who=n.called,from=from,at=at,until=until,next=at,spot=spot,rounds=v.Kind==SiteKind.Tavern?2+fate.Next(2):1});
                VenueRevision++;
            }
        }
        static T[] Append<T>(T[] list,T one) { Array.Resize(ref list,list.Length+1); list[^1]=one; return list; }

        Neighbour Pick(Venue v,float close,out double from,out double at,out double until)
        {
            from=at=until=0;
            float sum=0;
            Neighbour chosen=null;
            float hour=Hour;
            foreach(var n in folk)
            {
                if(!n || n.passing || v.today.Contains(n.called) || Called(n.called) || HomeOf(n) is not {} home) continue;
                // The keeper of the other tavern does not drink here, and the hetman goes only where everybody goes.
                if(v.Kind==SiteKind.Tavern && home.Rule.id=="Keeper" || home.Rule.id=="Hetman" && v.Data.fame<75) continue;
                if(Array.Exists(folk,m=>m && m!=n && m.home==n.home && Called(m.called)) && !home.Rule.army) continue;
                double start=Seconds+fate.NextDouble()*2400;
                var here=n.Ordinary(start,out bool duty);
                if(!here || duty || here.act==Conclusion.World.Doing.Sleep) continue;
                float far=Vector3.Distance(here.transform.position,v.At.transform.position);
                if(far>Counters.reach) continue;
                double there=start+far*1.3/Folk.walk*gameSecondsPerSecond+300, gone=there+(v.Kind==SiteKind.Tavern?(1.3+fate.NextDouble()*1.4)*3600:(.35+fate.NextDouble()*.3)*3600);
                float arrives=hour+(float)(there-Seconds)/3600;
                if(arrives<Opens(v.Kind) || arrives>close-.3f) continue;
                if(n.Ordinary(there,out duty) is {} then && (duty || then.act==Conclusion.World.Doing.Sleep)) continue;
                gone=Math.Min(gone,Seconds+(close-hour)*3600);
                float weight=1/(40+far);
                sum+=weight;
                if(fate.NextDouble()*sum>=weight) continue;
                (chosen,from,at,until)=(n,start,there,gone);
            }
            return chosen;
        }

        // Everybody who has come is served as soon as somebody stands behind the counter.
        void Welcome(Venue v)
        {
            foreach(var s in v.Data.visits)
            {
                if(s.done || Seconds<s.next) continue;
                var n=NeighbourNamed(s.who);
                var h=HomeOf(n);
                if(h==null) { s.done=true; continue; }
                if(!v.Kept)
                {
                    if(Seconds<s.until-600) continue;
                    s.done=true;
                    if(s.got>0) continue;
                    Write(v,s.who,Item.Count,0,0,Outcome.Closed);
                    v.Data.missed++;
                    Praise(v,Counters.locked);
                    continue;
                }
                int purse=Mathf.RoundToInt(Counters.purse+Counters.richer*Step(v)+Counters.spread*(float)fate.NextDouble());
                bool any=false, cheap=false;
                if(v.Kind==SiteKind.Tavern)
                {
                    var what=s.rounds<=0?Item.Count:s.got==0 && fate.NextDouble()<.55?Item.Food:Weighted(Counters.fare);
                    if(what!=Item.Count) any=Sell(v,h,s.who,what,1,.3f,ref purse,ref cheap);
                }
                else
                {
                    any=Need(v,h,out var need,out int many,out float pull) && Sell(v,h,s.who,need,many,pull,ref purse,ref cheap);
                    // Whoever is here already looks at what lies before him.
                    for(int k=0;k<=Step(v)/2+1 && k<2;k++)
                    {
                        var full=Array.FindAll(v.Data.shelves,x=>OnShelf(v,x)>0 && x.What!=need);
                        if(full.Length==0) break;
                        var x=full[fate.Next(full.Length)];
                        if(fate.NextDouble()<.75f) any|=Sell(v,h,s.who,x.What,Some(x.What),.15f,ref purse,ref cheap);
                    }
                }
                if(any)
                {
                    if(s.got==0) { v.Data.guests++; Praise(v,Counters.served+(cheap?Counters.cheap:0)); Thank(v,h); }
                    s.got++;
                }
                s.rounds--;
                if(s.rounds>0) { s.next=Seconds+(.45+fate.NextDouble()*.3)*3600; if(s.next<s.until-300) continue; }
                s.done=true;
                if(s.got==0) { v.Data.missed++; Praise(v,Counters.empty); }
            }
            int before=v.Data.visits.Length;
            if(before>0) v.Data.visits=Array.FindAll(v.Data.visits,s=>Seconds<s.until);
            if(v.Data.visits.Length!=before) VenueRevision++;
        }
        int Some(Item i) { int w=Worth(i); return w>=15?1:w>=6?1+fate.Next(2):i==Item.Nails?5+fate.Next(8):1+fate.Next(4); }
        Item Weighted(Gift[] list)
        {
            int sum=0;
            foreach(var g in list) sum+=g.n;
            int at=fate.Next(Math.Max(1,sum));
            foreach(var g in list) { at-=g.n; if(at<0) return g.item; }
            return Item.Count;
        }
        // What he came for: something his trade is short of, or a thing for the house.
        bool Need(Venue v,FolkHouse h,out Item item,out int n,out float pull)
        {
            item=Item.Count;
            pull=.1f;
            double best=0;
            foreach(var w in h.Rule.wants)
            {
                float lack=1-h.Has(w.item)/(float)Mathf.Max(1,Hold(h,w));
                if(lack<.4f || w.item==Item.Coin || Worth(w.item)==0) continue;
                double r=lack*fate.NextDouble();
                if(r<=best) continue;
                best=r; item=w.item; pull=lack;
            }
            if(item==Item.Count || fate.NextDouble()<.45) { item=Weighted(Counters.everyday); pull=.2f; }
            n=Some(item);
            return true;
        }

        bool Sell(Venue v,FolkHouse h,string who,Item item,int n,float need,ref int purse,ref bool cheap)
        {
            var shelf=v.Of(item);
            var store=StoreOf(v.Lot);
            int has=shelf==null || store==null?0:OnShelf(v,shelf);
            if(has<=0) { Write(v,who,item,n,0,Outcome.Missing); return false; }
            float limit=Limit(v,item,Counters.taste*(float)(fate.NextDouble()*2-1),need);
            // A family pays for its trade at least what it pays at its own door.
            var want=Array.Find(h.Rule.wants,w=>w.item==item);
            if(want!=null && Room(h,want)>0) limit=Mathf.Max(limit,PayFor(h,want));
            // The buyer looks at what he pays in the end, with the tax of the land. The usual small one is no news to him.
            string state=StateAt(v.Lot);
            int each=shelf.price+TaxOn(shelf.price,state);
            n=Mathf.Min(n,has,purse/Mathf.Max(1,each));
            if(each>limit*(1+Fisc.start*.01f)+.5f || n<=0) { Write(v,who,item,Mathf.Max(1,n),shelf.price,Outcome.Dear); return false; }
            if(!store.Take(item,n)) return false;
            int sum=n*shelf.price;
            purse-=n*each;
            Collect(state,n*(each-shelf.price));
            v.Data.till+=sum;
            v.Data.coins+=sum;
            cheap|=shelf.price<Worth(item)*.95f*(v.Kind==SiteKind.Tavern?Counters.table:1);
            shelf.has=OnShelf(v,shelf);
            if(want!=null) Stow(h,item,Mathf.Min(n,Room(h,want)));
            Write(v,who,item,n,sum,Outcome.Sold);
            if(v.kin) Practice(v.kin,Skill.Trade,Counters.practice);
            else if(v.master!=null) Haggle(v.master,Counters.practice);
            SaveSoon();
            return true;
        }
        void Haggle(Fighter f,float by)
        {
            int n=Mathf.Max(1,Mathf.RoundToInt(by));
            if(f.guest) f.guest.Trade[0]+=n; else Market.Practise(n);
        }
        void Write(Venue v,string who,Item item,int n,int coins,Outcome how)
        {
            var list=new List<Entry>(v.Data.book){new(){who=who,item=item==Item.Count?"":item.ToString(),n=n,coins=coins,how=(byte)how,at=Seconds}};
            if(list.Count>40) list.RemoveRange(0,list.Count-40);
            v.Data.book=list.ToArray();
            VenueRevision++;
        }
        // The family that found a good place thinks better of its owner.
        void Thank(Venue v,FolkHouse h)
        {
            if(TiesOf(HouseholdOf(v.Lot)) is not {} t) return;
            var r=RegardOf(t,h.Rule.id);
            float warm=Mathf.Min(Counters.regard,Folk.dealMost-r.deals);
            if(warm<=0) return;
            r.deals+=warm;
            Warm(r,warm);
            FolkRevision++;
        }

        // ------------------------------------------------------------ lessons
        void Lesson(Venue v)
        {
            var d=v.Data;
            if(!OpenNow(SiteKind.School)) return;
            if(!v.Kept)
            {
                // A class with no teacher goes home, one after another.
                if(d.pupils>0 && fate.NextDouble()<.3) { d.pupils--; d.missed++; Praise(v,Counters.locked); VenueRevision++; }
                return;
            }
            int seats=SeatsOf(v);
            d.poor=Mathf.Min(d.poor,seats);
            float fair=FairFee(v), dear=Mathf.Max(0,d.fee/fair-1);
            int paying=Mathf.RoundToInt((seats-d.poor)*Mathf.Clamp01((Counters.willing+d.fame/100)*(1-dear*.6f)));
            int wanted=Mathf.Min(seats,paying+d.poor);
            if(d.pupils<wanted && fate.NextDouble()<.7) { d.pupils++; Herald(v.Lot,$"{v.Name}  •  новий учень, усього {d.pupils}"); }
            else if(d.pupils>wanted && fate.NextDouble()<.4) d.pupils--;
            int free=Mathf.Min(d.poor,d.pupils), pay=d.pupils-free;
            float hours=Closes(SiteKind.School)-Opens(SiteKind.School);
            d.part+=pay*d.fee/hours;
            int whole=Mathf.FloorToInt(d.part+.0001f);
            d.part-=whole;
            d.till+=whole;
            d.coins+=whole;
            d.guests=Mathf.Max(d.guests,d.pupils);
            if(!d.lit && d.pupils>0 && StoreOf(v.Lot) is {} store && store.Take(Item.Candle,1)) { d.lit=true; Praise(v,Counters.light); }
            Praise(v,Counters.lesson*pay+Counters.mercy*free);
            d.lessons+=d.pupils*(1+.1f*v.skill+(d.lit?.1f:0))/(hours*Counters.course);
            if(d.lessons>=1 && d.pupils>0)
            {
                d.lessons-=1;
                d.graduates++;
                d.pupils--;
                Praise(v,Counters.graduate);
                Herald(v.Lot,$"{v.Name}  •  учень закінчив навчання. Випускників уже {d.graduates}");
            }
            if(v.kin) Practice(v.kin,Skill.Trade,Counters.practice*.5f);
            VenueRevision++;
            SaveSoon();
        }
        // The household learns faster beside a school of its own.
        internal float Schooled(int lot) { var v=venues.Find(x=>x.Kind==SiteKind.School && x.Lot==lot); return v==null?1:1+Counters.ownKin*(Step(v)+1); }
        // What the whole neighbourhood knows this household for.
        public int RenownOf(string who) { float sum=0; foreach(var v in venues) if(v.At && HouseholdOf(v.Lot)==who) sum+=v.Data.fame+v.Data.graduates*2; return Mathf.RoundToInt(sum); }
        public int Renown=>RenownOf(Owner);

        // ------------------------------------------------------------ the owner and other buyers
        // The player at this computer. A guest only asks.
        public string Counter(string sender,Venue v,Ledger act,Item item=Item.Count,int n=0,int price=0)
        {
            if(!Active || sender!=Owner || Helpless || v==null || !v.At) return "Зараз не вийде";
            if(Visiting) { if(!Link.Current) return "Зараз не вийде"; Link.Current.AskCounter(act,v.At.name,item,n,price); return null; }
            return Counter(Hero,Owner,v,act,item,n,price);
        }
        internal string ServeCounter(Visitor who,Ledger act,string place,Item item,int n,int price)
        {
            var v=VenueNamed(place);
            return v==null || !Enum.IsDefined(typeof(Ledger),act) || who.Fighter.Helpless?null:Counter(who.Fighter,who.Key,v,act,item,n,price);
        }
        // Null when it is done.
        string Counter(Fighter f,string key,Venue v,Ledger act,Item item,int n,int price)
        {
            if(Vector3.Distance(v.At.Closest(f.Place),f.Place)>interactionRange+(f.guest?Late:0)) return "Підійдіть ближче";
            bool mine=HouseholdOf(v.Lot)==key;
            var d=v.Data;
            var store=StoreOf(v.Lot);
            if(act==Ledger.Buy)
            {
                if(mine) return "Це ваш товар. Візьміть його зі скрині";
                var s=v.Of(item);
                if(!v.Kept) return "Зачинено. За прилавком нікого немає";
                if(s==null || store==null || n<1 || OnShelf(v,s)<n) return "Цього вже немає";
                if(s.price!=price) return "Ціна змінилась";
                var bag=f.Bag.Copy();
                string state=StateAt(v.Lot);
                int tax=TaxOn(n*price,state);
                if(!bag.Take(Item.Coin,n*price+tax)) return "Бракує монет";
                if(!bag.Add(item,n)) return "Немає місця в наплічнику";
                if(!store.Take(item,n)) return "Цього вже немає";
                f.Bag.Commit(bag);
                Collect(state,tax);
                d.till+=n*price;
                d.coins+=n*price;
                s.has=OnShelf(v,s);
                if(v.today.Add(key)) { d.guests++; Praise(v,Counters.served); }
                Write(v,f.Name,item,n,n*price,Outcome.Sold);
                Haggle(f,1);
                SaveSoon();
                Say(f,$"{Labels.Name(item)} ×{n}  •  {n*price+tax} монет");
                return null;
            }
            if(!mine) return "Це не ваш заклад";
            switch(act)
            {
                case Ledger.Put:
                {
                    if(!Sells(v,item) || price<1 || price>9999 || n<0 || n>9999) return "Такого тут не продають";
                    var s=v.Of(item);
                    if(s==null)
                    {
                        if(d.shelves.Length>=ShelvesOf(v)) return "Усі полиці зайняті";
                        d.shelves=Append(d.shelves,s=new Ware{item=item.ToString()});
                    }
                    s.price=price;
                    s.keep=n;
                    s.has=OnShelf(v,s);
                    break;
                }
                case Ledger.Drop: if(v.Kind==SiteKind.Tavern) return "Зараз не вийде"; d.shelves=Array.FindAll(d.shelves,s=>s.What!=item); break;
                case Ledger.Take:
                    if(d.till<=0) return "Скринька порожня";
                    if(!f.Bag.Add(Item.Coin,d.till)) return "Немає місця для монет";
                    Say(f,$"{v.Name}  •  +{d.till} монет");
                    Deed(f,Course.Finance,d.till);
                    d.till=0;
                    break;
                case Ledger.Fee: if(v.Kind!=SiteKind.School) return "Зараз не вийде"; d.fee=Mathf.Clamp(n,0,Counters.feeMost); break;
                case Ledger.Poor: if(v.Kind!=SiteKind.School) return "Зараз не вийде"; d.poor=Mathf.Clamp(n,0,SeatsOf(v)); break;
                case Ledger.Deliver:
                {
                    var o=d.order;
                    if(o.who=="") return "Замовлення вже немає";
                    if(store==null || !store.Take(o.What,o.n)) return "У скрині бракує:  "+Labels.Name(o.What).ToLower();
                    d.till+=o.pay;
                    d.coins+=o.pay;
                    Praise(v,Counters.orderFame);
                    Write(v,o.who,o.What,o.n,o.pay,Outcome.Sold);
                    if(HomeOf(NeighbourNamed(o.who)) is {} h) Thank(v,h);
                    Haggle(f,5);
                    Say(f,$"Замовлення виконано  •  +{o.pay} монет у скриньку");
                    d.order=new();
                    break;
                }
            }
            VenueRevision++;
            SaveSoon();
            return null;
        }

        // ------------------------------------------------------------ saving and letters
        VenueData[] CaptureVenues()=>venues.ConvertAll(v=>v.Data).ToArray();
        // After the buildings.
        void RestoreVenues(VenueData[] list)
        {
            venues.Clear();
            venueHour=Mathf.FloorToInt((float)(Seconds/3600));
            fate=new System.Random(unchecked(worldSeed*17+(int)(Seconds/60)));
            foreach(var d in list)
                if(buildings.Find(b=>b.name==d.place && b.Ready && Keeps(b.Rule.kind)) is {} at) venues.Add(new Venue{At=at,Data=d});
            VenueRevision++;
        }
        // Whoever is not the owner sees the shelves and the guests, but neither the money nor the book.
        VenueData[] VenuesFor(string key)=>venues.ConvertAll(v=>
        {
            var d=v.Data;
            if(HouseholdOf(v.Lot)==key) return d;
            return new VenueData{place=d.place,shelves=Array.FindAll(d.shelves,s=>s.has>0),till=-1,fee=d.fee,poor=d.poor,pupils=d.pupils,graduates=d.graduates,fame=Mathf.Round(d.fame),visits=d.visits,keeper=d.keeper};
        }).ToArray();
        void SeeVenues(VenueData[] list)
        {
            if(list==null) return;
            venues.Clear();
            foreach(var d in list)
                if(d!=null && d.Good() && buildings.Find(b=>b.name==d.place && Keeps(b.Rule.kind)) is {} at) venues.Add(new Venue{At=at,Data=d});
            VenueRevision++;
        }
    }
}
