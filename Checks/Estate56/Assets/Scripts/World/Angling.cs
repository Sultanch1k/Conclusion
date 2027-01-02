using System;
using System.Collections.Generic;
using UnityEngine;

namespace Conclusion.World
{
    [Serializable] public sealed class FishKind
    {
        public string id, name;
        [Tooltip("Kilograms")] public float least, most;
        [Tooltip("How often it bites compared with the others")] public float chance;
        [Tooltip("Lives in a lake or a pond, rare in the river")] public bool still;
        [Tooltip("Comes out in the dark")] public bool night;
        [Tooltip("How hard it fights for its weight")] public float fight=1;
        [Tooltip("Coins a court pays for a middling one. 0 is an everyday fish")] public int prize;
        [Tooltip("One of its kind: it is somewhere in the world, and only there")] public bool legend;
        // The heavier, the dearer.
        public int Worth(float kg)=>prize<=0?0:Mathf.RoundToInt(prize*Mathf.Lerp(.7f,1.5f,Mathf.InverseLerp(least,most,kg))/5)*5;
    }

    // [ТЕСТ] Everything about the rod. Real seconds, so nobody catches more by hurrying the calendar.
    [Serializable] public sealed class AngleRules
    {
        [Tooltip("How far the float falls from the man, metres")] public float near=2.6f, far=9;
        [Tooltip("The water stands at this height, and it has to be so deep under the float")] public float level=-.28f, depth=.25f;
        [Tooltip("Seconds in the air")] public float fly=.75f;
        [Tooltip("Seconds until a fish takes the bait")] public float soonest=4, latest=12;
        [Tooltip("At dawn and at dusk they bite so much sooner")] public float dusk=.65f;
        [Tooltip("The hook has to be set within these seconds")] public float bite=1.2f;
        [Tooltip("How fast the line tightens while the button is held, and how fast it gives way")] public float haul=.40f, give=.62f;
        [Tooltip("The line is right between these")] public float low=.34f, high=.80f;
        [Tooltip("Seconds of a tight line before it breaks, and of a loose one before the fish is gone")] public float snap=.5f, slip=1.8f;
        [Tooltip("Seconds of good reeling for a small fish and for a giant")] public float quick=5, slow=14;
        [Tooltip("Every fish from one place makes the next one wait longer. A game hour gives a third of a fish back")] public float shy=.22f;
        [Tooltip("An empty hook: how much longer the wait is, and the heaviest fish that is fooled by it")] public float bare=2, fooled=1;
        [Tooltip("Crumbs thrown into the water, real seconds they hold the fish, and what they save of the wait")] public int chum=5;
        public float holds=240, lure=.75f;
        [Tooltip("Only a fed place brings the big ones, and from this weight a fish is one for a prince")] public float big=5, bigger=2.5f;
        [Tooltip("Hours of a trade a fish teaches")] public float lesson=.35f;
        public FishKind[] kinds={
            new(){id="Roach",name="Плітка",least=.1f,most=.5f,chance=30},
            new(){id="Crucian",name="Карась",least=.2f,most=1.4f,chance=22,still=true},
            new(){id="Perch",name="Окунь",least=.2f,most=1.3f,chance=20,fight=1.15f},
            new(){id="Bream",name="Лящ",least=.6f,most=4,chance=14},
            new(){id="Pike",name="Щука",least=1,most=9,chance=8,fight=1.2f},
            new(){id="Carp",name="Короп",least=1.5f,most=12,chance=7,still=true,fight=1.1f},
            new(){id="Catfish",name="Сом",least=5,most=38,chance=2,night=true}
        };
        // The owner's word: everyday fish is cheap, some fish are rare and worth a lot. Only a fed place and a hook with bait bring them.
        [NonSerialized] public FishKind[] rare={
            new(){id="Sterlet",name="Стерлядь",least=1,most=6,chance=3,prize=120},
            new(){id="GoldTench",name="Золотий лин",least=1,most=4,chance=2.4f,still=true,prize=140},
            new(){id="Sturgeon",name="Осетер",least=12,most=70,chance=1.2f,prize=350},
            new(){id="Beluga",name="Білуга",least=60,most=240,chance=.25f,night=true,prize=900},
            new(){id="OldCatfish",name="Дід Сом із чорного виру",least=90,most=120,legend=true,prize=1500},
            new(){id="KingSturgeon",name="Цар-осетер",least=110,most=150,legend=true,prize=1900},
            new(){id="SilverBeluga",name="Срібна білуга",least=260,most=330,legend=true,prize=2400},
            new(){id="MonkCarp",name="Чернечий короп",least=20,most=28,legend=true,prize=1300}
        };
        [NonSerialized] FishKind[] all;
        public FishKind[] All { get { if(all==null || all.Length!=kinds.Length+rare.Length) { all=new FishKind[kinds.Length+rare.Length]; kinds.CopyTo(all,0); rare.CopyTo(all,kinds.Length); } return all; } }
        [NonSerialized] public int legendDays=2;
        [NonSerialized] public float legendRoom=40, legendBites=.12f;
        // From nothing to one: how hard it pulls.
        public float Power(FishKind k,float kg)=>Mathf.Clamp01((.20f+.15f*Mathf.Sqrt(kg))*k.fight);
        // What the cook gets out of it.
        public static int Pieces(float kg)=>1+Mathf.FloorToInt(Mathf.Sqrt(kg));
        public static string Weight(float kg)=>kg<1?Mathf.RoundToInt(kg*100)*10+" г":kg.ToString("0.0",System.Globalization.CultureInfo.InvariantCulture).Replace('.',',')+" кг";
    }

