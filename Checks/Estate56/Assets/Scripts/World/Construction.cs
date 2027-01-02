using System.Collections.Generic;
using UnityEngine;

namespace Conclusion.World
{
    // Shows a building going up: a scaffold stands first, then the real parts of the model come down one after another.
    // Only a picture. Time comes from the host, so a loaded or a visited world shows the same stage.
    public sealed class Construction : MonoBehaviour
    {
        const int Most=48, Courses=11;
        const float Fall=.45f, Drop=1.5f, Rest=.08f;
        sealed class Part { public Mesh mesh; public Material[] materials; public Vector3 centre; }
        struct Piece { public Transform body; public Vector3 home; public float at, since; public bool shown, down; }
        static readonly Dictionary<Mesh,Part[]> cut=new();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget()=>cut.Clear();

        Building building;
        GameObject whole;
        Piece[] pieces;
        Transform scaffold;
        AudioSource voice;
        SoundKit kit;
        bool first=true;
        float closing=-1;
        public int Shown { get; private set; }
        public int Count=>pieces.Length;

        internal static Construction Begin(Building b,GameObject look,SoundKit kit)
        {
            var c=new GameObject("Construction").AddComponent<Construction>();
            c.transform.SetParent(b.transform,false);
            c.building=b;
            c.whole=look;
            c.kit=kit;
            if(c.Prepare()) return c;
            Destroy(c.gameObject);
            return null;
        }

        // Only the scaffold and the noise around a building that people go on living in.
        internal static Construction Mend(Building b,GameObject look,SoundKit kit)
        {
            var c=new GameObject("Construction").AddComponent<Construction>();
            c.transform.SetParent(b.transform,false);
            c.building=b;
            c.kit=kit;
            c.pieces=System.Array.Empty<Piece>();
            c.mends=true;
            c.level=b.Level;
            c.Poles(look.GetComponentsInChildren<Renderer>(true));
            c.Voice();
            return c;
        }
        bool mends;
        int level;
        float nextBlow;
        void Mends()
        {
            if(scaffold) scaffold.localScale=new Vector3(1,Mathf.MoveTowards(scaffold.localScale.y,1,Time.deltaTime*(first?1000:1.4f)),1);
            first=false;
            if(!building.Improving || building.Level!=level) { closing=Time.time; return; }
            if(Time.time<nextBlow) return;
            nextBlow=Time.time+Random.Range(.35f,1.6f);
            if(kit && kit.chops.Length>0) { voice.pitch=Random.Range(.8f,1.2f); voice.PlayOneShot(kit.chops[Random.Range(0,kit.chops.Length)],.35f*Loudness.Get(Mix.Effects)); }
        }

        bool Prepare()
        {
            // The finest level of detail only.
            var lod=whole.GetComponentInChildren<LODGroup>();
            var sources=lod?lod.GetLODs()[0].renderers:whole.GetComponentsInChildren<Renderer>();
            var list=new List<(Part part,Transform from)>();
            foreach(var r in sources)
                if(r && r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh && f.sharedMesh.isReadable)
                    foreach(var p in Cut(f.sharedMesh,r.sharedMaterials)) list.Add((p,r.transform));
            if(list.Count==0) return false;
            float Height((Part part,Transform from) x)=>transform.InverseTransformPoint(x.from.TransformPoint(x.part.centre)).y;
            list.Sort((a,b)=>Height(a).CompareTo(Height(b)));
            pieces=new Piece[list.Count];
            for(int i=0;i<pieces.Length;i++)
            {
                var (part,from)=list[i];
                var g=new GameObject("Part");
                g.transform.SetPositionAndRotation(from.TransformPoint(part.centre),from.rotation);
                g.transform.localScale=from.lossyScale;
                g.transform.SetParent(transform,true);
                g.AddComponent<MeshFilter>().sharedMesh=part.mesh;
                g.AddComponent<MeshRenderer>().sharedMaterials=part.materials;
                g.SetActive(false);
                pieces[i]=new Piece{body=g.transform,home=g.transform.localPosition,at=Rest+(1-Rest-.06f)*(i+1)/pieces.Length};
            }
            whole.SetActive(false);
            Poles(sources);
            Voice();
            return true;
        }
        void Voice()
        {
            voice=gameObject.AddComponent<AudioSource>();
            voice.spatialBlend=1;
            voice.minDistance=3;
            voice.maxDistance=28;
            voice.rolloffMode=AudioRolloffMode.Linear;
        }

