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

public static class Stage48C
{
    const string Village="Assets/Art/Village/", Dir="Assets/Stage48/", Plan="D:/CONCLUSION/Checks/B48/Tools/World/out48/", Kit="D:/CONCLUSION/Tools/Characters/out/";
    static JObject world;
    static float F(JToken t,string k)=>(float)t[k];
    static Shape Shape(Renderer r)=>new(){mesh=r.GetComponent<MeshFilter>().sharedMesh,materials=r.sharedMaterials,lie=r.transform.root.worldToLocalMatrix*r.transform.localToWorldMatrix};
    static Forest Woods(Transform root,HamletServer host)
    {
        File.Copy(Plan+"woods.bytes",Dir+"Woods.bytes",true);
        AssetDatabase.ImportAsset(Dir+"Woods.bytes");
        var plan=AssetDatabase.LoadAssetAtPath<TextAsset>(Dir+"Woods.bytes");
        var g=new GameObject("Forest");
        g.transform.SetParent(root,false);
        var forest=g.AddComponent<Forest>();
        forest.host=host; forest.view=Camera.main; forest.plan=plan;
        forest.kinds=world["kinds"].Select(k=>
        {
            var name=(string)k;
            var p=AssetDatabase.LoadAssetAtPath<GameObject>(Village+name+".prefab");
            var lods=p.GetComponent<LODGroup>().GetLODs();
            var b=lods[0].renderers[0].bounds;
            var kind=new Forest.Kind{name=name,near=Shape(lods[0].renderers[0]),far=Shape(lods[1].renderers[0]),crown=Mathf.Max(b.extents.x,b.extents.z)*.95f,trunk=.27f,tall=2.9f,gone=310};
            if(name=="Bush") { kind.trunk=0; kind.crown=0; kind.gone=95; kind.simple=14; }
            if(name=="Outcrop") { kind.trunk=.85f; kind.tall=1.15f; kind.crown=0; kind.gone=130; kind.simple=16; }
            if(name=="Stump") { kind.trunk=.26f; kind.tall=.5f; kind.crown=0; kind.gone=60; kind.simple=10; }
            if(name=="RiverStone") { kind.trunk=0; kind.crown=0; kind.gone=60; kind.simple=10; }
            return kind;
        }).ToArray();
return forest;}
    static Dictionary<string,Material> colors=new();
    static Material Paint(Material src) {
        string k=src.name.Split('.')[0];
        if(colors.TryGetValue(k,out var m))return m;
        var pal=JObject.Parse(File.ReadAllText(Dir+"village48.json"));
        if(pal[k]==null){Debug.LogWarning("48 palette missing "+k);return src;}
        m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        ColorUtility.TryParseHtmlString("#"+(string)pal[k],out var c);m.color=c;m.enableInstancing=true;
        AssetDatabase.CreateAsset(m,Dir+"C_"+k+".mat");colors[k]=m;return m;
    }
    public static void Build(){
        var scene=EditorSceneManager.OpenScene(Dir+"Terrain48.unity",OpenSceneMode.Single);
        var land=GameObject.Find("Land48").GetComponent<Lands>();
        world=JObject.Parse(File.ReadAllText(Plan+"world.json"));
        var cam=GameObject.Find("Overview").GetComponent<Camera>();cam.tag="MainCamera";
        var forest=Woods(land.transform,null);forest.view=cam;
        var fbx=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Village48.fbx");
        var meshes=fbx.GetComponentsInChildren<MeshRenderer>(true).ToDictionary(r=>r.name);
        Debug.Log("48 meshes "+string.Join(",",meshes.Keys));
        var parent=GameObject.Find("things").transform;
        var original=parent.Cast<Transform>().ToArray();
        int n=0;
        foreach(var p in world["things"]){
            var old=original[n++];string name=(string)p["name"];
            if(!meshes.ContainsKey(name))continue;
            var g=new GameObject(name);g.transform.SetParent(parent,false);
            g.transform.SetPositionAndRotation(new Vector3(F(p,"x"),F(p,"y"),F(p,"z")),Quaternion.Euler(0,F(p,"turn"),0));
            var group=g.AddComponent<LODGroup>();var lods=new LOD[2];
            for(int j=0;j<2;j++){
                var src=meshes[name+(j==0?"":"_LOD1")];
                var child=new GameObject("Detail"+j);child.transform.SetParent(g.transform,false);
                var a=fbx.transform.worldToLocalMatrix*src.transform.localToWorldMatrix;
                child.transform.localPosition=a.GetColumn(3);child.transform.localRotation=a.rotation;child.transform.localScale=a.lossyScale;
                child.AddComponent<MeshFilter>().sharedMesh=src.GetComponent<MeshFilter>().sharedMesh;
                var r=child.AddComponent<MeshRenderer>();r.sharedMaterials=src.sharedMaterials.Select(Paint).ToArray();
                lods[j]=new LOD(j==0?.09f:.001f,new Renderer[]{r});
                if(j==0 && name!="Lantern" && name!="FishRack"){
                    var col=child.AddComponent<BoxCollider>();col.size=child.GetComponent<MeshFilter>().sharedMesh.bounds.size;col.center=child.GetComponent<MeshFilter>().sharedMesh.bounds.center;
                }
            }
            group.SetLODs(lods);group.RecalculateBounds();
            Object.DestroyImmediate(old.gameObject);
        }
        var ground=land.ground;var trunks=new GameObject("BakeTrunks");
        forest.Plant(trunks.transform);
        var area=new GameObject("Deep water").AddComponent<NavMeshModifierVolume>();
        area.area=1;area.size=new Vector3(2080,8,2080);area.center=new Vector3(0,-4.55f,0);
        var surface=land.gameObject.AddComponent<NavMeshSurface>();surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;
        surface.overrideVoxelSize=true;surface.voxelSize=.24f;surface.overrideTileSize=true;surface.tileSize=128;
        Physics.SyncTransforms();surface.BuildNavMesh();Object.DestroyImmediate(trunks);
        if(!surface.navMeshData)throw new Exception("No navmesh");
        AssetDatabase.CreateAsset(surface.navMeshData,Dir+"Routes48.asset");
        int count=0;foreach(var lot in land.lots){
            var pos=land.Rest(new Vector3(lot.gate.x,0,lot.gate.y));if(NavMesh.SamplePosition(pos,out var hit,3,NavMesh.AllAreas))count++;
        }
        Debug.Log("48 gates="+count+" models="+parent.Cast<Transform>().Count(t=>meshes.ContainsKey(t.name))+" trees="+BitConverter.ToInt32(forest.plan.bytes,4));
        if(!EditorSceneManager.SaveScene(scene,Dir+"World48.unity"))throw new IOException();
        AssetDatabase.SaveAssets();
    }
}
