// Block 61: the standards of the khan and of the king. CHECK COPY only. -executeMethod StandardsArt.Build
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static partial class FolkArt
{
    public static void Standards61()
    {
        var mi=Import(Source+"Banners.fbx",Yard+"Banners.fbx"); mi.materialImportMode=ModelImporterMaterialImportMode.ImportStandard; mi.importAnimation=false; mi.isReadable=false; mi.SaveAndReimport();
        Homestead.Colors(Source+"banners.json");
        kit=AssetDatabase.LoadAssetAtPath<GameObject>(Yard+"Banners.fbx").GetComponentsInChildren<MeshRenderer>(true).ToDictionary(r=>r.name);
        Directory.CreateDirectory("Assets/Resources/Standards");
        foreach(var id in kit.Keys.ToArray())
        {
            Tool(id,Vector3.zero,Quaternion.identity); var root=PrefabUtility.LoadPrefabContents(Yard+id+".prefab"); var b=new Bounds(); bool any=false;
            foreach(var r in root.GetComponentsInChildren<MeshRenderer>()) { if(any) b.Encapsulate(r.bounds); else b=r.bounds; any=true; foreach(var m in r.sharedMaterials) { if(m.name.StartsWith("Brass")) { m.SetFloat("_Metallic",.45f); m.SetFloat("_Smoothness",m.name=="Brass"?.6f:.42f); EditorUtility.SetDirty(m); } } }
            // Nobody walks through a stone or a well; the rag, the pit and the shelf stop nobody.
            if(id.StartsWith("Mark_") && id!="Mark_Rag" && id!="Mark_Pit" || id=="Find_Stand") { var c=root.AddComponent<BoxCollider>(); c.center=b.center; c.size=Vector3.Scale(b.size,new Vector3(id=="Mark_Tree"?.45f:.8f,1,id=="Mark_Tree"?.5f:.8f)); }
            PrefabUtility.SaveAsPrefabAsset(root,"Assets/Resources/Standards/"+id+".prefab"); PrefabUtility.UnloadPrefabContents(root); AssetDatabase.DeleteAsset(Yard+id+".prefab"); Debug.Log($"ART {id} {b.min} {b.max}");
        }
        AssetDatabase.SaveAssets(); Debug.Log("ART standards done");
    }
}
public static class StandardsArt { public static void Build()=>FolkArt.Standards61(); }
