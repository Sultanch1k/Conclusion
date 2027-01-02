using System;
using System.Collections.Generic;
using UnityEngine;

namespace Conclusion.World
{
    public enum Parley : byte { Greet, Leave, Talk, News, Serve, Give, Accept, Decline, Account, Plead, Decree, PassOn, Wage, Resign, Enlist, Lead,
        // A family is asked to join, and the ruler is asked for liberties.
        Sway, Treat, Agree,
        // Block 43: a letter to a foreign ruler, a word before him, a word in the council.
        Envoy, Speech, Counsel }

    // How one family regards one household.
    [Serializable] public sealed class Regard { public string home=""; public float opinion, deals, goods; public int day=-1; public bool talked;
        // Added later, for the leaders of the army: errands of this day, all that were done, and the writ of the hetman.
        public int served, done; public bool writ;
        // Service in his ranks: whole terms, dismissals, coins that wait, and his last word about it.
        public int terms, scandals, owed, paid=-1; public string verdict=""; }
    // A household of craftsmen as it changes: what lies in the house and what was made today.
    [Serializable] public sealed class HomeData { public string id=""; public Amount[] stock={}, sold={}; }
    [Serializable] public sealed class FolkData { public int day=-1; public HomeData[] homes={}; public Regard[] regards={}; public RankData[] ranks={}; public PowersData powers=new(); public FirmsData firms=new(); public LairsData lairs=new(); }
    // The same for the eyes of one guest, with the last words he has heard.
    [Serializable] public sealed class FolkLetter { public FolkData now=new(); public string speaker="", words=""; public int spoken; public Quest[] offers={}; public RankNews[] ranks={}; public StateData[] states={}; public WarLetter war=new(); public RealmNews[] realms={}; public bool fair; public VenueData[] venues={}; }

    // Everything between one player and the settlement.
    public sealed class Ties
    {
        internal readonly Dictionary<string,Regard> regards=new();
        public IReadOnlyDictionary<string,Regard> Regards=>regards;
        // What the leaders of the army ask him for now.
        internal readonly Dictionary<string,Quest> offers=new();
        // The last answer, for the bubble over the counter.
        public string Speaker { get; internal set; }="";
        public string Words { get; internal set; }="";
        public int Spoken { get; internal set; }
        internal int tale;
        // The passed on errand he did not want.
        internal string passed;
        internal void Hear(string who,string words) { Speaker=who; Words=words; Spoken++; }
    }

    public sealed class FolkHouse
    {
        public readonly Homefolk Rule;
        internal readonly int[] stock=new int[(int)Item.Count], sold;
        internal FolkHouse(Homefolk rule) { Rule=rule; sold=new int[rule.services.Length]; }
        public int Has(Item i)=>(uint)i<stock.Length?stock[(int)i]:0;
        public int Sold(int service)=>sold[service];
    }

    // The settlement by the well. The same rules for the hero, for a guest and on a dedicated server.
    public sealed partial class HamletServer
    {
        [Header("The settlement by the well")] public Neighbour[] folk=Array.Empty<Neighbour>();
        FolkRules Folk=>farm.folk;
        readonly Ties ties=new();
        public Ties Ties=>ties;
        readonly List<FolkHouse> houses=new();
        public IReadOnlyList<FolkHouse> Houses=>houses;
        int folkDay=-1;
        public int FolkRevision { get; private set; }
        public bool MetFolk { get { foreach(var h in houses) if(!h.Rule.army && h.Rule.side==Side.Host && ties.regards.ContainsKey(h.Rule.id)) return true; return false; } }
        // Their day begins at dawn, not at midnight.
        public int FolkDays=>Mathf.FloorToInt((float)((Seconds/3600+8-Folk.dawn)/24));

        internal bool Watched(Vector3 at,float range)
        {
            bool Near(Vector3 p)=>(p.x-at.x)*(p.x-at.x)+(p.z-at.z)*(p.z-at.z)<range*range;
            if(Hosted && Near(player.transform.position)) return true;
            foreach(var v in Visitors) if(v && Near(v.transform.position)) return true;
            return false;
        }
        public Neighbour NeighbourNamed(string called)=>Array.Find(folk,n=>n && n.called==called);
        public FolkHouse HomeOf(Neighbour n)=>n?houses.Find(h=>h.Rule.id==n.home) ?? Host(n):null;
        // Courtiers and keepers of business have no house of their own: they belong to one of their country.
        static readonly Dictionary<string,string> under=new(){["Boyar"]="Streltsy",["Dyak"]="Prikaz",["Gold"]="Merchant",["Murza"]="Garrison",["Murza 2"]="Customs",["Roses"]="Bazaar",["Drummer"]="Kurin",["Boat"]="Forge",["Cook"]="Kurin"};
        FolkHouse Host(Neighbour n)
        {
            string id=under.TryGetValue(n.home ?? "",out var known)?known:FirmOf(n) is {} f?f.side switch{Side.Tsar=>"Merchant",Side.Khan=>"Bazaar",Side.Crown=>"Stall",Side.Free=>"Kurin",_=>"Hospice"}:null;
            return id==null?null:houses.Find(h=>h.Rule.id==id);
        }
        public bool Works(FolkHouse h)=>Hour>=h.Rule.opens && Hour<h.Rule.closes || Hour+24<h.Rule.closes;

