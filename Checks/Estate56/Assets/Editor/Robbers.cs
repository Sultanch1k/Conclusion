// Editor-only step for block 11. CHECK COPY: -executeMethod Robbers.Build adds three robbers, asleep until the host calls a raid.
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.AI;
using Conclusion.World;
using Object=UnityEngine.Object;

public static class Robbers
{
    static CharacterOutfit Look(string name,string parts,params (string surface,string paint,string hex)[] dyes)
    {
        const string dir="Assets/Art/Characters/Outfits/";
        var o=AssetDatabase.LoadAssetAtPath<CharacterOutfit>(dir+name+".asset");
        var from=AssetDatabase.LoadAssetAtPath<CharacterOutfit>(dir+"Ostap.asset");
        if(!o) { o=Object.Instantiate(from); AssetDatabase.CreateAsset(o,dir+name+".asset"); }
        o.parts=parts.Split(' ');
        o.scale=1;
        o.dyes=from.dyes.Select(d=>dyes.Any(x=>x.surface==d.surface)?new Dye{surface=d.surface,material=VillageArt.Paint(dyes.First(x=>x.surface==d.surface).paint,dyes.First(x=>x.surface==d.surface).hex)}:d).ToArray();
        EditorUtility.SetDirty(o);
        return o;
    }
    public static void Build()
    {
        const string snd="Assets/Art/Sounds/alarm.wav";
        System.IO.File.Copy("D:/CONCLUSION/Tools/Sounds/out/alarm.wav",snd,true);
        AssetDatabase.ImportAsset(snd);
        var kit=AssetDatabase.LoadAssetAtPath<SoundKit>("Assets/Art/Sounds/SoundKit.asset");
        kit.alarm=AssetDatabase.LoadAssetAtPath<AudioClip>(snd);
        EditorUtility.SetDirty(kit);
        Look("Robber_Leader","Head_M Hair_Short Moustache_Long Hat_Fur Hands_M Shirt_M Zhupan Sash_Wide Sharovary Boots",("ClothA","Cloth","3A3B42"),("ClothB","Cloth","4B3A34"),("Trim","Cloth","7A5236"),("Accent","Cloth","7C3B2B"),("Linen","Cloth","C0935A"),("Fur","Cloth","4A3528"),("Hair","Hair","6E5F55"));
        Look("Robber_Archer","Head_M Hair_Bowl Moustache Hands_M Shirt_M Coat_Sleeveless Strap Bracers Belt_Leather Sharovary Boots",("ClothA","Cloth","5A6A45"),("ClothB","Cloth","4A3528"),("Trim","Cloth","4B3A34"),("Linen","Cloth","CDB58A"),("Hair","Hair","6A3B22"));
        Look("Robber_Axe","Head_M Hair_Short Beard_Full Hands_M Shirt_M Coat_Sleeveless Sash_M Sharovary Boots",("ClothA","Cloth","6A4A36"),("ClothB","Cloth","3C3A44"),("Trim","Cloth","4A3528"),("Accent","Cloth","565962"),("Linen","Cloth","D9D4C6"),("Hair","Hair","7A4526"));
        EditorUtility.SetDirty(AssetDatabase.LoadAssetAtPath<HuntConfig>("Assets/Configs/Hunt.asset"));
        AssetDatabase.SaveAssets();

        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        var host=Object.FindAnyObjectByType<HamletServer>();
        if(GameObject.Find("Robbers") is {} old) Object.DestroyImmediate(old);
        host.wild=host.wild.Where(p=>p).ToArray();
        var pack=new GameObject("Robbers").transform;
        var hands=host.player.GetComponent<HandView>();
        foreach(var (look,weapon) in new[]{("Robber_Leader",Item.Sabre),("Robber_Archer",Item.Bow),("Robber_Axe",Item.Axe)})
        {
            var g=new GameObject(look);
            g.transform.SetParent(pack,false);
            if(!NavMesh.SamplePosition(new Vector3(-24,0,2+pack.childCount),out var hit,2,NavMesh.AllAreas)) throw new System.Exception("No ground");
            g.transform.position=hit.position;
            var agent=g.AddComponent<NavMeshAgent>();
            var own=host.family[1].GetComponent<NavMeshAgent>();
            agent.radius=own.radius; agent.height=own.height; agent.acceleration=16; agent.angularSpeed=500; agent.stoppingDistance=.2f; agent.obstacleAvoidanceType=own.obstacleAvoidanceType;
            g.AddComponent<Bandit>().weapon=weapon;
            VillageArt.Wear(g,look);
            var h=g.AddComponent<HandView>();
            EditorUtility.CopySerialized(hands,h);
            h.pose=g.GetComponent<VillagerPose>(); h.smoke=null;
            var s=g.AddComponent<AudioSource>();
            EditorUtility.CopySerialized(host.family[1].GetComponent<VillagerSound>().source,s);
            var v=g.AddComponent<VillagerSound>(); v.kit=kit; v.source=s;
            host.wild=host.wild.Append(g.GetComponent<Bandit>()).ToArray();
        }
        Debug.Log("ART wild "+string.Join(", ",host.wild.Select((p,i)=>p.name+i)));
        foreach(var r in host.hunt.raid.roads) Debug.Log($"ART road {r} {NavMesh.SamplePosition(new Vector3(r.x,0,r.y),out var h1,3,NavMesh.AllAreas)} {h1.position}");
        EditorUtility.SetDirty(host);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        SliceAudit.Check();
    }
}
