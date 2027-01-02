using System;
using System.Collections.Generic;
using UnityEngine;

namespace Conclusion.World
{
    // One exchange as one of the two sees it.
    [Serializable] public sealed class DealView
    {
        // Zero means that there is no exchange.
        public int revision;
        public string with;
        public bool joined, mine, theirs;
        public Amount[] give={}, get={};
    }

    // Exchange between two players. LOGIC: both agree, then everything changes hands at once or nothing does.
    public sealed partial class HamletServer
    {
        // A side without a visitor is the host himself.
        sealed class Half
        {
            public Visitor who;
            public readonly int[] offer=new int[(int)Item.Count];
            public bool here, agreed;
        }
        sealed class Deal
        {
            public Half a, b;
            public int revision=1;
            public Half Of(Visitor v)=>a.who==v?a:b.who==v?b:null;
            public Half Other(Half s)=>s==a?b:a;
            // Whoever changes the offer takes both agreements back.
            public void Changed() { revision++; a.agreed=b.agreed=false; }
        }
        const float DealReach=3.5f;
        readonly List<Deal> deals=new();
        Deal DealOf(Visitor v)=>deals.Find(d=>d.Of(v)!=null);
        Stock BagOf(Visitor v)=>v?v.Bag:Bag;
        Vector3 PlaceOf(Visitor v)=>v?v.transform.position:player.transform.position;
        bool Lies(Visitor v)=>v?v.Plight.Down:Helpless;
        string NameOf(Visitor v)=>v?v.Name:Link.PlayerName;
        void Say(Visitor v,string text) { if(!v) Report(text); else if(Link.Current) Link.Current.Note(v,text); }

        string Propose(Visitor from,int slot)
        {
            var to=slot==0?null:Visitors.Find(v=>v.Slot==slot);
            if(slot!=0 && !to || slot==0 && !Hosted || to==from) return "Гравця немає поруч";
            if(Lies(from) || Lies(to)) return "Зараз не вийде";
            if(Vector3.Distance(PlaceOf(from),PlaceOf(to))>DealReach) return "Підійдіть ближче";
            var old=DealOf(from);
            if(old!=null && old.Of(to)!=null) { old.Of(from).here=true; return null; }
            if(old!=null) Break(old,from);
            if(DealOf(to)!=null) return NameOf(to)+" уже міняється з кимось";
            deals.Add(new Deal{a=new Half{who=from,here=true},b=new Half{who=to}});
            Say(to,NameOf(from)+" пропонує обмін. Підійдіть і натисніть ‹E›");
            return null;
        }

        string Offer(Visitor from,Item item,int n)
        {
            if(item==Item.Horse && n>0 && Array.Exists((from==null?Hero:from.Fighter).Stable.horses,h=>h.lent || h.rent>0 || h.loan>0 || h.test || h.cargo.Length>0)) return "Коней міняють у вікні «Угода» на станції";
            var d=DealOf(from);
            if(d==null) return "Обмін закінчено";
            if((uint)item>=(uint)Item.Count) return "Такої речі немає";
            n=Mathf.Clamp(n,0,BagOf(from)[item]);
            var s=d.Of(from);
            if(s.offer[(int)item]==n) return null;
            s.offer[(int)item]=n;
            d.Changed();
            return null;
        }

        string Agree(Visitor from,int revision)
        {
            var d=DealOf(from);
            if(d==null) return "Обмін закінчено";
            if(revision!=d.revision) return "Пропозиція змінилася. Перегляньте її ще раз";
            var s=d.Of(from);
            if(!s.here) return "Спершу погляньте на пропозицію";
            if(Array.TrueForAll(d.a.offer,n=>n==0) && Array.TrueForAll(d.b.offer,n=>n==0)) return "Ніхто нічого не пропонує";
            s.agreed=true;
            if(!d.Other(s).agreed) return null;
            var no=Swap(d);
            if(no!=null) { d.Changed(); Say(d.a.who,no); Say(d.b.who,no); return null; }
            deals.Remove(d);
            Say(d.a.who,"Обмін відбувся");
            Say(d.b.who,"Обмін відбувся");
            SaveSoon();
            return null;
        }