        // ------------------------------------------------------------ their household
        void InitFolk()
        {
            houses.Clear();
            ties.regards.Clear();
            ties.offers.Clear();
            foreach(var rule in Everybody())
            {
                var h=new FolkHouse(rule);
                foreach(var w in rule.wants) h.stock[(int)w.item]=w.full/2;
                houses.Add(h);
            }
            folkDay=FolkDays;
            InitRanks();
            InitStates();
        }
        IEnumerable<Homefolk> Everybody() { foreach(var h in Folk.homes) yield return h; foreach(var h in Camp.homes) yield return h; foreach(var h in Border.homes) yield return h; }
        void Stow(FolkHouse h,Item item,int n)
        {
            var w=Array.Find(h.Rule.wants,x=>x.item==item);
            // What was bought by a decree lies there even when the decree is over.
            if(w!=null) h.stock[(int)item]=Mathf.Min(Mathf.Max(Hold(h,w),h.stock[(int)item]),h.stock[(int)item]+n);
            FolkRevision++;
        }
        // Every morning a day of living is gone from the store. Some mornings they have got something themselves.
        void FolkTick()
        {
            PowersTick();
            int today=FolkDays;
            if(today==folkDay) return;
            // After a long pause a few days are enough to know how they are.
            for(int d=Mathf.Max(folkDay+1,today-6);d<=today;d++)
            {
                var dice=new System.Random(worldSeed*31+d);
                foreach(var h in houses)
                {
                    // Over the bridge everything comes by cart, so much depends on the road.
                    float supply=h.Rule.side==Side.Host?Folk.supply:Guarded(Bridge)?1:Border.supply;
                    Array.Clear(h.sold,0,h.sold.Length);
                    foreach(var w in h.Rule.wants)
                    {
                        int left=Mathf.Max(0,h.stock[(int)w.item]-w.use), most=Mathf.Max(w.full,left);
                        if(dice.NextDouble()<supply) left+=w.use*(dice.NextDouble()<.5?1:2);
                        h.stock[(int)w.item]=Mathf.Min(most,left);
                    }
                }
            }
            int ended=folkDay;
            folkDay=today;
            RankDawn(ended);
            RealmDawn();
            TaxDawn();
        }

        // ------------------------------------------------------------ how they regard a visitor
        internal Regard RegardOf(Ties t,string home)
        {
            if(!t.regards.TryGetValue(home,out var r)) t.regards[home]=r=new Regard{home=home,opinion=Folk.start};
            if(r.day==FolkDays) return r;
            r.day=FolkDays;
            r.talked=false;
            r.deals=r.goods=0;
            r.served=0;
            return r;
        }
        public float OpinionOf(FolkHouse h)=>ties.regards.TryGetValue(h.Rule.id,out var r)?r.opinion:Folk.start;
        public float Discount(float opinion)=>opinion<=Folk.cheapFrom?0:Folk.cheapMost*(opinion-Folk.cheapFrom)/(100-Folk.cheapFrom);
        static void Warm(Regard r,float by)=>r.opinion=Mathf.Clamp(r.opinion+by,0,100);

