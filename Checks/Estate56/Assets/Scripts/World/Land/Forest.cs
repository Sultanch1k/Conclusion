using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Conclusion.World
{
    // Thousands of trees and stones from one file. Trunks are solid everywhere, also on a server without a picture.
    [DefaultExecutionOrder(200)]
    public sealed class Forest : MonoBehaviour
    {
        [Serializable]
        public sealed class Kind
        {
            public string name;
            public Shape near, far;
            [Tooltip("Metres where the simple shape takes over and where nothing is drawn any more")] public float simple=20, gone=190;
            [Tooltip("Half width of the solid part, 0 for none")] public float trunk;
            public float tall=3;
            [Tooltip("Half width of the crown. It stops hiding the hero")] public float crown;
            [Tooltip("Lowest and highest metre of the leaves. A crown high above the ground gives way only where it hangs in the line of sight")] public Vector2 leaves;
            [Tooltip("What people take here, how much there is, and the game hours until it is whole again. 0 units: only a picture")] public SiteKind gives;
            public int units;
            public float hours=96;
            [Tooltip("The kind drawn when nothing is left")] public string spent="";
            [Tooltip("One of so many belongs to the richer kind")] public string rich="";
            public int every;
        }
        public HamletServer host;
        public Camera view;
        public TextAsset plan;
        public Kind[] kinds=Array.Empty<Kind>();
        [Tooltip("Shadows fall this far from the camera")] public float shade=42;
        const float Cell=20;

        internal struct Tree { public byte kind; public Vector3 at; public float size, turn; public int id; }
        Tree[] trees=Array.Empty<Tree>();
        Matrix4x4[] near, far;
        byte[] drawn;
        Collider[] solid;
        int[] first, spot;
        int wide;
        float side;
        Crowd[,] crowds;
        readonly HashSet<int> hidden=new();
        readonly Plane[] sight=new Plane[6];
        public int Count=>trees.Length;
        public int Drawn { get; private set; }

        internal static Tree[] Read(byte[] file,out float side,out int size,out byte[] sorts)
        {
            using var r=new BinaryReader(new MemoryStream(file));
            if(new string(r.ReadChars(4))!="WOOD") throw new InvalidDataException();
            int n=(int)r.ReadUInt32();
            size=(int)r.ReadUInt32();
            side=r.ReadSingle();
            var list=new Tree[n];
            for(int i=0;i<n;i++) list[i]=new Tree{kind=r.ReadByte(),at=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle()),size=r.ReadSingle(),turn=r.ReadSingle()};
            sorts=r.ReadBytes(size*size);
            return list;
        }

        int CellOf(Vector3 p)=>Mathf.Clamp((int)((p.x+side/2)/Cell),0,wide-1)+wide*Mathf.Clamp((int)((p.z+side/2)/Cell),0,wide-1);

        // The number of a tree is its place in the file, so it is the same on every computer. A tree of no size is one that had to give way: only its number is left.
        void Load()
        {
            if(trees.Length>0) return;
            trees=Read(plan.bytes,out side,out _,out _);
            for(int i=0;i<trees.Length;i++)
            {
                trees[i].id=i;
                var k=kinds[trees[i].kind];
                if(k.every>0 && i%k.every==0 && Array.FindIndex(kinds,x=>x.name==k.rich) is >=0 and var better) trees[i].kind=(byte)better;
            }
            wide=Mathf.CeilToInt(side/Cell);
            Array.Sort(trees,(a,b)=>CellOf(a.at)!=CellOf(b.at)?CellOf(a.at).CompareTo(CellOf(b.at)):a.id.CompareTo(b.id));
            first=new int[wide*wide+1];
            foreach(var t in trees) first[CellOf(t.at)+1]++;
            for(int i=0;i<wide*wide;i++) first[i+1]+=first[i];
            spot=new int[trees.Length];
            for(int i=0;i<trees.Length;i++) spot[trees[i].id]=i;
        }

        void Awake()
        {
            Load();
            solid=new Collider[trees.Length];
            Plant(transform);
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null) { enabled=false; return; }
            near=new Matrix4x4[trees.Length];
            far=new Matrix4x4[trees.Length];
            drawn=new byte[trees.Length];
            for(int i=0;i<trees.Length;i++) Paint(i);
            crowds=new Crowd[kinds.Length,4];
            for(int i=0;i<kinds.Length;i++) for(int j=0;j<4;j++) crowds[i,j]=new Crowd();
        }

        // One object for every part of the land carries all trunks that stand there. The camera passes them, because a tree in its way is not drawn.
        internal const string Trunks="Trunks";
        public void Plant(Transform parent)
        {
            Load();
            var parts=new Dictionary<int,GameObject>();
            for(int i=0;i<trees.Length;i++)
            {
                var t=trees[i];
                var k=kinds[t.kind];
                if(k.trunk<=0 || t.size<=0) continue;
                int c=CellOf(t.at);
                if(!parts.TryGetValue(c,out var g))
                {
                    parts[c]=g=new GameObject(Trunks){isStatic=true};
                    g.transform.SetParent(parent,false);
                }
                float r=k.trunk*t.size, h=Mathf.Max(k.tall*t.size,r*2);
                if(k.tall<k.trunk*2)
                {
                    var ball=g.AddComponent<SphereCollider>();
                    ball.radius=r;
                    ball.center=t.at+Vector3.up*(k.tall*t.size-r);
                    if(solid!=null) solid[i]=ball;
                    continue;
                }
                var trunk=g.AddComponent<CapsuleCollider>();
                trunk.radius=r;
                trunk.height=h+r;
                trunk.center=t.at+Vector3.up*(h-r)/2;
                if(solid!=null) solid[i]=trunk;
            }
        }

        // ------------------------------------------------------------ what people take
        // Numbers of the trees that are cut, the boulders that are broken up and the bushes that are bare, with the time when they are whole again.
        readonly Dictionary<int,double> cut=new();
        // The stump is there for some hours, then a young tree takes its place.
        const float Sprout=.12f;
        double aged=double.NegativeInfinity;
        public int Felled=>cut.Count;
        public bool Gone(int id)=>cut.ContainsKey(id);
        public Kind Of(int id) { Load(); return (uint)id<(uint)trees.Length && trees[spot[id]].size>0?kinds[trees[spot[id]].kind]:null; }
        public Vector3 Place(int id)=>trees[spot[id]].at;
        public float Girth(int id) { var t=trees[spot[id]]; return (kinds[t.kind].trunk>0?kinds[t.kind].trunk:.45f)*t.size; }

        static bool Trunk(Kind k)=>k.gives is SiteKind.Timber or SiteKind.Oak;
        // The nearest thing somebody can reach with the hand, or -1.
        public int Near(Vector3 at,float reach)
        {
            Load();
            int best=-1;
            foreach(int i in Around(at,reach+2))
            {
                var t=trees[i];
                if(t.size<=0 || kinds[t.kind].units<=0 || cut.ContainsKey(t.id)) continue;
                float d=Vector2.Distance(new(t.at.x,t.at.z),new(at.x,at.z))-Girth(t.id);
                if(d>=reach) continue;
                reach=d;
                best=t.id;
            }
            return best;
        }
        // The nearest place of the forest with this thing, for whoever asks the way.
        public int Nearest64(Vector3 at,Item what)
        {
            Load(); int best=-1; float near=1e18f; for(int i=0;i<trees.Length;i++) { var t=trees[i]; if(t.size<=0 || kinds[t.kind].units<=0 || WorldSite.Gives64(kinds[t.kind].gives)!=what || cut.ContainsKey(t.id)) continue; float x=t.at.x-at.x, z=t.at.z-at.z, d=x*x+z*z; if(d<near) { near=d; best=t.id; } } return best;
        }
        public void Collect(SiteKind what,Vector3 home,float range,List<int> into)
        {
            Load();
            foreach(int i in Around(home,range))
            {
                var t=trees[i];
                if(t.size>0 && kinds[t.kind].units>0 && kinds[t.kind].gives==what && !cut.ContainsKey(t.id) && (t.at-home).sqrMagnitude<=range*range) into.Add(t.id);
            }
        }
        IEnumerable<int> Around(Vector3 at,float range)
        {
            int Step(float v)=>Mathf.Clamp((int)((v+side/2)/Cell),0,wide-1);
            for(int z=Step(at.z-range);z<=Step(at.z+range);z++) for(int x=Step(at.x-range);x<=Step(at.x+range);x++)
                for(int i=first[x+z*wide];i<first[x+z*wide+1];i++) yield return i;
        }

        // Somebody has taken the last piece. With a worker beside it a tree falls away from him.
        internal void Cut(int id,double back,double now,Vector3? worker=null)
        {
            Load();
            bool fresh=!cut.ContainsKey(id);
            cut[id]=back;
            int i=spot[id];
            Paint(i,now);
            if(!fresh) return;
            if(solid!=null && solid[i] is CapsuleCollider c) { c.height=.5f; c.center=trees[i].at+Vector3.up*.2f; }
            else if(solid!=null && solid[i]) solid[i].enabled=false;
            var k=kinds[trees[i].kind];
            if(near==null || worker is not {} from || !Trunk(k) || !view || (view.transform.position-trees[i].at).sqrMagnitude>120*120) return;
            var t=trees[i];
            var kit=host && host.player && host.player.TryGetComponent<VillagerSound>(out var sound)?sound.kit:null;
            Falling.Begin(k.near,t.at,Quaternion.Euler(0,t.turn,0),t.size,t.at-from,kit?kit.fall:null);
        }
        internal void Heal(int id)
        {
            if(!cut.Remove(id)) return;
            int i=spot[id];
            Paint(i);
            if(solid==null || !solid[i]) return;
            solid[i].enabled=true;
            var k=kinds[trees[i].kind];
            float r=k.trunk*trees[i].size, h=Mathf.Max(k.tall*trees[i].size,r*2);
            if(solid[i] is CapsuleCollider c) { c.height=h+r; c.center=trees[i].at+Vector3.up*(h-r)/2; }
        }
        // Young trees grow a little.
        internal void Age(double now)
        {
            if(near==null || Math.Abs(now-aged)<1200) return;
            aged=now;
            foreach(int id in cut.Keys) Paint(spot[id],now);
        }
        // For the guests: number and hour, one after another.
        internal int[] Cuts()
        {
            var list=new List<int>(cut.Count*2);
            foreach(var (id,back) in cut) { list.Add(id); list.Add((int)Math.Ceiling(back/3600)); }
            return list.ToArray();
        }

        // How one tree looks now: whole, a stump, or a young one in its place.
        void Paint(int i,double now=0)
        {
            if(near==null) return;
            var t=trees[i];
            int kind=t.kind;
            float size=t.size;
            if(cut.TryGetValue(t.id,out double back))
            {
                var k=kinds[kind];
                float grown=1-(float)((back-now)/(3600*Math.Max(1,k.hours)));
                if(Trunk(k) && grown>Sprout) size*=Mathf.Lerp(.14f,.85f,Mathf.InverseLerp(Sprout,1,grown));
                else if(Array.FindIndex(kinds,x=>x.name==k.spent) is >=0 and var rest) { kind=rest; if(k.gives==SiteKind.Oak) size*=1.4f; }
                else size*=.35f;
            }
            var place=Matrix4x4.TRS(t.at,Quaternion.Euler(0,t.turn,0),Vector3.one*size);
            drawn[i]=(byte)kind;
            near[i]=place*kinds[kind].near.lie;
            far[i]=place*kinds[kind].far.lie;
        }

        // A blow of the axe goes through the whole tree.
        readonly Dictionary<int,(float since,Vector3 axis)> shaken=new();
        readonly List<int> calm=new();
        internal void Shiver(int id,Vector3 from)
        {
            if(near==null || cut.ContainsKey(id) || Of(id) is not {} k || !Trunk(k)) return;
            var way=trees[spot[id]].at-from;
            way.y=0;
            shaken[id]=(Time.time,Vector3.Cross(Vector3.up,way.normalized));
        }
        void Tremble()
        {
            calm.Clear();
            foreach(var (id,(since,axis)) in shaken)
            {
                int i=spot[id];
                float t=Time.time-since;
                if(t>.55f || cut.ContainsKey(id)) { calm.Add(id); Paint(i,aged); continue; }
                var tree=trees[i];
                var place=Matrix4x4.TRS(tree.at,Quaternion.AngleAxis(Mathf.Sin(t*34)*Mathf.Exp(-t*7)*2.1f,axis)*Quaternion.Euler(0,tree.turn,0),Vector3.one*tree.size);
                near[i]=place*kinds[drawn[i]].near.lie;
                far[i]=place*kinds[drawn[i]].far.lie;
            }
            foreach(int id in calm) shaken.Remove(id);
        }

        void LateUpdate()
        {
            if(!view || !view.isActiveAndEnabled) return;
            if(shaken.Count>0) Tremble();
            foreach(var c in crowds) c.Clear();
            var eye=view.transform.position;
            GeometryUtility.CalculateFrustumPlanes(view,sight);
            Open(eye);
            float most=0;
            foreach(var k in kinds) most=Mathf.Max(most,k.gone);
            int x0=Mathf.Max(0,(int)((eye.x-most+side/2)/Cell)), x1=Mathf.Min(wide-1,(int)((eye.x+most+side/2)/Cell));
            int z0=Mathf.Max(0,(int)((eye.z-most+side/2)/Cell)), z1=Mathf.Min(wide-1,(int)((eye.z+most+side/2)/Cell));
            for(int z=z0;z<=z1;z++) for(int x=x0;x<=x1;x++)
            {
                int c=x+z*wide;
                if(first[c]==first[c+1]) continue;
                var middle=new Vector3((x+.5f)*Cell-side/2,10,(z+.5f)*Cell-side/2);
                float gap=Vector2.Distance(new Vector2(middle.x,middle.z),new Vector2(eye.x,eye.z))-Cell*.72f;
                if(gap>most) continue;
                // What stands beside the picture may still throw a shadow into it.
                if(gap>shade*.75f && !GeometryUtility.TestPlanesAABB(sight,new Bounds(middle,new Vector3(Cell+6,40,Cell+6)))) continue;
                for(int i=first[c];i<first[c+1];i++)
                {
                    if(trees[i].size<=0) continue;
                    int kind=drawn[i];
                    var k=kinds[kind];
                    float d=(trees[i].at-eye).sqrMagnitude;
                    if(d>k.gone*k.gone) continue;
                    if(hidden.Contains(i)) crowds[kind,3].Add(far[i]);
                    else if(d<k.simple*k.simple) crowds[kind,0].Add(near[i]);
                    else crowds[kind,d<shade*shade?1:2].Add(far[i]);
                }
            }
            var all=new Bounds(eye,Vector3.one*most*2.2f);
            Drawn=0;
            for(int i=0;i<kinds.Length;i++)
            {
                crowds[i,0].Draw(kinds[i].near,ShadowCastingMode.On,all);
                crowds[i,1].Draw(kinds[i].far,ShadowCastingMode.On,all);
                crowds[i,2].Draw(kinds[i].far,ShadowCastingMode.Off,all);
                crowds[i,3].Draw(kinds[i].far,ShadowCastingMode.ShadowsOnly,all);
                for(int j=0;j<4;j++) Drawn+=crowds[i,j].Count;
            }
        }

        // Crowns between the camera and the hero keep their shadow but stop hiding the view.
        void Open(Vector3 a)
        {
            if(!host || !host.player) { hidden.Clear(); return; }
            var b=host.player.transform.position;
            Vector3 eye=a, face=b+Vector3.up*1.3f;
            a.y=b.y=0;
            var line=b-a;
            float length=Mathf.Max(.01f,line.magnitude);
            line/=length;
            hidden.RemoveWhere(i=>!Blocks(i,.25f));
            int x0=Mathf.Max(0,(int)((Mathf.Min(a.x,b.x)-5+side/2)/Cell)), x1=Mathf.Min(wide-1,(int)((Mathf.Max(a.x,b.x)+5+side/2)/Cell));
            int z0=Mathf.Max(0,(int)((Mathf.Min(a.z,b.z)-5+side/2)/Cell)), z1=Mathf.Min(wide-1,(int)((Mathf.Max(a.z,b.z)+5+side/2)/Cell));
            for(int z=z0;z<=z1;z++) for(int x=x0;x<=x1;x++)
                for(int i=first[x+z*wide];i<first[x+z*wide+1];i++) if(Blocks(i,0)) hidden.Add(i);
            bool Blocks(int i,float more)
            {
                var k=kinds[trees[i].kind];
                float r=cut.ContainsKey(trees[i].id)?0:k.crown*trees[i].size;
                if(r<=0) return false;
                if(k.leaves.y>0)
                {
                    // The trunk of an old oak is wide enough to hide a man behind it.
                    var root=trees[i].at-a;
                    root.y=0;
                    float at=Vector3.Dot(root,line);
                    if(at>0 && at<length-.5f && (root-line*at).magnitude<k.trunk*trees[i].size+.15f+more) return true;
                    // The crown is a ball in a space where its height equals its width.
                    float half=(k.leaves.y-k.leaves.x)*trees[i].size/2, tall=r/half;
                    var heart=trees[i].at+Vector3.up*(k.leaves.x*trees[i].size+half);
                    Vector3 from=eye-heart, way=face-eye;
                    from.y*=tall; way.y*=tall;
                    return (from+way*Mathf.Clamp01(-Vector3.Dot(from,way)/way.sqrMagnitude)).magnitude<r+more;
                }
                var to=trees[i].at-a;
                to.y=0;
                float on=Mathf.Clamp(Vector3.Dot(to,line),0,Mathf.Max(0,length-1));
                return (to-line*on).magnitude<r+more;
            }
        }
    }
}
