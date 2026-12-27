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
        [Tooltip("Only for homesteads of the players, not in the old yard")] public bool lotOnly;
        [Tooltip("Comes with the land: not in the list and not taken down")] public bool gift;
    }

    [Serializable]
    public sealed class BuildRules
    {
        public float reach=7, refund=.5f, snap=.7f, clearance=.55f;
        public Rect land=Rect.MinMaxRect(-24.5f,-25,24.5f,24);
        public Buildable[] list={};
        public EstateRules estate=new();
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
        // A field lies on the ground: people walk over it.
        public bool Field => Rule.station && Rule.kind==SiteKind.Field;
        // Whose land it stands on. -1 is the old yard.
        public int Lot { get; private set; }=-1;
        HamletServer host;
        Transform look;

        internal void Raise(HamletServer server,Buildable rule,double from,double until,int lot)
        {
            host=server;
            Rule=rule;
            Lot=lot;
            Started=from;
            DoneAt=until;
            Strength=rule.strength;
            look=Model(rule,transform).transform;
            var box=gameObject.AddComponent<BoxCollider>();
            box.size=rule.size;
            box.center=Vector3.up*rule.size.y*.5f;
            box.isTrigger=Field;
            if(!Field)
            {
                var hole=gameObject.AddComponent<NavMeshObstacle>();
                hole.shape=NavMeshObstacleShape.Box;
                hole.center=box.center;
                hole.size=box.size;
                hole.carving=true;
                hole.carvingTimeToStationary=0;
            }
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
                Site.Lot=lot;
                Site.access=new GameObject("Approach").transform;
                Site.access.SetParent(transform,false);
                Site.access.localPosition=Vector3.back*rule.access;
                if(Field) Site.Ground=box;
            }
            // Nobody puts a scaffold over a field.
            if(until>server.Seconds && !Field)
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
        // True when two footprints lie over each other.
        internal static bool Over(Vector3 at,Quaternion turn,Vector3 size,Building b)
        {
            for(int x=-1;x<=1;x++) for(int z=-1;z<=1;z++)
            {
                var p=at+turn*new Vector3(size.x*.48f*x,0,size.z*.48f*z);
                if((b.Closest(p)-p).sqrMagnitude<.01f) return true;
                var q=Quaternion.Inverse(turn)*(b.transform.TransformPoint(new Vector3(b.Rule.size.x*.48f*x,0,b.Rule.size.z*.48f*z))-at);
                if(Mathf.Abs(q.x)<size.x/2 && Mathf.Abs(q.z)<size.z/2) return true;
            }
            return false;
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

        public bool CanPay(Buildable b)=>CanPay(b,Store);
        static bool CanPay(Buildable b,Stock store)=>store!=null && store[b.first]>=b.a && (b.second==Item.Count || store[b.second]>=b.b);
        public int CountOf(Buildable b)=>CountOf(b,Here.lot);
        public int CountOf(string id)=>buildings.FindAll(x=>x.Rule.id==id && Ours(x.Lot)).Count;
        int CountOf(Buildable b,int lot)=>buildings.FindAll(x=>x.Lot==lot && x.Rule.id==b.id).Count;
        // What this player may put up on his land.
        public bool Offers(Buildable b)=>!b.gift && (!b.lotOnly || Visiting);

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
        public string CheckPlace(Buildable b,Vector3 at,float turn)=>CheckPlace(Here,b,at,turn);
        string CheckPlace(in Party who,Buildable b,Vector3 at,float turn)
        {
            if(who.lot==Nowhere) return "Спершу оселіться на вільній ділянці";
            if(b.gift || b.lotOnly && who.lot<0) return "Зараз не вийде";
            bool field=b.station && b.kind==SiteKind.Field;
            var body=who.body;
            if(float.IsNaN(at.sqrMagnitude+turn) || float.IsInfinity(at.sqrMagnitude+turn)) return "Тут не вийде";
            if(CountOf(b,who.lot)>=b.most) return "Більше таких споруд не потрібно";
            if(!CanPay(b,who.store)) return who.lot<0?"У коморі бракує матеріалів":"У скрині бракує матеріалів";
            if(Vector3.Distance(at,body.position)>farm.build.reach+.5f) return "Задалеко від вас";
            var rotation=Quaternion.Euler(0,turn,0);
            var half=b.size*.5f;
            if(who.lot<0) { if(!farm.build.land.Contains(new Vector2(at.x,at.z))) return "Тут не рівно"; }
            else for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2)
                if(!land.lots[who.lot].Holds(at+rotation*new Vector3(half.x*x,0,half.z*z),.2f)) return "Це вже не ваша земля";
            int n=Physics.OverlapBoxNonAlloc(at+Vector3.up*(half.y+.15f),new Vector3(half.x-.04f,half.y,half.z-.02f),hits,rotation,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<n;i++)
            {
                if(field && hits[i] is CharacterController) continue;
                if(hits[i].transform==body) return "Відійдіть трохи далі";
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
            foreach(var x in buildings) if((field || x.Field) && Building.Over(at,rotation,b.size,x)) return x.Field?"Тут поле":"Місце зайняте";
            if(!field) foreach(var r in family)
            {
                if(!r.gameObject.activeSelf) continue;
                var l=Quaternion.Inverse(rotation)*(r.transform.position-at);
                if(Mathf.Abs(l.x)<half.x+.4f && Mathf.Abs(l.z)<half.z+.4f) return "Тут стоїть "+r.Name;
            }
            if(!field) foreach(var (other,name,_) in Company)
            {
                if(!other || other==body) continue;
                var l=Quaternion.Inverse(rotation)*(other.position-at);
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
                if(s.Plot==null || s.Lot>=0) continue;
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
            if(!Active || sender!=Owner || Helpless) return "Зараз не вийде";
            if(Visiting)
            {
                var plan=Array.Find(farm.build.list,x=>x.id==id);
                if(plan==null || !Link.Current) return "Зараз не вийде";
                at.y=0;
                if(CheckPlace(plan,at,turn) is {} why) return why;
                Link.Current.AskBuild(id,at,turn);
                return null;
            }
            var no=Erect(Here,id,at,turn,CraftPace,out var rule);
            if(no==null) Practice(null,Skill.Crafting,rule.hours*farm.xpPerHour);
            return no;
        }
        string Erect(in Party who,string id,Vector3 at,float turn,double pace,out Buildable rule)
        {
            rule=Array.Find(farm.build.list,x=>x.id==id);
            if(rule==null || !rule.look) return "Зараз не вийде";
            at.y=0;
            var no=CheckPlace(who,rule,at,turn);
            if(no!=null) return no;
            who.store.Take(rule.first,rule.a);
            if(rule.second!=Item.Count) who.store.Take(rule.second,rule.b);
            Put(rule,rule.id+"-"+(++built),at,turn,Seconds,Seconds+rule.hours*3600/pace,who.lot);
            SaveSoon();
            return null;
        }

        Building Put(Buildable rule,string name,Vector3 at,float turn,double from,double until,int lot)
        {
            var g=new GameObject(name);
            g.transform.SetParent(transform,false);
            g.transform.SetPositionAndRotation(at,Quaternion.Euler(0,turn,0));
            var b=g.AddComponent<Building>();
            b.Raise(this,rule,from,until,lot);
            buildings.Add(b);
            BuildRevision++;
            return b;
        }

        void BuildTick()
        {
            foreach(var b in buildings.ToArray())
            {
                if(b.Ready || Seconds<b.DoneAt) continue;
                Open(b);
                if(!b.Fence) Herald(b.Lot,"Збудовано  •  "+b.Rule.name);
                foreach(var r in family) if(r.Lot==b.Lot) r.Brain.Orders.ConditionsChanged();
                SaveSoon();
            }
        }

        // From now on the building does its work.
        void Open(Building b)
        {
            b.Ready=true;
            BuildRevision++;
            // A guest is told how large his store is.
            if(!Visiting) StoreOf(b.Lot)?.Grow(b.Rule.slots);
            if(!b.Site) return;
            if(b.Site.kind==SiteKind.Pantry) b.Site.FoodStore=StoreOf(b.Lot);
            if(b.Field) Plough(b);
            Array.Resize(ref sites,sites.Length+1);
            sites[^1]=b.Site;
        }

        public string Demolish(string sender,Building b)
        {
            if(!Active || sender!=Owner) return "Зараз не вийде";
            if(!Visiting) return TakeDown(Here,b);
            if(!b || !Link.Current) return "Зараз не вийде";
            Link.Current.AskDemolish(b.name);
            return null;
        }
        string TakeDown(in Party who,Building b)
        {
            if(!b || b.Lot!=who.lot || !buildings.Contains(b)) return "Зараз не вийде";
            if(b.Rule.gift) return "Скриня лишається на своєму місці";
            var from=who.body.position;
            var store=who.store;
            if(Vector3.Distance(b.Closest(from),from)>farm.build.reach) return "Підійдіть ближче";
            if(b.Site && (b.Site.Occupant!=null || b.Site.Shop!=null && b.Site.Shop.Busy)) return "Споруда зайнята";
            if(b.Field && b.Site.Plot!=null && b.Site.Plot.Stage!=Phase.Empty) return "Спершу зберіть урожай";
            if(b.Ready && store.Used>store.Capacity-b.Rule.slots) return who.lot<0?"Спершу звільніть комору":"Спершу звільніть скриню";
            int Back(int n)=>Mathf.FloorToInt(n*farm.build.refund);
            var after=store.Copy();
            if(b.Ready) after.Grow(-b.Rule.slots);
            if(!after.Add(b.Rule.first,Back(b.Rule.a)) || b.Rule.second!=Item.Count && !after.Add(b.Rule.second,Back(b.Rule.b))) return who.lot<0?"Комора повна":"Скриня повна";
            Remove(b);
            store.Commit(after);
            SaveSoon();
            return null;
        }

        void Remove(Building b)
        {
            buildings.Remove(b);
            BuildRevision++;
            if(b.Ready && !Visiting) StoreOf(b.Lot)?.Grow(-b.Rule.slots);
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
            Herald(b.Lot,"Звір проламав паркан");
            SaveSoon();
        }

        // ------------------------------------------------------------ workshops
        // Every bench and oven has its own queue. The one beside the hero comes first, then any busy one.
        // A player without a workshop of his own has an idle one that does not exist.
        static readonly Workshop noShop=new();
        public Workshop Shop
        {
            get
            {
                Workshop busy=null, any=null;
                foreach(var s in sites)
                {
                    if(s.Shop==null || !Ours(s.Lot)) continue;
                    if(Vector3.Distance(s.access.position,player.transform.position)<interactionRange) return s.Shop;
                    any??=s.Shop;
                    if(s.Shop.Busy && (busy==null || s.Shop.Finish<busy.Finish)) busy=s.Shop;
                }
                return busy ?? any ?? noShop;
            }
        }
        void ShopTick()
        {
            foreach(var s in sites)
            {
                if(s.Shop==null || !s.Shop.Busy || !(StoreOf(s.Lot) is {} store) || !s.Shop.Tick(store,Seconds)) continue;
                SaveSoon();
                Herald(s.Lot,"Готово • "+Labels.Name(s.Shop.Current.product)+" ×"+s.Shop.Current.count);
            }
        }

        void CaptureBuildings(SaveData d)
        {
            d.built=built;
            d.buildings=buildings.ConvertAll(b=>new BuildData{id=b.name,kind=b.Rule.id,at=b.transform.position,turn=b.transform.eulerAngles.y,
                started=b.Started,done=b.DoneAt,ready=b.Ready,strength=b.Strength,estate=b.Lot+1}).ToArray();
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
                if(rule==null || !rule.look || x.estate>0 && EstateAt(x.estate-1)==null) continue;
                var b=Put(rule,x.id,x.at,x.turn,x.started,x.done,x.estate-1);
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
                var kind=StationOf(farm.recipes[at]);
                var s=Array.Find(sites,x=>x.Shop!=null && x.name==c.place) ?? Array.Find(sites,x=>x.kind==kind && x.Lot<0);
                if(s) s.Shop.Restore(farm.recipes[at],c.started,c.finish);
            }
        }
    }
}