        // ------------------------------------------------------------ services
        // The gate takes its part, and then the state its tax on the whole sum.
        int PriceOf(Fighter f,float opinion,Service s,float toll,int tax) { int sum=PriceOf(f,opinion,s,toll); return sum+(Tolled(s)?TaxOn(sum,tax):0); }
        int PriceOf(Fighter f,float opinion,Service s,float toll=0)
        {
            float coins=s.kind==Favour.Cure?Mathf.Ceil((hunt.health-f.Health)/Folk.curePerCoin):s.kind==Favour.Move?s.coins*Mathf.Max(1,HouseLevel(HomeOf(f))):s.coins;
            // A stake is a stake, friendship makes it no smaller.
            if(s.kind==Favour.Dice) return s.coins;
            return coins<=0?0:Mathf.Max(1,Mathf.CeilToInt(coins*(1-Discount(opinion))*(1+(Tolled(s)?toll:0))-.001f));
        }
        public int PriceOf(FolkHouse h,Service s)=>PriceOf(Hero,OpinionOf(h),s,Toll(h),TaxAt(StateAt(h)));
        // Null when it can be done at once, otherwise the reason in plain words.
        public string Refuses(FolkHouse h,int service)=>Refuses(Hero,ties,OpinionOf(h),h,service);
        string Refuses(Fighter f,Ties t,float opinion,FolkHouse h,int service)
        {
            var s=h.Rule.services[service];
            bool signed=t.regards.TryGetValue(h.Rule.id,out var known) && known.writ;
            switch(s.kind)
            {
                case Favour.Writ: if(signed) return "Лист уже у вас"; if(f.Side!=h.Rule.side) return "Лише для підданих:  "+Labels.Name(h.Rule.side); break;
                case Favour.Citizen: if(f.Side==h.Rule.side) return "Піддані й так не платять мита"; if(signed) return "Вас уже вписано до книги"; break;
                case Favour.Oath: if(f.Side==h.Rule.side) return "Ви вже присягнули"; break;
                case Favour.Move: if(MoveRefuses(f,h.Rule.side) is {} stay) return stay; break;
            }
            var bag=f.Bag;
            float toll=Toll(f,t,h);
            int tax=TaxAt(StateAt(h));
            if(opinion<s.trust) return $"Потрібна приязнь {s.trust:0}";
            if(!Works(h)) return h.Rule.army || Leads(h)?$"Приймає з {h.Rule.opens:0}:00 до {h.Rule.closes%24:0}:00":$"Працюють з {h.Rule.opens:0}:00 до {h.Rule.closes%24:0}:00";
            if(s.daily>0 && h.sold[service]>=s.daily) return "На сьогодні досить, приходьте завтра";
            if(s.uses!=Item.Count && h.Has(s.uses)<s.Spends) return "Самим забракло:  "+Labels.Name(s.uses).ToLower();
            switch(s.kind)
            {
                case Favour.Sharpen: if(Array.TrueForAll(Gear.Worn,i=>bag[i]==0)) return "Немає ні сокири, ні кайла"; if(f.Keen>Folk.edge*.8f) return "Лезо ще гостре"; break;
                case Favour.Fix: if(Dullest(f)==Item.Count) return Array.TrueForAll(Gear.Worn,i=>bag[i]==0)?"Немає ні сокири, ні кайла":"Інструмент цілий"; break;
                case Favour.Mend: if(bag[Item.Armour]==0) return "Немає броні"; if(f.ArmourLeft>=.999f) return "Броня ціла"; break;
                case Favour.Supper: if(f.Full>Folk.supper*.8f && f.Satiety>Hunger.sated && f.Health>=hunt.health-1) return "Ви ще ситі"; break;
                case Favour.Dice: if(Hour<Folk.diceFrom && Hour>=h.Rule.opens) return $"Грають увечері, з {Folk.diceFrom}:00"; break;
                case Favour.Cure: if(f.Health>=hunt.health-1) return "Ви здорові"; break;
                case Favour.Teach: if(farm.Level(f.Skills.xp[(int)s.skill])>=Folk.teaches) return "Більше тут навчитися нічого"; break;
                case Favour.Brew: if(f.FreshGain>=Folk.brewGain && f.Fresh>(f.FreshGain>Folk.brewGain?60:Folk.brew*.8f)) return "Ви ще бадьорі"; break;
            }
            if(s.a>0 && bag[s.first]<s.a) return "Бракує:  "+Labels.Name(s.first).ToLower();
            if(s.b>0 && bag[s.second]<s.b) return "Бракує:  "+Labels.Name(s.second).ToLower();
            if(bag[Item.Coin]<PriceOf(f,opinion,s,toll,tax)) return "Бракує монет";
            if(s.gives==Item.Horse && StallLacks(f) is {} full) return full;
            return Bargain(f,opinion,s,toll,tax)==null?"Немає місця в наплічнику":null;
        }
        // The backpack after the deal. Nothing real is touched before every step has succeeded.
        Stock Bargain(Fighter f,float opinion,Service s,float toll,int tax)
        {
            var purse=f.Bag.Copy();
            int coins=PriceOf(f,opinion,s,toll,tax);
            if(s.a>0 && !purse.Take(s.first,s.a) || s.b>0 && !purse.Take(s.second,s.b) || coins>0 && !purse.Take(Item.Coin,coins)) return null;
            return s.gives==Item.Count || purse.Add(s.gives,s.n)?purse:null;
        }

