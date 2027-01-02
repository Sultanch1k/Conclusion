// Block 28: the settlement by the well and the five families who live in it. CHECK COPY only.
// -executeMethod FolkArt.Build (models, clips, looks, prefabs, sounds), then FolkArt.Scene (houses, yards, people, navigation of MainWorld).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Conclusion.World;
using Object=UnityEngine.Object;

public static partial class FolkArt
{
    const string Village="Assets/Art/Village/", Dir="Assets/Art/Characters/", Source="D:/CONCLUSION/Tools/Characters/out/", Plan="D:/CONCLUSION/Tools/World/out/", World="Assets/World/", Icons="Assets/UI/Icons/", Snd="Assets/Art/Sounds/", Yard="Assets/Art/Village/Folk/";
    static Dictionary<string,MeshRenderer> kit;

    // Colours the village already has stay as they are.
    static Material Paint(string surface)
    {
        var m=AssetDatabase.LoadAssetAtPath<Material>(Village+"Materials/"+surface+".mat");
        if(m) return m;
        m=Homestead.Paint(surface);
        if(surface=="Hot") { m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None; m.SetColor("_EmissionColor",new Color(1.9f,.55f,.12f)); }
        if(surface is "Water" or "Brew") m.SetFloat("_Smoothness",.82f);
        EditorUtility.SetDirty(m);
        return m;
    }
    static ModelImporter Import(string from,string to)
    {
        File.Copy(from,to,true);
        AssetDatabase.ImportAsset(to);
        return (ModelImporter)AssetImporter.GetAtPath(to);
    }

    // A roof is a part of the mesh. It gets a renderer of its own, so that it can step out of sight.
    static MeshRenderer Cut(Mesh from,Material[] paints,Predicate<string> roof,bool wanted,Transform parent,string name,MeshRenderer like)
    {
        var parts=Enumerable.Range(0,from.subMeshCount).Where(i=>roof(paints[i].name)==wanted).ToArray();
        if(parts.Length==0) return null;
        var m=from;
        if(parts.Length<from.subMeshCount)
        {
            var used=new Dictionary<int,int>();
            var lists=new List<int[]>();
            foreach(int s in parts) lists.Add(from.GetTriangles(s).Select(i=>{ if(!used.TryGetValue(i,out int n)) used[i]=n=used.Count; return n; }).ToArray());
            var keys=used.OrderBy(p=>p.Value).Select(p=>p.Key).ToArray();
            T[] Take<T>(T[] all)=>all.Length==0?all:keys.Select(k=>all[k]).ToArray();
            m=new Mesh{name=name};
            m.SetVertices(Take(from.vertices)); m.SetNormals(Take(from.normals)); m.SetUVs(0,Take(from.uv)); m.SetColors(Take(from.colors));
            m.subMeshCount=lists.Count;
            for(int i=0;i<lists.Count;i++) m.SetTriangles(lists[i],i);
            m.RecalculateBounds();
            AssetDatabase.CreateAsset(m,Yard+name+".asset");
        }
        var g=new GameObject(name);
        g.transform.SetParent(parent,false);
        g.transform.localRotation=like.transform.localRotation;
        g.transform.localScale=like.transform.lossyScale;
        g.AddComponent<MeshFilter>().sharedMesh=m;
        var r=g.AddComponent<MeshRenderer>();
        r.sharedMaterials=parts.Select(i=>paints[i]).ToArray();
        return r;
    }

    static GameObject Prop(string name,float near,float gone,params (Vector3 at,Vector3 size)[] solid)
    {
        var root=new GameObject(name);
        var shell=new GameObject("Shell").transform;
        shell.SetParent(root.transform,false);
        shell.localRotation=Quaternion.Euler(0,180,0);
        Predicate<string> roof=name.StartsWith("Shop") || name.StartsWith("Tavern") || name.StartsWith("School") || name.StartsWith("Station_")?Above:name is "Smithy" or "Forge"?m=>m=="Shingle":name=="Canopy"?m=>m=="Thatch":name=="Pavilion"?m=>m is "Canvas" or "CanvasB" or "Crimson":name=="Tent"?m=>m is "Canvas" or "CanvasB":m=>false;
        var steps=new List<Renderer[]>();
        var covers=new List<Renderer>();
        foreach(var n in new[]{name,name+"_far"})
        {
            if(!kit.TryGetValue(n,out var src)) continue;
            var paints=src.sharedMaterials.Select(m=>Paint(m.name.Split(' ')[0])).ToArray();
            var mesh=src.GetComponent<MeshFilter>().sharedMesh;
            var body=Cut(mesh,paints,roof,false,shell,n,src);
            var top=Cut(mesh,paints,roof,true,shell,n+"_Roof",src);
            steps.Add(new Renderer[]{body,top}.Where(r=>r).ToArray());
            if(top) covers.Add(top);
        }
        if(steps.Count>1)
        {
            var lod=root.AddComponent<LODGroup>();
            lod.SetLODs(new[]{new LOD(near,steps[0]),new LOD(gone,steps[1])});
            lod.RecalculateBounds();
        }
        if(covers.Count>0)
        {
            var s=root.AddComponent<Shelter>();
            s.cover=covers.ToArray();
            s.crown=covers[0].bounds;
        }
        foreach(var (at,size) in solid) { var b=root.AddComponent<BoxCollider>(); b.center=at; b.size=size; }
        var bounds=steps[0][0].bounds;
        var saved=PrefabUtility.SaveAsPrefabAsset(root,Yard+name+".prefab");
        Object.DestroyImmediate(root);
        Debug.Log($"ART prop {name} {bounds.min:F2} {bounds.max:F2}");
        return saved;
    }

