using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    // Everything one person knows of old things. It goes to him alone. A place is written down only when he has earned the right to look for it.
    [Serializable] public sealed class CaseEnd { public int no, end, day; public bool shown; }
    [Serializable] public sealed class CaseData
    {
        // 1 asks the witnesses, 2 puzzles, 3 is on the spot, 4 cleans, 5 chooses.
        public int active=-1, step, heard, seed, tries, hints, dug, at, round; public bool shown; public double since, begun;
        public Vector3[] marks={}; public int[] kinds={}; public CaseEnd[] done={};
        internal CaseData Sound()
        {
            int all=CaseBook60.all.Length; marks??=Array.Empty<Vector3>(); kinds??=Array.Empty<int>();
            done=Array.FindAll(done ?? Array.Empty<CaseEnd>(),d=>d!=null && (uint)d.no<(uint)all && (uint)d.end<3).GroupBy(d=>d.no).Select(g=>g.First()).ToArray();
            if(active<-1 || active>=all || Array.Exists(done,d=>d.no==active)) active=-1;
            if(active<0) { step=heard=tries=hints=dug=at=0; shown=false; marks=Array.Empty<Vector3>(); kinds=Array.Empty<int>(); return this; }
            step=Mathf.Clamp(step,1,5); heard&=7; if(double.IsNaN(since)) since=0; if(double.IsNaN(begun)) begun=0;
            if(kinds.Length!=marks.Length || marks.Length>4 || Array.Exists(marks,m=>float.IsNaN(m.x+m.y+m.z)) || Array.Exists(kinds,k=>(uint)k>=(uint)CaseBook60.marks.Length)) { marks=Array.Empty<Vector3>(); kinds=Array.Empty<int>(); at=dug=0; }
            return this;
        }
        public CaseEnd Done(int no)=>Array.Find(done,d=>d.no==no);
    }
    // What the country was given, for everybody to read.
    [Serializable] public sealed class CaseGift { public int no, day; public string name=""; }
    // A thing one can walk up to: the shelf of a country, the find beside it, or a mark of the place.
    public sealed class CaseMark : MonoBehaviour { public Side side; public int mark=-1; public bool thing; }

    public sealed partial class HamletServer
    {
        public const float Dig60=3.2f; const float shelfReach=4.5f;
        // Checked by Case60PlayTests.Scout: level, free, a walk from the desk of the inn. The third number is the turn.
        internal static readonly Dictionary<Side,Vector3> shelfSpots=new() { [Side.Host]=new(-190.8f,83.3f,-39f), [Side.Crown]=new(-749.5f,87.9f,89f), [Side.Free]=new(586.0f,-362.2f,89f), [Side.Tsar]=new(-15.7f,698.1f,104f), [Side.Khan]=new(-67.4f,-745.4f,-88f) };
        readonly Dictionary<Side,CaseMark> stands60=new();
        CaseData Mine60=>Hero.Stable.cases;
        public CaseRule CaseNow=>Mine60.active>=0?CaseBook60.all[Mine60.active]:null;
        public CaseGift[] Gifts60=>firmLand.gifts;
        public CaseMark StandOf(Side s)=>stands60.TryGetValue(s,out var m)?m:null;
        // The next unsolved thing of this country, or -1.
        public static int NextCase(CaseData d,Side s) { for(int i=0;i<CaseBook60.all.Length;i++) if(CaseBook60.all[i].side==s && d.Done(i)==null) return i; return -1; }

        // ------------------------------------------------------------ the three puzzles: one number makes them, so the server checks what the eye has seen
        static System.Random Dice60(int seed,int salt)=>new(unchecked(seed*48611+salt*7919));
        static int[] Mixed(int n,System.Random dice) { var a=Enumerable.Range(0,n).ToArray(); for(int i=n-1;i>0;i--) { int j=dice.Next(i+1); (a[i],a[j])=(a[j],a[i]); } return a; }
        // A mark of a seal: the edge, the picture, the teeth and the dots. Four of them differ in one thing each.
        public readonly struct Mark60 { public readonly int edge,sign,teeth,dots; public Mark60(int e,int s,int t,int d) { edge=e; sign=s; teeth=t; dots=d; } }
        public static (Mark60[] book,int right) SealsOf(int seed)
        {
            var d=Dice60(seed,1); int e=d.Next(3), s=d.Next(5), t=8+d.Next(3)*2, o=1+d.Next(3); var own=new Mark60(e,s,t,o);
            var all=new[]{own,new Mark60((e+1+d.Next(2))%3,s,t,o),new Mark60(e,(s+1+d.Next(4))%5,t,o),new Mark60(e,s,t,o%3+1)}; var order=Mixed(4,d); var book=order.Select(i=>all[i]).ToArray(); return (book,Array.IndexOf(order,0));
        }
        // In what order the three traces lie on the table.
        public static int[] TracesOf(int seed)=>Mixed(3,Dice60(seed,2));
        // How often every piece of the map has to be turned yet. None lies right by itself.
        public static int[] TornOf(int seed) { var d=Dice60(seed,3); return Enumerable.Range(0,9).Select(_=>1+d.Next(3)).ToArray(); }
        // What to look for on the spot: a landmark, a pile of so many stones, or a red rag.
        public static int AimOf(CaseRule r,int seed)=>r.kind switch { 0=>Dice60(seed,4).Next(4), 1=>Dice60(seed,4).Next(4), _=>4+Dice60(seed,4).Next(4) };
        public static int AnswerOf(CaseRule r,int seed)
        {
            if(r.kind==0) return SealsOf(seed).right;
            if(r.kind==1) { var t=TracesOf(seed); return t[0]+3*t[1]+9*t[2]; }
            int n=0; var torn=TornOf(seed); for(int i=8;i>=0;i--) n=n*4+(4-torn[i])%4; return n;
        }

        // ------------------------------------------------------------ what one may do
        internal const int CaseBegin=0, CaseHear=1, CaseSolve=2, CaseHint=3, CaseDig=4, CaseClean=5, CaseFinish=6, CaseLeave=7;
        public bool CaseAct(int op,int n=0)=>Stabling(Owner,HorseAct.Case,op,n);
        bool ByShelf(Fighter f,Side s)=>StandOf(s) is {} m && Flat56(f.Place,m.transform.position)<shelfReach+Late;
        // The witness is at his work, at home or asleep: one may always ask him. Whoever has left his word with the keeper of the shelf when he is not there at all.
        internal bool ByWitness(Fighter f,CaseRule r,int i)
        {
            var n=NeighbourNamed(r.who[i]); bool there=n && n.isActiveAndEnabled;
            return there && Vector3.Distance(f.Place,n.Within(f.Place))<Folk.reach+4 || (!there || n.Asleep) && ByShelf(f,r.side);
        }
        internal string ServeCase(Fighter f,int op,int n,out bool ok)
        {
            ok=false; var d=f.Stable.cases; var all=CaseBook60.all; if(!Market56 || !land) return null;
            if(op==CaseBegin)
            {
                if((uint)n>=(uint)all.Length) return null; var fresh=all[n];
                if(d.active==n) return null; if(d.active>=0) return "Спершу закінчіть або відкладіть розпочату справу";
                if(d.Done(n)!=null) return "Цю справу ви вже закрили"; if(NextCase(d,fresh.side)!=n) return "Ця річ ще не знайшлася";
                if(!ByShelf(f,fresh.side)) return "Підійдіть до полиці знахідок";
                int round=d.round; var done=d.done; f.Stable.cases=d=new CaseData{active=n,step=1,seed=Seed60(f,n),round=round,done=done,begun=Seconds}; Note60(f,"begin"); ok=true; SaveSoon(); return "Нова справа: "+fresh.title;
            }
            if(d.active<0) return null; var r=all[d.active];
            switch(op)
            {
                case CaseHear:
                    if((uint)n>2 || d.step!=1 || (d.heard&1<<n)!=0) return null; if(n==2 && (d.heard&3)!=3) return "Спершу вислухайте двох перших";
                    if(!ByWitness(f,r,n)) return "Підійдіть ближче: "+r.who[n];
                    d.heard|=1<<n; if(d.heard==7) { d.step=2; d.hints=0; } Note60(f,"hear "+n); ok=true; SaveSoon(); return d.heard==7?"Усі троє сказали. Тепер зіставте почуте":d.heard==3?"Двоє кажуть різне. Спитайте третього: "+r.who[2]:"Записано до справи";
                case CaseSolve:
                    if(d.step!=2) return null;
                    if(n!=AnswerOf(r,d.seed)) { d.tries++; Note60(f,"wrong"); return r.kind switch { 0=>"Знак схожий, та не той. Придивіться ще", 1=>"Не сходиться. Котрась прикмета каже про іншого", _=>"Дороги ще не сходяться" }; }
                    if(!Lay(f,d,r)) return "Туди зараз не пройти. Спробуйте ще раз за мить";
                    d.step=3; d.hints=0; Note60(f,"solve"); ok=true; SaveSoon(); return "Зійшлося! Шукайте: "+r.place;
                case CaseHint:
                    if(d.step is not (2 or 3) || d.hints>=3) return null; d.hints++; Note60(f,"hint"); ok=true; SaveSoon(); return "";
                case CaseDig:
                    if(d.step!=3 || (uint)n>=(uint)d.marks.Length) return null; if(Flat56(f.Place,d.marks[n])>Dig60+Late) return "Підійдіть ближче"; if(f.Rides) return "З коня не копають";
                    if(d.kinds[n]==8) return "Тут лише знак. Шукайте наступний";
                    if(d.kinds[n]!=AimOf(r,d.seed)) { d.dug|=1<<n; d.tries++; Note60(f,"empty"); SaveSoon(); return "Порожньо. Звірте малюнок у записнику"; }
                    d.step=4; d.at=n; d.since=Seconds; d.hints=0; Note60(f,"dig"); ok=true; SaveSoon(); return "Є! Очистьте знахідку";
                case CaseClean:
                    if(d.step!=4) return null; if(Real60-Since60(f)<1.5) return "Обережно, ще трохи";
                    d.step=5; d.marks=Array.Empty<Vector3>(); d.kinds=Array.Empty<int>(); Note60(f,"clean"); ok=true; SaveSoon(); return "Напис проступив: "+r.script;
                case CaseFinish:
                    if(d.step!=5 || (uint)n>2) return null;
                    if(n==0 && !ByShelf(f,r.side)) return "Підійдіть до полиці знахідок"; if(n==1 && !ByWitness(f,r,r.heir)) return "Підійдіть ближче: "+r.who[r.heir];
                    int no=d.active; d.done=d.done.Append(new CaseEnd{no=no,end=n,day=FolkDays,shown=d.shown}).ToArray(); Note60(f,"end "+n); d.active=-1; d.Sound();
                    if(n==0) { firmLand.gifts=firmLand.gifts.Append(new CaseGift{no=no,day=FolkDays,name=f.Name}).TakeLast(60).ToArray(); ErrandsOf48(f).Trust(2); Announce($"{f.Name} передає громаді: {r.find}. «{r.sign}»"); }
                    if(n==1) { if(HomeOf(NeighbourNamed(r.who[r.heir])) is {} h && TiesOf(ErrandsOf48(f)) is {} ties) Warm(RegardOf(ties,h.Rule.id),8); f.Bag.Add(Item.Coin,CasePay); Announce($"{f.Name}: {r.home}"); }
                    FolkRevision++; ok=true; SaveSoon(); return n==0?"Річ на полиці. Поруч ваше ім’я":n==1?$"{r.who[r.heir]} дякує. +{CasePay} монет":"Річ стоїть у вас удома на столі";
                case CaseLeave:
                    var kept=d.done; int turn=d.round; Note60(f,"leave"); f.Stable.cases=new CaseData{done=kept,round=turn}; ok=true; SaveSoon(); return "Справу відкладено. Річ чекає коло полиці";
            }
            return null;
        }
        public const int CasePay=25;
        // Cleaning is measured by the clock of the computer: the day of the game runs fifty times faster.
        static double Real60=>Time.realtimeSinceStartupAsDouble; readonly Dictionary<string,double> dug60=new();
        double Since60(Fighter f)=>dug60.TryGetValue(f.Key,out var t)?t:0;
        int Salt60 { get { if(firmLand.salt==0) firmLand.salt=new System.Random(Guid.NewGuid().GetHashCode()).Next(1,int.MaxValue); return firmLand.salt; } }
        int Seed60(Fighter f,int no)=>1+Neighbour.Mix(f.Key,Salt60^no*7919,60)%1000000;
        // How far people get and how long it takes: the log is the only measure of it.
        void Note60(Fighter f,string what)
        {
            var d=f.Stable.cases; if(what=="dig") dug60[f.Key]=Real60;
            Debug.Log($"CASE60 {f.Name} no {d.active} {what} step {d.step} tries {d.tries} hints {d.hints} min {(Seconds-d.begun)/4320:0.0}");
        }

        // ------------------------------------------------------------ places. The server alone knows them until they are earned
        bool Lay(Fighter f,CaseData d,CaseRule r)
        {
            var dice=new System.Random(unchecked(Salt60*31+d.seed*131+d.round*17)); int aim=AimOf(r,d.seed); d.dug=d.at=0;
            if(r.kind==1) { if(!Spots60(PlaceFor(r),dice,4,true,out var trail)) return false; d.marks=new[]{trail[0]}; d.kinds=new[]{8}; return true; }
            if(!Spots60(PlaceFor(r),dice,4,false,out var at)) return false;
            d.marks=at; d.kinds=Mixed(4,dice).Select(k=>k+(r.kind==2?4:0)).ToArray(); return true;
        }
        // A place that is gone from the map is replaced by the nearest one of the same country.
        Lands.Place PlaceFor(CaseRule r)
        {
            if(Array.Find(land.places,p=>p.name==r.place) is {} own) return own;
            var at=StandOf(r.side)?StandOf(r.side).transform.position:Vector3.zero; return land.places.Where(p=>(p.at-new Vector2(at.x,at.z)).magnitude>60).OrderBy(p=>(p.at-new Vector2(at.x,at.z)).sqrMagnitude).First();
        }
        internal bool Spots60(Lands.Place p,System.Random dice,int count,bool chain,out Vector3[] at)
        {
            var list=new List<Vector3>(); at=null; if(p==null) return false; var way=new NavMeshPath(); int asked=0;
            // The nearest yard may stand across the river, so several are asked.
            var yards=land.lots.OrderBy(l=>(l.gate-p.at).sqrMagnitude).Take(5).Select(l=>land.Rest(new Vector3(l.gate.x,0,l.gate.y))).ToArray();
            bool Comes(Vector3 a,Vector3 b)=>NavMesh.CalculatePath(a,b,NavMesh.AllAreas,way) && way.status==NavMeshPathStatus.PathComplete;
            for(int j=0;j<2400 && list.Count<count && asked<90;j++)
            {
                float wide=j/2400f*75; var mid=chain && list.Count>0?list[^1]:new Vector3(p.at.x,0,p.at.y); float a=(float)dice.NextDouble()*Mathf.PI*2, r=chain && list.Count>0?Mathf.Lerp(18,30+wide*.4f,(float)dice.NextDouble()):Mathf.Lerp(8,p.radius+26+wide,(float)dice.NextDouble());
                var spot=land.Rest(new Vector3(mid.x+Mathf.Cos(a)*r,0,mid.z+Mathf.Sin(a)*r));
                if(list.Exists(x=>Flat56(x,spot)<(chain?15:12)) || chain && Flat56(spot,new Vector3(p.at.x,0,p.at.y))>p.radius+85) continue;
                if(!NavMesh.SamplePosition(spot,out var ground,.8f,NavMesh.AllAreas) || !Wilderness(ground.position)) continue;
                if(Mathf.Abs(land.Rest(ground.position+Vector3.right).y-land.Rest(ground.position+Vector3.left).y)>.5f || Mathf.Abs(land.Rest(ground.position+Vector3.forward).y-land.Rest(ground.position+Vector3.back).y)>.5f) continue;
                if(Array.Exists(sites,x=>x && x.kind==SiteKind.Field && Flat56(x.transform.position,ground.position)<9)) continue;
                if(Physics.CheckSphere(ground.position+Vector3.up*1.5f,1.25f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) continue;
                asked++; if(list.Count>0?!Comes(list[0],ground.position):!Array.Exists(yards,y=>Comes(y,ground.position))) continue;
                list.Add(ground.position);
            }
            at=list.ToArray(); return list.Count==count;
        }
        void CaseTick()
        {
            if(Visiting || !Market56 || !land) return;
            foreach(var f in Fighters)
            {
                if(f.Gone) continue; var d=f.Stable.cases; if(d.active<0 || d.step is not (3 or 4)) continue; var r=CaseBook60.all[d.active];
                // The ground has changed since: the same thing lies somewhere else, and nothing that was learnt is lost.
                if(d.step==3 && (d.marks.Length==0 || d.round>=0 && Array.Exists(d.marks,m=>Flat56(m,f.Place)<25 && !NavMesh.SamplePosition(land.Rest(m),out _,2,NavMesh.AllAreas)))) { d.round++; if(Lay(f,d,r)) { Say(f,"Прикмети змістилися. Гляньте в записник"); SaveSoon(); } continue; }
                if(d.step==4 && !dug60.ContainsKey(f.Key)) dug60[f.Key]=Real60-9;
                if(d.step!=3 || r.kind!=1 || d.kinds[^1]!=8 || Flat56(f.Place,d.marks[^1])>5) continue;
                // One rag after another, and the landmark at the end.
                var dice=new System.Random(unchecked(Salt60*31+d.seed*131+d.round*17)); if(!Spots60(PlaceFor(r),dice,4,true,out var trail)) { d.round++; continue; }
                int next=d.marks.Length; d.marks=d.marks.Append(trail[next]).ToArray(); d.kinds=Enumerable.Repeat(8,next).Append(next==3?AimOf(r,d.seed):8).ToArray(); d.at=next; SaveSoon();
                Say(f,next==3?"Остання прикмета зовсім поруч: "+CaseBook60.marks[d.kinds[3]]:$"Знак знайдено: {next} з 3. Наступний видно звідси");
            }
        }
        // Where to go now, for the needle and for the button.
        public Vector3? CaseSpot(out string name)
        {
            name=""; var d=Mine60; if(d.active<0) return null; var r=CaseNow; name=r.title;
            Vector3? Man(int i) { var n=NeighbourNamed(r.who[i]); return n && n.isActiveAndEnabled && !n.Asleep?n.transform.position:StandOf(r.side)?Before60(r.side):null; }
            switch(d.step)
            {
                case 1: var me=Outer(player.transform.position); var left=(d.heard&3)==3?2:(d.heard&1)!=0?1:(d.heard&2)!=0?0:NeighbourNamed(r.who[0]) is {} a && NeighbourNamed(r.who[1]) is {} b && (b.transform.position-me).sqrMagnitude<(a.transform.position-me).sqrMagnitude?1:0; name=r.who[left]; return Man(left);
                case 3: name=r.place; if(d.marks.Length==0) return null; if(r.kind==1) return d.marks[^1]; if(d.hints>=2) { int i=Array.IndexOf(d.kinds,AimOf(r,d.seed)); if(i>=0) return d.marks[i]; } return land.Rest(d.marks.Aggregate(Vector3.zero,(s,m)=>s+m)/d.marks.Length);
                case 5: return null;
            }
            return null;
        }
        public Vector3 Before60(Side s)=>land.Rest(StandOf(s).transform.position+StandOf(s).transform.forward*1.5f);
        public Vector3? HeirSpot(CaseRule r)=>NeighbourNamed(r.who[r.heir]) is {} n && n.isActiveAndEnabled && !n.Asleep?n.transform.position:StandOf(r.side)?Before60(r.side):null;

        // ------------------------------------------------------------ what is seen
        void SetStands60()
        {
            foreach(var (side,s) in shelfSpots)
            {
                var g=new GameObject("finds "+side).transform; g.SetParent(Addresses.Current.transform,false); g.SetPositionAndRotation(land.Rest(new Vector3(s.x,0,s.y)),Quaternion.Euler(0,s.z,0));
                var box=g.gameObject.AddComponent<BoxCollider>(); box.center=new(0,.47f,0); box.size=new(.68f,.94f,.6f); var o=g.gameObject.AddComponent<NavMeshObstacle>(); o.shape=NavMeshObstacleShape.Box; o.center=box.center; o.size=box.size; o.carving=true; o.carvingTimeToStationary=0;
                var m=g.gameObject.AddComponent<CaseMark>(); m.side=side; stands60[side]=m;
                if(!Dedicated.Headless && Resources.Load<GameObject>("Finds/Find_Stand") is {} look) { var v=Instantiate(look,g); foreach(var c in v.GetComponentsInChildren<Collider>()) Destroy(c); v.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.Euler(0,180,0)); }
            }
        }
        readonly List<CaseMark> marks60=new(); readonly List<GameObject> props60=new(); int sign60=int.MinValue; float look60; Transform root60;
        internal IEnumerable<CaseMark> Marks60=>stands60.Values.Concat(marks60.Where(m=>m));
        // Until he has a horse and his first letter is delivered nothing else lies under his hand: one E by the inn must give him the horse, not a case of three witnesses.
        bool Fresh63=>TaleNow is {} s && s.part<2;
        void ShowCases()
        {
            if(!Market56 || !player || !land || stands60.Count==0 || Time.time<look60) return; look60=Time.time+.4f;
            var d=Mine60; var table=Table60(); int sign=HashCode.Combine(d.active,d.step,d.marks.Length,d.dug,d.done.Length,firmLand.gifts.Length,table?table.GetHashCode():0,HashCode.Combine(d.round,Fresh63)); if(sign==sign60) return; sign60=sign;
            foreach(var m in marks60) if(m) Destroy(m.gameObject); marks60.Clear(); foreach(var p in props60) if(p) Destroy(p); props60.Clear(); if(!root60) { root60=new GameObject("Old things").transform; root60.SetParent(transform,false); }
            GameObject Put60(string id,Transform at,Vector3 where,float turn,float big=1)
            {
                if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null || Resources.Load<GameObject>("Finds/"+id) is not {} look) return null;
                var v=Instantiate(look,at); foreach(var c in v.GetComponentsInChildren<Collider>()) Destroy(c); v.transform.SetLocalPositionAndRotation(where,Quaternion.Euler(0,turn,0)); v.transform.localScale=Vector3.one*big; return v;
            }
            foreach(var (side,stand) in stands60)
            {
                // The last three gifts on the cushion, and beside the shelf the thing nobody has explained yet.
                int k=0; foreach(var g in firmLand.gifts.Where(g=>CaseBook60.all[g.no].side==side).GroupBy(g=>CaseBook60.all[g.no].thing).Select(g=>g.Last())) if(Put60(CaseBook60.things[CaseBook60.all[g.no].kind],stand.transform,new Vector3(new[]{0f,-.17f,.17f}[k%3],.92f,0),180+k*25,.8f) is {} v) { props60.Add(v); k++; }
                if(d.active>=0 || Fresh63 || NextCase(d,side)<0) continue;
                var spot=land.Rest(stand.transform.TransformPoint(new Vector3(1.5f,0,.9f))); var thing=new GameObject("Found "+side).AddComponent<CaseMark>(); thing.side=side; thing.thing=true; thing.transform.SetParent(root60,false); thing.transform.SetPositionAndRotation(spot,Quaternion.Euler(0,stand.transform.eulerAngles.y+30,0)); marks60.Add(thing);
                Put60(CaseBook60.things[CaseBook60.all[NextCase(d,side)].kind],thing.transform,Vector3.zero,160,1.8f);
            }
            if(d.active>=0 && d.step==3) for(int i=0;i<d.marks.Length;i++)
            {
                var m=new GameObject("Mark "+i).AddComponent<CaseMark>(); m.mark=i; m.transform.SetParent(root60,false); // The cloth of a rag flies towards the next one.
                var on=i+1<d.marks.Length?d.marks[i+1]-d.marks[i]:Vector3.zero; float turn=d.kinds[i]==8 && on!=Vector3.zero?Mathf.Atan2(on.x,on.z)*Mathf.Rad2Deg-90:(d.seed*37+i*101)%360; m.transform.SetPositionAndRotation(land.Rest(d.marks[i]),Quaternion.Euler(0,turn,0)); marks60.Add(m);
                Put60(CaseBook60.looks[d.kinds[i]],m.transform,Vector3.zero,0); if((d.dug&1<<i)!=0) Put60("Mark_Pit",m.transform,new Vector3(0,0,-1.1f),0);
            }
            // What he kept stands on his own table.
            if(table) { int k=0; var b=new Bounds(table.transform.position,Vector3.zero); foreach(var r in table.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds); foreach(var e in d.done.Where(e=>e.end==2).TakeLast(3)) { var at=new Vector3(b.center.x,b.max.y,b.center.z)+table.transform.right*new[]{0f,-.35f,.35f}[k++%3]; if(Put60(CaseBook60.things[CaseBook60.all[e.no].kind],root60,root60.InverseTransformPoint(at),table.transform.eulerAngles.y+180,.9f) is {} v) props60.Add(v); } }
        }
        Building Table60()=>Abode<0 || !Mine60.done.Any(e=>e.end==2)?null:buildings.Find(b=>b && !b.Planned && b.Lot==Abode && b.Rule.id=="Table") ?? buildings.Find(b=>b && !b.Planned && b.Lot==Abode && b.Rule.gift);
    }
}
