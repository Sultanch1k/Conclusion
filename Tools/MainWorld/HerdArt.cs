// Editor-only step for block 24. CHECK COPY: -executeMethod HerdArt.Build makes the roe deer, places the new herds and finds the glades all herds go round.
// Needs Hunt.cs and SliceAudit.cs beside it. Run it again after BuildWorld.Build.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Conclusion.World;

public static class HerdArt
{
    const string Fauna="Assets/Art/Fauna/", Snd="Assets/Art/Sounds/";
    const int First=30;
    static HamletServer host;
    static Lands land;
    static TerrainData ground;
    static Texture2D paint;
    static Vector3 start;
    static readonly NavMeshPath path=new();

    static AudioClip Clip(string n)
    {
        var a=(AudioImporter)AssetImporter.GetAtPath(Snd+n+".wav");
        var like=(AudioImporter)AssetImporter.GetAtPath(Snd+"squeal.wav");
        a.forceToMono=like.forceToMono; a.defaultSampleSettings=like.defaultSampleSettings; a.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<AudioClip>(Snd+n+".wav");
    }

    static float Road(Vector2 p)
    {
        float most=0;
        for(int a=0;a<9;a++)
        {
            var q=p+(a==0?Vector2.zero:new Vector2(Mathf.Cos(a*.785f),Mathf.Sin(a*.785f))*7);
            most=Mathf.Max(most,paint.GetPixelBilinear((q.x-land.ground.transform.position.x)/ground.size.x,(q.y-land.ground.transform.position.z)/ground.size.z).r);
        }
        return most;
    }

    // Open ground at the edge of the forest that a man can walk to, away from roads, homes and the lairs of beasts.
    static bool Glade(Vector2 p,out float worth)
    {
        worth=0;
        if(Mathf.Abs(p.x)>land.half-12 || Mathf.Abs(p.y)>land.half-12 || p.magnitude<43) return false;
        foreach(var l in land.lots) if(Mathf.Abs(p.x-l.at.x)<l.half.x+16 && Mathf.Abs(p.y-l.at.y)<l.half.y+16) return false;
        foreach(var b in host.wild) if(b.Breed is "Wolf" or "Bear" && b.herd>0 && Vector2.Distance(p,new Vector2(b.transform.position.x,b.transform.position.z))<38) return false;
        var at=land.Rest(new Vector3(p.x,0,p.y));
        if(!NavMesh.SamplePosition(at,out var hit,1,NavMesh.AllAreas) || !NavMesh.CalculatePath(start,hit.position,NavMesh.AllAreas,path) || path.status!=NavMeshPathStatus.PathComplete) return false;
        if(Road(p)>.15f || land.ground.terrainData.GetInterpolatedNormal((p.x-land.ground.transform.position.x)/ground.size.x,(p.y-land.ground.transform.position.z)/ground.size.z).y<.93f) return false;
        int close=0, edge=0;
        foreach(var t in trees) { float d=Vector2.Distance(t,p); if(d<5) close++; else if(d<18) edge++; }
        if(close>1) return false;
        worth=Mathf.Min(edge,14);
        return true;
    }
    static List<Vector2> trees;

    // Glades far apart from each other around a middle, the best first.
    static Vector2[] Round(Vector2 middle,float from,float to,int many)
    {
        var all=new List<(Vector2 at,float worth)>();
        for(float x=-to;x<=to;x+=6) for(float z=-to;z<=to;z+=6)
        {
            var p=middle+new Vector2(x,z);
            float d=Vector2.Distance(p,middle);
            if(d<from || d>to || !Glade(p,out float w)) continue;
            all.Add((p,w-Mathf.Abs(d-(from+to)/2)*.05f));
        }
        var chosen=new List<Vector2>();
        while(chosen.Count<many)
        {
            var best=all.Where(a=>chosen.All(c=>Vector2.Distance(c,a.at)>34)).OrderByDescending(a=>a.worth+(chosen.Count>0?.12f*Mathf.Min(80,chosen.Min(c=>Vector2.Distance(c,a.at))):0)).ThenBy(a=>a.at.x).ThenBy(a=>a.at.y).FirstOrDefault();
            if(best.at==default) break;
            chosen.Add(best.at);
        }
        return chosen.ToArray();
    }