        string Provide(Fighter f,Ties t,Regard r,FolkHouse h,int service)
        {
            var s=h.Rule.services[service];
            float toll=Toll(f,t,h);
            Levy(PriceOf(f,r.opinion,s,toll)-PriceOf(f,r.opinion,s));
            int tax=TaxAt(StateAt(h));
            f.Bag.Commit(Bargain(f,r.opinion,s,toll,tax));
            Collect(StateAt(h),PriceOf(f,r.opinion,s,toll,tax)-PriceOf(f,r.opinion,s,toll));
            h.sold[service]++;
            if(s.uses!=Item.Count) h.stock[(int)s.uses]-=s.Spends;
            float warm=Mathf.Min(Folk.deal,Folk.dealMost-r.deals);
            if(warm>0) { r.deals+=warm; Warm(r,warm*Warmth(f)); }
            FolkRevision++;
            switch(s.kind)
            {
                case Favour.Sharpen: f.Keen=Folk.edge; return $"Сокиру нагострено  •  праця +{Mathf.RoundToInt(Folk.edgeGain*100)}% на {Mathf.RoundToInt(Folk.edge/60)} хв";
                case Favour.Mend: f.ArmourLeft=1; return "Броня знову ціла";
                case Favour.Fix: var tool=Dullest(f); f.Hone(tool,1); return Labels.Name(tool)+"  •  полагоджено";
                case Favour.Supper:
                    f.Full=Mathf.Max(f.Full,Folk.supper);
                    Feed(f,100);
                    f.Health=Mathf.Min(hunt.health,f.Health+Folk.supperHealth);
                    return $"Смачного!  Праця +{Mathf.RoundToInt(Rest.fullGain*100)}% на {Mathf.RoundToInt(Folk.supper/60)} хв";
                case Favour.Dice:
                    int Throw()=>1+Math.Min(5,(int)(luck()*6));
                    int a=Throw(), b=Throw(), c=Throw(), d=Throw(), prize=s.coins*Folk.dice;
                    // The house keeps the stake when the points are equal.
                    if(a+b>c+d && f.Bag.Add(Item.Coin,prize)) return $"У вас {a} і {b}, у шинкаря {c} і {d}  •  виграш {prize} монет";
                    return $"У вас {a} і {b}, у шинкаря {c} і {d}  •  "+(a+b==c+d?"порівну, ставка лишається йому":"програш");
                case Favour.Cure: f.Health=hunt.health; return "Рани загоєно";
                case Favour.Writ: r.writ=true; return s.name+" ваш  •  розбійники обходитимуть двір";
                case Favour.Citizen: r.writ=true; return h.Rule.side==Side.Crown?"Вас вписано до міської книги  •  мита більше немає":s.name+" ваш папір  •  мита тут більше немає";
                case Favour.Oath: Swear(f,t,h.Rule.side); return "Присягу складено  •  "+Labels.Name(h.Rule.side);
                case Favour.Move: return Relocate(f,t,h.Rule.side);
                case Favour.Teach:
                    Train(f,s.skill,s.xp);
                    return $"Ви багато побачили  •  {Labels.Name(s.skill)}";
                case Favour.Brew:
                    f.Fresh=Folk.brew;
                    f.FreshGain=Folk.brewGain;
                    return $"Утому як рукою зняло  •  праця +{Mathf.RoundToInt(f.FreshGain*100)}%";
                default: return $"{Labels.Name(s.gives)} ×{s.n}";
            }
        }
        static bool Edged(WorldSite s)=>s && (s.kind is SiteKind.Timber or SiteKind.Stone or SiteKind.Ore or SiteKind.Coal or SiteKind.Sulfur or SiteKind.Saltpeter or SiteKind.Clay or SiteKind.Oak or SiteKind.Vein);
        // Rest and food help with any work, a sharp axe only where it cuts.
        internal double Vigour(Fighter f,WorldSite s)=>Vigour(f)+(f.Keen>0 && Edged(s) && ToolFor(s,f)!=Item.Count?Folk.edgeGain:0);

