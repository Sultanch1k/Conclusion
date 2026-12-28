// Editor-only step after block 35. CHECK COPY: -executeMethod CharmArt.Build adds the finer parts for grown women, their manner of standing and walking
// and the colours of eyes, then dresses everybody of the scene again. Villager.fbx, its avatar and its controller stay as they are.
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Conclusion.World;
using Object=UnityEngine.Object;

public static class CharmArt
{
    const string Dir="Assets/Art/Characters/", From="D:/CONCLUSION/Tools/Characters/out/", Icons="Assets/UI/Icons/";

    static Material Eye(string tone)
    {
        var path=Dir+"Materials/Eye_"+tone+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        var tex=Dir+"Iris_"+tone+".png";
        File.Copy(From+"Iris_"+tone+".png",tex,true);
        AssetDatabase.ImportAsset(tex);
        var ti=(TextureImporter)AssetImporter.GetAtPath(tex);
        ti.wrapMode=TextureWrapMode.Clamp; ti.textureCompression=TextureImporterCompression.Uncompressed; ti.mipmapEnabled=true;
        ti.SaveAndReimport();
        if(!m) { m=new Material(AssetDatabase.LoadAssetAtPath<Material>(Dir+"Materials/Eye.mat")); AssetDatabase.CreateAsset(m,path); }
        m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(tex));
        EditorUtility.SetDirty(m);
        return m;
    }

    static void Import(string path)
    {
        File.Copy(From+"Charm.fbx",path,true);
        AssetDatabase.ImportAsset(path);
        var mi=(ModelImporter)AssetImporter.GetAtPath(path);
        mi.importNormals=ModelImporterNormals.Import; mi.importTangents=ModelImporterTangents.None;
        mi.importBlendShapes=mi.importCameras=mi.importLights=false;
        mi.animationType=ModelImporterAnimationType.Human;
        mi.avatarSetup=ModelImporterAvatarSetup.CopyFromOther;
        mi.sourceAvatar=AssetDatabase.LoadAllAssetsAtPath(Dir+"Villager.fbx").OfType<Avatar>().First();
        mi.animationCompression=ModelImporterAnimationCompression.Off;
        var clips=mi.defaultClipAnimations;
        foreach(var c in clips)
        {
            c.name=c.takeName.Split('|').Last();
            c.loopTime=c.lockRootRotation=c.lockRootHeightY=c.lockRootPositionXZ=true;
            c.keepOriginalOrientation=c.keepOriginalPositionY=c.keepOriginalPositionXZ=true;
        }
        mi.clipAnimations=clips;
        mi.SaveAndReimport();
    }

    public static void Build()
    {
        var path=Dir+"Charm.fbx";
        Import(path);
        var moves=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__")).ToDictionary(c=>c.name);
        Debug.Log("ART charm "+string.Join(", ",moves.Values.Select(c=>c.name+" "+c.length+" human "+c.isHumanMotion)));

        // The same graph with four other moves.
        var way=Dir+"Woman.overrideController";
        var manner=AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(way);
        if(!manner) { manner=new AnimatorOverrideController(); AssetDatabase.CreateAsset(manner,way); }
        manner.runtimeAnimatorController=AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Dir+"Villager.controller");
        var pairs=new List<KeyValuePair<AnimationClip,AnimationClip>>();
        manner.GetOverrides(pairs);
        manner.ApplyOverrides(pairs.Select(p=>new KeyValuePair<AnimationClip,AnimationClip>(p.Key,moves.TryGetValue(p.Key.name+"W",out var c)?c:null)).ToList());
        EditorUtility.SetDirty(manner);

        // The parts hang on the bones of the common figure.
        var slots=(JObject)JObject.Parse(File.ReadAllText(From+"charm.json"));
        var kit=AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<SkinnedMeshRenderer>(true).ToDictionary(s=>s.name);
        var g=PrefabUtility.LoadPrefabContents(Dir+"Villager.prefab");
        var visual=g.GetComponent<CharacterVisual>();
        var bones=g.GetComponentsInChildren<Transform>(true).GroupBy(t=>t.name).ToDictionary(x=>x.Key,x=>x.First());
        var like=visual.Find("Head_F");
        SkinnedMeshRenderer Hang(string name)
        {
            var src=kit[name];
            var old=visual.transform.Cast<Transform>().FirstOrDefault(t=>t.name==name);
            var o=old?old.gameObject:new GameObject(name);
            o.transform.SetParent(like.near.transform.parent,false);
            o.transform.SetLocalPositionAndRotation(like.near.transform.localPosition,like.near.transform.localRotation);
            o.transform.localScale=like.near.transform.localScale;
            o.layer=like.near.gameObject.layer;
            var r=o.GetComponent<SkinnedMeshRenderer>();
            if(!r) r=o.AddComponent<SkinnedMeshRenderer>();
            r.sharedMesh=src.sharedMesh;
            r.bones=src.bones.Select(b=>bones[b.name]).ToArray();
            r.rootBone=bones[src.rootBone.name];
            r.localBounds=src.localBounds;
            r.sharedMaterials=src.sharedMaterials;
            r.shadowCastingMode=like.near.shadowCastingMode;
            o.SetActive(false);
            return r;
        }
        var parts=visual.wardrobe.Where(w=>slots[w.name]==null).ToList();
        foreach(var p in slots.Properties())
        {
            var near=Hang(p.Name); var far=Hang(p.Name+"_LOD1");
            var names=near.sharedMaterials.Select(m=>m.name.Split(' ')[0]).ToArray();
            if(!far.sharedMaterials.Select(m=>m.name.Split(' ')[0]).SequenceEqual(names)) throw new Exception("LOD surfaces differ: "+p.Name);
            parts.Add(new WearPart{name=p.Name,slot=Enum.Parse<WearSlot>((string)p.Value),near=near,far=far,surfaces=names});
        }
        visual.wardrobe=parts.ToArray();
        PrefabUtility.SaveAsPrefabAsset(g,Dir+"Villager.prefab");
        PrefabUtility.UnloadPrefabContents(g);

        // Looks: women get the new parts and the new manner, everybody a colour of eyes.
        var done=new List<string>();
        foreach(var o in JObject.Parse(File.ReadAllText(From+"kin.json")).Properties())
        {
            var look=AssetDatabase.LoadAssetAtPath<CharacterOutfit>(Dir+"Outfits/"+o.Name+".asset");
            if(!look) throw new Exception("No look "+o.Name);
            var colors=(JObject)o.Value["colors"];
            var worn=((string)o.Value["parts"]).Split(' ');
            foreach(var w in worn) if(parts.All(p=>p.name!=w)) throw new Exception("No part "+w);
            look.parts=worn;
            look.dyes=look.dyes.Select(d=>d.surface=="Eye"?colors["Iris"]==null?d:new Dye{surface="Eye",material=Eye((string)colors["Iris"])}
                :d.surface=="Lips" && colors["Lips"]!=null?new Dye{surface="Lips",material=VillageArt.Paint("Lips",(string)colors["Lips"])}:d).ToArray();
            look.manner=worn.Contains("Head_W")?manner:null;
            EditorUtility.SetDirty(look);
            done.Add(o.Name);
            var icon=From+"icons/p_"+o.Name+".png";
            if(worn.Contains("Head_W") && File.Exists(icon)) { File.Copy(icon,Icons+"p_"+o.Name+".png",true); AssetDatabase.ImportAsset(Icons+"p_"+o.Name+".png"); }
        }
        AssetDatabase.SaveAssets();
        Dress(done);
    }

    // Everybody who stands in the scene or in a prefab puts the new clothes on.
    static void Dress(List<string> names)
    {
        foreach(var id in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Art"}))
        {
            var path=AssetDatabase.GUIDToAssetPath(id);
            if(path.EndsWith("/Villager.prefab")) continue;
            var o=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var look=o.GetComponentInChildren<CharacterVisual>(true);
            if(!look || !look.outfit) continue;
            Debug.Log("ART prefab "+path+" wears "+look.outfit.name+" parts "+look.wardrobe.Length);
        }
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        int n=0;
        foreach(var v in Object.FindObjectsByType<CharacterVisual>(FindObjectsInactive.Include))
        {
            if(!v.outfit || !names.Contains(v.outfit.name)) continue;
            v.Apply(v.outfit);
            foreach(var p in v.wardrobe)
                foreach(var r in new[]{p.near,p.far}) { PrefabUtility.RecordPrefabInstancePropertyModifications(r); PrefabUtility.RecordPrefabInstancePropertyModifications(r.gameObject); }
            foreach(var c in new Component[]{v.transform,v,v.lod,v.GetComponent<Animator>()}) if(c) PrefabUtility.RecordPrefabInstancePropertyModifications(c);
            if(v.outfit.manner) Debug.Log("ART woman "+v.outfit.name+" on "+v.transform.parent?.name);
            n++;
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("ART charm dressed "+n);
        SliceAudit.Check();
    }
}