    public enum Cast : byte { Fly, Wait, Bite, Reel, Caught }

    // One line in the water. The world and the computer of the player count the same way, and the world is right.
    public sealed class Angling
    {
        public Cast stage;
        public Vector3 at;
        // Seconds in this stage, and how many it lasts.
        public float age, until;
        public int seed;
        // How hard the fish pulls, how tight the line is and what part of the way is left.
        public float power, tension=.45f, left=1;
        public bool holds;
        // A crumb was on the hook.
        internal bool baited;
        internal float strain, slack;
        // Known only when it lies on the bank.
        public int kind=-1;
        public float kg;
        internal Vector3 stood;

        internal void Next(Cast s,float lasts=0) { stage=s; age=0; until=lasts; }
        // The fish pulls in bursts.
        public float Burst=>Mathf.Clamp01(.45f+.5f*Mathf.Sin(seed%7+age*1.9f)+.3f*Mathf.Sin(seed%5*1.3f+age*4.3f));
        // Before it takes the bait it plays with the float once or twice.
        public bool Touched
        {
            get
            {
                if(stage!=Cast.Wait) return false;
                float k=until>0?age/until:0, one=.35f+.2f*(seed%10)/10, two=.72f+.12f*(seed/10%10)/10;
                return Mathf.Abs(k-one)*until<.22f || seed%3>0 && Mathf.Abs(k-two)*until<.22f;
            }
        }
        // Zero while they still fight, one when the fish is on the bank, minus one when the line broke, minus two when it slipped off.
        internal int Fight(AngleRules r,float dt)
        {
            float pull=power*(.25f+.75f*Burst);
            tension=Mathf.Clamp01(tension+(holds?r.haul+.75f*pull:-r.give+.5f*pull)*dt);
            if(tension>=r.low) left-=dt/Mathf.Lerp(r.quick,r.slow,power)*(tension<=r.high?1:.5f);
            else left=Mathf.Min(1,left+.12f*pull*dt);
            strain=tension>=.995f?strain+dt:Mathf.Max(0,strain-dt*.5f);
            slack=tension<=.005f?slack+dt:Mathf.Max(0,slack-dt);
            return left<=0?1:strain>=r.snap?-1:slack>=r.slip?-2:0;
        }
    }

