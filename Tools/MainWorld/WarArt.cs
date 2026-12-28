// Block 35: three guarded posts on the roads and the soldiers of both sides. CHECK COPY only.
// -executeMethod FolkArt.WarBuild (models, prefabs), then FolkArt.WarScene (MainWorld: posts, sixteen soldiers, navigation). It runs after VenueHands.
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Conclusion.World;
using Object=UnityEngine.Object;

public static partial class FolkArt
{
    public static void WarBuild()
    {
        var mi=Import(Source+"War.fbx",Yard+"War.fbx");
        mi.animationType=ModelImporterAnimationType.None;
        mi.importNormals=ModelImporterNormals.Import;
        mi.importTangents=ModelImporterTangents.None;
        mi.importCameras=mi.importLights=false;
        mi.isReadable=true;
        mi.SaveAndReimport();
        Homestead.Colors(Source+"war.json");
        kit=AssetDatabase.LoadAssetAtPath<GameObject>(Yard+"War.fbx").GetComponentsInChildren<MeshRenderer>(true).ToDictionary(r=>r.name);
        (Vector3,Vector3) B(float x,float y,float z,float w,float h,float d)=>(new Vector3(x,y,z),new Vector3(w,h,d));
        Prop("Mast",.14f,.006f,B(0,1.5f,0,.5f,3,.5f));
        Prop("FlagHost",.05f,.003f);
        Prop("FlagCrown",.05f,.003f);
        Prop("FlagFree",.05f,.003f);
        Prop("Cheval",.10f,.010f,B(0,.6f,0,3.2f,1.2f,.9f));
        Prop("Gabions",.10f,.010f,B(0,.55f,0,2.9f,1.1f,1.1f));
        Prop("Watch",.18f,.008f,B(-1.05f,1.3f,-1.05f,.25f,2.6f,.25f),B(1.05f,1.3f,-1.05f,.25f,2.6f,.25f),B(-1.05f,1.3f,1.05f,.25f,2.6f,.25f),B(1.05f,1.3f,1.05f,.25f,2.6f,.25f),B(0,2.55f,0,2.4f,.14f,2.4f));
        BuildArt.Icon("a_Flag");
        AssetDatabase.SaveAssets();
        Debug.Log("ART war built");
    }

    public static void WarScene()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        host=Object.FindAnyObjectByType<HamletServer>();
        var hamlet=GameObject.Find("Sloboda 1648").transform;
        if(hamlet.Find("Posts") is {} old) Object.DestroyImmediate(old.gameObject);
        if(GameObject.Find("Soldiers") is {} men) Object.DestroyImmediate(men);
        host.wild=host.wild.Where(p=>p).ToArray();
        var all=new GameObject("Posts").transform;
        all.SetParent(hamlet,false);
        var rules=new WarRules();
        var land=host.land;
        land.places=land.places.Where(p=>!rules.posts.Any(x=>x.name==p.name)).Concat(rules.posts.Select(p=>new Lands.Place{name=p.name,at=p.at,radius=15,chart=false})).ToArray();
        EditorUtility.SetDirty(land);
        foreach(var p in rules.posts) if(p.id!="Court") Fort(p,all); // The court has its own step, CourtScene.

        // The banners of the communities appear in the game itself.
        var poles=all.gameObject.AddComponent<Banners>();
        poles.host=host;
        poles.mast=AssetDatabase.LoadAssetAtPath<GameObject>(Yard+"Mast.prefab");
        poles.cloth=AssetDatabase.LoadAssetAtPath<GameObject>(Yard+"FlagFree.prefab");

