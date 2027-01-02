using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Conclusion.World
{
    // Why one wants a better horse: letters that only a fast one carries, races, a trial ride, the stand where players sell to players,
    // a number of one's own. The first steps of a rider are here too.
    [Serializable] public sealed class HorseLot { public HorseData horse=new(); public string who="", name=""; public int id, price, day; public bool won; }
    [Serializable] public sealed class HorseBest { public int course, rank, v; public string who="", horse=""; public float time; }

    public sealed partial class HamletServer
    {
        // ------------------------------------------------------------ the horse one sits on now, also a borrowed one
        public HorseData Under(Fighter f)=>f.Stable.Tries?f.Stable.trial:HorseOf(f);

        // ------------------------------------------------------------ letters
        // The same choice is counted on both sides of the wire.
        public int LetterTo(int station,int kind,StableData s)
        {
            var way=HorseRoads.metres[station]; var fit=new List<int>();
            for(int i=0;i<way.Length;i++) if(way[i]>=HorseRules.reach[kind].x && way[i]<HorseRules.reach[kind].y) fit.Add(i);
            if(fit.Count==0) return -1;
            uint dice=(uint)((FolkDays*31+s.runs)*7919+station*101+kind*13); dice^=dice>>7; dice*=2654435761;
            return fit[(int)((dice>>8)%(uint)fit.Count)];
        }
        // A load is paid by the sack, and the sack by the horse that can carry it.
        public int LetterPay(int metres,int kind,HorseLine l=null)=>Mathf.Max(3,Mathf.RoundToInt(metres*Horses.mail*HorseRules.worth[kind]*(kind==4?(l?.load ?? 8)/10f:1)*(l==null?1:HorseRules.trusted[l.tier])));
        public float LetterTime(int metres,int kind)=>metres/(sprint*HorseRules.haste[kind])+HorseRules.spare[kind];
        public static int CourseOf(Firm p)=>Array.IndexOf(HorseRoads.stations,p.id);
        public Vector3 LetterSpot(StableData s)=>Grounded(HorseRoads.spots[s.letter-1]);
        public Vector3 GateSpot(int course,int gate)=>Grounded(HorseRoads.gates[course][Mathf.Min(gate,HorseRoads.gates[course].Length-1)]);

        // ------------------------------------------------------------ races
        sealed class HorseRun { public int course, pot, came; public float starts; public readonly List<Fighter> riders=new(); }
        readonly List<HorseRun> runs=new();
        // Seconds for gold, silver and bronze. Every class rides against its own time.
        public float Par(int course,int rank,int medal)=>HorseRoads.lengths[course]/(HorseRules.classes[Mathf.Clamp(rank,1,8)]/3.6f)*HorseRules.medals[medal];
        public HorseBest BestOf(int course,int rank)=>Array.Find(firmLand.bests,b=>b.course==course && b.rank==rank);
        public static string Clock(float s)=>$"{(int)s/60}:{s%60:00.0}";

        public static string Minutes(float s)=>$"{Mathf.CeilToInt(s)/60}:{Mathf.CeilToInt(s)%60:00}";
        static float Flat(Vector3 a,Vector2 b)=>new Vector2(a.x-b.x,a.z-b.y).magnitude;
        void LeaveRace(Fighter f) { f.Stable.course=-1; foreach(var r in runs) r.riders.Remove(f); }

        void RaceTick()
        {
            for(int i=runs.Count-1;i>=0;i--)
            {
                var run=runs[i];
                foreach(var f in run.riders.ToArray())
                {
                    var s=f.Stable;
                    if(f.Gone || s.course!=run.course) { run.riders.Remove(f); continue; }
                    s.clock=Time.time-run.starts;
                    if(s.clock<0) continue;
                    var gates=HorseRoads.gates[run.course];
                    int rank=Mathf.Clamp(s.rank,1,8);
                    if(s.clock>Par(run.course,rank,2)*1.5f) { LeaveRace(f); Say(f,"Перегони скінчилися без вас. Спробуйте ще"); continue; }
                    if(!f.Rides || s.Tries || HorseOf(f) is not {} h || LineOf(h).tier!=rank || Flat(f.Place,gates[s.gate])>Horses.gate) continue;
                    if(++s.gate<gates.Length) continue;
                    run.riders.Remove(f); s.course=-1;
                    Finish(f,h,run,rank,s.clock);
                }
                if(run.riders.Count==0) runs.RemoveAt(i);
            }
        }
        void Finish(Fighter f,HorseData h,HorseRun run,int rank,float time)
        {
            var s=f.Stable; int medal=0;
            while(medal<3 && time>Par(run.course,rank,medal)) medal++;
            string word=medal<3?new[]{"Золото","Срібло","Бронза"}[medal]:"Дійшли до кінця";
            if(s.racedDay!=FolkDays) { s.racedDay=FolkDays; s.raced=0; }
            int coins=0;
            // The state gives a prize once a day for every course, so that nobody lives of one lap.
            if(medal<3 && (s.raced>>run.course&1)==0) { s.raced|=1<<run.course; coins=Horses.entry[rank]*HorseRules.prizes[medal]; if(medal==0) ErrandsOf48(f).Trust(1); }
            if(run.came++==0 && run.pot>0) { coins+=run.pot; word+=", перше місце"; }
            if(medal==0) h.wins++; if(h!=null && medal is >=0 and <3) h.cups[medal]++;
            s.races++; h.trust=Mathf.Min(1,h.trust+.03f);
            var best=BestOf(run.course,rank);
            bool record=best==null || time<best.time;
            if(record)
            {
                if(best==null) { best=new HorseBest{course=run.course,rank=rank,v=59}; firmLand.bests=firmLand.bests.Append(best).ToArray(); }
                best.who=f.Name; best.horse=h.name; best.time=time; FolkRevision++;
                Announce($"Рекорд! {HorseRoads.courses[run.course]}: {f.Name} на коні {h.name}, {Clock(time)}");
            }
            if(coins>0) HorsePay(f.Key,coins);
            Say(f,$"{word}, {Clock(time)}"+(coins>0?$"  •  +{coins} монет":""));
            SaveSoon();
        }
        Errands ErrandsOf48(Fighter f)=>f.guest?f.guest.Errands:mine;

        // Whoever is not here or has no room gets his coins later.
        void HorsePay(string who,int coins)
        {
            if(coins<=0) return;
            if(Fighters.Find(f=>f.Key==who && !f.Gone) is {} f && f.Bag.Add(Item.Coin,coins)) return;
            var due=Array.Find(firmLand.dues,x=>x.who==who);
            if(due==null) { due=new DueData{who=who}; firmLand.dues=firmLand.dues.Append(due).ToArray(); }
            due.coins+=coins;
        }

        // ------------------------------------------------------------ every second
        void RiderTick(Fighter f,float dt)
        {
            var s=f.Stable;
            if(s.Tries && !RidesWonder(f))
            {
                s.trialLeft-=dt;
                if(s.trialLeft<=0 || Vector3.Distance(f.Place,s.trialAt)>Horses.tryFar)
                {
                    bool far=s.trialLeft>0; s.trialLeft=0; s.trial=new HorseData(); f.Dismount();
                    Say(f,far?"Стайничий покликав коня назад. Далі лише на своєму":"Пробна їзда скінчилася. Сподобався? Він чекає у стайничого");
                }
            }
            if(s.letter>0)
            {
                s.letterLeft-=dt;
                if(s.letterLeft<=0 && !s.letterLate) { s.letterLate=true; Say(f,"Лист спізнився. Довезіть, і дадуть половину"); }
                if(s.letterLeft<-900) { s.letter=0; Say(f,"Листа вже не чекають"); }
                else if(f.Rides && !s.Tries && s.letterRode>=s.letterNeed && Flat(f.Place,HorseRoads.spots[s.letter-1])<Horses.hand) HandOver(f);
            }
            Lesson(f); TaleTick(f); OwnTick(f);
        }
        void HandOver(Fighter f)
        {
            var s=f.Stable; var h=HorseOf(f); bool late=s.letterLate;
            int pay=late?s.letterPay/2:s.letterPay; string where=HorseRoads.names[s.letter-1];
            s.letter=0; s.runs++;
            if(h!=null) { h.runs++; h.trust=Mathf.Min(1,h.trust+.02f); }
            if(!late) ErrandsOf48(f).Trust(s.letterGain);
            HorsePay(f.Key,pay);
            Say(f,$"{where}: лист передано  •  +{pay} монет"+(late?", бо спізнилися":$", репутація +{s.letterGain:0.0}"));
            SaveSoon();
        }

        // ------------------------------------------------------------ the first steps of a rider
        public static readonly (string text,int coins)[] ridersPath=
        {
            ("Сядьте на свого коня: клавіша 7",3), ("Скачіть галопом до поштової станції: ‹Shift›. Смужка коня показує його подих",5),
            ("Заїдьте на поштову станцію до стайничого",5), ("Візьміть у стайничого лист: вкладка «Робота»",3),
            ("Довезіть лист верхи, поки не минув час",12), ("Проїдьте перегони: вкладка «Іподром» на станції",15),
            ("Отримайте ліцензію й купіть верхового коня: з ним платять майже вдвічі більше",40)
        };
        bool LessonDone(Fighter f)=>f.Stable.lesson switch
        {
            0=>f.Rides, 1=>f.Stable.horses.Sum(h=>h.ridden)>=150 || f.Rides && ByStation(f),
            2=>ByStation(f),
            3=>f.Stable.letter>0 || f.Stable.runs>0, 4=>f.Stable.runs>0, 5=>f.Stable.races>0,
            6=>Array.Exists(f.Stable.horses,h=>LineOf(h).rank!=HorseClass.Work), _=>false
        };
        bool ByStation(Fighter f)=>Array.Exists(Firms.places,p=>p.station && Vector3.Distance(f.Place,StationSpot(p))<14);
        internal Vector3 StationSpot(Firm p)=>NeighbourNamed(p.keeper) is {} n && n?n.transform.position:SpotOf(p);
        void Lesson(Fighter f)
        {
            var s=f.Stable;
            if(s.lesson>=ridersPath.Length || !LessonDone(f)) return;
            int coins=ridersPath[s.lesson].coins; s.lesson++;
            HorsePay(f.Key,coins);
            Say(f,s.lesson<ridersPath.Length?$"Готово, +{coins} монет.  Далі:  {ridersPath[s.lesson].text}":$"Ви справжній вершник, +{coins} монет. Попереду елітні лінії");
            SaveSoon();
        }
        public Firm NearestStation(Vector3 from)=>Firms.places.Where(p=>p.station).OrderBy(p=>(StationSpot(p)-from).sqrMagnitude).FirstOrDefault();
        // A newcomer learns at the station of his own country, unless he has ridden far away from it. From a room inside it counts from the door.
        Firm LessonStation()
        {
            var at=Outer(Hero.Place); var near=NearestStation(at); var own=Array.Find(Firms.places,p=>p.station && p.side==MySide);
            return own!=null && near!=null && (StationSpot(own)-at).magnitude<(StationSpot(near)-at).magnitude*1.5f+200?own:near;
        }
        // Where the rider is led: the next gate, the letter, the lesson.
        public Vector3? RiderSpot(out string name)
        {
            var s=Hero.Stable; name="";
            if(s.course>=0) { name=$"Ворота {s.gate+1}"; return GateSpot(s.course,s.gate); }
            if(s.letter>0) { name="Лист: "+HorseRoads.names[s.letter-1]; return LetterSpot(s); }
            if(s.lesson is 1 or 2 or 3 && LessonStation() is {} p) { name=$"{p.name}: {p.keeper}"; return StationSpot(p); }
            return null;
        }

        // ------------------------------------------------------------ the number on the brand
        // Everybody wants 777, so it costs.
        public int NumberPrice(int v)
        {
            var t=v.ToString();
            if(v<10) return Horses.numbers[3];
            if(t.All(c=>c==t[0])) return Horses.numbers[2];
            if(v<100 || v%1000==0 || t.Length==4 && t[0]==t[2] && t[1]==t[3] || t is "1648" or "1234") return Horses.numbers[1];
            return Horses.numbers[0];
        }
        int FreeNumber()
        {
            for(int i=0;i<200;i++) { int v=1000+(int)(luck()*8999.99f); if(!firmLand.numbers.Contains(v) && NumberPrice(v)==Horses.numbers[0]) return v; }
            return 0;
        }
        void Numbered(HorseData h,int v)
        {
            if(h.number>0) firmLand.numbers=firmLand.numbers.Where(x=>x!=h.number).ToArray();
            h.number=v;
            if(v>0) firmLand.numbers=firmLand.numbers.Append(v).ToArray();
        }

        // ------------------------------------------------------------ the stand
        public HorseLot[] Lots=>firmLand.lots;
        public bool Mine(HorseLot l)=>Visiting?l.name==Self2:l.who==Myself;
        void Stand(HorseData h,string who,string name,int price)
        {
            int id=firmLand.dealId=Mathf.Max(firmLand.dealId,firmLand.lots.Length==0?0:firmLand.lots.Max(l=>l.id))+1;
            h.brand=0; h.taken=-1; h.due=0;
            firmLand.lots=firmLand.lots.Append(new HorseLot{horse=h,who=who,name=name,price=price,day=FolkDays,id=id}).ToArray();
            FolkRevision++;
        }
        void Unstand(HorseLot l) { firmLand.lots=firmLand.lots.Where(x=>x!=l).ToArray(); FolkRevision++; }

        // What needs the station and is newer than the stable itself. Null when it is not one of these.
        string ServeRider(Fighter f,HorseAct what,Firm p,int n,out bool done)
        {
            var s=f.Stable; done=false;
            switch(what)
            {
                case HorseAct.Letter:
                {
                    if((uint)n>=(uint)HorseRules.kinds.Length || s.letter>0) return s.letter>0?"Спершу довезіть той лист, що маєте":null;
                    if(s.course>=0) return "Спершу перегони";
                    if(HorseOf(f) is not {} h || h.Sick) return "Потрібен здоровий кінь";
                    if((int)LineOf(h).rank<HorseRules.needs[n]) return $"Для цього потрібен {HorseRules.ranks[HorseRules.needs[n]]} кінь під сідлом";
                    if(n==4 && (!h.bags || h.cargo.Length>0)) return h.bags?"Спершу спорожніть сакви":"Вантаж везуть у саквах, їх продають тут же";
                    int at=CourseOf(p), to=at<0?-1:LetterTo(at,n,s);
                    if(to<0) return "Листів туди сьогодні немає";
                    int metres=HorseRoads.metres[at][to];
                    s.letter=to+1; s.letterPay=LetterPay(metres,n,LineOf(h)); s.haul=n==4; s.letterLeft=LetterTime(metres,n); s.letterLate=false; s.letterRode=0;
                    s.letterGain=metres/1000f; s.letterNeed=Vector2.Distance(p.at,HorseRoads.spots[to])*.75f;
                    Waylay(f,n,metres);
                    done=true; return $"{HorseRules.kinds[n]}: {HorseRoads.names[to]}, {metres} м.  Час {Minutes(s.letterLeft)}";
                }
                case HorseAct.Quit:
                    if(s.course>=0) { LeaveRace(f); done=true; return "Ви зійшли з перегонів"; }
                    if(s.letter>0) { s.letter=0; ErrandsOf48(f).Trust(-1); done=true; return "Лист повернуто. Репутація −1"; }
                    if(s.Tries) { s.trialLeft=.01f; done=true; }
                    return null;
                case HorseAct.Race:
                {
                    int c=CourseOf(p);
                    if(c<0 || s.course>=0) return null;
                    if(s.letter>0) return "Спершу довезіть лист";
                    if(HorseOf(f) is not {} h || h.Sick || h.lent) return "Потрібен власний здоровий кінь";
                    int rank=LineOf(h).tier, fee=Horses.entry[rank];
                    if(!f.Bag.Take(Item.Coin,fee)) return $"Внесок {fee} монет";
                    // Whoever signs while others wait at the line rides against them, and the first one takes all the fees.
                    var run=runs.Find(r=>r.course==c && r.riders.Count>0 && r.starts-Time.time>3);
                    if(run==null) runs.Add(run=new HorseRun{course=c,starts=Time.time+Horses.wait});
                    else run.pot+=(run.pot==0?Horses.entry[run.riders[0].Stable.rank]:0)+fee;
                    foreach(var o in run.riders) Say(o,$"{f.Name} їде з вами. Перший забере {run.pot} монет");
                    run.riders.Add(f); s.course=c; s.gate=0; s.rank=rank; s.clock=Time.time-run.starts;
                    done=true; return $"{HorseRoads.courses[c]}: старт за {Mathf.CeilToInt(-s.clock)} с. Станьте до перших воріт у сідлі";
                }
                case HorseAct.Try:
                {
                    if((uint)n>=(uint)Horses.lines.Length || !Stocked(Horses.lines[n],p)) return null;
                    if(s.Tries || s.course>=0 || s.letter>0) return "Спершу закінчіть почате";
                    if(f.Bag[Item.Horse]==0) return "Пробну їзду дають лише тому, хто має коня в заставу";
                    if(!f.Bag.Take(Item.Coin,Horses.tryFee)) return $"Потрібно монет: {Horses.tryFee}";
                    f.Dismount();
                    s.trial=new HorseData{line=Horses.lines[n].id,name=Horses.lines[n].name,brand=(int)p.side+1}; s.trialLeft=Horses.trySeconds; s.trialAt=f.Place;
                    done=true; return $"{Horses.lines[n].name}: 7 — у сідло. Маєте {Horses.trySeconds:0} секунд, далеко не відʼїжджайте";
                }
                case HorseAct.Bid: return Bid(f,p,n,out done);
                case HorseAct.Offer:
                {
                    int i=n/HorseRules.Asks, price=n%HorseRules.Asks;
                    if((uint)i>=(uint)s.horses.Length || price<1 || price>Horses.dearest) return "Назвіть ціну";
                    var h=s.horses[i];
                    if(Held59(f,h) is {} held) return held;
                    if(s.letter>0 || s.course>=0) return "Спершу закінчіть почате";
                    if(firmLand.lots.Length>=Horses.lots || firmLand.lots.Count(l=>l.who==f.Key && !l.won)>=2) return "На торзі більше немає місця";
                    if(h.cargo.Length>0) return "Спершу спорожніть сакви";
                    if(h==HorseOf(f)) f.Dismount();
                    if(h.Here) f.Bag.Take(Item.Horse,1); Drop(s,h); h.stored=false; Stand(h,f.Key,f.Name,price);
                    done=true; return $"{h.name} на торзі за {price}. Гроші прийдуть самі, навіть коли вас немає";
                }
                case HorseAct.Take:
                {
                    var l=Array.Find(firmLand.lots,x=>x.id==n);
                    if(l==null) return "Цього коня вже забрали";
                    bool own=l.who!="" && l.who==f.Key;
                    if(l.won && !own) return "Його вже виграли на великому торзі";
                    if(!own && StallLacks(f) is {} full) return full;
                    if(!f.Bag.Fits(Item.Horse,1)) return "Немає місця в наплічнику";
                    if(!own)
                    {
                        if(HorseRight(f,LineOf(l.horse),p.side) is {} no) return no;
                        if(!f.Bag.Take(Item.Coin,l.price)) return $"Потрібно монет: {l.price}";
                        int cut=l.who==""?l.price:Mathf.Max(1,Mathf.RoundToInt(l.price*Horses.cut));
                        Collect(StateOf(p.side),cut);
                        if(l.who!="")
                        {
                            HorsePay(l.who,l.price-cut); l.horse.trust=0;
                            if(Fighters.Find(x=>x.Key==l.who && !x.Gone) is {} seller) Say(seller,$"{f.Name} купує вашого коня {l.horse.name}: +{l.price-cut} монет");
                        }
                    }
                    s.gifted=true; Return56(f); l.horse.until=0;
                    f.Bag.Add(Item.Horse,1); Unstand(l);
                    l.horse.bought=l.horse.paid=FolkDays; if(!own) { l.horse.cost=l.price; if(l.who!="") Passed59(l.horse,l.name,l.price); } Put(s,l.horse);
                    done=true; return $"{l.horse.name} тепер у вашій стайні. Поставте тавро";
                }
            }
            return null;
        }
        // What is done to one horse at the station: a saddle, bags, bells, a number, a name.
        string ServeTune(Fighter f,HorseAct what,HorseData h,int n,out bool done)
        {
            done=false;
            if(what==HorseAct.Tune)
            {
                int k=n%Gear59.Step; if(k<1 || k>Gear59.all.Length) return null; var g=Gear59.all[k-1];
                if(g.has(h)) return "Це вже є";
                int cost=g.price;
                if(cost>0 && !f.Bag.Take(Item.Coin,cost)) return $"Потрібно монет: {cost}";
                g.put(h); done=true; return $"{h.name}: {g.name}";
            }
            if(what==HorseAct.Number)
            {
                int v=n%10000;
                if(v<1) return "Число від 1 до 9999";
                if(h.brand==0) return "Спершу тавро";
                if(firmLand.numbers.Contains(v)) return $"Номер {v} уже зайнято";
                int cost=NumberPrice(v);
                if(!f.Bag.Take(Item.Coin,cost)) return $"Номер {v} коштує {cost} монет";
                // A rare number that was on it goes into the drawer, not away.
                if(h.number>0 && NumberPrice(h.number)>Horses.numbers[0]) { firmLand.plates=firmLand.plates.Append(new Plate59{code=h.number,who=KeyOf59(f),name=f.Name}).ToArray(); h.number=0; }
                Numbered(h,v); done=true; return $"{h.name}: {Plate59.Word(v)}";
            }
            if(LineOf(h).Legend) return "Це імʼя знає весь край, його не змінюють";
            h.name=HorseRules.names[(Array.IndexOf(HorseRules.names,h.name)+1)%HorseRules.names.Length];
            done=true; return $"Тепер його звати {h.name}";
        }
    }
}
