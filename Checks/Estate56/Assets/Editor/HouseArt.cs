// Block 27: the house one can enter, its furniture, sitting people. CHECK COPY only.
// -executeMethod HouseArt.Build (models, prefabs, icons, configs, animator), then HouseArt.Scene (the homestead of MainWorld and its navigation).
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
using Conclusion.World;
using Object=UnityEngine.Object;

public static class HouseArt
{
    const string Village="Assets/Art/Village/", Dir="Assets/Art/Characters/", Source="D:/CONCLUSION/Tools/Characters/out/";
    static Dictionary<string,MeshRenderer> kit;

    static GameObject Part(string name,Transform parent)
    {
        var src=kit[name];
        var g=new GameObject(name);
        g.transform.SetParent(parent,false);
        g.transform.localRotation=src.transform.localRotation;
        g.transform.localScale=src.transform.lossyScale;
        g.AddComponent<MeshFilter>().sharedMesh=src.GetComponent<MeshFilter>().sharedMesh;
        g.AddComponent<MeshRenderer>().sharedMaterials=src.sharedMaterials.Select(m=>Homestead.Paint(m.name.Split(' ')[0])).ToArray();
        return g;
    }
    static Transform Shell(Transform root)
    {
        var s=new GameObject("Shell").transform;
        s.SetParent(root,false);
        s.localRotation=Quaternion.Euler(0,180,0);
        return s;
    }

    static GameObject BuildHouse()
    {
        var root=new GameObject("House");
        var h=root.AddComponent<House>();
        root.AddComponent<NavMeshModifier>().ignoreFromBuild=true;
        var shell=Shell(root.transform);
        Part("House_Floor",shell);
        h.cover=new[]{Part("House_Roof",shell),Part("House_Porch",shell)};
        // The kit draws the house from behind the camera of Unity: its left is our left again after the half turn.
        var names=new[]{"Front","Back","Left","Right"};
        h.walls=names.Select(n=>Part("House_"+n,shell).transform).ToArray();
        h.stubs=names.Select(n=>Part("House_"+n+"Low",shell).transform).ToArray();
        for(int i=0;i<4;i++) h.stubs[i].gameObject.SetActive(false);
        // Which end wall is which is read off the meshes.
        if(h.walls[2].GetComponent<Renderer>().bounds.center.x>0) { (h.walls[2],h.walls[3])=(h.walls[3],h.walls[2]); (h.stubs[2],h.stubs[3])=(h.stubs[3],h.stubs[2]); }
        var hinge=new GameObject("Hinge").transform;
        hinge.SetParent(shell,false);
        hinge.localPosition=new Vector3(.62f,0,2.80f);
        Part("House_Door",hinge);
        h.door=hinge;
        foreach(var w in h.walls) Debug.Log("ART wall "+w.name+" "+w.GetComponent<Renderer>().bounds);
        Debug.Log("ART door "+hinge.GetComponentInChildren<Renderer>().bounds+" roof "+h.cover[0].GetComponent<Renderer>().bounds);
        var saved=PrefabUtility.SaveAsPrefabAsset(root,Village+"House.prefab");
        Object.DestroyImmediate(root);
        return saved;
    }
    static (GameObject look,Vector3 size,Vector3 shift) Furniture(string name)
    {
        var root=new GameObject(name);
        var r=Part(name,Shell(root.transform)).GetComponent<Renderer>();
        var lod=root.AddComponent<LODGroup>();
        lod.SetLODs(new[]{new LOD(.012f,new[]{r})});
        lod.RecalculateBounds();
        var b=r.bounds;
        var saved=PrefabUtility.SaveAsPrefabAsset(root,Village+"Home_"+name+".prefab");
        Object.DestroyImmediate(root);
        Debug.Log("ART furniture "+name+" "+b.size+" from "+b.center);
        return (saved,new Vector3(Mathf.Round(b.size.x*100)/100,Mathf.Round(b.size.y*100)/100,Mathf.Round(b.size.z*100)/100),new Vector3(-b.center.x,.032f,-b.center.z));
    }