    // The heaviest fish of every player.
    [Serializable] public sealed class CatchData { public string id="", name="", kind=""; public float kg; }
    // A rare fish in somebody's pack that no court has paid for yet.
    [Serializable] public sealed class TrophyData { public string id="", kind=""; public float kg; }
    // What the computer of a guest has to know about his line.
    [Serializable] public sealed class LineView
    {
        public int stage=-1, seed, kind=-1;
        public Vector3 at;
        public float age, until, power, tension, left, kg;
        public string best="";
    }

    public sealed partial class HamletServer
    {
        AngleRules Angles=>farm.angling;
        readonly Dictionary<(int,int),(float n,double at)> shy=new();
        CatchData[] records=Array.Empty<CatchData>();
        public Angling Line=>Hero.Line;
        // The heaviest fish of the world in words, or nothing.
        string best="";
        public string BestCatch=>Visiting?best:records.Length==0?"":$"{KindOf(records[0].kind)?.name}  •  {AngleRules.Weight(records[0].kg)}  •  {records[0].name}";
        public IReadOnlyList<CatchData> Catches=>records;
        FishKind KindOf(string id)=>Array.Find(Angles.All,k=>k.id==id);

        // Water deep enough for a float: the river, the lake and the ponds.
        internal bool Wet(Vector3 p)
        {
            foreach(var q in ponds) { var d=p-q.transform.position; if(d.x*d.x/30+d.z*d.z/17<1) return true; }
            return land.Height(p)<Angles.level-Angles.depth;
        }
        bool Still(Vector3 p)
        {
            foreach(var q in ponds) if((p-q.transform.position).sqrMagnitude<64) return true;
            return p.x<0;
        }
        Transform[] ponds=Array.Empty<Transform>();
        void FindPonds() { if(GameObject.Find("Mill pond") is {} g) ponds=new[]{g.transform}; }

        // The nearest water in front of him, or beside him.
        internal bool Shore(Vector3 from,Vector3 way,out Vector3 at)
        {
            at=default;
            way.y=0;
            if(way.sqrMagnitude<.01f) return false;
            way.Normalize();
            for(int i=0;i<=10;i++)
            {
                var to=Quaternion.Euler(0,(i+1)/2*(i%2==0?15:-15),0)*way;
                for(float d=Angles.near;d<=Angles.far;d+=.4f)
                {
                    if(!Wet(from+to*d) || !Wet(from+to*(d+.5f))) continue;
                    // A little farther from the bank if there is room.
                    float more=0;
                    while(more<2.4f && d+more+.4f<=Angles.far && Wet(from+to*(d+more+.8f))) more+=.4f;
                    at=from+to*(d+more);
                    at.y=ponds.Length>0 && Still(at) && land.Height(at)>Angles.level?.09f:Angles.level;
                    return true;
                }
            }
            return false;
        }
        // For the hint under the hands.
        public bool ByWater=>Hero.InHand==Item.Rod && Shore(player.transform.position,player.transform.forward,out _);

        // The button goes down and up. What it means depends on the line.
        public void Angle(string sender,bool down)
        {
            if(!Active || sender!=Owner) return;
            var a=Hero.Line;
            if(a==null && !down) return;
            if(a==null && down && Shore(player.transform.position,player.transform.forward,out var to))
            {
                to-=player.transform.position; to.y=0;
                player.transform.rotation=Quaternion.LookRotation(to);
            }
            if(!Visiting) { Angle(Hero,down,player.transform.forward); return; }
            if(a!=null) a.holds=down;
            if(Link.Current) Link.Current.AskAngle(down,player.transform.forward);
        }
        internal string ServeAngle(Visitor v,bool down,Vector3 way) { Angle(v.Fighter,down,way); return null; }

