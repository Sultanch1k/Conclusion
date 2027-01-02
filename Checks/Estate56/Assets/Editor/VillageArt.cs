// Editor-only scene step for block 4A. Run in a CHECK COPY: -executeMethod VillageArt.Import, then VillageArt.Dress
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Unity.AI.Navigation;
using Conclusion.World;
using Object=UnityEngine.Object;

public static class VillageArt
{
    const string Dir="Assets/Art/Characters/", Village="Assets/Art/Village/", Source="D:/CONCLUSION/Tools/Characters/out/";
    static readonly string[] looping={"Idle","Walk","Run","Chop","Gather","Reap","Sleep","Trade","Talk","Hold","Carry"};

    static Texture2D Tex(string name)
    {
        var path=Dir+name+".png";
        var t=(TextureImporter)AssetImporter.GetAtPath(path);
        t.wrapMode=TextureWrapMode.Clamp;
        t.textureCompression=TextureImporterCompression.Uncompressed;
        t.mipmapEnabled=name=="VillagerEye";
        t.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    public static Material Paint(string surface,string hex,string texture="VillagerRamp")
    {
        Directory.CreateDirectory(Dir+"Materials");
        bool own=surface is "Metal" or "Brass" or "Skin" or "Hair" or "Leather" or "Sole" or "Lips" or "Bead";
        var path=Dir+"Materials/"+(surface=="Eye"?"Eye":(own?surface+"_":"Cloth_")+hex)+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m) return m;
        m=new Material(Shader.Find("Universal Render Pipeline/Lit")){enableInstancing=true};
        ColorUtility.TryParseHtmlString("#"+hex,out var c);
        m.SetColor("_BaseColor",c);
        m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+texture+".png"));
        m.SetFloat("_Smoothness",surface switch{"Eye"=>.78f,"Metal"=>.5f,"Brass"=>.6f,"Skin"=>.36f,"Hair"=>.44f,"Leather"=>.42f,"Sole"=>.3f,"Lips"=>.5f,"Bead"=>.6f,_=>.12f});
        m.SetFloat("_Metallic",surface is "Metal"?.35f:surface=="Brass"?.55f:0);
        AssetDatabase.CreateAsset(m,path);
        return m;
    }

    public static void Import()
    {
        AssetDatabase.Refresh();
        Tex("VillagerRamp"); Tex("VillagerEye");
        var path=Dir+"Villager.fbx";
        var mi=(ModelImporter)AssetImporter.GetAtPath(path);
        mi.animationType=ModelImporterAnimationType.Generic;
        mi.importNormals=ModelImporterNormals.Import;
        mi.importTangents=ModelImporterTangents.None;
        mi.importBlendShapes=mi.importCameras=mi.importLights=false;
        mi.SaveAndReimport();
        var go=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
        go.name="Villager";
        var bones=go.GetComponentsInChildren<Transform>().GroupBy(t=>t.name).ToDictionary(g=>g.Key,g=>g.First());
        // Node transforms carry an animated frame. Restore the modelled rest pose from the bind matrices, parents first.
        var rest=new Dictionary<Transform,Matrix4x4>();
        foreach(var skin in go.GetComponentsInChildren<SkinnedMeshRenderer>())
            for(int i=0;i<skin.bones.Length;i++) rest[skin.bones[i]]=skin.transform.localToWorldMatrix*skin.sharedMesh.bindposes[i].inverse;
        foreach(var t in go.GetComponentsInChildren<Transform>())
            if(rest.TryGetValue(t,out var m)) t.SetPositionAndRotation(m.GetPosition(),m.rotation);
        Debug.Log("ART head "+bones["Head"].position+" leftHand "+bones["LeftHand"].position+" toes "+bones["LeftToes"].position);
        // The mesh rests in an A pose. The avatar needs a T pose reference.
        foreach(var side in new[]{"Left","Right"})
        {
            var x=side=="Left"?Vector3.left:Vector3.right;
            foreach(var (a,b) in new[]{("UpperArm","LowerArm"),("LowerArm","Hand")})
            {
                var t=bones[side+a];
                t.rotation=Quaternion.FromToRotation(bones[side+b].position-t.position,x)*t.rotation;
            }
        }
        var human=new List<HumanBone>();
        void Map(string bone,string name)=>human.Add(new HumanBone{boneName=bone,humanName=name,limit=new HumanLimit{useDefaultValues=true}});
        foreach(var b in new[]{"Hips","Spine","Chest","Neck","Head"}) Map(b,b);
        foreach(var side in new[]{"Left","Right"})
            foreach(var b in new[]{"Shoulder","UpperArm","LowerArm","Hand","UpperLeg","LowerLeg","Foot","Toes"}) Map(side+b,side+b);
        var skeleton=go.GetComponentsInChildren<Transform>().Where(t=>!t.GetComponent<Renderer>())
            .Select(t=>new SkeletonBone{name=t==go.transform?"Villager(Clone)":t.name,position=t.localPosition,rotation=t.localRotation,scale=t.localScale}).ToArray();
        Object.DestroyImmediate(go);
        mi.animationType=ModelImporterAnimationType.Human;
        mi.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
        var hd=mi.humanDescription;
        hd.human=human.ToArray(); hd.skeleton=skeleton;
        hd.upperArmTwist=hd.lowerArmTwist=hd.upperLegTwist=hd.lowerLegTwist=.5f; hd.armStretch=hd.legStretch=.05f; hd.hasTranslationDoF=false;
        mi.humanDescription=hd;
        var clips=mi.defaultClipAnimations;
        Debug.Log("ART takes "+string.Join(",",clips.Select(c=>c.takeName)));
        foreach(var c in clips)
        {
            c.name=c.takeName.Split('|').Last();
            c.loopTime=looping.Contains(c.name);
            c.lockRootRotation=c.lockRootHeightY=c.lockRootPositionXZ=true;
            c.keepOriginalOrientation=c.keepOriginalPositionY=c.keepOriginalPositionXZ=true;
        }
        mi.clipAnimations=clips;
        mi.SaveAndReimport();
        var avatar=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
        Debug.Log("ART avatar valid="+(avatar&&avatar.isValid)+" human="+(avatar&&avatar.isHuman));

        var props=(ModelImporter)AssetImporter.GetAtPath(Village+"VillageProps.fbx");
        props.animationType=ModelImporterAnimationType.None;
        props.importNormals=ModelImporterNormals.Import;
        props.importTangents=ModelImporterTangents.None;
        props.SaveAndReimport();
        Controller();
        Prefabs();
        AssetDatabase.SaveAssets();
        SliceAudit.Check();
    }

    static void Controller()
    {
        var path=Dir+"Villager.controller";
        if(File.Exists(path)) AssetDatabase.DeleteAsset(path);
        var clips=AssetDatabase.LoadAllAssetsAtPath(Dir+"Villager.fbx").OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__")).ToDictionary(c=>c.name);
        var ac=AnimatorController.CreateAnimatorControllerAtPath(path);
        ac.AddParameter("Speed",AnimatorControllerParameterType.Float);
        ac.AddParameter(new AnimatorControllerParameter{name="Rate",type=AnimatorControllerParameterType.Float,defaultFloat=1});
        ac.AddParameter("Act",AnimatorControllerParameterType.Int);
        var sm=ac.layers[0].stateMachine;
        var move=ac.CreateBlendTreeInController("Move",out var tree);
        tree.blendParameter="Speed"; tree.useAutomaticThresholds=false;
        tree.AddChild(clips["Idle"],0); tree.AddChild(clips["Walk"],1.5f); tree.AddChild(clips["Run"],4.2f);
        move.speedParameter="Rate"; move.speedParameterActive=true;
        sm.defaultState=move;
        foreach(VillagerPose.Motion m in Enum.GetValues(typeof(VillagerPose.Motion)))
        {
            var state=move;
            if(m!=VillagerPose.Motion.Move) { state=sm.AddState(m.ToString()); state.motion=clips[m.ToString()]; }
            var t=sm.AddAnyStateTransition(state);
            t.AddCondition(AnimatorConditionMode.Equals,(int)m,"Act");
            t.canTransitionToSelf=false; t.hasExitTime=false; t.hasFixedDuration=true; t.duration=m is VillagerPose.Motion.Sleep or VillagerPose.Motion.Jump?.05f:.18f;
        }
        Arms(ac,"Hold",clips["Hold"],AvatarMaskBodyPart.RightArm,AvatarMaskBodyPart.RightFingers);
        Arms(ac,"Carry",clips["Carry"],AvatarMaskBodyPart.LeftArm,AvatarMaskBodyPart.LeftFingers,AvatarMaskBodyPart.RightArm,AvatarMaskBodyPart.RightFingers);
    }

    static void Arms(AnimatorController ac,string name,AnimationClip clip,params AvatarMaskBodyPart[] parts)
    {
        var mask=new AvatarMask{name=name+" mask"};
        for(int i=0;i<(int)AvatarMaskBodyPart.LastBodyPart;i++) mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i,parts.Contains((AvatarMaskBodyPart)i));
        AssetDatabase.AddObjectToAsset(mask,ac);
        var sm=new AnimatorStateMachine{name=name,hideFlags=HideFlags.HideInHierarchy};
        AssetDatabase.AddObjectToAsset(sm,ac);
        ac.AddLayer(new AnimatorControllerLayer{name=name,defaultWeight=0,avatarMask=mask,stateMachine=sm});
        sm.AddState(name).motion=clip;
    }

    public static void Prefabs()
    {
        var json=JObject.Parse(File.ReadAllText(Source+"villager.json"));
        var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Villager.fbx"));
        var visual=go.AddComponent<CharacterVisual>();
        visual.lod=go.AddComponent<LODGroup>();
        var skins=go.GetComponentsInChildren<SkinnedMeshRenderer>(true).ToDictionary(s=>s.name);
        visual.wardrobe=((JObject)json["slots"]).Properties().Select(p=>
        {
            var near=skins[p.Name];
            near.shadowCastingMode=p.Name.StartsWith("Shirt")||p.Name=="Beads"?ShadowCastingMode.On:ShadowCastingMode.On;
            return new WearPart{name=p.Name,slot=Enum.Parse<WearSlot>((string)p.Value),near=near,far=skins[p.Name+"_LOD1"],
                surfaces=near.sharedMaterials.Select(m=>m.name.Split(' ')[0]).ToArray()};
        }).ToArray();
        foreach(var w in visual.wardrobe)
        {
            var other=w.far.sharedMaterials.Select(m=>m.name.Split(' ')[0]).ToArray();
            if(!other.SequenceEqual(w.surfaces)) throw new Exception("LOD surfaces differ: "+w.name);
        }
        var animator=go.GetComponent<Animator>();
        animator.runtimeAnimatorController=AssetDatabase.LoadAssetAtPath<AnimatorController>(Dir+"Villager.controller");
        animator.applyRootMotion=false;
        animator.cullingMode=AnimatorCullingMode.CullUpdateTransforms;
        Directory.CreateDirectory(Dir+"Outfits");
        CharacterOutfit first=null;
        foreach(var o in ((JObject)json["outfits"]).Properties())
        {
            var path=Dir+"Outfits/"+o.Name+".asset";
            var outfit=AssetDatabase.LoadAssetAtPath<CharacterOutfit>(path);
            if(!outfit) { outfit=ScriptableObject.CreateInstance<CharacterOutfit>(); AssetDatabase.CreateAsset(outfit,path); }
            outfit.parts=((string)o.Value["parts"]).Split(' ');
            outfit.scale=(float)o.Value["scale"];
            outfit.dyes=((JObject)o.Value["colors"]).Properties().Select(c=>new Dye{surface=c.Name,material=Paint(c.Name,(string)c.Value)})
                .Append(new Dye{surface="Wood",material=Paint("Wood","8A5F3A")}).Append(new Dye{surface="Metal",material=Paint("Metal","99A2A6")})
                .Append(new Dye{surface="Eye",material=Paint("Eye","FFFFFF","VillagerEye")}).ToArray();
            EditorUtility.SetDirty(outfit);
            first??=outfit;
        }
        visual.Apply(first);
        PrefabUtility.SaveAsPrefabAsset(go,Dir+"Villager.prefab");
        Object.DestroyImmediate(go);

    }

    public static void Props()
    {
        var colors=JObject.Parse(File.ReadAllText(Source+"props.json"));
        var kit=AssetDatabase.LoadAssetAtPath<GameObject>(Village+"VillageProps.fbx");
        foreach(var n in new[]{"MarketStall","Tree_Linden","Tree_Oak","Tree_Birch"})
        {
            var root=new GameObject(n);
            var rs=new List<Renderer>();
            foreach(var suffix in new[]{"","_LOD1"})
            {
                var src=kit.GetComponentsInChildren<MeshRenderer>(true).Single(r=>r.name==n+suffix);
                var part=new GameObject(n+suffix);
                part.transform.SetParent(root.transform,false);
                part.transform.localRotation=src.transform.localRotation;
                part.transform.localScale=src.transform.lossyScale;
                part.AddComponent<MeshFilter>().sharedMesh=src.GetComponent<MeshFilter>().sharedMesh;
                var r=part.AddComponent<MeshRenderer>();
                r.sharedMaterials=src.sharedMaterials.Select(m=>Paint(m.name.Split(' ')[0],(string)colors[m.name.Split(' ')[0]])).ToArray();
                rs.Add(r);
            }
            var lod=root.AddComponent<LODGroup>();
            lod.SetLODs(new[]{new LOD(.22f,new[]{rs[0]}),new LOD(.008f,new[]{rs[1]})});
            lod.RecalculateBounds();
            void Box(Vector3 c,Vector3 s){ var b=root.AddComponent<BoxCollider>(); b.center=c; b.size=s; }
            if(n=="MarketStall")
            {
                Box(new Vector3(0,.5f,.55f),new Vector3(3.5f,1,.84f));
                Box(new Vector3(0,.4f,-.62f),new Vector3(3.3f,.8f,.42f));
                Box(new Vector3(-1.1f,.3f,1.3f),new Vector3(1,.6f,.5f));
                foreach(float x in new[]{-1.55f,1.55f}) Box(new Vector3(x,1.2f,0),new Vector3(.12f,2.4f,1.75f));
            }
            else { var c=root.AddComponent<CapsuleCollider>(); c.center=Vector3.up*1.2f; c.height=2.4f; c.radius=.28f; }
            Debug.Log("ART "+n+" bounds "+rs[0].bounds);
            PrefabUtility.SaveAsPrefabAsset(root,Village+n+".prefab");
            Object.DestroyImmediate(root);
        }
    }

    static GameObject Place(string asset,Transform parent,Vector3 at,float angle,float scale=1)
    {
        var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(asset),parent);
        g.transform.SetPositionAndRotation(at,Quaternion.Euler(0,angle,0));
        g.transform.localScale=Vector3.one*scale;
        return g;
    }
    public static void Wear(GameObject actor,string outfit)
    {
        var pose=actor.GetComponent<VillagerPose>();
        if(!pose) pose=actor.AddComponent<VillagerPose>();
        if(pose.figure) Object.DestroyImmediate(pose.figure.gameObject);
        var g=Place(Dir+"Villager.prefab",actor.transform,actor.transform.position,actor.transform.eulerAngles.y);
        g.name="Figure";
        pose.figure=g.transform;
        pose.animator=g.GetComponent<Animator>();
        pose.visual=g.GetComponent<CharacterVisual>();
        pose.visual.Apply(AssetDatabase.LoadAssetAtPath<CharacterOutfit>(Dir+"Outfits/"+outfit+".asset"));
    }

    public static void Dress()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        var host=Object.FindAnyObjectByType<HamletServer>();
        Wear(host.player.gameObject,"Hero");
        foreach(var r in host.family) Wear(r.gameObject,r.id=="Оксана"?"Oksana":"Ostap");
        var root=GameObject.Find("Market & grove").transform;
        foreach(var t in root.Cast<Transform>().Where(t=>t.name=="building_market_green").ToArray()) Object.DestroyImmediate(t.gameObject);
        Place(Village+"MarketStall.prefab",root,new Vector3(6,0,-1.35f),180);
        // The stand keeps its WorldSite and interaction point, only the look changes.
        var vendor=host.trader.gameObject;
        foreach(var t in vendor.transform.Cast<Transform>().Where(t=>t!=host.trader.access).ToArray()) Object.DestroyImmediate(t.gameObject);
        var counter=host.trader.access.position;
        vendor.transform.SetPositionAndRotation(new Vector3(6,0,-1.42f),Quaternion.Euler(0,180,0));
        host.trader.access.position=counter;
        Wear(vendor,"Mykyta");
        var spots=new Dictionary<string,Vector3>{{"crate_open",new(3.45f,0,-2.05f)},{"barrel",new(8.35f,0,-1.2f)},{"crate_A_big",new(8.55f,0,-2.2f)},{"bucket_arrows",new(8.55f,.84f,-2.2f)}};
        int sack=0;
        foreach(Transform t in root)
        {
            if(spots.TryGetValue(t.name,out var p)) t.position=p;
            if(t.name=="sack") t.position=sack++==0?new Vector3(3.35f,0,-1.05f):new Vector3(3.85f,0,-1.25f);
        }
        string[] kinds={"Tree_Linden","Tree_Birch","Tree_Oak","Tree_Birch","Tree_Linden"};
        int n=0;
        foreach(var t in root.Cast<Transform>().Where(t=>t.name.StartsWith("tree_single")).ToArray())
        {
            Place(Village+kinds[n%5]+".prefab",root,t.position+new Vector3(.4f*Mathf.Sin(n*7),0,.5f*Mathf.Cos(n*5)),n*67,1.12f+.24f*Mathf.Sin(n*3));
            Object.DestroyImmediate(t.gameObject);
            n++;
        }
        Light();
        var surface=Object.FindAnyObjectByType<NavMeshSurface>();
        Physics.SyncTransforms();
        surface.BuildNavMesh();
        AssetDatabase.CreateAsset(surface.navMeshData,"Assets/Hamlet/HamletNav.asset");
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        SliceAudit.Check();
    }

    // Work trees keep their WorldSite, only the lower branches leave room for the axe.
    public static void RaiseWorkTrees()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        foreach(var s in Object.FindObjectsByType<WorldSite>().Where(s=>s.kind==SiteKind.Timber))
            foreach(Transform t in s.transform)
                if(t.name=="Fir")
                {
                    t.localPosition+=Vector3.up*.85f;
                    t.localScale=Vector3.Scale(t.localScale,new Vector3(.8f,.92f,.8f));
                }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        SliceAudit.Check();
    }

    public static void Relight()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        Light();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        SliceAudit.Check();
    }

    static void Light()
    {
        var sun=RenderSettings.sun;
        Debug.Log($"ART light before: sun {sun.intensity} {sun.color} {sun.transform.eulerAngles} shadow {sun.shadowStrength} ambient {RenderSettings.ambientMode} {RenderSettings.ambientLight} {RenderSettings.ambientSkyColor} volumes "+string.Join(",",Object.FindObjectsByType<Volume>().Select(v=>v.name+":"+v.sharedProfile)));
        sun.color=new Color(1,.925f,.80f);
        sun.intensity=1.45f;
        sun.shadowStrength=.74f;
        sun.shadows=LightShadows.Soft;
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.74f,.80f,.88f);
        RenderSettings.ambientEquatorColor=new Color(.76f,.73f,.66f);
        RenderSettings.ambientGroundColor=new Color(.50f,.46f,.37f);
        var path="Assets/Hamlet/MainWorldLook.asset";
        if(AssetDatabase.LoadAssetAtPath<VolumeProfile>(path) is {} old)
        {
            old.TryGet<ColorAdjustments>(out var tone); tone.postExposure.Override(.24f); tone.saturation.Override(8);
            EditorUtility.SetDirty(tone);
            return;
        }
        var profile=ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile,path);
        T Add<T>() where T:VolumeComponent { var c=profile.Add<T>(true); c.SetAllOverridesTo(false); AssetDatabase.AddObjectToAsset(c,profile); return c; }
        Add<Tonemapping>().mode.Override(TonemappingMode.Neutral);
        var b=Add<Bloom>(); b.threshold.Override(1.05f); b.intensity.Override(.28f); b.scatter.Override(.62f);
        var a=Add<ColorAdjustments>(); a.postExposure.Override(.24f); a.contrast.Override(7); a.saturation.Override(8);
        var w=Add<WhiteBalance>(); w.temperature.Override(5);
        var v=Add<Vignette>(); v.intensity.Override(.17f); v.smoothness.Override(.55f);
        var g=new GameObject("Look • soft light").AddComponent<Volume>();
        g.isGlobal=true; g.priority=1; g.sharedProfile=profile;
        Camera.main.GetUniversalAdditionalCameraData().renderPostProcessing=true;
        EditorUtility.SetDirty(profile);
    }
}