    public static void Build()
    {
        File.Copy(Source+"House.fbx",Village+"House.fbx",true);
        File.Copy(Source+"Sits.fbx",Dir+"Sits.fbx",true);
        AssetDatabase.Refresh();
        var mi=(ModelImporter)AssetImporter.GetAtPath(Village+"House.fbx");
        mi.animationType=ModelImporterAnimationType.None;
        mi.importNormals=ModelImporterNormals.Import;
        mi.importTangents=ModelImporterTangents.None;
        mi.importCameras=mi.importLights=false;
        // The scaffold of a new building cuts the meshes into parts.
        mi.isReadable=true;
        mi.SaveAndReimport();
        Homestead.Colors(Source+"house.json");
        kit=AssetDatabase.LoadAssetAtPath<GameObject>(Village+"House.fbx").GetComponentsInChildren<MeshRenderer>(true).ToDictionary(r=>r.name);
        Debug.Log("ART kit "+string.Join(" ",kit.Keys));
        var house=BuildHouse();
        var list=new List<Buildable>{new(){id="House",icon="b_House",name="Хата",note="Свої стіни й двері. Усередині можна спати, обідати й ставити меблі",first=Item.Wood,a=80,second=Item.Stone,b=30,hours=10,
            look=house,shift=new(0,0,.68f),size=new(8.6f,4.4f,7.3f),lotOnly=true,most=1}};
        void Add(string id,string model,string name,string note,Item first,int a,Item second,int b,float hours,int comfort,int most,System.Action<Buildable> more=null)
        {
            var (look,size,shift)=Furniture(model);
            var x=new Buildable{id=id,icon="b_"+id,name=name,note=note,first=first,a=a,second=second,b=b,hours=hours,look=look,size=size,shift=shift,comfort=comfort,most=most,spot=Spot.Room};
            more?.Invoke(x);
            list.Add(x);
        }
        Add("Hearth","Hearth","Домашня піч","Пече хліб удома, гріє й світить",Item.Stone,25,Item.Wood,5,2,22,1,x=>{ x.station=true; x.kind=SiteKind.Oven; x.access=1.35f; x.glow=6.5f; });
        Add("Table","Table","Стіл","Поставте поруч лаву й обідайте: ситі працюють швидше",Item.Board,5,Item.Count,0,.6f,12,2);
        Add("Seat","Bench","Лава","Тут можна сісти. Відпочинок удома додає сил",Item.Board,3,Item.Count,0,.4f,8,6,x=>{ x.station=true; x.kind=SiteKind.Seat; x.access=.62f; });
        Add("Cupboard","Cupboard","Мисник","Посуд на видноті. Ще 15 місць для речей",Item.Board,8,Item.Count,0,.8f,10,2,x=>{ x.station=true; x.kind=SiteKind.Pantry; x.access=.95f; x.slots=15; });
        Add("Trunk","Trunk","Мальована скриня","Ще 25 місць для речей",Item.Board,6,Item.Ingot,1,.8f,8,3,x=>{ x.station=true; x.kind=SiteKind.Pantry; x.access=1.0f; x.slots=25; });
        Add("Rug","Rug","Килим","Лягає на підлогу, на нього можна ставити меблі",Item.Leather,2,Item.Count,0,.5f,12,3,x=>x.flat=true);
        Add("Pelt","Pelt","Шкура на підлогу","М’яко під ногами",Item.Hide,3,Item.Count,0,.3f,8,3,x=>x.flat=true);
        Add("Candle","Candle","Свічник","Світить темного вечора",Item.Ingot,1,Item.Hide,1,.3f,8,4,x=>x.glow=5.5f);
        Add("Vase","Vase","Квіти в глеку","Просто гарно",Item.Stone,3,Item.Count,0,.2f,5,4);
        Add("Rack","Rack","Стійка для зброї","Шаблі й лук на своєму місці",Item.Board,3,Item.Ingot,1,.4f,6,2);
        Add("Corner","Corner","Покуть","Ікона, рушник і свіжий хліб",Item.Board,4,Item.Leather,1,.5f,10,1);
        foreach(var x in list) BuildArt.Icon(x.icon);
        foreach(var id in AssetDatabase.FindAssets("t:FarmConfig"))
        {
            var c=AssetDatabase.LoadAssetAtPath<FarmConfig>(AssetDatabase.GUIDToAssetPath(id));
            var kept=c.build.list.Where(b=>!list.Exists(x=>x.id==b.id)).ToArray();
            foreach(var b in kept) if(b.id is "Bed" or "Bench" or "Chest") { b.spot=Spot.Anywhere; b.comfort=b.id=="Bed"?8:0; }
            var bed=kept.FirstOrDefault(b=>b.id=="Bed");
            if(bed!=null) { bed.note="Лягайте відпочити або спати до ранку. Родині теж потрібні ліжка"; bed.most=6; }
            c.build.list=list.Take(1).Concat(kept).Concat(list.Skip(1)).ToArray();
            c.comfort=new ComfortRules();
            EditorUtility.SetDirty(c);
            Debug.Log("ART builds "+c.name+" "+string.Join(" ",c.build.list.Select(b=>b.id+(b.look?"":"?")+b.size)));
        }
        Sits();
        AssetDatabase.SaveAssets();
    }

