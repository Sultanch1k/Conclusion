using System;
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using Conclusion.AI;

namespace Conclusion.World
{
    [Serializable]
    public sealed class Buildable
    {
        public string id, icon, name, note;
        public Item first, second=Item.Count;
        public int a, b;
        [Tooltip("Game hours of building at the pace of 1")] public float hours;
        public GameObject look;
        public float scale=1;
        [Tooltip("Turn and shift of the model inside the footprint")] public float turn;
        public Vector3 shift;
        [Tooltip("Width, height and depth")] public Vector3 size;
        [Tooltip("Where a person stands, metres in front")] public float access;
        public bool station;
        public SiteKind kind;
        [Tooltip("Places added to the pantry")] public int slots;
        [Tooltip("Animals can break it. Zero cannot be broken")] public float strength;
        public int most=4;
    }

    [Serializable]
    public sealed class BuildRules
    {
        public float reach=7, refund=.5f, snap=.7f, clearance=.55f;
        public Rect land=Rect.MinMaxRect(-24.5f,-25,24.5f,24);
        public Buildable[] list={};
    }

    // A thing put up by the player. The host decides, this only stands, rises and blocks the way.
    public sealed class Building : MonoBehaviour
    {
        public const int Hop=2; // The built-in Jump area. People step over a fence, animals do not know how.
        public Buildable Rule { get; private set; }
        public double Started { get; private set; }
        public double DoneAt { get; private set; }
        public bool Ready { get; internal set; }
        public float Strength { get; internal set; }
        public WorldSite Site { get; private set; }
        public bool Fence => Rule.strength>0;
        HamletServer host;
        Transform look;

        internal void Raise(HamletServer server,Buildable rule,double from,double until)
        {
            host=server;
            Rule=rule;
            Started=from;
            DoneAt=until;
            Strength=rule.strength;
            look=Model(rule,transform).transform;
            var box=gameObject.AddComponent<BoxCollider>();
            box.size=rule.size;
            box.center=Vector3.up*rule.size.y*.5f;
            var hole=gameObject.AddComponent<NavMeshObstacle>();
            hole.shape=NavMeshObstacleShape.Box;
            hole.center=box.center;
            hole.size=box.size;
            hole.carving=true;
            hole.carvingTimeToStationary=0;
            if(Fence)
            {
                var link=gameObject.AddComponent<NavMeshLink>();
                link.startPoint=Vector3.back*.85f;
                link.endPoint=Vector3.forward*.85f;
                link.width=rule.size.x*.7f;
                link.area=Hop;
                link.bidirectional=true;
            }
            if(rule.station)
            {
                Site=gameObject.AddComponent<WorldSite>();
                Site.kind=rule.kind;
                Site.access=new GameObject("Approach").transform;
                Site.access.SetParent(transform,false);
                Site.access.localPosition=Vector3.back*rule.access;
            }
            if(until>server.Seconds)
                Work=Construction.Begin(this,look.gameObject,server.player.TryGetComponent<VillagerSound>(out var sound)?sound.kit:null);
        }

        internal static GameObject Model(Buildable rule,Transform parent)
        {
            var g=Instantiate(rule.look,parent);
            g.transform.localPosition=rule.shift;
            g.transform.localRotation=Quaternion.Euler(0,rule.turn,0);
            g.transform.localScale=Vector3.one*rule.scale;
            foreach(var c in g.GetComponentsInChildren<Collider>()) c.enabled=false;
            return g;
        }

        public float Progress => DoneAt<=Started?1:Mathf.Clamp01((float)((host.Seconds-Started)/(DoneAt-Started)));
        // The picture of the work, gone when the building is ready.
        public Construction Work { get; private set; }