    public static void Build()
    {
        AssetDatabase.Refresh();
        Hunt.Open();
        var kit=AssetDatabase.LoadAssetAtPath<SoundKit>(Snd+"SoundKit.asset");
        kit.bark=Clip("bark"); kit.bleat=Clip("bleat");
        EditorUtility.SetDirty(kit); AssetDatabase.SaveAssetIfDirty(kit);
        Hunt.Animal("Deer",false,kit);
        // The bow of the head used to be written in the code.
        var wolf=PrefabUtility.LoadPrefabContents(Fauna+"Wolf.prefab");
        wolf.GetComponent<PreyPose>().bow=48;
        PrefabUtility.SaveAsPrefabAsset(wolf,Fauna+"Wolf.prefab");
        PrefabUtility.UnloadPrefabContents(wolf);

        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        host=Object.FindAnyObjectByType<HamletServer>();
        land=host.land;
        ground=land.ground.terrainData;
        // The fifth paint of the ground is the road.
        paint=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
        paint.LoadImage(File.ReadAllBytes("Assets/World/splat1.png"));
        Debug.Log($"ART roads {Road(new Vector2(-46,1)):0.00} {Road(new Vector2(150,14)):0.00} {Road(new Vector2(62,-78)):0.00} {Road(new Vector2(-6,140)):0.00} open country {Road(new Vector2(-100,-90)):0.00} {Road(new Vector2(100,60)):0.00}");
        start=host.player.transform.position;
        EditorUtility.SetDirty(host.hunt); AssetDatabase.SaveAssetIfDirty(host.hunt);
        foreach(var old in host.wild.Where(p=>p && p.herd>=First).ToArray()) Object.DestroyImmediate(old.gameObject);
        var wild=host.wild.Where(p=>p).ToList();
        host.wild=wild.ToArray();
        var ids=new List<int>();
        foreach(var kind in new[]{SiteKind.Timber,SiteKind.Berries}) host.Woods.Collect(kind,Vector3.zero,400,ids);
        trees=ids.Select(i=>host.Woods.Place(i)).Select(p=>new Vector2(p.x,p.z)).ToList();
        Debug.Log($"ART trees {trees.Count}");

        var g=GameObject.Find("Herds of the glades")?.transform;
        if(!g) { g=new GameObject("Herds of the glades").transform; g.SetParent(GameObject.Find("Wild animals").transform,false); }
        var herds=new List<Herd>();
        int next=First, number=0;
        void Fill(string breed,int many,Vector2 middle,float from,float to,string what)
        {
            var glades=Round(middle,from,to,4);
            Debug.Log($"ART herd {next} {breed} {what}: {string.Join(" ",glades.Select(p=>$"({p.x:0} {p.y:0}) {Vector2.Distance(p,middle):0}m"))}");
            if(glades.Length<2) { Debug.Log("ART NO ROOM for "+what); return; }
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(Fauna+breed+".prefab");
            // Neighbours do not begin on the same glade.
            var first=glades[next%glades.Length];
            for(int i=0;i<many;i++)
            {
                var p=((GameObject)PrefabUtility.InstantiatePrefab(model,g)).GetComponent<Prey>();
                p.name=breed+" of the glades";
                p.herd=next;
                bool buck=breed=="Deer" && i==0;
                p.size=breed=="Deer"?buck?1.1f:.98f-.07f*(i-1):.95f+.06f*(number%3);
                var pose=p.GetComponent<PreyPose>();
                pose.model.localScale=Vector3.one*p.size;
                if(breed=="Deer") pose.head.Find("Antlers").gameObject.SetActive(buck);
                var at=land.Rest(new Vector3(first.x,0,first.y)+Quaternion.Euler(0,i*120+next*40,0)*Vector3.forward*2.4f);
                if(NavMesh.SamplePosition(at,out var hit,3,NavMesh.AllAreas)) at=hit.position;
                p.transform.SetPositionAndRotation(at,Quaternion.Euler(0,number++*77,0));
                foreach(var c in new Component[]{p,pose,pose.model,pose.head.Find("Antlers")}) if(c) PrefabUtility.RecordPrefabInstancePropertyModifications(c);
                wild.Add(p);
            }
            herds.Add(new Herd{id=next++,glades=glades});
        }
        Fill("Deer",3,Vector2.zero,44,84,"the hamlet");
        foreach(var l in land.lots) Fill("Deer",3,l.at,34,92,l.name);
        // The boars of the old far places go about too, and the lots without any get their own.
        foreach(var old in wild.Where(p=>p.Breed=="Boar" && p.herd>0 && p.herd<First).GroupBy(p=>p.herd))
        {
            var at=old.First().transform.position;
            var here=new Vector2(at.x,at.z);
            herds.Add(new Herd{id=old.Key,glades=new[]{here}.Concat(Round(here,30,70,3)).ToArray()});
        }
        foreach(var l in land.lots)
        {
            float near=herds.Where(h=>wild.Any(p=>p.herd==h.id && p.Breed=="Boar")).SelectMany(h=>h.glades).Min(q=>Vector2.Distance(q,l.at));
            Debug.Log($"ART {l.name} nearest boar glade {near:0} m");
            if(near>70) Fill("Boar",2,l.at,45,100,l.name);
        }
        // Wolves of the far packs are copies, the prefab does not reach them.
        foreach(var p in wild.Where(p=>p.wolf && !PrefabUtility.IsPartOfPrefabInstance(p))) { p.GetComponent<PreyPose>().bow=48; EditorUtility.SetDirty(p.GetComponent<PreyPose>()); }
        host.wild=wild.ToArray();
        host.herds=herds.ToArray();
        foreach(var l in land.lots)
        {
            int Count(string breed)=>wild.Count(p=>p.Breed==breed && herds.Any(h=>h.id==p.herd && h.glades.All(q=>Vector2.Distance(q,l.at)<130)));
            Debug.Log($"ART {l.name}: always within 130 m deer {Count("Deer")} boar {Count("Boar")}");
        }
        Debug.Log($"ART animals {wild.Count} deer {wild.Count(p=>p.deer)} herds {herds.Count}");
        EditorUtility.SetDirty(host);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("ART saved "+EditorSceneManager.SaveScene(scene));
    }
}