        void Angle(Fighter f,bool down,Vector3 way)
        {
            var a=f.Line;
            if(a!=null) a.holds=down;
            if(!down) return;
            if(a==null)
            {
                if(!MayAngle(f)) return;
                if(!Shore(f.Place,way,out var at)) { Say(f,"Підійдіть до річки, озера чи ставка"); return; }
                f.Line=new Angling{at=at,stood=f.Place,seed=UnityEngine.Random.Range(1,100000)};
                f.Line.baited=f.Bag.Take(Item.Crumbs,1);
                if(!f.Line.baited && f.Told<Time.time) { f.Told=Time.time+90; Say(f,"Гачок голий  •  візьме лише дрібнота. Розітріть хліб на крихти"); }
                f.Line.Next(Cast.Fly,Angles.fly);
                return;
            }
            if(a.stage==Cast.Bite) Hook(f,a);
            else if(a.stage==Cast.Wait && a.age>.4f) { f.Line=null; Say(f,a.Touched?"Зарано. Риба лише торкала поплавець":"Гачок порожній"); }
        }
        static bool Strayed(Vector3 d) { d.y=0; return d.sqrMagnitude>1.2f; }
        static bool MayAngle(Fighter f)=>f.InHand==Item.Rod && f.Bag[Item.Rod]>0 && !f.Helpless && !f.Airborne && !f.Work && !f.Seat;

        void Hook(Fighter f,Angling a)
        {
            a.power=Mathf.Max(.12f,Angles.Power(Angles.All[a.kind],a.kg)-.03f*Level(f,Skill.Survival));
            a.tension=.45f; a.left=1; a.strain=a.slack=0;
            a.Next(Cast.Reel);
        }
        float Quiet(Vector3 at)
        {
            float hour=(float)((Seconds/3600+8)%24);
            float k=hour is >=4 and <7 or >=19 and <22?Angles.dusk:1;
            if(shy.TryGetValue(Patch(at),out var s)) k*=1+Angles.shy*Mathf.Max(0,s.n-(float)((Seconds-s.at)/3600/3));
            return k;
        }
        static (int,int) Patch(Vector3 p)=>(Mathf.FloorToInt(p.x/14),Mathf.FloorToInt(p.z/14));
        float Patience(Angling a)=>UnityEngine.Random.Range(Angles.soonest,Angles.latest)*Quiet(a.at)*(a.baited?1:Angles.bare)*(Lured(a.at)?Angles.lure:1);

        // Crumbs in the water. The place remembers them for a while of real time.
        readonly Dictionary<(int,int),float> chummed=new();
        bool Lured(Vector3 at)=>chummed.TryGetValue(Patch(at),out var until) && Time.time<until;
        public void Chum(string sender)
        {
            if(!Active || sender!=Owner || Hero.InHand!=Item.Rod) return;
            if(Visiting) { if(Link.Current) Link.Current.AskChum(player.transform.forward); return; }
            Report(Chum(Hero,player.transform.forward));
        }
        internal string Chum(Fighter f,Vector3 way)
        {
            if(!MayAngle(f)) return "Візьміть вудку в руки";
            var at=f.Line?.at ?? default;
            if(f.Line==null && !Shore(f.Place,way,out at)) return "Підійдіть до води";
            if(Lured(at)) return "Це місце вже підгодоване";
            if(!f.Bag.Take(Item.Crumbs,Angles.chum)) return $"Потрібно {Angles.chum} крихт. Їх розтирають із хліба, ремесло руками";
            chummed[Patch(at)]=Time.time+Angles.holds;
            SaveSoon();
            return $"Місце підгодоване на {Mathf.RoundToInt(Angles.holds/60)} хв  •  сюди підійде й велика риба";
        }

