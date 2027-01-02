using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    // Made by Editor/RoadArt.cs, lies in Resources.
    public sealed class RoadKit59 : MonoBehaviour { public GameObject ox, covered, open, fire; }
    // A company on the road, as it is seen by the one who plays here.
    public sealed class Traveller : MonoBehaviour { public int party; public bool stray; }
    public enum Meet59 { Chumaks, Pedlar, Patrol, Drovers, Wright }

    // The road between the lands is not empty: every half a minute in the saddle there is somebody on it.
    // Where a company is follows from the clock alone, so nothing is sent and the server knows the same. Every number is a [ТЕСТ].
    public sealed partial class HamletServer
    {
        internal const float Gap59=240, Pace59=1.25f, Hail59=7;
        static readonly Meet59[] turn59={Meet59.Chumaks,Meet59.Patrol,Meet59.Pedlar,Meet59.Wright,Meet59.Drovers,Meet59.Patrol,Meet59.Chumaks,Meet59.Drovers,Meet59.Pedlar,Meet59.Wright};
        // What a pedlar has today, how many and for how much. A little cheaper than in a yard, once a day.
        static readonly (Item item,int n,int coins)[] packs59={(Item.Nails,10,19),(Item.Bandage,2,25),(Item.Candle,3,20),(Item.Powder,4,26),(Item.Arrow,10,26)};
        internal const int StrayPay=6, WrightPay=10;

        // ------------------------------------------------------------ the road
        sealed class Lane { public readonly List<Vector3> at=new(); public readonly List<float> far=new(); public readonly List<bool> dry=new(); public float Long=>far.Count>0?far[^1]:0; }
        Lane lane59; Vector2[] turns59; int laid59; NavMeshPath lanePath;
        // One piece of the ring at a time, so that nobody feels it.
        bool Laid()
        {
            if(lane59!=null && laid59>turns59.Length) return lane59.Long>500;
            if(lane59==null)
            {
                if(!Market56 || !TryGetComponent<Ferry48>(out var f) || f.routes is not {Length:>0}) return false;
                lane59=new(); lanePath=new(); var l=new List<Vector2>(); foreach(var r in f.routes) foreach(var p in r.points) if(l.Count==0 || (l[^1]-p).sqrMagnitude>4) l.Add(p); turns59=l.ToArray(); laid59=0;
            }
            void Add(Vector3 p,bool dry) { float from=lane59.Long; if(lane59.at.Count>0) { float d=Flat56(lane59.at[^1],p); if(d<.5f) return; from+=d; } lane59.at.Add(p); lane59.far.Add(from); lane59.dry.Add(dry); }
            int n=turns59.Length; if(laid59==n) { laid59++; return lane59.Long>500; }
            Vector3 a=Spot(turns59[laid59]), b=Spot(turns59[(laid59+1)%n]); laid59++;
            if(lane59.at.Count==0) Add(a,true);
            // Where there is no way on foot, over the water, they are not seen.
            if(NavMesh.CalculatePath(a,b,NavMesh.AllAreas,lanePath) && lanePath.status==NavMeshPathStatus.PathComplete) { float whole=0; var c=lanePath.corners; for(int i=1;i<c.Length;i++) whole+=Flat56(c[i-1],c[i]); if(whole<Flat56(a,b)*1.8f+20) { foreach(var p in c) Add(p,true); return false; } }
            Add(b,false); return false;
            Vector3 Spot(Vector2 v) { var p=land.Rest(new(v.x,0,v.y)); return NavMesh.SamplePosition(p,out var h,12,NavMesh.AllAreas)?h.position:p; }
        }
        bool LaneAt(float s,out Vector3 at,out Vector3 way)
        {
            var l=lane59; s=Mathf.Repeat(s,l.Long); int i=l.far.BinarySearch(s); if(i<0) i=~i; i=Mathf.Clamp(i,1,l.at.Count-1);
            float k=Mathf.InverseLerp(l.far[i-1],l.far[i],s); at=Vector3.Lerp(l.at[i-1],l.at[i],k); way=Flatten(l.at[i]-l.at[i-1]).normalized; if(way==Vector3.zero) way=Vector3.forward;
            return l.dry[i] && land.Height(at)>-.1f;
        }
        public int Parties59=>lane59==null || laid59<=turns59.Length?0:Mathf.Min(30,Mathf.FloorToInt(lane59.Long/Gap59));
        public static Meet59 KindOf(int party)=>turn59[party%turn59.Length];
        static bool Back59(int party)=>party%2==1;
        int RoadDay=>FolkDays;
        // At night they stand round a fire. Only the patrol rides on.
        internal bool Camps59(int party)=>KindOf(party)!=Meet59.Patrol && Hour is <5 or >=22;
        float Gone59(int party)
        {
            var kind=KindOf(party); if(kind==Meet59.Wright) return 0; double h=Seconds/3600+8, day=Math.Floor(h/24), hour=h-day*24;
            double walked=kind==Meet59.Patrol?h:day*17+Math.Clamp(hour-5,0,17);
            return (float)(walked*50*Pace59*(kind==Meet59.Patrol?2.4:1)%lane59.Long);
        }
        float Head59(int party)=>party*Gap59+(KindOf(party)==Meet59.Wright?(RoadDay%7)*30:0)+Gone59(party)*(Back59(party)?-1:1);
        // A place in the company: metres behind the first one and to the side.
        bool Step59(int party,float head,float behind,float aside,out Vector3 at,out Vector3 way)
        {
            bool ok=LaneAt(head+(Back59(party)?behind:-behind),out at,out way); if(Back59(party)) way=-way;
            at+=Vector3.Cross(Vector3.up,way)*(1.1f+aside+(KindOf(party)==Meet59.Wright?2.2f:0)); at=land.Rest(at); return ok;
        }
        public bool PartyAt(int party,out Vector3 at) { at=default; return Parties59>party && party>=0 && Step59(party,Head59(party),0,0,out at,out _); }
        // The ox that has gone astray grazes near the herd and moves on with it, place by place.
        public bool StrayAt(int party,out Vector3 at)
        {
            at=default; if(Parties59<=party || party<0 || KindOf(party)!=Meet59.Drovers) return false;
            float head=Mathf.Round(Head59(party)/60)*60; if(!LaneAt(head,out var p,out var way)) return false; int side=(party+RoadDay)%2==0?1:-1;
            foreach(int far in new[]{44,-44,30,-30}) { at=land.Rest(p+Vector3.Cross(Vector3.up,way)*far*side); if(land.Height(at)>.2f && NavMesh.SamplePosition(at,out var h,2,NavMesh.AllAreas) && land.LotAt(at)<0) { at=h.position; return true; } }
            return false;
        }
        public bool Met59(Fighter f,int party)=>f.Stable.metDay==RoadDay && (f.Stable.met>>party&1)!=0;
        public (Item item,int n,int coins) Wares59(int party)=>KindOf(party)==Meet59.Chumaks?(Item.Fish,5,27):packs59[(party/2+RoadDay)%packs59.Length];

        // A word on the way. Every company has one thing for one man a day.
        string ServeMeet(Fighter f,int n,out bool ok)
        {
            ok=false; bool stray=n>=100; int party=stray?n-100:n; Vector3 at;
            if(party<0 || party>=Parties59 || !(stray?StrayAt(party,out at):PartyAt(party,out at))) return null;
            if(Flat56(f.Place,at)>Hail59+Late+4) return "Під’їдьте ближче";
            var s=f.Stable; var kind=KindOf(party); if(Met59(f,party)) return kind switch { Meet59.Chumaks=>"Щасливої дороги! Завтра ще побачимось", Meet59.Patrol=>"На дорозі спокійно", _=>"На сьогодні все. Щасливої дороги!" };
            string word;
            switch(kind)
            {
                case Meet59.Chumaks: case Meet59.Pedlar:
                    var w=Wares59(party); if(f.Bag[Item.Coin]<w.coins) return $"Потрібно монет: {w.coins}"; if(!f.Bag.Fits(w.item,w.n)) return "Немає місця в наплічнику";
                    f.Bag.Take(Item.Coin,w.coins); f.Bag.Add(w.item,w.n); word=$"{Labels.Name(w.item)}: {w.n} за {w.coins} монет. Щасливої дороги!"; break;
                case Meet59.Patrol:
                    if(s.letter>0) { f.waylay=0; word="Роз’їзд провів вас поглядом: на цього листа засідки не буде"; } else { ErrandsOf48(f).Trust(.5f); word="Роз’їзд вітає вас. Добре ім’я трохи зросло"; } break;
                case Meet59.Wright:
                    if(!f.Bag.Take(Item.Board,1) && !f.Bag.Take(Item.Wood,2)) return "Зламалося колесо. Потрібна дошка або дві деревини"; f.Bag.Add(Item.Coin,WrightPay); ErrandsOf48(f).Trust(1); word=$"Колесо полагоджено. Вам дали {WrightPay} монет"; break;
                default:
                    if(!stray) return "Віл відбився від гурту й пасеться поруч із дорогою. Завернете його, заплатимо "+StrayPay+" монет";
                    f.Bag.Add(Item.Coin,StrayPay); ErrandsOf48(f).Trust(.5f); word=$"Віл повернувся до гурту. Гуртівник дав {StrayPay} монет"; break;
            }
            if(s.metDay!=RoadDay) { s.metDay=RoadDay; s.met=0; } s.met|=1<<party; SaveSoon(); ok=true; return word;
        }

        // ------------------------------------------------------------ what is seen
        sealed class Troop { public int party; public Transform root; public Traveller mark, stray; public readonly List<(Transform who,Puppet man,Transform[] legs,float behind,float aside,bool rides,float phase)> all=new(); public Transform fire; public float head; public bool set; }
        readonly Dictionary<int,Troop> troops59=new(); RoadKit59 roadKit; bool roadKitSought;
        internal IEnumerable<Traveller> Travellers { get { foreach(var t in troops59.Values) { if(t.mark && t.mark.gameObject.activeInHierarchy) yield return t.mark; if(t.stray && t.stray.gameObject.activeInHierarchy) yield return t.stray; } } }
        void RoadPeople()
        {
            if(!Market56 || Dedicated.Headless && !Application.isEditor && !player || !land || !Laid()) return;
            if(Dedicated.Headless && !player) return;
            var me=player.transform.position; bool away=Lands.Beyond(me);
            for(int i=0;i<Parties59;i++)
            {
                bool near=!away && PartyAt(i,out var at) && (at-me).sqrMagnitude<(troops59.ContainsKey(i)?170*170:150*150);
                if(near) { if(!troops59.TryGetValue(i,out var t)) troops59[i]=t=Gather59(i); March59(t); }
                else if(troops59.Remove(i,out var gone) && gone.root) Destroy(gone.root.gameObject);
            }
        }
        Troop Gather59(int party)
        {
            var t=new Troop{party=party,root=new GameObject("Road "+party).transform}; t.root.SetParent(transform,false); var kind=KindOf(party);
            t.mark=new GameObject("Hail "+party).AddComponent<Traveller>(); t.mark.party=party; t.mark.transform.SetParent(t.root,false);
            if(kind==Meet59.Drovers) { t.stray=new GameObject("Stray "+party).AddComponent<Traveller>(); t.stray.party=party; t.stray.stray=true; t.stray.transform.SetParent(t.root,false); }
            if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null) return t;
            if(!roadKitSought) { roadKitSought=true; roadKit=Resources.Load<GameObject>("RoadKit")?.GetComponent<RoadKit59>(); }
            void Man(float behind,float aside,bool rides,int look)
            {
                var g=Instantiate(companion,t.root); g.name="Road man"; var v=g.GetComponent<VillagerPose>().visual; v.remote48=true; v.Apply(LookOf(look%Looks,v)); g.GetComponent<CharacterController>().enabled=false; t.all.Add((g.transform,g.AddComponent<Puppet>(),null,behind,aside,rides,0));
            }
            void Thing(GameObject like,float behind,float aside) { if(!like) return; var g=new GameObject("Wagon").transform; g.SetParent(t.root,false); Instantiate(like,g).transform.localRotation=Quaternion.Euler(0,-90,0); if(kind==Meet59.Wright) { var w=g.GetChild(0); w.localRotation=Quaternion.Euler(0,-90,0)*Quaternion.Euler(9,0,4); w.localPosition=new(0,-.16f,0); } t.all.Add((g,null,null,behind,aside,false,0)); }
            void Ox(float behind,float aside,int coat,Transform into=null)
            {
                if(!roadKit || !roadKit.ox) return; var g=Instantiate(roadKit.ox,into?into:t.root).transform; var legs=Enumerable.Range(0,4).Select(i=>g.Find("Leg"+i)).ToArray();
                if(coat>0) { var b=new MaterialPropertyBlock(); b.SetColor("_BaseColor",coat==1?new Color(.46f,.25f,.16f):coat==2?new Color(.80f,.77f,.70f):new Color(.30f,.26f,.24f)); foreach(var r in g.GetComponentsInChildren<Renderer>()) for(int m=0;m<r.sharedMaterials.Length;m++) if(r.sharedMaterials[m].name=="OxCoat") r.SetPropertyBlock(b,m); }
                if(g.Find("Yoke") is {} yoke) yoke.gameObject.SetActive(!into && aside<-.5f && (kind is Meet59.Chumaks or Meet59.Pedlar));
                t.all.Add((into?into:g,null,legs,behind,aside,false,coat*.37f+behind));
            }
            if(roadKit) switch(kind)
            {
                case Meet59.Chumaks: for(int i=0;i<2;i++) { float b=i*9.5f; Ox(b,-.55f,0); Ox(b,.55f,0); Thing(roadKit.covered,b+4.7f,0); Man(b+.2f,-1.7f,false,party*3+i+5); } break;
                case Meet59.Pedlar: Ox(0,-.55f,2); Ox(0,.55f,2); Thing(roadKit.open,4.7f,0); Man(.2f,-1.7f,false,party*3+2); break;
                case Meet59.Patrol: Man(0,-.9f,true,party*5+1); Man(1.6f,1.1f,true,party*5+7); break;
                case Meet59.Wright: Thing(roadKit.open,2.6f,0); Man(.2f,-1.9f,false,party*3+9); break;
                default: for(int i=0;i<7;i++) Ox(1.5f+i/2*3f+i%2*1.2f,(i%2==0?-1.3f:1.2f)+(i%3-1)*.35f,i%4); Man(0,0,false,party*3+4); Man(13.5f,.4f,false,party*3+8); if(t.stray) Ox(0,0,1,t.stray.transform); break;
            }
            if(kind!=Meet59.Patrol && roadKit && roadKit.fire) { t.fire=Instantiate(roadKit.fire,t.root).transform; foreach(var c in t.fire.GetComponentsInChildren<Collider>()) c.enabled=false; }
            foreach(var c in t.root.GetComponentsInChildren<Collider>()) c.enabled=false;
            return t;
        }
        void March59(Troop t)
        {
            float want=Head59(t.party), dt=Time.deltaTime, sign=Back59(t.party)?-1:1; bool camps=Camps59(t.party) || KindOf(t.party)==Meet59.Wright; float pace=camps?0:KindOf(t.party)==Meet59.Patrol?Pace59*2.4f:Pace59;
            // The clock of a guest comes in steps, people do not.
            if(!t.set || Mathf.Abs(Mathf.DeltaAngle(0,(want-t.head)/lane59.Long*360))/360*lane59.Long>9) { t.head=want; t.set=true; } else { t.head+=sign*pace*dt; float off=Mathf.DeltaAngle(0,(want-t.head)/lane59.Long*360)/360*lane59.Long; t.head+=off*Mathf.Min(1,dt*.8f); }
            if(Step59(t.party,t.head,0,0,out var first,out _)) t.mark.transform.position=first;
            if(t.stray) { bool free=!Met59(Hero,t.party) && StrayAt(t.party,out _); if(t.stray.gameObject.activeSelf!=free) t.stray.gameObject.SetActive(free); }
            for(int i=0;i<t.all.Count;i++)
            {
                var m=t.all[i]; if(!m.who) continue; Vector3 at, way; float go=pace; bool seen;
                if(t.stray && m.who==t.stray.transform)
                {
                    if(!StrayAt(t.party,out var goal)) continue; at=m.who.position; var d=Flatten(goal-at); if(d.magnitude>40) { at=goal; go=0; } else if(d.magnitude>.6f) { go=1.2f; at=land.Rest(at+d.normalized*go*dt); } else go=0;
                    way=d.magnitude>.6f?d.normalized:m.who.forward; seen=true;
                }
                else { seen=Step59(t.party,t.head,m.behind,m.aside,out at,out way); if(seen!=m.who.gameObject.activeSelf) m.who.gameObject.SetActive(seen); if(!seen) continue; }
                if(m.man)
                {
                    // Round the fire, or by the broken wheel.
                    float face=Quaternion.LookRotation(way).eulerAngles.y; if(camps) face+=90;
                    if(player && Flat56(player.transform.position,at)<Hail59 && camps) face=Quaternion.LookRotation(Flatten(player.transform.position-at)+way*.001f).eulerAngles.y;
                    m.man.Show(new Look{at=at,turn=face,speed=go,motion=(byte)(go>.1f || m.rides?VillagerPose.Motion.Move:VillagerPose.Motion.Talk),item=m.rides?(byte)Item.Horse:(byte)Item.Count,mount=m.rides?(uint)(3+t.party%4):0}); continue;
                }
                var ground=Flatten(way); var side=Vector3.Cross(Vector3.up,ground); float dy=land.Height(at+ground)-land.Height(at-ground);
                m.who.SetPositionAndRotation(at,Quaternion.Slerp(m.who.rotation,Quaternion.LookRotation(new Vector3(ground.x*2,dy,ground.z*2)),m.legs==null?1:Mathf.Min(1,dt*5+(go==0?1:0))));
                if(m.legs==null) continue; m.phase+=go*dt*3.4f; t.all[i]=m;
                for(int k=0;k<4;k++) if(m.legs[k]) m.legs[k].localRotation=Quaternion.Euler(go>.1f?Mathf.Sin(m.phase+(k is 0 or 3?0:Mathf.PI)+(k>1?.5f:0))*19:0,0,0);
            }
            if(t.fire) { bool burns=camps && Camps59(t.party); if(t.fire.gameObject.activeSelf!=burns) t.fire.gameObject.SetActive(burns); if(burns && Step59(t.party,t.head,1.5f,-4.2f,out var hearth,out _)) t.fire.position=hearth; }
        }
    }
}
