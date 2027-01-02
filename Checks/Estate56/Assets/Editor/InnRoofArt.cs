// Block 63: the inns get real roofs in place of the flat ones. CHECK COPY only. -executeMethod InnRoofArt.Measure, then FolkArt roofs by InnRoofArt.Build
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static partial class FolkArt
{
    public static void InnRoofs()
    {
        var mi=Import(Source+"InnRoofs.fbx",Yard+"InnRoofs.fbx"); mi.materialImportMode=ModelImporterMaterialImportMode.ImportStandard; mi.importAnimation=false; mi.isReadable=false; mi.SaveAndReimport();
        Homestead.Colors(Source+"innroofs.json"); kit=AssetDatabase.LoadAssetAtPath<GameObject>(Yard+"InnRoofs.fbx").GetComponentsInChildren<MeshRenderer>(true).ToDictionary(r=>r.name); Directory.CreateDirectory("Assets/Resources/Roofs");
        foreach(var id in kit.Keys.Where(k=>!k.EndsWith("_far")).ToArray()) { Tool(id,Vector3.zero,Quaternion.identity); AssetDatabase.DeleteAsset("Assets/Resources/Roofs/"+id+".prefab"); Debug.Log("ART move "+AssetDatabase.MoveAsset(Yard+id+".prefab","Assets/Resources/Roofs/"+id+".prefab")); }
        AssetDatabase.SaveAssets(); Debug.Log("ART inn roofs done");
    }
}
public static class InnRoofArt
{
    const string From="Assets/Stage48/Village48.fbx";
    public static void Build()=>FolkArt.InnRoofs();
    public static void Measure()
    {
        foreach(var r in AssetDatabase.LoadAssetAtPath<GameObject>(From).GetComponentsInChildren<MeshRenderer>(true))
        {
            var m=r.GetComponent<MeshFilter>().sharedMesh; for(int i=0;i<m.subMeshCount;i++) { var n=r.sharedMaterials[i]?r.sharedMaterials[i].name:""; if(!(n.Contains("Thatch") || n.Contains("Tile") || n.Contains("Roof") || n.Contains("Shingle"))) continue; var v=m.vertices; var b=new Bounds(); bool any=false; foreach(int k in m.GetTriangles(i)) { if(any) b.Encapsulate(v[k]); else { b=new Bounds(v[k],Vector3.zero); any=true; } } var q=r.transform; Debug.Log($"ART roof {m.name} {n} tris {m.GetTriangles(i).Length/3} {b.min} {b.max} turn {q.localEulerAngles} scale {q.localScale} readable {m.isReadable}"); if(m.name=="Inn") foreach(var p in m.GetTriangles(i).Select(k=>v[k]).Distinct()) Debug.Log($"ART roofpoint {p}"); }
        }
    }
}
