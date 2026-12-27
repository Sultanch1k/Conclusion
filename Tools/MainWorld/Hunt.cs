// Editor-only step for block 5. Run in a CHECK COPY: -executeMethod Hunt.Probe (prints free ground), then Hunt.Build
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.AI;
using Conclusion.World;
using Object=UnityEngine.Object;

public static class Hunt
{
    const string Fauna="Assets/Art/Fauna/", Snd="Assets/Art/Sounds/", Out="D:/CONCLUSION/Tools/Characters/out/";
    const string MainScene="Assets/Scenes/MainWorld.unity";
    static JObject info;
    static Dictionary<string,MeshRenderer> kit;
    static Material Paint(string surface)
    {
        var path=Fauna+"Materials/"+surface+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m) { m=new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m,path); }
        m.enableInstancing=true;
        ColorUtility.TryParseHtmlString("#"+(string)info["colors"][surface],out var c);
        m.SetColor("_BaseColor",c);
        m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Characters/VillagerRamp.png"));
        m.SetFloat("_Smoothness",surface switch{"EyeDark"=>.85f,"Amber"=>.8f,"Tip"=>.45f,"Tusk"=>.4f,_=>.1f});
        m.SetFloat("_Metallic",surface=="Tip"?.4f:0);
        EditorUtility.SetDirty(m);
        return m;
    }

    // An empty joint with the mesh below it, so that animation never fights the import rotation.
    static Transform Part(string mesh,Transform parent,Vector3 at,string name)
    {
        var src=kit[mesh];
        var joint=new GameObject(name).transform;
        joint.SetParent(parent,false);
        joint.localPosition=at;
        var g=new GameObject(mesh);
        g.transform.SetParent(joint,false);
        g.transform.localRotation=src.transform.localRotation;
        g.transform.localScale=src.transform.lossyScale;
        g.AddComponent<MeshFilter>().sharedMesh=src.GetComponent<MeshFilter>().sharedMesh;
        g.AddComponent<MeshRenderer>().sharedMaterials=src.sharedMaterials.Select(m=>Paint(m.name.Split(' ')[0])).ToArray();
        return joint;
    }

    static Vector3 Joint(string n) { var a=(JArray)info["joints"][n]; return new Vector3(0,(float)a[2],-(float)a[1]); }

    internal static Prey Animal(string n,bool wolf,SoundKit sounds)
    {
        var root=new GameObject(n);
        var agent=root.AddComponent<NavMeshAgent>();
        agent.radius=.3f; agent.height=1; agent.acceleration=18; agent.angularSpeed=400; agent.stoppingDistance=.3f;
        agent.obstacleAvoidanceType=ObstacleAvoidanceType.LowQualityObstacleAvoidance;
        var prey=root.AddComponent<Prey>();
        prey.wolf=wolf;
        var s=root.AddComponent<AudioSource>();
        s.playOnAwake=false; s.spatialBlend=1; s.dopplerLevel=0; s.rolloffMode=AudioRolloffMode.Linear; s.minDistance=5; s.maxDistance=30;
        var pose=root.AddComponent<PreyPose>();
        pose.prey=prey; pose.source=s; pose.kit=sounds;
        pose.model=new GameObject("Model").transform;
        pose.model.SetParent(root.transform,false);
        var core=Joint(n+"_Body");
        pose.body=Part(n+"_Body",pose.model,core,"Body");
        pose.head=Part(n+"_Head",pose.body,Joint(n+"_Head")-core,"Head");
        pose.tail=Part(n+"_Tail",pose.body,Joint(n+"_Tail")-core,"Tail");
        pose.thighs=new Transform[4];
        pose.shins=new Transform[4];
        for(int i=0;i<4;i++)
        {
            string leg=n+(i<2?"_Fore":"_Hind");
            float x=(n=="Bear"?i<2?.19f:.18f:n=="Deer"?.068f:wolf?i<2?.085f:.08f:i<2?.14f:.125f)*(i%2==0?-1:1);
            var hip=Joint(leg); var knee=Joint(leg+"Shin");
            pose.thighs[i]=Part(leg,pose.model,hip+Vector3.right*x,(i<2?"Fore ":"Hind ")+(i%2==0?"left":"right"));
            pose.shins[i]=Part(leg+"Shin",pose.thighs[i],knee-hip,"Shin");
        }
        if(n=="Bear") { prey.bear=true; agent.radius=.45f; }
        pose.stride=n=="Bear"?1.7f:n=="Deer"?1.8f:wolf?1.5f:1.25f;
        pose.bow=wolf?48:n=="Deer"?84:34;
        if(n=="Deer")
        {
            prey.deer=true; agent.radius=.5f; agent.acceleration=26; agent.angularSpeed=520;
            pose.dip=.13f; pose.leap=.17f; pose.fold=58; pose.swing=34;
            // Only bucks keep them, see HerdArt.
            Part("Deer_Antlers",pose.head,Vector3.zero,"Antlers");
        }
        var saved=PrefabUtility.SaveAsPrefabAsset(root,Fauna+n+".prefab");
        Object.DestroyImmediate(root);
        return saved.GetComponent<Prey>();
    }

    public static void Probe()
    {
        EditorSceneManager.OpenScene(MainScene);
        var host=Object.FindAnyObjectByType<HamletServer>();
        foreach(var s in host.sites) Debug.Log($"ART site {s.name} {s.kind} {s.access.position:F1}");
        var path=new NavMeshPath();
        for(int z=28;z>=-28;z-=2)
        {
            var line="";
            for(int x=-30;x<=30;x+=2)
            {
                var p=new Vector3(x,0,z);
                bool ok=NavMesh.SamplePosition(p,out var hit,.6f,NavMesh.AllAreas) && NavMesh.CalculatePath(host.player.transform.position,hit.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete;
                line+=ok?host.sites.Any(s=>(s.access.position-p).magnitude<5)?"s":"o":".";
            }
            Debug.Log($"ART row {100-z:000} z={z,3} {line}");
        }
    }

    // Block 10 reads the model again and adds one animal without touching the others.
    public static void Open()
    {
        info=JObject.Parse(File.ReadAllText(Out+"fauna.json"));
        AssetDatabase.ImportAsset(Fauna+"Fauna.fbx",ImportAssetOptions.ForceUpdate);
        kit=AssetDatabase.LoadAssetAtPath<GameObject>(Fauna+"Fauna.fbx").GetComponentsInChildren<MeshRenderer>(true).ToDictionary(r=>r.name);
    }

    public static void Build()
    {
        AssetDatabase.Refresh();
        Directory.CreateDirectory(Fauna+"Materials");
        info=JObject.Parse(File.ReadAllText(Out+"fauna.json"));
        var mi=(ModelImporter)AssetImporter.GetAtPath(Fauna+"Fauna.fbx");
        mi.animationType=ModelImporterAnimationType.None; mi.importNormals=ModelImporterNormals.Import; mi.importTangents=ModelImporterTangents.None;
        mi.importCameras=mi.importLights=mi.importBlendShapes=false;
        mi.SaveAndReimport();
        kit=AssetDatabase.LoadAssetAtPath<GameObject>(Fauna+"Fauna.fbx").GetComponentsInChildren<MeshRenderer>(true).ToDictionary(r=>r.name);

        AudioClip Clip(string n)
        {
            var a=(AudioImporter)AssetImporter.GetAtPath(Snd+n+".wav");
            var s=a.defaultSampleSettings;
            s.loadType=AudioClipLoadType.DecompressOnLoad; s.compressionFormat=AudioCompressionFormat.ADPCM;
            a.defaultSampleSettings=s; a.forceToMono=true;
            a.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<AudioClip>(Snd+n+".wav");
        }
        var k=AssetDatabase.LoadAssetAtPath<SoundKit>(Snd+"SoundKit.asset");
        k.hits=new[]{Clip("hit_0"),Clip("hit_1")};
        k.draw=Clip("draw"); k.shot=Clip("shot"); k.swing=Clip("swing"); k.hurt=Clip("hurt");
        k.grunt=Clip("grunt"); k.squeal=Clip("squeal"); k.growl=Clip("growl"); k.yelp=Clip("yelp");
        EditorUtility.SetDirty(k);

        const string cfg="Assets/Configs/Hunt.asset";
        var config=AssetDatabase.LoadAssetAtPath<HuntConfig>(cfg);
        if(!config) { config=ScriptableObject.CreateInstance<HuntConfig>(); AssetDatabase.CreateAsset(config,cfg); }

        var boar=Animal("Boar",false,k);
        var wolf=Animal("Wolf",true,k);
        var a0=new GameObject("Arrow");
        Part("Arrow",a0.transform,Vector3.zero,"Look");
        a0.AddComponent<ArrowFlight>();
        var arrow=PrefabUtility.SaveAsPrefabAsset(a0,Fauna+"Arrow.prefab").GetComponent<ArrowFlight>();
        Object.DestroyImmediate(a0);

        var scene=EditorSceneManager.OpenScene(MainScene);
        // Opening a scene unloads assets that nothing refers to.
        T Load<T>(string n) where T:Component => AssetDatabase.LoadAssetAtPath<GameObject>(Fauna+n+".prefab").GetComponent<T>();
        boar=Load<Prey>("Boar"); wolf=Load<Prey>("Wolf"); arrow=Load<ArrowFlight>("Arrow");
        config=AssetDatabase.LoadAssetAtPath<HuntConfig>(cfg);
        var host=Object.FindAnyObjectByType<HamletServer>();
        if(GameObject.Find("Wild animals") is {} old) Object.DestroyImmediate(old);
        var pack=new GameObject("Wild animals").transform;
        var wild=new List<Prey>();
        void Place(Prey prefab,float x,float z,float size)
        {
            if(!NavMesh.SamplePosition(new Vector3(x,0,z),out var hit,1.5f,NavMesh.AllAreas)) throw new Exception($"No ground at {x} {z}");
            var p=((GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject,pack)).GetComponent<Prey>();
            p.transform.SetPositionAndRotation(hit.position,Quaternion.Euler(0,x*37,0));
            p.size=size;
            p.GetComponent<PreyPose>().model.localScale=Vector3.one*size;
            wild.Add(p);
        }
        foreach(var (x,z,s) in Boars) Place(boar,x,z,s);
        foreach(var (x,z,s) in Wolves) Place(wolf,x,z,s);
        host.hunt=config; host.wild=wild.ToArray(); host.arrowModel=arrow;
        EditorUtility.SetDirty(host);

        var nock=arrow.GetComponentInChildren<MeshFilter>();
        var own=host.player.GetComponent<HandView>();
        var bow=own.items.First(i=>i.item==Item.Bow);
        // The string becomes a line, so that it can follow the hand.
        ColorUtility.TryParseHtmlString("#F1E8D2",out var pale);
        float Off(Material m) { var c=m.GetColor("_BaseColor"); return Mathf.Abs(c.r-pale.r)+Mathf.Abs(c.g-pale.g)+Mathf.Abs(c.b-pale.b); }
        int cord=Enumerable.Range(0,bow.materials.Length).OrderBy(i=>Off(bow.materials[i])).First();
        Debug.Log("ART bow "+string.Join(", ",bow.materials.Select(m=>m.name))+" cord "+cord);
        var whole=bow.mesh;
        var tied=whole.GetTriangles(cord).Distinct().Select(i=>whole.vertices[i]).ToArray();
        var b=new Bounds(tied[0],Vector3.zero);
        foreach(var v in tied) b.Encapsulate(v);
        int axis=b.size.x>b.size.y?b.size.x>b.size.z?0:2:b.size.y>b.size.z?1:2;
        var order=tied.OrderBy(v=>v[axis]).ToArray();
        var bare=Object.Instantiate(whole);
        bare.name="BowBare";
        var rest=Enumerable.Range(0,whole.subMeshCount).Where(i=>i!=cord).ToArray();
        var faces=rest.Select(i=>whole.GetTriangles(i)).ToArray();
        bare.subMeshCount=rest.Length;
        for(int i=0;i<rest.Length;i++) bare.SetTriangles(faces[i],i);
        AssetDatabase.DeleteAsset("Assets/Art/Items/BowBare.asset");
        AssetDatabase.CreateAsset(bare,"Assets/Art/Items/BowBare.asset");
        Debug.Log($"ART string {cord} axis {axis} {order[0]:F2} {order[^1]:F2}");
        foreach(var actor in host.family.Select(r=>r.gameObject).Append(host.player.gameObject))
        {
            var v=actor.GetComponent<HandView>();
            if(!v) { v=actor.AddComponent<HandView>(); v.pose=actor.GetComponent<VillagerPose>(); v.items=new[]{bow}; }
            v.arrow=nock.sharedMesh;
            v.arrowMaterials=nock.GetComponent<MeshRenderer>().sharedMaterials;
            v.bareBow=bare; v.bareMaterials=rest.Select(i=>bow.materials[i]).ToArray(); v.cord=bow.materials[cord];
            v.top=order[^1]; v.bottom=order[0];
            EditorUtility.SetDirty(v);
        }
        Debug.Log($"ART arrow mesh {nock.sharedMesh.bounds} turn {nock.transform.localRotation} scale {nock.transform.lossyScale}");
        var nature=GameObject.Find("Day & nature");
        var clear=nature.GetComponent<Clearing>();
        if(!clear) clear=nature.AddComponent<Clearing>();
        clear.host=host; clear.view=host.player.GetComponent<PlayerView>().view;
        clear.trees=Object.FindObjectsByType<LODGroup>().Where(l=>l.name.StartsWith("Fir")).ToArray();
        Debug.Log("ART firs "+clear.trees.Length);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        SliceAudit.Check();
    }
    static readonly (float,float,float)[] Boars={(-20,-20,1),(-2,-24,.9f),(20,-22,1.08f)};
    static readonly (float,float,float)[] Wolves={(21,19,1),(18,22,.94f)};
}
