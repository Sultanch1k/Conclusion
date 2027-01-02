using System.Collections.Generic;
using System.Linq;
using Conclusion.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Block 68: what the inn is made of, piece by piece (the leaf is the green ball by the window).
public static class Inn68Art
{
    const string Scene="Assets/Stage48/World48K.unity";
    public static void Tell()
    {
        EditorSceneManager.OpenScene(Scene); foreach(var n in new[]{"Inn","Inn_LOD1"})
        {
            var r=Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include,FindObjectsSortMode.None).First(x=>x.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh && f.sharedMesh.name==n); var m=r.GetComponent<MeshFilter>().sharedMesh; var p=m.vertices; Debug.Log($"INN68 {n} {AssetDatabase.GetAssetPath(m)} readable {m.isReadable} verts {p.Length} rot {r.transform.localEulerAngles} scale {r.transform.lossyScale} bounds {m.bounds} uv {m.uv.Length} col {m.colors.Length} tan {m.tangents.Length}");
            for(int s=0;s<m.subMeshCount;s++) { var mat=r.sharedMaterials[s]; var t=m.GetTriangles(s); Debug.Log($"INN68 {n} sub {s} {mat.name} {(mat.HasProperty("_BaseColor")?ColorUtility.ToHtmlStringRGB(mat.GetColor("_BaseColor")):"")} tris {t.Length/3}"); if(mat.name.Contains("Leaf")) foreach(var piece in Pieces(p,t)) Debug.Log($"INN68 {n} leaf piece {piece.center:0.00} size {piece.size:0.00}"); }
        }
    }
    // The ball becomes a wreath of leaves with berries and a red ribbon: the old sign of a house where drink is sold. New meshes of the same name, the model of the village is not touched.
    public static void Build()
    {
        EditorSceneManager.OpenScene(Scene); const string to="Assets/Stage48/Resources/Inn68.asset"; if(!AssetDatabase.IsValidFolder("Assets/Stage48/Resources")) AssetDatabase.CreateFolder("Assets/Stage48","Resources"); AssetDatabase.DeleteAsset(to); bool first=true;
        foreach(var n in new[]{"Inn","Inn_LOD1"})
        {
            var r=Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include,FindObjectsSortMode.None).First(x=>x.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh && f.sharedMesh.name==n); var m=r.GetComponent<MeshFilter>().sharedMesh; int leaf=System.Array.FindIndex(r.sharedMaterials,x=>x.name.Contains("Leaf"));
            var p=m.vertices.ToList(); var nor=m.normals.ToList(); var tan=m.tangents.ToList(); var uv=m.uv.ToList(); var mid=Pieces(m.vertices,m.GetTriangles(leaf))[0].center; var green=new List<int>(); var red=new List<int>(); bool near=n=="Inn";
            void Face(List<int> t,Vector3 a,Vector3 b,Vector3 c) { void One(Vector3 x,Vector3 y,Vector3 z) { var q=Vector3.Cross(y-x,z-x).normalized; foreach(var v in new[]{x,y,z}) { t.Add(p.Count); p.Add(mid+v); nor.Add(q); var side=Vector3.Cross(q,Vector3.up); if(side.sqrMagnitude<.01f) side=Vector3.right; side.Normalize(); tan.Add(new Vector4(side.x,side.y,side.z,1)); uv.Add(new Vector2(v.x,v.y)); } } One(a,b,c); One(a,c,b); }
            void Leaf(Vector3 at,Vector3 along,Vector3 wide,Vector3 up,float l,float w) { var tip=at+along*l; var back=at+along*l*.45f-up*l*.12f; Face(green,at,back+wide*w+up*.02f,back); Face(green,at,back,back-wide*w+up*.02f); Face(green,back,back+wide*w+up*.02f,tip); Face(green,back-wide*w+up*.02f,back,tip); }
            void Berry(Vector3 at,float s) { var d=new[]{Vector3.right,Vector3.forward,Vector3.left,Vector3.back}; for(int i=0;i<4;i++) { Face(red,at+Vector3.up*s,at+d[(i+1)%4]*s,at+d[i]*s); Face(red,at+Vector3.down*s,at+d[i]*s,at+d[(i+1)%4]*s); } }
            var dice=new System.Random(68); float R(float a,float b)=>a+(float)dice.NextDouble()*(b-a); const float ring=.3f; int rows=near?5:2, round=near?24:14;
            for(int k=0;k<rows;k++) for(int i=0;i<round;i++)
            {
                float a=(i+k*.37f)*Mathf.PI*2/round; var outer=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0); var run=new Vector3(-outer.y,outer.x,0); float b=k*Mathf.PI*2/rows; var off=outer*Mathf.Cos(b)+Vector3.forward*Mathf.Sin(b); var at=outer*ring+off*.045f; var along=(run+off*R(.45f,.8f)).normalized; Leaf(at,along,Vector3.Cross(along,off).normalized,off,near?R(.15f,.2f):.24f,near?R(.032f,.045f):.07f);
            }
            if(near) for(int i=0;i<11;i++) { float a=i*Mathf.PI*2/11+.2f; for(int s=-1;s<2;s+=2) Berry(new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*(ring+R(-.03f,.05f))+Vector3.forward*s*.1f,.024f); }
            // The bow under the wreath: two loops, a knot and two tails, seen from both sides.
            foreach(int z in new[]{-1,1})
            {
                var knot=new Vector3(0,-ring-.02f,z*.11f); foreach(int s in new[]{-1,1})
                {
                    var far=knot+new Vector3(s*.17f,.05f,z*.02f); Face(red,knot,far+Vector3.up*.05f,far+Vector3.down*.06f); var tail=knot+new Vector3(s*.1f,-.3f,z*.02f); var side=new Vector3(.035f,0,0); Face(red,knot-side*.5f,knot+side*.5f,tail+side); Face(red,knot-side*.5f,tail+side,tail-side); Face(red,tail-side,tail+side,tail+new Vector3(-s*.035f,-.05f,0));
                }
                Berry(knot+Vector3.forward*z*.01f,.035f);
            }
            var made=new Mesh{name=n,indexFormat=m.indexFormat}; made.SetVertices(p); made.SetNormals(nor); made.SetTangents(tan); made.SetUVs(0,uv); made.subMeshCount=m.subMeshCount+1; for(int s=0;s<m.subMeshCount;s++) made.SetTriangles(s==leaf?green:m.GetTriangles(s).ToList(),s); made.SetTriangles(red,m.subMeshCount); made.RecalculateBounds(); made.UploadMeshData(false);
            if(first) AssetDatabase.CreateAsset(made,to); else AssetDatabase.AddObjectToAsset(made,to); first=false; Debug.Log($"INN68 made {n} verts {made.vertexCount} bounds {made.bounds}");
        }
        AssetDatabase.SaveAssets();
    }
    static List<Bounds> Pieces(Vector3[] p,int[] t)
    {
        var up=Enumerable.Range(0,p.Length).ToArray(); int Top(int i) { while(up[i]!=i) i=up[i]=up[up[i]]; return i; }
        var seen=new Dictionary<Vector3Int,int>(); foreach(var i in t.Distinct()) { var k=Vector3Int.RoundToInt(p[i]*1000); if(seen.TryGetValue(k,out int o)) up[Top(i)]=Top(o); else seen[k]=i; }
        for(int i=0;i<t.Length;i+=3) { up[Top(t[i])]=Top(t[i+1]); up[Top(t[i+2])]=Top(t[i+1]); }
        var all=new Dictionary<int,Bounds>(); foreach(var i in t.Distinct()) { int k=Top(i); if(all.TryGetValue(k,out var b)) { b.Encapsulate(p[i]); all[k]=b; } else all[k]=new Bounds(p[i],Vector3.zero); } return all.Values.ToList();
    }
}