    static void Sits()
    {
        var path=Dir+"Sits.fbx";
        var mi=(ModelImporter)AssetImporter.GetAtPath(path);
        // Without meshes Unity would fold the armature into the root, and the hips would be hundreds of metres away.
        mi.preserveHierarchy=true;
        mi.animationType=ModelImporterAnimationType.Human;
        mi.avatarSetup=ModelImporterAvatarSetup.CopyFromOther;
        mi.sourceAvatar=AssetDatabase.LoadAllAssetsAtPath(Dir+"Villager.fbx").OfType<Avatar>().First();
        mi.materialImportMode=ModelImporterMaterialImportMode.None;
        mi.importCameras=mi.importLights=mi.importBlendShapes=false;
        mi.animationCompression=ModelImporterAnimationCompression.Off;
        var clips=mi.defaultClipAnimations;
        foreach(var c in clips)
        {
            c.name=c.takeName.Split('|').Last();
            c.loopTime=true;
            c.lockRootRotation=c.lockRootHeightY=c.lockRootPositionXZ=true;
            c.keepOriginalOrientation=c.keepOriginalPositionY=c.keepOriginalPositionXZ=true;
        }
        mi.clipAnimations=clips;
        mi.SaveAndReimport();
        var moves=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__")).ToArray();
        Debug.Log("ART sits "+string.Join(", ",moves.Select(c=>c.name+" "+c.length+" human "+c.isHumanMotion)));
        var ac=AssetDatabase.LoadAssetAtPath<AnimatorController>(Dir+"Villager.controller");
        var sm=ac.layers[0].stateMachine;
        foreach(var m in new[]{VillagerPose.Motion.Sit,VillagerPose.Motion.Dine})
        {
            foreach(var old in sm.states.Where(s=>s.state.name==m.ToString()).ToArray()) sm.RemoveState(old.state);
            var state=sm.AddState(m.ToString());
            state.motion=moves.First(c=>c.name==m.ToString());
            var t=sm.AddAnyStateTransition(state);
            t.AddCondition(AnimatorConditionMode.Equals,(int)m,"Act");
            t.canTransitionToSelf=false; t.hasExitTime=false; t.hasFixedDuration=true; t.duration=.22f;
        }
        EditorUtility.SetDirty(ac);
        Debug.Log("ART states "+string.Join(", ",sm.states.Select(s=>s.state.name)));
    }

