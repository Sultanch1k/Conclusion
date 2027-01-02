using System;
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    // Block 45. The room under the roof of a house with two storeys: stairs along the back wall, a floor of boards, walls and windows of its own.
    // Everything is made when the house begins to stand, so old saves and all computers get it alike.
    public sealed partial class House
    {
        // Height of the upper floor, where the stairs begin and end, how wide they are.
        const float Storey=2.9f, Foot=.6f, Head=-3, Tread=1.05f, Slab=.14f, HoleEnd=.35f;
        public bool Loft { get; private set; }
        public bool TwoStoreys=>top>7;
        Transform attic;
        Transform[] high4, low4;
        readonly float[] upDown=new float[4];
        NavMeshDataInstance upstairs;

        // The floor a point belongs to, in the height of the world.
        public float LevelOf(Vector3 point)=>Loft && Local(point).y>Storey-1.2f?transform.TransformPoint(0,Storey,0).y:0;
        public bool Above(Vector3 point)=>Loft && Local(point).y>Storey-.9f;
        // Under or over the stairs nothing can stand.
        string OnStairs(Vector3 at,Quaternion turn,Vector3 size)
        {
            if(!Loft) return null;
            bool up=Above(at);
            float x0=-inner.x, x1=up?HoleEnd+.1f:Foot+1f, z0=inner.y-Tread-(up?.12f:.05f);
            for(int i=-2;i<=2;i++) for(int k=-2;k<=2;k++)
            {
                var l=Local(at+turn*new Vector3(size.x*.245f*i,0,size.z*.245f*k));
                if(l.x>x0-.1f && l.x<x1 && l.z>z0) return "Тут сходи";
            }
            // The step off the stairs.
            if(up) for(int i=-2;i<=2;i++) for(int k=-2;k<=2;k++)
            {
                var l=Local(at+turn*new Vector3(size.x*.245f*i,0,size.z*.245f*k));
                if(l.x<Head+.5f && l.z>z0-1.15f) return "Затулить сходи";
            }
            return null;
        }

        void BuildLoft()
        {
            Loft=true;
            float x=inner.x, z=inner.y, t=thick, well=z-Tread, eave=Storey+2.62f;
            var wood=door?door.GetComponentInChildren<Renderer>(true).sharedMaterial:null;
            // What one walks on and bumps into.
            void Solid(string called,Vector3 at,Vector3 size,Quaternion? tilt=null)
            {
                var g=new GameObject(called);
                g.transform.SetParent(transform,false);
                g.transform.localPosition=at;
                g.transform.localRotation=tilt ?? Quaternion.identity;
                g.AddComponent<BoxCollider>().size=size;
            }
            Solid("Upper floor",new((0),Storey-Slab/2,(-z+well)/2),new(x*2,Slab,well+z));
            Solid("Upper floor side",new((HoleEnd+x)/2,Storey-Slab/2,(well+z)/2),new(x-HoleEnd,Slab,Tread));
            Solid("Landing",new((-x+Head)/2,Storey-Slab/2,(well+z)/2),new(x+Head,Slab,Tread));
            var rise=new Vector3(Head-Foot,Storey,0);
            var tilt=Quaternion.FromToRotation(Vector3.left,rise.normalized);
            Solid("Stairs",new Vector3((Foot+Head)/2,Storey/2,(well+z)/2)+tilt*Vector3.down*.09f,new(rise.magnitude,.18f,Tread),tilt);
            Solid("Upper front",new(0,Storey+1.3f,-z-t/2),new((x+t)*2,2.6f,t));
            Solid("Upper back",new(0,Storey+1.3f,z+t/2),new((x+t)*2,2.6f,t));
            for(int s=-1;s<=1;s+=2) Solid("Upper side",new((x+t/2)*s,Storey+1.3f,0),new(t,2.6f,z*2));
            // A rail keeps people from walking into the hole.
            Solid("Rail",new((Head+HoleEnd)/2,Storey+.45f,well-.03f),new(HoleEnd-Head,.9f,.06f));
            Solid("Rail end",new(HoleEnd+.03f,Storey+.45f,(well+z)/2),new(.06f,.9f,Tread));
            // The room below the steps belongs to nobody.
            var block=new GameObject("Under the stairs");
            block.transform.SetParent(transform,false);
            var hole=block.AddComponent<NavMeshObstacle>();
            hole.shape=NavMeshObstacleShape.Box;
            hole.center=new((Foot-x)/2,.8f,(well+z)/2);
            hole.size=new(Foot+x,1.6f,Tread);
            hole.carving=true;
            hole.carvingTimeToStationary=0;

            // What is seen: the stairs always, the upper room only by whoever is up there.
            var stairs=new Joinery();
            const int steps=13;
            for(int i=0;i<steps;i++)
            {
                float k=(i+.5f)/steps;
                stairs.Box(new(Mathf.Lerp(Foot,Head,k),Storey*(i+1)/steps-.03f,(well+z)/2),new((Foot-Head)/steps+.05f,.06f,Tread-.1f));
            }
            for(int s=0;s<2;s++) stairs.Box(new((Foot+Head)/2,Storey/2-.06f,s==0?well+.05f:z-.05f),new(rise.magnitude,.24f,.07f),tilt);
            for(int i=0;i<=5;i++) stairs.Box(new(Mathf.Lerp(Foot-.15f,Head+1.3f,i/5f),Storey*Mathf.InverseLerp(Foot,Head,Mathf.Lerp(Foot-.15f,Head+1.3f,i/5f))+.45f,well+.05f),new(.06f,.9f,.06f));
            stairs.Box(new((Foot-.15f+Head+1.3f)/2,Storey*Mathf.InverseLerp(Foot,Head,(Foot-.15f+Head+1.3f)/2)+.9f,well+.05f),new(new Vector2(Foot-.15f-Head-1.3f,Storey*(Foot-.15f-Head-1.3f)/(Foot-Head)).magnitude,.07f,.09f),tilt);
            stairs.Make("Steps",transform,wood);

            attic=new GameObject("Attic").transform;
            attic.SetParent(transform,false);
            var floor=new Joinery();
            const int boards=16;
            for(int i=0;i<boards;i++)
            {
                float w=(z*2)/boards, at=-z+w*(i+.5f);
                bool open=at>well;
                float drop=i%3*.004f;
                if(!open) { float cut=x*(i%2==0?.35f:-.25f); floor.Box(new((-x+cut)/2,Storey-Slab/2-drop,at),new(x+cut-.012f,Slab,w-.014f)); floor.Box(new((cut+x)/2,Storey-Slab/2-drop,at),new(x-cut-.012f,Slab,w-.014f)); continue; }
                floor.Box(new((HoleEnd+x)/2,Storey-Slab/2-drop,at),new(x-HoleEnd,Slab,w-.014f));
                floor.Box(new((-x+Head)/2,Storey-Slab/2-drop,at),new(x+Head,Slab,w-.014f));
            }
            for(int i=0;i<=7;i++) floor.Box(new(Mathf.Lerp(Head,HoleEnd,i/7f),Storey+.42f,well-.03f),new(.06f,.84f,.06f));
            floor.Box(new((Head+HoleEnd)/2,Storey+.87f,well-.03f),new(HoleEnd-Head+.1f,.07f,.10f));
            for(int i=1;i<=3;i++) floor.Box(new(HoleEnd+.03f,Storey+.42f,Mathf.Lerp(well,z,i/3f-.05f)),new(.06f,.84f,.06f));
            floor.Box(new(HoleEnd+.03f,Storey+.87f,(well+z)/2),new(.10f,.07f,Tread));
            floor.Make("Boards",attic,wood);
            high4=new Transform[walls.Length];
            low4=new Transform[stubs.Length];
            for(int i=0;i<walls.Length;i++)
            {
                high4[i]=Copy(walls[i]);
                if(i<stubs.Length && stubs[i]) { low4[i]=Copy(stubs[i]); low4[i].gameObject.SetActive(false); }
            }
            // The door to the balcony stays shut.
            if(door) Copy(door);
            attic.gameObject.SetActive(false);
            Pave(well,x,z);
            Transform Copy(Transform from)
            {
                var c=Instantiate(from.gameObject,from.parent).transform;
                c.SetPositionAndRotation(from.position,from.rotation);
                c.SetParent(attic,true);
                c.position+=transform.up*Storey;
                c.gameObject.SetActive(true);
                return c;
            }
        }

        // The ground for feet that are led by the computer: a floor of its own and a way up along the stairs.
        void Pave(float well,float x,float z)
        {
            if(NavMesh.GetSettingsCount()==0) return;
            var agent=NavMesh.GetSettingsByIndex(0);
            NavMeshBuildSource Plate(Vector3 at,Vector3 size)=>new(){shape=NavMeshBuildSourceShape.Box,size=size,transform=transform.localToWorldMatrix*Matrix4x4.Translate(at),area=0};
            var plates=new List<NavMeshBuildSource>
            {
                Plate(new(0,Storey-Slab/2,(-z+well)/2),new(x*2,Slab,well+z)),
                Plate(new((HoleEnd+x)/2,Storey-Slab/2,(well+z)/2),new(x-HoleEnd,Slab,Tread))
            };
            var data=NavMeshBuilder.BuildNavMeshData(agent,plates,new Bounds(new Vector3(0,Storey,0),new Vector3(x*2+1,2,z*2+1)),transform.position,transform.rotation);
            if(!data) return;
            upstairs=NavMesh.AddNavMeshData(data);
            var link=gameObject.AddComponent<NavMeshLink>();
            link.agentTypeID=agent.agentTypeID;
            link.startPoint=new(Foot+.75f,0,well+Tread*.35f);
            link.endPoint=new(Head-.05f,Storey,well-.6f);
            link.width=0;
            link.bidirectional=true;
        }
        void Close() { if(upstairs.valid) upstairs.Remove(); }

        // The picture for whoever is inside: below the upper room is taken away, above it the lower walls stand.
        bool ShowLoft(bool within,Vector3 forward,float dt)
        {
            if(!Loft) return false;
            bool up=within && Above(Feet);
            if(attic.gameObject.activeSelf!=up) attic.gameObject.SetActive(up);
            if(!up) return false;
            for(int i=0;i<high4.Length;i++)
            {
                bool low=-Vector3.Dot(outward[i],forward)>(upDown[i]>.5f?.12f:.22f);
                upDown[i]=low?1:0;
                if(high4[i].gameObject.activeSelf==low) high4[i].gameObject.SetActive(!low);
                if(low4[i] && low4[i].gameObject.activeSelf!=low) low4[i].gameObject.SetActive(low);
            }
            return true;
        }
        internal static Vector3 Feet;
    }

    // Boxes of wood in one mesh.
    sealed class Joinery
    {
        readonly List<Vector3> at=new(), way=new();
        readonly List<Vector2> uv=new();
        readonly List<Color> tone=new();
        readonly List<int> face=new();
        static readonly Vector3[] sides={Vector3.up,Vector3.down,Vector3.left,Vector3.right,Vector3.forward,Vector3.back};
        public void Box(Vector3 c,Vector3 size,Quaternion? turn=null)
        {
            var q=turn ?? Quaternion.identity;
            foreach(var n in sides)
            {
                var u=Mathf.Abs(n.y)>.5f?Vector3.right:Vector3.up;
                var v=Vector3.Cross(n,u);
                int k=at.Count;
                for(int i=0;i<4;i++)
                {
                    float a=i is 0 or 3?-1:1, b=i<2?-1:1;
                    at.Add(c+q*Vector3.Scale(n+u*a+v*b,size*.5f));
                    way.Add(q*n);
                    uv.Add(new(a*.06f+.5f,b*.06f+.5f));
                    tone.Add(Color.white);
                }
                face.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
            }
        }
        public void Make(string called,Transform parent,Material skin)
        {
            var g=new GameObject(called);
            g.transform.SetParent(parent,false);
            var m=new Mesh{name=called};
            m.SetVertices(at); m.SetNormals(way); m.SetUVs(0,uv); m.SetColors(tone); m.SetTriangles(face,0);
            m.RecalculateBounds();
            g.AddComponent<MeshFilter>().sharedMesh=m;
            g.AddComponent<MeshRenderer>().sharedMaterial=skin;
        }
    }

    public sealed partial class HamletServer
    {
        // On which floor a thing is put: the pointer only knows the ground.
        void Level(ref Vector3 at)=>at.y=House.Around(at) is {} h?h.LevelOf(at):land?land.Height(at):0;
        // ------------------------------------------------------------ whoever is on the other floor is not seen
        readonly Dictionary<Transform,Renderer[]> unseen=new();
        readonly List<Transform> back=new();
        void SeeStorey()
        {
            var h=House.Within;
            bool any=h && h.Loft, up=any && h.Above(player.transform.position);
            back.Clear();
            foreach(var t in unseen.Keys) if(!any || !t || !Off(t)) back.Add(t);
            foreach(var t in back) { foreach(var r in unseen[t]) if(r) r.forceRenderingOff=false; unseen.Remove(t); }
            if(!any) return;
            foreach(var b in buildings) Try(b.transform);
            foreach(var r in family) Try(r.transform);
            foreach(var c in Company) if(c.who && c.who!=player.transform) Try(c.who);
            bool Off(Transform t)=>h.Inside(t.position,.3f) && h.Above(t.position)!=up && !up;
            void Try(Transform t)
            {
                if(!t || unseen.ContainsKey(t) || !Off(t) || t==h.transform.parent) return;
                var all=t.GetComponentsInChildren<Renderer>(true);
                foreach(var r in all) r.forceRenderingOff=true;
                unseen[t]=all;
            }
        }

        // ------------------------------------------------------------ workshops are furniture
        // Things a house brings with its levels. They stand in the room, may be moved about and are gone only together with it.
        static string Fitting(Building house,string id)=>house.name+" "+id;
        List<Building> Fittings(Building house)=>buildings.FindAll(b=>b!=house && b.Lot==house.Lot && b.Rule.id.StartsWith("Room") && b.name.StartsWith(house.name+" "));
        bool restoring, fitting;
        void OutfitAll() { foreach(var b in buildings.ToArray()) if(b.House && b.Ready) Outfit(b); }
        // The house a changed thing stands in may now have room for what waits.
        void Refit(Vector3 at,int lot)
        {
            var h=House.Around(at);
            if(!h || Visiting) return;
            foreach(var b in buildings.ToArray()) if(b.House==h && b.Lot==lot && b.Rooms.Count>0) Outfit(b);
        }
        void Outfit(Building b)
        {
            if(!b.House || !b.Ready || restoring) return;
            if(!Visiting) ClearStairs(b);
            bool tight=false;
            for(int i=0;i<b.Level;i++) foreach(var id in b.Rule.steps[i].takes)
            {
                var kind=Array.Find(farm.build.list,x=>x.id==id);
                if(kind==null || !kind.station || !WorldSite.Makes(kind.kind)) continue;
                var called=Fitting(b,id);
                var spare=b.Rooms.Find(s=>s.name==called);
                var stands=buildings.Find(x=>x.name==called);
                if(!stands && !Visiting && Array.Find(farm.build.list,x=>x.id=="Room"+id) is {} rule && rule.look && Nook(b,rule) is {} place)
                {
                    stands=Put(rule,called,place.at,place.turn,Seconds,Seconds,b.Lot);
                    Open(stands);
                    Physics.SyncTransforms();
                }
                if(stands)
                {
                    if(!spare) continue;
                    if(!Visiting && stands.Site && stands.Site.Shop!=null) spare.Shop.Move(stands.Site.Shop);
                    b.Rooms.Remove(spare);
                    sites=Array.FindAll(sites,s=>s!=spare);
                    Destroy(spare.gameObject);
                    BuildRevision++;
                    continue;
                }
                tight=true;
                if(spare) continue;
                // No room for it yet: the work is done anywhere under the roof, as long as nothing has been moved.
                var s=new GameObject(called).AddComponent<WorldSite>();
                s.transform.SetParent(b.transform,false);
                s.kind=kind.kind;
                s.Lot=b.Lot;
                s.Home=b;
                s.access=new GameObject("Approach").transform;
                s.access.SetParent(s.transform,false);
                s.access.position=b.House.transform.TransformPoint(new Vector3(0,0,-b.House.inner.y*.35f));
                b.Rooms.Add(s);
                Array.Resize(ref sites,sites.Length+1);
                sites[^1]=s;
            }
            if(tight && !Visiting) Herald(b.Lot,"У хаті тісно  •  звільніть місце під стінами, і верстати стануть на місце");
        }
        // One can walk round it on all sides.
        static bool Island(Vector3 at,Quaternion turn,Vector3 size)=>!Physics.CheckBox(at+Vector3.up*.8f,new Vector3(size.x/2+.85f,.45f,size.z/2+.85f),turn,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        // With an upper floor there are walls enough, so what stood in the middle of the room is put to them.
        void ToTheWalls(Building b)
        {
            if(!b.House || !b.House.Loft || Visiting) return;
            foreach(var x in Fittings(b))
            {
                var l=b.House.transform.InverseTransformPoint(x.transform.position+x.transform.forward*(x.Rule.size.z/2));
                if(b.House.inner.x-Mathf.Abs(l.x)<.35f || b.House.inner.y-Mathf.Abs(l.z)<.35f) continue;
                if(Nook(b,x.Rule,x) is not {} place) continue;
                x.Shift(place.at,place.turn);
                Physics.SyncTransforms();
                BuildRevision++;
            }
        }
        // A bed that stood where the stairs are now goes upstairs.
        void ClearStairs(Building b)
        {
            if(!b.House.Loft) return;
            foreach(var x in buildings.ToArray())
            {
                if(x==b || !x.Rule.Movable || x.Lot!=b.Lot || !b.House.Inside(x.transform.position)) continue;
                if(b.House.Fits(x.transform.position,x.transform.rotation,x.Rule.size,x.Rule.flat)!="Тут сходи") continue;
                if(Nook(b,x.Rule,x) is not {} place) continue;
                x.Shift(place.at,place.turn);
                BuildRevision++;
            }
        }
        // A free piece of wall for a thing, its back to the wall. Upstairs last.
        (Vector3 at,float turn)? Nook(Building b,Buildable rule,Building moved=null)
        {
            var h=b.House;
            var who=new Party(Hero,b.Lot,StoreOf(b.Lot));
            Physics.SyncTransforms();
            fitting=true;
            try
            {
                // Along the walls of both floors first, in the middle of a room only when no wall is left.
                for(int pass=0;pass<4;pass++)
                {
                    int floor=pass%2;
                    if(floor==1 && !h.Loft) continue;
                    if(pass<2) foreach(int side in new[]{0,90,270,180})
                    {
                        bool deep=side is 0 or 180;
                        float along=(deep?h.inner.x:h.inner.y)-rule.size.x/2-.05f, off=(deep?h.inner.y:h.inner.x)-rule.size.z/2-.04f;
                        for(float k=-along;k<=along+.01f;k+=.24f)
                        {
                            var way=Quaternion.Euler(0,side,0);
                            var local=way*new Vector3(k,0,off);
                            var at=h.transform.TransformPoint(local);
                            at.y=floor==0?0:h.LevelOf(h.transform.TransformPoint(local+Vector3.up*Up));
                            float turn=h.transform.eulerAngles.y+side;
                            if(CheckPlace(who,rule,at,turn,moved)==null) return (at,turn);
                        }
                    }
                    if(pass>1) foreach(int side in new[]{0,90,180,270}) for(float z=h.inner.y-.4f;z>-h.inner.y;z-=.3f) for(float x=-h.inner.x+.4f;x<h.inner.x;x+=.3f)
                    {
                        var at=h.transform.TransformPoint(new Vector3(x,floor==0?0:Up,z));
                        at.y=floor==0?0:h.LevelOf(at);
                        float turn=h.transform.eulerAngles.y+side;
                        if(CheckPlace(who,rule,at,turn,moved)==null && Island(at,Quaternion.Euler(0,turn,0),rule.size)) return (at,turn);
                    }
                }
            }
            finally { fitting=false; }
            return null;
        }
        const float Up=2.9f;
    }
}

