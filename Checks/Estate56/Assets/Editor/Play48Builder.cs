using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Unity.AI.Navigation;
using Conclusion.World;
using Object=UnityEngine.Object;

public static class Play48Builder
{
    const string Village="Assets/Art/Village/", Dir="Assets/World/", Plan="D:/CONCLUSION/Tools/World/out/", Kit="D:/CONCLUSION/Tools/Characters/out/";
    static JObject world;
    static Dictionary<string,MeshRenderer> kit;
    static float F(JToken t,string k)=>(float)t[k];

    static readonly Dictionary<string,(string from,string name)> work=new(){["Timber"]=("Timber 11","Timber far"),["Berry"]=("Berry patch 0","Berry patch far"),["Stone"]=("Outcrop","Outcrop far"),["Ore"]=("Ore","Ore far"),
        ["Coal"]=("Coal","Coal far"),["Sulfur"]=("Sulfur","Sulfur far"),["Saltpeter"]=("Saltpeter","Saltpeter far"),["Snare"]=("Snare","Snare far")};

    static void Work(Transform root,Transform hamlet,HamletServer host)
    {
        var g=new GameObject("Work far from home").transform;
        g.SetParent(root,false);
        var count=new Dictionary<string,int>();
        var added=new List<WorldSite>();
        foreach(var s in world["sites"])
        {
            var (from,name)=work[(string)s["kind"]];
            var src=hamlet.Cast<Transform>().Single(t=>t.name==from && t.GetComponent<WorldSite>());
            count[name]=count.TryGetValue(name,out int n)?n+1:1;
            var c=Object.Instantiate(src.gameObject,g);
            c.name=name+" "+count[name];
            float turn=(float)(count[name]*137.5%360);
            c.transform.SetPositionAndRotation(new Vector3(F(s,"x"),F(s,"y"),F(s,"z")),Quaternion.Euler(0,turn,0));
            added.Add(c.GetComponent<WorldSite>());
        }
        host.sites=host.sites.Where(s=>s).Concat(added).ToArray();
    }

    static void Beasts(HamletServer host)
    {
        var wild=host.wild.Where(p=>p && !p.name.Contains("far")).ToList();
        var g=new GameObject("Animals of the big world").transform;
        g.SetParent(GameObject.Find("Wild animals").transform,false);
        int i=0;
        foreach(var b in world["beasts"])
        {
            var src=wild.First(p=>p.Breed==(string)b["breed"]);
            var c=Object.Instantiate(src.gameObject,g);
            c.name=(string)b["breed"]+" far";
            var p=c.GetComponent<Prey>();
            p.herd=(int)b["group"]+1;
            p.size=.92f+.05f*(i++%4);
            c.transform.SetPositionAndRotation(host.land.Rest(new Vector3(F(b,"x"),0,F(b,"z"))),Quaternion.Euler(0,i*77,0));
            wild.Add(p);
        }
        host.wild=wild.ToArray();
    }

public static void Build(){
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity",OpenSceneMode.Single);
        var host=Object.FindAnyObjectByType<HamletServer>();
        var hamlet=GameObject.Find("Sloboda 1648").transform;
        var cam=Camera.main;
        var old=host.land;
        var add=EditorSceneManager.OpenScene("Assets/Stage48/World48.unity",OpenSceneMode.Additive);
        var roots=add.GetRootGameObjects();
        var land=roots.Single(x=>x.name=="Land48").GetComponent<Lands>();
        var forest=land.GetComponentInChildren<Forest>();
        foreach(var g in roots.Where(o=>o.name=="Sun"||o.name=="Overview"))Object.DestroyImmediate(g);
        UnityEngine.SceneManagement.SceneManager.MergeScenes(add,scene);
        var surface=hamlet.GetComponent<NavMeshSurface>();
        if(surface)Object.DestroyImmediate(surface);
        var extra=GameObject.Find("Animals of the big world");if(extra)Object.DestroyImmediate(extra);
        var original=hamlet.Find("Big world");
        foreach(var t in hamlet.Cast<Transform>().Where(t=>t!=original)){
            if(t.name=="Meadow"||t.name=="Mill pond"){t.gameObject.SetActive(false);continue;}
            var pos=t.position;
            if(Mathf.Abs(pos.x)<60 && Mathf.Abs(pos.z)<60 && t.childCount<50)t.position+=Vector3.up*(land.Height(pos)-old.Height(pos));
        }
        foreach(var r in scene.GetRootGameObjects()){
            if(r.GetComponent<CharacterController>() || r.GetComponent<NavMeshAgent>()){
                var p=r.transform.position;r.transform.position+=Vector3.up*(land.Height(p)-old.Height(p));
            }
        }
        Object.DestroyImmediate(original.gameObject);
        land.name="Big world";land.transform.SetParent(hamlet,true);
        host.land=land;forest.host=host;forest.view=cam;
        world=JObject.Parse(File.ReadAllText("D:/CONCLUSION/Checks/B48/Tools/World/out48/world.json"));
        Work(land.transform,hamlet,host);
        Beasts(host);
        var hunt=Object.Instantiate(host.hunt);hunt.land=Rect.MinMaxRect(-996,-996,996,996);
        AssetDatabase.CreateAsset(hunt,"Assets/Stage48/Hunt48.asset");host.hunt=hunt;
        var nav=land.GetComponent<NavMeshSurface>();nav.RemoveData();nav.navMeshData=null;
        var temp=new GameObject("BakeTrunks");forest.Plant(temp.transform);
        Physics.SyncTransforms();nav.BuildNavMesh();Object.DestroyImmediate(temp);
        AssetDatabase.CreateAsset(nav.navMeshData,"Assets/Stage48/PlayNav.asset");
        var p0=host.player.transform.position;
        if(NavMesh.SamplePosition(land.Rest(p0),out var hit,12,NavMesh.AllAreas))host.player.transform.position=hit.position;
        int n=land.lots.Count(l=>NavMesh.SamplePosition(land.Rest(new Vector3(l.gate.x,0,l.gate.y)),out _,3,NavMesh.AllAreas));
        Debug.Log($"Play48 gates {n} sites {host.sites.Length} animals {host.wild.Length} player {host.player.transform.position}");
        if(!EditorSceneManager.SaveScene(scene,"Assets/Stage48/Play48.unity"))throw new IOException();
        AssetDatabase.SaveAssets();
    }
}