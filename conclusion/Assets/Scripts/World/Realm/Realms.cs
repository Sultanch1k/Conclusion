using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Conclusion.World
{
    // Communities of the players: who stands with them, what they own and what the rulers of the land say to it.
    // The same rules for the hero, for a guest and on a dedicated server. LOGIC 9, autonomy and independence.
    public sealed partial class HamletServer
    {
        const string Seat="seat:", Lent="npc:";
        RealmRules Commune=>farm.realm;
        readonly List<RealmData> realms=new();
        int realmRevision;
        RealmNews[] realmNews=Array.Empty<RealmNews>();
        (int,int,int,int,int) realmNewsAt=(-1,-1,-1,-1,-1);

        // ------------------------------------------------------------ what everybody can see
        public RealmNews[] Realms
        {
            get
            {
                var now=(realmRevision,FolkRevision,VenueRevision,warRevision,EstateRevision*4096+Visitors.Count);
                if(Visiting || realmNewsAt==now) return realmNews;
                realmNewsAt=now;
                return realmNews=RealmsFor(Owner);
            }
        }
        public RealmNews MyRealm=>Array.Find(Realms,r=>r.mine);
        public RealmNews RealmAt(int lot)=>Array.Find(Realms,r=>Array.IndexOf(r.lots,lot)>=0);
        public RealmNews RealmNamed(string id)=>Array.Find(Realms,r=>r.id==id);
        // The community whose banner flies over the settlement by the well.
        public RealmNews Reeves=>Array.Find(Realms,r=>r.village);
        public Color ColorOf(RealmNews r)=>Commune.colors[r.color%Commune.colors.Length];
        // The banner under which the player at this computer fights.
        public Side MyFlag=>MyRealm is {stage:Bond.Free}?Side.Free:MySide;
        internal Side Flag(Fighter f)=>f==Hero?MyFlag:RealmOf(f.Key) is {stage:Bond.Free}?Side.Free:f.Side;

        // Where the banner of a homestead stands: outside the fence, beside the gate.
        public Vector3 BannerOf(int lot)
        {
            if(!land || (uint)lot>=(uint)land.lots.Length) return Grounded(Commune.yard);
            var l=land.lots[lot];
            return Grounded(l.gate-l.inward*2.6f+new Vector2(l.inward.y,-l.inward.x)*3.4f);
        }
        public float BannerTurn(int lot)
        {
            if(!land || (uint)lot>=(uint)land.lots.Length) return 180;
            var l=land.lots[lot];
            return Mathf.Atan2(-l.inward.x,-l.inward.y)*Mathf.Rad2Deg;
        }
        readonly Dictionary<string,Outpost> seats=new();
        static bool Seated(Outpost p)=>p!=null && p.id.StartsWith(Seat,StringComparison.Ordinal);
        Outpost SeatNamed(string id)
        {
            if(id==null || !id.StartsWith(Seat,StringComparison.Ordinal)) return null;
            string key=id[Seat.Length..], name;
            int lot;
            if(Visiting) { if(RealmNamed(key) is not {} n) return null; name=n.name; lot=n.lot; }
            else { if(realms.Find(r=>r.id==key) is not {} d) return null; name=d.name; lot=d.lot; }
            if(!seats.TryGetValue(key,out var p)) seats[key]=p=new Outpost{id=id,side=Side.Free};
            var at=BannerOf(lot);
            p.name=name; p.at=new Vector2(at.x,at.z); p.turn=BannerTurn(lot);
            return p;
        }
        RealmData RealmOfSeat(Outpost p)=>Seated(p)?realms.Find(r=>Seat+r.id==p.id):null;

        // ------------------------------------------------------------ who is who
        internal RealmData RealmOf(string who)=>string.IsNullOrEmpty(who)?null:realms.Find(r=>Array.Exists(r.mates,m=>m.who==who));
        // Who may give this word: the head always, a helper in his own matter.
        static bool May(RealmData d,string who,Trustee what)=>d!=null && (d.Head==who || d.staff[(int)what]==who);
        bool Commands(Fighter f)=>May(RealmOf(f.Key),f.Key,Trustee.Captain);
        int Forts(RealmData d)=>war.posts.Count(p=>p.side==Side.Free && p.realm==d.id);
        IEnumerable<int> LotsOf(RealmData d)
        {
            if(HomeLot<0 && Array.Exists(d.mates,m=>m.who==Owner)) yield return -1;
            foreach(var e in estates) if(Array.Exists(d.mates,m=>m.who==HouseholdOf(e.Lot))) yield return e.Lot;
        }
        Regard RegardHeld(string who,string home)=>TiesOf(who) is {} t?t.regards.TryGetValue(home,out var r)?r:null:Absent(who,home);
        // The member this household likes best speaks for all.
        float Liked(RealmData d,string home,out bool met)
        {
            float best=-1;
            foreach(var m in d.mates) if(RegardHeld(m.who,home) is {} r) best=Mathf.Max(best,r.opinion);
            met=best>=0;
            return met?best:Folk.start;
        }
        static readonly Course[][] papers={new[]{Course.Finance,Course.Administration},new[]{Course.Tactics},new[]{Course.Diplomacy}};
        // Nobody, a man lent by a family, or a player. Whoever has learned the matter does twice as much.
        int Helps(RealmData d,Trustee what)
        {
            string who=d.staff[(int)what];
            if(who=="") return 0;
            return !who.StartsWith(Lent,StringComparison.Ordinal) && StudyOf(who) is {} s && Array.Exists(papers[(int)what],c=>Has(s,c))?2:1;
        }
        string NameOfHelper(RealmData d,string who)=>who==""?"":who.StartsWith(Lent,StringComparison.Ordinal)?Elder(who[Lent.Length..]):Array.Find(d.mates,m=>m.who==who)?.name ?? "";
        string Elder(string home)=>Array.Find(folk,n=>n && n.home==home) is {} n?n.called:HouseNamed(home)?.Rule.name ?? "";

        // ------------------------------------------------------------ support. Nothing here is a secret from the player
        bool Granted(RealmData d,Longing wants)=>wants switch
        {
            Longing.Coal=>HouseNamed("Smith") is {} h && h.Has(Item.Coal)>=Commune.coal && h.Has(Item.Ore)>=Commune.ore,
            Longing.Watch=>d.guards>=Commune.watch, Longing.Strong=>d.guards>=Commune.strong,
            Longing.Light=>d.tax<=1, Longing.Rich=>d.coins>=Commune.rich,
            Longing.Shop=>Keep(d,SiteKind.Shop), Longing.School=>Keep(d,SiteKind.School), _=>false
        };
        bool Keep(RealmData d,SiteKind kind)=>venues.Exists(v=>v.At && v.Kind==kind && Belongs(d,v));
        bool Belongs(RealmData d,Venue v)=>Array.Exists(d.mates,m=>m.who==HouseholdOf(v.Lot));
        internal Leaning LeaningOf(RealmData d,Folkway way)
        {
            var c=Commune;
            float fame=0;
            foreach(var v in venues) if(v.At && Belongs(d,v)) fame+=v.Data.fame;
            var own=Array.Find(d.folds,f=>f.home==way.home);
            var l=new Leaning{home=way.home,regard=Liked(d,way.home,out bool met)*c.regard,met=met,plea=Granted(d,way.wants)?c.plea:0,fame=Mathf.Min(c.fameMost,fame*c.fame),
                tax=c.mood[Mathf.Clamp(d.tax,0,c.mood.Length-1)],safe=Mathf.Min(c.safeMost,Forts(d)*c.perPost+d.guards*c.perGuard),feast=FolkDays-d.feast<c.partyLasts?c.feast:0,
                joined=own!=null,uneasy=own is {uneasy:true}};
            if(own==null && realms.Find(r=>r!=d && Array.Exists(r.folds,f=>f.home==way.home)) is {} other) l.other=other.name;
            return l;
        }
        internal Leaning LeaningOf(RealmData d,string home)=>Array.Find(Commune.families,w=>w.home==home) is {} way?LeaningOf(d,way):null;

        // LOGIC 9: support, land, goods, treasury, force, local leaders, order, allies. Not only soldiers and coins.
        internal Weight WeightOf(RealmData d)
        {
            var c=Commune;
            var w=new Weight{people=d.folds.Length*c.perFamily+Mathf.Min(c.playersMost,(d.mates.Length-1)*c.perPlayer),
                land=Mathf.Min(c.lotsMost,LotsOf(d).Count()*c.perLot)+Mathf.Min(c.fortsMost,Forts(d)*c.perFort),
                coins=Mathf.Min(c.coinsMost,d.coins/c.coinsPerPoint),force=d.guards*c.perMan,word=Helps(d,Trustee.Clerk)*c.word};
            foreach(var v in venues) if(v.At && Belongs(d,v)) w.trade+=c.perVenue+c.venueFame*v.Data.fame;
            w.trade=Mathf.Min(c.tradeMost,w.trade);
            float all=0;
            int leaders=0;
            foreach(var h in houses) if(Leads(h) && h.Rule.side==d.side) { leaders++; all+=Liked(d,h.Rule.id,out _); }
            w.leaders=c.leaders*all/Mathf.Max(1,leaders);
            if(d.folds.Length>0)
            {
                float mean=0;
                foreach(var f in d.folds) mean+=LeaningOf(d,f.home)?.Total ?? 0;
                w.order=Mathf.Clamp((mean/d.folds.Length-c.orderFrom)*c.order,0,c.orderMost);
            }
            if(Liked(d,Chief(Other(d.side)),out bool met)>=c.allyFrom && met) w.ally=c.ally;
            return w;
        }
        static Side Other(Side side)=>side==Side.Crown?Side.Host:Side.Crown;
        public Temper TemperOf(Side side)=>Commune.tempers[Neighbour.Mix("temper-"+Chief(side),worldSeed,36)%Commune.tempers.Length];
        // What he adds to the scales today. Chance never decides alone.
        float Humour(RealmData d,Bond wish)
        {
            var t=TemperOf(d.side);
            return (wish==Bond.Free?t.free:t.liberty)+Commune.chance*(Neighbour.Mix(d.id,worldSeed+FolkDays,9)%201/100f-1);
        }
        public float NeedFor(Bond wish)=>wish==Bond.Free?Commune.needFree:Commune.needLiberty;
        static Bond Wish(RealmData d)=>d.stage==Bond.Band?Bond.Liberty:Bond.Free;
        bool Governs(RealmData d)=>d.stage==Bond.Free && d.folds.Count(f=>HouseNamed(f.home) is {Rule:{side:Side.Host,army:false}})>=Commune.majority;

        // On a guest's computer only the news know it.
        bool Ruled(Fighter f)=>Visiting?MyRealm is {village:true}:RealmOf(f.Key) is {} d && Governs(d);

        // ------------------------------------------------------------ the news
        RealmNews[] RealmsFor(string key)=>realms.ConvertAll(d=>NewsOf(d,key)).ToArray();
        RealmNews NewsOf(RealmData d,string key)
        {
            var n=new RealmNews{id=d.id,name=d.name,color=d.color,lot=d.lot,stage=d.stage,side=d.side,head=d.mates[0].name,families=d.folds.Length,repelled=d.repelled,wrath=d.wrath,village=Governs(d),
                mine=Array.Exists(d.mates,m=>m.who==key),leads=d.Head==key,asked=Array.Exists(d.asks,m=>m.who==key),mates=Array.ConvertAll(d.mates,m=>m.name),lots=LotsOf(d).ToArray()};
            if(!n.mine) return n;
            n.asks=Array.ConvertAll(d.asks,m=>m.name);
            n.staff=Array.ConvertAll(d.staff,s=>NameOfHelper(d,s));
            n.real=Array.ConvertAll(d.mates,m=>Present(m.who));
            n.keeps=May(d,key,Trustee.Treasurer);
            n.commands=May(d,key,Trustee.Captain);
            n.coins=d.coins; n.tax=d.tax; n.guards=d.guards; n.tribute=d.tribute; n.debt=d.debt; n.price=d.price; n.offered=d.offered; n.feast=d.feast;
            n.talked=d.talked==FolkDays?1:0;
            n.left=LeftToTake(d);
            n.income=IncomeOf(d); n.wages=WagesOf(d);
            n.folk=Array.ConvertAll(Commune.families,w=>LeaningOf(d,w));
            n.weight=WeightOf(d);
            n.book=d.book;
            return n;
        }
        internal void Own(RealmNews[] list)
        {
            if(list==null || Array.Exists(list,r=>r==null || string.IsNullOrEmpty(r.id) || r.color<0 || !Enum.IsDefined(typeof(Bond),r.stage) || r.lots==null || r.mates==null || r.folk==null)) return;
            realmNews=list;
            realmRevision++;
        }
        public int RealmRevision=>realmRevision;

        // ------------------------------------------------------------ one door for all wishes
        public bool Govern(string sender,RealmAct act,string text="",int a=0,int b=0)
        {
            if(!Active || sender!=Owner) return false;
            if(Visiting) { if(!Link.Current) return false; Link.Current.AskRealm(act,text,a,b); return true; }
            bool ok=Govern(Hero,ties,act,text,a,b,out var note);
            if(note!=null) Report(note);
            return ok;
        }
        internal string ServeRealm(Visitor v,RealmAct act,string text,int a,int b)
        {
            if(!Enum.IsDefined(typeof(RealmAct),act)) return null;
            Govern(v.Fighter,v.Ties,act,text,a,b,out var note);
            return note;
        }
        bool Govern(Fighter f,Ties t,RealmAct act,string text,int a,int b,out string note)
        {
            var d=RealmOf(f.Key);
            note=act switch
            {
                RealmAct.Found=>Raise(f,d,text,a), RealmAct.Ask=>AskIn(f,d,text), RealmAct.Withdraw=>TakeBack(f), RealmAct.Join=>EnlistFree(f,d),
                _ when d==null=>"Спершу заснуйте громаду або пристаньте до чиєїсь",
                RealmAct.Leave=>Depart(f,d),
                RealmAct.Put=>Put(f,d,a),
                RealmAct.Levy or RealmAct.Take=>!May(d,f.Key,Trustee.Treasurer)?"Казною відають засновник і скарбник":act==RealmAct.Levy?SetTax(d,a):Draw(f,d,a),
                RealmAct.Hire or RealmAct.Dismiss or RealmAct.March=>!May(d,f.Key,Trustee.Captain)?"Вартою відають засновник і сотник":act==RealmAct.March?MarchOut(f,d,a):act==RealmAct.Hire?HireMan(d):SendAway(d),
                _ when d.Head!=f.Key=>"Це вирішує засновник громади",
                RealmAct.Admit=>Admit(d,a), RealmAct.Deny=>Deny(d,a), RealmAct.Expel=>Expel(d,a), RealmAct.Feast=>Feast(d), RealmAct.Appoint=>Appoint(d,a,b), RealmAct.Proclaim=>Declare(f,d), _=>null
            };
            // A star before the words means that it was done.
            bool ok=note!=null && note.StartsWith("*",StringComparison.Ordinal);
            if(!ok) return false;
            note=note.Length>1?note[1..]:null;
            realmRevision++;
            FolkRevision++;
            SaveSoon();
            return true;
        }
        void Record(RealmData d,string text,int coins=0)
        {
            var list=new List<Line>(d.book);
            list.Insert(0,new Line{day=Days,text=text,coins=coins});
            if(list.Count>Commune.book) list.RemoveRange(Commune.book,list.Count-Commune.book);
            d.book=list.ToArray();
        }
        // To everybody who belongs to it and is here.
        void Inform(RealmData d,string text,Fighter but=null) { foreach(var f in Fighters) if(f!=but && !f.Gone && Array.Exists(d.mates,m=>m.who==f.Key)) Say(f,text); }

        // ------------------------------------------------------------ the beginning, the people
        static string Named(string text,int most)
        {
            var clean=new string((text ?? "").Where(ch=>!char.IsControl(ch) && ch is not ('<' or '>')).Take(most).ToArray()).Trim();
            return clean.Length<3?null:clean;
        }
        // People follow a strong house, not a hut. The old yard has no levels and needs the coins only.
        string Unready(int lot)=>lot>=0 && HouseLevel(lot)<Commune.house?$"За хатиною люди не підуть. Потрібна {HouseName(Commune.house).ToLower()}, рівень {Commune.house}":null;
        public string FoundLock=>Unready(Here.lot);
        string Raise(Fighter f,RealmData d,string text,int color)
        {
            if(d!=null) return "Ви вже в громаді";
            int lot=LotOf(f);
            if(lot==Nowhere) return "Спершу оселіться: громаді потрібен двір";
            if(Unready(lot) is {} poor) return poor;
            if(realms.Count>=Commune.most) return "У цьому краї вже досить громад. Пристаньте до котроїсь";
            if(Named(text,Commune.name) is not {} name) return "Назва має бути довша";
            if(realms.Exists(r=>string.Equals(r.name,name,StringComparison.OrdinalIgnoreCase))) return "Така громада вже є";
            if((uint)color>=(uint)Commune.colors.Length) return null;
            if(!f.Bag.Take(Item.Coin,Commune.price)) return $"Прапор, книга й почастунок для краю коштують {Commune.price} монет";
            TakeBack(f);
            d=new RealmData{id="r"+worldSeed+"-"+(int)Seconds+"-"+realms.Count,name=name,color=color,lot=lot,side=f.Side,founded=Days,mates=new[]{new Mate{who=f.Key,name=CallName(f)}}};
            realms.Add(d);
            Record(d,"Зійшлися дворами й заснували громаду");
            Proclaim(f.Key,$"{CallName(f)} засновує громаду «{name}»");
            return "*Громаду засновано  •  тепер поговоріть із родинами, хто до вас пристане";
        }
        string AskIn(Fighter f,RealmData own,string id)
        {
            var d=realms.Find(r=>r.id==id);
            if(d==null || d==own) return null;
            if(own!=null && own.Head!=f.Key) return "За всю громаду просить лише засновник";
            if(own is {stage:not Bond.Band}) return "Громада з вольностями не може просто злитися з іншою";
            if(d.mates.Length+(own?.mates.Length ?? 1)>Commune.members) return "Там уже повно";
            if(Array.Exists(d.asks,m=>m.who==f.Key)) return "Ваше прохання вже чекає";
            TakeBack(f);
            d.asks=d.asks.Append(new Mate{who=f.Key,name=own==null?CallName(f):$"{CallName(f)} з громадою «{own.name}»"}).ToArray();
            foreach(var x in Fighters) if(x.Key==d.Head) Say(x,$"{CallName(f)} проситься до громади  •  K");
            return $"*Прохання подано  •  вирішує {d.mates[0].name}";
        }
        string TakeBack(Fighter f)
        {
            foreach(var r in realms) r.asks=Array.FindAll(r.asks,m=>m.who!=f.Key);
            return "*";
        }
        string Admit(RealmData d,int i)
        {
            if((uint)i>=(uint)d.asks.Length) return null;
            var m=d.asks[i];
            d.asks=Array.FindAll(d.asks,x=>x!=m);
            var old=RealmOf(m.who);
            if(old!=null && (old==d || old.Head!=m.who || old.stage!=Bond.Band)) return "*Прохання вже не чинне";
            var come=old?.mates ?? new[]{m};
            if(d.mates.Length+come.Length>Commune.members) return "У громаді вже повно";
            d.mates=d.mates.Concat(come).ToArray();
            foreach(var r in realms) if(r!=d) r.asks=Array.FindAll(r.asks,x=>!Array.Exists(come,c=>c.who==x.who));
            if(old!=null)
            {
                // Two become one: their treasury, their guards and their families come too.
                d.coins+=old.coins;
                d.guards=Mathf.Min(Commune.guards[(int)d.stage],d.guards+old.guards);
                d.folds=d.folds.Concat(old.folds).ToArray();
                Dissolve(old);
                Record(d,$"До нас увійшла громада «{old.name}»",old.coins);
                Proclaim("",$"Громада «{old.name}» увійшла до громади «{d.name}»");
            }
            else { Record(d,m.name+" пристає до громади"); Inform(d,$"{m.name}  •  тепер у громаді «{d.name}»"); }
            return "*";
        }
        string Deny(RealmData d,int i)
        {
            if((uint)i>=(uint)d.asks.Length) return null;
            var m=d.asks[i];
            d.asks=Array.FindAll(d.asks,x=>x!=m);
            foreach(var f in Fighters) if(f.Key==m.who) Say(f,$"Громада «{d.name}» поки не приймає");
            return "*";
        }
        string Expel(RealmData d,int i)
        {
            if(i<1 || i>=d.mates.Length) return null;
            var m=d.mates[i];
            foreach(var f in Fighters) if(f.Key==m.who) Say(f,$"Ви більше не в громаді «{d.name}»");
            Drop(d,m.who);
            Record(d,m.name+" більше не з нами");
            return "*";
        }
        string Depart(Fighter f,RealmData d)
        {
            if(war.stage!=March.Peace && (Joined(f) || war.realm==d.id || war.goal==Seat+d.id)) return "Під час походу громади не лишають";
            string name=d.name;
            if(d.mates.Length==1)
            {
                // The last one takes home what is left.
                int coins=d.coins;
                if(coins>0 && !f.Bag.Add(Item.Coin,coins)) return "Спершу звільніть місце для монет із казни";
                Dissolve(d);
                Proclaim("",$"Громади «{name}» більше немає");
                return "*";
            }
            Drop(d,f.Key);
            Record(d,CallName(f)+" іде з громади");
            Inform(d,$"{CallName(f)} іде з громади. Тепер її веде {d.mates[0].name}");
            return $"*Ви більше не в громаді «{name}»";
        }
        void Drop(RealmData d,string who)
        {
            bool head=d.Head==who;
            d.mates=Array.FindAll(d.mates,m=>m.who!=who);
            for(int i=0;i<d.staff.Length;i++) if(d.staff[i]==who) d.staff[i]="";
            if(!head || d.mates.Length==0) return;
            // The banner goes to the homestead of the next one. Whoever has no land leaves it where it was.
            foreach(var e in estates) if(HouseholdOf(e.Lot)==d.Head) d.lot=e.Lot;
            if(d.Head==Owner) d.lot=HomeLot;
        }
        void Dissolve(RealmData d)
        {
            Forsake(d);
            realms.Remove(d);
            realmRevision++;
        }
        // The posts go back to those whose road it is.
        void Forsake(RealmData d)
        {
            foreach(var p in war.posts) if(p.realm==d.id) { p.side=d.side; p.realm=""; }
            warRevision++;
        }

        // ------------------------------------------------------------ the treasury
        int IncomeOf(RealmData d)=>Mathf.RoundToInt(d.folds.Length*Commune.tax[Mathf.Clamp(d.tax,0,Commune.tax.Length-1)]*(1+Commune.income*Helps(d,Trustee.Treasurer)))+(Governs(d)?Commune.village:0);
        int WagesOf(RealmData d)=>Mathf.RoundToInt(d.guards*Commune.wage*(1-Commune.thrift*Helps(d,Trustee.Captain)));
        int LeftToTake(RealmData d)=>Mathf.Min(d.coins,Commune.takeMost-(d.takenDay==FolkDays?d.taken:0));
        string SetTax(RealmData d,int tax)
        {
            if((uint)tax>=(uint)Commune.tax.Length || tax==d.tax) return null;
            d.tax=tax;
            Record(d,tax==0?"Внесків більше не беремо":$"Внесок із родини: {Commune.tax[tax]} на день");
            return "*";
        }
        string Put(Fighter f,RealmData d,int n)
        {
            n=Mathf.Min(n,f.Bag[Item.Coin]);
            if(n<=0 || !f.Bag.Take(Item.Coin,n)) return "Немає монет";
            d.coins+=n;
            Record(d,CallName(f)+" дає до казни",n);
            Inform(d,$"{CallName(f)} дає до казни {n} монет",f);
            return $"*До казни  •  +{n}";
        }
        string Draw(Fighter f,RealmData d,int n)
        {
            n=Mathf.Min(n,LeftToTake(d));
            if(n<=0) return d.coins==0?"Казна порожня":$"Не більше {Commune.takeMost} монет на день";
            if(!f.Bag.Add(Item.Coin,n)) return "Немає місця для монет";
            if(d.takenDay!=FolkDays) { d.takenDay=FolkDays; d.taken=0; }
            d.taken+=n;
            d.coins-=n;
            Record(d,CallName(f)+" бере з казни",-n);
            Inform(d,$"{CallName(f)} бере з казни {n} монет",f);
            return $"*З казни  •  {n}";
        }
        string HireMan(RealmData d)
        {
            int most=Commune.guards[(int)d.stage];
            if(d.guards>=most) return $"Поки що можна тримати не більше {most} вартових";
            if(d.coins<Commune.hire) return $"У казні бракує монет, вартовий коштує {Commune.hire}";
            d.coins-=Commune.hire;
            d.guards++;
            Record(d,"Узяли вартового",-Commune.hire);
            Restaff(d);
            return $"*Вартових  •  {d.guards}";
        }
        string SendAway(RealmData d)
        {
            if(d.guards<=0) return null;
            if(war.stage!=March.Peace && (war.realm==d.id || war.goal==Seat+d.id)) return "Не під час походу";
            d.guards--;
            Record(d,"Відпустили вартового");
            Restaff(d);
            return $"*Вартових  •  {d.guards}";
        }
        // The men by the banner are counted anew.
        void Restaff(RealmData d) { if(watchAt?.id==Seat+d.id && war.stage is March.Peace or March.Called) { foreach(var t in guards) if(t.Alive) t.Vanish(); guards.Clear(); watchAt=null; } }
        string Feast(RealmData d)
        {
            if(FolkDays-d.feast<Commune.partyRest) return "Люди ще не забули минулого свята";
            if(d.coins<Commune.party) return $"На гостину треба {Commune.party} монет із казни";
            d.coins-=Commune.party;
            d.feast=FolkDays;
            Record(d,"Гостина для всіх родин",-Commune.party);
            Proclaim("",$"Громада «{d.name}» запрошує всіх на гостину");
            return "*";
        }
        // Players come first in the list, then the elders of the families that have joined.
        public string[] HelpersFor(RealmNews r)
        {
            var list=new List<string>(r.mates);
            foreach(var l in r.folk) if(l.joined) list.Add(Elder(l.home));
            return list.ToArray();
        }
        string Appoint(RealmData d,int post,int who)
        {
            if((uint)post>=(uint)d.staff.Length) return null;
            string key="";
            if(who>=0)
            {
                var joined=Array.FindAll(Commune.families,w=>Array.Exists(d.folds,f=>f.home==w.home));
                if(who<d.mates.Length) key=d.mates[who].who; else if(who-d.mates.Length<joined.Length) key=Lent+joined[who-d.mates.Length].home; else return null;
            }
            for(int i=0;i<d.staff.Length;i++) if(key!="" && d.staff[i]==key) d.staff[i]="";
            d.staff[post]=key;
            if(key!="")
            {
                string name=NameOfHelper(d,key);
                Record(d,$"{name}: {Labels.Name((Trustee)post).ToLower()}");
                Inform(d,$"{Labels.Name((Trustee)post)} громади  •  {name}");
            }
            return "*";
        }

        // ------------------------------------------------------------ a family decides
        string Invite(Fighter f,FolkHouse h,Neighbour n,Ties t,out bool ok)
        {
            ok=false;
            if(RealmOf(f.Key) is not {} d) return "Спершу заснуйте громаду або пристаньте до чиєїсь  •  K";
            if(LeaningOf(d,h.Rule.id) is not {} l) return "Вони служать своїй стороні й до громад не пристають";
            int roll=FolkDays+t.tale++;
            if(l.joined) { t.Hear(n.called,RealmTalk.Of(h.Rule.id,RealmTalk.Word.Granted,roll)); return "Ця родина вже з вами"; }
            if(l.other!="") return $"Ця родина вже в громаді «{l.other}»";
            if(l.Total<Commune.joins)
            {
                var way=Array.Find(Commune.families,w=>w.home==h.Rule.id);
                t.Hear(n.called,l.plea>0?"Прохання наше ви почули. Та ще мало вас знаємо, заходьте частіше.":way.words+".");
                return $"Підтримка {l.Total:0} зі 100, потрібно {Commune.joins:0}";
            }
            d.folds=d.folds.Append(new Fold{home=h.Rule.id,day=Days}).ToArray();
            Record(d,h.Rule.name+" пристають до громади");
            t.Hear(n.called,RealmTalk.Of(h.Rule.id,RealmTalk.Word.Joins,roll));
            Inform(d,$"{h.Rule.name} пристають до громади «{d.name}»",f);
            Deed(f,Course.Diplomacy,2);
            if(Governs(d)) Proclaim("",$"Криничне піднімає прапор громади «{d.name}»");
            realmRevision++;
            FolkRevision++;
            ok=true;
            return $"{h.Rule.name} тепер із вами  •  родин {d.folds.Length} з {Commune.families.Length}";
        }

        // ------------------------------------------------------------ before the ruler
        // What is weakest, compared with what could be there.
        string Weakest(RealmData d)
        {
            var w=WeightOf(d);
            var c=Commune;
            var list=new (string,float)[]
            {
                ("бракує людей: хай пристане більше родин",w.people/(c.perFamily*c.families.Length)), ("бракує варти",w.force/(c.perMan*c.guards[2])), ("казна замала",w.coins/c.coinsMost),
                ("немає доброї торгівлі, шинку чи школи",w.trade/c.tradeMost), ("керівники вас іще мало знають",w.leaders/(c.leaders*100)), ("у громаді мало ладу, родини вагаються",w.order/c.orderMost)
            };
            return list.OrderBy(x=>x.Item2).First().Item1;
        }
        string Treat(Fighter f,FolkHouse h,Neighbour n,Ties t,out bool ok)
        {
            ok=false;
            var c=Commune;
            if(RealmOf(f.Key) is not {} d) return "Спершу заснуйте громаду  •  K";
            if(h.Rule.id!=Chief(d.side)) return "Ця громада на іншій землі. Говоріть із тим, чия вона";
            if(!May(d,f.Key,Trustee.Clerk)) return "Від громади говорять засновник і писар";
            if(!Works(h)) return $"Приймає з {h.Rule.opens:0}:00 до {h.Rule.closes%24:0}:00";
            if(d.stage==Bond.Free && !d.wrath) return "Вашу землю вже визнано вільною";
            if(war.stage!=March.Peace && war.goal==Seat+d.id) return "Загін уже в поході. Зараз не до розмов";
            if(d.price>=0) return "Відповідь уже є. Приймайте умови або відмовтеся";
            if(d.talked==FolkDays) return "Сьогодні про це вже говорили. Приходьте завтра";
            d.talked=FolkDays;
            var wish=Wish(d);
            float margin=WeightOf(d).Total+Humour(d,wish)-NeedFor(wish)-(d.wrath?c.breach*.4f:0);
            int roll=FolkDays+d.founded;
            realmRevision++;
            FolkRevision++;
            SaveSoon();
            Deed(f,Course.Diplomacy,2);
            if(margin>=0)
            {
                bool ample=margin>=c.ample;
                d.offered=wish;
                d.price=wish==Bond.Free?ample?c.ransomLow:c.ransom:ample?c.tributeLow:c.tribute;
                t.Hear(n.called,wish==Bond.Free?$"Є про що говорити. Хочу {d.price} монет за землю, і вона ваша.":$"Вольності дам, а данина буде {d.price} монет на день. Згода?");
                ok=true;
                return "Вам пропонують умови";
            }
            string why=Weakest(d);
            if(margin>=-c.close)
            {
                t.Hear(n.called,RealmTalk.Of(d.side,RealmTalk.Answer.Later,roll));
                ok=true;
                return "Ще не час: "+why;
            }
            Warm(RegardOf(t,h.Rule.id),-c.offence);
            t.Hear(n.called,"Відмовляю. Ще зарано про таке говорити.");
            ok=true;
            return "Відмова: "+why;
        }
        string Settle(Fighter f,FolkHouse h,Neighbour n,Ties t,bool agree,out bool ok)
        {
            ok=false;
            if(RealmOf(f.Key) is not {} d || h.Rule.id!=Chief(d.side) || d.price<0) return null;
            if(!May(d,f.Key,Trustee.Clerk)) return "Від громади говорять засновник і писар";
            int roll=FolkDays+d.founded;
            if(!agree)
            {
                d.price=-1;
                realmRevision++;
                t.Hear(n.called,"Що ж. Захочете, приходьте ще.");
                ok=true;
                return null;
            }
            if(d.offered==Bond.Free)
            {
                if(d.coins<d.price) return $"У казні {d.coins} монет, потрібно {d.price}";
                d.coins-=d.price;
                Record(d,"Нашу землю визнано вільною",-d.price);
                Acknowledge(d);
            }
            else
            {
                d.stage=Bond.Liberty;
                d.tribute=d.price;
                d.debt=0;
                Record(d,$"Дістали вольності. Данина {d.price} на день");
                Proclaim("",$"Громада «{d.name}» дістала вольності  •  {Labels.Name(d.side)}");
            }
            d.price=-1;
            t.Hear(n.called,RealmTalk.Of(d.side,d.stage==Bond.Free?RealmTalk.Answer.Free:RealmTalk.Answer.Tribute,roll));
            realmRevision++;
            FolkRevision++;
            ok=true;
            return d.stage==Bond.Free?"Ваша земля вільна":$"Вольності ваші  •  вартових можна тримати {Commune.guards[(int)d.stage]}";
        }
        void Acknowledge(RealmData d)
        {
            d.stage=Bond.Free;
            d.wrath=false;
            d.tribute=d.debt=d.repelled=0;
            d.price=-1;
            Proclaim("",$"Землю громади «{d.name}» визнано вільною");
            if(Governs(d)) Proclaim("",$"Криничне піднімає прапор громади «{d.name}»");
        }

        // ------------------------------------------------------------ without his consent
        string Declare(Fighter f,RealmData d)
        {
            var c=Commune;
            if(d.stage==Bond.Free) return "Ваша земля вже вільна";
            if(d.folds.Length<c.bold) return $"Замало людей: потрібно {c.bold} родини";
            if(d.guards<c.boldGuards) return $"Замало варти: потрібно {c.boldGuards} вартових";
            d.stage=Bond.Free;
            d.wrath=true;
            d.tribute=d.debt=d.repelled=0;
            d.price=-1;
            foreach(var m in d.mates)
            {
                foreach(var h in houses) if(Leads(h) && h.Rule.side==d.side && RegardOf(m.who,h.Rule.id) is {} r) Warm(r,-c.breach);
                // Whoever serves the ruler cannot stand against him.
                if(ranks.Find(x=>x.holder==m.who && SideOf(Named(x.id))==d.side) is {} held) { Proclaim(m.who,$"{held.name}  •  більше не {Named(held.id).name.ToLower()}"); Deputize(held,Named(held.id)); }
            }
            Record(d,"Своєю волею проголосили землю вільною");
            Proclaim("",$"Громада «{d.name}» проголосила землю вільною");
            Inform(d,RealmTalk.Of(d.side,RealmTalk.Answer.Anger,FolkDays));
            // They come soon.
            if(war.stage==March.Peace) war.next=Math.Min(war.next,Seconds+5*3600);
            return "*";
        }
        // The next community whose ruler is on his way. Nobody is attacked while all its people are away.
        RealmData Rebel()=>realms.Find(d=>d.wrath && Array.Exists(d.mates,m=>Present(m.who)));
        void Fallen(RealmData d)
        {
            int lost=Mathf.FloorToInt(d.coins*Commune.loss);
            d.coins-=lost;
            d.stage=Bond.Band;
            d.wrath=false;
            d.guards=d.tribute=d.debt=d.repelled=0;
            d.price=-1;
            foreach(var x in d.folds) x.uneasy=true;
            Forsake(d);
            Record(d,"Після поразки спустили прапор",-lost);
            Proclaim("",$"Прапор громади «{d.name}» спущено");
            realmRevision++;
        }
        void Repelled(RealmData d)
        {
            d.repelled++;
            Record(d,$"Відбили похід, {d.repelled} з {Commune.stands}");
            if(d.repelled>=Commune.stands)
            {
                foreach(var m in d.mates) if(RegardOf(m.who,Chief(d.side)) is {} r) Warm(r,Commune.breach*.6f);
                Record(d,"Уклали мир. Нашу землю визнано вільною");
                Inform(d,RealmTalk.Of(d.side,RealmTalk.Answer.Peace,FolkDays));
                Acknowledge(d);
            }
            else Inform(d,"Прапор устояв. Вони ще прийдуть, готуйтеся");
            realmRevision++;
        }

        // ------------------------------------------------------------ a campaign of their own
        string MarchOut(Fighter f,RealmData d,int goal)
        {
            if(d.stage!=Bond.Free) return "Свої походи має лише вільна громада";
            if((uint)goal>=(uint)War.posts.Length) return null;
            if(PostOf(War.posts[goal]) is {side:Side.Free} p && p.realm==d.id) return "Ця застава вже ваша";
            if(d.guards<Commune.marchFrom) return $"Для походу треба хоч {Commune.marchFrom} вартових";
            if(Unready() is {} no) return no;
            no=Call(Side.Free,War.posts[goal],f,d.id);
            return no ?? $"*Збір о {ClockOf(war.at)} коло вашого прапора";
        }
        string EnlistFree(Fighter f,RealmData d)
        {
            if(d==null || war.side!=Side.Free || war.realm!=d.id) return "Зараз ваша громада нікуди не йде";
            var text=Enlist(f,out bool ok);
            return ok?"*"+text:text;
        }

        // ------------------------------------------------------------ a new day
        void RealmDawn()
        {
            foreach(var d in realms.ToArray())
            {
                int income=IncomeOf(d), wages=WagesOf(d), before=d.coins;
                // The families pay first, then those are paid who guard, then the ruler.
                d.coins+=income;
                int gone=0;
                while(d.guards>0 && WagesOf(d)>d.coins) { d.guards--; gone++; }
                d.coins-=WagesOf(d);
                if(gone>0) { Record(d,$"Немає чим платити. Пішло вартових: {gone}"); Inform(d,"У казні бракує на платню, варта розходиться"); Restaff(d); }
                if(d.tribute>0)
                {
                    if(d.coins>=d.tribute) { d.coins-=d.tribute; d.debt=0; }
                    else if(++d.debt>=Commune.patience)
                    {
                        d.stage=Bond.Band;
                        d.tribute=d.debt=0;
                        while(d.guards>Commune.guards[0]) d.guards--;
                        Record(d,"Данини не сплатили. Вольностей більше немає");
                        Proclaim("",$"Громада «{d.name}» втратила вольності: данину не сплачено");
                        Restaff(d);
                    }
                    else { Record(d,"Данини не сплатили. Чекають до завтра"); Inform(d,"У казні бракує на данину. Ще один такий день, і вольності заберуть"); }
                }
                if(d.coins!=before) Record(d,$"День: внески {income}, варта {wages}"+(d.tribute>0?$", данина {d.tribute}":""),d.coins-before);
                foreach(var x in d.folds.ToArray())
                {
                    if(LeaningOf(d,x.home) is not {} l || l.Total>=Commune.leaves) { x.uneasy=false; continue; }
                    string name=HouseNamed(x.home)?.Rule.name ?? x.home;
                    if(!x.uneasy) { x.uneasy=true; Inform(d,$"{name} вагаються: підтримка {l.Total:0}. Поговоріть із ними"); continue; }
                    d.folds=Array.FindAll(d.folds,o=>o!=x);
                    for(int i=0;i<d.staff.Length;i++) if(d.staff[i]==Lent+x.home) d.staff[i]="";
                    Record(d,name+" виходять із громади");
                    Inform(d,$"{name}: «{RealmTalk.Of(x.home,RealmTalk.Word.Leaves,FolkDays)}»");
                }
            }
            if(realms.Count>0) realmRevision++;
        }

        // ------------------------------------------------------------ the file
        RealmData[] CaptureRealms()=>realms.ToArray();
        void RestoreRealms(RealmData[] list)
        {
            realms.Clear();
            seats.Clear();
            if(list!=null) realms.AddRange(list);
            realmRevision++;
        }
        // A post cannot belong to somebody who is not there.
        void Orphans() { foreach(var p in war.posts) if(p.side==Side.Free && !realms.Exists(r=>r.id==p.realm)) { p.side=PostNamed(p.id).side; p.realm=""; } }
        internal static bool Fine(RealmData[] list)
        {
            if(list==null || !Array.TrueForAll(list,r=>r!=null && r.Good())) return false;
            var seen=new HashSet<string>();
            foreach(var r in list) { if(!seen.Add(r.id)) return false; foreach(var m in r.mates) if(!seen.Add("m "+m.who)) return false; foreach(var f in r.folds) if(!seen.Add("f "+f.home)) return false; }
            return true;
        }
    }
}
