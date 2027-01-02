using UnityEngine;
using Conclusion.AI;

namespace Conclusion.World
{
    public enum SiteKind { Pantry, Bed, Berries, Timber, Field, Bench, Stone, Ore, Coal, Snare, Oven, Sulfur, Saltpeter, Merchant, Hunt, Office, Seat, Learn, Forge, Kiln, Trestle, Clay, Oak, Vein, Shop, Tavern, School, Hive, Brew, Hands, Supply }
    public sealed class WorldSite : MonoBehaviour, INeedStation
    {
        public SiteKind kind;
        public Transform access;
        [UnityEngine.Serialization.FormerlySerializedAs("units")]
        [SerializeField] int remaining;
        [Tooltip("What a deep vein gives")] [SerializeField] Item vein=Item.Ore;
        public Stock FoodStore { get; internal set; }
        public Plot Plot { get; internal set; }
        // The lot of the player who owns it. -1 belongs to the old yard or to nobody.
        public int Lot { get=>lot; internal set=>lot=value; }
        [SerializeField] int lot=-1;
        Workshop shop;
        public Workshop Shop => Makes(kind)?shop??=new Workshop():null;
        public static bool Makes(SiteKind k) => k is SiteKind.Bench or SiteKind.Oven or SiteKind.Forge or SiteKind.Kiln or SiteKind.Trestle or SiteKind.Brew;
        // The counter, the tables and the benches of a shop, a tavern or a school.
        public Premises Premises { get; internal set; }
        // The soil of a field somebody has laid out. It is worked from any place on it, not only from the one where relatives stand.
        internal Collider Ground;
        // A workshop the house has taken in: whoever is under its roof can work there.
        internal Building Home;
        public bool Inner=>Home;
        // A tree, a boulder or a bush of the forest: its number there and half of its width. People work from any side of it.
        public int Wild { get; private set; }=-1;
        float girth;
        System.Action<WorldSite> spent;
        internal float Asked;
        internal bool Whole => remaining>=original;
        internal void Belong(int number,SiteKind what,int full,float half,System.Action<WorldSite> onSpent)
        {
            Wild=number; kind=what; remaining=original=full; girth=half; spent=onSpent;
            access=new GameObject("Approach").transform;
            access.SetParent(transform,false);
        }
        // Nobody touched it for so long that it is whole again.
        internal bool Due(double now,double delay)
        {
            if(Whole || Occupant!=null) return false;
            if(restoreAt==0) restoreAt=now+delay;
            return now>=restoreAt;
        }
        internal bool Mend(double now,double delay)
        {
            if(!Due(now,delay)) return false;
            remaining=original;
            restoreAt=0;
            return true;
        }
        internal double Rest(double until)=>restoreAt=until;
        // The nearest place to work here and how far it is. One step more on the soil, so that a chest at its edge stays within reach.
        public float Away(Vector3 from,out Vector3 spot)
        {
            spot=access.position;
            float far=Vector3.Distance(from,spot);
            if(Inner)
            {
                if(!Home.House || !Home.House.Inside(from,.3f)) return Mathf.Max(far,100);
                spot=from;
                return .5f;
            }
            if(Wild>=0)
            {
                var side=Vector3.Scale(from-transform.position,new Vector3(1,0,1)).normalized;
                spot=transform.position+side*(girth+.1f);
                return Vector3.Distance(from,spot);
            }
            if(!Ground) return far;
            var near=Ground.ClosestPoint(from);
            float soil=1+Vector3.Distance(from,near);
            if(soil>=far) return far;
            spot=near;
            return soil;
        }
        public Transform crop;
        public Material green, ripe;
        Phase shown;
        public int units
        {
            get => FoodStore==null ? remaining : FoodStore[Item.Food];
            set => remaining=value;
        }
        internal static Item Gives64(SiteKind k)=>k switch { SiteKind.Berries=>Item.Food, SiteKind.Timber=>Item.Wood, SiteKind.Stone=>Item.Stone, SiteKind.Ore=>Item.Ore, SiteKind.Coal=>Item.Coal, SiteKind.Snare=>Item.Hide, SiteKind.Sulfur=>Item.Sulfur, SiteKind.Saltpeter=>Item.Saltpeter, SiteKind.Clay=>Item.Clay, SiteKind.Oak=>Item.Oak, SiteKind.Hive=>Item.Comb, _=>Item.Count };
        public Item Product => kind switch
        {
            SiteKind.Berries=>Item.Food, SiteKind.Timber=>Item.Wood, SiteKind.Stone=>Item.Stone,
            SiteKind.Ore=>Item.Ore, SiteKind.Coal=>Item.Coal, SiteKind.Snare=>Item.Hide,
            SiteKind.Sulfur=>Item.Sulfur, SiteKind.Saltpeter=>Item.Saltpeter,
            SiteKind.Clay=>Item.Clay, SiteKind.Oak=>Item.Oak, SiteKind.Vein=>vein, SiteKind.Hive=>Item.Comb,
            _=>Item.Count
        };
        internal void Refresh(double now,FarmConfig config)
        {
            if(Plot==null) return;
            Plot.Tick(now);
            if(!crop) return;
            if(Plot.Stage!=shown || Plot.Crop!=grown)
            {
                shown=Plot.Stage; grown=Plot.Crop;
                crop.gameObject.SetActive(shown is Phase.Growing or Phase.Ready or Phase.Harvesting);
                Dress(config);
            }
            if(crop.gameObject.activeSelf)
                crop.localScale=new Vector3(1,Mathf.Clamp(1-(float)((Plot.RipeAt-now)/Plot.Grows),.12f,1),1);
        }
        Mesh corn;
        Item grown=Item.Count;
        void Dress(FarmConfig config)
        {
            var r=crop.GetComponent<Renderer>();
            var f=crop.GetComponent<MeshFilter>();
            if(!f) { r.sharedMaterial=shown==Phase.Growing?green:ripe; return; }
            if(!corn) corn=f.sharedMesh;
            var c=config.garden.Of(Plot.Crop);
            if(c.item==Item.Grain) { f.sharedMesh=corn; r.sharedMaterials=new[]{shown==Phase.Growing?green:ripe}; return; }
            f.sharedMesh=CropLook.Of(c,shown!=Phase.Growing,corn.bounds);
            r.sharedMaterials=new[]{CropLook.Dye(green,c.leaf),CropLook.Dye(green,c.fruit)};
        }

