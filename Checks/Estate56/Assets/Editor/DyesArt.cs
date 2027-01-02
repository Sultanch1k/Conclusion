// Block 61: the table of the dyer and painted signs. CHECK COPY only. -executeMethod DyesArt.Build
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static partial class FolkArt
{
    public static void Dyes()
    {
        var mi=Import(Source+"Dyes.fbx",Yard+"Dyes.fbx"); mi.materialImportMode=ModelImporterMaterialImportMode.ImportStandard; mi.importAnimation=false; mi.isReadable=false; mi.SaveAndReimport();
        Homestead.Colors(Source+"dyes.json");
        kit=AssetDatabase.LoadAssetAtPath<GameObject>(Yard+"Dyes.fbx").GetComponentsInChildren<MeshRenderer>(true).ToDictionary(r=>r.name);
        Directory.CreateDirectory("Assets/Resources/Dyes");
        foreach(var id in kit.Keys.ToArray())
        {
            Tool(id,Vector3.zero,Quaternion.identity); var root=PrefabUtility.LoadPrefabContents(Yard+id+".prefab"); var b=new Bounds(); bool any=false;
            foreach(var r in root.GetComponentsInChildren<MeshRenderer>()) { if(any) b.Encapsulate(r.bounds); else b=r.bounds; any=true; foreach(var m in r.sharedMaterials) { if(m.name.StartsWith("Brass")) { m.SetFloat("_Metallic",.45f); m.SetFloat("_Smoothness",m.name=="Brass"?.6f:.42f); EditorUtility.SetDirty(m); } } }
            // Nobody walks through a stone or a well; the rag, the pit and the shelf stop nobody.
            if(id.StartsWith("Mark_") && id!="Mark_Rag" && id!="Mark_Pit" || id=="Find_Stand") { var c=root.AddComponent<BoxCollider>(); c.center=b.center; c.size=Vector3.Scale(b.size,new Vector3(id=="Mark_Tree"?.45f:.8f,1,id=="Mark_Tree"?.5f:.8f)); }
            PrefabUtility.SaveAsPrefabAsset(root,"Assets/Resources/Dyes/"+id+".prefab"); PrefabUtility.UnloadPrefabContents(root); AssetDatabase.DeleteAsset(Yard+id+".prefab"); Debug.Log($"ART {id} {b.min} {b.max}");
        }
        AssetDatabase.SaveAssets(); Debug.Log("ART dyes done");
    }
}
public static class DyesArt { public static void Build()=>FolkArt.Dyes(); }
