using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Conclusion.World
{
    // Grass, flowers and reeds around the camera. Every spot always grows the same.
    [DefaultExecutionOrder(200)]
    public sealed class Meadow : MonoBehaviour
    {
        public Lands land;
        public Camera view;
        public TextAsset plan;
        [Header("Shapes")] public Shape[] green=Array.Empty<Shape>();
        public Shape[] dry=Array.Empty<Shape>(), flowers=Array.Empty<Shape>(), forest=Array.Empty<Shape>(), reeds=Array.Empty<Shape>();
        [Tooltip("Metres where grass ends, it gets lower on the last quarter")] public float reach=46;
        [Tooltip("Plants on a square metre")] public float thick=1.05f;
        const float Cell=8;

        struct Plant { public int shape; public Vector3 at; public Matrix4x4 place; }
        sealed class Patch { public Plant[] plants; public int seen; }
        readonly Dictionary<Vector2Int,Patch> patches=new();
        readonly List<Vector2Int> old=new();
        readonly List<Plant> made=new();
        readonly Plane[] sight=new Plane[6];
        Shape[] shapes;
        Crowd[] crowds;
        int dryFrom, flowersFrom, forestFrom, reedsFrom;
        byte[] sorts;
        float side;
        int size;
        public int Drawn { get; private set; }
        HamletServer host;
        int built;

        void Awake()
        {
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null) { enabled=false; return; }
            Forest.Read(plan.bytes,out side,out size,out sorts);
            var all=new List<Shape>(green);
            dryFrom=all.Count; all.AddRange(dry);
            flowersFrom=all.Count; all.AddRange(flowers);
            forestFrom=all.Count; all.AddRange(forest);
            reedsFrom=all.Count; all.AddRange(reeds);
            shapes=all.ToArray();
            crowds=Array.ConvertAll(shapes,_=>new Crowd());
            host=FindAnyObjectByType<HamletServer>();
        }

        int Sort(float x,float z)
        {
            int i=(int)((x+side/2)/side*size), j=(int)((z+side/2)/side*size);
            return (uint)i<size && (uint)j<size?sorts[i+j*size]:0;
        }

        // Nothing grows through a floor or a ploughed field.
        bool Covered(Vector3 at)
        {
            if(host) foreach(var b in host.Buildings) if(!b.Fence && (b.Closest(at)-at).sqrMagnitude<.02f) return true;
            foreach(var h in House.All) if(h.Inside(at,.75f)) return true;
            return false;
        }

        Patch Grow(Vector2Int c)
        {
            made.Clear();
            var dice=new System.Random(c.x*73856093^c.y*19349663);
            float Roll(float a,float b)=>a+(float)dice.NextDouble()*(b-a);
            int n=Mathf.RoundToInt(Cell*Cell*thick);
            // Flowers grow together, one sort on one spot.
            var bloom=new Vector2(Roll(0,Cell),Roll(0,Cell));
            int sortOfBloom=dice.Next(Mathf.Max(1,flowers.Length));
            bool blooms=dice.NextDouble()<.55 && flowers.Length>0;
            for(int i=0;i<n;i++)
            {
                float u=Roll(0,Cell), v=Roll(0,Cell), x=c.x*Cell+u, z=c.y*Cell+v, luck=Roll(0,1), turn=Roll(0,360), tall=Roll(.75f,1.35f);
                int kind=dice.Next(1000), sort=Sort(x,z), shape;
                if(sort==0) continue;
                if(sort==4) { if(luck>.8f) continue; shape=reedsFrom+kind%reeds.Length; }
                else if(sort==3)
                {
                    if(luck>.55f) continue;
                    shape=luck<.16f?forestFrom+kind%forest.Length:kind%green.Length;
                }
                else if(blooms && Vector2.Distance(bloom,new Vector2(u,v))<2.1f && luck<.7f) shape=flowersFrom+(luck<.56f?sortOfBloom:kind%flowers.Length);
                else if(luck<(sort==2?.70f:.10f)) shape=dryFrom+kind%dry.Length;
                else shape=kind%green.Length;
                var at=new Vector3(x,0,z);
                if(Covered(at)) continue;
                at.y=land.Height(at)-.01f;
                made.Add(new Plant{shape=shape,at=at,place=Matrix4x4.TRS(at,Quaternion.Euler(0,turn,0),Vector3.one*tall)*shapes[shape].lie});
            }
            return new Patch{plants=made.ToArray()};
        }

        void LateUpdate()
        {
            if(!view || !view.isActiveAndEnabled) return;
            foreach(var c in crowds) c.Clear();
            if(host && host.BuildRevision!=built) { built=host.BuildRevision; patches.Clear(); }
            var eye=view.transform.position;
            GeometryUtility.CalculateFrustumPlanes(view,sight);
            int x0=Mathf.FloorToInt((eye.x-reach)/Cell), x1=Mathf.FloorToInt((eye.x+reach)/Cell), z0=Mathf.FloorToInt((eye.z-reach)/Cell), z1=Mathf.FloorToInt((eye.z+reach)/Cell);
            for(int z=z0;z<=z1;z++) for(int x=x0;x<=x1;x++)
            {
                var middle=new Vector3((x+.5f)*Cell,1,(z+.5f)*Cell);
                float gap=Vector2.Distance(new Vector2(middle.x,middle.z),new Vector2(eye.x,eye.z));
                if(gap>reach+Cell*.71f || !GeometryUtility.TestPlanesAABB(sight,new Bounds(middle+Vector3.up*2,new Vector3(Cell+1,8,Cell+1)))) continue;
                var key=new Vector2Int(x,z);
                if(!patches.TryGetValue(key,out var patch)) patches[key]=patch=Grow(key);
                patch.seen=Time.frameCount;
                bool whole=gap<reach*.75f-Cell;
                foreach(var p in patch.plants)
                {
                    if(whole) { crowds[p.shape].Add(p.place); continue; }
                    float d=Vector2.Distance(new Vector2(p.at.x,p.at.z),new Vector2(eye.x,eye.z)), k=Mathf.InverseLerp(reach,reach*.75f,d);
                    if(k<=.05f) continue;
                    var m=p.place;
                    if(k<1) { m.m10*=k; m.m11*=k; m.m12*=k; }
                    crowds[p.shape].Add(m);
                }
            }
            var all=new Bounds(eye,Vector3.one*reach*2.4f);
            Drawn=0;
            for(int i=0;i<shapes.Length;i++) { crowds[i].Draw(shapes[i],ShadowCastingMode.Off,all); Drawn+=crowds[i].Count; }
            if(Time.frameCount%120!=0) return;
            old.Clear();
            foreach(var p in patches) if(Time.frameCount-p.Value.seen>600) old.Add(p.Key);
            foreach(var k in old) patches.Remove(k);
        }
    }
}