        internal bool Extract(string who,Stock destination)=>Extract(who,destination,Product);
        internal bool Extract(string who,Stock destination,Item gives)
        {
            if(!Holds(who,Act.Work) || !destination.Add(gives,1)) return false;
            remaining--;
            if(remaining==0) Show(false);
            if(remaining==0) spent?.Invoke(this);
            return true;
        }
        int original;
        double restoreAt;
        internal bool Renew(double now,double delay)
        {
            if(Product==Item.Count) return false;
            if(remaining>0) { original=Mathf.Max(original,remaining); return false; }
            if(original==0 || Occupant!=null) return false;
            if(restoreAt==0) restoreAt=now+delay;
            if(now<restoreAt) return false;
            remaining=original;
            restoreAt=0;
            Show(true);
            return true;
        }
        // A tree that has just been cut goes down before it is gone. The rest simply comes and goes.
        void Show(bool on)
        {
            foreach(Transform child in transform)
            {
                if(child.name is not ("Berries" or "Fir")) continue;
                if(!on && Time.timeSinceLevelLoad>1.5f && child.name=="Fir" && child.gameObject.activeSelf && SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null)
                    Falling.Begin(child,transform.position-access.position,VillagerSound.Kit?VillagerSound.Kit.fall:null);
                child.gameObject.SetActive(on);
            }
        }

        internal SiteData Capture()=>new(){id=name,units=remaining,full=Mathf.Max(original,remaining),restoreAt=restoreAt};
        internal void Restore(SiteData d)
        {
            remaining=d.units;
            original=d.full;
            restoreAt=d.restoreAt;
            Show(remaining>0);
        }

        public Transform AccessPoint => access;
        public string Occupant { get; private set; }
        bool Supports(Act a) => a switch
        {
            Act.Sleep => kind == SiteKind.Bed,
            Act.Idle => kind == SiteKind.Seat,
            Act.Eat => kind == SiteKind.Pantry && (FoodStore==null ? units > 0 : HamletServer.Portion(FoodStore)!=Item.Count),
            Act.Work => kind==SiteKind.Field || HamletServer.Keeps(kind) || Product!=Item.Count && units>0,
            _ => false
        };
        public bool CanReserve(string id, Act action, out string reason)
        {
            reason = Occupant != null ? "Зайнято" : "Ресурс недоступний";
            return isActiveAndEnabled && access && Occupant == null && !string.IsNullOrEmpty(id) && Supports(action);
        }
        public bool TryReserve(string id, Act action, out string reason)
        {
            if (!CanReserve(id, action, out reason)) return false;
            Occupant = id;
            return true;
        }
        public bool Holds(string id, Act action) => isActiveAndEnabled && Occupant != null &&
            Occupant == id && Supports(action);
        public bool TryTakePortion(string id)
        {
            if (!Holds(id, Act.Eat)) return false;
            if(FoodStore!=null) { var dish=HamletServer.Portion(FoodStore); return dish!=Item.Count && FoodStore.Take(dish,1); }
            units--;
            return true;
        }
        public void Release(string id, Act action)
        {
            if (Occupant == id) Occupant = null;
        }
    }
}