        string Swap(Deal d)
        {
            Stock a=BagOf(d.a.who).Copy(), b=BagOf(d.b.who).Copy();
            for(var i=(Item)0;i<Item.Count;i++)
            {
                int x=d.a.offer[(int)i], y=d.b.offer[(int)i];
                if(x>0 && !a.Take(i,x) || y>0 && !b.Take(i,y)) return "Обіцяних речей уже немає";
            }
            for(var i=(Item)0;i<Item.Count;i++)
                if(!b.Add(i,d.a.offer[(int)i]) || !a.Add(i,d.b.offer[(int)i])) return "Комусь бракує місця в наплічнику";
            Fighter one=d.a.who?d.a.who.Fighter:Hero, two=d.b.who?d.b.who.Fighter:Hero;
            // Both stables are counted as they will be afterwards.
            int horses=d.a.offer[(int)Item.Horse]-d.b.offer[(int)Item.Horse];
            if(horses>0 && StallLacks(two,horses) is {} f2) return two.Name+": "+f2;
            if(horses<0 && StallLacks(one,-horses) is {} f1) return one.Name+": "+f1;
            int gave=d.a.offer[(int)Item.Armour], got=d.b.offer[(int)Item.Armour];
            float first=After(one,gave,two,got), second=After(two,got,one,gave);
            BagOf(d.a.who).Commit(a);
            BagOf(d.b.who).Commit(b);
            one.ArmourLeft=first;
            two.ArmourLeft=second;
            return null;
            // Torn armour stays torn in the hands of the other one.
            static float After(Fighter f,int gives,Fighter other,int gets)=>Tear(Item.Armour,gets,other.ArmourLeft,f.Bag[Item.Armour]>gives?f.ArmourLeft:1);
        }

        void Break(Deal d,Visitor by)
        {
            if(!deals.Remove(d)) return;
            var other=d.Other(d.Of(by));
            Say(other.who,NameOf(by)+" припиняє обмін");
        }
        void Quit(Visitor from) { if(DealOf(from) is {} d) Break(d,from); }

        void DealTick()
        {
            for(int i=deals.Count-1;i>=0;i--)
            {
                var d=deals[i];
                bool down=Lies(d.a.who) || Lies(d.b.who);
                if(!down && Vector3.Distance(PlaceOf(d.a.who),PlaceOf(d.b.who))<=DealReach+.8f) continue;
                deals.RemoveAt(i);
                Say(d.a.who,"Обмін припинено");
                Say(d.b.who,"Обмін припинено");
            }
        }

        DealView ViewOf(Visitor v)
        {
            var d=DealOf(v);
            if(d==null) return new DealView();
            Half me=d.Of(v), other=d.Other(me);
            // A promise larger than the backpack is shown as what is really there.
            Amount[] Shown(Half s)=>List(i=>Math.Min(s.offer[(int)i],BagOf(s.who)[i]));
            return new DealView{revision=d.revision,with=NameOf(other.who),joined=me.here,mine=me.agreed,theirs=other.agreed,give=Shown(me),get=Shown(other)};
        }

        // ------------------------------------------------------------ the same words for the host and for a guest
        DealView told=new();
        public DealView Dealing=>Visiting?told:ViewOf(null);
        public bool IsPlayer(Transform t)=>t && Company.Exists(c=>c.who==t);
        public string DealWith(string sender,Transform who)
        {
            int at=Company.FindIndex(c=>c.who==who);
            if(!Active || sender!=Owner || at<0) return "Гравця немає поруч";
            if(!Visiting) return Propose(null,Company[at].slot);
            if(Link.Current) Link.Current.AskDeal(Company[at].slot);
            return null;
        }
        public string DealOffer(string sender,Item item,int n)
        {
            if(!Active || sender!=Owner) return "Зараз не вийде";
            if(!Visiting) return Offer(null,item,n);
            if(Link.Current) Link.Current.AskOffer(item,n);
            return null;
        }
        public string DealAgree(string sender,int revision)
        {
            if(!Active || sender!=Owner) return "Зараз не вийде";
            if(!Visiting) return Agree(null,revision);
            if(Link.Current) Link.Current.AskAgree(revision);
            return null;
        }
        public void DealQuit(string sender)
        {
            if(!Active || sender!=Owner) return;
            if(!Visiting) Quit(null); else if(told.revision>0 && Link.Current) Link.Current.AskQuit();
        }

        internal string ServeDeal(Visitor v,int slot)=>Propose(v,slot);
        internal string ServeOffer(Visitor v,Item item,int n)=>Offer(v,item,n);
        internal string ServeAgree(Visitor v,int revision)=>Agree(v,revision);
        internal string ServeQuit(Visitor v) { Quit(v); return null; }
    }
}