        // ------------------------------------------------------------ the rare ones
        internal TrophyData[] trophies=Array.Empty<TrophyData>();
        // The last time of a legend in which it was caught, and the one that was told about.
        internal int legendOver=-1;
        int legendTold=-1, legendOf=-1; float legendSeek; Vector3? legendAt;
        int LegendTime=>FolkDays/Mathf.Max(1,Angles.legendDays);
        FishKind Legend { get { var l=Array.FindAll(Angles.rare,k=>k.legend); return l.Length==0?null:l[(worldSeed%l.Length+l.Length+LegendTime)%l.Length]; } }
        // Every legend has its own stretch of water, by a bank where one can stand, not far from some homestead.
        internal Vector3? LegendSpot()
        {
            if(legendOver==LegendTime || Legend==null) return null;
            if(legendOf==LegendTime && (legendAt!=null || Time.time<legendSeek)) return legendAt;
            // The ground to walk on may not be there yet in the first moment of the world, so it is looked for again.
            legendOf=LegendTime; legendAt=null; legendSeek=Time.time+5;
            var dice=new System.Random(unchecked(worldSeed*31+LegendTime*6947));
            for(int i=0;i<300 && legendAt==null && land.lots.Length>0;i++)
            {
                var g=land.lots[dice.Next(land.lots.Length)].gate; var way=Quaternion.Euler(0,dice.Next(360),0)*Vector3.forward;
                // Straight on from the gate until there is water.
                for(float far=20;far<400;far+=4)
                {
                    var p=land.Rest(new Vector3(g.x,0,g.y)+way*far); if(Mathf.Abs(p.x)>land.half-20 || Mathf.Abs(p.z)>land.half-20) break; if(!Wet(p)) continue;
                    // The dry edge where a man can stand and still reach the water.
                    for(float back=2;back<12 && legendAt==null;back+=1.5f)
                        if(UnityEngine.AI.NavMesh.SamplePosition(land.Rest(p-way*back),out var h,1.5f,UnityEngine.AI.NavMesh.AllAreas) && !Wet(h.position) && Shore(h.position,way,out _)) legendAt=h.position;
                    break;
                }
            }
            return legendAt;
        }
        void FishTold()
        {
            if(!land || Visiting || Hour<7 || legendTold==LegendTime) return;
            if(LegendSpot() is not {} at) return;
            legendTold=LegendTime; Tell($"Рибалки бачили: {Legend.name}  •  {land.Whither(at)}  •  підгодуйте воду крихтами");
        }
        // The dearest rare fish he has not been paid for, if he carries one.
        internal TrophyData TrophyOf(Fighter f)
        {
            if(f.Bag[Item.BigFish]==0) return null; TrophyData best=null;
            foreach(var t in trophies) if(t.id==f.Key && (best==null || KindOf(t.kind).Worth(t.kg)>KindOf(best.kind).Worth(best.kg))) best=t;
            return best;
        }
        // A court pays for it at once and does not ask whether the cellar is full.
        string Honour(Fighter f,Regard r,FolkHouse h,TrophyData t,out bool ok)
        {
            ok=false; var k=KindOf(t.kind); int whole=k.Worth(t.kg), coins=Net(whole,Toll(f,TiesOf(f.Key),h)); var purse=f.Bag.Copy();
            if(!purse.Take(Item.BigFish,1) || !purse.Add(Item.Coin,coins)) return "Немає місця для монет";
            f.Bag.Commit(purse); Levy(whole-coins); trophies=Array.FindAll(trophies,x=>x!=t);
            Warm(r,k.legend?6:2); Deed(f,Course.Finance,coins); FolkRevision++; SaveSoon(); ok=true;
            if(k.legend) foreach(var x in Fighters) if(x!=f) Say(x,$"{CallName(f)} приніс до двору: {k.name}, {AngleRules.Weight(t.kg)}");
            return $"{k.name}, {AngleRules.Weight(t.kg)}  •  +{coins} монет";
        }