        // ------------------------------------------------------------ what they need
        public int Room(FolkHouse h,Want w)=>Mathf.Max(0,Hold(h,w)-h.Has(w.item));
        string Bring(Fighter f,Ties t,Regard r,FolkHouse h,int index,int count,out bool ok)
        {
            ok=false;
            var w=h.Rule.wants[index];
            if(w.item==Item.BigFish && count>0 && TrophyOf(f) is {} trophy) return Honour(f,r,h,trophy,out ok);
            int n=Mathf.Min(count,Room(h,w),f.Bag[w.item]);
            if(Room(h,w)==0) return "Поки що досить, дякуємо";
            if(n<=0) return "Немає в наплічнику:  "+Labels.Name(w.item).ToLower();
            var purse=f.Bag.Copy();
            int whole=n*PayFor(h,w), coins=Net(whole,Toll(f,t,h));
            if(!purse.Take(w.item,n) || !purse.Add(Item.Coin,coins)) return "Немає місця для монет";
            f.Bag.Commit(purse);
            Levy(whole-coins);
            h.stock[(int)w.item]+=n;
            float warm=Mathf.Min(coins*Folk.perCoin,Folk.goodsMost-r.goods);
            if(warm>0) { r.goods+=warm; Warm(r,warm*Warmth(f)); }
            Deed(f,Course.Supply,n);
            Did(f,Feat.House,1,houses.IndexOf(h));
            Deed(f,Course.Finance,coins);
            FolkRevision++;
            ok=true;
            return $"{Labels.Name(w.item)} ×{n}  •  +{coins} монет";
        }

        // ------------------------------------------------------------ talk
        // What the people of the courts talk about: each one leads to something worth doing.
        static readonly Dictionary<string,string[]> gossip=new()
        {
            ["Тугай-бей"]=new[]{"Мої вершники знають Дике Поле. Відбийте його у ватаги, і матимете коноплі щодня.","Перед боєм ідіть на ханське стрільбище до Османа: рука стане певніша."},
            ["Мурад"]=new[]{"Скарбниця любить лік. Купіть кав’ярню Селіма: податок ханові, решта вам.","Мито з руїн замку дає сто сорок монет на день. Тільки ватага там зла."},
            ["Гюльнар"]=new[]{"Троянди люблять ранок, а люди каву. Кав’ярня стоїть на захід від брами.","Хан добрий до тих, хто приносить дари."},
            ["Борис"]=new[]{"Воєвода любить порядок, а я люблю лазню. Вона на схід, коло річки: після неї праця кипить.","Вовчі горби повні шкур. Та й вовків там повно."},
            ["Іларіон"]=new[]{"Кожен заклад я записую в книгу: хто власник і скільки податку. Лазня нині вільна.","Без свідоцтва посади не дадуть. Учіться."},
            ["Степанида"]=new[]{"Золота нитка береться зі Старої рудні через десять рук.","Ямський двір везе аж до Січі, якщо є монети."},
            ["Дем’ян"]=new[]{"Чуєте литаври? Так кличуть на раду. А гуляють у шинку Солохи за брамою.","Січ тепер на самому Дніпрі: до чайок рукою подати."},
            ["Омелян"]=new[]{"Чайка бере п’ятдесят козаків. Смоли б іще та конопель.","Рибу несіть Мусієві в коптильню: з трьох зробить п’ять."},
            ["Федір"]=new[]{"Куліш на сотню ротів! Рибу я беру з коптильні Мусія.","Поїсте в шинку, і ноги самі понесуть."}
        };
        string Chat(Fighter f,Ties t,Errands e,Regard r,FolkHouse h,Neighbour n)
        {
            string hello=r.opinion>=65?(n.feminine?"Рада вас бачити, мов рідних!":"Радий вас бачити, мов рідних!"):Hour<11?"Доброго ранку!":Hour<18?"День добрий!":"Добрий вечір!";
            if(Held(f) is {} rank && hello.Length<16) hello=hello[..^1]+", "+Named(rank.id).address+"!";
            if(FirmOf(n) is {} firm) return hello+" "+(StateOf(firm).broken?$"Біда: {firm.breaks}. Полагодите, віддячу.":t.tale%2==0?$"{firm.serves}? {firm.gain}.":"Заклад добрий, та й продати можу, якщо маєте гроші.");
            if(gossip.TryGetValue(n.called,out var tales) && t.tale%3!=2) return hello+" "+tales[t.tale%tales.Length];
            if(Leads(h)) return Audience(f,t,e,r,h,hello);
            if(h.Rule.side==Side.Crown && Fair && t.tale%3==0) return hello+" Сьогодні торг, беремо більше й платимо краще.";
            // Whoever has been to a shop or a tavern of the player tells him how it was.
            if(t.tale%2==0 && VenueTalk.About(venues,LotOf(f),n,t.tale/2,Seconds) is {} word) return hello+" "+word;
            // A new roof is seen from far away.
            if(t.tale%5==1 && HomeTalk.About(HouseLevel(LotOf(f)),t.tale/5) is {} seen) return hello+" "+seen;
            // What hurts comes first: an empty store is on everybody's mind.
            foreach(var w in h.Rule.wants)
                if(h.Has(w.item)<w.use && (t.tale+w.use)%2==0) return $"{hello} {Labels.Name(w.item)} у нас закінчується. Принесете, заплатимо по {PayFor(h,w)}.";
            foreach(var s in h.Rule.services)
                if(s.trust>0 && r.opinion<s.trust && t.tale%4==3) return $"{hello} {s.name}? Таке робимо лише для добрих знайомих.";
            return hello+" "+h.Rule.talk[t.tale%h.Rule.talk.Length];
        }

