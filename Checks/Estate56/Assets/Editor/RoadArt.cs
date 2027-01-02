// Block 59: the ox of the steppe and everything that is met on the road, as one thing in Resources. CHECK COPY only. -executeMethod RoadArt.Build
using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using Conclusion.World;
using Object=UnityEngine.Object;

public static class RoadArt
{
    const string Fauna="Assets/Art/Fauna/", From="D:/CONCLUSION/Tools/Characters/out/", Folk="Assets/Art/Village/Folk/";
    public static void Build()
    {
        File.Copy(From+"Ox.fbx",Fauna+"Ox.fbx",true);
        if(!File.Exists(Fauna+"Ox.fbx.meta")) File.WriteAllLines(Fauna+"Ox.fbx.meta",File.ReadAllLines(Fauna+"Horse.fbx.meta").Select(l=>l.StartsWith("guid:")?"guid: "+Guid.NewGuid().ToString("N"):l));
        AssetDatabase.ImportAsset(Fauna+"Ox.fbx"); var info=JObject.Parse(File.ReadAllText(From+"ox.json"));
        var kit=AssetDatabase.LoadAssetAtPath<GameObject>(Fauna+"Ox.fbx").GetComponentsInChildren<MeshRenderer>().ToDictionary(r=>r.name);
        Vector3 Joint(string n) { var a=(JArray)info["joints"][n]; return new Vector3(0,(float)a[2],-(float)a[1]); }
        Material Paint(string s)
        {
            var path=Fauna+"Materials/"+s+".mat"; var m=AssetDatabase.LoadAssetAtPath<Material>(path); if(m && !(s.StartsWith("Ox") || s=="Horn")) return m;
            if(!m) { m=new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m,path); }
            m.enableInstancing=true; ColorUtility.TryParseHtmlString("#"+(string)info["colors"][s],out var c); m.SetColor("_BaseColor",c); m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Characters/VillagerRamp.png")); m.SetFloat("_Smoothness",s=="Horn"?.4f:.12f); m.SetFloat("_Metallic",0); EditorUtility.SetDirty(m); return m;
        }
        Transform Part(string mesh,Transform parent,Vector3 at,string name)
        {
            var src=kit[mesh]; var j=new GameObject(name).transform; j.SetParent(parent,false); j.localPosition=at; var g=new GameObject(mesh); g.transform.SetParent(j,false); g.transform.localRotation=src.transform.localRotation; g.transform.localScale=src.transform.lossyScale;
            g.AddComponent<MeshFilter>().sharedMesh=src.GetComponent<MeshFilter>().sharedMesh; g.AddComponent<MeshRenderer>().sharedMaterials=src.sharedMaterials.Select(m=>Paint(m.name.Split(' ')[0])).ToArray(); return j;
        }
        var ox=new GameObject("Ox"); Part("Ox_Body",ox.transform,Joint("Ox_Body"),"Body"); Part("Ox_Head",ox.transform,Joint("Ox_Head"),"Head"); Part("Ox_Yoke",ox.transform,Joint("Ox_Yoke")+Vector3.right*.55f,"Yoke");
        for(int i=0;i<4;i++) { var n=i<2?"Ox_Fore":"Ox_Hind"; Part(n,ox.transform,Joint(n)+Vector3.right*(i%2==0?-.15f:.15f),"Leg"+i); }
        var b=new Bounds(Vector3.up,Vector3.zero); foreach(var r in ox.GetComponentsInChildren<MeshRenderer>()) b.Encapsulate(r.bounds); Debug.Log("ART ox "+b.min+" "+b.max);
        var body=PrefabUtility.SaveAsPrefabAsset(ox,Fauna+"Ox.prefab"); Object.DestroyImmediate(ox);
        var root=new GameObject("RoadKit"); var k=root.AddComponent<RoadKit59>(); k.ox=body; k.covered=Load("WagonCovered"); k.open=Load("WagonOpen"); k.fire=Load("Campfire");
        foreach(var w in new[]{k.covered,k.open}) { var c=Object.Instantiate(w); var q=new Bounds(c.transform.position,Vector3.zero); foreach(var r in c.GetComponentsInChildren<Renderer>()) q.Encapsulate(r.bounds); Debug.Log($"ART {w.name} {q.min} {q.max}"); Object.DestroyImmediate(c); }
        PrefabUtility.SaveAsPrefabAsset(root,"Assets/Resources/RoadKit.prefab"); Object.DestroyImmediate(root); AssetDatabase.SaveAssets(); Debug.Log("ART road done");
        GameObject Load(string n)=>AssetDatabase.LoadAssetAtPath<GameObject>(Folk+n+".prefab");
    }
}
