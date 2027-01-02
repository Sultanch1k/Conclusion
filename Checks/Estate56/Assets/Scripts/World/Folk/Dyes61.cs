using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    // One batch on his own shelf: what it is, how many portions are left, its number and how it came out.
    [Serializable] public sealed class DyePot { public int kind, left, no, grade; }
    // What one person knows of the craft. It goes to him alone, and everything he has found out stays his.
    [Serializable] public sealed class DyeData
    {
        // 0 has not begun, 1 looks, mixes and brews, 2 chooses his mark, 3 paints, 4 is a dyer.
        // The one who taught him stays the same, whichever table he stands at.
        public int home=-1, step, seen, known, mark, made, brew=-1, seed, starts, day=-1, served, yard=-1, shade=-1, crest=-1, gold=-1; public int[] kit={}; public DyePot[] pots={};
        internal DyeData Sound()
        {
            step=Mathf.Clamp(step,0,4); if(home<0 || home>4) { home=-1; if(step<4) step=0; } seen&=255; known&=63; if((uint)mark>45) mark=0; made=Mathf.Max(0,made); if(brew<-1 || brew>=DyeBook61.Kinds) brew=-1; starts=Mathf.Clamp(starts,0,2); served=Mathf.Max(0,served); if(shade<-1 || shade>2) shade=-1; if(crest<-1 || crest>3) crest=-1;
            if(kit==null || kit.Length!=DyeBook61.stuffs.Length) kit=new int[DyeBook61.stuffs.Length]; for(int i=0;i<kit.Length;i++) kit[i]=Mathf.Clamp(kit[i],0,9);
            pots=Array.FindAll(pots ?? Array.Empty<DyePot>(),p=>p!=null && (uint)p.kind<DyeBook61.Kinds && p.left is >0 and <=DyeBook61.Portions && (uint)p.grade<4).Take(HamletServer.Pots61).ToArray(); return this;
        }
        public DyePot Of(int kind)=>Array.Find(pots,p=>p.kind==kind);
        public bool Has(int kind)=>Of(kind)!=null;
    }
    // A painted sign by a gate. Short names: everybody hears of every sign. l lot, s shade, c crest, g the hour the gold is gone, m mark, n batch, q grade, a author.
    [Serializable] public sealed class DyeSign { public int l, s=-1, c=-1, g=-1, m, n, q; public string a=""; }
    [Serializable] public sealed class DyeOrder { public int id, lot, shade=-1, price; public bool crest, gold; public double until, due; public string who="", name="", taker="", takerName=""; }
    // The purse of the cities for one day, and who has a right to a part of it.
    [Serializable] public sealed class DyePurse { public int day=-1, spent, before; public string[] active={}, served={}; }
    public sealed class DyeTable : MonoBehaviour { public Side side; }

    public sealed partial class HamletServer
    {
        // [ТЕСТ] The whole economy of the craft. One who is active adds so much to the purse, and may take so many orders a day.
        public const int Pots61=12, PerHead61=60, Quota61=3, Reserve61=14, First61=15, Show61=4, Dearest61=2000, Days61=3, GoldHours61=7*24; public const float table61=3.4f;
        // Checked by Dye61PlayTests.Scout: beside the shelf of finds, level and free. The third number is the turn.
        internal static readonly Dictionary<Side,Vector3> tableSpots=new() { [Side.Host]=new(-184.0f,86.2f,-103f), [Side.Crown]=new(-756.0f,88.2f,92f), [Side.Free]=new(579.5f,-361.9f,92f), [Side.Tsar]=new(-22.2f,698.0f,92f), [Side.Khan]=new(-88.4f,-740.9f,92f) };
        static readonly Dictionary<Side,string> clients61=new() { [Side.Host]="Палажка", [Side.Crown]="Войцех", [Side.Free]="Федір", [Side.Tsar]="Параска", [Side.Khan]="Айше" };
        static readonly Dictionary<Side,int> lessons61=new() { [Side.Host]=DyeBook61.Red, [Side.Crown]=DyeBook61.Amber, [Side.Free]=DyeBook61.Blue, [Side.Tsar]=DyeBook61.Red, [Side.Khan]=DyeBook61.Blue };
        readonly Dictionary<Side,DyeTable> tables61=new(); readonly Dictionary<string,double> fire61=new();
        public DyeTable TableOf(Side s)=>tables61.TryGetValue(s,out var t)?t:null;
        public IEnumerable<DyeTable> Tables61=>tables61.Values;
        public static string Client61(Side s)=>clients61[s]; public static int Want61(DyeData d)=>lessons61[(Side)d.home];
        public DyeOrder[] Orders61=>firmLand.dyeOrders; public DyeSign[] Signs61=>firmLand.dyeSigns;
        public DyeSign SignAt(int lot)=>Array.Find(firmLand.dyeSigns,s=>s.l==lot);
        public bool Mine(DyeOrder o)=>Visiting?o.name==Self2:o.who==Myself;
        public bool Takes(DyeOrder o)=>Visiting?o.takerName==Self2:o.taker!="" && o.taker==Myself;
        public int Day61=>(int)(Seconds/realDay); public int Hour61=>(int)(Seconds/(realDay/24));
        // The crest of the feast changes every seven real days. What has been painted stays.
        public int Feast61=>Day61/7%DyeBook61.crests.Length;
        // What a city asks for today: always one shade, and two more things. The same for everybody.
        public static (int kind,int price)[] City61(Side s,int day)
        {
            var d=new System.Random(unchecked(day*7919+(int)s*104729)); int a=d.Next(3); return new[]{(a,10),d.Next(2)==0?((a+1+d.Next(2))%3,10):(DyeBook61.Clear,11),d.Next(2)==0?(DyeBook61.Ink,12):(DyeBook61.Gold,14)};
        }
        // While the first two are not sold, the first line asks for what the lesson has taught: there are two portions of it on his shelf.
        public static (int kind,int price)[] City61(Side s,int day,DyeData d)
        {
            var c=City61(s,day); if(d.starts>=2 || d.home<0) return c; int want=Want61(d), at=Array.FindIndex(c,x=>x.kind==want); if(at>0) c[at]=c[0]; c[0]=(want,10); return c;
        }
        // A horse of his own or a closed case: coming in once adds nothing to the purse.
        static bool Proven61(Fighter f)=>f.Stable.own>=2 || f.Stable.cases.done.Length>0;

        // ------------------------------------------------------------ what one may do
        internal const int DyeBegin=0, DyeLook=1, DyeBrew=2, DyePour=3, DyeMark=4, DyePaint=5, DyeAsk=6, DyeTake=7, DyeHand=8, DyeDrop=9, DyeCity=10, DyeShow=11;
        public bool DyeAct(int op,int n=0)=>Stabling(Owner,HorseAct.Dye,op,n);
        DyeTable TableBy(Fighter f,float spare=Late)=>tables61.Values.FirstOrDefault(t=>t && Flat56(f.Place,t.transform.position)<table61+spare);
        public static int Ask61(int shade,bool crest,bool gold,int days,int price)=>shade+1+(crest?4:0)+(gold?8:0)+days*16+price*64;
        bool Lacks61(DyeData d,int shade,bool crest,bool gold,out string what)
        {
            what=shade>=0 && !d.Has(shade)?DyeBook61.names[shade]:crest && !d.Has(DyeBook61.Ink)?DyeBook61.names[DyeBook61.Ink]:gold && !d.Has(DyeBook61.Gold)?DyeBook61.names[DyeBook61.Gold]:null; return what!=null;
        }
        static DyePot Spend61(DyeData d,int kind) { var p=d.Of(kind); p.left--; if(p.left<=0) d.pots=Array.FindAll(d.pots,x=>x!=p); return p; }
        void Note61(Fighter f,string what) => Debug.Log($"DYE61 {f.Name} {what} step {f.Stable.dyes.step} made {f.Stable.dyes.made} purse {firmLand.dyePurse.spent}");
        // Paint on somebody's sign. The shade, the crest and the mark stay for ever, only the gold is for a feast.
        void Brush61(Fighter f,DyeData d,int lot,int shade,bool crest,bool gold)
        {
            var s=SignAt(lot); if(s==null) firmLand.dyeSigns=firmLand.dyeSigns.Append(s=new DyeSign{l=lot}).ToArray(); DyePot p=null;
            if(shade>=0) { p=Spend61(d,shade); s.s=shade; s.q=p.grade; s.n=p.no; s.m=d.mark; s.a=f.Name; } if(crest) { Spend61(d,DyeBook61.Ink); s.c=Feast61; } if(gold) { Spend61(d,DyeBook61.Gold); s.g=Hour61+GoldHours61; }
            FolkRevision++;
        }
        internal string ServeDye(Fighter f,int op,int n,out bool ok)
        {
            ok=false; var d=f.Stable.dyes; var table=TableBy(f); if(!Market56 || !land) return null; if(table==null && op!=DyeShow) return "Підійдіть до столу барвника"; if(op!=DyeBegin && op!=DyeAsk && op!=DyeDrop && op!=DyeShow && d.step==0) return null; var me=KeyOf59(f);
            switch(op)
            {
                case DyeBegin:
                    if(d.step!=0) return null; d.step=1; d.home=(int)table.side; d.kit=new[]{2,3,2,3,3,1,2,2}; Note61(f,"begin"); ok=true; SaveSoon(); return clients61[table.side]+" замовляє барвник для вивіски. Матеріали на столі ваші";
                case DyeLook:
                    if((uint)n>=(uint)DyeBook61.stuffs.Length || (d.seen&1<<n)!=0) return null; d.seen|=1<<n; ok=true; SaveSoon(); return "";
                case DyeBrew:
                {
                    if(d.brew>=0) return "Казан зайнятий"; if(d.pots.Length>=Pots61) return "На вашій полиці немає місця. Спершу витратьте щось"; var jars=new[]{n&7,n>>3&7,n>>6&7}; if(n>>9!=0) return null; int kind=DyeBook61.Brew(jars); if(kind<0) return DyeBook61.Why(jars);
                    foreach(var g in jars.GroupBy(j=>j)) if(d.kit[g.Key]+f.Bag[DyeBook61.stuffs[g.Key]]<g.Count()) return "Бракує: "+Labels.Name(DyeBook61.stuffs[g.Key]);
                    foreach(int j in jars) if(d.kit[j]>0) d.kit[j]--; else f.Bag.Take(DyeBook61.stuffs[j],1);
                    d.brew=kind; d.seed=1+Neighbour.Mix(f.Key,d.made*31+Day61,61)%1000000; d.seen|=jars.Aggregate(0,(a,j)=>a|1<<j); fire61[me]=Real60; Note61(f,"brew "+kind); ok=true; SaveSoon(); return "";
                }
                case DyePour:
                {
                    // The stirring changes only how deep the colour looks, so the count of a client is good enough. The time is ours.
                    if(d.brew<0) return null; if(fire61.TryGetValue(me,out var lit) && Real60-lit<8) return "Ще не готове"; int kind=d.brew; d.brew=-1; d.made++; d.known|=1<<kind; d.pots=d.pots.Append(new DyePot{kind=kind,left=DyeBook61.Portions,no=d.made,grade=Mathf.Clamp(n,0,3)}).ToArray();
                    if(d.step==1 && kind==Want61(d)) d.step=d.mark==0?2:3; Note61(f,"pour "+kind+" grade "+n); ok=true; SaveSoon(); return $"{DyeBook61.names[kind]}, партія № {d.made}: {DyeBook61.Portions} порції";
                }
                case DyeMark:
                    if(n is <1 or >45) return null; d.mark=n; if(d.step==2) d.step=3; Note61(f,"mark"); ok=true; SaveSoon(); return "Ваше клеймо готове. Його побачить кожен, хто замовить у вас";
                case DyePaint:
                {
                    // His own sign, or the sign of the lesson while he has no yard.
                    if(n==DyeBook61.Clear || !d.Has(n) || d.step<3) return null; bool first=d.step==3; if(first && n!=Want61(d)) return $"{clients61[(Side)d.home]} просить: {DyeBook61.names[Want61(d)]}";
                    if(first || d.yard<0)
                    {
                        if(n>2 && d.shade<0) return "Спершу пофарбуйте вивіску"; Spend61(d,n); if(n<3) d.shade=n; else if(n==DyeBook61.Ink) d.crest=Feast61; else d.gold=Hour61+GoldHours61;
                        if(first) { d.step=4; f.Bag.Add(Item.Coin,First61); if(HomeOf(NeighbourNamed(clients61[(Side)d.home])) is {} h && TiesOf(ErrandsOf48(f)) is {} ties) Warm(RegardOf(ties,h.Rule.id),5); Note61(f,"first"); }
                        ok=true; SaveSoon(); return first?$"Гляньте на вивіску! {clients61[(Side)d.home]} платить {First61} монет":"Гляньте на вивіску коло столу";
                    }
                    if(n>2 && SignAt(d.yard)==null) return "Спершу пофарбуйте вивіску"; Brush61(f,d,d.yard,n<3?n:-1,n==DyeBook61.Ink,n==DyeBook61.Gold); ok=true; SaveSoon(); return "Вивіска коло ваших воріт має новий вигляд";
                }
                case DyeAsk:
                {
                    int shade=(n&3)-1, days=n>>4&3, price=n>>6; bool crest=(n&4)!=0, gold=(n&8)!=0; if(n<0) return null; if(d.yard<0) return "Вивіску вішають коло воріт свого двору"; if(shade<0 && !crest && !gold) return "Виберіть, що саме зробити"; if(shade<0 && SignAt(d.yard)==null) return "Перше замовлення має містити колір";
                    if(days is <1 or >Days61 || price is <1 or >Dearest61) return $"Ціна від 1 до {Dearest61} монет"; if(firmLand.dyeOrders.Any(o=>o.who==me)) return "Ваше замовлення вже висить"; if(!f.Bag.Take(Item.Coin,price)) return $"Потрібно монет: {price}";
                    firmLand.dyeOrders=firmLand.dyeOrders.Append(new DyeOrder{id=++firmLand.dyeId,lot=d.yard,shade=shade,crest=crest,gold=gold,price=price,until=Seconds+days*realDay,who=me,name=f.Name}).ToArray(); Note61(f,"ask "+price); FolkRevision++; ok=true; SaveSoon(); return $"{price} монет лежать у громади, доки роботу не виконано";
                }
                case DyeTake:
                {
                    var o=Array.Find(firmLand.dyeOrders,x=>x.id==n); if(o==null) return "Замовлення вже немає"; if(d.step<4) return "Спершу закінчіть свою першу вивіску"; if(o.who==me) return "Це ваше замовлення"; if(o.taker!="") return "Його вже взяв інший майстер"; if(firmLand.dyeOrders.Count(x=>x.taker==me)>=2) return "Спершу здайте взяті замовлення";
                    o.taker=me; o.takerName=f.Name; o.due=Math.Min(o.until,Seconds+realDay); Tell59(o.who,f.Name+" узявся за вашу вивіску"); FolkRevision++; ok=true; SaveSoon(); return "Замовлення ваше на добу";
                }
                case DyeHand:
                {
                    var o=Array.Find(firmLand.dyeOrders,x=>x.id==n); if(o==null || o.taker!=me) return "Замовлення вже немає"; if(Stale61(o) is {} why) { Close61(o,why); return why; } if(Lacks61(d,o.shade,o.crest,o.gold,out var what)) return "Бракує: "+what;
                    // First it is off the board, then it is paid: a second letter finds nothing.
                    firmLand.dyeOrders=Array.FindAll(firmLand.dyeOrders,x=>x!=o); Brush61(f,d,o.lot,o.shade,o.crest,o.gold); int cut=Mathf.Max(1,Mathf.RoundToInt(o.price*.05f)); if(o.price-cut>0) HorsePay(me,o.price-cut); Tell59(o.who,$"Вивіску готово. Майстер: {f.Name}"); Note61(f,"hand "+o.price); ok=true; SaveSoon(); return $"Роботу прийнято: +{o.price-cut} монет";
                }
                case DyeDrop:
                {
                    var o=Array.Find(firmLand.dyeOrders,x=>x.id==n); if(o==null) return null; if(o.taker==me) { o.taker=o.takerName=""; o.due=0; Tell59(o.who,f.Name+" відмовився від вашої вивіски. Замовлення знову вільне"); FolkRevision++; ok=true; SaveSoon(); return "Замовлення знову вільне"; }
                    if(o.who!=me) return null; if(o.taker!="") return "Майстер уже працює. Зачекайте, доки мине його доба"; Close61(o,null); ok=true; return $"Повернуто {o.price} монет";
                }
                case DyeCity:
                {
                    if(d.step<4 || (uint)n>2) return null; var (kind,price)=City61(table.side,Day61,d)[n]; if(!d.Has(kind)) return "Бракує: "+DyeBook61.names[kind]; Turn61(); var purse=firmLand.dyePurse; if(d.day!=Day61) { d.day=Day61; d.served=0; }
                    // The first two are for every beginner, even when the purse is empty.
                    if(d.starts<2) { d.starts++; Spend61(d,kind); f.Bag.Add(Item.Coin,price); Note61(f,"start "+price); ok=true; SaveSoon(); return $"Місто дякує: +{price} монет"; }
                    if(!Proven61(f)) return "Далі місто замовляє в тих, хто має свого коня або закриту справу"; if(d.served>=Quota61) return "На сьогодні досить. Завтра будуть нові замовлення"; Active61(f);
                    if(Left61(me)<price) return "Міська скарбничка на сьогодні порожня. Є замовлення від людей";
                    purse.spent+=price; d.served++; if(!purse.served.Contains(me)) purse.served=purse.served.Append(me).ToArray(); Spend61(d,kind); f.Bag.Add(Item.Coin,price); Note61(f,"city "+price); FolkRevision++; ok=true; SaveSoon(); return $"Місто дякує: +{price} монет";
                }
                case DyeShow:
                {
                    // A portion of his own, or the keeper of the shelf for four coins. It opens a word and a hint, never a thing.
                    var c=f.Stable.cases; if(c.active<0 || c.step<2 || c.shown) return null; var r=CaseBook60.all[c.active];
                    if(n==0) { if(!d.Has(DyeBook61.Clear)) return "Бракує: "+DyeBook61.names[DyeBook61.Clear]; Spend61(d,DyeBook61.Clear); } else { if(!ByShelf(f,r.side)) return "Підійдіть до полиці знахідок"; if(!f.Bag.Take(Item.Coin,Show61)) return $"Потрібно монет: {Show61}"; }
                    c.shown=true; if(c.step is 2 or 3 && c.hints<3) c.hints++; Note61(f,"show "+n); ok=true; SaveSoon(); return "Проступив прихований напис";
                }
            }
            return null;
        }
        // ------------------------------------------------------------ the purse
        void Turn61()
        {
            var p=firmLand.dyePurse; if(p.day==Day61) return; p.before=p.day==Day61-1?p.active.Length:0; p.day=Day61; p.spent=0; p.active=p.served=Array.Empty<string>();
        }
        void Active61(Fighter f) { Turn61(); var p=firmLand.dyePurse; var me=KeyOf59(f); if(Proven61(f) && !p.active.Contains(me)) p.active=p.active.Append(me).ToArray(); }
        // What is left for this person: whoever has had nothing today keeps his part until the evening.
        internal int Left61(string who)
        {
            var p=firmLand.dyePurse; int whole=PerHead61*Mathf.Max(1,Mathf.Max(p.before,p.active.Length)), waits=p.served.Contains(who)?p.active.Count(a=>!p.served.Contains(a))*Reserve61:0; return whole-p.spent-waits;
        }
        string Stale61(DyeOrder o)=>o.until<Seconds?"Строк замовлення минув":registry?.OnLot(o.lot)?.who is not {} id || registry.ByKey(Owned61(o.who))?.id!=id?"Двір уже має іншого господаря":null;
        string Owned61(string key)=>key==Myself?Owner:key;
        void Close61(DyeOrder o,string why)
        {
            firmLand.dyeOrders=Array.FindAll(firmLand.dyeOrders,x=>x!=o); HorsePay(o.who,o.price); if(why!=null) Tell59(o.who,$"{why}. {o.price} монет повернуто"); if(o.taker!="") Tell59(o.taker,"Замовлення на вивіску закрито"); FolkRevision++; SaveSoon();
        }
        float tick61;
        void DyeTick()
        {
            if(Visiting || !Market56 || registry==null || Time.time<tick61) return; tick61=Time.time+2; Turn61();
            foreach(var f in Fighters) if(!f.Gone) { f.Stable.dyes.yard=registry.ByKey(f==Hero?Owner:f.Key) is {} h && registry.YardOf(h) is {} t?registry.Of(t.address).lot:-1; Active61(f); }
            foreach(var o in firmLand.dyeOrders.ToArray()) { if(Stale61(o) is {} why) Close61(o,why); else if(o.taker!="" && o.due<Seconds) { Tell59(o.taker,"Доба минула. Замовлення знову вільне"); o.taker=o.takerName=""; o.due=0; FolkRevision++; SaveSoon(); } }
        }
        static void SoundDyes(FirmsData d)
        {
            d.dyeSigns=Array.FindAll(d.dyeSigns ?? Array.Empty<DyeSign>(),s=>s?.a!=null && s.l>=0 && s.s is >=0 and <3 && s.c is >=-1 and <4 && (uint)s.m<=45 && (uint)s.q<4).GroupBy(s=>s.l).Select(g=>g.Last()).ToArray();
            d.dyeOrders=Array.FindAll(d.dyeOrders ?? Array.Empty<DyeOrder>(),o=>o?.who!=null && o.name!=null && o.taker!=null && o.takerName!=null && o.who!="" && o.price is >0 and <=Dearest61 && o.shade is >=-1 and <3 && !double.IsNaN(o.until) && !double.IsNaN(o.due));
            d.dyePurse??=new DyePurse(); d.dyePurse.active??=Array.Empty<string>(); d.dyePurse.served??=Array.Empty<string>();
        }
        // Nobody learns another one's key, and the lists of the purse stay at home.
        static void HideDyes(FirmsData d,string who)
        {
            foreach(var o in d.dyeOrders) { if(o.who==who) o.name=Self2; if(o.taker!="" && o.taker==who) o.takerName=Self2; o.who=o.taker=""; } d.dyePurse=new DyePurse();
        }

        // ------------------------------------------------------------ what is seen
        void SetTables61()
        {
            foreach(var (side,s) in tableSpots)
            {
                var g=new GameObject("dyes "+side).transform; g.SetParent(Addresses.Current.transform,false); g.SetPositionAndRotation(land.Rest(new Vector3(s.x,0,s.y)),Quaternion.Euler(0,s.z,0));
                var box=g.gameObject.AddComponent<BoxCollider>(); box.center=new(0,.45f,0); box.size=new(1.72f,.9f,.8f); var o=g.gameObject.AddComponent<NavMeshObstacle>(); o.shape=NavMeshObstacleShape.Box; o.center=box.center; o.size=box.size; o.carving=true; o.carvingTimeToStationary=0;
                var t=g.gameObject.AddComponent<DyeTable>(); t.side=side; tables61[side]=t; if(!Dedicated.Headless) Model61("Dye_Table",g,Vector3.zero,180);
            }
            if(!Dedicated.Headless) Debug.Log("STANDARDS61 "+Standards61.Hang(this));
        }
        public Vector3 BeforeTable(Side s)=>land.Rest(TableOf(s).transform.position+TableOf(s).transform.forward*1.3f);
        static GameObject Model61(string id,Transform at,Vector3 where,float turn)
        {
            if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null || Resources.Load<GameObject>("Dyes/"+id) is not {} look) return null;
            var v=Instantiate(look,at); foreach(var c in v.GetComponentsInChildren<Collider>()) Destroy(c); v.transform.SetLocalPositionAndRotation(where,Quaternion.Euler(0,turn,0)); return v;
        }
        public static readonly Color[] tints61={new(.64f,.13f,.16f),new(.87f,.57f,.14f),new(.16f,.35f,.60f)};
        // The better it was stirred, the deeper it looks. Nothing else depends on it.
        static Color Tone61(int shade,int grade) { Color.RGBToHSV(tints61[shade],out float h,out float s,out float v); return Color.HSVToRGB(h,Mathf.Clamp01(s*(.72f+.11f*grade)),Mathf.Clamp01(v*(1.14f-.05f*grade))); }
        static void Tint61(GameObject g,Color c) { if(!g) return; var p=new MaterialPropertyBlock(); p.SetColor("_BaseColor",c); p.SetColor("_Color",c); foreach(var r in g.GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(p); }
        readonly Dictionary<int,(int sign,GameObject at)> hung61=new(); float look61; Transform root61;
        void Hang61(int key,Vector3 at,float turn,int shade,int crest,int gold,int grade)
        {
            // The gold goes out step by step. When it is gone the paint is as it was.
            int left=gold-Hour61, fade=left<=0?0:1+Mathf.Min(6,left/24); int sign=HashCode.Combine(shade,crest,fade,grade); if(hung61.TryGetValue(key,out var old)) { if(old.sign==sign && old.at) return; if(old.at) Destroy(old.at); }
            if(!root61) { root61=new GameObject("Signs").transform; root61.SetParent(transform,false); } var g=new GameObject("Sign "+key); g.transform.SetParent(root61,false); g.transform.SetPositionAndRotation(at,Quaternion.Euler(0,turn,0)); hung61[key]=(sign,g);
            Model61("Sign_Post",g.transform,Vector3.zero,0); var board=Model61("Sign_Board",g.transform,Vector3.zero,0); if(shade>=0) Tint61(board,Tone61(shade,grade)); if(crest>=0) Model61(DyeBook61.crestArt[crest],g.transform,Vector3.zero,0); if(fade>0) Tint61(Model61("Sign_Frame",g.transform,Vector3.zero,0),Color.Lerp(new Color(.42f,.34f,.22f),new Color(.95f,.72f,.20f),fade/7f));
        }
        // By the gate, on the side of the road, a step away from the way in.
        public bool SignPlace(int lot,out Vector3 at,out float turn)
        {
            at=default; turn=0; if(land.At(lot) is not {} l) return false; var on=new Vector3(l.inward.x,0,l.inward.y).normalized; var along=Vector3.Cross(Vector3.up,on); at=land.Rest(new Vector3(l.gate.x,0,l.gate.y)-on*.5f+along*2.3f); turn=Mathf.Atan2(on.x,on.z)*Mathf.Rad2Deg; return true;
        }
        void ShowDyes()
        {
            if(!Market56 || !player || !land || tables61.Count==0 || Dedicated.Headless || Time.time<look61) return; look61=Time.time+.5f; var me=player.transform.position; var keep=new HashSet<int>(); var d=Hero.Stable.dyes;
            foreach(var t in tables61.Values) if(Flat56(t.transform.position,me)<120) { int key=-1-(int)t.side; keep.Add(key); var at=land.Rest(t.transform.TransformPoint(new Vector3(-1.5f,0,.1f))); bool own=t.side==MySide || d.shade>=0; Hang61(key,at,t.transform.eulerAngles.y,own?d.shade:-1,own?d.crest:-1,own?d.gold:-1,2); }
            foreach(var s in firmLand.dyeSigns) if(SignPlace(s.l,out var at,out float turn) && Flat56(at,me)<130) { keep.Add(s.l); Hang61(s.l,at,turn,s.s,s.c,s.g,s.q); }
            foreach(var k in hung61.Keys.Where(k=>!keep.Contains(k)).ToArray()) { if(hung61[k].at) Destroy(hung61[k].at); hung61.Remove(k); }
        }
    }
}