        readonly List<string> tales=new();
        // Only what is so at this moment. An innkeeper who lies has no guests.
        string Tale(Ties t,FolkHouse teller,Neighbour n)
        {
            tales.Clear();
            var here=n.transform.position;
            bool town=teller.Rule.side==Side.Crown;
            Prey Closest(Func<Prey,bool> which)
            {
                Prey best=null;
                foreach(var p in wild)
                    if(p && !(p is Bandit) && p.Alive && p.gameObject.activeSelf && which(p) && (!best || (p.transform.position-here).sqrMagnitude<(best.transform.position-here).sqrMagnitude)) best=p;
                return best;
            }
            string Where(Prey p)=>land?land.Whither(p.transform.position):"";
            if(land && Closest(p=>p.wolf) is {} wolf) tales.Add($"Подорожні бачили вовків: {Where(wolf)}. Ходіть гуртом.");
            if(land && Closest(p=>p.deer) is {} deer) tales.Add($"Козулі пасуться: {Where(deer)}. {(town?"Шафар шкури бере завжди":teller.Rule.side==Side.Host?"Наш кушнір шкури купує":"За шкури всюди платять добре")}.");
            if(land && Closest(p=>p.bear) is {} bear) tales.Add($"Ведмідь тримається отут: {Where(bear)}. Сокирою його не візьмеш.");
            if(land && Closest(p=>!p.wolf && !p.deer && !p.bear) is {} boar) tales.Add($"Кабани риють землю: {Where(boar)}.");
            if(marketConfig && Market!=null)
            {
                int scarce=-1;
                for(int i=0;i<marketConfig.goods.Length;i++) if(scarce<0 || Market.Plenty(i)<Market.Plenty(scarce)) scarce=i;
                if(scarce>=0 && Market.Plenty(scarce)<.75f) tales.Add($"Микиті в крамниці бракує товару: {Labels.Name(marketConfig.goods[scarce].item).ToLower()}. Дає добру ціну.");
                if(Market.Away) tales.Add("Віз Микити саме в дорозі до міста. Назад буде з товаром.");
            }
            foreach(var h in houses)
                foreach(var w in h.Rule.wants)
                    if(h.Has(w.item)<w.use && h!=teller && h.Rule.side==teller.Rule.side) tales.Add($"{h.Rule.name} питають, чи ніхто не має: {Labels.Name(w.item).ToLower()}. Платять по {PayFor(h,w)}.");
            foreach(var x in Ranks) if(Named(x.id) is {} k && SideOf(k)==teller.Rule.side) tales.Add(DecreeLine(k,x.pick)+".");
            if(folk.Length>0 && Array.Exists(folk,x=>HomeOf(x)?.Rule.side==Side.Crown))
                tales.Add(Fair?town?"Сьогодні торг! Возів повен ринок, і платять краще.":"У Мостищі за річкою сьогодні торг. Там платять краще.":"У Мостищі торг у вівторок і суботу. Тоді й платять краще.");
            return tales.Count==0?"Тихо скрізь, дякувати Богу.":tales[t.tale%tales.Count];
        }