        // Which one it is, and how heavy. The big ones are rare.
        void Choose(Angling a)
        {
            float hour=(float)((Seconds/3600+8)%24), whole=0;
            bool dark=hour is <5 or >=20, still=Still(a.at);
            bool fed=a.baited && Lured(a.at);
            if(fed && LegendSpot() is {} den && Flat(a.at,new Vector2(den.x,den.z))<Angles.legendRoom && UnityEngine.Random.value<Angles.legendBites)
            {
                a.kind=Array.IndexOf(Angles.All,Legend); a.kg=Mathf.Round(UnityEngine.Random.Range(Legend.least,Legend.most)*10)/10; return;
            }
            float Chance(FishKind k)=>k.legend || k.prize>0 && !fed?0:!a.baited && k.least>Angles.fooled?0:k.chance*(k.still && !still?.3f:1)*(k.night?dark?5:.5f:1)*(fed && k.prize==0 && k.most>Angles.big?Angles.bigger:1);
            foreach(var k in Angles.All) whole+=Chance(k);
            float at=UnityEngine.Random.value*whole;
            int i=0;
            while(i<Angles.All.Length-1 && (at-=Chance(Angles.All[i]))>0) i++;
            a.kind=i;
            var kind=Angles.All[i];
            float most=!a.baited?Mathf.Min(kind.most,Angles.fooled):fed?kind.most:Mathf.Max(kind.least,Mathf.Min(kind.most,Angles.big-.1f));
            a.kg=Mathf.Round(Mathf.Lerp(kind.least,most,Mathf.Pow(UnityEngine.Random.value,fed?1.7f:2.4f))*100)/100;
        }

        void AngleTick(float dt)
        {
            FishTold();
            foreach(var f in Fighters)
            {
                var a=f.Line;
                if(a==null) continue;
                if(f.Gone || !MayAngle(f) || Strayed(f.Place-a.stood)) { f.Line=null; continue; }
                a.age+=dt;
                switch(a.stage)
                {
                    case Cast.Fly when a.age>=a.until: a.Next(Cast.Wait,Patience(a)); break;
                    case Cast.Wait when a.age>=a.until: Choose(a); a.Next(Cast.Bite,Angles.bite+f.Spare); break;
                    case Cast.Bite when a.age>=a.until:
                        a.kind=-1; a.seed=UnityEngine.Random.Range(1,100000); a.baited=f.Bag.Take(Item.Crumbs,1); a.Next(Cast.Wait,Patience(a)*.8f);
                        Say(f,"Проґавили. Клацайте, щойно поплавець пірне");
                        break;
                    case Cast.Reel:
                        int end=a.Fight(Angles,dt);
                        if(end==0) break;
                        if(end>0) { Beach(f,a); break; }
                        f.Line=null;
                        Say(f,end==-1?a.kg>=3?"Волосінь урвалася. Велика була риба!":"Волосінь урвалася. Відпускайте кнопку, коли туго":"Зірвалася. Не давайте волосіні обвиснути");
                        break;
                    case Cast.Caught when a.age>=a.until: f.Line=null; break;
                }
            }
        }

