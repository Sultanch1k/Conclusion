using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    // A house one can walk into. While the hero is inside, the roof is gone and the walls before the camera sink to the knee.
    // The door looks to the back of the object, where people come from, as with every other building.
    public sealed partial class House : MonoBehaviour
    {
        [Tooltip("Stands in the scene from the start, nobody has built it")] public bool standing;
        [Tooltip("-1 is the old yard, Foreign belongs to the settlement")] public int whose=-1;
        // Neither a lot nor the old yard, and not the number of a player without land.
        public const int Foreign=-3;
        [Tooltip("Roof and posts of the porch: gone while the hero is inside")] public GameObject[] cover;
        [Tooltip("What lies above keeps its shadow, so it stays dark inside")] public bool dark;
        [Tooltip("Lanterns that burn while the hero is inside")] public Transform[] lamps={};
        [Tooltip("Front, back, left, right, and what is left of each one when it sinks")] public Transform[] walls, stubs;
        [Tooltip("The leaf, turned about its hinge")] public Transform door;
        [Tooltip("Half of the room")] public Vector2 inner=new(3.86f,2.56f);
        public float thick=.2f, high=2.84f, opening=.64f, lintel=2.12f;
        [Tooltip("Half of the roof and its middle")] public Vector2 eaves=new(4.7f,3.9f);
        public float eavesAt=-.35f, top=4.6f, sunk=2.42f;
        const float Lane=1.1f;

        static readonly List<House> all=new();
        public static IReadOnlyList<House> All=>all;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() { all.Clear(); Within=null; }
        // The one under whose roof the point is, or null.
        public static House Around(Vector3 point,float spare=0) { foreach(var h in all) if(h && h.Inside(point,spare)) return h; return null; }
        // Whose land it stands on. -1 is the old yard.
        public int Lot { get; private set; }=-1;
        // Whose work is done here. Shown to whoever comes in.
        public string Called { get; internal set; }
        bool built;
        readonly float[] down=new float[4];
        float ajar;
        static readonly Vector3[] outward={Vector3.back,Vector3.forward,Vector3.left,Vector3.right};

        void Awake() { if(standing) Stand(whose); }
        void OnDestroy() { all.Remove(this); Close(); }
        void OnDisable()=>all.Remove(this);

        // From now on it has real walls, a doorway and a floor to walk on.
        internal void Stand(int lot)
        {
            if(built) return;
            built=true;
            Lot=lot;
            all.Add(this);
            float x=inner.x, z=inner.y, t=thick, side=(x+t-opening)/2;
            Wall("Front left",new(-opening-side,high/2,-z-t/2),new(side*2,high,t),new(-opening-side-.1f,high/2,-z-t/2),new(side*2-.2f,high,.1f));
            Wall("Front right",new(opening+side,high/2,-z-t/2),new(side*2,high,t),new(opening+side+.1f,high/2,-z-t/2),new(side*2-.2f,high,.1f));
            Wall("Back",new(0,high/2,z+t/2),new((x+t)*2,high,t),new(0,high/2,z+t/2),new((x+t)*2,high,.1f));
            for(int s=-1;s<=1;s+=2) Wall(s<0?"Left":"Right",new((x+t/2)*s,high/2,0),new(t,high,z*2),new((x+t/2)*s,high/2,0),new(.1f,high,z*2));
            Wall("Lintel",new(0,(lintel+high)/2,-z-t/2),new(opening*2,high-lintel,t));
            if(TwoStoreys && lot!=Foreign) BuildLoft();
            if(lot!=Foreign || top>0) Wall("Roof",new(0,(Under+top)/2,eavesAt),new(eaves.x*2,top-Under,eaves.y*2));
            foreach(var l in lamps) Glow.Kindle(l,Vector3.down*.1f,8.5f,3.4f);
            Physics.SyncTransforms();
        }
        // Where the roof begins that nobody can jump through.
        float Under=>Loft?Storey+2.62f:high+.12f;
        void Wall(string called,Vector3 at,Vector3 size,Vector3? hole=null,Vector3 bite=default)
        {
            var g=new GameObject(called);
            g.transform.SetParent(transform,false);
            var box=g.AddComponent<BoxCollider>();
            box.center=at;
            box.size=size;
            if(hole==null) return;
            var o=g.AddComponent<NavMeshObstacle>();
            o.shape=NavMeshObstacleShape.Box;
            o.center=hole.Value;
            o.size=bite;
            o.carving=true;
            o.carvingTimeToStationary=0;
        }

        Vector3 Local(Vector3 p)=>transform.InverseTransformPoint(p);
        // The threshold belongs to the room: one step out of the door is outside.
        public bool Inside(Vector3 point,float spare=0)
        {
            var l=Local(point);
            return Mathf.Abs(l.x)<inner.x+spare && l.z<inner.y+spare && l.z>-inner.y-spare && l.y>-1 && l.y<(Loft?Storey+2.5f:high+1);
        }
        // Null when a thing of this size fits here, otherwise the reason.
        internal string Fits(Vector3 at,Quaternion turn,Vector3 size,bool flat)
        {
            for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2)
            {
                var l=Local(at+turn*new Vector3(size.x*.5f*x,0,size.z*.5f*z));
                if(Mathf.Abs(l.x)>inner.x+.03f || Mathf.Abs(l.z)>inner.y+.03f) return "Не вміщується між стінами";
            }
            if(OnStairs(at,turn,size) is {} steps) return steps;
            if(flat || Above(at)) return null;
            for(float x=-opening;x<=opening+.01f;x+=opening/2) for(float z=0;z<=Lane+.01f;z+=Lane/4)
            {
                var l=Quaternion.Inverse(turn)*(transform.TransformPoint(new Vector3(x,0,-inner.y+z))-at);
                if(Mathf.Abs(l.x)<size.x*.5f && Mathf.Abs(l.z)<size.z*.5f) return "Затулить двері";
            }
            return null;
        }
        // Slides a thing that is almost at the wall close to it, so that a room is easy to furnish.
        internal Vector3 Lean(Vector3 at,Quaternion turn,Vector3 size)
        {
            Vector2 half=default;
            for(int s=-1;s<=1;s+=2)
            {
                var c=transform.InverseTransformDirection(turn*new Vector3(size.x*.5f,0,size.z*.5f*s));
                half=Vector2.Max(half,new Vector2(Mathf.Abs(c.x),Mathf.Abs(c.z)));
            }
            var l=Local(at);
            float Pull(float v,float room) { room-=.03f; return Mathf.Abs(v)>room-.35f?Mathf.Sign(v)*Mathf.Max(0,room):v; }
            return transform.TransformPoint(new Vector3(Pull(l.x,inner.x-half.x),l.y,Pull(l.z,inner.y-half.y)));
        }
        public Vector3 Doorway=>transform.TransformPoint(new Vector3(0,0,-inner.y-thick/2));

        // Called every frame by the camera of this computer.
        public static House Within { get; private set; }
        public static void Look(House within,Vector3 forward,float dt) { Within=within; foreach(var h in all) if(h) h.Show(h==within,forward,dt); }
        void Show(bool within,Vector3 forward,float dt)
        {
            if(dark) Darken(within);
            else foreach(var c in cover) if(c && c.activeSelf==within) c.SetActive(!within);
            forward.y=0;
            forward=transform.InverseTransformDirection(forward.normalized);
            bool upper=ShowLoft(within,forward,dt);
            for(int i=0;i<walls.Length;i++)
            {
                // Turning on the spot must not make a wall jump up and down.
                bool low=within && !upper && -Vector3.Dot(outward[i],forward)>(down[i]>.5f?.12f:.22f);
                float now=Mathf.MoveTowards(down[i],low?1:0,dt*5);
                if(now==down[i]) continue;
                down[i]=now;
                var p=walls[i].localPosition;
                p.y=-sunk*Mathf.SmoothStep(0,1,now);
                walls[i].localPosition=p;
                walls[i].gameObject.SetActive(now<1);
                if(i<stubs.Length && stubs[i]) stubs[i].gameObject.SetActive(now>0);
                if(i==0 && door) door.gameObject.SetActive(now<.5f);
            }
        }
        bool shaded;
        void Darken(bool within)
        {
            if(shaded==within) return;
            shaded=within;
            foreach(var c in cover) foreach(var r in c.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode=within?UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly:UnityEngine.Rendering.ShadowCastingMode.On;
        }
        // The door opens before whoever comes near and closes behind him.
        internal void Swing(bool open,float dt)
        {
            if(!door) return;
            float now=Mathf.MoveTowards(ajar,open?1:0,dt*(open?3.2f:1.6f));
            if(now==ajar) return;
            ajar=now;
            door.localRotation=Quaternion.Euler(0,-96*Mathf.SmoothStep(0,1,ajar),0);
        }
        public float Ajar=>ajar;
    }

    public sealed partial class HamletServer
    {
        // Doors are only for the eyes, so every computer moves them itself.
        void LateUpdate()
        {
            // No local camera or door animation on a headless server.
            if(Blind) return;
            SeeStorey();
            foreach(var h in House.All)
            {
                var at=h.Doorway;
                bool Near(Transform t)=>t && t.gameObject.activeInHierarchy && (t.position-at).sqrMagnitude<2.9f;
                bool open=Hosted && Near(player.transform);
                foreach(var r in family) open=open || Near(r.transform);
                foreach(var c in Company) open=open || Near(c.who);
                foreach(var n in folk) open=open || n && n.Seen && !n.At && Near(n.transform);
                h.Swing(open,Time.deltaTime);
            }
        }
    }
}
