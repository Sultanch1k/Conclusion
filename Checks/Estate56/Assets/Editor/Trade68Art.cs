using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Conclusion.World;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Block 68: the models of the trades and of the courts without what was put together from boxes, and the places where the new things stand.
// Writes Resources/Trade68.asset (meshes of the same names), Trade68.json (places) and Resources/Raw68 (camel, furs, chair, boat). The scene is only read.
public static class Trade68Art
{
    const string Scene="Assets/Stage48/World48K.unity", Out="Assets/Stage48/Resources/", Art="Assets/Art/Fauna/";
    public static void Build() { Things(); Bake(); }
    static void Things()
    {
        const string from="D:/CONCLUSION/Tools/Characters/out/"; File.Copy(from+"Raw68.fbx",Art+"Raw68.fbx",true); if(!File.Exists(Art+"Raw68.fbx.meta")) File.WriteAllLines(Art+"Raw68.fbx.meta",File.ReadAllLines(Art+"Ox.fbx.meta").Select(l=>l.StartsWith("guid:")?"guid: "+Guid.NewGuid().ToString("N"):l)); AssetDatabase.ImportAsset(Art+"Raw68.fbx",ImportAssetOptions.ForceUpdate);
        var colors=(JObject)JObject.Parse(File.ReadAllText(from+"raw68.json"))["colors"]; var coat=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/OxCoat.mat"); if(!AssetDatabase.IsValidFolder(Out+"Raw68")) AssetDatabase.CreateFolder(Out.TrimEnd('/'),"Raw68"); if(!AssetDatabase.IsValidFolder(Art+"Materials/Raw68")) AssetDatabase.CreateFolder(Art+"Materials","Raw68");
        Material Of(string n) { n=n.Split('.')[0]; var path=Art+"Materials/Raw68/"+n+".mat"; var m=AssetDatabase.LoadAssetAtPath<Material>(path); if(!m) AssetDatabase.CreateAsset(m=new Material(coat),path); ColorUtility.TryParseHtmlString("#"+(string)colors[n],out var c); m.SetColor("_BaseColor",c); m.SetColor("_Color",c); EditorUtility.SetDirty(m); return m; }
        foreach(var r in AssetDatabase.LoadAssetAtPath<GameObject>(Art+"Raw68.fbx").GetComponentsInChildren<MeshRenderer>())
        {
            var g=new GameObject(r.name); var c=new GameObject("Look"); c.transform.SetParent(g.transform,false); c.transform.localRotation=r.transform.localRotation; c.transform.localScale=r.transform.localScale; c.AddComponent<MeshFilter>().sharedMesh=r.GetComponent<MeshFilter>().sharedMesh; var face=c.AddComponent<MeshRenderer>(); face.sharedMaterials=r.sharedMaterials.Select(m=>Of(m.name)).ToArray();
            var group=g.AddComponent<LODGroup>(); group.SetLODs(new[]{new LOD(r.name=="Chaika"?.02f:.012f,new Renderer[]{face})}); group.RecalculateBounds(); PrefabUtility.SaveAsPrefabAsset(g,Out+"Raw68/"+r.name+".prefab"); Debug.Log($"RAW68 {r.name} {face.bounds.size:0.00} mid {face.bounds.center:0.00} parts {face.sharedMaterials.Length}"); Object.DestroyImmediate(g);
        }
    }
    sealed class Model { public MeshFilter at; public string name, paint; public Mesh mesh; public Vector3[] p; public int[] top; public Dictionary<int,Bounds> piece=new(); public HashSet<int> gone=new(), fall=new(); public float drop; }
    static Model Read(MeshFilter f)
    {
        var m=new Model{at=f,mesh=f.sharedMesh,name=f.sharedMesh.name}; m.paint=m.name[(m.name.LastIndexOf('_')+1)..]; m.p=f.sharedMesh.vertices.Select(v=>f.transform.TransformPoint(v)).ToArray(); var up=Enumerable.Range(0,m.p.Length).ToArray(); int Top(int i) { while(up[i]!=i) i=up[i]=up[up[i]]; return i; }
        var seen=new Dictionary<Vector3Int,int>(); for(int i=0;i<m.p.Length;i++) { var k=Vector3Int.RoundToInt(m.p[i]*500); if(seen.TryGetValue(k,out int o)) up[Top(i)]=Top(o); else seen[k]=i; }
        for(int s=0;s<m.mesh.subMeshCount;s++) { var t=m.mesh.GetTriangles(s); for(int i=0;i<t.Length;i+=3) { up[Top(t[i])]=Top(t[i+1]); up[Top(t[i+2])]=Top(t[i+1]); } }
        m.top=new int[up.Length]; for(int i=0;i<up.Length;i++) { int k=m.top[i]=Top(i); if(m.piece.TryGetValue(k,out var b)) { b.Encapsulate(m.p[i]); m.piece[k]=b; } else m.piece[k]=new Bounds(m.p[i],Vector3.zero); } return m;
    }
    // The bounds of a piece in another frame.
    static Bounds In(Model m,int k,Matrix4x4 into) { bool first=true; Bounds b=default; for(int i=0;i<m.p.Length;i++) if(m.top[i]==k) { var q=into.MultiplyPoint3x4(m.p[i]); if(first) { b=new Bounds(q,Vector3.zero); first=false; } else b.Encapsulate(q); } return b; }
    public static void Bake()
    {
        EditorSceneManager.OpenScene(Scene); var all=Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(f=>f.sharedMesh).ToArray(); var list=new List<Thing68>(); var done=new List<Model>();
        foreach(var things in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(t=>t.name=="Things" && t.parent && Trade68.Plans.ContainsKey(t.parent.name)))
        {
            string id=things.parent.name; var plan=Trade68.Plans[id]; var hall=Trade68.HallOf(things); var models=things.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.sharedMesh && f.sharedMesh.name.StartsWith(id+"_")).Select(Read).ToList(); done.AddRange(models); var into=Matrix4x4.Translate(-hall.center)*hall.transform.worldToLocalMatrix; var h=hall.size/2;
            foreach(var m in models) { m.drop=plan.drop; foreach(var k in m.piece.Keys.ToArray())
            {
                var b=In(m,k,into); var c=b.center; bool above=b.min.y>h.y-.1f; float wide=above?1.7f:.75f; if(Mathf.Abs(c.x)>h.x+wide || c.z<-h.z-(above?1.3f:.45f) || c.z>h.z+wide) { if(id!="Archery" || !((b.min.y>1 || b.size.y>2 && b.size.x<.3f) && c.z<0 && c.z>-h.z-3 && Mathf.Abs(c.x)<3.2f)) continue; }
                if(plan.chimney && m.paint is "B9AC92" or "93866E" && above==false && b.size.y>4 || plan.chimney && m.paint!="4E8C78" && b.size.x is >.5f and <1.4f && Mathf.Abs(b.size.x-b.size.z)<.1f && (b.size.y>4 || b.min.y>h.y+2.5f) && m.paint is not "D9A93C") m.fall.Add(k); else m.gone.Add(k);
            } }
            if(id=="Barber") { var f=hall.transform; var at=f.TransformPoint(hall.center+new Vector3(-1.8f,-hall.size.y/2-.2f,-5.2f)); Put("Chair",at,f.eulerAngles.y+180,new Vector3(.5f,2,.55f),models); }
            Seek(models);
        }
        var court=all.Where(f=>f.sharedMesh.name.StartsWith("Courtyard_")).Select(Read).ToList(); done.AddRange(court); foreach(var g in court.GroupBy(m=>m.at.transform.parent)) Seek(g.ToList());
        void Put(string kind,Vector3 at,float yaw,Vector3 half,List<Model> from)
        {
            var into=Matrix4x4.TRS(at,Quaternion.Euler(0,yaw,0),Vector3.one).inverse; int n=0; foreach(var m in from) foreach(var k in m.piece.Keys) { if((m.piece[k].center-at).sqrMagnitude>40) continue; var b=In(m,k,into); if(Mathf.Abs(b.center.x)+b.extents.x<half.x && Mathf.Abs(b.center.z)+b.extents.z<half.z && b.min.y>-.6f && b.max.y<half.y*2+3) { m.gone.Add(k); n++; } }
            list.Add(new Thing68{kind=kind,at=at,yaw=yaw}); Debug.Log($"TRADE68 {kind} at {at:0.0} yaw {yaw:0} instead of {n} pieces");
        }
        void Seek(List<Model> from)
        {
            // A camel: the big ball of the body, the head is the far piece of the same paint.
            if(from.FirstOrDefault(m=>m.paint=="C29A66") is {} hide) foreach(var k in hide.piece.Keys.Where(k=>hide.piece[k].size.y is >1f and <1.1f && hide.piece[k].size.x>.9f).ToArray()) { var b=hide.piece[k]; var heads=hide.piece.Values.Where(q=>q.center.y>b.center.y+.9f && Vector3.Distance(q.center,b.center)<2.6f).ToArray(); if(heads.Length==0) continue; var d=heads.OrderByDescending(q=>q.center.y).First().center-b.center; Put("Camel",new Vector3(b.center.x,b.center.y-.62f,b.center.z),Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,new Vector3(.95f,1,2.1f),from); }
            // Furs: the first and the last of the row.
            if(from.FirstOrDefault(m=>m.paint=="6E4A30") is {} one && from.FirstOrDefault(m=>m.paint=="D8CFC0") is {} five) foreach(var a in one.piece.Values.Where(q=>q.size.y is >.85f and <1f).ToArray()) { var ends=five.piece.Values.Where(q=>q.size.y is >.85f and <1f && Vector3.Distance(q.center,a.center) is >2f and <2.5f).ToArray(); if(ends.Length==0) continue; var z=ends[0].center-a.center; var mid=(a.center+ends[0].center)/2; Put("FurRack",new Vector3(mid.x,mid.y-1.35f,mid.z),Mathf.Atan2(z.x,z.z)*Mathf.Rad2Deg+90,new Vector3(1.8f,1,.6f),from); }
            // The boat: two rows of reed.
            if(from.FirstOrDefault(m=>m.paint=="C9B26A") is {} reed && reed.piece.Count>=20) { var b=new Bounds(reed.piece.Values.First().center,Vector3.zero); foreach(var q in reed.piece.Values) b.Encapsulate(q); var c=b.center; float best=0; var run=Vector3.forward; var mids=reed.piece.Values.Select(q=>q.center).ToArray(); foreach(var u in mids) foreach(var v in mids) { var d=u-v; d.y=0; if(d.magnitude>best) { best=d.magnitude; run=d; } } var side=mids.OrderBy(u=>Vector3.Cross(run.normalized,u-c).y).ToArray(); var left=side.Take(side.Length/2).Aggregate(Vector3.zero,(x,y)=>x+y)/(side.Length/2); var right=side.Skip(side.Length/2).Aggregate(Vector3.zero,(x,y)=>x+y)/(side.Length-side.Length/2); var across=right-left; across.y=0; float low=from.SelectMany(m=>m.piece.Values).Where(q=>new Vector2(q.center.x-c.x,q.center.z-c.z).magnitude<3).Min(q=>q.min.y); Put("Chaika",new Vector3(c.x,low,c.z),Mathf.Atan2(across.x,across.z)*Mathf.Rad2Deg+90,new Vector3(2.9f,2,5.4f),from); }
        }
        AssetDatabase.DeleteAsset(Out+"Trade68.asset"); bool first=true; int cut=0;
        foreach(var m in done)
        {
            if(m.gone.Count==0 && m.fall.Count==0) continue; var made=Object.Instantiate(m.mesh); made.name=m.name; if(m.fall.Count>0) { var v=m.mesh.vertices; var down=m.at.transform.InverseTransformVector(Vector3.down*m.drop); for(int i=0;i<v.Length;i++) if(m.fall.Contains(m.top[i])) v[i]+=down; made.vertices=v; }
            // Only what is still seen stays in the model.
            var use=new List<int>(); var place=new int[m.p.Length]; for(int i=0;i<place.Length;i++) place[i]=m.gone.Contains(m.top[i])?-1:use.Count is var n && Add(i)?n:-1; bool Add(int i) { use.Add(i); return true; }
            var vs=made.vertices; var ns=made.normals; var ts=made.tangents; var us=made.uv; var cs=made.colors32; var subs=Enumerable.Range(0,made.subMeshCount).Select(s=>made.GetTriangles(s).Where(i=>place[i]>=0).Select(i=>place[i]).ToArray()).ToArray(); made.Clear(); made.indexFormat=m.mesh.indexFormat; T[] Pick<T>(T[] a)=>a.Length==place.Length?use.Select(i=>a[i]).ToArray():null;
            made.vertices=Pick(vs); made.normals=Pick(ns); if(Pick(ts) is {} t2) made.tangents=t2; if(Pick(us) is {} u2) made.uv=u2; if(Pick(cs) is {} c2) made.colors32=c2; made.subMeshCount=subs.Length; for(int s=0;s<subs.Length;s++) made.SetTriangles(subs[s],s); made.RecalculateBounds(); cut+=place.Length-use.Count;
            if(first) { AssetDatabase.CreateAsset(new Mesh{name="Trade68"},Out+"Trade68.asset"); first=false; } AssetDatabase.AddObjectToAsset(made,Out+"Trade68.asset");
        }
        File.WriteAllText(Out+"Trade68.json.txt",JsonUtility.ToJson(new Things68{list=list.ToArray()})); AssetDatabase.ImportAsset(Out+"Trade68.json.txt"); AssetDatabase.SaveAssets(); Debug.Log($"TRADE68 models {done.Count} vertices less {cut} things {list.Count}");
    }
}
