// Editor-only step for block 29. CHECK COPY: -executeMethod StudyArt.Build brings in the book, the reading pose and the icon, and gives the book to everybody who can read at home.
using System;
using System.IO;
using System.Linq;
using Conclusion.World;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

static class StudyArt
{
    const string Dir="Assets/Art/Characters/", Village="Assets/Art/Village/", Shelf="Assets/Art/Village/Study/", Source="D:/CONCLUSION/Tools/Characters/out/", Icons="Assets/UI/Icons/";

    static ModelImporter Import(string from,string to)
    {
        File.Copy(from,to,true);
        AssetDatabase.ImportAsset(to);
        return (ModelImporter)AssetImporter.GetAtPath(to);
    }

    public static void Build()
    {
        if(!AssetDatabase.IsValidFolder("Assets/Art/Village/Study")) AssetDatabase.CreateFolder("Assets/Art/Village","Study");
        var book=Book();
        var read=Pose();
        Icon();
        var (grip,metre)=Hold(book,read);
        var kin=PrefabUtility.LoadPrefabContents(Dir+"Kin.prefab");
        Give(kin.GetComponent<VillagerPose>(),grip,metre);
        PrefabUtility.SaveAsPrefabAsset(kin,Dir+"Kin.prefab");
        PrefabUtility.UnloadPrefabContents(kin);
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        foreach(var r in Object.FindObjectsByType<Relative>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            var pose=r.GetComponent<VillagerPose>();
            Give(pose,grip,metre);
            EditorUtility.SetDirty(pose);
            PrefabUtility.RecordPrefabInstancePropertyModifications(pose);
            Debug.Log($"ART reader {r.name} prefab {PrefabUtility.IsPartOfPrefabInstance(r)} hand scale {pose.animator.GetBoneTransform(HumanBodyBones.LeftHand).lossyScale.x:F3}");
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("ART study done");
    }
    static void Give(VillagerPose p,Grip grip,float metre) { p.book=grip; p.metre=metre; }

    static GameObject Book()
    {
        var mi=Import(Source+"Book.fbx",Shelf+"Book.fbx");
        mi.animationType=ModelImporterAnimationType.None;
        mi.importNormals=ModelImporterNormals.Import;
        mi.importTangents=ModelImporterTangents.None;
        mi.importCameras=mi.importLights=false;
        mi.isReadable=true;
        mi.SaveAndReimport();
        Homestead.Colors(Source+"study.json");
        var src=AssetDatabase.LoadAssetAtPath<GameObject>(Shelf+"Book.fbx").GetComponentInChildren<MeshRenderer>(true);
        var root=new GameObject("Book");
        var g=new GameObject("Pages");
        g.transform.SetParent(root.transform,false);
        g.transform.localRotation=src.transform.localRotation;
        g.transform.localScale=src.transform.lossyScale;
        g.AddComponent<MeshFilter>().sharedMesh=src.GetComponent<MeshFilter>().sharedMesh;
        var r=g.AddComponent<MeshRenderer>();
        r.sharedMaterials=src.sharedMaterials.Select(m=>
        {
            var name=m.name.Split(' ')[0];
            var old=AssetDatabase.LoadAssetAtPath<Material>(Village+"Materials/"+name+".mat");
            return old?old:Homestead.Paint(name);
        }).ToArray();
        Debug.Log($"ART book {r.bounds.min:F3} {r.bounds.max:F3} {string.Join(" ",r.sharedMaterials.Select(m=>m?AssetDatabase.GetAssetPath(m):"NONE"))}");
        var saved=PrefabUtility.SaveAsPrefabAsset(root,Shelf+"Book.prefab");
        Object.DestroyImmediate(root);
        return saved;
    }

    static AnimationClip Pose()
    {
        var path=Dir+"Study.fbx";
        var mi=Import(Source+"Study.fbx",path);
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
        var read=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c=>c.name=="Read");
        var ac=AssetDatabase.LoadAssetAtPath<AnimatorController>(Dir+"Villager.controller");
        var sm=ac.layers[0].stateMachine;
        foreach(var old in sm.states.Where(s=>s.state.name=="Read").ToArray()) sm.RemoveState(old.state);
        var state=sm.AddState("Read");
        state.motion=read;
        var t=sm.AddAnyStateTransition(state);
        t.AddCondition(AnimatorConditionMode.Equals,(int)VillagerPose.Motion.Read,"Act");
        t.canTransitionToSelf=false; t.hasExitTime=false; t.hasFixedDuration=true; t.duration=.3f;
        EditorUtility.SetDirty(ac);
        Debug.Log($"ART read {read.length} human {read.isHumanMotion} states {string.Join(", ",sm.states.Select(s=>s.state.name))}");
        return read;
    }