        // The nearest point of the footprint on the ground.
        public Vector3 Closest(Vector3 p)
        {
            var l=transform.InverseTransformPoint(p);
            l=new Vector3(Mathf.Clamp(l.x,-Rule.size.x/2,Rule.size.x/2),0,Mathf.Clamp(l.z,-Rule.size.z/2,Rule.size.z/2));
            return transform.TransformPoint(l);
        }
        // True when a straight walk from one point to the other goes through.
        public bool Crosses(Vector3 from,Vector3 to)
        {
            Vector3 p=transform.InverseTransformPoint(from), q=transform.InverseTransformPoint(to);
            if(p.z>0==q.z>0) return false;
            float x=Mathf.Lerp(p.x,q.x,p.z/(p.z-q.z));
            return Mathf.Abs(x)<=Rule.size.x/2+.15f;
        }
        public Vector3 End(int side)=>transform.TransformPoint(new Vector3(Rule.size.x/2*side,0,0));
    }

    public sealed partial class HamletServer
    {
        readonly List<Building> buildings=new();
        public IReadOnlyList<Building> Buildings=>buildings;
        public int BuildRevision { get; private set; }
        int built;
        static readonly Collider[] hits=new Collider[32];

        public bool CanPay(Buildable b)=>Store[b.first]>=b.a && (b.second==Item.Count || Store[b.second]>=b.b);
        public int CountOf(Buildable b)=>buildings.FindAll(x=>x.Rule.id==b.id).Count;

        // A fence section catches the free end of its neighbour.
        public Vector3 Snap(Buildable b,Vector3 at,float turn)
        {
            if(b.strength<=0) return at;
            var half=Quaternion.Euler(0,turn,0)*Vector3.right*b.size.x/2;
            float best=farm.build.snap;
            var result=at;
            foreach(var f in buildings)
            {
                if(!f.Fence) continue;
                for(int mine=-1;mine<=1;mine+=2)
                    for(int other=-1;other<=1;other+=2)
                    {
                        var shift=f.End(other)-(at+half*mine);
                        shift.y=0;
                        if(shift.magnitude>=best) continue;
                        best=shift.magnitude;
                        result=at+shift;
                    }
            }
            return result;
        }

        // Null when the place is good, otherwise the reason in plain words.
        public string CheckPlace(Buildable b,Vector3 at,float turn)
        {
            if(float.IsNaN(at.sqrMagnitude+turn) || float.IsInfinity(at.sqrMagnitude+turn)) return "Тут не вийде";
            if(CountOf(b)>=b.most) return "Більше таких споруд не потрібно";
            if(!CanPay(b)) return "У коморі бракує матеріалів";
            if(Vector3.Distance(at,player.transform.position)>farm.build.reach+.5f) return "Задалеко від вас";
            if(!farm.build.land.Contains(new Vector2(at.x,at.z))) return "Тут не рівно";
            var rotation=Quaternion.Euler(0,turn,0);
            var half=b.size*.5f;
            int n=Physics.OverlapBoxNonAlloc(at+Vector3.up*(half.y+.15f),new Vector3(half.x-.04f,half.y,half.z-.02f),hits,rotation,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<n;i++)
            {
                if(hits[i].transform==player.transform) return "Відійдіть трохи далі";
                // Neighbouring sections may touch at the corner.
                if(b.strength>0 && hits[i].TryGetComponent<Building>(out var next) && next.Fence && Touch(next)) continue;
                return "Місце зайняте";
            }
            bool Touch(Building f)
            {
                var arm=rotation*Vector3.right*half.x;
                for(int s=-1;s<=1;s+=2) for(int e=-1;e<=1;e+=2) if((at+arm*s-f.End(e)).sqrMagnitude<.04f) return (f.transform.position-at).sqrMagnitude>.6f;
                return false;
            }
            foreach(var r in family)
            {
                var l=Quaternion.Inverse(rotation)*(r.transform.position-at);
                if(Mathf.Abs(l.x)<half.x+.4f && Mathf.Abs(l.z)<half.z+.4f) return "Тут стоїть "+r.id;
            }
            foreach(var (who,name,_) in Company)
            {
                if(!who) continue;
                var l=Quaternion.Inverse(rotation)*(who.position-at);
                if(Mathf.Abs(l.x)<half.x+.4f && Mathf.Abs(l.z)<half.z+.4f) return "Тут стоїть "+name;
            }
            bool Covers(Vector3 door)
            {
                var l=Quaternion.Inverse(rotation)*(door-at);
                return Mathf.Abs(l.x)<half.x+farm.build.clearance && Mathf.Abs(l.z)<half.z+farm.build.clearance;
            }
            foreach(var x in buildings) if(!x.Ready && x.Site && Covers(x.Site.access.position)) return "Затулить підхід";
            foreach(var s in sites)
            {
                if(Covers(s.access.position)) return "Затулить підхід";
                if(s.Plot==null) continue;
                foreach(var piece in s.GetComponentsInChildren<Renderer>(true))
                {
                    var area=piece.bounds;
                    area.Expand(new Vector3(half.x+half.z,20,half.x+half.z)*.7f);
                    if(area.Contains(at)) return "Тут поле";
                }
            }
            if(!NavMesh.SamplePosition(at,out var ground,.5f,NavMesh.AllAreas) || Mathf.Abs(ground.position.y)>.35f) return "Тут не рівно";
            if(b.station)
            {
                var door=at+rotation*Vector3.back*b.access;
                if(!NavMesh.SamplePosition(door,out _,.35f,NavMesh.AllAreas)) return "Немає підходу спереду";
            }
            return null;
        }

