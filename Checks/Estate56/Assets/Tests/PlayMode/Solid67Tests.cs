#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

// Block 67: nobody stands inside a wall. Every drawn thing is made solid for a moment on a layer of its own and compared with what really stops a man.
public class Solid67Tests : Wire48Base
{
    [OneTimeSetUp] public void Before() { HamletServer.Market56Wanted=true; }
    [OneTimeTearDown] public void After() { HamletServer.Market56Wanted=null; }
    const int Ghost=31;
    static string Road(Transform t) { var s=t.name; for(int i=0;i<3 && t.parent;i++) { t=t.parent; s=t.name+"/"+s; } return s; }

    // Counts the boxes of every model from its own triangles and writes Resources/Solid67.json.
    [UnityTest,Explicit,Timeout(580000)] public IEnumerator Bake()
    {
        yield return new WaitForSeconds(2); var list=new List<Solid67>(); const float C=.2f, Low=.4f; var far=new Vector3(0,500,0);
        foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            if(!Walls67.Meant(r,out var mesh) || list.Any(l=>l.mesh==mesh)) continue; var (_,turn,size)=Walls67.Frame(r.transform); var g=new GameObject("bake"){layer=Ghost}; g.transform.SetPositionAndRotation(far,Quaternion.Inverse(turn)*r.transform.rotation); g.transform.localScale=r.transform.lossyScale/size; var c=g.AddComponent<MeshCollider>(); c.sharedMesh=r.GetComponent<MeshFilter>().sharedMesh; Physics.SyncTransforms(); var b=c.bounds; int nx=Mathf.CeilToInt(b.size.x/C)+1, nz=Mathf.CeilToInt(b.size.z/C)+1; var high=new int[nx,nz];
            for(int x=0;x<nx;x++) for(int z=0;z<nz;z++) for(int y=0;y<7;y++) if(Physics.CheckBox(new Vector3(b.min.x+(x+.5f)*C,far.y+Low+(y+.5f)*C,b.min.z+(z+.5f)*C),Vector3.one*C*.45f,Quaternion.identity,1<<Ghost)) high[x,z]=y<3?Mathf.Max(high[x,z],1):2;
            // A gap narrower than a man is no gap: closed, so that fewer and larger boxes are left.
            var shut=(int[,])high.Clone(); for(int x=0;x<nx;x++) for(int z=0;z<nz;z++) { if(high[x,z]!=0) continue; int a=0,o=0,u=0,v=0; for(int k=1;k<=2;k++) { if(x>=k) a=Mathf.Max(a,high[x-k,z]); if(x+k<nx) o=Mathf.Max(o,high[x+k,z]); if(z>=k) u=Mathf.Max(u,high[x,z-k]); if(z+k<nz) v=Mathf.Max(v,high[x,z+k]); } shut[x,z]=Mathf.Max(Mathf.Min(a,o),Mathf.Min(u,v)); } high=shut;
            for(int x=0;x<nx;x++) for(int z=0;z<nz;z++) if(high[x,z]==1) { int tallNear=0; for(int i=-1;i<=1;i++) for(int j=-1;j<=1;j++) if(x+i>=0 && z+j>=0 && x+i<nx && z+j<nz && shut[x+i,z+j]==2) tallNear++; if(tallNear>=3) high[x,z]=2; }
            var mid=new List<Vector3>(); var sizes=new List<Vector3>();
            for(int z=0;z<nz;z++) for(int x=0;x<nx;x++)
            {
                int h=high[x,z]; if(h==0) continue; int w=1, d=1; while(x+w<nx && high[x+w,z]==h) w++; bool Row(int q) { for(int i=0;i<w;i++) if(high[x+i,q]!=h) return false; return true; } while(z+d<nz && Row(z+d)) d++; int d1=1,w1=1; while(z+d1<nz && high[x,z+d1]==h) d1++; bool Col(int q) { for(int i=0;i<d1;i++) if(high[q,z+i]!=h) return false; return true; } while(x+w1<nx && Col(x+w1)) w1++; if(w1*d1>w*d) { w=w1; d=d1; }
                for(int i=0;i<w;i++) for(int j=0;j<d;j++) high[x+i,z+j]=0; float tall=h==1?Mathf.Min(1,Mathf.Max(.55f,b.max.y-far.y)):2.1f; mid.Add(new Vector3(b.min.x+(x+w/2f)*C,tall/2-.2f,b.min.z+(z+d/2f)*C)); sizes.Add(new Vector3(w*C,tall+.4f,d*C));
            }
            list.Add(new Solid67{mesh=mesh,mid=mid.ToArray(),size=sizes.ToArray()}); Debug.Log($"SOLID67 {mesh} {b.size:0.0} boxes {mid.Count}"); Object.DestroyImmediate(g); yield return null;
        }
        File.WriteAllText("Assets/Resources/Solid67.json",JsonUtility.ToJson(new Solids67{list=list.OrderBy(l=>l.mesh).ToArray()})); Debug.Log($"SOLID67 models {list.Count}");
    }
    static float Flat(Vector3 a,Vector3 b)=>new Vector2(a.x-b.x,a.z-b.z).magnitude;
    void Stand(Vector3 at) { var c=host.Hero.Body; c.enabled=false; c.transform.position=at+Vector3.up*.05f; c.enabled=true; Physics.SyncTransforms(); }
    [UnityTest,Timeout(580000)] public IEnumerator WallsStopAndWaysStayOpen()
    {
        yield return new WaitForSeconds(4); Assert.Greater(Walls67.All.Count,300); Debug.Log($"SOLID67 raised {Walls67.All.Count} boxes {Walls67.All.Sum(g=>g.GetComponentsInChildren<BoxCollider>().Length)}");
        // The same people, doors and gates can be reached as before.
        var spots=Object.FindObjectsByType<NagPost>(FindObjectsSortMode.None).Select(p=>p.transform.position).Concat(Addresses.Current.list.Select(a=>new Vector3(a.gate.x,0,a.gate.y)).Select(host.land.Rest)).Concat(Object.FindObjectsByType<Standing>(FindObjectsSortMode.None).Select(h=>h.transform.position)).Concat(host.sites.Where(s=>s && s.access && s.Lot<0 && s.transform.position.y<100).Select(s=>s.access.position)).Concat(Object.FindObjectsByType<RoomDoor>(FindObjectsSortMode.None).Where(d=>!d.Out).Select(d=>d.transform.position)).ToArray(); var hubs=System.Enum.GetValues(typeof(Side)).Cast<Side>().Select(s=>host.BeforeTailor(s)).ToArray();
        bool[] Ways() { var path=new NavMeshPath(); return spots.Select(p=>{ var hub=hubs.OrderBy(h=>Flat(h,p)).First(); return NavMesh.SamplePosition(p,out var a,1.5f,-1) && NavMesh.SamplePosition(hub,out var b,3,-1) && Flat(hub,p)<250 && NavMesh.CalculatePath(a.position,b.position,-1,path) && path.status==NavMeshPathStatus.PathComplete; }).ToArray(); }
        var with=Ways(); var seen=new Dictionary<WorldSite,bool>(); var near=host.sites.Where(s=>s && s.access && s.gameObject.activeInHierarchy && s.transform.position.y<100).ToArray(); foreach(var s in near) { Stand(s.access.position); host.Gaze66=default; seen[s]=host.Nearby(); }
        foreach(var g in Walls67.All) if(g) g.SetActive(false); yield return new WaitForSeconds(3); var without=Ways(); int lost=0; for(int i=0;i<spots.Length;i++) if(without[i] && !with[i]) { lost++; Debug.Log("SOLID67 lost the way to "+spots[i]); }
        int shut=0; foreach(var s in near) { Stand(s.access.position); if(host.Nearby() && !seen[s]) { shut++; Debug.Log($"SOLID67 out of reach {s.name} {s.kind} {s.access.position}"); } } foreach(var g in Walls67.All) if(g) g.SetActive(true); Debug.Log($"SOLID67 ways {with.Count(w=>w)} of {without.Count(w=>w)}, places {spots.Length}, sites {near.Length} shut {shut}"); Assert.AreEqual(0,lost); Assert.AreEqual(0,shut);
    }
    [UnityTest,Timeout(300000)] public IEnumerator WhoeverIsStuckComesOut()
    {
        yield return new WaitForSeconds(4); int tried=0; foreach(var g in Walls67.All.Where(g=>g && g.transform.parent && g.transform.parent.name!="things").Concat(Walls67.All.Where(g=>g)).GroupBy(g=>g.transform.parent?g.transform.parent.name:"").Select(x=>x.First()).Take(25))
        {
            var b=g.GetComponentsInChildren<BoxCollider>().OrderByDescending(x=>x.size.y).First(); var at=g.transform.TransformPoint(b.center); at.y=host.land.Height(at); Stand(at); yield return new WaitForSeconds(.8f); var now=host.player.transform.position; bool inside=Physics.OverlapCapsule(now+Vector3.up*.6f,now+Vector3.up*1.5f,.16f).Any(c=>c.name==Walls67.Mark); Assert.False(inside,g.transform.parent?.name+" "+at); tried++;
        }
        Debug.Log($"SOLID67 came out of {tried}");
    }
    [UnityTest,Explicit,Timeout(580000)] public IEnumerator Bounds()
    {
        yield return new WaitForSeconds(3); var done=new HashSet<string>(); var lines=new List<string>();
        foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r=>r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh))
        {
            var n=r.GetComponent<MeshFilter>().sharedMesh.name; if(!new[]{"School1","Tavern1","Kuznia","Khata","Shop1","StoneStore","Inn","LogPile","House_Porch","House_Front","Ferry","Windmill","Forge","Kiln","Hive","Tsar_Seat","Garden_Host","Workbench","WagonCovered"}.Contains(n)) continue; var top=r.transform; while(top.parent && top.parent.name!="things" && top.parent.name!="props" && !top.parent.name.StartsWith("Market") && !top.parent.name.StartsWith("Homes") && !top.parent.name.StartsWith("Town")) top=top.parent;
            if(!done.Add(n+top.parent?.name)) continue; lines.Add($"== {n} < {Road(r.transform)} mesh {r.GetComponent<MeshFilter>().sharedMesh.bounds.size:0.0} centre {r.GetComponent<MeshFilter>().sharedMesh.bounds.center:0.0} at {top.position:0.0} turn {top.eulerAngles.y:0}"); foreach(var c in top.GetComponentsInChildren<Collider>(true)) lines.Add($"     {c.GetType().Name} {Road(c.transform)} on {c.enabled&&c.gameObject.activeInHierarchy} trig {c.isTrigger} local {top.InverseTransformPoint(c.bounds.center):0.0} size {(c is BoxCollider x?x.size:c.bounds.size):0.0}"); foreach(var o in top.GetComponentsInChildren<NavMeshObstacle>(true)) lines.Add($"     obstacle {o.size:0.0} carve {o.carving}");
        }
        File.WriteAllLines("D:/CONCLUSION/Checks/bounds67.txt",lines);
    }
    [UnityTest,Explicit,Timeout(580000)] public IEnumerator Ghosts()
    {
        yield return new WaitForSeconds(3); Time.timeScale=0; var made=new List<GameObject>(); var of=new Dictionary<Collider,MeshRenderer>();
        foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if(!r.enabled || !r.gameObject.activeInHierarchy || !r.TryGetComponent<MeshFilter>(out var f) || !f.sharedMesh || r.GetComponentInParent<Animator>() || r.GetComponentInParent<Prey>()) continue; var fn=f.sharedMesh.name; if(fn.EndsWith("_far") || fn.Contains("_LOD") || fn.EndsWith("_Roof")) continue; var b=r.bounds; if(b.size.y<.7f || Mathf.Max(b.size.x,b.size.z)<.5f || b.size.x>90 || b.size.z>90 || f.sharedMesh.GetTopology(0)!=MeshTopology.Triangles) continue;
            var g=new GameObject("ghost"){layer=Ghost}; g.transform.SetPositionAndRotation(r.transform.position,r.transform.rotation); g.transform.localScale=r.transform.lossyScale; var c=g.AddComponent<MeshCollider>(); c.sharedMesh=f.sharedMesh; of[c]=r; made.Add(g);
        }
        Physics.SyncTransforms(); yield return null; var found=new Dictionary<string,(int n,Vector3 at,MeshRenderer r)>(); var walk=new Dictionary<string,int>(); var who=new Dictionary<string,HashSet<MeshRenderer>>(); var hits=new Collider[16]; int real=~(1<<Ghost); float last=Time.realtimeSinceStartup; int asked=0; var seen=new HashSet<Vector2Int>();
        foreach(var r in of.Values.ToArray())
        {
            var b=r.bounds; for(float x=b.min.x;x<=b.max.x;x+=.35f) for(float z=b.min.z;z<=b.max.z;z+=.35f)
            {
                var key=new Vector2Int(Mathf.RoundToInt(x/.35f),Mathf.RoundToInt(z/.35f)); if(!seen.Add(key)) continue; var p=new Vector3(key.x*.35f,0,key.y*.35f); p.y=host.land.Height(p); asked++;
                if(!Physics.CheckCapsule(p+Vector3.up*.7f,p+Vector3.up*1.5f,.12f,1<<Ghost)) continue; if(Physics.CheckCapsule(p+Vector3.up*.5f,p+Vector3.up*1.55f,.33f,real,QueryTriggerInteraction.Ignore)) continue;
                int n=Physics.OverlapCapsuleNonAlloc(p+Vector3.up*.7f,p+Vector3.up*1.5f,.12f,hits,1<<Ghost); for(int i=0;i<n;i++) { var m=of[hits[i]]; var name=m.GetComponent<MeshFilter>().sharedMesh.name+" | "+Road(m.transform); if(NavMesh.SamplePosition(p,out var on,.25f,-1) && new Vector2(on.position.x-p.x,on.position.z-p.z).sqrMagnitude<.01f) walk[name]=walk.GetValueOrDefault(name)+1; if(!who.TryGetValue(name,out var set)) who[name]=set=new(); set.Add(m); found[name]=found.TryGetValue(name,out var had)?(had.n+1,had.at,had.r):(1,p,m); }
            }
            if(Time.realtimeSinceStartup-last>.5f) { yield return null; last=Time.realtimeSinceStartup; }
        }
        File.WriteAllLines("D:/CONCLUSION/Checks/ghosts67.txt",found.OrderByDescending(f=>f.Value.n).Select(f=>$"{f.Value.n}\tnav {walk.GetValueOrDefault(f.Key)}\tof {who[f.Key].Count}\t{f.Key}\t{f.Value.at:0.0}\t{f.Value.r.bounds.size:0.0}")); Debug.Log($"SOLID67 renderers {of.Count} points {asked} ghosts {found.Count}"); foreach(var g in made) Object.Destroy(g); Time.timeScale=1;
    }
}
#endif
