// Editor-only step for block 4B. Run in a CHECK COPY: -executeMethod Polish.Assets, then Polish.Scene
using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.AI;
using UnityEngine.UIElements;
using Conclusion.World;
using Object=UnityEngine.Object;

public static class Polish
{
    const string Ui="Assets/UI/", Snd="Assets/Art/Sounds/";
    static T Make<T>(string path) where T:ScriptableObject
    {
        var a=AssetDatabase.LoadAssetAtPath<T>(path);
        if(!a) { a=ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(a,path); }
        return a;
    }
    static AudioClip Clip(string n) => AssetDatabase.LoadAssetAtPath<AudioClip>(Snd+n+".wav") ?? throw new Exception(n);
    static AudioClip[] Clips(string n,int count) => Enumerable.Range(0,count).Select(i=>Clip(n+"_"+i)).ToArray();

    public static void Assets()
    {
        AssetDatabase.Refresh();
        VillageArt.Import();
        // Dyes that no outfit or prop uses any more.
        var used=AssetDatabase.GetDependencies(Directory.GetFiles("Assets/Art","*.prefab",SearchOption.AllDirectories).Concat(Directory.GetFiles("Assets/Art/Characters/Outfits","*.asset")).Append("Assets/Scenes/MainWorld.unity").ToArray(),true).ToHashSet();
        foreach(var m in Directory.GetFiles("Assets/Art/Characters/Materials","*.mat").Select(p=>p.Replace('\\','/')))
            if(!used.Contains(m)) { Debug.Log("ART unused "+m); AssetDatabase.DeleteAsset(m); }
        foreach(var p in Directory.GetFiles(Ui+"Icons","*.png"))
        {
            var t=(TextureImporter)AssetImporter.GetAtPath(p.Replace('\\','/'));
            t.textureType=TextureImporterType.GUI; t.mipmapEnabled=true; t.alphaIsTransparency=true; t.wrapMode=TextureWrapMode.Clamp;
            t.npotScale=TextureImporterNPOTScale.None; t.textureCompression=TextureImporterCompression.Uncompressed;
            t.SaveAndReimport();
        }
        foreach(var p in Directory.GetFiles(Snd,"*.wav"))
        {
            var a=(AudioImporter)AssetImporter.GetAtPath(p.Replace('\\','/'));
            bool bed=p.Contains("amb_");
            var s=a.defaultSampleSettings;
            s.loadType=bed?AudioClipLoadType.CompressedInMemory:AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat=bed?AudioCompressionFormat.Vorbis:AudioCompressionFormat.ADPCM; s.quality=.6f;
            a.defaultSampleSettings=s; a.forceToMono=!bed;
            a.SaveAndReimport();
        }
        var k=Make<SoundKit>(Snd+"SoundKit.asset");
        k.steps=Clips("step",4); k.chops=Clips("chop",3); k.picks=Clips("pick",3); k.rustles=Clips("rustle",3); k.reaps=Clips("reap",2);
        k.jump=Clip("jump"); k.land=Clip("land"); k.craft=Clip("craft"); k.day=Clip("amb_day"); k.night=Clip("amb_night");
        k.open=Clip("ui_open"); k.close=Clip("ui_close"); k.click=Clip("ui_click"); k.hover=Clip("ui_hover"); k.done=Clip("ui_done"); k.error=Clip("ui_error"); k.talk=Clip("ui_talk"); k.coins=Clip("coins"); k.item=Clip("item");
        EditorUtility.SetDirty(k);
        var u=Make<UiKit>(Ui+"Resources/UiKit.asset");
        Texture2D Icon(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(Ui+"Icons/"+n+".png") ?? throw new Exception(n);
        u.items=Enumerable.Range(0,(int)Item.Count).Select(i=>Icon(((Item)i).ToString())).ToArray();
        u.symbols=Directory.GetFiles(Ui+"Icons","*.png").Select(Path.GetFileNameWithoutExtension).Where(n=>n[1]=='_').Select(Icon).ToArray();
        u.style=AssetDatabase.LoadAssetAtPath<StyleSheet>(Ui+"Game.uss");
        u.sounds=k;
        EditorUtility.SetDirty(u);
        var panel=Make<PanelSettings>(Ui+"GamePanel.asset");
        panel.themeStyleSheet=AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(Ui+"Runtime.tss");
        panel.scaleMode=PanelScaleMode.ScaleWithScreenSize; panel.referenceResolution=new Vector2Int(1600,900);
        panel.screenMatchMode=PanelScreenMatchMode.MatchWidthOrHeight; panel.match=1;
        EditorUtility.SetDirty(panel);
        u.panel=panel;
        EditorUtility.SetDirty(u);

        // The calendar is slower, hands are not: a day lasts 20 real minutes, wheat ripens in 3.
        var farm=AssetDatabase.LoadAssetAtPath<FarmConfig>("Assets/Configs/QuickFarm.asset");
        farm.workPace=10; farm.growHours=3.6f; farm.normal=1; farm.fast=2; farm.faster=4; farm.wait=8;
        EditorUtility.SetDirty(farm);
        var market=AssetDatabase.LoadAssetAtPath<MarketConfig>("Assets/Configs/Market.asset");
        market.renewalHours=4;
        EditorUtility.SetDirty(market);
        AssetDatabase.SaveAssets();
        Debug.Log($"ART kit items {u.items.Length} symbols {u.symbols.Length} theme {panel.themeStyleSheet} style {u.style}");
        SliceAudit.Check();
    }

    static AudioSource Source(GameObject g,bool world)
    {
        var s=g.AddComponent<AudioSource>();
        s.playOnAwake=false; s.spatialBlend=world?1:0; s.dopplerLevel=0; s.rolloffMode=AudioRolloffMode.Linear; s.minDistance=5; s.maxDistance=26;
        return s;
    }

    static void Hands(GameObject actor)
    {
        const string path="Assets/Art/Items/HandItems.fbx";
        var mi=(ModelImporter)AssetImporter.GetAtPath(path);
        mi.animationType=ModelImporterAnimationType.None; mi.importNormals=ModelImporterNormals.Import; mi.importTangents=ModelImporterTangents.None;
        mi.bakeAxisConversion=true;
        mi.SaveAndReimport();
        var colors=Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText("D:/CONCLUSION/Tools/Characters/out/items.json"));
        Material Dye(Material m)
        {
            var n=m.name.Split(' ')[0].Substring(2);
            return VillageArt.Paint(n is "steel" or "iron" or "lead"?"Metal":n=="brass"?"Brass":n is "leather" or "dark"?"Leather":n,(string)colors[n]);
        }
        var view=actor.GetComponent<HandView>();
        if(!view) view=actor.AddComponent<HandView>();
        view.pose=actor.GetComponent<VillagerPose>();
        var found=AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<MeshRenderer>(true).ToDictionary(r=>r.name);
        HeldItem Make(Item i,bool bulky,float size,Vector3 offset=default,Vector3 turn=default)
        {
            var r=found["Item_"+i];
            Debug.Log($"ART item {i} scale {r.transform.lossyScale} turn {r.transform.eulerAngles} size {r.GetComponent<MeshFilter>().sharedMesh.bounds.size}");
            return new HeldItem{item=i,mesh=r.GetComponent<MeshFilter>().sharedMesh,materials=r.sharedMaterials.Select(Dye).ToArray(),bulky=bulky,size=size*r.transform.lossyScale.x,offset=offset,turn=(Quaternion.Euler(turn)*r.transform.rotation).eulerAngles};
        }
        view.items=new[]{
            Make(Item.Food,false,.17f,new Vector3(0,.05f,.03f),new Vector3(0,25,0)), Make(Item.Bow,false,.52f,new Vector3(0,-.04f,-.15f),new Vector3(0,-90,0)), Make(Item.Arrow,false,.36f,new Vector3(0,.08f,0)),
            Make(Item.Grain,false,.22f,new Vector3(0,.07f,0)), Make(Item.Coin,false,.075f,new Vector3(0,.07f,.02f),new Vector3(0,180,0)), Make(Item.Bullet,false,.085f,new Vector3(0,.07f,.02f)),
            Make(Item.Wood,true,.24f,new Vector3(0,.06f,.02f),new Vector3(0,90,0)), Make(Item.Board,true,.26f,new Vector3(0,.10f,.02f),new Vector3(0,90,0)), Make(Item.Stone,true,.22f,new Vector3(0,.08f,.03f)),
            Make(Item.Ore,true,.20f,new Vector3(0,.06f,.03f),new Vector3(0,180,0)), Make(Item.Coal,true,.20f,new Vector3(0,.08f,.03f)), Make(Item.Seeds,true,.24f,new Vector3(0,.08f,.03f)),
            Make(Item.Ingot,true,.22f,new Vector3(0,.07f,.02f)), Make(Item.Hide,true,.26f,new Vector3(0,.04f,.05f),new Vector3(65,0,0)), Make(Item.Leather,true,.22f,new Vector3(0,.06f,.02f)),
            Make(Item.Armour,true,.27f,new Vector3(0,.09f,.06f),new Vector3(0,180,0)), Make(Item.Powder,true,.22f,new Vector3(0,.08f,.05f)), Make(Item.Saltpeter,true,.19f,new Vector3(0,.10f,.03f)), Make(Item.Sulfur,true,.19f,new Vector3(0,.09f,.03f))};
        EditorUtility.SetDirty(view);
    }

