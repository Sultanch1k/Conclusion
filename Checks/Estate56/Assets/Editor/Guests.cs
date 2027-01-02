// Editor-only step for block 13. CHECK COPY: -executeMethod Guests.Build makes the figure of another player and three looks for guests.
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Conclusion.World;
using Object=UnityEngine.Object;

public static class Guests
{
    const string Dir="Assets/Art/Characters/";
    static CharacterOutfit Look(string name,string parts,params (string surface,string hex)[] paint)
    {
        var o=AssetDatabase.LoadAssetAtPath<CharacterOutfit>(Dir+"Outfits/"+name+".asset");
        var from=AssetDatabase.LoadAssetAtPath<CharacterOutfit>(Dir+"Outfits/Hero.asset");
        if(!o) { o=Object.Instantiate(from); AssetDatabase.CreateAsset(o,Dir+"Outfits/"+name+".asset"); }
        o.parts=parts.Split(' ');
        o.scale=from.scale;
        o.dyes=from.dyes.Select(d=>paint.Any(p=>p.surface==d.surface)?new Dye{surface=d.surface,material=VillageArt.Paint(d.surface=="Hair"?"Hair":"Cloth",paint.First(p=>p.surface==d.surface).hex)}:d).ToArray();
        EditorUtility.SetDirty(o);
        return o;
    }
    public static void Build()
    {
        var hero=AssetDatabase.LoadAssetAtPath<CharacterOutfit>(Dir+"Outfits/Hero.asset");
        Debug.Log("ART hero "+string.Join(" ",hero.parts)+" / "+string.Join(" ",hero.dyes.Select(d=>d.surface)));
        var looks=new[]{hero,
            Look("Guest_Green","Head_M Hair_Short Moustache Hands_M Shirt_M Zhupan Sash_M Sharovary Boots",("ClothA","4F7350"),("ClothB","5A4636"),("Trim","D9B25F"),("Accent","B4553A"),("Hair","6A3B22")),
            Look("Guest_Ochre","Head_M Hair_Bowl Moustache_Long Hands_M Shirt_M Coat_Sleeveless Sash_Wide Sharovary Boots",("ClothA","C08A3C"),("ClothB","34495A"),("Trim","6A3B22"),("Accent","34495A"),("Hair","A9A39A")),
            Look("Guest_Plum","Head_M Hair_Short Beard_Full Hat_Fur Hands_M Shirt_M Zhupan Sash_M Sharovary Boots",("ClothA","6F4560"),("ClothB","3C3A44"),("Trim","D8C7A0"),("Accent","C08A3C"),("Hair","4A3528"))};
        AssetDatabase.SaveAssets();
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        var host=Object.FindAnyObjectByType<HamletServer>();
        var g=new GameObject("Companion"){layer=2}; // Ignore Raycast: neither the camera nor an arrow stops at a guest
        var body=g.AddComponent<CharacterController>();
        EditorUtility.CopySerialized(host.player,body);
        VillageArt.Wear(g,"Guest_Green");
        var h=g.AddComponent<HandView>();
        EditorUtility.CopySerialized(host.player.GetComponent<HandView>(),h);
        h.pose=g.GetComponent<VillagerPose>();
        var s=g.AddComponent<AudioSource>();
        EditorUtility.CopySerialized(host.family[1].GetComponent<VillagerSound>().source,s);
        var v=g.AddComponent<VillagerSound>(); v.kit=host.player.GetComponent<VillagerSound>().kit; v.source=s;
        var pose=g.GetComponent<VillagerPose>();
        pose.armoured=host.player.GetComponent<VillagerPose>().armoured;
        host.companion=PrefabUtility.SaveAsPrefabAsset(g,Dir+"Companion.prefab");
        Object.DestroyImmediate(g);
        host.companionLooks=looks;
        var p=host.companion.GetComponent<HandView>();
        Debug.Log($"ART companion pose {p.pose} smoke {p.smoke} items {p.items.Count(i=>i.mesh)}/{p.items.Length} layer {host.companion.layer} dyes missing {looks.Sum(l=>l.dyes.Count(d=>!d.material))}");
        EditorUtility.SetDirty(host);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        SliceAudit.Check();
    }
}
