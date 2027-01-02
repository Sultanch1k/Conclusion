// Block 59: the stables of the 290 yards. CHECK COPY only. -executeMethod Stable59.Art (models, prefabs), then Stable59.Place (the scene and its navigation). Both may be run again.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Conclusion.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

public static partial class FolkArt
{
    public static void Stables()
    {
        var mi=Import(Source+"Stable.fbx",Yard+"Stable.fbx"); mi.animationType=ModelImporterAnimationType.None; mi.importNormals=ModelImporterNormals.Import; mi.importTangents=ModelImporterTangents.None; mi.importCameras=mi.importLights=false; mi.SaveAndReimport();
        Homestead.Colors(Source+"stable.json"); kit=AssetDatabase.LoadAssetAtPath<GameObject>(Yard+"Stable.fbx").GetComponentsInChildren<MeshRenderer>(true).ToDictionary(r=>r.name);
        foreach(var id in Stable59.sides)
        {
            Prop("StallBay_"+id,.14f,.008f,(new Vector3(0,1.15f,1.42f),new Vector3(1.95f,2.3f,.18f)),(new Vector3(-.975f,.65f,-.05f),new Vector3(.12f,1.3f,3f)),(new Vector3(0,.55f,-1.5f),new Vector3(1.8f,1.1f,.12f)));
            Prop("StallEnd_"+id,.14f,.008f,(new Vector3(0,.65f,-.05f),new Vector3(.18f,1.3f,3f)));
        }
        Prop("StallLock",.14f,.008f); AssetDatabase.SaveAssets();
    }
}
public static class Stable59
{
    public static readonly string[] sides={"Host","Crown","Free","Tsar","Khan"};
    const string Yard="Assets/Art/Village/Folk/"; const float Wide=1.95f;
    static GameObject Load(string n)=>AssetDatabase.LoadAssetAtPath<GameObject>(Yard+n+".prefab");
    public static void Art()
    {
        FolkArt.Stables();
        foreach(var id in sides) foreach(int n in new[]{2,3,5})
        {
            var root=new GameObject($"Stable_{id}_{n}"); var s=root.AddComponent<StableYard>(); s.places=n; var bays=new List<Transform>(); float x0=-(n-1)*Wide/2;
            for(int i=0;i<n;i++)
            {
                var b=(GameObject)PrefabUtility.InstantiatePrefab(Load("StallBay_"+id),root.transform); b.transform.localPosition=new(x0+i*Wide,0,0);
                var h=new GameObject("Place "+i).transform; h.SetParent(root.transform,false); h.localPosition=new(x0+i*Wide,.03f,.15f); h.localRotation=Quaternion.Euler(0,180,0); bays.Add(h);
            }
            foreach(int k in new[]{-1,1}) { var e=(GameObject)PrefabUtility.InstantiatePrefab(Load("StallEnd_"+id),root.transform); e.transform.localPosition=new(k*n*Wide/2,0,0); }
            if(n==3) { var l=(GameObject)PrefabUtility.InstantiatePrefab(Load("StallLock"),root.transform); l.name="Lock"; l.transform.localPosition=new(x0+2*Wide,0,0); s.shut=l; }
            s.bays=bays.ToArray(); PrefabUtility.SaveAsPrefabAsset(root,Yard+root.name+".prefab"); Object.DestroyImmediate(root);
        }
        AssetDatabase.SaveAssets(); Debug.Log("ART stables done");
    }
    public static void Place()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Stage48/World48K.unity"); var host=Object.FindAnyObjectByType<HamletServer>(); var land=host.land; var book=Object.FindAnyObjectByType<Addresses>();
        if(GameObject.Find("Stables 59") is {} old) Object.DestroyImmediate(old);
        var root=new GameObject("Stables 59").transform; var path=new NavMeshPath(); var stone=AssetDatabase.LoadAssetAtPath<Material>("Assets/Stage48/C_Stone.mat");
        Physics.SyncTransforms(); var drawn=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(m=>m.enabled && m.bounds.size.x<30 && m.bounds.size.z<30 && m.bounds.size.y>.25f).Select(m=>m.bounds).ToArray();
        var yards=Object.FindAnyObjectByType<Homesteads>(); int moved=0; int none=0; float worst=0; var rest=new List<string>();
        foreach(var a in book.list.Where(a=>a.deed==Deed56.Yard))
        {
            int n=host.farm.horses==null?0:host.farm.horses.StallsAt(a.grade,true); var l=land.lots[a.lot]; float w=n*Wide/2+.25f, d=1.95f; var turn0=l.turn;
            var q0=Quaternion.Euler(0,turn0,0); var mid=new Vector3(l.at.x,0,l.at.y); var near=drawn.Where(b=>(b.center-new Vector3(mid.x,b.center.y,mid.z)).sqrMagnitude<900).ToArray();
            var big=yards.things.Cast<Transform>().Where(o=>o.name is "House" or "Manor" or "Khata" or "Komora").SelectMany(o=>o.GetComponentsInChildren<MeshRenderer>()).Select(m=>m.bounds).Where(b=>(b.center-mid).sqrMagnitude<1600).ToArray(); var gate=new Vector3(l.gate.x,0,l.gate.y); (Vector3 at,float turn,float fall,int go)? best=null; float least=1e9f;
            for(int go=0;go<4 && best==null;go++) foreach(int k in new[]{0,90,180,270}) for(float x=-l.half.x+.6f;x<=l.half.x-.6f;x+=go==0?.6f:.35f) for(float z=-l.half.y+.6f;z<=l.half.y-.6f;z+=go==0?.6f:.35f)
            {
                var at=mid+q0*new Vector3(x,0,z); float turn=turn0+k; var r=Quaternion.Euler(0,turn,0); bool inside=true; float lo=1e9f,hi=-1e9f;
                foreach(var c in new[]{new Vector3(-w,0,-d),new Vector3(w,0,-d),new Vector3(-w,0,d),new Vector3(w,0,d),new Vector3(0,0,-d),new Vector3(0,0,d)}) { var p=at+r*c; if(!l.Holds(p,go==3?-.1f:-.5f)) { inside=false; break; } float y=land.Rest(p).y; lo=Mathf.Min(lo,y); hi=Mathf.Max(hi,y); }
                if(!inside || hi-lo>1.1f) continue;
                // The way from the gate to the middle stays open, and the back is towards the fence.
                float t=Mathf.Clamp01(Vector3.Dot(at-gate,mid-gate)/Mathf.Max(.01f,(mid-gate).sqrMagnitude)); float way=Vector3.Distance(at,Vector3.Lerp(gate,mid,t)); if(way<(go==0?Mathf.Max(w,d)+1.3f:go==1?d+.9f:go==2?1.5f:0)) continue;
                float deep=go>=2?0:.9f; var back=at+r*new Vector3(0,0,d+.9f); float edge=l.Holds(back,-.5f)?4:0; var face=at+r*new Vector3(0,0,-4); if(go<2 && !l.Holds(face,-.3f)) continue;
                float cost=edge+(hi-lo)*6+Mathf.Abs(way-8)*.05f; if(cost>=least) continue;
                var box=new Bounds(new Vector3(at.x,(lo+hi)/2+1.6f,at.z),new Vector3(0,2.6f,0)); foreach(var c in new[]{new Vector3(-w,0,-d-deep),new Vector3(w,0,-d-deep),new Vector3(-w,0,d),new Vector3(w,0,d)}) { var p=at+r*c; p.y=box.center.y; box.Encapsulate(p); }
                // At the last go the small things of an empty yard make room. A house, a manor or anything of the map itself never does.
                bool Small(Transform o) { var u=o; while(u && u.parent!=yards.things) u=u.parent; return u && u.name is not ("House" or "Manor" or "Khata" or "Komora"); }
                var hit=Physics.OverlapBox(new Vector3(at.x,(lo+hi)/2+1.7f,at.z)+r*new Vector3(0,0,-deep/2),new Vector3(w+.05f,1.3f,d+deep/2),r,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                if(go<3?hit.Length>0 || near.Any(b=>b.Intersects(box)):hit.Any(c=>!Small(c.transform)) || big.Any(b=>b.Intersects(box))) continue;
                if(go==3) cost+=hit.Length;  if(cost>=least) continue;
                if(Object.FindObjectsByType<StableYard>(FindObjectsSortMode.None).Any(o=>Vector3.Distance(o.transform.position,at)<w+2)) continue;
                least=cost; best=(new Vector3(at.x,hi,at.z),turn,hi-lo,go);
            }
            if(best is not {} s) { none++; rest.Add(a.id+" "+a.grade); continue; }
            var g=(GameObject)PrefabUtility.InstantiatePrefab(Load($"Stable_{l.side}_{n}"),root); g.name="Stable "+a.id; g.transform.SetPositionAndRotation(s.at,Quaternion.Euler(0,s.turn,0)); var y58=g.GetComponent<StableYard>(); y58.lot=a.lot;
            if(s.go==3) foreach(Transform o in yards.things) if(o.gameObject.activeSelf && o.name is not ("House" or "Manor" or "Khata" or "Komora") && (o.position-s.at).sqrMagnitude<400 && o.GetComponentsInChildren<MeshRenderer>().Any(m=>{ var c=g.transform.InverseTransformPoint(m.bounds.center); return Mathf.Abs(c.x)<w+m.bounds.extents.x-.1f && Mathf.Abs(c.z)<d+m.bounds.extents.z-.1f; })) { o.gameObject.SetActive(false); moved++; PrefabUtility.RecordPrefabInstancePropertyModifications(o.gameObject); } worst=Mathf.Max(worst,s.fall);
            if(s.fall>.12f) { var skirt=GameObject.CreatePrimitive(PrimitiveType.Cube); skirt.name="Footing"; skirt.transform.SetParent(g.transform,false); skirt.transform.localPosition=new(0,-.02f-(s.fall+.1f)/2,.05f); skirt.transform.localScale=new(n*Wide+.2f,s.fall+.1f,3.2f); skirt.GetComponent<MeshRenderer>().sharedMaterial=stone; }
            PrefabUtility.RecordPrefabInstancePropertyModifications(y58); Physics.SyncTransforms();
        }
        Debug.Log($"STABLE59 placed {root.childCount} without {none} hid {moved} worst fall {worst:0.00} : {string.Join(", ",rest)}");
        var surface=land.GetComponent<Unity.AI.Navigation.NavMeshSurface>(); surface.RemoveData(); surface.navMeshData=null; var trunks=new GameObject("BakeTrunks"); land.GetComponentInChildren<Forest>().Plant(trunks.transform); Physics.SyncTransforms(); surface.BuildNavMesh(); Object.DestroyImmediate(trunks);
        AssetDatabase.CreateAsset(surface.navMeshData,"Assets/Stage48/NavU.asset"); int cut=0;
        foreach(var s in root.GetComponentsInChildren<StableYard>())
        {
            var l=land.lots[s.lot]; bool ok=NavMesh.SamplePosition(land.Rest(new Vector3(l.gate.x+l.inward.x*1.5f,0,l.gate.y+l.inward.y*1.5f)),out var g,2,1) && NavMesh.SamplePosition(land.Rest(s.transform.TransformPoint(new Vector3(0,0,-3))),out var f,1.5f,1) && NavMesh.CalculatePath(g.position,f.position,1,path) && path.status==NavMeshPathStatus.PathComplete;
            if(!ok) { cut++; Debug.Log("STABLE59 no way "+s.name); }
        }
        Debug.Log("STABLE59 cut off "+cut); EditorSceneManager.MarkSceneDirty(scene); if(!EditorSceneManager.SaveScene(scene)) throw new IOException("save"); Debug.Log("STABLE59 saved");
    }
}
