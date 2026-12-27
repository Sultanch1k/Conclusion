using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Conclusion.World;
using Unity.AI.Navigation;
using System.Collections.Generic;

public static class FarmScene
{
    static Material Mat(string key)
    {
        var path="Assets/Hamlet/"+key+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m) return m;
        m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        ColorUtility.TryParseHtmlString("#"+key,out var c);
        m.color=c;
        m.SetFloat("_Smoothness",.08f);
        AssetDatabase.CreateAsset(m,path);
        return m;
    }
    static void Detail(Transform parent,Vector3 position,Vector3 size,string color)
    {
        var t=GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
        t.SetParent(parent,false);
        t.localPosition=position;
        t.localScale=size;
        Object.DestroyImmediate(t.GetComponent<Collider>());
        t.GetComponent<Renderer>().sharedMaterial=Mat(color);
    }
    static void Node(SiteKind kind,float x,float z,string color,int units)
    {
        var root=Object.FindAnyObjectByType<NavMeshSurface>().transform;
        var site=new GameObject(kind.ToString()).AddComponent<WorldSite>();
        site.transform.SetParent(root,false);
        site.transform.position=new Vector3(x,0,z);
        site.kind=kind;
        site.units=units;
        var col=site.gameObject.AddComponent<BoxCollider>();
        col.center=new Vector3(0,.55f,0);
        col.size=new Vector3(1.7f,1.1f,1.3f);
        if(kind==SiteKind.Snare)
        {
            for(int i=0;i<5;i++)
            {
                Detail(site.transform,new Vector3(i*.31f-.62f,.35f,0),new Vector3(.1f,.7f,1),"71402A");
                Detail(site.transform,new Vector3(0,.73f,i*.21f-.42f),new Vector3(1.5f,.09f,.1f),"C18A45");
            }
        }
        else for(int i=-1;i<=1;i++)
        {
            Detail(site.transform,new Vector3(i*.53f,.34f,0),new Vector3(.62f,.79f,1.1f),"5A5960");
            Detail(site.transform,new Vector3(i*.53f,i==0?.89f:.73f,0),new Vector3(.43f,i==0?.68f:.4f,.62f),color);
        }
        Access(site);
    }
    static void Access(WorldSite site)
    {
        site.access=new GameObject("Approach").transform;
        site.access.SetParent(site.transform,false);
        site.access.localPosition=new Vector3(0,0,-1.7f);
    }

    public static void Build()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        var host=Object.FindAnyObjectByType<HamletServer>();
        if(!host.farm)
        {
            host.farm=ScriptableObject.CreateInstance<FarmConfig>();
            AssetDatabase.CreateAsset(host.farm,"Assets/Configs/Farm.asset");
            host.multiplier=host.farm.fast;
            host.family[1].initialEnergy=84;
            Node(SiteKind.Ore,7,-14,"B45A37",16);
            Node(SiteKind.Coal,10,-14,"29242B",20);
            Node(SiteKind.Sulfur,14,-14,"D3AF3E",8);
            Node(SiteKind.Saltpeter,17,-14,"D8DBCB",8);
            Node(SiteKind.Snare,-7,-15,"",6);
            var oven=GameObject.Find("Clay oven").AddComponent<WorldSite>();
            oven.kind=SiteKind.Oven;
            Access(oven);
            host.sites=Object.FindObjectsByType<WorldSite>();
            var wheat=new Mesh();
            var parts=new List<CombineInstance>();
            var sample=GameObject.CreatePrimitive(PrimitiveType.Cube);
            var box=sample.GetComponent<MeshFilter>().sharedMesh;
            for(int x=-4;x<=4;x++)
                for(int z=-9;z<=9;z++)
                {
                    float y=.87f+.15f*Mathf.Sin(7*x+z*2);
                    var p=new Vector3(.61f*x,.5f*y,.39f*z);
                    parts.Add(new CombineInstance {mesh=box,transform=Matrix4x4.TRS(p,Quaternion.identity,new Vector3(.045f,y,.045f))});
                    parts.Add(new CombineInstance {mesh=box,transform=Matrix4x4.TRS(p+Vector3.up*y*.51f,Quaternion.Euler(0,0,14),new Vector3(.136f,.32f,.11f))});
                }
            Object.DestroyImmediate(sample);
            wheat.CombineMeshes(parts.ToArray());
            AssetDatabase.CreateAsset(wheat,"Assets/Hamlet/Wheat.asset");
            foreach(var s in host.sites)
            {
                if(s.kind!=SiteKind.Field) continue;
                s.green=Mat("76A03D");
                s.ripe=Mat("EDB634");
                s.crop=new GameObject("Rye").transform;
                s.crop.SetParent(s.transform,false);
                s.crop.localPosition=Vector3.up*.12f;
                s.crop.gameObject.AddComponent<MeshFilter>().sharedMesh=wheat;
                s.crop.gameObject.AddComponent<MeshRenderer>().sharedMaterial=s.green;
                s.crop.gameObject.SetActive(false);
            }
            var surface=Object.FindAnyObjectByType<NavMeshSurface>();
            Physics.SyncTransforms();
            surface.BuildNavMesh();
            AssetDatabase.CreateAsset(surface.navMeshData,"Assets/Hamlet/HamletNav.asset");
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }
        SliceAudit.Check();
    }
}
