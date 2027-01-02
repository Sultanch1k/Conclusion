using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

// Block 69: the mace, the anvil, the yard and the stone. -executeMethod Legend69Art.Build writes Resources/Legend69. The scene is not touched.
public static class Legend69Art
{
    const string Out="Assets/Stage48/Resources/", Art="Assets/Art/Fauna/", From="D:/CONCLUSION/Tools/Characters/out/";
    public static void All() { HorseArt.Build(); Build(); }
    public static void Build()
    {
        string fbx=Art+"Legends69.fbx"; File.Copy(From+"Legends69.fbx",fbx,true); if(!File.Exists(fbx+".meta")) File.WriteAllLines(fbx+".meta",File.ReadAllLines(Art+"Ox.fbx.meta").Select(l=>l.StartsWith("guid:")?"guid: "+Guid.NewGuid().ToString("N"):l)); AssetDatabase.ImportAsset(fbx,ImportAssetOptions.ForceUpdate);
        var colors=(JObject)JObject.Parse(File.ReadAllText(From+"legends69.json"))["colors"]; var coat=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/OxCoat.mat"); if(!AssetDatabase.IsValidFolder(Out+"Legend69")) AssetDatabase.CreateFolder(Out.TrimEnd('/'),"Legend69"); if(!AssetDatabase.IsValidFolder(Art+"Materials/Legend69")) AssetDatabase.CreateFolder(Art+"Materials","Legend69");
        Material Of(string n)
        {
            n=n.Split('.')[0]; var path=Art+"Materials/Legend69/"+n+".mat"; var m=AssetDatabase.LoadAssetAtPath<Material>(path); if(!m) AssetDatabase.CreateAsset(m=new Material(coat),path); ColorUtility.TryParseHtmlString("#"+(string)colors[n],out var c); m.SetColor("_BaseColor",c); m.SetColor("_Color",c);
            void Set(float metal,float smooth,Color? glow=null) { m.SetFloat("_Metallic",metal); m.SetFloat("_Smoothness",smooth); if(glow is {} g) { m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None; m.SetColor("_EmissionColor",g); } }
            switch(n) { case "Copper": Set(.5f,.58f,new Color(.05f,.018f,.005f)); break; case "MaceIron": case "MaceEdge": case "AnvilIron": Set(.45f,.5f); break; case "AnvilTop": Set(.5f,.66f); break; case "Bronze": case "SunGold": Set(.5f,.62f,new Color(.08f,.05f,.01f)); break; case "StoneRed": Set(.05f,.94f,new Color(.55f,.02f,.05f)); break; case "Glass": Set(0,.9f); break; default: Set(0,.12f); break; }
            EditorUtility.SetDirty(m); return m;
        }
        foreach(var r in AssetDatabase.LoadAssetAtPath<GameObject>(fbx).GetComponentsInChildren<MeshRenderer>())
        {
            var g=new GameObject(r.name); var c=new GameObject("Look"); c.transform.SetParent(g.transform,false); c.transform.localRotation=r.transform.localRotation; c.transform.localScale=r.transform.localScale; c.AddComponent<MeshFilter>().sharedMesh=r.GetComponent<MeshFilter>().sharedMesh; var face=c.AddComponent<MeshRenderer>(); face.sharedMaterials=r.sharedMaterials.Select(m=>Of(m.name)).ToArray();
            if(r.name!="Mace") { var group=g.AddComponent<LODGroup>(); group.SetLODs(new[]{new LOD(.012f,new Renderer[]{face})}); group.RecalculateBounds(); } PrefabUtility.SaveAsPrefabAsset(g,Out+"Legend69/"+r.name+".prefab"); Debug.Log($"ART69 {r.name} {face.bounds.size:0.00} mid {face.bounds.center:0.00}"); Object.DestroyImmediate(g);
        }
        AssetDatabase.SaveAssets(); Debug.Log("ART69 done");
    }
}
