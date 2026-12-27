using System;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.AI.Navigation;
using Conclusion.World;
using UnityEngine.AI;
using Object=UnityEngine.Object;

public static class BuildMarket
{
    const string Kit="Assets/ThirdParty/KayKit/";
    const string Data="Assets/Configs/";
    static Material atlas;
    static Transform root;
    static T Asset<T>(string file,T value) where T:Object
    {
        if(AssetDatabase.LoadAssetAtPath<T>(file) is T existing) return existing;
        AssetDatabase.CreateAsset(value,file);
        return value;
    }
    static Transform Model(string key,float x,float y,float z,float width,float angle=0, bool solid=false)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Kit+key+".fbx");
        if(!prefab) throw new Exception(key);
        var pivot=new GameObject(key).transform;
        pivot.SetParent(root,false);
        var obj=Object.Instantiate(prefab,pivot,false);
        var renderers=obj.GetComponentsInChildren<Renderer>();
        var box=renderers[0].bounds;
        foreach(var r in renderers)
        {
            box.Encapsulate(r.bounds);
            var mats=r.sharedMaterials;
            for(int i=0;i<mats.Length;i++) mats[i]=atlas;
            r.sharedMaterials=mats;
        }
        float scale=width/Mathf.Max(box.size.x,box.size.z);
        obj.transform.position-=new Vector3(box.center.x,box.min.y,box.center.z);
        pivot.localScale=Vector3.one*scale;
        pivot.position=new Vector3(x,y,z);
        pivot.rotation=Quaternion.Euler(0,angle,0);
        if(solid)
        {
            var c=pivot.gameObject.AddComponent<BoxCollider>();
            c.size=box.size;
            c.center=Vector3.up*box.size.y*.5f;
        }
        return pivot;
    }
    static AudioClip Clip(string name)=>AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ThirdParty/Kenney/"+name+"_001.wav");

    public static void Build()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        var host=Object.FindAnyObjectByType<HamletServer>();
        if(host.trader) throw new Exception("Market already placed");
        var surface=Object.FindAnyObjectByType<NavMeshSurface>();
        root=new GameObject("Market & grove").transform;
        root.SetParent(surface.transform,false);
        var material=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Kit+"hexagons_medieval.png");
        material.SetFloat("_Smoothness",.06f);
        atlas=Asset("Assets/Hamlet/KayAtlas.mat",material);

        Model("building_market_green",6,0,.65f,5.1f,0,true);
        var vendor=Object.Instantiate(host.player.GetComponent<VillagerPose>().figure.gameObject,root);
        vendor.name="Купець Микита";
        vendor.transform.position=new Vector3(6,0,-1.98f);
        vendor.transform.rotation=Quaternion.Euler(0,195,0);
        var coat=AssetDatabase.LoadAssetAtPath<Material>("Assets/Hamlet/71402A.mat");
        vendor.transform.Find("Coat").GetComponent<Renderer>().sharedMaterial=coat;
        vendor.transform.Find("Crown").GetComponent<Renderer>().sharedMaterial=coat;
        var body=vendor.AddComponent<CapsuleCollider>();
        body.center=Vector3.up;
        body.radius=.38f;
        body.height=2;
        var trader=host.trader=vendor.AddComponent<WorldSite>();
        trader.kind=SiteKind.Merchant;
        trader.access=new GameObject("Counter").transform;
        trader.access.SetParent(vendor.transform,false);
        trader.access.position=new Vector3(5.85f,0,-3.45f);
        Model("crate_open",5,0,-2.16f,1.04f,11,true);
        Model("sack",4.1f,0,-2.25f,.76f,-10,true);
        Model("sack",4.4f,0,-2.74f,.58f,34);
        Model("barrel",7.12f,0,-2.05f,.85f,12,true);
        Model("crate_A_big",7.96f,0,-2.41f,.84f,4,true);
        Model("bucket_arrows",7.95f,.84f,-2.42f,.5f);
        Model("bucket_water",9.1f,0,5.1f,.58f,0,true);
        Model("resource_lumber",13.65f,0,4.3f,1.85f,0,true);
        Model("resource_stone",8.6f,0,-12.47f,1.35f,0,true);
        Model("wheelbarrow",-6.6f,0,5.8f,1.78f,40,true);
        Model("tent",16,0,12,4.7f,30,true);
        for(int i=0;i<5;i++)
        {
            Model("waterlily_A",13+i*.7f,.1f,-4.5f-Mathf.Sin(3*i)*2,.66f,i*73);
            Model("waterplant_A",11+i*.84f,.053f,-7.65f-.23f*i,.85f,15*i);
            Model("rock_single_B",-20+i*3,0,-18,1.55f,60*i,true);
        }
        for(int i=0;i<8;i++)
        {
            Model("tree_single_A",-19+i*5.4f,0,14.4f,3.8f,26*i);
            Model("tree_single_B",i<4?-19:20,0,-10+(i%4)*5.5f,3.65f,34*i);
        }

        host.marketConfig=Asset(Data+"Market.asset",ScriptableObject.CreateInstance<MarketConfig>());
        var fast=Object.Instantiate(host.farm);
        fast.normal=10;
        fast.fast=60;
        fast.faster=100;
        fast.wait=180;
        fast.growHours=8;
        fast.sowHours=fast.harvestHours=1;
        fast.oreRate=fast.mineralRate=2;
        fast.snareRate=1;
        host.farm=Asset(Data+"QuickFarm.asset",fast);
        var needs=Object.Instantiate(host.needsConfig);
        needs.EnergySleepRecovery=30;
        host.needsConfig=Asset(Data+"NPC/QuickNeeds.asset",needs);
        host.multiplier=fast.fast;
        host.berryRate=3;
        host.walk=4.8f;
        host.sprint=8.2f;
        foreach(var r in host.family)
        {
            var a=r.GetComponent<NavMeshAgent>();
            a.speed=3.9f;
            a.acceleration=20;
        }
        var view=host.player.GetComponent<PlayerView>();
        view.effects=view.gameObject.AddComponent<AudioSource>();
        view.effects.playOnAwake=false;
        view.effects.volume=.32f;
        view.openSound=Clip("select");
        view.clickSound=Clip("click");
        view.errorSound=Clip("error");
        view.tradeSound=Clip("confirmation");
        view.gatherSound=Clip("drop");
        host.sites=Object.FindObjectsByType<WorldSite>();
        Physics.SyncTransforms();
        surface.BuildNavMesh();
        AssetDatabase.CreateAsset(surface.navMeshData,"Assets/Hamlet/HamletNav.asset");
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        SliceAudit.Check();
    }
}