        void Beach(Fighter f,Angling a)
        {
            var k=Angles.All[a.kind];
            var key=Patch(a.at);
            float tired=shy.TryGetValue(key,out var s)?Mathf.Max(0,s.n-(float)((Seconds-s.at)/3600/3)):0;
            shy[key]=(tired+1,Seconds);
            a.Next(Cast.Caught,1.9f);
            // One for a prince stays whole.
            bool rare=k.prize>0;
            var sort=(rare || a.kg>=Angles.big) && f.Bag.Fits(Item.BigFish,1)?Item.BigFish:Item.Fish;
            int n=sort==Item.BigFish?1:AngleRules.Pieces(a.kg);
            while(n>0 && !f.Bag.Fits(sort,n)) n--;
            if(n>0) f.Bag.Add(sort,n);
            Train(f,Skill.Survival,Angles.lesson*(1+Mathf.Sqrt(a.kg)*.5f)*farm.xpPerHour);
            if(rare && n>0 && sort==Item.BigFish)
            {
                Array.Resize(ref trophies,trophies.Length+1); trophies[^1]=new TrophyData{id=f.Key,kind=k.id,kg=a.kg};
                if(k.legend) { legendOver=LegendTime; foreach(var x in Fighters) if(x!=f) Say(x,$"{f.Name}: {k.name}, {AngleRules.Weight(a.kg)}! Такої більше немає"); }
            }
            bool first=records.Length>0 && a.kg>records[0].kg;
            var mine=Array.Find(records,x=>x.id==f.Key);
            bool own=mine!=null && a.kg>mine.kg;
            if(mine==null) { mine=new CatchData{id=f.Key}; Array.Resize(ref records,records.Length+1); records[^1]=mine; }
            if(a.kg>mine.kg) { mine.kg=a.kg; mine.kind=k.id; }
            mine.name=f.Name;
            Array.Sort(records,(x,y)=>y.kg.CompareTo(x.kg));
            string what=$"{k.name}  •  {AngleRules.Weight(a.kg)}";
            Say(f,n==0?what+"  •  наплічник повний, рибу відпустили":what+$"  •  +{n} {Labels.Name(sort).ToLower()}"+(sort==Item.BigFish && rare?$"  •  рідкісна! Двір правителя дасть {k.Worth(a.kg)} монет":sort==Item.BigFish?"  •  за таку добре заплатять у дворі правителя":"")+(own && !first?"  •  ваш рекорд":""));
            if(first) foreach(var other in Fighters) Say(other,other==f?what+$"  •  +{n}  •  найбільша риба світу!":$"{f.Name}: {what}. Найбільша риба світу!");
            SaveSoon();
        }

        void RestoreTrophies(TrophyData[] list,int over)
        {
            legendOver=over; trophies=list==null?Array.Empty<TrophyData>():Array.FindAll(list,x=>x!=null && !string.IsNullOrEmpty(x.id) && KindOf(x.kind) is {prize:>0} k && x.kg>0 && x.kg<=k.most+.01f);
        }
        void RestoreCatches(CatchData[] list)
        {
            var good=new List<CatchData>();
            if(list!=null) foreach(var x in list) if(x!=null && !string.IsNullOrEmpty(x.id) && KindOf(x.kind) is {} k && x.kg>0 && x.kg<=k.most+.01f) good.Add(x);
            good.Sort((x,y)=>y.kg.CompareTo(x.kg));
            records=good.ToArray();
        }

        // ------------------------------------------------------------ the letter about the line
        internal LineView ViewLine(Visitor v)
        {
            var a=v.Fighter.Line;
            if(a==null) return new LineView();
            bool done=a.stage==Cast.Caught;
            return new LineView{stage=(int)a.stage,seed=a.seed,at=a.at,age=a.age,until=a.until,power=a.power,tension=a.tension,left=a.left,kind=done?a.kind:-1,kg=done?a.kg:0,best=BestCatch};
        }
        internal void OwnLine(LineView d)
        {
            if(d.stage<0 || d.stage>(int)Cast.Caught) { Hero.Line=null; return; }
            best=d.best;
            var a=Hero.Line??=new Angling();
            a.stage=(Cast)d.stage; a.seed=d.seed; a.at=d.at; a.age=d.age; a.until=d.until; a.power=d.power; a.tension=d.tension; a.left=d.left;
            a.kind=d.kind>=0 && d.kind<Angles.All.Length?d.kind:-1; a.kg=d.kg;
        }
        // Between two letters the bars go on by themselves. Only the world ends the fight.
        void LineShow(float dt)
        {
            var a=Hero.Line;
            if(a==null) return;
            a.age+=dt;
            if(a.stage==Cast.Reel) { a.Fight(Angles,dt); a.left=Mathf.Max(.01f,a.left); }
        }
    }
}
