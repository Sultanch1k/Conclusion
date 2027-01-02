using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Conclusion.World
{
    // A place in the open country that is worth something, or the seat of a ruler.
    [Serializable] public sealed class Lair
    {
        public string id="", name="", what="";
        public Vector2 at;
        public float turn;
        [Tooltip("What it gives in a day")] public Item good=Item.Coin;
        public int perDay;
        [Tooltip("Men, and how strong they are")] public int men=4;
        public float edge=1;
        [Tooltip("A seat of a ruler, whose, and which place has to be held before")] public bool throne;
        public Side seat;
        public string key="";
    }
    [Serializable] public sealed class PathStep { public string key="", text=""; public int coins; }

    // Ours [ПРОПОЗИЦІЯ]: the empty places of the map become holdings, and every system of the game leads to the next one. Numbers are a [ТЕСТ].
    [Serializable] public sealed class LairRules
    {
        public Lair[] places=
        {
            new(){id="Bor",name="Дальній бір",what="мед у сотах на ставлений мед і дари королю",at=new(-337,163),turn=120,good=Item.Comb,perDay=5,men=3,edge=.8f},
            new(){id="Steppe",name="Дике Поле",what="коноплі на бинти й на продаж Кошу",at=new(-160,-306),turn=20,good=Item.Hemp,perDay=8,men=4},
            new(){id="Salt",name="Соляні ями",what="селітра на порох",at=new(80,-322),turn=300,good=Item.Saltpeter,perDay=8,men=4},
            new(){id="Forest",name="Чорний ліс",what="дуб на добрі хати й комори",at=new(-300,300),turn=140,good=Item.Oak,perDay=8,men=4,edge=1.1f},
            new(){id="Mine",name="Стара рудня",what="залізо на зброю й інструменти",at=new(258,254),turn=200,good=Item.Ingot,perDay=6,men=5,edge=1.15f},
            new(){id="Grave",name="Княжа могила",what="старе срібло",at=new(-224,-300),turn=60,good=Item.Coin,perDay=90,men=5,edge=1.2f},
            new(){id="Hills",name="Вовчі горби",what="шкури на чоботи й обладунок",at=new(318,340),turn=220,good=Item.Hide,perDay=8,men=5,edge=1.25f},
            new(){id="Ruins",name="Руїни замку",what="мито з торгового шляху",at=new(291,-284),turn=330,good=Item.Coin,perDay=140,men=6,edge=1.4f},
            new(){id="ThroneTsar",name="Двір воєводи, Путивль",what="данина царських міст",at=new(0,306),turn=180,good=Item.Coin,perDay=220,men=5,edge=1.5f,throne=true,seat=Side.Tsar,key="Mine"},
            new(){id="ThroneKhan",name="Двір бея, Ор-Капи",what="данина ханських воріт",at=new(22,-310),turn=0,good=Item.Coin,perDay=220,men=5,edge=1.5f,throne=true,seat=Side.Khan,key="Salt"},
            new(){id="ThroneFree",name="Двір на Січі",what="частка січової скарбниці",at=new(158,-222),turn=270,good=Item.Coin,perDay=220,men=5,edge=1.5f,throne=true,seat=Side.Free,key="Bor"}
        };
        [Header("The band")] public float wake=75, sleep=130, notice=24, leash=34;
        [Tooltip("The band grows with what the strongest of those who came has already taken: nothing yet, one place, two. Then it is whole")] public int[] bands={2,3,4}; public float[] edges={.55f,.7f,.85f};
        [Tooltip("For every player after the first one")] public int more=1;
        public float perPlayer=.12f, elder=1.7f, champion=3.4f, blow=1.1f;
        [Header("The flag")] public float ring=7, hold=6;
        [Tooltip("Days until the robbers are back, days a guard adds, the most days ahead, how many days of goods pile up")] public float days=3, guard=3, most=9, piles=3;
        public int guardCoins=70, chest=60;
        [Header("The throne")] public int holdings=3;
        public int prize=700;
        [Tooltip("Days the ruler pays, game hours until one may try again")] public float reign=4, again=12;
        public float forceLost=22, goldLost=25;
        [Header("What a throne gives for good")] public float blade=1.1f, income=1.5f, horse=1.12f, cheap=.5f;
        [Header("The wagon")] public Vector2[] stops={new(22,-292),new(-284,7),new(1,288),new(296,24),new(134,-222)};
        // Bend after bend, from every gate to the next one.
        public static readonly Vector2[][] route={
            new Vector2[]{new(23,-278),new(28,-250),new(-20,-262),new(-80,-250),new(-140,-272),new(-200,-262),new(-262,-268),new(-284,-214),new(-270,-140),new(-284,-70),new(-270,6),new(-284,7)},
            new Vector2[]{new(-272,8),new(-286,84),new(-272,150),new(-286,214),new(-270,262),new(-214,256),new(-150,268),new(-96,250),new(-40,262),new(3,250),new(1,274),new(1,288)},
            new Vector2[]{new(40,286),new(80,292),new(112,297),new(137,298),new(170,296),new(205,288),new(236,276),new(256,268),new(262,246),new(274,190),new(258,134),new(268,76),new(258,24),new(296,24)},
            new Vector2[]{new(262,23),new(272,-30),new(262,-90),new(276,-150),new(268,-214),new(284,-262),new(250,-282),new(212,-286),new(176,-276),new(152,-285),new(150,-276),new(136,-248),new(134,-222)},
            new Vector2[]{new(136,-248),new(150,-276),new(152,-285),new(140,-292),new(110,-301),new(98,-293),new(84,-288),new(60,-286),new(38,-284),new(23,-278),new(22,-292)}
        };
        [Tooltip("Game hours at a gate, how near a companion walks, coins for a real second beside it, the most, the least seconds")] public float stay=1.5f, beside=26, perSecond=1.1f, least=35;
        public int most1=260, ambush=3;
        [Header("The road from one thing to the next")] public PathStep[] path=
        {
            new(){key="claim",text="Відбийте перше володіння у ватаги",coins=80},
            new(){key="collect",text="Заберіть товар зі свого володіння: станьте коло його прапора",coins=40},
            new(){key="guard",text="Найміть варту для володіння: ‹K›, вкладка «Володіння»",coins=60},
            new(){key="wagon",text="Проведіть торговий віз від столиці до столиці",coins=100},
            new(){key="course",text="Здобудьте свідоцтво: наука відчиняє посади",coins=100},
            new(){key="three",text="Тримайте три володіння водночас",coins=150},
            new(){key="march",text="Виграйте похід на заставу: збір коло прапора війська",coins=150},
            new(){key="office",text="Здобудьте посаду у своїй державі",coins=200},
            new(){key="envoy",text="Привезіть угоду від чужого правителя",coins=200},
            new(){key="throne",text="Візьміть трон чужого правителя: три володіння й війна між державами",coins=400},
            new(){key="king",text="Візьміть королівський двір",coins=600},
            new(){key="all",text="Підкоріть усі престоли, до яких дотягнеться ваша держава",coins=2000}
        };
    }

    [Serializable] public sealed class LairData { public string id="", who="", name=""; public Side flag; public double until, since; }
    [Serializable] public sealed class PathData { public string who=""; public int step, claims, collects, guards, wagons, marches, envoys, thrones; }
    [Serializable] public sealed class LairsData
    {
        public LairData[] lairs={}; public PathData[] paths={};
        // Which way the wagon goes and when it leaves.
        public int stop; public double leaves;
        internal bool Fine()=>lairs!=null && paths!=null && Array.TrueForAll(lairs,l=>l!=null && l.id!=null && l.who!=null && l.name!=null && l.flag<=Side.Khan && !double.IsNaN(l.until+l.since)) &&
            Array.TrueForAll(paths,p=>p!=null && p.who!=null && p.step>=0 && p.claims>=0) && !double.IsNaN(leaves);
    }

    public sealed partial class HamletServer
    {
        public LairRules Wilds=>farm.lairs;
        LairsData realmLand=new();
        Rover[] rovers=Array.Empty<Rover>();
        Carter carter;
        // A place whose band can be seen now, or a ruler who was challenged. Several may be fought for at the same time.
        sealed class Clash { public Lair at; public readonly List<Rover> men=new(); public bool challenged; public float holdFor, lonely; }
        readonly List<Clash> clashes=new();
        bool ambushed;
        // Those who wait for the wagon.
        readonly List<Rover> band=new();
        Clash ClashAt(Lair l)=>clashes.Find(s=>s.at==l);
        bool Busy(Rover r)=>Hunts(r) || band.Contains(r) || clashes.Exists(s=>s.men.Contains(r));
        public int MenAt(Lair l)=>ClashAt(l)?.men.Count ?? 0;
        readonly Dictionary<string,float> walked=new();
        readonly Dictionary<string,double> beaten=new();
        float lairLook, stuck;
        int bend;

        // ------------------------------------------------------------ what everybody can see
        string Myself=>Visiting?"":Owner;
        public Carter Wagon=>carter;
        LairData DataOf(string id)=>Array.Find(realmLand.lairs,l=>l.id==id);
        // Who holds it now, or null when it is the robbers' or the ruler's.
        public LairData HolderOf(Lair l)=>DataOf(l.id) is {} d && Seconds<d.until?d:null;
        public bool Mine(Lair l)=>HolderOf(l)?.who==Myself;
        public Vector3 SpotOf(Lair l)=>Grounded(l.at);
        public int Pile(Lair l)=>HolderOf(l) is {} d?PileOf(l,d):0;
        int PileOf(Lair l,LairData d)=>Mathf.FloorToInt((float)Math.Min(Wilds.piles,(Seconds-d.since)/86400)*l.perDay*(Trophy(d.who,Side.Tsar)?Wilds.income:1));
        int HoldingsOf(string who)=>Wilds.places.Count(l=>!l.throne && HolderOf(l)?.who==who);
        public int Holdings=>HoldingsOf(Myself);
        PathData PathOf(string who)
        {
            if(Array.Find(realmLand.paths,p=>p.who==who) is {} p) return p;
            p=new PathData{who=who};
            if(!Visiting) { Array.Resize(ref realmLand.paths,realmLand.paths.Length+1); realmLand.paths[^1]=p; }
            return p;
        }
        public PathData MyPath=>PathOf(Myself);
        public PathStep NextStep=>MyPath.step<Wilds.path.Length?Wilds.path[MyPath.step]:null;
        // A throne that was taken once gives its gift for good.
        internal bool Trophy(string who,Side of)=>Array.Find(realmLand.paths,p=>p.who==who) is {} p && (p.thrones>>(int)of&1)==1;
        public bool Trophy(Side of)=>Trophy(Myself,of);
        public static string GiftOf(Side s)=>s switch { Side.Crown=>"удари шаблею й сокирою на 10% сильніші", Side.Tsar=>"володіння дають у півтора раза більше", Side.Khan=>"кінь скаче на 12% швидше", Side.Free=>"варта для володінь удвічі дешевша", _=>"" };
        internal float Gallop(Fighter f)=>Trophy(f==Hero?Myself:f.Key,Side.Khan)?Wilds.horse:1;
        internal float Blade(Fighter f)=>(Trophy(f.Key,Side.Crown)?Wilds.blade:1)*(Has(f,Boon.Hand)?Firms.hand:1);
        public int GuardPrice=>Mathf.RoundToInt(Wilds.guardCoins*(Trophy(Side.Free)?Wilds.cheap:1));

        // Where the next step waits.
        public Vector3? StepSpot()
        {
            var at=player.transform.position;
            Lair Near(Func<Lair,bool> which)=>Wilds.places.Where(l=>!l.throne && which(l)).OrderBy(l=>l.edge*300+(SpotOf(l)-at).magnitude*.5f).FirstOrDefault();
            switch(NextStep?.key)
            {
                case "claim": case "three": return Near(l=>HolderOf(l)==null) is {} a?SpotOf(a):null;
                case "collect": case "guard": return (Near(Mine) ?? Near(l=>HolderOf(l)==null)) is {} b?SpotOf(b):null;
                case "wagon": return carter?carter.transform.position:null;
                case "march": return MusterOf(MySide);
                case "king": return SpotOf(PostNamed(Court));
                case "throne": case "all": return Wilds.places.Where(l=>l.throne && l.seat!=MySide && !Trophy(l.seat)).OrderBy(l=>PactOf(MySide,l.seat)==Pact.War?0:1).FirstOrDefault() is {} t?SpotOf(t):SpotOf(PostNamed(Court));
                default: return Array.Find(folk,n=>n && n.home==Ruler(MySide)) is {} ruler?ruler.transform.position:null;
            }
        }

        // ------------------------------------------------------------ the file and the letters
        void InitLairs()
        {
            chases.Clear();
            rovers=Array.ConvertAll(Array.FindAll(wild,p=>p is Rover and not Carter),p=>(Rover)p);
            carter=Array.Find(wild,p=>p is Carter) as Carter;
            Disband();
        }
        LairsData LairsFor(string who)
        {
            var d=JsonUtility.FromJson<LairsData>(JsonUtility.ToJson(realmLand));
            if(who==null) return d;
            // Nobody learns another one's key, only his name.
            foreach(var l in d.lairs) l.who=l.who==who?"":"?";
            d.paths=d.paths.Where(p=>p.who==who).ToArray();
            foreach(var p in d.paths) p.who="";
            return d;
        }
        void RestoreLairs(LairsData d)
        {
            realmLand=d!=null && d.Fine()?d:new LairsData();
            if(!Visiting) { Disband(); if(carter && carter.gameObject.activeSelf) carter.Vanish(); }
        }

        // ------------------------------------------------------------ every frame, on the host only
        float emptyTold;
        void LairTick(float dt)
        {
            if(rovers.Length==0) return;
            foreach(var s in clashes.ToArray()) FightFor(s,dt);
            WagonTick(dt);
            if(Time.time<lairLook) return;
            lairLook=Time.time+.5f;
            foreach(var d in realmLand.lairs)
            {
                if(d.until<=0 || Seconds<d.until) continue;
                d.until=0;
                if(LairNamed(d.id) is {} l && Fighters.Find(f=>f.Key==d.who) is {} f) Say(f,l.throne?$"{l.name}: правитель повернувся, данини більше немає":$"Ватага знову сидить на місці «{l.name}»");
                d.who=""; FolkRevision++;
            }
            foreach(var f in Fighters)
            {
                if(f.Gone || f.Helpless || f==Hero && !Hosted) continue;
                Lair next=null; float near=Wilds.wake;
                foreach(var l in Wilds.places) if(!l.throne && HolderOf(l)==null) { float far=Vector3.Distance(f.Place,SpotOf(l)); if(far<near) { near=far; next=l; } }
                // There are only so many robbers. Whoever comes when all of them fight elsewhere must know why the place is empty.
                if(next!=null && ClashAt(next)==null && !Rouse(next) && near<Wilds.ring && Time.time>emptyTold) { emptyTold=Time.time+20; Say(f,"Усі ватаги зараз б’ються в інших місцях. Зачекайте, ця повернеться"); }
            }
            foreach(var l in Wilds.places) if(HolderOf(l) is {} d) foreach(var f in Fighters) if(f.Key==d.who && !f.Gone && !f.Helpless && Vector3.Distance(f.Place,SpotOf(l))<Wilds.ring) Fetch(f,l,d);
            foreach(var f in Fighters) if(!f.Gone) Onward(f);
        }
        Lair LairNamed(string id)=>Array.Find(Wilds.places,l=>l.id==id);
        List<Fighter> Around(Vector3 at,float far)=>Fighters.FindAll(f=>!f.Gone && Vector3.Distance(f.Place,at)<far);
        void Disband()
        {
            foreach(var r in rovers) if(r.gameObject.activeSelf && !Hunts(r)) r.Vanish();
            band.Clear(); clashes.Clear(); ambushed=false;
        }
        void Disband(Clash s) { foreach(var r in s.men) if(r.gameObject.activeSelf) r.Vanish(); clashes.Remove(s); }
        bool Rouse(Lair l)
        {
            if(ClashAt(l) is {} old) Disband(old);
            var s=new Clash{at=l};
            var at=SpotOf(l);
            int others=Mathf.Max(0,Around(at,Wilds.sleep).Count-1);
            // Whoever is new to this meets a small band, and the next one is a little larger.
            int won=l.throne?int.MaxValue:Around(at,Wilds.sleep).Select(f=>PathOf(f.Key).claims).DefaultIfEmpty(0).Max();
            bool easy=won<Wilds.bands.Length;
            int need=easy?Mathf.Min(l.men,Wilds.bands[won]):l.men;
            var men=rovers.Where(r=>!Busy(r) && !r.Stands && (l.throne?!r.lawless && r.side==l.seat:r.lawless)).OrderByDescending(r=>r.first).ThenBy(r=>r.gameObject.activeSelf).Take(need+Wilds.more*others).ToArray();
            // A place is not given away because its men are busy elsewhere.
            if(men.Length==0 || !l.throne && men.Length<Mathf.Min(need,4)) return false;
            for(int i=0;i<men.Length;i++)
            {
                var m=men[i];
                var way=Quaternion.Euler(0,l.turn+(i==0?0:360f*i/men.Length),0)*Vector3.forward;
                float edge=l.edge*(easy?Wilds.edges[won]:1)*(1+Wilds.perPlayer*others)*(i==0?l.throne?Wilds.champion:Wilds.elder:1);
                m.Grade=l.throne?2:1;
                m.Post(Spread(at+way*(i==0?2.4f:4.2f)),at+way*20,false,edge,i==0?Wilds.blow:1,i==0);
                m.Fresh();
                m.Station(m.Place,m.Facing,false,Wilds.notice,Wilds.leash);
                s.men.Add(m);
            }
            clashes.Add(s);
            Speak(men[0],l.throne?"Хочеш трон? Візьми, якщо подужаєш!":"Чого треба? Це наше місце!");
            foreach(var f in Around(at,Wilds.sleep)) Say(f,l.throne?$"{l.name}: поборник правителя виходить на бій":$"«{l.name}» тримає ватага, {men.Length}  •  розбийте її й станьте коло прапора");
            return true;
        }
        void FightFor(Clash s,float dt)
        {
            var l=s.at;
            var at=SpotOf(l);
            var near=Around(at,Wilds.sleep);
            s.lonely=near.Exists(f=>!f.Helpless)?0:s.lonely+dt;
            if(s.lonely>(s.challenged?8:3))
            {
                if(s.challenged) foreach(var f in Fighters) Say(f,$"{l.name}: трон устояв");
                if(s.challenged) beaten[l.id]=Seconds+Wilds.again*3600;
                Disband(s);
                return;
            }
            if(s.men.Exists(r=>r.Stands)) { s.holdFor=0; return; }
            var men=near.FindAll(f=>!f.Helpless && Vector3.Distance(f.Place,at)<Wilds.ring);
            s.holdFor=men.Count>0?s.holdFor+dt:0;
            if(s.holdFor<Wilds.hold) return;
            Claim(men.OrderBy(f=>HoldingsOf(f.Key)).First(),l,near);
        }
        internal void Claim(Fighter f,Lair l,List<Fighter> near)
        {
            var d=DataOf(l.id);
            if(d==null) { Array.Resize(ref realmLand.lairs,realmLand.lairs.Length+1); realmLand.lairs[^1]=d=new LairData{id=l.id}; }
            d.who=f.Key; d.name=CallName(f); d.flag=Flag(f); d.since=Seconds;
            d.until=Seconds+(l.throne?Wilds.reign:Wilds.days)*86400;
            int coins=l.throne?Wilds.prize:Mathf.RoundToInt(Wilds.chest*l.edge);
            foreach(var x in near) { if(x.Helpless) continue; x.Bag.Add(Item.Coin,x==f?coins:coins/2); Train(x,Skill.Melee,l.throne?8:3); Deed(x,Course.Tactics,1); }
            var mine=PathOf(f.Key);
            if(l.throne)
            {
                foreach(var x in near) if(!x.Helpless && Flag(x)!=l.seat) PathOf(x.Key).thrones|=1<<(int)l.seat;
                var he=PowerOf(l.seat); he.force=Mathf.Max(0,he.force-Wilds.forceLost); he.gold=Mathf.Max(0,he.gold-Wilds.goldLost);
                PowerOf(d.flag).gold+=Wilds.goldLost;
                if(Between(d.flag,l.seat) is {} pair) { Seal(pair,Pact.Truce); Shift(pair,-10); }
                News($"{CallName(f)} бере трон: {Realm(l.seat)} просить перемир’я й платить данину");
                Say(f,$"Трон ваш  •  +{coins}, назавжди: {GiftOf(l.seat)}");
            }
            else
            {
                mine.claims++;
                if(TiesOf(f.Key) is {} t && Flag(f)!=Side.Free) Warm(RegardOf(t,Ruler(f.Side)),2);
                PowerOf(d.flag).gold+=4;
                foreach(var x in Fighters) Say(x,x==f?$"«{l.name}» ваше  •  +{coins}, щодня {l.perDay}: {l.what}":$"{CallName(f)} тримає «{l.name}»");
            }
            // The fallen lie where they are, the place is quiet.
            if(ClashAt(l) is {} over) clashes.Remove(over);
            FolkRevision++; SaveSoon();
        }
        void Fetch(Fighter f,Lair l,LairData d)
        {
            int pile=PileOf(l,d);
            if(pile<Mathf.Max(1,l.perDay/8)) return;
            int got=0;
            if(f.Bag.Add(l.good,pile)) got=pile; else while(got<pile && f.Bag.Add(l.good,1)) got++;
            if(got==0) return;
            // What did not fit stays by the flag.
            d.since=got==pile?Seconds:Seconds-(pile-got)/(double)l.perDay/(Trophy(d.who,Side.Tsar)?Wilds.income:1)*86400;
            PathOf(f.Key).collects++;
            Say(f,$"«{l.name}»: {Labels.Name(l.good).ToLower()} +{got}");
            FolkRevision++; SaveSoon();
        }

        // ------------------------------------------------------------ a guard and a challenge
        public string Refuses(Lair l)
        {
            if(!l.throne) return null;
            var flag=MyFlag;
            if(flag==l.seat) return "Свого правителя не скидають";
            if(HolderOf(l)!=null) return "Цей правитель уже платить данину";
            if(PactOf(flag,l.seat)!=Pact.War) return $"Між державами немає війни: {NameOf(PactOf(flag,l.seat))}. Порадьте війну у своїй раді";
            if(LairNamed(l.key) is {} k && !Mine(k)) return $"Спершу візьміть «{k.name}», звідти рукою подати";
            if(Holdings<Wilds.holdings) return $"Потрібно володінь: {Wilds.holdings}, маєте {Holdings}";
            return null;
        }
        // 0 a guard for a holding, 1 a challenge for a throne.
        public bool Holding(string sender,byte what,Lair l)
        {
            if(!Active || sender!=Owner || Helpless || l==null) return false;
            int i=Array.IndexOf(Wilds.places,l);
            if(Visiting) { if(!Link.Current) return false; Link.Current.AskLair(what,i); return true; }
            var word=ServeLair(Hero,what,i,out bool ok);
            if(word!=null) Report(word);
            return ok;
        }
        internal string ServeLair(Fighter f,byte what,int i,out bool ok)
        {
            ok=false;
            if((uint)i>=(uint)Wilds.places.Length || f.Helpless) return null;
            var l=Wilds.places[i];
            var d=HolderOf(l);
            if(what==0)
            {
                if(l.throne || d?.who!=f.Key) return "Це не ваше володіння";
                if(d.until-Seconds>(Wilds.most-Wilds.guard)*86400) return "Варта вже найнята надовго";
                int price=Mathf.RoundToInt(Wilds.guardCoins*(Trophy(f.Key,Side.Free)?Wilds.cheap:1));
                if(!f.Bag.Take(Item.Coin,price)) return $"Потрібно монет: {price}";
                d.until+=Wilds.guard*86400;
                PathOf(f.Key).guards++;
                ok=true; FolkRevision++; SaveSoon();
                return $"Варта стереже «{l.name}» ще {Wilds.guard:0} дні";
            }
            if(!l.throne) return null;
            var flag=Flag(f);
            if(flag==l.seat || d!=null || PactOf(flag,l.seat)!=Pact.War || HoldingsOf(f.Key)<Wilds.holdings || LairNamed(l.key) is {} k && HolderOf(k)?.who!=f.Key) return "Кинути виклик ще рано";
            if(beaten.TryGetValue(l.id,out double until) && Seconds<until) return "Поборник відпочиває. Приходьте згодом";
            if(Vector3.Distance(f.Place,SpotOf(l))>60) return "Виклик кидають у дворі правителя";
            if(ClashAt(l)!=null) return "Тут уже б’ються, зачекайте";
            ok=Rouse(l);
            if(ok) ClashAt(l).challenged=true;
            return ok?"Виклик прийнято! Поборник чекає посеред двору":null;
        }

        // ------------------------------------------------------------ the men of the band
        Transform Prowl(Rover me)
        {
            if(Hunts(me)) return Hunted(me);
            if(me is Carter || !band.Contains(me) && !clashes.Exists(s=>s.men.Contains(me))) return null;
            Transform best=null;
            float near=me.Notice;
            foreach(var f in Fighters)
            {
                if(f.Spared || f.Gone) continue;
                float d=Vector3.Distance(f.Place,me.transform.position);
                if(d>=near || Vector3.Distance(f.Place,me.Place)>me.Leash) continue;
                near=d; best=f.At;
            }
            return best;
        }
        bool Strikable(Fighter f,Rover r)=>r is not Carter && r.Alive && !Patrols(r) && (r.lawless || r.side!=Flag(f));
        void Beaten(Rover t)
        {
            if(t.lawless) foreach(var f in Around(t.transform.position,40)) TaleDeed(f,"band");
            var s=clashes.Find(o=>o.men.Contains(t));
            foreach(var x in s?.men ?? band) if(x!=t && x.Stands) x.Spirit.Shake(t.first?War.elderFell:hunt.morale.friendFell*.5f,hunt.morale);
            if(t.first && s!=null) foreach(var f in Around(t.transform.position,40)) Say(f,t.lawless?"Отаман ватаги поліг":"Поборник поліг  •  варта хитається");
            if(s!=null && !s.men.Exists(r=>r.Stands)) foreach(var f in Around(SpotOf(s.at),50)) Say(f,"Місце вільне  •  станьте коло прапора");
        }

        // ------------------------------------------------------------ the wagon on the ring of roads
        // Test a complete trade loop without waiting for scheduled departures.
        int circuitLegs,circuitCrossings;
        float traceAt;
        bool previouslyAfloat;
        Vector3 lastCart;
        internal bool CircuitTrial;
        void WagonTick(float dt)
        {
            if(!carter) return;
            int n=Wilds.stops.Length;
            var from=Grounded(Wilds.stops[realmLand.stop%n]);
            var to=Grounded(Wilds.stops[(realmLand.stop+1)%n]);
            if(!carter.gameObject.activeSelf || !carter.Alive)
            {
                carter.Post(Spread(from),to,false);
                carter.Fresh();
                realmLand.leaves=Math.Max(realmLand.leaves,Seconds+Wilds.stay*3600);
                walked.Clear(); stuck=0; bend=0;
            }
            if(CircuitTrial){
                realmLand.leaves=0;
                var pos=carter.transform.position;
                bool afloat=!carter.Agent.updatePosition;
                if(afloat&&!previouslyAfloat)circuitCrossings++;
                if(traceAt>0 && Vector3.Distance(lastCart,pos)>16)Debug.LogError($"CIRCUIT JUMP {lastCart} {pos}");
                previouslyAfloat=afloat;lastCart=pos;
                if(Time.unscaledTime>=traceAt){
                    traceAt=Time.unscaledTime+10;
                    Debug.Log($"CIRCUIT {realmLand.stop} bend {bend} at {pos} speed {carter.Agent.velocity.magnitude} cargo {circuitCrossings}");
                }
            }
            if(Seconds<realmLand.leaves) { carter.Station(carter.transform.position,to,false,0,0); return; }
            bool danger=band.Count>0 && band.Exists(r=>r.Stands && Vector3.Distance(r.transform.position,carter.transform.position)<40);
            var with=Around(carter.transform.position,Wilds.beside);
            var ferry=GetComponent<Ferry48>();
            var bends=ferry?.Leg(realmLand.stop)??LairRules.route[realmLand.stop%LairRules.route.Length];
            var next=Spread(Grounded(bends[Mathf.Min(bend,bends.Length-1)]));
            if(ferry && ferry.Carry(carter,Grounded(bends[Mathf.Min(bend,bends.Length-1)]))){stuck=0;return;}
            if(!danger && bend<bends.Length-1 && Vector3.Distance(carter.transform.position,next)<4) { bend++; stuck=0; return; }
            carter.Station(danger?carter.transform.position:next,danger?carter.transform.position+carter.transform.forward:next,!danger,0,0);
            if(!danger)
            {
                foreach(var f in with) if(!f.Helpless) { walked.TryGetValue(f.Key,out float had); if(had==0) Say(f,"Ви йдете з торговим возом  •  тримайтеся поруч до брами"); walked[f.Key]=had+dt; }
                stuck+=dt;
                if(!ambushed && with.Exists(f=>walked.TryGetValue(f.Key,out float w) && w>Wilds.least*.6f) && Wilds.places.Any(l=>!l.throne && HolderOf(l)==null)) Ambush(with);
            }
            if(band.Count>0 && !band.Exists(r=>r.Stands)) { band.Clear(); foreach(var f in with) Say(f,"Напад відбито  •  віз рушає далі"); }
            else if(band.Count>0 && with.Count==0) { foreach(var r in band) r.Vanish(); band.Clear(); }
            if(stuck>90) { if(ferry)ferry.Rescues++; carter.Agent.Warp(next); stuck=0; return; }
            if(bend==bends.Length-1 && Vector3.Distance(carter.transform.position,next)<4) Arrived();
        }
        void Ambush(List<Fighter> with)
        {
            ambushed=true;
            var ahead=carter.transform.position+carter.transform.forward*26;
            int i=0;
            foreach(var r in Idle(r=>r.lawless).Take(Wilds.ambush+with.Count-1))
            {
                r.Grade=0;
                r.Post(Spread(ahead+new Vector3((i%3-1)*2,0,i/3*2)),carter.transform.position,false);
                r.Fresh();
                r.Station(Spread(carter.transform.position+Quaternion.Euler(0,i++*70,0)*Vector3.forward*3),carter.transform.position,true,40,60);
                band.Add(r);
            }
            foreach(var f in with) Say(f,"Засідка! Боронити віз!");
        }
        void Arrived()
        {
            int n=Wilds.stops.Length;
            foreach(var f in Around(carter.transform.position,Wilds.beside*2))
            {
                if(f.Helpless || !walked.TryGetValue(f.Key,out float s) || s<Wilds.least) continue;
                int coins=Mathf.Min(Wilds.most1,Mathf.RoundToInt(40+s*Wilds.perSecond));
                f.Bag.Add(Item.Coin,coins);
                PathOf(f.Key).wagons++;
                Deed(f,Course.Finance,2);
                Say(f,$"Віз дійшов до брами  •  +{coins}");
            }
            // Trade feeds both treasuries.
            foreach(var s in new[]{Side.Khan,Side.Free,Side.Tsar}) PowerOf(s).gold=Mathf.Min(200,PowerOf(s).gold+1);
            realmLand.stop=(realmLand.stop+1)%n;
            if(CircuitTrial){
                Debug.Log($"ARRIVED48 {realmLand.stop} legs {++circuitLegs} cargo {circuitCrossings} rescues {GetComponent<Ferry48>().Rescues}");
                if(circuitLegs==n)Application.Quit(circuitCrossings==2 && GetComponent<Ferry48>().Rescues==0?0:1);
            }
            realmLand.leaves=Seconds+Wilds.stay*3600;
            walked.Clear(); ambushed=false; stuck=0; bend=0;
            FolkRevision++; SaveSoon();
        }

        // ------------------------------------------------------------ the road from one thing to the next
        // Everything he can still take: his own ruler and his allies are left out.
        bool Everything(Fighter f,PathData p)
        {
            bool all=(p.thrones>>(int)Side.Crown&1)==1 || Flag(f)==Side.Crown;
            foreach(var l in Wilds.places) if(l.throne && l.seat!=Flag(f) && PactOf(Flag(f),l.seat)!=Pact.Alliance && (p.thrones>>(int)l.seat&1)==0) all=false;
            return all && p.thrones!=0;
        }
        void Onward(Fighter f)
        {
            var p=PathOf(f.Key);
            if(p.step>=Wilds.path.Length) return;
            var s=Wilds.path[p.step];
            bool done=s.key switch
            {
                "claim"=>p.claims>0, "collect"=>p.collects>0, "guard"=>p.guards>0, "wagon"=>p.wagons>0, "three"=>HoldingsOf(f.Key)>=3, "march"=>p.marches>0, "envoy"=>p.envoys>0,
                "course"=>Enum.GetValues(typeof(Course)).Cast<Course>().Any(c=>Knows(f,c)), "office"=>Held(f)!=null || Flag(f)==Side.Free,
                "throne"=>(p.thrones&~(1<<(int)Side.Crown))!=0, "king"=>(p.thrones>>(int)Side.Crown&1)==1 || Flag(f)==Side.Crown, _=>Everything(f,p)
            };
            if(!done) return;
            p.step++;
            f.Bag.Add(Item.Coin,s.coins);
            Say(f,p.step<Wilds.path.Length?$"Шлях: +{s.coins}  •  далі: {Wilds.path[p.step].text.ToLower()}":$"Шлях пройдено! +{s.coins}  •  про вас співатимуть кобзарі");
            FolkRevision++; SaveSoon();
        }
    }
}