        public string Build(string sender,string id,Vector3 at,float turn)
        {
            if(!IsServer || sender!=Owner || Helpless) return "Зараз не вийде";
            var rule=Array.Find(farm.build.list,x=>x.id==id);
            if(rule==null || !rule.look) return "Зараз не вийде";
            at.y=0;
            var no=CheckPlace(rule,at,turn);
            if(no!=null) return no;
            Store.Take(rule.first,rule.a);
            if(rule.second!=Item.Count) Store.Take(rule.second,rule.b);
            Put(rule,rule.id+"-"+(++built),at,turn,Seconds,Seconds+rule.hours*3600/CraftPace);
            Practice(null,Skill.Crafting,rule.hours*farm.xpPerHour);
            SaveSoon();
            return null;
        }

        Building Put(Buildable rule,string name,Vector3 at,float turn,double from,double until)
        {
            var g=new GameObject(name);
            g.transform.SetParent(transform,false);
            g.transform.SetPositionAndRotation(at,Quaternion.Euler(0,turn,0));
            var b=g.AddComponent<Building>();
            b.Raise(this,rule,from,until);
            buildings.Add(b);
            BuildRevision++;
            return b;
        }

        void BuildTick()
        {
            foreach(var b in buildings)
            {
                if(b.Ready || Seconds<b.DoneAt) continue;
                Open(b);
                if(!b.Fence) Report("Збудовано  •  "+b.Rule.name);
                foreach(var r in family) r.Brain.Orders.ConditionsChanged();
                SaveSoon();
            }
        }

        // From now on the building does its work.
        void Open(Building b)
        {
            b.Ready=true;
            BuildRevision++;
            Store.Grow(b.Rule.slots);
            if(!b.Site) return;
            if(b.Site.kind==SiteKind.Pantry) b.Site.FoodStore=Store;
            Array.Resize(ref sites,sites.Length+1);
            sites[^1]=b.Site;
        }

        public string Demolish(string sender,Building b)
        {
            if(!IsServer || sender!=Owner || !b || !buildings.Contains(b)) return "Зараз не вийде";
            if(Vector3.Distance(b.Closest(player.transform.position),player.transform.position)>farm.build.reach) return "Підійдіть ближче";
            if(b.Site && (b.Site.Occupant!=null || b.Site.Shop!=null && b.Site.Shop.Busy)) return "Споруда зайнята";
            if(b.Ready && Store.Used>Store.Capacity-b.Rule.slots) return "Спершу звільніть комору";
            int Back(int n)=>Mathf.FloorToInt(n*farm.build.refund);
            var after=Store.Copy();
            if(b.Ready) after.Grow(-b.Rule.slots);
            if(!after.Add(b.Rule.first,Back(b.Rule.a)) || b.Rule.second!=Item.Count && !after.Add(b.Rule.second,Back(b.Rule.b))) return "Комора повна";
            Remove(b);
            Store.Commit(after);
            SaveSoon();
            return null;
        }

