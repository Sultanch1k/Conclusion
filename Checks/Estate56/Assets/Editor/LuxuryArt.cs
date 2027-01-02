// Block 62: rich things for a house. CHECK COPY only. -executeMethod LuxuryArt.Build
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static partial class FolkArt
{
    public static void Luxury()
    {
        var mi=Import(Source+"Luxury.fbx",Yard+"Luxury.fbx"); mi.materialImportMode=ModelImporterMaterialImportMode.ImportStandard; mi.importAnimation=false; mi.isReadable=true; mi.SaveAndReimport();
        Homestead.Colors(Source+"luxury.json");
        kit=AssetDatabase.LoadAssetAtPath<GameObject>(Yard+"Luxury.fbx").GetComponentsInChildren<MeshRenderer>(true).ToDictionary(r=>r.name);
        Directory.CreateDirectory("Assets/Resources/Luxury");
        foreach(var id in kit.Keys.ToArray())
        {
            Tool(id,Vector3.zero,Quaternion.identity); var root=PrefabUtility.LoadPrefabContents(Yard+id+".prefab"); var b=new Bounds(); bool any=false;
            foreach(var r in root.GetComponentsInChildren<MeshRenderer>()) { if(any) b.Encapsulate(r.bounds); else b=r.bounds; any=true; foreach(var m in r.sharedMaterials) { if((m.name.StartsWith("Gilt") || m.name.StartsWith("Silver") || m.name.StartsWith("Mirror"))) { m.SetFloat("_Metallic",.45f); m.SetFloat("_Smoothness",m.name=="Brass"?.6f:.42f); EditorUtility.SetDirty(m); } } }
            PrefabUtility.SaveAsPrefabAsset(root,"Assets/Resources/Luxury/"+id+".prefab"); PrefabUtility.UnloadPrefabContents(root); AssetDatabase.DeleteAsset(Yard+id+".prefab"); Debug.Log($"ART {id} {b.min} {b.max}");
        }
        AssetDatabase.SaveAssets(); Debug.Log("ART luxury done");
    }
}
public static class LuxuryArt { public static void Build()=>FolkArt.Luxury(); }
