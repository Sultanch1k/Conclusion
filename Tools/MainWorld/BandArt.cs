// Editor-only step for block 38. CHECK COPY: -executeMethod BandArt.Build adds two more robbers and their leader, asleep until the host calls a raid.
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.AI;
using Conclusion.World;
using Object=UnityEngine.Object;

public static class BandArt
{
    static void Look(string name,float scale,string parts,params (string surface,string paint,string hex)[] dyes)
    {
        const string dir="Assets/Art/Characters/Outfits/";
        var o=AssetDatabase.LoadAssetAtPath<CharacterOutfit>(dir+name+".asset");
        var from=AssetDatabase.LoadAssetAtPath<CharacterOutfit>(dir+"Ostap.asset");
        if(!o) { o=Object.Instantiate(from); AssetDatabase.CreateAsset(o,dir+name+".asset"); }
        o.parts=parts.Split(' ');
        o.scale=scale;
        o.dyes=from.dyes.Select(d=>dyes.Any(x=>x.surface==d.surface)?new Dye{surface=d.surface,material=VillageArt.Paint(dyes.First(x=>x.surface==d.surface).paint,dyes.First(x=>x.surface==d.surface).hex)}:d).ToArray();
        EditorUtility.SetDirty(o);
    }
    public static void Build()
    {
        Look("Robber_Chief",1.09f,"Head_M Hair_Short Beard_Full Hat_Fur Hands_M Shirt_M Zhupan Sash_Wide Strap Bracers Sharovary Boots",("ClothA","Cloth","5A2420"),("ClothB","Cloth","24252B"),("Trim","Cloth","C9A24A"),("Accent","Cloth","2E2F36"),("Linen","Cloth","B98E5C"),("Fur","Cloth","2B2320"),("Hair","Hair","2E2522"));
        Look("Robber_Hunter",1,"Head_M Hair_Short Beard_Full Hat_Fur Hands_M Shirt_M Coat_Sleeveless Strap Bracers Belt_Leather Sharovary Boots",("ClothA","Cloth","4B4A3A"),("ClothB","Cloth","3A3B42"),("Trim","Cloth","6A4A36"),("Linen","Cloth","A99A78"),("Fur","Cloth","6E5F55"),("Hair","Hair","7A4526"));
        Look("Robber_Sabre",1,"Head_M Hair_Bowl Moustache_Long Hands_M Shirt_M Coat_Sleeveless Sash_Wide Sharovary Boots",("ClothA","Cloth","41505A"),("ClothB","Cloth","4A3528"),("Trim","Cloth","2E2F36"),("Accent","Cloth","7C3B2B"),("Linen","Cloth","D0C4A4"),("Hair","Hair","3A2A22"));
        AssetDatabase.SaveAssets();

        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        var host=Object.FindAnyObjectByType<HamletServer>();
        // New ones go to the end of the list, so the animals of an older file keep their numbers.
        if(host.wild.Any(p=>p.name=="Robber_Chief")) { Debug.Log("ART the band is already there"); return; }
        var like=host.wild.OfType<Bandit>().First(b=>b is not Trooper);
        var pack=like.transform.parent;
        var hands=host.player.GetComponent<HandView>();
        foreach(var (look,weapon) in new[]{("Robber_Sabre",Item.Sabre),("Robber_Hunter",Item.Bow),("Robber_Chief",Item.Sabre)})
        {
            var g=new GameObject(look);
            g.transform.SetParent(pack,false);
            if(!NavMesh.SamplePosition(like.transform.position+new Vector3(0,0,1.2f*pack.childCount),out var hit,4,NavMesh.AllAreas)) throw new System.Exception("No ground");
            g.transform.position=hit.position;
            EditorUtility.CopySerialized(like.GetComponent<NavMeshAgent>(),g.AddComponent<NavMeshAgent>());
            var b=g.AddComponent<Bandit>();
            b.weapon=weapon;
            b.chief=look=="Robber_Chief";
            VillageArt.Wear(g,look);
            var h=g.AddComponent<HandView>();
            EditorUtility.CopySerialized(hands,h);
            h.pose=g.GetComponent<VillagerPose>(); h.smoke=null;
            var s=g.AddComponent<AudioSource>();
            EditorUtility.CopySerialized(like.GetComponent<AudioSource>(),s);
            var v=g.AddComponent<VillagerSound>(); v.kit=like.GetComponent<VillagerSound>().kit; v.source=s;
            host.wild=host.wild.Append(b).ToArray();
        }
        EditorUtility.SetDirty(host);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("ART wild "+string.Join(", ",host.wild.Select((p,i)=>p.name+i)));
    }
}