        void Remove(Building b)
        {
            buildings.Remove(b);
            BuildRevision++;
            if(b.Ready) Store.Grow(-b.Rule.slots);
            if(b.Site) sites=Array.FindAll(sites,s=>s!=b.Site);
            b.gameObject.SetActive(false);
            Destroy(b.gameObject);
        }

        // ------------------------------------------------------------ fences and animals
        internal Building Barrier(Vector3 from,Vector3 to)
        {
            Building best=null;
            float near=float.PositiveInfinity;
            foreach(var b in buildings)
            {
                if(!b.Fence || !b.Crosses(from,to)) continue;
                float d=(b.Closest(from)-from).sqrMagnitude;
                if(d>=near) continue;
                near=d;
                best=b;
            }
            return best;
        }
        internal void Batter(Building b,float damage)
        {
            b.Strength-=damage;
            if(b.Strength>0) return;
            Remove(b);
            Report("Звір проламав паркан");
            SaveSoon();
        }

        // ------------------------------------------------------------ workshops
        // Every bench and oven has its own queue. The one beside the hero comes first, then any busy one.
        public Workshop Shop
        {
            get
            {
                Workshop busy=null, any=null;
                foreach(var s in sites)
                {
                    if(s.Shop==null) continue;
                    if(Vector3.Distance(s.access.position,player.transform.position)<interactionRange) return s.Shop;
                    any??=s.Shop;
                    if(s.Shop.Busy && (busy==null || s.Shop.Finish<busy.Finish)) busy=s.Shop;
                }
                return busy ?? any;
            }
        }
        void ShopTick()
        {
            foreach(var s in sites)
            {
                if(s.Shop==null || !s.Shop.Tick(Store,Seconds)) continue;
                SaveSoon();
                Report("Готово • "+Labels.Name(s.Shop.Current.product)+" ×"+s.Shop.Current.count);
            }
        }

        void CaptureBuildings(SaveData d)
        {
            d.built=built;
            d.buildings=buildings.ConvertAll(b=>new BuildData{id=b.name,kind=b.Rule.id,at=b.transform.position,turn=b.transform.eulerAngles.y,
                started=b.Started,done=b.DoneAt,ready=b.Ready,strength=b.Strength}).ToArray();
            var busy=Array.FindAll(sites,s=>s.Shop!=null && s.Shop.Busy);
            d.crafts=Array.ConvertAll(busy,s=>new CraftData{place=s.name,product=s.Shop.Current.product.ToString(),started=s.Shop.Started,finish=s.Shop.Finish});
        }
        // Before the pantry is filled, because the stores make it larger.
        void RestoreBuildings(SaveData d)
        {
            built=d.built;
            foreach(var x in d.buildings)
            {
                var rule=Array.Find(farm.build.list,r=>r.id==x.kind);
                if(rule==null || !rule.look) continue;
                var b=Put(rule,x.id,x.at,x.turn,x.started,x.done);
                if(b.Fence) b.Strength=Mathf.Clamp(x.strength,1,rule.strength);
                if(x.ready) Open(b);
            }
            Physics.SyncTransforms();
        }
        void RestoreCrafts(SaveData d)
        {
            var list=d.crafts.Length>0?d.crafts:new[]{d.craft};
            foreach(var c in list)
            {
                int at=Array.FindIndex(farm.recipes,r=>r.product.ToString()==c.product);
                if(at<0) continue;
                var kind=farm.recipes[at].product==Item.Food?SiteKind.Oven:SiteKind.Bench;
                var s=Array.Find(sites,x=>x.Shop!=null && x.name==c.place) ?? Array.Find(sites,x=>x.kind==kind);
                if(s) s.Shop.Restore(farm.recipes[at],c.started,c.finish);
            }
        }
    }
}
