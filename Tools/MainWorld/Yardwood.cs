using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Conclusion.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// The trees that were set by hand around the yards join the great forest, so that any of them can be felled.
// They go to the end of the plan: the numbers of the others stay, and old saves with them. Running it again changes nothing.
static class Yardwood
{
    const string Plan="Assets/World/Woods.bytes", Source="../Tools/World/";
    public static void Join()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        var forest=Object.FindObjectsByType<Forest>().First();
        var clear=Object.FindObjectsByType<Clearing>().First();
        var fresh=new List<(byte kind,Vector3 at,float size,float turn)>();
        var gone=new List<GameObject>();
        int count=BitConverter.ToInt32(File.ReadAllBytes(Plan),4);
        // The firs hide themselves before the camera, the leaf trees by the houses are only set there.
        var set=clear.trees.Where(t=>t).Select(t=>t.gameObject).Concat(Object.FindObjectsByType<Transform>().Where(t=>t.name.StartsWith("Tree_") && !(t.parent && t.parent.name.StartsWith("Tree_"))).Select(t=>t.gameObject)).Distinct().ToArray();
        foreach(var t in set)
        {
            if(t.GetComponentInParent<WorldSite>()) continue;
            int kind=Array.FindIndex(forest.kinds,k=>k.gives==SiteKind.Timber && t.name.StartsWith(k.name));
            if(t.name.StartsWith("Tree_Oak")) kind=Array.FindIndex(forest.kinds,k=>k.name=="Tree_Oak");
            if(kind<0) { Debug.Log("ART yardwood stays "+t.name); continue; }
            var whole=PrefabUtility.GetOutermostPrefabInstanceRoot(t) ?? t;
            fresh.Add(((byte)kind,t.transform.position,t.transform.lossyScale.y,t.transform.eulerAngles.y));
            gone.Add(whole);
        }
        Debug.Log($"ART yardwood {fresh.Count} of {set.Length}: "+string.Join(", ",fresh.GroupBy(f=>forest.kinds[f.kind].name).Select(g=>g.Key+" "+g.Count()+" size "+g.Min(f=>f.size).ToString("F2")+".."+g.Max(f=>f.size).ToString("F2")+" y "+g.Min(f=>f.at.y).ToString("F2")+".."+g.Max(f=>f.at.y).ToString("F2"))));
        if(fresh.Count==0) return;
        // One of six oaks turns into an old one by its number. A tree by the yard stays what it was.
        fresh=fresh.OrderBy(f=>forest.kinds[f.kind].every>0?1:0).ToList();
        for(int i=0;i<fresh.Count;i++)
        {
            int every=forest.kinds[fresh[i].kind].every;
            if(every==0 || (count+i)%every!=0) continue;
            int other=fresh.FindIndex(f=>forest.kinds[f.kind].every==0);
            (fresh[i],fresh[other])=(fresh[other],fresh[i]);
            i=-1;
        }
        var text=string.Join("\n",fresh.Select(f=>string.Join(" ",new[]{f.kind,f.at.x,f.at.y,f.at.z,f.size,f.turn}.Select(v=>v.ToString("R",CultureInfo.InvariantCulture)))));
        File.WriteAllText(Source+"yardwood.txt",text+"\n");
        foreach(var file in new[]{Plan,Source+"out/woods.bytes"}) Append(file,fresh);
        foreach(var g in gone) if(g) Object.DestroyImmediate(g);
        clear.trees=clear.trees.Where(t=>t).ToArray();
        AssetDatabase.ImportAsset(Plan);
        EditorUtility.SetDirty(clear);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"ART yardwood joined, {BitConverter.ToInt32(File.ReadAllBytes(Plan),4)} in the plan, {clear.trees.Length} left in the scene");
    }
    static void Append(string file,List<(byte kind,Vector3 at,float size,float turn)> fresh)
    {
        const int Head=16, Row=21;
        var old=File.ReadAllBytes(file);
        int n=BitConverter.ToInt32(old,4);
        using var w=new BinaryWriter(File.Create(file));
        w.Write(old,0,4);
        w.Write(n+fresh.Count);
        w.Write(old,8,Head-8+n*Row);
        foreach(var f in fresh) { w.Write(f.kind); w.Write(f.at.x); w.Write(f.at.y); w.Write(f.at.z); w.Write(f.size); w.Write(f.turn); }
        w.Write(old,Head+n*Row,old.Length-Head-n*Row);
    }
}