    static void Icon()
    {
        var kit=Resources.Load<UiKit>("UiKit");
        var to=Icons+"a_Book.png";
        File.Copy(Source+"icons/a_Book.png",to,true);
        if(!File.Exists(to+".meta")) File.WriteAllLines(to+".meta",File.ReadAllLines(Icons+"a_Work.png.meta").Select(x=>x.StartsWith("guid:")?"guid: "+Guid.NewGuid().ToString("N"):x));
        AssetDatabase.ImportAsset(to);
        var icon=AssetDatabase.LoadAssetAtPath<Texture2D>(to);
        if(!kit.symbols.Contains(icon)) kit.symbols=kit.symbols.Append(icon).ToArray();
        EditorUtility.SetDirty(kit);
        Debug.Log($"ART symbols {kit.symbols.Length} empty {kit.symbols.Count(s=>!s)}");
    }

    // Both hands are at the edges of the book and the pages look into the eyes. It hangs on the left hand, the right one turns the page.
    static (Grip,float) Hold(GameObject book,AnimationClip read)
    {
        var g=PrefabUtility.LoadPrefabContents(Dir+"Kin.prefab");
        var pose=g.GetComponent<VillagerPose>();
        var body=pose.animator;
        body.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        var play=UnityEngine.Playables.AnimationPlayableUtilities.PlayClip(body,read,out var graph);
        UnityEngine.Playables.PlayableExtensions.SetTime(play,read.length*.5f); graph.Evaluate(0);
        Transform left=body.GetBoneTransform(HumanBodyBones.LeftHand), right=body.GetBoneTransform(HumanBodyBones.RightHand), head=body.GetBoneTransform(HumanBodyBones.Head);
        Vector3 Palm(Transform hand,Transform elbow)=>hand.position+(hand.position-elbow.position).normalized*.065f;
        var a=Palm(left,body.GetBoneTransform(HumanBodyBones.LeftLowerArm)); var b=Palm(right,body.GetBoneTransform(HumanBodyBones.RightLowerArm));
        var ahead=Vector3.ProjectOnPlane((a+b)/2-head.position,Vector3.up).normalized;
        var centre=(a+b)/2+Vector3.up*.035f+ahead*.03f;
        var eyes=head.position+Vector3.up*.10f+ahead*.08f;
        var normal=(eyes-centre).normalized;
        var up=Vector3.ProjectOnPlane(ahead+Vector3.up*.6f,normal).normalized;
        // Which way the pages look in the model: from the cover to the paper.
        var r=book.GetComponentInChildren<MeshRenderer>(); var mesh=r.GetComponent<MeshFilter>().sharedMesh; var v=mesh.vertices;
        Vector3 Mean(string surface) { var t=mesh.GetTriangles(Array.FindIndex(r.sharedMaterials,m=>m.name==surface)); return t.Aggregate(Vector3.zero,(s,i)=>s+r.transform.TransformPoint(v[i]))/t.Length; }
        var face=Mathf.Sign(Mean("Page").z-Mean("Cover").z)*Vector3.forward;
        var turn=Quaternion.LookRotation(normal,up)*Quaternion.Inverse(Quaternion.LookRotation(face,Vector3.up));
        var grip=new Grip{thing=book,when=VillagerPose.Motion.Read,left=true,at=left.InverseTransformPoint(centre),lie=Quaternion.Inverse(left.rotation)*turn};
        float metre=1/left.lossyScale.x;
        Debug.Log($"ART hold hands {Vector3.Distance(a,b):F3} apart, book {centre:F3} eyes {eyes:F3} normal {normal:F2} up {up:F2} face {face} metre {metre:F3} at {grip.at:F4}");
        graph.Destroy();
        PrefabUtility.UnloadPrefabContents(g);
        return (grip,metre);
    }
}
