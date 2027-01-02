// Imports the short blows and puts them on a layer of their own, so that the legs keep walking. CHECK COPY only.
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
public static class Blows
{
    const string Dir="Assets/Art/Characters/";
    public static void Import()
    {
        AssetDatabase.Refresh();
        var path=Dir+"Blows.fbx";
        var mi=(ModelImporter)AssetImporter.GetAtPath(path);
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
            c.loopTime=false;
            c.lockRootRotation=c.lockRootHeightY=c.lockRootPositionXZ=true;
            c.keepOriginalOrientation=c.keepOriginalPositionY=c.keepOriginalPositionXZ=true;
        }
        mi.clipAnimations=clips;
        mi.SaveAndReimport();
        var moves=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__")).ToArray();
        Debug.Log("ART blows "+string.Join(", ",moves.Select(c=>c.name+" "+c.length+" human "+c.isHumanMotion)));
        var ac=AssetDatabase.LoadAssetAtPath<AnimatorController>(Dir+"Villager.controller");
        int at=System.Array.FindIndex(ac.layers,l=>l.name=="Blow");
        if(at>=0) ac.RemoveLayer(at);
        var on=new[]{AvatarMaskBodyPart.Body,AvatarMaskBodyPart.Head,AvatarMaskBodyPart.LeftArm,AvatarMaskBodyPart.RightArm,AvatarMaskBodyPart.LeftFingers,AvatarMaskBodyPart.RightFingers};
        var mask=new AvatarMask{name="Blow mask"};
        for(int i=0;i<(int)AvatarMaskBodyPart.LastBodyPart;i++) mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i,on.Contains((AvatarMaskBodyPart)i));
        AssetDatabase.AddObjectToAsset(mask,ac);
        var sm=new AnimatorStateMachine{name="Blow",hideFlags=HideFlags.HideInHierarchy};
        AssetDatabase.AddObjectToAsset(sm,ac);
        ac.AddLayer(new AnimatorControllerLayer{name="Blow",defaultWeight=0,avatarMask=mask,stateMachine=sm});
        foreach(var n in new[]{"Hew","Slash","Back","Punch"}) sm.AddState(n).motion=moves.First(c=>c.name==n);
        EditorUtility.SetDirty(ac);
        AssetDatabase.SaveAssets();
        Debug.Log("ART layers "+string.Join(", ",ac.layers.Select(l=>l.name)));
    }
}
