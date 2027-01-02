using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    [Serializable] public sealed class Solids67 { public Solid67[] list={}; }
    [Serializable] public struct Solid67 { public string mesh; public Vector3[] mid, size; }

    // Block 67: the walls, posts and stacks that were only pictures stop a man, a horse and the eye of the camera, and people walk round them.
    // The boxes were counted from the models themselves (Solid67Tests.Bake), the scene stays as it is.
    public static class Walls67
    {
        public static bool Off;
        public static readonly List<GameObject> All=new();
        public const string Mark="Solid 67";
        // Which models are meant. Houses with rooms, moving carts and trees have bounds of their own.
        static readonly string[] kinds={"LogPile","Tavern","Kuznia","Khata","Outcrop","StoneStore","Hive","Shop","Windmill","School","CraneWell","Workbench","Trestle","Kiln","WagonCovered","WagonOpen","Forge","FishRack","TownHouse","Haystack","ClayOven","Watch","Komora","Lantern","StallCloth","StallFood","MarketStall","Tent","Cart","Inn","Tsar_Seat","Khan_Seat","Sich_Seat","Host_Seat","Crown_Seat"};
        public static bool Meant(MeshRenderer r,out string mesh)
        {
            mesh=null; if(!r.TryGetComponent<MeshFilter>(out var f) || !f.sharedMesh) return false; mesh=f.sharedMesh.name; if(mesh.EndsWith("_far") || mesh.Contains("_LOD") || mesh.EndsWith("_Roof")) return false; var bare=mesh.TrimEnd('1','2','3'); if(Array.IndexOf(kinds,bare)<0) return false;
            // What moves, and what a player builds, is a matter of its own.
            return !r.GetComponentInParent<Building>(true) && !r.GetComponentInParent<NavMeshAgent>(true) && !r.GetComponentInParent<Animator>(true) && !r.GetComponentInParent<Traveller>(true);
        }
        // The frame of the boxes: upright, turned as the model is.
        public static (Vector3 at,Quaternion turn,float size) Frame(Transform t) { var ahead=t.rotation*Vector3.forward; if(Mathf.Abs(ahead.y)>.7f) ahead=t.rotation*Vector3.up; ahead.y=0; return (t.position,Quaternion.LookRotation(ahead),Mathf.Abs(t.lossyScale.x)); }

        internal static IEnumerator Raise(HamletServer host)
        {
            yield return null; if(!Off) Trade68.Raise(host); if(!Dedicated.Headless && Resources.Load<Material>("Roof67Red") is {} red) foreach(var f in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None)) if(f.sharedMesh && (f.sharedMesh.name is "YamCrown_A33B32" or "Fence_A33B32") && f.TryGetComponent<MeshRenderer>(out var face)) face.sharedMaterial=red;
            // The roofs of two houses share a paint with a flag and window frames: the roof is the second part of the model (Gable67Art).
            if(!Dedicated.Headless) foreach(var f in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None)) if(f.sharedMesh && (f.sharedMesh.name is "Bakery_4E8C78" or "Barber_A33B32") && f.sharedMesh.subMeshCount==2 && f.TryGetComponent<MeshRenderer>(out var two)) two.sharedMaterials=new[]{two.sharedMaterial,Resources.Load<Material>(f.sharedMesh.name[1]=='a' && f.sharedMesh.name[2]=='k'?"Roof67Green":"Roof67Red")};
            All.Clear(); var text=Resources.Load<TextAsset>("Solid67"); if(Off || !text) yield break; var book=new Dictionary<string,Solid67>(); foreach(var s in JsonUtility.FromJson<Solids67>(text.text).list) book[s.mesh]=s; 
            // Where somebody works, sleeps, trades or comes in there is no wall.
            var clear=new Dictionary<Vector2Int,List<Vector3>>(); void Keep(Vector3 p) { var k=Cell(p); if(!clear.TryGetValue(k,out var l)) clear[k]=l=new(); l.Add(p); }
            if(host.sites!=null) foreach(var s in host.sites) if(s && s.access) Keep(s.access.position); foreach(var s in UnityEngine.Object.FindObjectsByType<Standing>(FindObjectsInactive.Include,FindObjectsSortMode.None)) Keep(s.transform.position);
            foreach(var d in UnityEngine.Object.FindObjectsByType<RoomDoor>(FindObjectsSortMode.None)) for(int i=0;i<4;i++) Keep(d.transform.position+d.transform.forward*(i*.7f-.7f)); foreach(var d in UnityEngine.Object.FindObjectsByType<NagPost>(FindObjectsSortMode.None)) Keep(d.transform.position); if(host.folk!=null) foreach(var n in host.folk) if(n) Keep(n.transform.position);
            var halls=new List<House>(); foreach(var h in House.All) if(h) halls.Add(h);
            foreach(var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                if(!Meant(r,out var mesh) || !book.TryGetValue(mesh,out var s) || r.bounds.size.x>40) continue; var (at,turn,size)=Frame(r.transform); var g=new GameObject(Mark); g.transform.SetPositionAndRotation(at,turn); int n=0;
                // Whoever works under the roof of it also needs a way out: straight from the middle to the open.
                var inner=new List<Vector3>(); float wideX=0, wideZ=0; for(int i=0;i<s.mid.Length;i++) { wideX=Mathf.Max(wideX,Mathf.Abs(s.mid[i].x)+s.size[i].x/2); wideZ=Mathf.Max(wideZ,Mathf.Abs(s.mid[i].z)+s.size[i].z/2); } wideX*=size; wideZ*=size;
                if(wideX>2 && wideZ>2) { var home=Cell(at); for(int x=-2;x<=2;x++) for(int z=-2;z<=2;z++) if(clear.TryGetValue(home+new Vector2Int(x,z),out var near)) foreach(var p in near) { var q=Quaternion.Inverse(turn)*(p-at); if(Mathf.Abs(q.x)>wideX || Mathf.Abs(q.z)>wideZ || Mathf.Abs(q.y)>4) continue; q.y=0; if(q.sqrMagnitude<.04f) q=Vector3.back; var way=q.normalized; for(var o=q;Mathf.Abs(o.x)<wideX+.6f && Mathf.Abs(o.z)<wideZ+.6f;o+=way*.4f) inner.Add(at+turn*o+Vector3.up*(p.y-at.y)); } }
                for(int i=0;i<s.mid.Length;i++) Lay(s.mid[i]*size,s.size[i]*size);
                // Where a place has to stay free only that piece of the wall is left out, not the whole wall.
                void Lay(Vector3 local,Vector3 full)
                {
                    var mid=at+turn*local; var half=full/2; bool free=false; foreach(var h in halls) { if((h.transform.position-mid).sqrMagnitude>150) continue; var q=h.transform.InverseTransformPoint(mid); if(Mathf.Abs(q.x)<h.inner.x+.5f+half.x && Mathf.Abs(q.z)<h.inner.y+.5f+half.z || Mathf.Abs(q.x)<1.6f+half.x && q.z<0 && q.z>-8 || h.name=="Hall of TownHouse" && q.x<1.6f+half.x && q.x>-7-half.x && q.z<half.z && q.z>-8) { free=true; break; } }
                    int far=Mathf.CeilToInt((Mathf.Max(half.x,half.z)+1)/6); var cell=Cell(mid); for(int x=-far;x<=far && !free;x++) for(int z=-far;z<=far && !free;z++) if(clear.TryGetValue(cell+new Vector2Int(x,z),out var near)) foreach(var p in near) { var q=Quaternion.Inverse(turn)*(p-mid); if(Mathf.Abs(q.y)<4 && new Vector2(Mathf.Max(0,Mathf.Abs(q.x)-half.x),Mathf.Max(0,Mathf.Abs(q.z)-half.z)).sqrMagnitude<.2f) { free=true; break; } }
                    if(!free) foreach(var p in inner) { var q=Quaternion.Inverse(turn)*(p-mid); if(new Vector2(Mathf.Max(0,Mathf.Abs(q.x)-half.x),Mathf.Max(0,Mathf.Abs(q.z)-half.z)).sqrMagnitude<.25f) { free=true; break; } }
                    if(free)
                    {
                        if(Mathf.Max(full.x,full.z)<.5f) return; bool wide=full.x>=full.z; var step=(wide?Vector3.right*full.x:Vector3.forward*full.z)/4; var small=wide?new Vector3(half.x,full.y,full.z):new Vector3(full.x,full.y,half.z); Lay(local-step,small); Lay(local+step,small); return;
                    }
                    if(Covered(mid,turn,half)) return; n++; var part=new GameObject(Mark); part.transform.SetParent(g.transform,false); var b=part.AddComponent<BoxCollider>(); b.center=local; b.size=full;
                    if(half.x*half.z<.02f) return; var o=part.AddComponent<NavMeshObstacle>(); o.shape=NavMeshObstacleShape.Box; o.center=local; o.size=full; o.carving=true; o.carveOnlyStationary=true;
                }
                if(n==0) { UnityEngine.Object.Destroy(g); continue; } g.transform.SetParent(r.transform.parent?r.transform.parent:null,true); All.Add(g);
            }
            Physics.SyncTransforms();
        }
        // Already solid: the middle and the corners lie in something that stops a man.
        static bool Covered(Vector3 mid,Quaternion turn,Vector3 half)
        {
            for(int i=0;i<5;i++) { var p=mid+turn*(i==4?Vector3.zero:new Vector3((i&1)==0?-half.x+.05f:half.x-.05f,0,(i&2)==0?-half.z+.05f:half.z-.05f)); int n=Physics.OverlapSphereNonAlloc(p,.12f,hits,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore); bool on=false; for(int k=0;k<n && !on;k++) on=hits[k] is not (TerrainCollider or CharacterController) && !hits[k].GetComponentInParent<NavMeshAgent>(); if(!on) return false; }
            return true;
        }
        static Vector2Int Cell(Vector3 p)=>new(Mathf.FloorToInt(p.x/6),Mathf.FloorToInt(p.z/6));

        // Whoever stood in a wall when it became one is led out to the nearest free ground.
        static readonly Collider[] hits=new Collider[12];
        static bool Stuck(Vector3 feet,float r) { int n=Physics.OverlapCapsuleNonAlloc(feet+Vector3.up*.6f,feet+Vector3.up*1.5f,r,hits,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore); for(int i=0;i<n;i++) if(hits[i].name==Mark) return true; return false; }
        public static bool Out(HamletServer host,CharacterController c)
        {
            var at=c.transform.position; if(!Stuck(at,.16f)) return false;
            for(float r=.6f;r<7;r+=.4f) for(int i=0;i<16;i++)
            {
                var p=at+Quaternion.Euler(0,i*22.5f,0)*Vector3.forward*r; p.y=host.land.Height(p); if(Mathf.Abs(p.y-at.y)>2 || !NavMesh.SamplePosition(p,out var on,.5f,NavMesh.AllAreas) || Physics.CheckCapsule(on.position+Vector3.up*.5f,on.position+Vector3.up*1.6f,.4f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) continue;
                HamletServer.Place(c,on.position); return true;
            }
            return false;
        }
    }
}