    public static void Scene()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        var host=Object.FindAnyObjectByType<HamletServer>();
        var kit=AssetDatabase.LoadAssetAtPath<UiKit>(Ui+"Resources/UiKit.asset");
        host.gameSecondsPerSecond=72; host.multiplier=1; host.walk=4; host.sprint=6.4f;
        VillageArt.Wear(host.player.gameObject,"Hero");
        foreach(var r in host.family)
        {
            r.feminine=r.id=="Оксана";
            r.GetComponent<NavMeshAgent>().speed=3.2f;
            VillageArt.Wear(r.gameObject,r.feminine?"Oksana":"Ostap");
        }
        VillageArt.Wear(host.trader.gameObject,"Mykyta");
        Hands(host.player.gameObject);
        foreach(var a in host.family.Select(r=>r.gameObject).Append(host.player.gameObject))
        {
            var v=a.GetComponent<VillagerSound>();
            if(v) { Object.DestroyImmediate(v.source); Object.DestroyImmediate(v); }
            v=a.AddComponent<VillagerSound>();
            v.kit=kit.sounds;
            v.source=Source(a,true);
        }
        var view=host.player.GetComponent<PlayerView>();
        if(GameObject.Find("Game HUD") is {} old) Object.DestroyImmediate(old);
        if(GameObject.Find("Day & nature") is {} gone) Object.DestroyImmediate(gone);
        var g=new GameObject("Game HUD");
        var hud=g.AddComponent<GameHud>();
        hud.host=host; hud.player=view; hud.source=Source(g,false);
        view.hud=hud;
        var n=new GameObject("Day & nature");
        var light=n.AddComponent<DayLight>();
        light.host=host; light.sun=RenderSettings.sun;
        AudioSource Bed(AudioClip c) { var s=Source(n,false); s.clip=c; s.loop=true; s.playOnAwake=true; s.volume=0; return s; }
        light.day=Bed(kit.sounds.day); light.night=Bed(kit.sounds.night);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        SliceAudit.Check();
    }
}