        // ------------------------------------------------------------ one door for all wishes
        // True when it was done. The note is for the visitor, the words are what the neighbour says.
        bool Converse(Fighter f,Ties t,Errands e,Parley act,Neighbour n,int index,int count,float reach,out string note)
        {
            note=null;
            var h=HomeOf(n);
            // The traders of the market days are not here on the others.
            if(h==null || !n.isActiveAndEnabled) return false;
            if(act==Parley.Leave) { n.Release(f.At); return true; }
            if(f.Helpless) { note="Ви поранені"; return false; }
            if(Vector3.Distance(f.Place,n.Within(f.Place))>reach) { note="Підійдіть ближче"; return false; }
            if(n.Asleep) { note=n.Name+" спить. Приходьте зранку"; return false; }
            n.Attend(f.At,f==Hero?.4f:60);
            if(act==Parley.Greet) return true;
            var r=RegardOf(t,h.Rule.id);
            n.SpeakUntil=Time.time+3;
            bool ok=true;
            switch(act)
            {
                case Parley.Talk:
                    t.Hear(n.called,Chat(f,t,e,r,h,n));
                    t.tale++;
                    if(!r.talked) { r.talked=true; Warm(r,Folk.talk*Warmth(f)); Deed(f,Course.Diplomacy,1); }
                    break;
                case Parley.News:
                    if(!h.Rule.news) return false;
                    t.Hear(n.called,Tale(t,h,n));
                    t.tale++;
                    break;
                case Parley.Serve:
                    if((uint)index>=h.Rule.services.Length) return false;
                    note=Refuses(f,t,r.opinion,h,index);
                    ok=note==null;
                    if(ok) { note=Provide(f,t,r,h,index); t.Hear(n.called,h.Rule.services[index].kind switch
                    {
                        Favour.Sharpen=>"Тепер вона й камінь візьме.", Favour.Mend=>"Носіть здорові. Краще, щоб не знадобилося.", Favour.Fix=>"Іще послужить. Тільки не бийте ним по чому попало.", Favour.Supper=>"Їжте, поки гаряче!",
                        Favour.Cure=>"До весілля загоїться. Бережіть себе.", Favour.Brew=>"Пийте помалу, воно гірке.", Favour.Teach=>"Руки запам’ятають. Приходьте ще.",
                        Favour.Writ=>"Печатка справжня. Покажіть її, коли треба буде.", Favour.Citizen=>"Вписано. Відтепер ви тут свої.", Favour.Oath=>"Слово сказано при людях. Тримайтеся його.", _=>"Беріть, на здоров’я."
                    }); }
                    break;
                case Parley.Accept:
                    if(!Leads(h)) return false;
                    note=TakeOn(f,t,e,h,out ok);
                    if(ok) t.Hear(n.called,"Добре. Чекатиму на вас.");
                    break;
                case Parley.Decline:
                    if(!Leads(h)) return false;
                    note=Decline(t,h);
                    t.Hear(n.called,"Що ж, пошукаю когось іншого.");
                    break;
                case Parley.Account:
                    if(!Leads(h)) return false;
                    note=Account(f,t,e,h,out ok);
                    if(ok) t.Hear(n.called,e.taken.Exists(q=>q.by==h.Rule.id)?"Добрий початок. Чекаю на решту.":h.Rule.side is not (Side.Host or Side.Free)?"Добра робота. Тут цього не забудуть.":"Добра робота. Військо цього не забуде.");
                    break;
                case Parley.Plead: case Parley.Decree: case Parley.PassOn: case Parley.Wage: case Parley.Resign:
                    if(RankOf(h) is not {} wish) return false;
                    note=act switch { Parley.Plead=>Plead(f,t,wish,out ok), Parley.Decree=>Proclaim(f,wish,index,out ok), Parley.PassOn=>PassOn(f,t,wish,h,out ok), Parley.Wage=>PayOff(f,r,out ok), _=>Resign(f,wish,out ok) };
                    if(ok) t.Hear(n.called,act switch { Parley.Plead=>"Подумаю й розпитаю людей. Відповідь буде скоро.", Parley.Decree=>"Так і зробимо.", Parley.PassOn=>"Добре, хай хтось іще покаже себе.", Parley.Wage=>"Чесно зароблено. Перелічіть.", _=>"Шкода. Двері для вас відчинені." });
                    break;
                case Parley.Enlist: case Parley.Lead:
                    if(!Gathers(h,f.Side)) return false;
                    note=act==Parley.Enlist?Enlist(f,out ok):Lead(f,t,index,out ok);
                    if(ok) t.Hear(n.called,act==Parley.Lead?"Люди ваші. Бережіть їх.":Joined(f)?"Добре. Ставайте до гурту.":"Що ж, діла й тут не бракує.");
                    break;
                case Parley.Sway:
                    note=Invite(f,h,n,t,out ok);
                    break;
                case Parley.Treat: case Parley.Agree:
                    if(!Leads(h)) return false;
                    note=act==Parley.Treat?Treat(f,h,n,t,out ok):Settle(f,h,n,t,index==1,out ok);
                    break;
                case Parley.Envoy: case Parley.Speech: case Parley.Counsel:
                    note=Politic(f,t,act,h,n,index,count,out ok);
                    break;
                case Parley.Give:
                    if((uint)index>=h.Rule.wants.Length) return false;
                    note=Bring(f,t,r,h,index,count,out ok);
                    if(ok) t.Hear(n.called,h.Has(h.Rule.wants[index].item)>=h.Rule.wants[index].full?"Оце виручили! Тепер надовго вистачить.":"Дякуємо! Згодиться одразу.");
                    break;
            }
            if(ok) SaveSoon();
            return ok;
        }

