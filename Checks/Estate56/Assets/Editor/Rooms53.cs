using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Conclusion.World;

// Opens the houses of the settlements: a look at what stands there first.
public static class Rooms53
{
    const string Scene="Assets/Stage48/World48K.unity";
    public static void Look()
    {
        EditorSceneManager.OpenScene(Scene);
        var host=Object.FindAnyObjectByType<HamletServer>();
        foreach(var h in Object.FindObjectsByType<House>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))
        {
            var src=PrefabUtility.GetCorrespondingObjectFromSource(h.gameObject);
            var b=new StringBuilder();
            foreach(var c in h.GetComponentsInChildren<Collider>(true)) b.Append($"{c.GetType().Name}:{c.name}:{c.bounds.size} ");
            var near=host.folk.Where(n=>n).OrderBy(n=>(n.transform.position-h.transform.position).sqrMagnitude).First();
            Debug.Log($"ROOM53 {h.name} prefab {(src?AssetDatabase.GetAssetPath(src):"none")} at {h.transform.position} yaw {h.transform.eulerAngles.y:0} scale {h.transform.lossyScale.x:0.00} inner {h.inner} land {host.land.Height(h.transform.position):0.00} door {h.door} walls {h.walls?.Length} near {near.home}/{near.craft} {Vector3.Distance(near.transform.position,h.transform.position):0} col {b}");
        }
        foreach(Transform t in GameObject.Find("things").transform) if(t.name.EndsWith("_Seat")||t.name.EndsWith("_Hall")||t.name.Contains("Tavern")||t.name.Contains("Palace")||t.name.Contains("Shop")||t.name.Contains("Smith")) Debug.Log($"ROOM53B {t.name} {t.position} yaw {t.eulerAngles.y:0} size {(t.GetComponentInChildren<Renderer>()?t.GetComponentsInChildren<Renderer>().Select(r=>r.bounds).Aggregate((a,c)=>{a.Encapsulate(c);return a;}).size:default)}");
        Debug.Log("ROOM53C "+string.Join(" ",GameObject.Find("things").transform.Cast<Transform>().GroupBy(t=>System.Text.RegularExpressions.Regex.Replace(t.name,@"[\s_\-(]*\d+\)?$","")).OrderByDescending(g=>g.Count()).Take(70).Select(g=>g.Key+"x"+g.Count())));
    }
    public static void Probe()
    {
        EditorSceneManager.OpenScene(Scene);
        var host=Object.FindAnyObjectByType<HamletServer>(); Physics.SyncTransforms();
        foreach(var h in Object.FindObjectsByType<House>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Where(x=>x.name=="House"))
        {
            var t=h.transform; float lo=9,hi=-9;
            for(float x=-3.8f;x<=3.9f;x+=.95f) for(float z=-3.4f;z<=2.6f;z+=.75f) { var p=t.TransformPoint(new Vector3(x,0,z)); float d=host.land.Height(p)-t.position.y; lo=Mathf.Min(lo,d); hi=Mathf.Max(hi,d); }
            var hit=Physics.OverlapBox(t.TransformPoint(new Vector3(0,1.6f,0)),new Vector3(3.7f,1,2.4f),t.rotation,~0,QueryTriggerInteraction.Ignore);
            var front=Physics.OverlapBox(t.TransformPoint(new Vector3(0,1.2f,-4.2f)),new Vector3(.6f,.7f,1.2f),t.rotation,~0,QueryTriggerInteraction.Ignore);
            string Path(Collider c){ var q=c.transform; string n=q.name; while(q.parent){q=q.parent;n=q.name+"/"+n;} return c.GetType().Name+":"+n; }
            var side=new[]{"Host","Crown","Tsar","Khan","Sich"}.OrderBy(n=>(GameObject.Find(n+"_Seat").transform.position-t.position).sqrMagnitude).First();
            Debug.Log($"ROOM53P {t.GetSiblingIndex()} {t.position} side {side} lot {host.land.LotAt(t.position)} ground {lo:0.00}..{hi:0.00} in [{string.Join(", ",hit.Select(Path))}] front [{string.Join(", ",front.Select(Path))}]");
        }
        foreach(var m in AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Village/House.prefab").GetComponentsInChildren<MeshRenderer>(true)) Debug.Log($"ROOM53M {m.name} {m.bounds.center} {m.bounds.size} {string.Join(",",m.sharedMaterials.Select(x=>x?AssetDatabase.GetAssetPath(x):"-"))}");
        foreach(var b in host.farm.build.list) Debug.Log($"ROOM53F {b.id} {b.size} {(b.look?AssetDatabase.GetAssetPath(b.look):"-")} scale {b.scale} turn {b.turn} shift {b.shift}");
        foreach(var n in "Anvil Forge ArmsRack Kegs Barrels RoundBench Stool Sacks Pallet ScribeTable ScribeChest RoundBench HerbRack TanFrame TanVats Drum Quern Feast Brew StallCloth Banner FlagCrown FlagHost FlagFree Lantern Smithy".Split(' ')) { var g=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Village/Folk/"+n+".prefab"); var r=g.GetComponentsInChildren<MeshRenderer>(true).Select(x=>x.bounds).Aggregate((a,c)=>{a.Encapsulate(c);return a;}); Debug.Log($"ROOM53G {n} {r.center} {r.size} col {g.GetComponentsInChildren<Collider>(true).Length}"); }
    }
    public static void Shells()
    {
        EditorSceneManager.OpenScene(Scene);
        var host=Object.FindAnyObjectByType<HamletServer>(); var things=GameObject.Find("things").transform;
        foreach(var g in things.Cast<Transform>().Where(t=>t.name is "Khata" or "Komora" or "House" or "Manor" or "Oven" or "Haystack" or "TownHouse" or "Inn" or "School").GroupBy(t=>t.name))
        {
            var t=g.First(); var b=new Bounds(); bool any=false;
            foreach(var r in t.GetComponentsInChildren<MeshRenderer>(true)) { var l=r.localBounds; for(int k=0;k<8;k++) { var q=t.InverseTransformPoint(r.transform.TransformPoint(l.center+Vector3.Scale(l.extents,new Vector3((k&1)*2-1,(k&2)-1,(k&4)/2-1)))); if(!any) { b=new Bounds(q,Vector3.zero); any=true; } else b.Encapsulate(q); } Debug.Log($"ROOM53S {g.Key} x{g.Count()} part {r.name} on {r.enabled} static {r.gameObject.isStatic} verts {r.GetComponent<MeshFilter>().sharedMesh.vertexCount} mats {string.Join(",",r.sharedMaterials.Select(m=>m?m.name:"-"))}"); }
            Debug.Log($"ROOM53S {g.Key} box {b.center} {b.size} scale {t.localScale} lod {t.GetComponentInChildren<LODGroup>(true)!=null} withcol {g.Count(x=>x.GetComponentInChildren<Collider>(true))} on lots {g.Count(x=>host.land.LotAt(x.position)>=0)}");
        }
        foreach(var v in Object.FindObjectsByType<Standing>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))
            foreach(Transform t in things) if(t.name is "Khata" or "Komora" or "House" or "Manor") { var q=t.InverseTransformPoint(v.transform.position); if(Mathf.Abs(q.x)<3.4f && Mathf.Abs(q.z)<2.6f) Debug.Log($"ROOM53V {v.name} {v.act} {v.transform.position} in {t.name} lot {host.land.LotAt(t.position)}"); }
        foreach(var s in host.land.lots.GroupBy(l=>l.side)) Debug.Log($"ROOM53T {s.Key} {s.Count()}");
    }
    public static void Setup()
    {
        var scene=EditorSceneManager.OpenScene(Scene);
        var host=Object.FindAnyObjectByType<HamletServer>();
        var old=Object.FindAnyObjectByType<Homesteads>(); if(old) Object.DestroyImmediate(old.gameObject);
        var h=new GameObject("Homesteads 53").AddComponent<Homesteads>(); h.host=host; h.things=GameObject.Find("things").transform;
        const string V="Assets/Art/Village/"; Material M(string n){ if(n==null) return null; var m=AssetDatabase.LoadAssetAtPath<Material>(V+"Materials/"+n+".mat"); if(!m) throw new System.Exception(n); return m; }
        // The walls between the knee and the head, without the roof and the posts of the porch.
        h.shells=new[]{"Khata","Komora","Haystack","Oven"}.Select(n=>
        {
            var t=h.things.Cast<Transform>().First(x=>x.name==n); var xs=new System.Collections.Generic.List<float>(); var zs=new System.Collections.Generic.List<float>();
            var f=t.GetComponentsInChildren<MeshFilter>(true).First(); foreach(var v in f.sharedMesh.vertices) { var q=t.InverseTransformPoint(f.transform.TransformPoint(v)); if(q.y<.5f || q.y>1.5f) continue; xs.Add(q.x); zs.Add(q.z); }
            xs.Sort(); zs.Sort(); float A(System.Collections.Generic.List<float> l,float s)=>l[(int)((l.Count-1)*s)];
            Debug.Log($"ROOM53W {n} x {A(xs,0):0.00} {A(xs,.05f):0.00} {A(xs,.95f):0.00} {A(xs,1):0.00} z {A(zs,0):0.00} {A(zs,.03f):0.00} {A(zs,.1f):0.00} {A(zs,.9f):0.00} {A(zs,.97f):0.00} {A(zs,1):0.00}");
            float x0=A(xs,0),x1=A(xs,1),z0=A(zs,0),z1=n=="Khata"?2.4f:A(zs,1); return new Homesteads.Shell{name=n,center=new Vector3((x0+x1)/2,1.3f,(z0+z1)/2),size=new Vector3(x1-x0,2.6f,z1-z0)};
        }).ToArray();
        h.extras="Anvil ArmsRack Kegs Barrels Stool Sacks Pallet ScribeTable ScribeChest RoundBench HerbRack TanFrame TanVats Drum Quern".Split(' ').Select(n=>AssetDatabase.LoadAssetAtPath<GameObject>(V+"Folk/"+n+".prefab")).ToArray();
        h.plain=new[]{"Thatch","ThatchOld","Lime","Dado","Log"}.Select(M).ToArray();
        Homesteads.Coat C(Side s,params string[] n)=>new(){side=s,coats=n.Select(M).ToArray()};
        h.coats=new[]{C(Side.Crown,"Shingle","Shake",null,"Stone",null),C(Side.Tsar,"Shake","Shake","Log","WoodDark",null),C(Side.Khan,"Tile","Tile","White","Blue","Daub"),C(Side.Free,"ThatchOld","Turf","Daub","Bark",null)};
        h.stuff="White Lime Log Daub Crimson Dado WoodDark Wood Blue Floor Dust Glass Gold LeafGreen Clay".Split(' ').Select(M).ToArray();
        h.shutter=M("Shutter"); h.shutters=new[]{"Shutter","Blue","LeafGreen","Crimson","Wood"}.Select(M).ToArray();
        EditorSceneManager.MarkSceneDirty(scene); if(!EditorSceneManager.SaveScene(scene)) throw new System.Exception("save"); Debug.Log("ROOM53 setup done");
    }
    public static void Palaces()
    {
        EditorSceneManager.OpenScene(Scene);
        foreach(Transform t in GameObject.Find("things").transform) if(t.name.EndsWith("_Seat") || t.name.EndsWith("_Hall") || t.name is "Tavern" or "Shop" or "Smithy" or "TownHouse" or "Inn" or "School")
        {
            var b=new Bounds(); bool any=false; foreach(var f in t.GetComponentsInChildren<MeshFilter>(true)) { var l=f.sharedMesh.bounds; for(int k=0;k<8;k++) { var q=t.InverseTransformPoint(f.transform.TransformPoint(l.center+Vector3.Scale(l.extents,new Vector3((k&1)*2-1,(k&2)-1,(k&4)/2-1)))); if(any) b.Encapsulate(q); else { b=new Bounds(q,Vector3.zero); any=true; } } }
            Debug.Log($"ROOM53P {t.name} at {t.position} turn {t.eulerAngles.y:0} box {b.center} {b.size} cols {string.Join(" ",t.GetComponentsInChildren<Collider>(true).Take(8).Select(c=>c.GetType().Name+(c is BoxCollider x?x.center+"/"+x.size:"")))}");
        }
    }
    public static void Faces()
    {
        EditorSceneManager.OpenScene(Scene);
        var rt=new RenderTexture(640,420,24); var cam=new GameObject("eye").AddComponent<Camera>(); cam.targetTexture=rt; cam.farClipPlane=300; cam.fieldOfView=50;
        var tex=new Texture2D(1280,420,TextureFormat.RGB24,false);
        foreach(var g in GameObject.Find("things").transform.Cast<Transform>().Where(t=>t.name.EndsWith("_Seat") || t.name.EndsWith("_Hall") || t.name is "TownHouse" or "Inn" or "School").GroupBy(t=>t.name))
        {
            var t=g.First();
            for(int k=0;k<2;k++) { cam.transform.position=t.TransformPoint(k==0?-4:4,5,k==0?-17:17); cam.transform.LookAt(t.position+Vector3.up*2.5f); cam.Render(); cam.Render(); RenderTexture.active=rt; tex.ReadPixels(new Rect(0,0,640,420),k*640,0); }
            tex.Apply(); System.IO.File.WriteAllBytes("D:/CONCLUSION/Checks/Look53/f_"+g.Key+".png",tex.EncodeToPNG());
        }
        Debug.Log("ROOM53 faces");
    }
    // Where the walls of a closed building stand, and where its door is.
    public static void Walls()
    {
        EditorSceneManager.OpenScene(Scene);
        foreach(var g in GameObject.Find("things").transform.Cast<Transform>().Where(t=>t.name.EndsWith("_Seat") || t.name.EndsWith("_Hall") || t.name is "TownHouse" or "Inn" or "School").GroupBy(t=>t.name))
        {
            var t=g.First(); var f=t.GetComponentsInChildren<MeshFilter>(true).First(); var mats=f.GetComponent<MeshRenderer>().sharedMaterials;
            var c=f.gameObject.AddComponent<MeshCollider>(); c.sharedMesh=f.sharedMesh; Physics.SyncTransforms();
            string Ray(Vector3 from,Vector3 dir) { if(!c.Raycast(new Ray(t.TransformPoint(from),t.TransformDirection(dir)),out var h,40)) return "--"; var q=t.InverseTransformPoint(h.point); int sub=0,tri=h.triangleIndex*3; for(int k=0;k<f.sharedMesh.subMeshCount;k++) { var d=f.sharedMesh.GetSubMesh(k); if(tri>=d.indexStart && tri<d.indexStart+d.indexCount) sub=k; } return (dir.x!=0?q.x:q.z).ToString("0.0")+mats[sub].name.Replace("C_",""); }
            foreach(var z in new[]{1,-1}) Debug.Log($"ROOM53Q {g.Key} {(z>0?"front+z":"back-z")} "+string.Join(" ",Enumerable.Range(-14,29).Select(k=>(k*.5f).ToString("0.0")+":"+Ray(new Vector3(k*.5f,1.6f,z*20),Vector3.back*z))));
            foreach(var x in new[]{1,-1}) Debug.Log($"ROOM53Q {g.Key} side{x} "+string.Join(" ",Enumerable.Range(-5,11).Select(k=>k.ToString()+":"+Ray(new Vector3(x*20,1.6f,k),Vector3.left*x))));
            if(c.Raycast(new Ray(t.TransformPoint(0,1.2f,0),Vector3.down),out var fl,5)) Debug.Log($"ROOM53Q {g.Key} floor {t.InverseTransformPoint(fl.point).y:0.00}");
            Object.DestroyImmediate(c);
        }
    }
    public static void Paints()
    {
        EditorSceneManager.OpenScene(Scene); var things=GameObject.Find("things").transform;
        foreach(var n in new[]{"House","Crown_Seat"}) foreach(var f in things.Cast<Transform>().First(t=>t.name==n).GetComponentsInChildren<MeshFilter>(true).Take(5)) { var m=f.sharedMesh; var u=m.uv; var r=f.GetComponent<MeshRenderer>(); for(int k=0;k<m.subMeshCount;k++) { var ix=m.GetIndices(k); if(u.Length==0 || ix.Length==0) { Debug.Log("ROOM53U none "+f.name); continue; } Debug.Log($"ROOM53U {n} {f.name} {r.sharedMaterials[k].name} map {r.sharedMaterials[k].mainTexture} u {ix.Min(x=>u[x].x):0.00}..{ix.Max(x=>u[x].x):0.00} v {ix.Min(x=>u[x].y):0.00}..{ix.Max(x=>u[x].y):0.00} avg {ix.Average(x=>u[x].x):0.00} {ix.Average(x=>u[x].y):0.00}"); } }
        foreach(var s in Object.FindObjectsByType<Standing>(FindObjectsInactive.Exclude,FindObjectsSortMode.None)) foreach(Transform t in things) if((t.name.EndsWith("_Seat") || t.name.EndsWith("_Hall") || t.name=="Inn")) { var q=t.InverseTransformPoint(s.transform.position); if(Mathf.Abs(q.x)<7 && Mathf.Abs(q.z)<4.8f) Debug.Log($"ROOM53U {t.name} {s.name} {s.act} {q}"); }
    }
    // The same house from four sides without perspective: 12 m across, the middle of the house in the middle, the ground at the third from below.
    public static void Town()
    {
        EditorSceneManager.OpenScene(Scene);
        var rt=new RenderTexture(600,600,24); var cam=new GameObject("eye").AddComponent<Camera>(); cam.targetTexture=rt; cam.farClipPlane=22; cam.orthographic=true; cam.orthographicSize=6;
        int n=0; var all=GameObject.Find("things").transform.Cast<Transform>().Where(t=>t.name=="TownHouse").ToArray();
        foreach(var g in all.GroupBy(t=>string.Join(",",t.GetComponentsInChildren<MeshFilter>(true).Select(f=>f.sharedMesh?f.sharedMesh.name+f.sharedMesh.vertexCount:"none"))))
        {
            var t=g.First(); Debug.Log($"ROOM53T {n} x{g.Count()} {g.Key} readable {t.GetComponentsInChildren<MeshFilter>(true).First().sharedMesh.isReadable} at {string.Join(" ",g.Select(x=>x.position))}");
            var tex=new Texture2D(2400,600,TextureFormat.RGB24,false); int k=0;
            foreach(var d in new[]{Vector3.forward,Vector3.right,Vector3.back,Vector3.left})
            { cam.transform.position=t.TransformPoint(d*11+Vector3.up*2); cam.transform.rotation=Quaternion.LookRotation(t.TransformDirection(-d)); cam.Render(); cam.Render(); RenderTexture.active=rt; tex.ReadPixels(new Rect(0,0,600,600),k++*600,0); }
            tex.Apply(); System.IO.File.WriteAllBytes("D:/CONCLUSION/Checks/Look53/town"+n+++".png",tex.EncodeToPNG());
        }
    }
}
