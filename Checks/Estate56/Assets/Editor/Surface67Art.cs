using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Block 67: gives straw, lime, wood, tiles and stone their own surface. Colours stay as they were. Old files are kept in Checks/Backup/materials66.
public static class Surface67Art
{
    static readonly (int kind,string[] names)[] kinds={
        (0,new[]{"Thatch","ThatchOld","Roof63Thatch","Roof63Old","Straw","Reed"}),(1,new[]{"Lime","White","WhiteU","Daub","A65White","A65Pale","Ochre","Sand","Clay","Cream","CreamU"}),(2,new[]{"Wood","WoodU","Shutter","OldWood","OldWoodDark","A65Wood","Floor","Beam","Pole","WoodDark","WoodDarkU","A65Dark","Bark","Withy"}),
        (5,new[]{"Log"}),(3,new[]{"Tile","Shingle","Slate","Shake","Roof63Shake","Roof63Shingle","Roof63Tile","A65Tile","A65Shake"}),(4,new[]{"Stone","Rock","OldStone","OldStoneDark","A65Stone","A65StoneDark","Brick","BrickDark","BrickPale","BrickU"})};
    // The shops, the post stations and the royal court were made of plain boxes that have only a colour for a name.
    static readonly (int kind,string[] names)[] plain={(0,new[]{"Paint_C9A15A"}),(1,new[]{"Paint_F1E8D6","Court_F9E4BC"}),(2,new[]{"Paint_5E3E28","Paint_7A5234","Paint_6E4A30","Paint_A07448","Court_976047","Court_81503A","Court_7D4A34","Court_714537","Court_563A32"}),(6,new[]{"Court_C2AF91","Court_A6937C","Court_EBD1A1"}),(3,new[]{"Paint_6B5A4C","Court_526875","Court_384956","Court_293843","Court_A94B34","Court_4C3931"}),(4,new[]{"Paint_93866E","Paint_B9AC92","Paint_9A5540","Court_877563","Court_9F896C","Court_CB9263","Court_C66548"})};
    public static int KindOf(string material) { foreach(var k in plain) if(k.names.Contains(material)) return k.kind; var n=material.StartsWith("C_") || material.StartsWith("J_")?material[2..]:material; if(n.StartsWith("H_new")) n=n[5..].Split('_')[0]; foreach(var k in kinds) if(k.names.Contains(n)) return k.kind; return -1; }
    public static void Build()
    {
        var shader=Shader.Find("Conclusion/Surface67"); if(!shader) throw new System.Exception("no shader"); var keep="D:/CONCLUSION/Checks/Backup/materials66/"; Directory.CreateDirectory(keep); int n=0;
        foreach(var id in AssetDatabase.FindAssets("t:Material",new[]{"Assets/Art/Village","Assets/Stage48"}))
        {
            var path=AssetDatabase.GUIDToAssetPath(id); if(!path.EndsWith(".mat")) continue; var m=AssetDatabase.LoadAssetAtPath<Material>(path); int kind=KindOf(m.name); if(kind<0 || m.shader.name!="Universal Render Pipeline/Lit" && m.shader!=shader) continue;
            var copy=keep+Path.GetFileName(path); if(!File.Exists(copy)) File.Copy(path,copy); var c=m.GetColor("_BaseColor"); var t=m.GetTexture("_BaseMap"); float s=m.GetFloat("_Smoothness"); m.shader=shader; m.SetColor("_BaseColor",c); m.SetTexture("_BaseMap",t); m.SetFloat("_Smoothness",Mathf.Min(s,.25f)); m.SetFloat("_Kind",kind); m.enableInstancing=true; EditorUtility.SetDirty(m); n++;
        }
        // The red of two roofs is also the red of caps and awnings, so the roofs get a paint of their own.
        const string red="Assets/Resources/Roof67Red.mat"; var roof=AssetDatabase.LoadAssetAtPath<Material>(red); if(!roof) { roof=new Material(shader); AssetDatabase.CreateAsset(roof,red); } roof.SetColor("_BaseColor",new Color(.60f,.25f,.20f)); roof.SetFloat("_Kind",3); roof.SetFloat("_Smoothness",.1f); roof.enableInstancing=true; EditorUtility.SetDirty(roof);
        const string green="Assets/Resources/Roof67Green.mat"; var copper=AssetDatabase.LoadAssetAtPath<Material>(green); if(!copper) { copper=new Material(shader); AssetDatabase.CreateAsset(copper,green); } copper.SetColor("_BaseColor",new Color(.27f,.47f,.39f)); copper.SetFloat("_Kind",3); copper.SetFloat("_Smoothness",.1f); copper.enableInstancing=true; EditorUtility.SetDirty(copper);
        AssetDatabase.SaveAssets(); Debug.Log("ART surfaces "+n);
    }
}

// The paint of the sparks on jewellery.
public static class Glint67Art
{
    public static void Build()
    {
        const string path="Assets/Resources/Glint67.mat"; var m=AssetDatabase.LoadAssetAtPath<Material>(path); if(!m) { m=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m,path); }
        m.SetFloat("_Surface",1); m.SetFloat("_Blend",2); m.SetFloat("_ZWrite",0); m.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.One); m.SetOverrideTag("RenderType","Transparent"); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue=3100; m.SetColor("_BaseColor",Color.white); EditorUtility.SetDirty(m); AssetDatabase.SaveAssets(); Debug.Log("ART glint");
    }
}
