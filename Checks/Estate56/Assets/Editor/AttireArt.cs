// Block 63: rich clothes and jewellery. CHECK COPY only. -executeMethod AttireArt.Build. Villager.fbx, its prefab and its avatar stay as they are.
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using Conclusion.World;

public static class AttireArt
{
    const string From="D:/CONCLUSION/Tools/Characters/out/", Dir="Assets/Art/Characters/", To="Assets/Resources/Attire/";
    static readonly string[] rich={"8E1B2E","1F4A78","1F5A43","5B2A66","26262E","E8DEC4"};
    static Material Paint(string name,string hex)
    {
        Directory.CreateDirectory(Dir+"Attire"); var path=Dir+"Attire/"+name+".mat"; var m=AssetDatabase.LoadAssetAtPath<Material>(path); if(!m) { m=new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m,path); }
        m.enableInstancing=true; ColorUtility.TryParseHtmlString("#"+hex,out var c); m.SetColor("_BaseColor",c); m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+"VillagerRamp.png"));
        void Set(float metal,float smooth,Color? glow=null) { m.SetFloat("_Metallic",metal); m.SetFloat("_Smoothness",smooth); if(glow is {} g) { m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None; m.SetColor("_EmissionColor",g); } }
        switch(name) { case "Gold63": Set(.55f,.68f,new Color(.16f,.09f,.015f)); break; case "Silver63": Set(.5f,.66f); break; case "Diamond63": Set(.1f,.95f,new Color(.10f,.17f,.26f)); break; case "Ruby63": Set(.1f,.92f,new Color(.38f,.02f,.05f)); break; case "Emerald63": Set(.1f,.92f,new Color(.02f,.28f,.12f)); break; case "Pearl63": Set(.05f,.8f,new Color(.12f,.11f,.10f)); break; case "Black63": Set(0,.45f); break; default: Set(0,name.StartsWith("Rich")?.24f:.06f); break; }
        EditorUtility.SetDirty(m); return m;
    }
    public static void Build()
    {
        var path=Dir+"Attire.fbx"; File.Copy(From+"Attire.fbx",path,true); AssetDatabase.ImportAsset(path); var mi=(ModelImporter)AssetImporter.GetAtPath(path);
        mi.importNormals=ModelImporterNormals.Import; mi.importTangents=ModelImporterTangents.None; mi.importBlendShapes=mi.importCameras=mi.importLights=mi.importAnimation=false; mi.animationType=ModelImporterAnimationType.Human; mi.avatarSetup=ModelImporterAvatarSetup.CopyFromOther;
        mi.sourceAvatar=AssetDatabase.LoadAllAssetsAtPath(Dir+"Villager.fbx").OfType<Avatar>().First(); mi.isReadable=false; mi.SaveAndReimport();
        var tones=(JObject)JObject.Parse(File.ReadAllText(From+"attire.json"))["tones"]; Directory.CreateDirectory(To+"Icons"); AssetDatabase.Refresh();
        tones["Diamond63"]="BFDDF2"; var stuff=tones.Properties().ToDictionary(p=>p.Name,p=>Paint(p.Name,(string)p.Value)); stuff["Linen"]=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Materials/Cloth_F4EEDF.mat"); if(!stuff["Linen"]) throw new System.Exception("no linen");
        var g=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path)); g.name="Kit"; foreach(var a in g.GetComponentsInChildren<Animator>()) Object.DestroyImmediate(a); int n=0;
        foreach(var r in g.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { r.sharedMaterials=r.sharedMaterials.Select(m=>{ var id=m.name.Split(' ')[0]; return id=="Linen"?Linen(stuff["Linen"]):stuff[id]; }).ToArray(); n++; }
        var near=g.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r=>!r.name.EndsWith("_LOD1")); foreach(var r in near) { var far=g.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(x=>x.name==r.name+"_LOD1"); if(!far.sharedMaterials.Select(m=>m.name).SequenceEqual(r.sharedMaterials.Select(m=>m.name))) throw new System.Exception("LOD surfaces differ "+r.name); }
        g.AddComponent<AttireKit>().rich=rich.Select((c,i)=>Paint("Rich_"+i,c)).ToArray(); PrefabUtility.SaveAsPrefabAsset(g,To+"Kit.prefab"); Object.DestroyImmediate(g); AssetDatabase.SaveAssets(); Debug.Log("ART attire done "+n);
    }
    // The white of these things is their own, whatever shirt the person has.
    static Material Linen(Material like) { var m=Paint("Linen63","F4EEDF"); return m; }
}
