// Editor-only step for block 22. CHECK COPY: -executeMethod CartArt.Build puts the merchant's cart beside his stall.
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Conclusion.World;

public static class CartArt
{
    const string dir="Assets/Art/Village/";
    public static void Build()
    {
        AssetDatabase.Refresh();
        var mi=(ModelImporter)AssetImporter.GetAtPath(dir+"Cart.fbx");
        mi.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
        mi.importAnimation=mi.importCameras=mi.importLights=mi.importBlendShapes=false;
        mi.animationType=ModelImporterAnimationType.None;
        mi.importTangents=ModelImporterTangents.None;
        mi.SaveAndReimport();
        var look=new GameObject("Cart");
        var body=new GameObject("Body"); body.transform.SetParent(look.transform,false);
        var all=new Bounds(); float pole=1;
        foreach(var src in AssetDatabase.LoadAssetAtPath<GameObject>(dir+"Cart.fbx").GetComponentsInChildren<MeshRenderer>())
        {
            var part=new GameObject(src.name); part.transform.SetParent(body.transform,false);
            part.transform.localRotation=src.transform.localRotation; part.transform.localScale=src.transform.lossyScale;
            part.AddComponent<MeshFilter>().sharedMesh=src.GetComponent<MeshFilter>().sharedMesh;
            var r=part.AddComponent<MeshRenderer>();
            r.sharedMaterials=src.sharedMaterials.Select(m=>AssetDatabase.LoadAssetAtPath<Material>(dir+"Materials/"+m.name.Split(' ','.')[0]+".mat")).ToArray();
            all.Encapsulate(r.bounds);
            if(src.name=="Cart") pole=Mathf.Sign(r.bounds.center.x);
            Debug.Log("ART part "+src.name+" "+r.bounds+" materials "+string.Join(" ",r.sharedMaterials.Select(m=>m?m.name:"MISSING")));
        }
        var box=body.AddComponent<BoxCollider>(); box.center=new(0,.65f,0); box.size=new(2.7f,1.3f,1.8f);
        var shaft=body.AddComponent<BoxCollider>(); shaft.center=new(pole*2.2f,.3f,0); shaft.size=new(1.75f,.6f,.25f);
        var hole=body.AddComponent<NavMeshObstacle>(); hole.shape=NavMeshObstacleShape.Box; hole.center=new(pole*.85f,.65f,0); hole.size=new(4.5f,1.3f,1.8f); hole.carving=true;
        var prefab=PrefabUtility.SaveAsPrefabAsset(look,dir+"Cart.prefab"); Object.DestroyImmediate(look);

        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        var host=Object.FindAnyObjectByType<HamletServer>();
        foreach(var old in Object.FindObjectsByType<Cart>(FindObjectsInactive.Include)) Object.DestroyImmediate(old.gameObject);
        Physics.SyncTransforms();
        var stall=host.trader.transform.position; stall.y=0;
        var sites=Object.FindObjectsByType<WorldSite>().Where(s=>s.access).Select(s=>s.access.position).ToArray();
        var free=new List<(float score,Vector3 at,float turn)>();
        for(float x=stall.x-9;x<=stall.x+9;x+=.5f) for(float z=stall.z-8;z<=stall.z+8;z+=.5f) for(int turn=0;turn<360;turn+=15)
        {
            var at=new Vector3(x,0,z); var q=Quaternion.Euler(0,turn,0); var mid=at+q*new Vector3(pole*.85f,0,0);
            if(Physics.CheckBox(mid+Vector3.up*1.2f,new Vector3(2.5f,.95f,1.15f),q)) continue;
            if(sites.Any(s=>Vector3.Distance(new Vector3(s.x,0,s.z),mid)<3.1f)) continue;
            // On the grass to the right of the stall, the paths behind it and in front of the counter stay open.
            if(mid.x-stall.x<3.4f || Mathf.Abs(mid.z-stall.z)>3) continue;
            if(Vector3.Distance(mid,host.trader.access.position)<4) continue;
            if(!NavMesh.SamplePosition(at,out _,.6f,NavMesh.AllAreas)) continue;
            free.Add((Vector3.Distance(mid,stall)+Mathf.Abs(Mathf.DeltaAngle(turn,75))*.012f,at,turn));
        }
        foreach(var f in free.OrderBy(f=>f.score).Take(200).Where((_,i)=>i%25==0)) Debug.Log("ART free "+f);
        var best=free.OrderBy(f=>f.score).First();
        var cart=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);
        cart.name="Merchant cart"; cart.transform.SetParent(host.trader.transform.root==host.trader.transform?null:GameObject.Find("Market & grove")?.transform,true);
        cart.transform.SetPositionAndRotation(best.at,Quaternion.Euler(0,best.turn,0));
        var c=cart.AddComponent<Cart>(); c.host=host; c.body=cart.transform.Find("Body").gameObject;
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        Debug.Log("ART cart at "+best+" of "+free.Count+" stall "+stall+" counter "+host.trader.access.position);
        // Four pictures for a look at the place.
        var eye=new GameObject("eye").AddComponent<Camera>(); eye.fieldOfView=50; var rt=new RenderTexture(960,540,24); eye.targetTexture=rt;
        eye.Render();
        for(int i=0;i<2;i++)
        {
            var from=i==0?host.trader.access.position+new Vector3(-2.5f,2.4f,-5.5f):best.at+new Vector3(3.5f,3.4f,-6);
            eye.transform.position=from; eye.transform.LookAt((stall+best.at)/2+Vector3.up*.8f); eye.Render(); RenderTexture.active=rt;
            var t=new Texture2D(960,540); t.ReadPixels(new Rect(0,0,960,540),0,0); System.IO.File.WriteAllBytes("D:/CONCLUSION/Checks/Shots/cart-"+i+".png",t.EncodeToPNG());
        }
    }
}
