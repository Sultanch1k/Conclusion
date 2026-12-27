// Editor-only step. CHECK COPY: -executeMethod Trail.Probe prints which forest points the wolves can walk between.
using System.Linq;
using UnityEngine;
using UnityEditor.SceneManagement;
using UnityEngine.AI;
using Conclusion.World;
public static class Trail
{
    public static void Probe()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        var host=Object.FindAnyObjectByType<HamletServer>();
        var yard=host.yard;
        foreach(var s in host.sites.Where(s=>s.Product!=Item.Count)) Debug.Log($"ART site {s.name} {s.access.position:F0}");
        // A map of free ground: '#' blocked, 'y' yard, '.' walkable and joined to the hero.
        var from=host.player.transform.position; NavMesh.SamplePosition(from,out var h0,2,NavMesh.AllAreas);
        var path=new NavMeshPath();
        for(int z=26;z>=-26;z-=2)
        {
            var line="";
            for(int x=-26;x<=26;x+=2)
            {
                var p=new Vector3(x,0,z);
                bool ok=NavMesh.SamplePosition(p,out var h,1,NavMesh.AllAreas) && NavMesh.CalculatePath(h0.position,h.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete;
                line+=yard.Contains(new Vector2(x,z))?(ok?"y":"Y"):ok?(h.position.y>.4f?"^":"."):"#";
            }
            Debug.Log($"ART {z,4} {line}");
        }
        var ring=new HuntConfig[0];
        var t=ScriptableObject.CreateInstance<HuntConfig>().GetType().GetField("trail");
        if(t==null) return;
        var pts=(Vector2[])t.GetValue(host.hunt);
        for(int i=0;i<pts.Length;i++)
        {
            var a=pts[i]; var b=pts[(i+1)%pts.Length];
            bool ok=NavMesh.SamplePosition(new Vector3(a.x,0,a.y),out var p,2,NavMesh.AllAreas) & NavMesh.SamplePosition(new Vector3(b.x,0,b.y),out var q,2,NavMesh.AllAreas) && NavMesh.CalculatePath(p.position,q.position,NavMesh.AllAreas,path);
            float len=0, inside=0; var c=path.corners;
            for(int k=1;k<c.Length;k++) { float s=Vector3.Distance(c[k-1],c[k]); len+=s; for(float u=0;u<1;u+=.05f) { var m=Vector3.Lerp(c[k-1],c[k],u); if(yard.Contains(new Vector2(m.x,m.z))) inside+=s*.05f; } }
            Debug.Log($"ART trail {i:00} {a} -> {b} {ok} {path.status} length {len:0} straight {(a-b).magnitude:0} in yard {inside:0}");
        }
    }
    // Adds the howl and keeps the pack's path in Hunt.asset.
    public static void Build()
    {
        const string wav="Assets/Art/Sounds/howl.wav";
        System.IO.File.Copy("D:/CONCLUSION/Tools/Sounds/out/howl.wav",wav,true);
        UnityEditor.AssetDatabase.ImportAsset(wav);
        var i=(UnityEditor.AudioImporter)UnityEditor.AssetImporter.GetAtPath(wav);
        i.forceToMono=true; i.SaveAndReimport();
        var kit=UnityEditor.AssetDatabase.LoadAssetAtPath<SoundKit>("Assets/Art/Sounds/SoundKit.asset");
        kit.howl=UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(wav);
        UnityEditor.EditorUtility.SetDirty(kit);
        UnityEditor.EditorUtility.SetDirty(UnityEditor.AssetDatabase.LoadAssetAtPath<HuntConfig>("Assets/Configs/Hunt.asset"));
        UnityEditor.AssetDatabase.SaveAssets();
        Debug.Log("ART howl "+kit.howl);
        Probe();
    }
}