    // The grass of the old yard is one mesh. What would grow through the floor is taken out of it.
    public static void Mow()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        int cut=0;
        foreach(var f in GameObject.Find("Grass & flowers").GetComponentsInChildren<MeshFilter>())
        {
            // The mesh of a model cannot be changed, only a copy of it.
            var m=Object.Instantiate(f.sharedMesh);
            m.name=f.name;
            var v=m.vertices;
            bool any=false;
            for(int s=0;s<m.subMeshCount;s++)
            {
                var old=m.GetTriangles(s);
                var left=new List<int>();
                for(int i=0;i<old.Length;i+=3)
                {
                    var c=f.transform.TransformPoint((v[old[i]]+v[old[i+1]]+v[old[i+2]])/3);
                    if(Mathf.Abs(c.x)<4.45f && Mathf.Abs(c.z-10.5f)<3.1f) { cut++; any=true; continue; }
                    left.Add(old[i]); left.Add(old[i+1]); left.Add(old[i+2]);
                }
                if(left.Count<old.Length) m.SetTriangles(left,s,false);
            }
            if(!any) continue;
            AssetDatabase.CreateAsset(m,Village+f.name+".asset");
            f.sharedMesh=m;
            EditorUtility.SetDirty(f);
            Debug.Log("ART mown "+f.name+" "+AssetDatabase.GetAssetPath(m));
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("ART triangles "+cut);
    }

    // The first bake of block 27 forgot the trees.
    public static void Rebake()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        BuildWorld.Bake(Object.FindAnyObjectByType<NavMeshSurface>().transform,Object.FindAnyObjectByType<Forest>());
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    public static void Scene()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        var host=Object.FindFirstObjectByType<HamletServer>();
        var gone=host.sites.Where(s=>s && s.kind==SiteKind.Bed && s.name.StartsWith("Bed")).ToArray();
        Debug.Log("ART beds "+string.Join(",",gone.Select(s=>s.name)));
        host.sites=host.sites.Where(s=>s && !gone.Contains(s)).ToArray();
        foreach(var s in gone) Object.DestroyImmediate(s.gameObject);
        var yard=GameObject.Find("Homestead").transform;
        foreach(Transform c in yard.Cast<Transform>().ToArray()) { Debug.Log("ART old "+c.name); Object.DestroyImmediate(c.gameObject); }
        var house=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Village+"House.prefab"),yard);
        house.transform.SetPositionAndRotation(new Vector3(0,0,10.5f),Quaternion.identity);
        house.GetComponent<House>().standing=true;
        // The birches behind the old back wall make room for the longer one.
        foreach(var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if(t && t.name.StartsWith("Tree_Birch") && Mathf.Abs(t.position.x)<4 && t.position.z is >13 and <15 && (!t.parent || !t.parent.name.StartsWith("Tree_Birch"))) { t.position+=new Vector3(Mathf.Sign(t.position.x)*.4f,0,1.6f); Debug.Log("ART birch "+t.position); }
        foreach(var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            var p=t.position;
            if(Mathf.Abs(p.x)<4.6f && p.z>6.2f && p.z<13.6f && !t.IsChildOf(yard) && t.childCount==0) Debug.Log("ART in the way "+t.parent?.name+"/"+t.name+" "+p);
        }
        // Agents wake up in Spawn, after the navigation has been loaded.
        int n=0;
        foreach(var a in Object.FindObjectsByType<NavMeshAgent>(FindObjectsInactive.Include,FindObjectsSortMode.None)) { a.enabled=false; n++; EditorUtility.SetDirty(a); }
        var path=AssetDatabase.GetAssetPath(host.kinsman);
        var kin=PrefabUtility.LoadPrefabContents(path);
        kin.GetComponent<NavMeshAgent>().enabled=false;
        PrefabUtility.SaveAsPrefabAsset(kin,path);
        PrefabUtility.UnloadPrefabContents(kin);
        Debug.Log("ART agents "+n+" and "+path);
        BuildWorld.Bake(Object.FindAnyObjectByType<NavMeshSurface>().transform,Object.FindAnyObjectByType<Forest>());
        EditorUtility.SetDirty(host);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        bool Walk(Vector3 p)=>NavMesh.SamplePosition(p,out var hit,.4f,NavMesh.AllAreas);
        Debug.Log("ART nav inside "+Walk(new Vector3(0,0,10.5f))+" porch "+Walk(new Vector3(0,0,7))+" yard "+Walk(new Vector3(0,0,4)));
    }
}