        var pack=new GameObject("Soldiers").transform;
        var weapons=new[]{Item.Sabre,Item.Sabre,Item.Bow,Item.Axe,Item.Sabre,Item.Bow,Item.Axe,Item.Sabre};
        foreach(Side side in Enum.GetValues(typeof(Side)))
            for(int i=0;i<weapons.Length;i++)
            {
                // The first guard wears blue, as the haiduks do, so he is left out.
                string look=side==Side.Free?"Folk_"+new[]{"Carter","Miller","Potter","Weaver","Beekeeper","Stores","KeeperMan","Smith"}[i]:side==Side.Host?"Folk_Guard"+new[]{2,3,4}[i%3]:"Folk_Haiduk"+(i%4+1);
                var at=(side==Side.Free?new Vector2(rules.muster[0].x-7,rules.muster[0].y+7):rules.muster[(int)side])+new Vector2((i%4-1.5f)*1.4f,i/4*1.4f);
                Enlist<Trooper>((side==Side.Free?"Guard ":side==Side.Host?"Cossack ":"Haiduk ")+(i+1),side,look,weapons[i],at,30+i*4,pack);
            }
        EditorUtility.SetDirty(host);
        Physics.SyncTransforms();
        BuildWorld.Bake(hamlet,Object.FindAnyObjectByType<Forest>());
        // Everybody can come to the flag and to the places of the guards.
        foreach(var p in rules.posts)
            foreach(var m in rules.muster)
            {
                var path=new NavMeshPath();
                bool ok=NavMesh.SamplePosition(Rest(m.x,m.y),out var a,3,NavMesh.AllAreas) & NavMesh.SamplePosition(Rest(p.at.x,p.at.y),out var b,3,NavMesh.AllAreas);
                NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path);
                Debug.Log($"ART post {p.id} from {m} {ok} {path.status} gap {Vector3.Distance(b.position,Rest(p.at.x,p.at.y)):F2}");
            }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"ART war wild {host.wild.Length} tris {all.GetComponentsInChildren<MeshFilter>().Where(m=>!m.name.EndsWith("_far")).Sum(m=>m.sharedMesh.triangles.Length/3)}");
    }
    static void Fort(Outpost p,Transform all)
    {
        place=new GameObject(p.id).transform;
        place.SetParent(all,false);
        place.SetPositionAndRotation(Rest(p.at.x,p.at.y),Quaternion.Euler(0,p.turn,0));
        // Metres to the right of the flag and to its front, and the turn of the thing itself.
        GameObject On(string what,float x,float z,float yaw,bool lean=false,float a=1,float b=.4f)
        {
            var w=place.TransformPoint(new Vector3(x,0,z));
            var g=Put(what,w.x,w.z,p.turn+yaw);
            if(lean) Lean(g,a,b);
            return g;
        }
        var mast=On("Mast",0,0,0).transform;
        var view=mast.gameObject.AddComponent<PostView>();
        view.host=host; view.id=p.id;
        view.flags=new[]{"FlagHost","FlagCrown","FlagFree"}.Select(n=>{ var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Yard+n+".prefab"),mast); g.transform.localPosition=Vector3.up*view.top; return g.transform; }).ToArray();
        for(int i=0;i<3;i++) view.flags[i].gameObject.SetActive(i==(int)p.side);
        // The front is closed by stakes and baskets, with a passage in the middle.
        On("Cheval",-4.3f,8.4f,8,true,1.4f,.5f); On("Cheval",4.3f,8.4f,-8,true,1.4f,.5f);
        On("Cheval",-8.2f,4.6f,62,true,1.4f,.5f); // The way to the ford itself stays free.
        if(p.id!="Ford") On("Cheval",8.2f,4.6f,-62,true,1.4f,.5f);
        On("Gabions",-3.4f,6.3f,0,true,1.2f,.4f); On("Gabions",3.4f,6.3f,0,true,1.2f,.4f);
        On("Watch",6.4f,-4.6f,0);
        On("Campfire",-3.6f,-3.4f,0);
        On("LogSeat",-3.6f,-5.7f,180,true,.9f,.2f); On("LogSeat",-5.9f,-3.4f,270,true,.9f,.2f);
        if(p.id=="Court") return; // The towers and the gate stand there.
        On("Tent",-6.4f,-8.2f,24,true,1.4f,1.6f);
        On("Kegs",1.6f,-6.6f,170,true,.7f,.3f);
        On("ArmsRack",2.9f,-2.6f,-70,true,.8f,.3f);
    }
    static T Enlist<T>(string name,Side side,string look,Item weapon,Vector2 at,int rank,Transform pack) where T:Trooper
    {
        var hands=host.player.GetComponent<HandView>();
        var like=host.wild.OfType<Bandit>().First(b=>b is not Trooper);
        var g=new GameObject(name);
        g.transform.SetParent(pack,false);
        if(!NavMesh.SamplePosition(Rest(at.x,at.y),out var hit,4,NavMesh.AllAreas)) throw new Exception("No ground "+at);
        g.transform.position=hit.position;
        EditorUtility.CopySerialized(like.GetComponent<NavMeshAgent>(),g.AddComponent<NavMeshAgent>());
        g.GetComponent<NavMeshAgent>().avoidancePriority=rank;
        var t=g.AddComponent<T>();
        t.weapon=weapon; t.side=side; t.called=side==Side.Free?"Вартовий":side==Side.Host?"Козак":"Гайдук";
        VillageArt.Wear(g,look);
        var h=g.AddComponent<HandView>();
        EditorUtility.CopySerialized(hands,h);
        h.pose=g.GetComponent<VillagerPose>(); h.smoke=null;
        var s=g.AddComponent<AudioSource>();
        EditorUtility.CopySerialized(like.GetComponent<AudioSource>(),s);
        var v=g.AddComponent<VillagerSound>(); v.kit=like.GetComponent<VillagerSound>().kit; v.source=s;
        host.wild=host.wild.Append(t).ToArray();
        return t;
    }
}