        // Four posts and two rows of rails around the place. Low things need none.
        void Poles(Renderer[] sources)
        {
            var size=building.Rule.size;
            if(size.y<1.5f) return;
            Material wood=null;
            foreach(var r in sources) foreach(var m in r.sharedMaterials) if(m && (!wood || m.name.Contains("Wood") || m.name.Contains("Log") || m.name.Contains("Bark"))) wood=m;
            scaffold=new GameObject("Scaffold").transform;
            scaffold.SetParent(transform,false);
            float x=size.x/2+.22f, z=size.z/2+.22f, high=size.y+.35f;
            void Beam(Vector3 a,Vector3 b,float thick)
            {
                var g=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(g.GetComponent<Collider>());
                g.GetComponent<Collider>().enabled=false;
                g.GetComponent<Renderer>().sharedMaterial=wood;
                g.transform.SetParent(scaffold,false);
                g.transform.localPosition=(a+b)/2;
                g.transform.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
                g.transform.localScale=new Vector3(thick,(b-a).magnitude/2,thick);
            }
            for(int i=-1;i<=1;i+=2) for(int j=-1;j<=1;j+=2) Beam(new Vector3(x*i,0,z*j),new Vector3(x*i*.98f,high,z*j*.98f),.11f);
            foreach(float h in new[]{high*.45f,high*.88f})
            {
                for(int j=-1;j<=1;j+=2)
                {
                    Beam(new Vector3(-x-.2f,h,z*j),new Vector3(x+.2f,h,z*j),.08f);
                    Beam(new Vector3(x*j,h+.07f,-z-.2f),new Vector3(x*j,h+.07f,z+.2f),.08f);
                }
            }
            Beam(new Vector3(-x,.1f,z),new Vector3(x,high*.45f,z),.07f);
        }

        void Update()
        {
            if(closing>=0) { Close(); return; }
            if(mends) { Mends(); return; }
            if(building.Ready) { closing=Time.time; for(int i=0;i<pieces.Length;i++) Place(i,true); whole.SetActive(true); foreach(var p in pieces) p.body.gameObject.SetActive(false); return; }
            float done=building.Progress;
            Shown=0;
            for(int i=0;i<pieces.Length;i++)
            {
                if(done<pieces[i].at) continue;
                Shown++;
                if(!pieces[i].shown) { pieces[i].shown=true; pieces[i].since=first?-10:Time.time; pieces[i].body.gameObject.SetActive(true); }
                if(!pieces[i].down) Place(i,first);
            }
            if(scaffold) scaffold.localScale=new Vector3(1,Mathf.SmoothStep(0,1,done/Rest),1);
            first=false;
        }

        void Place(int i,bool now)
        {
            ref var p=ref pieces[i];
            float t=now?1:Mathf.Clamp01((Time.time-p.since)/Fall);
            // Falls quickly, then gives a small bounce.
            float up=t<.7f?1-(t/.7f)*(t/.7f):Mathf.Sin((t-.7f)/.3f*Mathf.PI)*.035f;
            p.body.localPosition=p.home+Vector3.up*(Drop*up);
            if(t<1) return;
            p.down=true;
            if(!now && kit && kit.chops.Length>0 && i%2==0)
            {
                voice.pitch=Random.Range(.85f,1.15f);
                voice.PlayOneShot(kit.chops[Random.Range(0,kit.chops.Length)],.45f*Loudness.Get(Mix.Effects));
            }
        }

        void Close()
        {
            float t=(Time.time-closing)/.6f;
            if(scaffold && t<1) { scaffold.localScale=new Vector3(1,1-t*t,1); return; }
            Destroy(gameObject);
        }