        // The player at this computer. A guest only asks, the host's word comes with the next letter.
        public bool Speak(string sender,Parley act,Neighbour n,int index=0,int count=0)
        {
            if(!Active || sender!=Owner || !n) return false;
            if(Visiting)
            {
                if(!Link.Current) return false;
                if(act is Parley.Greet) n.Attend(player.transform); else if(act==Parley.Leave) n.Release(player.transform);
                Link.Current.AskFolk(act,n.called,index,count);
                return true;
            }
            bool ok=Converse(Hero,ties,mine,act,n,index,count,Folk.reach+1.5f,out var note);
            if(note!=null) Report(note);
            return ok;
        }
        internal string ServeFolk(Visitor v,Parley act,string who,int index,int count)
        {
            var n=NeighbourNamed(who);
            if(!n || !Enum.IsDefined(typeof(Parley),act)) return null;
            Converse(v.Fighter,v.Ties,v.Errands,act,n,index,count,Folk.slack,out var note);
            return note;
        }

        // ------------------------------------------------------------ saving and letters
        static Regard[] Pack(Ties t)
        {
            var list=new Regard[t.regards.Count];
            t.regards.Values.CopyTo(list,0);
            return list;
        }
        static void Unpack(Regard[] list,Ties t)
        {
            t.regards.Clear();
            if(list!=null) foreach(var r in list) if(r!=null && !string.IsNullOrEmpty(r.home)) t.regards[r.home]=r;
        }
        FolkData CaptureFolk(Ties of)
        {
            var d=new FolkData{day=folkDay,homes=new HomeData[houses.Count],regards=of==null?Array.Empty<Regard>():Pack(of),powers=PowersFor(of==null || of==ties?null:Visitors.Find(v=>v.Ties==of)?.Key ?? ""),lairs=LairsFor(of==null || of==ties?null:Visitors.Find(v=>v.Ties==of)?.Key ?? ""),firms=FirmsFor(of==null || of==ties?null:Visitors.Find(v=>v.Ties==of)?.Key ?? "")};
            for(int i=0;i<houses.Count;i++)
            {
                var h=houses[i];
                var sold=new List<Amount>();
                for(int k=0;k<h.sold.Length;k++) if(h.sold[k]>0) sold.Add(new Amount{item=h.Rule.services[k].id,n=h.sold[k]});
                d.homes[i]=new HomeData{id=h.Rule.id,stock=List(x=>h.stock[(int)x]),sold=sold.ToArray()};
            }
            return d;
        }
        // An older world has none of this: its families begin with half a store.
        void RestoreFolk(FolkData d)
        {
            if(d==null || d.homes==null || d.homes.Length==0) { folkDay=FolkDays; return; }
            foreach(var x in d.homes)
            {
                var h=houses.Find(o=>o.Rule.id==x.id);
                if(h==null) continue;
                Array.Clear(h.stock,0,h.stock.Length);
                Each(x.stock,(i,n)=>h.stock[(int)i]=(int)n);
                Array.Clear(h.sold,0,h.sold.Length);
                foreach(var a in x.sold) { int k=Array.FindIndex(h.Rule.services,s=>s.id==a.item); if(k>=0) h.sold[k]=(int)a.n; }
            }
            folkDay=d.day;
            RestorePowers(d.powers);
            RestoreLairs(d.lairs);
            RestoreFirms(d.firms);
            Unpack(d.regards,ties);
            if(!Visiting) RestoreRanks(d.ranks);
            FolkRevision++;
        }
        internal FolkLetter LetterFor(Visitor v)=>new(){now=CaptureFolk(v.Ties),speaker=v.Ties.Speaker,words=v.Ties.Words,spoken=v.Ties.Spoken,offers=List(v.Ties.offers),ranks=NewsFor(v.Key,v.Slot),fair=FairOpen,venues=VenuesFor(v.Key),war=WarFor(v),realms=RealmsFor(v.Key),states=StatesFor()};
        static Quest[] List(Dictionary<string,Quest> d) { var all=new Quest[d.Count]; d.Values.CopyTo(all,0); return all; }
        internal void Own(FolkLetter l)
        {
            if(l?.now==null || !SaveData.Fine(l.now)) return;
            RestoreFolk(l.now);
            Own(l.ranks);
            ties.offers.Clear();
            if(l.offers!=null) foreach(var q in l.offers) if(q!=null && q.Good() && !q.Board && Somebodys(q)) ties.offers[q.by]=q;
            ties.Speaker=l.speaker ?? "";
            ties.Words=l.words ?? "";
            ties.Spoken=l.spoken;
            FairOpen=l.fair;
            SeeVenues(heardVenues=l.venues);
            Own(l.realms);
            if(Fine(l.states)) { states.Clear(); states.AddRange(l.states); }
            Own(l.war);
        }
        // The letter may come before the walls it speaks of.
        VenueData[] heardVenues;
    }
}