    // The linden of the square: the crown can step out of sight, the trunk stays.
    static void Linden()
    {
        var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Village+"Tree_Linden.prefab"));
        PrefabUtility.UnpackPrefabInstance(g,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        g.name="Linden";
        var lod=g.GetComponentInChildren<LODGroup>();
        var steps=lod.GetLODs();
        var covers=new List<Renderer>();
        for(int i=0;i<steps.Length;i++)
        {
            var parts=new List<Renderer>();
            foreach(var r in steps[i].renderers.OfType<MeshRenderer>().ToArray())
            {
                var from=r.GetComponent<MeshFilter>().sharedMesh;
                foreach(bool leaves in new[]{false,true})
                {
                    var c=Cut(from,r.sharedMaterials,m=>m=="Cloth_7FA045",leaves,r.transform.parent,"Linden"+i+(leaves?"_Crown":"_Trunk"),r);
                    if(!c) continue;
                    c.transform.localPosition=r.transform.localPosition;
                    c.transform.localScale=r.transform.localScale;
                    parts.Add(c);
                    if(leaves) covers.Add(c);
                }
                Object.DestroyImmediate(r.gameObject);
            }
            steps[i].renderers=parts.ToArray();
        }
        lod.SetLODs(steps);
        var s=g.AddComponent<Shelter>();
        s.cover=covers.ToArray();
        var top=covers[0].bounds;
        s.crown=new Bounds(top.center,Vector3.Scale(top.size,new Vector3(.85f,1,.85f)));
        Debug.Log($"ART linden crown {top.min:F2} {top.max:F2} covers {covers.Count} children {string.Join(" ",g.GetComponentsInChildren<Transform>().Select(t=>t.name))}");
        PrefabUtility.SaveAsPrefabAsset(g,Yard+"Linden.prefab");
        Object.DestroyImmediate(g);
    }

    static void Tool(string name,Vector3 at,Quaternion turn)
    {
        var src=kit[name];
        var root=new GameObject(name);
        var lie=new GameObject("Lie").transform;
        lie.SetParent(root.transform,false);
        lie.SetLocalPositionAndRotation(at,turn);
        var shell=new GameObject("Shell").transform;
        shell.SetParent(lie,false);
        shell.localRotation=Quaternion.Euler(0,180,0);
        var g=new GameObject(name);
        g.transform.SetParent(shell,false);
        g.transform.localRotation=src.transform.localRotation;
        g.transform.localScale=src.transform.lossyScale;
        g.AddComponent<MeshFilter>().sharedMesh=src.GetComponent<MeshFilter>().sharedMesh;
        g.AddComponent<MeshRenderer>().sharedMaterials=src.sharedMaterials.Select(m=>Paint(m.name.Split(' ')[0])).ToArray();
        Debug.Log($"ART tool {name} {g.GetComponent<Renderer>().bounds.min:F3} {g.GetComponent<Renderer>().bounds.max:F3}");
        PrefabUtility.SaveAsPrefabAsset(root,Yard+name+".prefab");
        Object.DestroyImmediate(root);
    }

    static ParticleSystem Smoke(Transform parent,Vector3 at)
    {
        var g=new GameObject("Smoke");
        g.transform.SetParent(parent,false);
        g.transform.localPosition=at;
        g.transform.localRotation=Quaternion.Euler(-90,0,0);
        var p=g.AddComponent<ParticleSystem>();
        p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var a=p.main;
        a.loop=true; a.duration=5; a.prewarm=true; a.simulationSpace=ParticleSystemSimulationSpace.World; a.maxParticles=60;
        a.startLifetime=new ParticleSystem.MinMaxCurve(5,8); a.startSize=new ParticleSystem.MinMaxCurve(.45f,.8f); a.startSpeed=new ParticleSystem.MinMaxCurve(.7f,1.1f);
        a.startRotation=new ParticleSystem.MinMaxCurve(0,6.28f); a.startColor=new ParticleSystem.MinMaxGradient(new Color(.62f,.60f,.58f,.42f),new Color(.78f,.77f,.75f,.34f));
        var e=p.emission; e.rateOverTime=5;
        var s=p.shape; s.shapeType=ParticleSystemShapeType.Cone; s.angle=6; s.radius=.12f;
        var z=p.sizeOverLifetime; z.enabled=true; z.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.6f),new Keyframe(1,3.2f)));
        var w=p.velocityOverLifetime; w.enabled=true; w.space=ParticleSystemSimulationSpace.World; w.x=new ParticleSystem.MinMaxCurve(.15f,.45f); w.y=new ParticleSystem.MinMaxCurve(0,.1f); w.z=new ParticleSystem.MinMaxCurve(.05f,.2f);
        var c=p.colorOverLifetime; c.enabled=true;
        var fade=new Gradient();
        fade.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.12f),new GradientAlphaKey(.5f,.6f),new GradientAlphaKey(0,1)});
        c.color=fade;
        var r=p.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Effects/Puff.mat");
        r.shadowCastingMode=ShadowCastingMode.Off;
        return p;
    }

    public static void Build()
    {
        if(!AssetDatabase.IsValidFolder("Assets/Art/Village/Folk")) AssetDatabase.CreateFolder("Assets/Art/Village","Folk");
        var mi=Import(Source+"Folk.fbx",Yard+"Folk.fbx");
        mi.animationType=ModelImporterAnimationType.None;
        mi.importNormals=ModelImporterNormals.Import;
        mi.importTangents=ModelImporterTangents.None;
        mi.importCameras=mi.importLights=false;
        mi.isReadable=true;
        mi.SaveAndReimport();
        Homestead.Colors(Source+"folk.json");
        kit=AssetDatabase.LoadAssetAtPath<GameObject>(Yard+"Folk.fbx").GetComponentsInChildren<MeshRenderer>(true).ToDictionary(r=>r.name);
        Debug.Log("ART kit "+string.Join(" ",kit.Keys));
        var posts=new List<(Vector3,Vector3)>();
        (Vector3,Vector3) B(float x,float y,float z,float w,float h,float d)=>(new Vector3(x,y,z),new Vector3(w,h,d));
        for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2) posts.Add(B(2.45f*x,1.2f,2.05f*z,.24f,2.4f,.24f));
        Prop("Smithy",.16f,.012f,posts.Concat(new[]{B(-1.15f,.95f,1.24f,1.6f,1.9f,1.24f),B(0,.75f,2.05f,4.9f,1.5f,.14f),B(2.45f,.62f,.8f,.14f,1.24f,2.5f),B(1.72f,.27f,-.75f,.98f,.54f,.64f),B(1.75f,.18f,1.25f,1,.36f,.9f),B(.5f,.6f,1.18f,1.15f,1.2f,.55f),B(0,.42f,-.3f,.62f,.84f,.4f)}).ToArray());
        posts.Clear();
        for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2) posts.Add(B(2.15f*x,1.2f,1.55f*z,.2f,2.4f,.2f));
        Prop("Canopy",.16f,.012f,posts.ToArray());
        Prop("Feast",.12f,.012f,B(0,.4f,0,2.36f,.8f,.76f),B(0,.24f,.72f,2.24f,.48f,.32f),B(0,.24f,-.72f,2.24f,.48f,.32f));
        Prop("Barrels",.10f,.012f,B(.3f,.42f,.1f,2.2f,.84f,.85f));
        Prop("InnPole",.10f,.008f,B(0,1.4f,0,.24f,2.8f,.24f));
        Prop("TanFrame",.10f,.012f,B(0,1,.02f,1.86f,2,.16f),B(-.8f,.6f,.34f,.12f,1.2f,.6f),B(.8f,.6f,.34f,.12f,1.2f,.6f));
        Prop("TanVats",.10f,.012f,B(-.62f,.32f,0,1.1f,.64f,1.1f),B(.55f,.28f,.1f,.94f,.56f,.94f));
        Prop("Sacks",.08f,.012f,B(-.02f,.35f,.13f,1.6f,.7f,.6f),B(.18f,.24f,-.42f,.5f,.48f,.5f));
        Prop("Quern",.08f,.012f,B(0,.45f,0,1.1f,.9f,1.1f));
        Prop("HerbBed",.10f,.012f,B(0,.2f,0,2.56f,.4f,1.24f));
        Prop("HerbRack",.10f,.012f,B(0,.85f,0,1.9f,1.7f,.72f));
        Prop("Lantern",.10f,.010f,B(0,1.3f,0,.2f,2.6f,.2f));
        Prop("RoundBench",.10f,.012f);
        Linden();
        Tool("Hammer",Vector3.zero,Quaternion.identity);
        Tool("Tongs",Vector3.zero,Quaternion.identity);
        // The scraper lies across: the right fist holds one end of its handle.
        Tool("Scraper",new Vector3(0,.09f,0),Quaternion.LookRotation(Vector3.left,Vector3.back));

        // The fire and the smoke of the smithy.
        var forge=PrefabUtility.LoadPrefabContents(Yard+"Smithy.prefab");
        var glow=new GameObject("Glow");
        glow.transform.SetParent(forge.transform,false);
        Smoke(glow.transform,new Vector3(-1.15f,4.85f,1.55f));
        Light(forge,new Vector3(-1.15f,1.25f,.75f),new Color(1,.55f,.22f),6.5f,6,glow);
        PrefabUtility.SaveAsPrefabAsset(forge,Yard+"Smithy.prefab");
        PrefabUtility.UnloadPrefabContents(forge);
        var post=PrefabUtility.LoadPrefabContents(Yard+"Lantern.prefab");
        Light(post,new Vector3(.42f,1.98f,0),new Color(1,.74f,.40f),9,3.4f,null);
        PrefabUtility.SaveAsPrefabAsset(post,Yard+"Lantern.prefab");
        PrefabUtility.UnloadPrefabContents(post);

        Trades();
        Looks();
        Sounds();
        Person();
        AssetDatabase.SaveAssets();
    }
    static void Light(GameObject on,Vector3 at,Color color,float range,float strength,GameObject glow)
    {
        var g=new GameObject("Flame");
        g.transform.SetParent(on.transform,false);
        g.transform.localPosition=at;
        var l=g.AddComponent<Light>();
        l.type=LightType.Point; l.color=color; l.range=range; l.intensity=strength; l.shadows=LightShadows.None; l.enabled=false;
        var lamp=on.AddComponent<Lamp>();
        lamp.flame=l; lamp.strength=strength; lamp.glow=glow;
        if(glow) glow.SetActive(false);
    }

    static void Trades()
    {
        var path=Dir+"Trades.fbx";
        var mi=Import(Source+"Trades.fbx",path);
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
        Debug.Log("ART trades "+string.Join(", ",moves.Select(c=>c.name+" "+c.length+" human "+c.isHumanMotion)));
        var ac=AssetDatabase.LoadAssetAtPath<AnimatorController>(Dir+"Villager.controller");
        var sm=ac.layers[0].stateMachine;
        foreach(var m in new[]{VillagerPose.Motion.Forge,VillagerPose.Motion.Scrape})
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

    static void Looks()
    {
        var plain=AssetDatabase.LoadAssetAtPath<CharacterOutfit>(Dir+"Outfits/Ostap.asset");
        var kit=Resources.Load<UiKit>("UiKit");
        int missing=0;
        foreach(var o in JObject.Parse(File.ReadAllText(Source+"kin.json")).Properties().Where(p=>p.Name.StartsWith("Folk_")))
        {
            var path=Dir+"Outfits/"+o.Name+".asset";
            var look=AssetDatabase.LoadAssetAtPath<CharacterOutfit>(path);
            if(!look) { look=Object.Instantiate(plain); AssetDatabase.CreateAsset(look,path); }
            look.parts=((string)o.Value["parts"]).Split(' ');
            look.scale=(float)o.Value["scale"];
            var colors=(JObject)o.Value["colors"];
            look.dyes=plain.dyes.Select(d=>colors[d.surface]==null?d:new Dye{surface=d.surface,material=VillageArt.Paint(d.surface,(string)colors[d.surface])}).ToArray();
            missing+=look.dyes.Count(d=>!d.material);
            EditorUtility.SetDirty(look);
            var to=Icons+"p_"+o.Name+".png";
            File.Copy(Source+"icons/p_"+o.Name+".png",to,true);
            if(!File.Exists(to+".meta")) File.WriteAllLines(to+".meta",File.ReadAllLines(Icons+"p_Ostap.png.meta").Select(x=>x.StartsWith("guid:")?"guid: "+Guid.NewGuid().ToString("N"):x));
            AssetDatabase.ImportAsset(to);
            var icon=AssetDatabase.LoadAssetAtPath<Texture2D>(to);
            if(!kit.symbols.Contains(icon)) kit.symbols=kit.symbols.Append(icon).ToArray();
            Debug.Log("ART look "+o.Name+" parts "+look.parts.Length);
        }
        EditorUtility.SetDirty(kit);
        Debug.Log($"ART symbols {kit.symbols.Length} empty {kit.symbols.Count(s=>!s)} dyes missing {missing}");
    }

    static void Sounds()
    {
        AudioClip Clip(string n)
        {
            File.Copy("D:/CONCLUSION/Tools/Sounds/out/"+n+".wav",Snd+n+".wav",true);
            AssetDatabase.ImportAsset(Snd+n+".wav");
            var a=(AudioImporter)AssetImporter.GetAtPath(Snd+n+".wav");
            var s=a.defaultSampleSettings;
            s.loadType=AudioClipLoadType.DecompressOnLoad; s.compressionFormat=AudioCompressionFormat.ADPCM;
            a.defaultSampleSettings=s; a.forceToMono=true;
            a.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<AudioClip>(Snd+n+".wav");
        }
        var sound=AssetDatabase.LoadAssetAtPath<SoundKit>(Snd+"SoundKit.asset");
        sound.anvil=new[]{Clip("anvil_0"),Clip("anvil_1"),Clip("anvil_2")};
        sound.scrapes=new[]{Clip("scrape_0"),Clip("scrape_1")};
        EditorUtility.SetDirty(sound);
        Debug.Log($"ART sounds {sound.anvil.Count(c=>c)} {sound.scrapes.Count(c=>c)}");
    }

    // The figure of a relative without the will of one.
    static void Person()
    {
        var g=PrefabUtility.LoadPrefabContents(Dir+"Kin.prefab");
        g.name="Neighbour";
        Object.DestroyImmediate(g.GetComponent<Relative>());
        Object.DestroyImmediate(g.GetComponent<HandView>());
        var n=g.AddComponent<Neighbour>();
        // The haft of the axe tells how a fist holds things.
        var pose=g.GetComponent<VillagerPose>();
        var axe=pose.visual.Find("Tool_Axe");
        var mesh=axe.near.sharedMesh;
        var hand=pose.animator.GetBoneTransform(HumanBodyBones.RightHand);
        int bone=Array.IndexOf(axe.near.bones,hand);
        var bind=mesh.bindposes[bone];
        var v=mesh.vertices;
        Vector3[] Of(string surface)=>mesh.GetTriangles(Array.IndexOf(axe.surfaces,surface)).Distinct().Select(i=>bind.MultiplyPoint3x4(v[i])).ToArray();
        static Vector3 Mean(Vector3[] a)=>a.Aggregate(Vector3.zero,(s,p)=>s+p)/a.Length;
        var wood=Of("Wood"); var metal=Of("Metal");
        var middle=Mean(wood); var far=wood.OrderByDescending(p=>(p-middle).sqrMagnitude).First();
        var axis=(far-middle).normalized;
        if(Vector3.Dot(axis,Mean(metal)-middle)<0) axis=-axis;
        float lo=wood.Min(p=>Vector3.Dot(p-middle,axis)), hi=wood.Max(p=>Vector3.Dot(p-middle,axis));
        var fist=middle+axis*Mathf.Lerp(lo,hi,.2f/.7f);
        var edge=Vector3.ProjectOnPlane(Mean(metal)-middle,axis).normalized;
        n.metre=(hi-lo)/.7f;
        var hold=Quaternion.LookRotation(-edge,axis);
        // The left fist is the right one in a mirror. The tongs point from it to the anvil at the moment of the blow.
        var left=pose.animator.GetBoneTransform(HumanBodyBones.LeftHand);
        var other=g.transform.InverseTransformPoint(hand.TransformPoint(fist));
        other.x=-other.x;
        var grasp=left.InverseTransformPoint(g.transform.TransformPoint(other));
        var strike=AssetDatabase.LoadAllAssetsAtPath(Dir+"Trades.fbx").OfType<AnimationClip>().First(c=>c.name=="Forge");
        pose.animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        var play=UnityEngine.Playables.AnimationPlayableUtilities.PlayClip(pose.animator,strike,out var graph);
        UnityEngine.Playables.PlayableExtensions.SetTime(play,strike.length*.53f); graph.Evaluate(0);
        Vector3 blow=g.transform.InverseTransformPoint(hand.TransformPoint(fist+hold*new Vector3(0,.30f,-.085f)*n.metre)), from=left.TransformPoint(grasp);
        var aim=g.transform.TransformPoint(blow+new Vector3(-.01f,-.05f,.0f))-from;
        var pinch=Quaternion.Inverse(left.rotation)*Quaternion.LookRotation(Vector3.Cross(aim,Vector3.up),aim);
        graph.Destroy();
        GameObject Thing(string t)=>AssetDatabase.LoadAssetAtPath<GameObject>(Yard+t+".prefab");
        n.tools=new[]{new Grip{thing=Thing("Hammer"),when=VillagerPose.Motion.Forge,at=fist,lie=hold},new Grip{thing=Thing("Scraper"),when=VillagerPose.Motion.Scrape,at=fist,lie=hold},
            new Grip{thing=Thing("Tongs"),when=VillagerPose.Motion.Forge,left=true,at=grasp,lie=pinch}};
        Debug.Log($"ART hand bone {bone} metre {n.metre} fist {fist:F4} axis {axis} edge {edge} left {grasp:F4} blow {blow:F3} tongs {aim.magnitude:F3} from {from:F3}");
        PrefabUtility.SaveAsPrefabAsset(g,Dir+"Neighbour.prefab");
        PrefabUtility.UnloadPrefabContents(g);
        Debug.Log("ART neighbour has "+string.Join(" ",AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Neighbour.prefab").GetComponents<Component>().Select(c=>c.GetType().Name)));
    }

    // ---------------------------------------------------------------- the scene
    static HamletServer host;
    static Transform place, spots;
    static readonly Dictionary<string,Standing> at=new();
    static Vector3 Rest(float x,float z)=>host.land.Rest(new Vector3(x,0,z));

    static GameObject Put(string prefab,float x,float z,float yaw,float scale=1,Transform parent=null)
    {
        var p=AssetDatabase.LoadAssetAtPath<GameObject>(Yard+prefab+".prefab");
        if(!p) p=AssetDatabase.LoadAssetAtPath<GameObject>(Village+prefab+".prefab");
        var g=(GameObject)PrefabUtility.InstantiatePrefab(p,parent?parent:place);
        g.transform.SetPositionAndRotation(Rest(x,z),Quaternion.Euler(0,yaw,0));
        if(scale!=1) g.transform.localScale=Vector3.one*scale;
        if(g.GetComponent<Shelter>() is {} s) s.host=host;
        return g;
    }
    static Standing Spot(string name,Doing act,Vector3 p,float yaw,Transform rest=null)
    {
        var g=new GameObject(name);
        g.transform.SetParent(spots,false);
        g.transform.SetPositionAndRotation(Rest(p.x,p.z),Quaternion.Euler(0,yaw,0));
        var s=g.AddComponent<Standing>();
        s.act=act;
        s.rest=rest;
        at.Add(name,s);
        return s;
    }
    // A place in front of a thing: x and z are in the space of the thing, turned with it.
    static Standing By(string name,Doing act,Transform thing,float x,float z,float yaw,Transform rest=null)=>Spot(name,act,thing.TransformPoint(new Vector3(x,0,z)/thing.lossyScale.x),thing.eulerAngles.y+yaw,rest);
    static Transform Seat(string name,Transform thing,float x,float z,float yaw)
    {
        var g=new GameObject(name).transform;
        g.SetParent(spots,false);
        g.SetPositionAndRotation(thing.TransformPoint(new Vector3(x,0,z)),thing.rotation*Quaternion.Euler(0,yaw,0));
        return g;
    }

    static Transform Home(string id,float x,float z,float yaw,bool mirror,string look="House")
    {
        var g=Put(look,x,z,yaw);
        g.name="House "+id;
        var h=g.GetComponent<House>();
        h.standing=true;
        h.whose=House.Foreign;
        var room=new GameObject("Room "+id).transform;
        room.SetParent(place,false);
        room.SetPositionAndRotation(g.transform.position,g.transform.rotation);
        float m=mirror?-1:1;
        Transform Furnish(string thing,float fx,float fz,float turn,bool solid=true)
        {
            var b=Array.Find(host.farm.build.list,q=>q.id==thing);
            var t=new GameObject(thing).transform;
            t.SetParent(room,false);
            t.localPosition=new Vector3(fx*m,0,fz);
            t.localRotation=Quaternion.Euler(0,turn*m,0);
            var look=(GameObject)PrefabUtility.InstantiatePrefab(b.look,t);
            look.transform.localPosition=b.shift;
            look.transform.localRotation=Quaternion.Euler(0,b.turn,0);
            look.transform.localScale=b.look.transform.localScale*b.scale;
            if(solid) { var c=t.gameObject.AddComponent<BoxCollider>(); c.center=Vector3.up*b.size.y/2; c.size=b.size; }
            return t;
        }
        Furnish("Hearth",-2.85f,1.70f,0);
        Furnish("Cupboard",-.88f,2.28f,0);
        Furnish("Corner",.52f,2.30f,0);
        var first=Furnish("Bed",2.58f,1.92f,0);
        var second=Furnish("Bed",3.22f,-1.24f,90);
        Furnish("Table",-2.35f,-1.25f,0);
        var north=Furnish("Seat",-2.35f,-.55f,180);
        var south=Furnish("Seat",-2.35f,-1.95f,0);
        Furnish("Trunk",1.55f,-2.16f,180);
        Furnish("Rug",.55f,.25f,0,false);
        Furnish("Candle",-3.58f,-2.28f,0);
        By(id+" bed 1",Doing.Sleep,room,2.35f*m,.75f,0,first);
        By(id+" bed 2",Doing.Sleep,room,2.02f*m,-1f,90*m,second);
        By(id+" table 1",Doing.Dine,room,-1.05f*m,-.55f,-90*m,Seat(id+" seat 1",room,-2.12f*m,-.55f,180));
        By(id+" table 2",Doing.Dine,room,-1.05f*m,-1.95f,-90*m,Seat(id+" seat 2",room,-2.12f*m,-1.95f,0));
        By(id+" hearth",Doing.Tend,room,-2.85f*m,.42f,0);
        return g.transform;
    }

    // People bump into a fence, sight goes over it.
    static void Fence(float x0,float z0,float x1,float z1)
    {
        var way=new Vector2(x1-x0,z1-z0);
        int n=Mathf.Max(1,Mathf.RoundToInt(way.magnitude/1.7f));
        float yaw=Mathf.Atan2(-way.y,way.x)*Mathf.Rad2Deg;
        for(int i=0;i<n;i++)
        {
            var c=new Vector2(x0,z0)+way*((i+.5f)/n);
            var g=new GameObject("Wattle").transform;
            g.SetParent(place,false);
            g.SetPositionAndRotation(Rest(c.x,c.y),Quaternion.Euler(0,yaw,0));
            var look=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Village+"Wattle.prefab"),g);
            look.transform.localScale*=way.magnitude/n/1.7f;
            var r=look.GetComponentInChildren<Renderer>();
            var off=g.InverseTransformPoint(r.bounds.center);
            look.transform.localPosition-=new Vector3(off.x,0,off.z);
            var b=g.gameObject.AddComponent<BoxCollider>();
            b.center=Vector3.up*.45f; b.size=new Vector3(way.magnitude/n,.9f,.16f);
        }
    }

    static void Bench(string name,Transform thing,float x,float z,float yaw,float step)
    {
        var seat=Seat(name,thing,x,z,yaw);
        var s=seat.gameObject.AddComponent<WorldSite>();
        s.kind=SiteKind.Seat;
        var so=new SerializedObject(s);
        so.FindProperty("lot").intValue=House.Foreign;
        so.ApplyModifiedPropertiesWithoutUndo();
        var access=new GameObject("Access").transform;
        access.SetParent(seat,false);
        access.localPosition=new Vector3(0,0,step);
        access.position=Rest(access.position.x,access.position.z);
        s.access=access;
        seats.Add(s);
    }
    static readonly List<WorldSite> seats=new();

    static Neighbour Person(string name,string craft,string look,bool feminine,string home,params (float from,string spots)[] day)
    {
        var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Neighbour.prefab"),place.Find("People"));
        g.name=name;
        var n=g.GetComponent<Neighbour>();
        n.host=host; n.home=home; n.called=name; n.craft=craft; n.feminine=feminine;
        n.day=day.Select(d=>new Stint{from=d.from,spots=d.spots.Split('|').Select(s=>at[s]).ToArray()}).ToArray();
        var now=n.day[2].spots[0].transform;
        g.transform.SetPositionAndRotation(now.position,now.rotation);
        g.GetComponent<NavMeshAgent>().enabled=false;
        var visual=g.GetComponent<VillagerPose>().visual;
        visual.Apply(AssetDatabase.LoadAssetAtPath<CharacterOutfit>(Dir+"Outfits/"+look+".asset"));
        foreach(var c in g.GetComponentsInChildren<Component>(true)) { EditorUtility.SetDirty(c); PrefabUtility.RecordPrefabInstancePropertyModifications(c); PrefabUtility.RecordPrefabInstancePropertyModifications(c.gameObject); }
        return n;
    }

    public static void Scene()
    {
        // The paths of the settlement on the ground, on the map and in the grass.
        foreach(var n in new[]{"Chart.png","splat0.png","splat1.png"}) File.Copy(Plan+n,World+n,true);
        File.Copy(Plan+"woods.bytes",World+"Woods.bytes",true);
        AssetDatabase.Refresh();

        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        host=Object.FindAnyObjectByType<HamletServer>();
        var hamlet=GameObject.Find("Sloboda 1648").transform;
        if(hamlet.Find("Krynychne") is {} old) Object.DestroyImmediate(old.gameObject);
        host.sites=host.sites.Where(s=>s).ToArray();
        at.Clear(); seats.Clear();
        place=new GameObject("Krynychne").transform;
        place.SetParent(hamlet,false);
        spots=new GameObject("Spots").transform;
        spots.SetParent(place,false);
        new GameObject("People").transform.SetParent(place,false);
        var land=host.land;
        land.places=land.places.Where(p=>p.name!="Криничне").Append(new Lands.Place{name="Криничне",at=new Vector2(-19,71),radius=27,chart=true}).ToArray();
        EditorUtility.SetDirty(land);
        foreach(var (n,x,z) in new[]{("Smith",-37f,80f),("Keeper",-20f,88f),("Tanner",-33f,57.5f),("Miller",-20f,52f),("Healer",0f,66f)})
        {
            var hs=Enumerable.Range(0,81).Select(i=>land.Height(new Vector3(x+(i%9-4),0,z+(i/9-4)))).ToArray();
            Debug.Log($"ART ground {n} {hs.Min():F2} {hs.Max():F2}");
        }

        Home("Smith",-37,80,270,false);
        Home("Keeper",-20,88,0,true);
        Home("Tanner",-33,57.5f,270,true);
        Home("Miller",-20,52,180,false);
        Home("Healer",0,66,90,false);

        // The square: a linden with a bench around it.
        Put("Linden",-20,70,40,1.3f);
        var ring=Put("RoundBench",-20,70,0).transform;
        for(int i=0;i<8;i++)
        {
            var b=new GameObject("Bench").transform;
            b.SetParent(ring,false);
            b.localRotation=Quaternion.Euler(0,i*45,0);
            var c=b.gameObject.AddComponent<BoxCollider>();
            c.center=new Vector3(0,.24f,1.19f); c.size=new Vector3(1.05f,.48f,.38f);
        }
        void Round(string name,float yaw) { var s=Seat(name+" seat",ring,1.19f*Mathf.Sin(yaw*Mathf.Deg2Rad),1.19f*Mathf.Cos(yaw*Mathf.Deg2Rad),yaw); Spot(name,Doing.Sit,s.position+s.forward*.72f,yaw,s); }
        Round("Square Orina",270); Round("Square Ilko",180); Round("Square Palazhka",90);
        foreach(float a in new[]{45f,135f,225f,315f}) Bench("Seat of the square "+a,ring,1.19f*Mathf.Sin(a*Mathf.Deg2Rad),1.19f*Mathf.Cos(a*Mathf.Deg2Rad),a,.72f);
        void Lantern(float x,float z,float tx,float tz)=>Put("Lantern",x,z,Mathf.Atan2(-(tz-z),tx-x)*Mathf.Rad2Deg);
        Lantern(-14.2f,75.6f,-20,70); Lantern(-27.4f,71.4f,-20,70); Lantern(-22.6f,62.4f,-20,70); Lantern(-31.3f,83.7f,-27.6f,81.2f);

        // The smithy.
        var forge=Put("Smithy",-32,69,270).transform;
        var anvil=By("Anvil",Doing.Forge,forge,-.02f,.49f,180);
        By("Trough",Doing.Tend,forge,1.72f,-1.55f,0);
        Spot("Smith yard",Doing.Stand,new Vector3(-32.2f,0,76.4f),110);

        // The yard of the inn.
        Put("Canopy",-27.6f,81.2f,0);
        var table=Put("Feast",-27.6f,81.2f,0).transform;
        var other=Put("Feast",-23.1f,79.4f,90).transform;
        void Guest(string name,Transform t,float x,float side,Doing act) { var s=Seat(name+" seat",t,x,.72f*side,side>0?180:0); By(name,act,t,x,1.36f*side,side>0?180:0,s); }
        Guest("Inn Hordiy",table,-.55f,1,Doing.Dine); Guest("Inn Orina",table,.55f,1,Doing.Sit); Guest("Inn Lavrin",table,-.55f,-1,Doing.Dine); Guest("Inn Svyryd",table,.55f,-1,Doing.Sit); Guest("Inn Ilko",other,-.55f,1,Doing.Dine);
        void Place(string name,Transform t,float x,float side)=>Bench(name,t,x,.72f*side,side>0?180:0,-.64f);
        Place("Seat of the inn 1",other,.55f,1); Place("Seat of the inn 2",other,-.55f,-1); Place("Seat of the inn 3",other,.55f,-1);
        By("Serve 1",Doing.Stand,table,1.85f,0,270);
        By("Serve 2",Doing.Stand,other,-1.75f,.1f,90);
        Put("InnPole",-17.2f,83.0f,0);
        var kegs=Put("Barrels",-23.4f,83.9f,0).transform;
        By("Kegs",Doing.Tend,kegs,-.35f,-.95f,0);
        By("Kegs Karpo",Doing.Tend,kegs,.75f,-.95f,0);
        var logs=Put("LogPile",-26.6f,87.4f,90).transform;
        Debug.Log("ART logs "+logs.GetComponentInChildren<Renderer>().bounds+" solid "+logs.GetComponentsInChildren<Collider>().Length);
        var pile=logs.GetComponentInChildren<Renderer>().bounds;
        if(logs.GetComponentsInChildren<Collider>().Length==0) { var b=new GameObject("Logs").AddComponent<BoxCollider>(); b.transform.SetParent(place,false); b.transform.position=pile.center; b.size=pile.size; }
        Spot("Logs",Doing.Tend,new Vector3(pile.min.x-.55f,0,pile.center.z),90);

        // The yard of the furrier.
        var one=Put("TanFrame",-31.2f,50.3f,215).transform;
        var two=Put("TanFrame",-29.0f,48.5f,195).transform;
        var vats=Put("TanVats",-26.6f,51.2f,90).transform;
        By("Hide 1",Doing.Scrape,one,0,-.62f,0);
        By("Hide 2",Doing.Scrape,two,0,-.62f,0);
        By("Vats",Doing.Tend,vats,.2f,-.95f,0);
        Spot("Furrier yard",Doing.Stand,new Vector3(-28.4f,0,55.2f),60);

        // The yard of the miller.
        var quern=Put("Quern",-14.6f,57.2f,90).transform;
        var sacks=Put("Sacks",-14.4f,60.1f,20).transform;
        By("Quern",Doing.Tend,quern,0,-1f,0);
        By("Sacks",Doing.Tend,sacks,-.35f,-1f,0);
        Spot("Miller yard",Doing.Stand,new Vector3(-18.2f,0,57.4f),20);
        Spot("Mill",Doing.Tend,new Vector3(41.6f,0,24.4f),90);

        // The garden of the herbalist.
        var beds=new[]{Put("HerbBed",-1.7f,57.6f,0).transform,Put("HerbBed",-1.7f,54.9f,0).transform,Put("HerbBed",2.0f,56.2f,90).transform};
        var rack=Put("HerbRack",-.2f,60.3f,0).transform;
        By("Garden 1",Doing.Tend,beds[0],-.4f,-1.2f,0);
        By("Garden 2",Doing.Tend,beds[2],0,-1.15f,0);
        By("Rack",Doing.Tend,rack,0,-.95f,0);
        Spot("Porch",Doing.Stand,new Vector3(-4.6f,0,63.4f),250);
        Fence(-4.4f,53.2f,3.9f,53.2f); Fence(3.9f,53.2f,3.9f,60f); Fence(-4.4f,53.2f,-4.4f,56.6f);
        Fence(-35.2f,47.2f,-28.4f,46.6f); Fence(-35.2f,47.2f,-35.6f,52.4f);
        Fence(-24.5f,46.6f,-15.9f,46.6f);

        // The well and the places where two of them stop to talk.
        Spot("Well Orina",Doing.Tend,new Vector3(-6.25f,0,76.1f),95); Spot("Well Vekla",Doing.Tend,new Vector3(-5.75f,0,74.7f),42); Spot("Well Sekleta",Doing.Tend,new Vector3(-5.6f,0,77.4f),145);
        Spot("Well Ilko",Doing.Tend,new Vector3(-4.4f,0,77.8f),185); Spot("Well Melasya",Doing.Tend,new Vector3(-4.3f,0,74.2f),350);
        void Pair(string a,string b,float ax,float az,float bx,float bz)
        {
            float yaw=Mathf.Atan2(bx-ax,bz-az)*Mathf.Rad2Deg;
            var p=Spot(a,Doing.Talk,new Vector3(ax,0,az),yaw); var q=Spot(b,Doing.Talk,new Vector3(bx,0,bz),yaw+180);
            p.rest=q.transform; q.rest=p.transform;
        }
        Pair("Talk Orina","Talk Melasya",-12.2f,71.2f,-11.2f,71.7f);
        Pair("Talk Vekla","Talk Karpo",-16f,65.6f,-15f,66f);
        Pair("Talk Ilko","Talk Melasya 2",-24.2f,75.2f,-23.2f,75.6f);

        var folk=new List<Neighbour>
        {
            Person("Гордій","коваль","Folk_Smith",false,"Smith",(5.8f,"Smith yard"),(7,"Anvil"),(12,"Smith table 1"),(13,"Anvil"),(18,"Inn Hordiy"),(21.3f,"Smith bed 1")),
            Person("Орина","ковалева дружина","Folk_SmithWife",true,"Smith",(6,"Well Orina"),(7.3f,"Trough"),(8.5f,"Smith hearth"),(9.8f,"Talk Orina"),(11.3f,"Smith hearth"),(12,"Smith table 2"),(13.2f,"Trough|Square Orina"),(16,"Square Orina"),(18,"Inn Orina"),(20.8f,"Smith bed 2")),
            Person("Секлета","шинкарка","Folk_Keeper",true,"Keeper",(6.2f,"Well Sekleta"),(7.4f,"Keeper hearth"),(9.7f,"Serve 1|Serve 2"),(14,"Kegs"),(17.5f,"Serve 1"),(22.2f,"Keeper bed 1")),
            Person("Карпо","шинкар","Folk_KeeperMan",false,"Keeper",(6.5f,"Logs"),(9.5f,"Kegs Karpo"),(12.5f,"Keeper table 1"),(13.4f,"Talk Karpo"),(16,"Logs"),(17.6f,"Serve 2"),(22.4f,"Keeper bed 2")),
            Person("Лаврін","кушнір","Folk_Furrier",false,"Tanner",(6,"Furrier yard"),(7.2f,"Hide 1"),(12,"Tanner table 1"),(13,"Hide 1"),(18.2f,"Inn Lavrin"),(21.5f,"Tanner bed 1")),
            Person("Ілько","кушнірів син","Folk_FurrierSon",false,"Tanner",(6.6f,"Well Ilko"),(7.6f,"Vats"),(10,"Hide 2"),(12,"Tanner table 2"),(13.1f,"Hide 2|Vats"),(16,"Talk Ilko"),(18,"Square Ilko"),(19,"Inn Ilko"),(21.7f,"Tanner bed 2")),
            Person("Свирид","мірошник","Folk_Miller",false,"Miller",(6.3f,"Miller yard"),(7.2f,"Mill"),(12.2f,"Miller table 1"),(13.3f,"Mill|Quern"),(18,"Inn Svyryd"),(21.2f,"Miller bed 1")),
            Person("Векла","мірошничка","Folk_MillerWife",true,"Miller",(6.4f,"Well Vekla"),(7.5f,"Sacks"),(9.8f,"Quern"),(12.1f,"Miller table 2"),(13.4f,"Talk Vekla"),(16,"Sacks"),(18.6f,"Miller hearth"),(20.7f,"Miller bed 2")),
            Person("Палажка","знахарка","Folk_Healer",true,"Healer",(5.7f,"Garden 1"),(9,"Rack"),(12.4f,"Healer table 1"),(13.5f,"Garden 1|Porch"),(16.8f,"Square Palazhka"),(19.6f,"Healer hearth"),(20.6f,"Healer bed 1")),
            Person("Мелася","онука знахарки","Folk_HealerGirl",true,"Healer",(6.3f,"Well Melasya"),(7.4f,"Garden 2"),(9.7f,"Talk Melasya"),(11.4f,"Garden 2"),(12.4f,"Healer table 2"),(13.3f,"Rack|Garden 2"),(15.9f,"Talk Melasya 2"),(18.2f,"Healer table 2"),(20.3f,"Healer bed 2")),
        };
        // Nobody is hunted between the houses. The bear that lived on the way here has moved to the oaks.
        host.village=Rect.MinMaxRect(-47,43,9,97);
        var bear=host.wild.First(p=>p.bear && p.herd==0);
        bear.transform.position=Rest(-48,-102);
        PrefabUtility.RecordPrefabInstancePropertyModifications(bear.transform);
        host.folk=folk.ToArray();
        var fire=forge.GetComponent<Lamp>();
        fire.master=anvil;
        fire.keeper=folk[0];
        // At the end, so that the numbers of all other places stay as they were.
        host.sites=host.sites.Where(s=>s && !seats.Contains(s)).Concat(seats).ToArray();
        EditorUtility.SetDirty(host);

        // The land as it was: nothing wild grows through a wall.
        Physics.SyncTransforms();
        foreach(var r in place.GetComponentsInChildren<House>()) foreach(var c in Physics.OverlapBox(r.transform.position+Vector3.up*1.6f,new Vector3(3.9f,1.2f,2.6f),r.transform.rotation).Where(c=>!c.transform.IsChildOf(place) && c is not TerrainCollider)) Debug.Log("ART in the way "+c.name+" "+c.bounds.center);
        BuildWorld.Bake(hamlet,Object.FindAnyObjectByType<Forest>());
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Reach();
    }

    // Can everybody walk to every place of his day?
    public static void Reach()
    {
        if(!host) { EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity"); host=Object.FindAnyObjectByType<HamletServer>(); }
        NavMesh.SamplePosition(Rest(-16,70),out var from,2,NavMesh.AllAreas);
        // The search for a way gives up after some 230 m, so the camp is measured from its own gate, and the gate from the settlement.
        bool camp=NavMesh.SamplePosition(Rest(11,-73),out var gate,2,NavMesh.AllAreas);
        bool town=NavMesh.SamplePosition(Rest(138,43),out var street,2,NavMesh.AllAreas) && place && place.name=="Mostyshche";
        var path=new NavMeshPath();
        int bad=0, all=0;
        void Try(string name,Vector3 p,float spread)
        {
            all++;
            bool on=NavMesh.SamplePosition(p,out var hit,spread,NavMesh.AllAreas);
            float off=on?new Vector2(hit.position.x-p.x,hit.position.z-p.z).magnitude:9;
            bool way=on && NavMesh.CalculatePath(town && p.x>110?street.position:camp && p.z<-40 && !name.StartsWith("Gate")?gate.position:from.position,hit.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete;
            if(way && off<(name.EndsWith("nvil")?1.2f:.33f)) return;
            bad++;
            Debug.Log($"ART bad spot {name} {p:F2} off {off:F2} path {path.status}");
        }
        foreach(var s in Object.FindObjectsByType<Standing>(FindObjectsSortMode.None)) Try(s.name,s.transform.position,1.4f);
        foreach(var s in host.sites.Where(s=>s.kind==SiteKind.Seat)) Try(s.name,s.access.position,1);
        Debug.Log($"ART spots {all} bad {bad} sites {host.sites.Length}");
    }
}