        // The separate boards, logs and sheaves of a mesh, joined into a reasonable number of parts.
        static Part[] Cut(Mesh mesh,Material[] materials)
        {
            if(cut.TryGetValue(mesh,out var ready) && ready.Length>0 && ready[0].mesh) return ready;
            var v=mesh.vertices;
            var root=new int[v.Length];
            for(int i=0;i<root.Length;i++) root[i]=i;
            int Top(int i) { while(root[i]!=i) i=root[i]=root[root[i]]; return i; }
            // Corners of one board share a place, not an index.
            var places=new Dictionary<Vector3Int,int>();
            for(int i=0;i<v.Length;i++)
            {
                var key=Vector3Int.RoundToInt(v[i]*2000);
                if(places.TryGetValue(key,out int other)) root[Top(i)]=Top(other); else places[key]=i;
            }
            var faces=new int[mesh.subMeshCount][];
            for(int s=0;s<faces.Length;s++)
            {
                faces[s]=mesh.GetTriangles(s);
                for(int i=0;i<faces[s].Length;i+=3) { root[Top(faces[s][i])]=Top(faces[s][i+1]); root[Top(faces[s][i+1])]=Top(faces[s][i+2]); }
            }
            var boxes=new Dictionary<int,Bounds>();
            for(int i=0;i<v.Length;i++)
            {
                int r=Top(i);
                if(boxes.TryGetValue(r,out var b)) { b.Encapsulate(v[i]); boxes[r]=b; } else boxes[r]=new Bounds(v[i],Vector3.zero);
            }
            // A wall or a roof made in one piece grows by courses.
            float course=Mathf.Max(mesh.bounds.size.y/Courses,.001f), floor=mesh.bounds.min.y;
            (int,int) Key(int[] f,int i)
            {
                int r=Top(f[i]);
                return (r,boxes[r].size.y<course*1.6f?-1:Mathf.FloorToInt(((v[f[i]].y+v[f[i+1]].y+v[f[i+2]].y)/3-floor)/course));
            }
            float Level((int root,int band) k)=>k.band<0?boxes[k.root].center.y:floor+(k.band+.5f)*course;
            var keys=new HashSet<(int root,int band)>();
            foreach(var f in faces) for(int i=0;i<f.Length;i+=3) keys.Add(Key(f,i));
            // Neighbours in height go together when there are too many.
            var order=new List<(int root,int band)>(keys);
            order.Sort((a,b)=>{ int h=Level(a).CompareTo(Level(b)); return h!=0?h:a.CompareTo(b); });
            int count=Mathf.Min(Most,order.Count);
            var group=new Dictionary<(int,int),int>();
            for(int i=0;i<order.Count;i++) group[order[i]]=(int)((long)i*count/order.Count);

            var n=mesh.normals; var t=mesh.tangents; var u=mesh.uv; var c=mesh.colors;
            var owner=new int[faces.Length][];
            for(int s=0;s<faces.Length;s++)
            {
                owner[s]=new int[faces[s].Length/3];
                for(int f=0;f<owner[s].Length;f++) owner[s][f]=group[Key(faces[s],f*3)];
            }
            var parts=new Part[count];
            for(int g=0;g<count;g++)
            {
                var map=new Dictionary<int,int>();
                var from=new List<int>();
                var subs=new List<int[]>();
                var skins=new List<Material>();
                for(int s=0;s<faces.Length;s++)
                {
                    var tri=new List<int>();
                    for(int f=0;f<faces[s].Length;f+=3)
                    {
                        if(owner[s][f/3]!=g) continue;
                        for(int k=0;k<3;k++)
                        {
                            int i=faces[s][f+k];
                            if(!map.TryGetValue(i,out int at)) { map[i]=at=from.Count; from.Add(i); }
                            tri.Add(at);
                        }
                    }
                    if(tri.Count==0) continue;
                    subs.Add(tri.ToArray());
                    skins.Add(materials[Mathf.Min(s,materials.Length-1)]);
                }
                T[] Pick<T>(T[] all) { if(all==null || all.Length!=v.Length) return null; var x=new T[from.Count]; for(int i=0;i<x.Length;i++) x[i]=all[from[i]]; return x; }
                var points=Pick(v);
                var box=points.Length>0?new Bounds(points[0],Vector3.zero):default;
                foreach(var p in points) box.Encapsulate(p);
                for(int i=0;i<points.Length;i++) points[i]-=box.center;
                var m=new Mesh{name="Part of "+mesh.name,indexFormat=points.Length>65000?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16};
                m.vertices=points;
                m.normals=Pick(n);
                m.tangents=Pick(t);
                m.uv=Pick(u);
                m.colors=Pick(c);
                m.subMeshCount=subs.Count;
                for(int s=0;s<subs.Count;s++) m.SetTriangles(subs[s],s);
                m.RecalculateBounds();
                parts[g]=new Part{mesh=m,materials=skins.ToArray(),centre=box.center};
            }
            parts=System.Array.FindAll(parts,p=>p.materials.Length>0);
            cut[mesh]=parts;
            return parts;
        }
    }
}
