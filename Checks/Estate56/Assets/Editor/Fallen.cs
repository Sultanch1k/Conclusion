// Editor-only step for block 15. CHECK COPY: -executeMethod Fallen.Build makes the bundle a hero leaves behind and gives it to the host.
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Conclusion.World;

public static class Fallen
{
    public static void Build()
    {
        const string dir="Assets/Art/Items/";
        AssetDatabase.Refresh();
        var mi=(ModelImporter)AssetImporter.GetAtPath(dir+"Bundle.fbx");
        mi.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
        mi.importAnimation=mi.importCameras=mi.importLights=mi.importBlendShapes=false;
        mi.animationType=ModelImporterAnimationType.None;
        mi.importTangents=ModelImporterTangents.None;
        mi.SaveAndReimport();
        var src=AssetDatabase.LoadAssetAtPath<GameObject>(dir+"Bundle.fbx").GetComponentInChildren<MeshRenderer>();
        var go=new GameObject("Bundle");
        var body=new GameObject("Body");
        body.transform.SetParent(go.transform,false);
        body.transform.localRotation=src.transform.localRotation;
        body.transform.localScale=src.transform.lossyScale;
        body.AddComponent<MeshFilter>().sharedMesh=src.GetComponent<MeshFilter>().sharedMesh;
        body.AddComponent<MeshRenderer>().sharedMaterials=src.sharedMaterials.Select(m=>
        {
            var name=m.name.Split(' ')[0];
            return VillageArt.Paint(name,name=="Sack"?"CDB58A":name=="Leather"?"7A4A2C":"7E3340");
        }).ToArray();
        var prefab=PrefabUtility.SaveAsPrefabAsset(go,dir+"Bundle.prefab");
        Object.DestroyImmediate(go);
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        var host=Object.FindAnyObjectByType<HamletServer>();
        host.bundle=prefab;
        EditorUtility.SetDirty(host);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("ART bundle "+prefab.GetComponentInChildren<MeshRenderer>().bounds+" materials "+string.Join(" ",src.sharedMaterials.Select(m=>m.name)));
        SliceAudit.Check();
    }
}
