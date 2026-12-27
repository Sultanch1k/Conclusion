// Editor-only step for block 12. CHECK COPY: -executeMethod OfficeArt.Build puts up the village office and the clerk who teaches.
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.AI;
using Conclusion.World;
using Object=UnityEngine.Object;

public static class OfficeArt
{
    public static void Build()
    {
        BuildArt.Icon("p_Luka");
        const string dir="Assets/Art/Characters/Outfits/";
        var from=AssetDatabase.LoadAssetAtPath<CharacterOutfit>(dir+"Ostap.asset");
        var o=AssetDatabase.LoadAssetAtPath<CharacterOutfit>(dir+"Luka.asset");
        if(!o) { o=Object.Instantiate(from); AssetDatabase.CreateAsset(o,dir+"Luka.asset"); }
        var paint=new[]{("Skin","E0A783"),("Hair","A9A39A"),("Linen","EDE3CB"),("ClothA","34495A"),("ClothB","3C3A44"),("Trim","B9A06A"),("Accent","6A4A36"),("Leather","4A3024")};
        o.parts="Head_M Hair_Bowl Beard_Full Hands_M Shirt_M Zhupan Sash_M Pouch Sharovary Boots".Split(' ');
        o.scale=.97f;
        o.dyes=from.dyes.Select(d=>paint.Any(p=>p.Item1==d.surface)?new Dye{surface=d.surface,material=VillageArt.Paint(d.surface.StartsWith("Cloth") || d.surface is "Linen" or "Trim" or "Accent"?"Cloth":d.surface,paint.First(p=>p.Item1==d.surface).Item2)}:d).ToArray();
        EditorUtility.SetDirty(o);
        foreach(var g in AssetDatabase.FindAssets("t:FarmConfig")) EditorUtility.SetDirty(AssetDatabase.LoadAssetAtPath<FarmConfig>(AssetDatabase.GUIDToAssetPath(g)));
        AssetDatabase.SaveAssets();

        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        var host=Object.FindAnyObjectByType<HamletServer>();
        if(GameObject.Find("Village office") is {} old) { host.sites=host.sites.Where(s=>s && s!=host.office).ToArray(); Object.DestroyImmediate(old); }
        var root=new GameObject("Village office").transform;
        var at=new Vector3(.5f,0,-17);
        var house=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Village/Khata.prefab"),root);
        house.transform.SetPositionAndRotation(at,Quaternion.identity);
        house.transform.localScale=Vector3.one*.72f;
        // The walls of the home are a box of 7 x 2.84 x 4.6. The same house, only smaller.
        var walls=root.gameObject.AddComponent<BoxCollider>();
        walls.center=at+Vector3.up*1.42f*.72f; walls.size=new Vector3(7,2.84f,4.6f)*.72f;
        Physics.SyncTransforms();
        var b=walls.bounds;
        var hole=root.gameObject.AddComponent<NavMeshObstacle>();
        hole.shape=NavMeshObstacleShape.Box; hole.center=new Vector3(b.center.x,1,b.center.z); hole.size=new Vector3(b.size.x,2,b.size.z); hole.carving=true;
        var man=new GameObject("Писар Лука");
        man.transform.SetParent(root,false);
        man.transform.position=new Vector3(at.x+1.9f,0,b.max.z+.85f);
        VillageArt.Wear(man,"Luka");
        var body=man.AddComponent<CapsuleCollider>(); body.center=Vector3.up; body.radius=.38f; body.height=2;
        var own=man.AddComponent<NavMeshObstacle>(); own.shape=NavMeshObstacleShape.Capsule; own.center=Vector3.up; own.radius=.35f; own.height=1; own.carving=true;
        var site=man.AddComponent<WorldSite>(); site.kind=SiteKind.Office;
        site.access=new GameObject("Bench").transform;
        site.access.SetParent(man.transform,false);
        site.access.localPosition=new Vector3(0,0,1.5f);
        host.office=site;
        host.sites=host.sites.Append(site).ToArray();
        Debug.Log("ART office bounds "+b+" clerk "+man.transform.position+" reachable "+NavMesh.SamplePosition(site.access.position,out _,.3f,-1));
        EditorUtility.SetDirty(host);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        SliceAudit.Check();
    }
}
