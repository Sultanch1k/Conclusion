using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Conclusion.World
{
    public enum Boon { None, Brisk, Hand, Legs }
    public enum FirmAct { Use, Buy, Collect, Supply, Repair, Fee, Price, Return, Ride }

    // A place of business by the road: a bath, a coffee house, a tavern. It serves whoever comes and may be bought.
    [Serializable] public sealed class Firm
    {
        public string id="", name="", keeper="", serves="", gain="", breaks="";
        public Vector2 at;
        public float turn;
        public Side side;
        [Tooltip("What it costs, what one visit costs, how many come in a day")] public int price=2400, fee=20, guests=14;
        [Tooltip("What it needs for a day of work")] public Item need=Item.Wood; public int daily=3;
        [Tooltip("What puts it right when it breaks")] public Price[] mend={};
        // What a visit does.
        public Boon boon; public float hours; public bool heals, feeds, rests, station;
        public Item takes=Item.Count, gives=Item.Count; public int takesN, givesN;
    }
    // Ours [ПРОПОЗИЦІЯ]: numbers are a [ТЕСТ].
    [Serializable] public sealed class FirmRules
    {
        public Firm[] places=
        {
            new(){id="Banya",name="Царська лазня",keeper="Параска",side=Side.Tsar,at=new(112,280),turn=180,price=2800,fee=24,guests=16,need=Item.Wood,daily=5,mend=new Price[]{new(Item.Stone,8),new(Item.Brick,4)},breaks="тріснула піч-кам’янка",
                heals=true,rests=true,hours=12,serves="Попаритися й випити меду",gain="здоров’я повне, праця +35% на 12 годин"},
            new(){id="YamTsar",name="Ямський двір",keeper="Потап",side=Side.Tsar,at=new(-44,274),turn=0,price=2200,fee=20,guests=12,need=Item.Grain,daily=6,mend=new Price[]{new(Item.Board,8),new(Item.Nails,6)},breaks="зламалося колесо воза",station=true,serves="Найняти візника",gain="швидка дорога до будь-якої станції"},
            new(){id="Kavyarnia",name="Ханська кав’ярня",keeper="Селім",side=Side.Khan,at=new(-46,-270),turn=180,price=3000,fee=26,guests=16,need=Item.Coal,daily=3,mend=new Price[]{new(Item.Clay,10),new(Item.Ingot,1)},breaks="прогоріла жаровня",
                boon=Boon.Brisk,hours=10,serves="Випити кави по-кримськи",gain="бадьорість: праця +20% на 10 годин"},
            new(){id="Archery",name="Ханське стрільбище",keeper="Осман",side=Side.Khan,at=new(-106,-278),turn=180,price=2400,fee=28,guests=11,need=Item.Hemp,daily=2,mend=new Price[]{new(Item.Board,6),new(Item.Hemp,4)},breaks="розбиті щити мішеней",
                boon=Boon.Hand,hours=10,gives=Item.Arrow,givesN=10,serves="Постріляти з майстром",gain="удари й постріли +12% на 10 годин і 10 стріл"},
            new(){id="YamKhan",name="Караван-сарай",keeper="Рустем",side=Side.Khan,at=new(54,-270),turn=0,price=2600,fee=20,guests=14,need=Item.Grain,daily=6,mend=new Price[]{new(Item.Stone,10),new(Item.Leather,2)},breaks="обвалилася криниця",station=true,serves="Поїхати з караваном",gain="швидка дорога до будь-якої станції"},
            new(){id="Fence",name="Фехтувальна зала",keeper="Казимир",side=Side.Crown,at=new(-200,26),turn=0,price=3200,fee=32,guests=12,need=Item.Ingot,daily=1,mend=new Price[]{new(Item.Board,10),new(Item.Nails,8)},breaks="проламалася підлога",
                boon=Boon.Hand,hours=12,serves="Урок шаблі",gain="удари й постріли +12% на 12 годин"},
            new(){id="Barber",name="Цирульня",keeper="Матей",side=Side.Crown,at=new(-206,-8),turn=180,price=2000,fee=22,guests=12,need=Item.Hemp,daily=2,mend=new Price[]{new(Item.Glass,2),new(Item.Board,4)},breaks="побилося дзеркало",
                heals=true,gives=Item.Bandage,givesN=1,serves="Підстригтися й полікуватися",gain="здоров’я повне й бинт у дорогу"},
            new(){id="YamCrown",name="Поштова станція",keeper="Войцех",side=Side.Crown,at=new(-262,66),turn=90,price=2200,fee=20,guests=12,need=Item.Grain,daily=6,mend=new Price[]{new(Item.Board,8),new(Item.Leather,2)},breaks="порвалася упряж",station=true,serves="Найняти поштову бричку",gain="швидка дорога до будь-якої станції"},
            new(){id="Shynok",name="Козацький шинок",keeper="Солоха",side=Side.Free,at=new(124,-236),turn=270,price=2800,fee=22,guests=18,need=Item.Beer,daily=3,mend=new Price[]{new(Item.Board,10),new(Item.Nails,4)},breaks="у бійці потрощили лави",
                boon=Boon.Legs,feeds=true,hours=10,serves="Погуляти з козаками",gain="ситість повна, ноги самі несуть: біг +10% на 10 годин"},
            new(){id="Smoke",name="Дніпровська коптильня",keeper="Мусій",side=Side.Free,at=new(124,-206),turn=270,price=1800,fee=10,guests=20,need=Item.Wood,daily=4,mend=new Price[]{new(Item.Clay,8),new(Item.Stone,4)},breaks="завалився димар",
                takes=Item.Fish,takesN=3,gives=Item.FriedFish,givesN=5,serves="Закоптити улов",gain="3 риби стають 5 готовими"},
            new(){id="YamSich",name="Перевіз Січі",keeper="Каленик",side=Side.Free,at=new(154,-262),turn=90,price=2200,fee=20,guests=12,need=Item.Hemp,daily=2,mend=new Price[]{new(Item.Board,10),new(Item.Hemp,4)},breaks="протекла чайка",station=true,serves="Поїхати з перевізником",gain="швидка дорога до будь-якої станції"},
            new(){id="Bakery",name="Монастирська проскурня",keeper="Феодосій",side=Side.Host,at=new(280,46),turn=90,price=2200,fee=14,guests=18,need=Item.Grain,daily=8,mend=new Price[]{new(Item.Brick,6),new(Item.Clay,6)},breaks="потріскалася піч",
                feeds=true,gives=Item.Food,givesN=4,serves="Пообідати свіжим хлібом",gain="ситість повна й 4 їжі в дорогу"},
            new(){id="Hunters",name="Мисливський двір",keeper="Северин",side=Side.Host,at=new(-140,-92),turn=270,price=2400,fee=20,guests=11,need=Item.Hide,daily=1,mend=new Price[]{new(Item.Oak,2),new(Item.Leather,2)},breaks="розбіглися гончаки",
                boon=Boon.Legs,hours=12,gives=Item.Arrow,givesN=10,serves="Піти з ловчими",gain="біг +10% на 12 годин і 10 стріл"},
            new(){id="YamHost",name="Полкова станція",keeper="Роман",side=Side.Host,at=new(62,-8),turn=180,price=2400,fee=20,guests=14,need=Item.Grain,daily=6,mend=new Price[]{new(Item.Board,8),new(Item.Nails,6)},breaks="захромав коник",station=true,serves="Найняти візника",gain="швидка дорога до будь-якої станції"}
        };
        [Tooltip("How many one person may have")] public int most=3;
        [Tooltip("In a foreign country it costs so much more")] public float foreign=1.4f;
        [Tooltip("What the old owner gives back, how many days of money and goods it holds")] public float back=.6f; public int days=4, store=6;
        [Tooltip("The part that comes without goods, and the least tax")] public float bare=.35f; public int tax=10;
        [Tooltip("How likely it breaks in a day, and what a stranger gets for the repair")] public float wear=.12f; public int thanks=90;
        [Tooltip("Coins for a hundred metres with the post")] public float mile=6;
        public float brisk=.20f, hand=1.12f, legs=1.10f, steam=.35f;
        public static readonly float[] dear={.7f,1,1.5f}, crowd={1.25f,1,.6f}, asks={0,1,1.5f,2};
        public static readonly string[] fees={"дешево","звичайно","дорого"};
    }

    [Serializable] public sealed class FirmData { public string id="", who="", name=""; public int day, till, stock, fee=1, ask, taxed, treat; public bool broken; }
    [Serializable] public sealed class BoonData { public string who=""; public Boon kind; public double until; }
    [Serializable] public sealed class DueData { public string who=""; public int coins; }
    [Serializable] public sealed class FirmsData
    {
        public FirmData[] firms={}; public BoonData[] boons={}; public DueData[] dues={}; public HorseSale[] sales={}; public HorseData[] loose={}; public HorseLot[] lots={}; public HorseBest[] bests={}; public int[] numbers={};
        public HorseAuction auction=new(); public HorseStory[] stories={}; public HorseFame[] fames={}; public double nextLegend; public GameCall[] calls={}; public TrackData track=new(); public string lastLegend=""; public WishData[] wishes={}; public double nextWish; public RelicData[] relics={}; public int horseId; public MaceMark[] maces={}; public WonderData wonder=new();
        public HorseOffer[] offers={}; public HorseDeal[] deals={}; public HorseRent[] rents={}; public Plate59[] plates={}; public Royal59Data[] royals={}; public int dealId;
        // The salt of the places where old things lie: no guest ever hears it. And what was given to the country.
        public int salt; public CaseGift[] gifts={};
        // The signs of the yards, the orders for paint and the purse of the cities.
        public DyeSign[] dyeSigns={}; public DyeOrder[] dyeOrders={}; public int dyeId; public DyePurse dyePurse=new();
        internal bool Fine()=>firms!=null && boons!=null && dues!=null && Array.TrueForAll(firms,f=>f!=null && f.id!=null && f.who!=null && f.name!=null && f.till>=0 && f.stock>=0 && (uint)f.fee<3 && (uint)f.ask<4) &&
            Array.TrueForAll(boons,b=>b!=null && b.who!=null && !double.IsNaN(b.until)) && Array.TrueForAll(dues,d=>d!=null && d.who!=null && d.coins>=0);
    }

    public sealed partial class HamletServer
    {
        public FirmRules Firms=>farm.firms;
        FirmsData firmLand=new();
        float firmLook;

        public Firm FirmOf(Neighbour n)=>n && !string.IsNullOrEmpty(n.called)?Array.Find(Firms.places,p=>p.keeper==n.called):null;
        public FirmData StateOf(Firm p)
        {
            if(Array.Find(firmLand.firms,d=>d.id==p.id) is {} d) return d;
            d=new FirmData{id=p.id,day=FolkDays,stock=p.daily*2};
            Array.Resize(ref firmLand.firms,firmLand.firms.Length+1);
            return firmLand.firms[^1]=d;
        }
        public Vector3 SpotOf(Firm p)=>p.keeper=="" && AddressOf(p) is {} home?Grounded(home.gate):Grounded(p.at+Turned(p.turn)*5);
        static Vector2 Turned(float yaw)=>new(-Mathf.Sin(yaw*Mathf.Deg2Rad),-Mathf.Cos(yaw*Mathf.Deg2Rad));
        public bool Mine(FirmData d)=>d.who!="" ?d.who==Myself:Visiting && d.name==Self2;
        const string Self2="\u0001";
        public int FeeOf(Firm p)=>Mathf.RoundToInt(p.fee*FirmRules.dear[StateOf(p).fee]);
        public int PriceOf(Firm p) { var d=StateOf(p); return Mathf.RoundToInt(p.price*(d.name!=""?FirmRules.asks[d.ask]:p.side==MySide?1:Firms.foreign)); }
        int PriceFor(Fighter f,Firm p) { var d=StateOf(p); return Mathf.RoundToInt(p.price*(d.who!=""?FirmRules.asks[d.ask]:p.side==Flag(f)?1:Firms.foreign)); }
        public int RideCost(Firm from,Firm to)=>FeeOf(from)+Mathf.RoundToInt(Vector2.Distance(from.at,to.at)/100*Firms.mile);
        public int TaxOf(Firm p)=>Mathf.Max(Firms.tax,TaxAt(StateOf(p.side)));
        // What a whole day brings after the tax.
        public int DayOf(Firm p) { var d=StateOf(p); return Mathf.RoundToInt(p.guests*FirmRules.crowd[d.fee]*FeeOf(p)*(d.broken?0:d.stock>=p.daily?1:Firms.bare)*(100-TaxOf(p))/100); }

        // ------------------------------------------------------------ what a visit leaves behind
        double BoonUntil(string who,Boon b)=>Array.Find(firmLand.boons,x=>x.who==who && x.kind==b)?.until ?? 0;
        bool Has(Fighter f,Boon b)=>Seconds<BoonUntil(f==Hero?Myself:f.Key,b);
        public string BoonNote()
        {
            var parts=new List<string>();
            foreach(var (b,name) in new[]{(Boon.Brisk,"бадьорість"),(Boon.Hand,"вправна рука"),(Boon.Legs,"легкі ноги")}) if(BoonUntil(Myself,b) is var u && u>Seconds) parts.Add($"{name} ще {Eta(u-Seconds)}");
            return string.Join("  •  ",parts);
        }
        internal float Swift(Fighter f)=>Has(f,Boon.Legs)?Firms.legs:1;

        // ------------------------------------------------------------ the file and the letters
        FirmsData FirmsFor(string who)
        {
            var d=JsonUtility.FromJson<FirmsData>(JsonUtility.ToJson(firmLand));
            if(who==null) { d.loose=loose.ToArray(); return d; }
            // Nobody learns another one's key, only his name.
            foreach(var f in d.firms) { if(f.who!="" && f.who==who) f.name=Self2; f.who=""; }
            d.boons=d.boons.Where(b=>b.who==who).ToArray(); foreach(var b in d.boons) b.who="";
            d.dues=Array.Empty<DueData>(); d.loose=Array.Empty<HorseData>(); d.numbers=Array.Empty<int>();
            if(d.auction.who!="" && d.auction.who==who) d.auction.name=Self2; d.auction.who="";
            foreach(var c in d.calls) { if(c.who==who) c.name=Self2; c.who=""; }
            d.track.bets=d.track.bets.Where(b=>b.who==who).ToArray(); foreach(var b in d.track.bets) b.who="";
            foreach(var l in d.lots) { if(l.who!="" && l.who==who) l.name=Self2; l.who=""; }
            Hide59(d,who); d.salt=0; HideDyes(d,who); HideWonder(d);
            foreach(var r in d.relics) { if(r.who!="" && r.who==who) r.name=Self2; r.who=""; r.at=default; r.seen=0; }
            foreach(var w in d.wishes) { if(w.who!="" && w.who==who) w.name=Self2; w.who=""; }
            return d;
        }
        void RestoreFirms(FirmsData d)
        {
            firmLand=d!=null && d.Fine()?d:new FirmsData();
            firmLand.sales=Array.FindAll(firmLand.sales ?? Array.Empty<HorseSale>(),x=>x!=null && x.line!=null);
            firmLand.lots=Array.FindAll(firmLand.lots ?? Array.Empty<HorseLot>(),x=>x?.horse!=null && x.who!=null && x.name!=null && x.price>0 && Horses.Of(x.horse.line)!=null);
            firmLand.bests=Array.FindAll(firmLand.bests ?? Array.Empty<HorseBest>(),x=>x!=null && x.time>0 && (uint)x.course<(uint)HorseRoads.courses.Length && x.rank is >=0 and <9);
            // The three old classes of the board are the first, the third and the sixth of the new ones.
            foreach(var x in firmLand.bests) if(x.v<59) { x.rank=x.rank switch { 0=>1, 1=>3, 2=>6, _=>x.rank }; x.v=59; }
            firmLand.numbers??=Array.Empty<int>();
            firmLand.auction??=new HorseAuction(); if(Horses.Of(firmLand.auction.line) is not {Legend:true} || double.IsNaN(firmLand.auction.until) || firmLand.auction.price<1) firmLand.auction=new HorseAuction();
            firmLand.stories=Array.FindAll(firmLand.stories ?? Array.Empty<HorseStory>(),x=>x?.owner!=null && x.past!=null && Horses.Of(x.line)!=null);
            firmLand.fames=Array.FindAll(firmLand.fames ?? Array.Empty<HorseFame>(),x=>x?.horse!=null && x.owner!=null && Horses.Of(x.line)!=null);
            if(double.IsNaN(firmLand.nextLegend)) firmLand.nextLegend=0; firmLand.lastLegend??="";
            firmLand.relics=SoundRelics(firmLand.relics); SoundDyes(firmLand); firmLand.gifts=Array.FindAll(firmLand.gifts ?? Array.Empty<CaseGift>(),g=>g?.name!=null && (uint)g.no<(uint)CaseBook60.all.Length);
            firmLand.maces=Array.FindAll(firmLand.maces ?? Array.Empty<MaceMark>(),x=>x?.name!=null && x.who!=null && x.score is >=0 and <=100); RestoreWonder();
            RestoreGames(); RestoreWishes(); RestoreDeals();
            if(!Visiting) runs.Clear();
            loose.Clear();
            if(!Visiting) loose.AddRange(new StableData{horses=firmLand.loose}.Sound(Horses).horses);
            firmLand.loose=Array.Empty<HorseData>();
        }

        // ------------------------------------------------------------ a day of business
        void FirmTick()
        {
            if(Time.time<firmLook) return;
            firmLook=Time.time+1;
            foreach(var due in firmLand.dues) if(due.coins>0 && Fighters.Find(f=>f.Key==due.who && !f.Gone) is {} f && f.Bag.Add(Item.Coin,due.coins)) { Say(f,$"Вам передали {due.coins} монет"); due.coins=0; SaveSoon(); }
            WishTick(); RelicTick(); CaseTick(); DyeTick(); WonderTick();
            foreach(var p in Firms.places)
            {
                var d=StateOf(p);
                if(d.day>FolkDays) d.day=FolkDays;
                for(int n=0;d.day<FolkDays && n<Firms.days;n++) { d.day++; Workday(p,d); }
                if(d.day<FolkDays) d.day=FolkDays;
            }
        }
        internal void Workday(Firm p,FirmData d)
        {
            var dice=new System.Random(worldSeed*17+d.day*101+Array.IndexOf(Firms.places,p));
            FolkRevision++;
            if(d.who=="")
            {
                // The keeper of the country looks after it himself, only a broken thing may wait for a skilled hand.
                d.stock=p.daily*2; d.broken=d.broken?dice.NextDouble()<.6f:dice.NextDouble()<Firms.wear; return;
            }
            var owner=Fighters.Find(f=>f.Key==d.who);
            if(d.broken) return;
            int gross=Mathf.RoundToInt(p.guests*FirmRules.crowd[d.fee]*p.fee*FirmRules.dear[d.fee]*(d.stock>=p.daily?1:Firms.bare)*(.85f+.3f*(float)dice.NextDouble()));
            d.stock=Mathf.Max(0,d.stock-p.daily);
            Earn(p,d,gross);
            if(dice.NextDouble()<Firms.wear) { d.broken=true; if(owner!=null) Say(owner,$"{p.name}: {p.breaks}. Без ремонту прибутку немає"); }
            else if(d.stock<p.daily && owner!=null) Say(owner,$"{p.name}: закінчуються припаси ({Labels.Name(p.need)})");
        }
        void Earn(Firm p,FirmData d,int gross)
        {
            int tax=TaxOn(gross,TaxOf(p)), full=p.guests*p.fee*Firms.days;
            Collect(StateOf(p.side),tax);
            d.taxed+=tax; d.till=Mathf.Min(full,d.till+gross-tax);
        }

        // ------------------------------------------------------------ what one may do there
        public bool Business(string sender,FirmAct what,Firm p,int n=0)
        {
            if(!Active || sender!=Owner || Helpless || p==null) return false;
            int i=Array.IndexOf(Firms.places,p);
            if(Visiting) { if(!Link.Current) return false; Link.Current.AskFirm((byte)what,i,n); return true; }
            var word=ServeFirm(Hero,(byte)what,i,n,out bool ok);
            if(word!=null) Report(word);
            return ok;
        }
        internal string ServeFirm(Fighter f,byte act,int i,int n,out bool ok)
        {
            ok=false;
            if((uint)i>=(uint)Firms.places.Length || f.Helpless || act>(byte)FirmAct.Ride) return null;
            var p=Firms.places[i];
            var keeper=p.keeper==""?null:NeighbourNamed(p.keeper);
            if(Vector3.Distance(f.Place,keeper?keeper.transform.position:SpotOf(p))>Folk.reach+4) return "Підійдіть до господаря закладу";
            var d=StateOf(p);
            bool mine=d.who!="" && d.who==f.Key;
            string word=Do((FirmAct)act,out ok);
            if(ok) { FolkRevision++; SaveSoon(); }
            return word;

            string Do(FirmAct what,out bool done)
            {
                done=false;
                switch(what)
                {
                    case FirmAct.Use:
                    {
                        if(p.station) return null;
                        if(d.broken) return $"Зачинено: {p.breaks}";
                        // The owner takes ready goods for nothing once a day, then he pays like everybody.
                        bool goods=mine && p.gives!=Item.Count && p.takes==Item.Count;
                        int fee=mine && !(goods && d.treat==FolkDays+1)?0:FeeOf(p);
                        if(p.takes!=Item.Count && f.Bag[p.takes]<p.takesN) return $"Потрібно: {Labels.Name(p.takes)} {p.takesN}";
                        if(p.gives!=Item.Count && !f.Bag.Fits(p.gives,p.givesN)) return "У наплічнику немає місця";
                        if(!f.Bag.Take(Item.Coin,fee)) return $"Потрібно монет: {fee}";
                        if(goods) d.treat=FolkDays+1;
                        if(p.takes!=Item.Count) f.Bag.Take(p.takes,p.takesN);
                        if(p.gives!=Item.Count) f.Bag.Add(p.gives,p.givesN);
                        if(d.who!="" && fee>0) Earn(p,d,fee);
                        if(p.heals) f.Health=hunt.health;
                        if(p.feeds) { f.Satiety=100; f.Full=Mathf.Max(f.Full,Rest.full); }
                        if(p.rests) { f.Fresh=Mathf.Max(f.Fresh,p.hours*50); f.FreshGain=Mathf.Max(f.FreshGain,Firms.steam); }
                        if(p.boon!=Boon.None)
                        {
                            var b=Array.Find(firmLand.boons,x=>x.who==f.Key && x.kind==p.boon);
                            if(b==null) { b=new BoonData{who=f.Key,kind=p.boon}; Array.Resize(ref firmLand.boons,firmLand.boons.Length+1); firmLand.boons[^1]=b; }
                            b.until=Seconds+p.hours*3600;
                        }
                        done=true; return p.serves+": "+p.gain;
                    }
                    case FirmAct.Ride:
                    {
                        if(!p.station || (uint)n>=(uint)Firms.places.Length || !Firms.places[n].station || n==i) return null;
                        if(d.broken) return $"Ніхто не їде: {p.breaks}";
                        if(Time.time-f.lastHarm<12) return "Спершу відбийтеся від ворогів";
                        int cost=RideCost(p,Firms.places[n]);
                        if(!f.Bag.Take(Item.Coin,cost)) return $"Потрібно монет: {cost}";
                        if(d.who!="" && !mine) Earn(p,d,cost);
                        f.Dismount(); Place(f.Body,SpotOf(Firms.places[n]));
                        done=true; return $"Приїхали: {Firms.places[n].name}";
                    }
                    case FirmAct.Repair:
                    {
                        if(!d.broken) return null;
                        foreach(var c in p.mend) if(f.Bag[c.item]<c.n) return $"Потрібно: {Labels.Name(c.item)} {c.n}";
                        foreach(var c in p.mend) f.Bag.Take(c.item,c.n);
                        d.broken=false; done=true;
                        if(mine) return "Полагоджено, гості повертаються";
                        f.Bag.Add(Item.Coin,Firms.thanks);
                        return $"Полагоджено. Господар дякує: {Firms.thanks} монет";
                    }
                    case FirmAct.Buy:
                    {
                        if(mine) return null;
                        if(d.who!="" && d.ask==0) return "Власник не продає";
                        if(Firms.places.Count(q=>StateOf(q).who==f.Key)>=Firms.most) return $"Більше ніж {Firms.most} закладів одному не втримати";
                        int cost=PriceFor(f,p);
                        // The price may have changed while he was looking at it.
                        if(n!=cost) return $"Ціна вже інша: {cost}";
                        if(!f.Bag.Take(Item.Coin,cost)) return $"Потрібно монет: {cost}";
                        if(d.who!="")
                        {
                            var due=Array.Find(firmLand.dues,x=>x.who==d.who);
                            if(due==null) { due=new DueData{who=d.who}; Array.Resize(ref firmLand.dues,firmLand.dues.Length+1); firmLand.dues[^1]=due; }
                            due.coins+=cost+d.till;
                        }
                        else Collect(StateOf(p.side),cost/10);
                        d.who=f.Key; d.name=f.Name; d.till=0; d.ask=0; d.fee=1; d.taxed=0; d.day=FolkDays; d.stock=Mathf.Max(d.stock,p.daily*2);
                        done=true; return $"{p.name} тепер ваш заклад! Стежте за припасами й поломками";
                    }
                }
                if(!mine) return "Це не ваш заклад";
                switch(what)
                {
                    case FirmAct.Collect:
                        if(d.till<=0) return "Каса порожня";
                        int got=d.till; f.Bag.Add(Item.Coin,got); d.till=0; done=true; return $"Прибуток {got} монет";
                    case FirmAct.Supply:
                        int put=Mathf.Min(f.Bag[p.need],p.daily*Firms.store-d.stock);
                        if(put<=0) return d.stock>=p.daily*Firms.store?"Комора закладу повна":$"У наплічнику немає: {Labels.Name(p.need)}";
                        f.Bag.Take(p.need,put); d.stock+=put; done=true; return $"Привезено: {Labels.Name(p.need)} {put}. Вистачить на {d.stock/p.daily} дн.";
                    case FirmAct.Fee: if((uint)n>2) return null; d.fee=n; done=true; return "Ціна для гостей: "+FirmRules.fees[n];
                    case FirmAct.Price: if((uint)n>3) return null; d.ask=n; done=true; return n==0?"Заклад знято з продажу":$"Виставлено на продаж за {Mathf.RoundToInt(p.price*FirmRules.asks[n])} монет";
                    case FirmAct.Return:
                        int back=Mathf.RoundToInt(p.price*Firms.back)+d.till; f.Bag.Add(Item.Coin,back);
                        d.who=d.name=""; d.till=d.ask=d.taxed=0; d.fee=1; done=true; return $"Держава викупила заклад за {back} монет";
                }
                return null;
            }
        }
    }
}
