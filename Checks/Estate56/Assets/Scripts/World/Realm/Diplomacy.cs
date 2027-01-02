using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Conclusion.World
{
    public enum Pact : byte { None, Truce, Trade, Alliance, War }
    // How an envoy speaks.
    public enum Tone : byte { Firm, Kind, Sly }

    [Serializable] public sealed class PowerData { public Side side; public float force=60, gold=60; }
    [Serializable] public sealed class PairData { public Side a, b; public float liking; public Pact pact; public double until; }
    // One embassy. An empty key is the player who reads the letter.
    [Serializable] public sealed class EnvoyData
    {
        public string who="";
        public Side from, to;
        // Nothing yet, rounds of the talk, the way home.
        public int round, seed;
        public bool answered;
        public float score;
        public double until;
        public string outcome="";
        public int pay;
    }
    [Serializable] public sealed class CounselData { public string who=""; public int day=-1; }
    [Serializable] public sealed class PowersData
    {
        public PowerData[] powers={}; public PairData[] pairs={}; public EnvoyData[] envoys={}; public CounselData[] counsels={}; public string[] news={}; public double next;
        internal bool Fine()=>powers!=null && pairs!=null && envoys!=null && counsels!=null && news!=null && news.Length<=40 &&
            Array.TrueForAll(powers,p=>p!=null && p.side<=Side.Khan && p.force>=0 && p.force<=100 && p.gold>=0 && p.gold<1e6f) &&
            Array.TrueForAll(pairs,p=>p!=null && p.a<=Side.Khan && p.b<=Side.Khan && Mathf.Abs(p.liking)<=100 && p.pact<=Pact.War && !double.IsNaN(p.until)) &&
            Array.TrueForAll(envoys,e=>e!=null && e.who!=null && e.outcome!=null && e.from<=Side.Khan && e.to<=Side.Khan && e.round>=0 && e.round<=4 && !float.IsNaN(e.score) && !double.IsNaN(e.until)) &&
            Array.TrueForAll(counsels,c=>c!=null && c.who!=null);
    }

    // Ours [ПРОПОЗИЦІЯ]: five rulers with wishes of their own. The start is what 1648 looked like, every number is a [ТЕСТ].
    [Serializable] public sealed class PowerRules
    {
        [Tooltip("Game hours between two deeds of the rulers")] public float every=8;
        [Tooltip("Days of a truce")] public float truce=4;
        [Tooltip("Regard for an embassy, and for a word in the council")] public float trusts=25, listens=50;
        [Tooltip("Game hours to come to the other ruler and back")] public float road=60;
        [Tooltip("A right and a wrong tone, the certificate, and the score that makes a pact")] public float right=12, wrong=-10, learned=6, enough=34;
        [Tooltip("At the gate of an enemy, a trade partner, an ally")] public float war=2, trade=.5f, ally;
        [Tooltip("What a land at war pays more for goods, and how much bolder the robbers are for every war of his land")] public float dear=1.25f, unrest=.25f;
        public int reward=90, success=160;
        public PairData[] start={
            new(){a=Side.Host,b=Side.Crown,liking=-60,pact=Pact.War}, new(){a=Side.Host,b=Side.Khan,liking=48,pact=Pact.Alliance},
            new(){a=Side.Host,b=Side.Tsar,liking=18}, new(){a=Side.Host,b=Side.Free,liking=60,pact=Pact.Alliance},
            new(){a=Side.Crown,b=Side.Khan,liking=-50,pact=Pact.War}, new(){a=Side.Crown,b=Side.Tsar,liking=-12},
            new(){a=Side.Crown,b=Side.Free,liking=-52,pact=Pact.War}, new(){a=Side.Tsar,b=Side.Khan,liking=-38}, new(){a=Side.Free,b=Side.Tsar,liking=12}, new(){a=Side.Free,b=Side.Khan,liking=-15}
        };
        public PowerData[] powers={ new(){side=Side.Host,force=62,gold=45}, new(){side=Side.Crown,force=70,gold=80}, new(){side=Side.Free,force=48,gold=30}, new(){side=Side.Tsar,force=74,gold=75}, new(){side=Side.Khan,force=66,gold=50} };
        // What each of them likes best, and what else may be brought.
        public static Item Taste(Side s)=>s switch { Side.Crown=>Item.Mead, Side.Free=>Item.Musket, Side.Tsar=>Item.BigFish, Side.Khan=>Item.Sabre, _=>Item.Armour };
        public static readonly (Item item,int n,float worth)[] gifts={(Item.BigFish,1,10),(Item.Mead,6,8),(Item.Sabre,1,9),(Item.Armour,1,11),(Item.Musket,1,14)};
    }

    public sealed partial class HamletServer
    {
        internal PowerRules Politics=>farm.powers;
        PowersData world=new();
        public PowersData World=>world;
        public static readonly Side[] States5={Side.Host,Side.Crown,Side.Tsar,Side.Khan,Side.Free};
        public static string Ruler(Side s)=>s switch { Side.Crown=>"Castle", Side.Tsar=>"Voivode", Side.Khan=>"OrBey", Side.Free=>"Kosh", _=>"Hetman" };
        public static bool Reigns(FolkHouse h)=>h!=null && Ruler(h.Rule.side)==h.Rule.id;
        public PowerData PowerOf(Side s)=>Array.Find(world.powers,p=>p.side==s) ?? new PowerData{side=s};
        public PairData Between(Side a,Side b)=>Array.Find(world.pairs,p=>p.a==a && p.b==b || p.a==b && p.b==a);
        public Pact PactOf(Side a,Side b)=>a==b?Pact.Alliance:Between(a,b)?.pact ?? Pact.None;
        public int WarsOf(Side s)=>world.pairs.Count(p=>p.pact==Pact.War && (p.a==s || p.b==s));
        public static string NameOf(Pact p)=>p switch { Pact.Truce=>"перемир’я", Pact.Trade=>"торговий договір", Pact.Alliance=>"союз", Pact.War=>"війна", _=>"без угод" };
        public static string Realm(Side s)=>s switch { Side.Crown=>"Річ Посполита", Side.Tsar=>"Московське царство", Side.Khan=>"Кримське ханство", Side.Free=>"Запорозька Січ", _=>"Гетьманщина" };
        public EnvoyData Embassy=>EnvoyOf(Visiting?"":Owner);
        EnvoyData EnvoyOf(string who)=>Array.Find(world.envoys,e=>e.who==who);

        void FoundPowers()
        {
            var r=Politics;
            world=new PowersData{powers=Array.ConvertAll(r.powers,p=>new PowerData{side=p.side,force=p.force,gold=p.gold}),pairs=Array.ConvertAll(r.start,p=>new PairData{a=p.a,b=p.b,liking=p.liking,pact=p.pact}),next=Seconds+r.every*3600};
        }
        void RestorePowers(PowersData d)
        {
            // An older world wakes up in 1648.
            if(d==null || d.powers==null || d.powers.Length==0 || d.pairs==null || d.pairs.Length==0) { if(!Visiting) FoundPowers(); return; }
            world=d;
        }
        // A guest sees his own embassy and nobody else's.
        PowersData PowersFor(string who)
        {
            var d=JsonUtility.FromJson<PowersData>(JsonUtility.ToJson(world));
            if(who==null) return d;
            d.envoys=d.envoys.Where(e=>e.who==who).ToArray();
            foreach(var e in d.envoys) e.who="";
            d.counsels=d.counsels.Where(c=>c.who==who).ToArray();
            foreach(var c in d.counsels) c.who="";
            return d;
        }

        // ------------------------------------------------------------ what the rulers do by themselves
        void PowersTick()
        {
            if(world.powers.Length==0) FoundPowers();
            foreach(var p in world.pairs) if(p.pact==Pact.Truce && Seconds>=p.until) { p.pact=p.liking<-30?Pact.War:Pact.None; News(p.pact==Pact.War?$"Перемир’я скінчилося: {Realm(p.a)} і {Realm(p.b)} знову воюють":$"Перемир’я скінчилося, але {Realm(p.a)} і {Realm(p.b)} меча не піднімають"); }
            if(world.envoys.Any(e=>Seconds>=e.until))
            {
                foreach(var e in world.envoys) if(Seconds>=e.until && Fighters.Find(f=>f.Key==e.who) is {} f) Say(f,"Посольство запізнилося, лист утратив силу");
                world.envoys=world.envoys.Where(e=>Seconds<e.until).ToArray(); FolkRevision++;
            }
            if(Seconds<world.next) return;
            world.next=Seconds+Politics.every*3600;
            foreach(var p in world.powers)
            {
                int trades=world.pairs.Count(x=>x.pact==Pact.Trade && (x.a==p.side || x.b==p.side));
                p.force=Mathf.Clamp(p.force+2.5f,0,100); p.gold=Mathf.Min(200,p.gold+3+2*trades+Wilds.places.Count(l=>HolderOf(l)?.flag==p.side));
            }
            Deed(States5[dice.Next(States5.Length)]);
            SaveSoon();
        }
        void News(string text)
        {
            var l=new List<string>(world.news); l.Insert(0,$"День {Days+1}:  {text}"); if(l.Count>12) l.RemoveRange(12,l.Count-12);
            world.news=l.ToArray(); FolkRevision++;
            foreach(var f in Fighters) Say(f,text);
            if(!Hosted) Report(text);
        }
        static readonly string[] fields={"біля броду","у степу","під лісом","на переправі","коло старої могили","на шляху","під ранковим туманом","біля фортеці"};
        static void Shift(PairData p,float by)=>p.liking=Mathf.Clamp(p.liking+by,-100,100);
        void Seal(PairData p,Pact pact) { p.pact=pact; p.until=pact==Pact.Truce?Seconds+Politics.truce*86400:0; }
        // The one who acts looks at whom he likes the most and the least.
        void Deed(Side s)
        {
            var mine=world.pairs.Where(p=>p.a==s || p.b==s).ToArray();
            if(mine.Length==0) return;
            var p=mine.OrderByDescending(x=>Mathf.Abs(x.liking)*.6f+(x.pact==Pact.War?35:0)+dice.Next(60)).First();
            var other=p.a==s?p.b:p.a;
            PowerData me=PowerOf(s), he=PowerOf(other);
            string A=Realm(s), B=Realm(other);
            if(p.pact==Pact.War)
            {
                // The war between the hetman and the king ends only by the word of a player, see the embassy and the council.
                bool ours=s is Side.Host or Side.Crown && other is Side.Host or Side.Crown;
                var (poor,rich)=me.force<=he.force?(me,he):(he,me);
                if(poor.force<26 && !ours && dice.NextDouble()<.6) { Seal(p,Pact.Truce); float pays=Mathf.Min(25,poor.gold); poor.gold-=pays; rich.gold+=pays; Shift(p,12); News($"{Realm(poor.side)} просить миру і платить. {Realm(rich.side)} погоджується на перемир’я, дні: {Politics.truce:0}"); return; }
                if(me.force<45 && me.gold>=25) { me.gold-=25; me.force+=22; News($"{A} набирає нові полки. Казна порожніє, військо росте"); return; }
                if(poor.force<12) { News($"{A} і {B} стоять табором одне проти одного. Бою сьогодні не буде"); return; }
                bool won=me.force+dice.Next(50)>he.force+dice.Next(50);
                var (up,down)=won?(me,he):(he,me);
                float loot=Mathf.Min(12,down.gold); down.gold-=loot; up.gold+=loot; down.force=Mathf.Max(0,down.force-14); up.force=Mathf.Max(0,up.force-7); Shift(p,-2);
                News($"Битва {fields[dice.Next(fields.Length)]}: {Realm(up.side)} бере гору, {Realm(down.side)} відступає");
                return;
            }
            if(p.liking<-45 && p.pact!=Pact.Truce)
            {
                if(he.force<me.force-18 && he.gold>=20) { he.gold-=20; me.gold+=20; Shift(p,-5); News($"{A} вимагає данини. {B} платить і затаює образу"); return; }
                Seal(p,Pact.War); Shift(p,-10); News($"{A} оголошує війну. {B} кличе військо"); Allies(s,other);
                return;
            }
            if(p.liking>=55 && p.pact!=Pact.Alliance) { Seal(p,Pact.Alliance); News($"{A} і {B} укладають союз"); return; }
            if(p.liking>=22 && p.pact is Pact.None) { Seal(p,Pact.Trade); News($"{A} і {B} підписали торговий договір. Мито на брамах удвічі менше"); return; }
            if(p.liking<0 && dice.NextDouble()<.5) { Shift(p,-9); me.gold+=5; he.gold=Mathf.Max(0,he.gold-5); if(p.pact is Pact.Trade or Pact.Alliance) Seal(p,Pact.None); News($"Напад на кордоні. {A} бере здобич, {B} обіцяє помсту"); return; }
            float cost=Mathf.Min(6,me.gold); me.gold-=cost; Shift(p,6+dice.Next(5)); News($"{A} шле посольство з дарами. {B} приймає його привітно");
        }
        // Who is bound to the attacked one may come to his help.
        void Allies(Side attacker,Side victim)
        {
            foreach(var x in States5)
            {
                if(x==attacker || x==victim || PactOf(x,victim)!=Pact.Alliance || PactOf(x,attacker) is Pact.War or Pact.Alliance || dice.NextDouble()>.45) continue;
                if(Between(x,attacker) is not {} p) continue;
                Seal(p,Pact.War); Shift(p,-15); News($"{Realm(x)} стає на бік союзника й теж виступає проти держави {Realm(attacker)}");
            }
        }

        // ------------------------------------------------------------ what it changes for the players
        float Gate(Side mine,Side theirs)=>PactOf(mine,theirs) switch { Pact.War=>Politics.war, Pact.Trade=>Politics.trade, Pact.Alliance=>Politics.ally, _=>1 };
        float Unrest(Side s)=>1+Politics.unrest*Mathf.Max(0,WarsOf(s)-(s is Side.Host or Side.Crown?1:0));

        // ------------------------------------------------------------ an embassy
        public float OpinionOfRuler(Side s)=>ties.regards.TryGetValue(Ruler(s),out var r)?r.opinion:Folk.start;
        // Which tone the ruler wants to hear in this round. He shows it in his words.
        public static Tone Wants(EnvoyData e)=>(Tone)(new System.Random(e.seed*7+e.round).Next(3));
        static readonly string[][] hints={
            new[]{"Кажи прямо, без меду. Я не люблю, коли переді мною гнуться.","Мої люди кажуть, твоя земля слабка. Чи правда?","Чого варте ваше слово, як діло дійде до шабель?"},
            new[]{"Багато крові пролилося. Люди втомилися, і я теж.","Мій батько знав ваших старшин і хвалив їхню гостинність.","Дорога в тебе була далека. Сядь, відпочинь."},
            new[]{"А що з того матиму я? І чого не знають мої сусіди?","Кажуть, ти бував і при інших дворах. Цікаво, про що там шепочуть.","Гарно говориш. А чого не договорюєш?"}
        };
        public static string Hint(EnvoyData e)=>hints[(int)Wants(e)][new System.Random(e.seed*13+e.round).Next(3)];
        public string EnvoyRefuses(Side to)=>EnvoyRefuses(Hero,ties,to);
        string EnvoyRefuses(Fighter f,Ties t,Side to)
        {
            if(to==f.Side || !States5.Contains(to)) return "Це наш власний двір";
            if(to is Side.Host or Side.Free && f.Side is Side.Host or Side.Free) return "Гетьман і кошовий давні союзники, листа між ними не треба";
            if((f.guest is null && Visiting?Embassy:EnvoyOf(f.Key))!=null) return "Спершу завершіть одне посольство";
            float o=t.regards.TryGetValue(Ruler(f.Side),out var r)?r.opinion:Folk.start;
            return o<Politics.trusts?$"Листа довірять із приязні {Politics.trusts:0}, зараз {o:0}. Приязнь росте з доручень правителя та його людей, подарунків і щоденної розмови":null;
        }
        // Everything about foreign lands that is said to a ruler.
        string Politic(Fighter f,Ties t,Parley act,FolkHouse h,Neighbour n,int index,int count,out bool ok)
        {
            ok=false;
            if(!Reigns(h)) return "Про це говорять лише з правителем";
            var e=EnvoyOf(f.Key);
            var rules=Politics;
            if(act==Parley.Envoy)
            {
                // At home: take the letter, or tell how it went.
                if(e!=null && e.answered && h.Rule.side==e.from)
                {
                    var purse=e.pay;
                    if(purse>0 && !f.Bag.Add(Item.Coin,purse)) return "Немає місця для монет";
                    world.envoys=world.envoys.Where(x=>x!=e).ToArray();
                    bool good=e.score>=0;
                    Warm(RegardOf(t,h.Rule.id),(good?e.score>=rules.enough?8:4:-2)*(good?Warmth(f):1));
                    Did(f,Feat.Embassy); Toiled(f,Effort.Errand,"embassy"+FolkDays,2); Deed(f,Course.Diplomacy,3); Deed(f,Course.Finance,purse);
                    t.Hear(n.called,good?"Добра служба. Такого посла не соромно послати й удруге.":"Повернувся живий, і то добре. Наступного разу думай, що кажеш.");
                    FolkRevision++; ok=true;
                    return $"Посольство завершено  •  +{purse} монет";
                }
                if(h.Rule.side!=f.Side) return "Листа дає лише ваш власний правитель";
                if((uint)index>(uint)Side.Khan) return null;
                var to=(Side)index;
                if(EnvoyRefuses(f,t,to) is {} no) return no;
                Array.Resize(ref world.envoys,world.envoys.Length+1);
                world.envoys[^1]=new EnvoyData{who=f.Key,from=f.Side,to=to,seed=1+dice.Next(100000),until=Seconds+rules.road*3600};
                t.Hear(n.called,"Ось лист із печаткою. Дар вибери сам, і слухай, що кажуть, перш ніж відповісти.");
                FolkRevision++; ok=true;
                return $"Посольство до держави {Realm(to)}  •  візьміть дар: {string.Join(", ",Array.ConvertAll(PowerRules.gifts,g=>Labels.Name(g.item).ToLower()))}";
            }
            if(act==Parley.Speech)
            {
                if(e==null || e.answered || h.Rule.side!=e.to) return "Ви не маєте листа до цього двору";
                if(e.round==0)
                {
                    if((uint)index>=PowerRules.gifts.Length) return null;
                    var g=PowerRules.gifts[index];
                    if(!f.Bag.Take(g.item,g.n)) return $"Потрібно в наплічнику: {Labels.Name(g.item).ToLower()} ×{g.n}";
                    bool loved=PowerRules.Taste(e.to)==g.item;
                    e.score+=g.worth*(loved?1.7f:1)+(Knows(f,Course.Diplomacy)?rules.learned:0)+(t.regards.TryGetValue(h.Rule.id,out var r)?r.opinion:0)*.1f;
                    e.round=1;
                    t.Hear(n.called,(loved?"Оце дар до душі! ":"Дар прийнято. ")+Hint(e));
                    FolkRevision++; ok=true;
                    return loved?"Дар припав правителю до душі":"Дар прийнято. Слухайте, що каже правитель";
                }
                if(index<0 || index>(int)Tone.Sly) return null;
                bool hit=Wants(e)==(Tone)index;
                e.score+=hit?rules.right:rules.wrong;
                e.round++;
                if(e.round<=3) { t.Hear(n.called,(hit?"Добре сказано. ":"Не те я хотів почути. ")+Hint(e)); FolkRevision++; ok=true; return hit?"Слово влучило":"Правитель насупився"; }
                Conclude(f,e,h,t,n);
                ok=true;
                return e.outcome;
            }
            // The council: one word a day.
            if(h.Rule.side!=f.Side) return "Радити можна лише власному правителю";
            var mine=RegardOf(t,h.Rule.id);
            if(mine.opinion<rules.listens) return $"До вашої ради прислухаються з приязні {rules.listens:0}, зараз {mine.opinion:0}";
            var said=Array.Find(world.counsels,c=>c.who==f.Key);
            if(said?.day==FolkDays) return "Сьогодні ви вже радили. Приходьте завтра";
            if((uint)index>(uint)Side.Khan || count<(int)Pact.Truce || count>(int)Pact.War || Between(f.Side,(Side)index) is not {} pair) return null;
            var want=(Pact)count;
            if(Unwise(pair,want) is {} why) return why;
            if(said==null) { Array.Resize(ref world.counsels,world.counsels.Length+1); world.counsels[^1]=said=new CounselData{who=f.Key}; }
            said.day=FolkDays;
            FolkRevision++; ok=true;
            Deed(f,Course.Diplomacy,2);
            if(dice.NextDouble()<ChanceOf(mine.opinion,Knows(f,Course.Diplomacy),pair,want))
            {
                Seal(pair,want); Shift(pair,want==Pact.War?-20:8);
                t.Hear(n.called,"Так і буде. Пишіть листи.");
                News(want switch { Pact.War=>$"{Realm(f.Side)} оголошує війну державі {Realm((Side)index)}", Pact.Truce=>$"{Realm(f.Side)} і {Realm((Side)index)} укладають перемир’я", _=>$"{Realm(f.Side)} і {Realm((Side)index)}: {NameOf(want)}" });
                if(want==Pact.War) Allies(f.Side,(Side)index);
                return "До вашої ради прислухалися";
            }
            Warm(mine,-2);
            t.Hear(n.called,"Подумаю. Але не сьогодні.");
            return "Рада не переконала правителя";
        }
        // Why such a pact cannot be spoken of now, or nothing.
        public string Unwise(PairData p,Pact want)=>want switch
        {
            Pact.Truce=>p.pact!=Pact.War?"Війни й так немає":null,
            Pact.Trade=>p.pact==Pact.War?"Спершу мир":p.pact is Pact.Trade or Pact.Alliance?"Договір уже є":p.liking<0?"Торг можливий, коли стосунки не ворожі":null,
            Pact.Alliance=>p.pact==Pact.War?"Спершу мир":p.pact==Pact.Alliance?"Союз уже є":p.liking<40?"Для союзу стосунки мають бути 40 і вище":null,
            Pact.War=>p.pact==Pact.War?"Війна вже йде":p.pact==Pact.Alliance?"Союзника не б’ють":p.pact==Pact.Truce?"Перемир’я тримають до кінця":null, _=>"Так не буває"
        };
        public float ChanceOf(float opinion,bool learned,PairData p,Pact want)=>Mathf.Clamp(.25f+(opinion-Politics.listens)/100+(learned?.15f:0)+(want==Pact.War?-p.liking:p.liking)/300,.05f,.9f);
        void Conclude(Fighter f,EnvoyData e,FolkHouse h,Ties t,Neighbour n)
        {
            e.answered=true; e.round=4;
            e.until=Seconds+Politics.road*3600;
            var p=Between(e.from,e.to);
            Shift(p,e.score*.6f);
            bool pact=e.score>=Politics.enough;
            e.pay=Politics.reward+(pact?Politics.success:0);
            if(e.score<0) { e.pay=0; e.outcome="Правитель образився. Лист повертають нерозпечатаним"; t.Hear(n.called,"Їдь додому, поки брама відчинена."); }
            else if(!pact) { e.outcome="Відповідь чемна, але угоди немає. Стосунки трохи потепліли"; t.Hear(n.called,"Перекажи вітання. Про решту поговоримо згодом."); }
            else
            {
                var next=p.pact switch { Pact.War=>Pact.Truce, Pact.Alliance=>Pact.Alliance, Pact.Trade when p.liking>=40=>Pact.Alliance, Pact.Trade=>Pact.Trade, _=>p.liking>=-20?Pact.Trade:Pact.Truce };
                PathOf(f.Key).envoys++;
                bool changed=next!=p.pact;
                Seal(p,next);
                e.outcome=changed?$"Угоду укладено: {NameOf(next)}":"Дружбу підтверджено";
                t.Hear(n.called,"Бути по сьому. Ось моя печатка.");
                News($"{CallName(f)} привозить угоду: {Realm(e.from)} і {Realm(e.to)}, {NameOf(next)}");
            }
            Warm(RegardOf(t,h.Rule.id),e.score>=0?4*Warmth(f):-4);
            FolkRevision++;
        }
        public CounselData Counselled=>Array.Find(world.counsels,c=>c.who==(Visiting?"":Owner));
    }
}
