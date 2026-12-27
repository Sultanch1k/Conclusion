// Editor-only step for block 20. CHECK COPY: -executeMethod KinArt.Build makes the figure of a relative, sixteen looks from out/kin.json and their portraits.
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Conclusion.World;
using Object=UnityEngine.Object;

public static class KinArt
{
    const string Dir="Assets/Art/Characters/", From="D:/CONCLUSION/Tools/Characters/out/", Icons="Assets/UI/Icons/";
    public static void Build()
    {
        var plain=AssetDatabase.LoadAssetAtPath<CharacterOutfit>(Dir+"Outfits/Ostap.asset");
        var looks=JObject.Parse(File.ReadAllText(From+"kin.json")).Properties().Select(o=>
        {
            var path=Dir+"Outfits/"+o.Name+".asset";
            var look=AssetDatabase.LoadAssetAtPath<CharacterOutfit>(path);
            if(!look) { look=Object.Instantiate(plain); AssetDatabase.CreateAsset(look,path); }
            look.parts=((string)o.Value["parts"]).Split(' ');
            look.scale=(float)o.Value["scale"];
            var colors=(JObject)o.Value["colors"];
            look.dyes=plain.dyes.Select(d=>colors[d.surface]==null?d:new Dye{surface=d.surface,material=VillageArt.Paint(d.surface,(string)colors[d.surface])}).ToArray();
            EditorUtility.SetDirty(look);
            return look;
        }).ToArray();
        AssetDatabase.SaveAssets();
        var names=looks.Select(l=>l.name).ToArray();

        var kit=Resources.Load<UiKit>("UiKit");
        foreach(var l in looks)
        {
            var to=Icons+"p_"+l.name+".png";
            File.Copy(From+"icons/p_"+l.name+".png",to,true);
            if(!File.Exists(to+".meta")) File.WriteAllLines(to+".meta",File.ReadAllLines(Icons+"p_Ostap.png.meta").Select(x=>x.StartsWith("guid:")?"guid: "+System.Guid.NewGuid().ToString("N"):x));
            AssetDatabase.ImportAsset(to);
            var icon=AssetDatabase.LoadAssetAtPath<Texture2D>(to);
            if(!kit.symbols.Contains(icon)) kit.symbols=kit.symbols.Append(icon).ToArray();
        }
        EditorUtility.SetDirty(kit);
        AssetDatabase.SaveAssets();
        int symbols=kit.symbols.Length;

        // Opening a scene unloads what nothing holds, so the looks are read again.
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        looks=names.Select(n=>AssetDatabase.LoadAssetAtPath<CharacterOutfit>(Dir+"Outfits/"+n+".asset")).ToArray();
        var host=Object.FindAnyObjectByType<HamletServer>();
        PrefabUtility.SaveAsPrefabAsset(host.family[1].gameObject,Dir+"Kin.prefab");
        var g=PrefabUtility.LoadPrefabContents(Dir+"Kin.prefab");
        g.name="Kin";
        g.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
        var r=g.GetComponent<Relative>();
        r.id="";
        r.called="";
        host.kinsman=PrefabUtility.SaveAsPrefabAsset(g,Dir+"Kin.prefab");
        PrefabUtility.UnloadPrefabContents(g);
        host.kinsman=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Kin.prefab");
        host.women=looks.Where(l=>l.name.StartsWith("Kin_F")).ToArray();
        host.men=looks.Where(l=>l.name.StartsWith("Kin_M")).ToArray();
        foreach(var id in AssetDatabase.FindAssets("t:FarmConfig")) EditorUtility.SetDirty(AssetDatabase.LoadAssetAtPath<FarmConfig>(AssetDatabase.GUIDToAssetPath(id)));
        EditorUtility.SetDirty(host);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"ART kin women {host.women.Length} men {host.men.Length} dyes missing {looks.Sum(l=>l.dyes.Count(d=>!d.material))} symbols {symbols}");
        foreach(var c in host.kinsman.GetComponents<Component>()) Debug.Log("ART kin has "+c.GetType().Name);
        Debug.Log("ART kin visual "+host.kinsman.GetComponent<VillagerPose>().visual+" nested "+PrefabUtility.IsPartOfPrefabInstance(host.kinsman.GetComponent<VillagerPose>().visual));
        SliceAudit.Check();
    }
}
