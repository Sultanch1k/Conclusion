// Block 64: the stuffs of chips and sparks. -executeMethod WorkArt.Build
using UnityEditor;
using UnityEngine;
public static class WorkArt
{
    public static void Build()
    {
        if(!AssetDatabase.IsValidFolder("Assets/Resources/Work")) AssetDatabase.CreateFolder("Assets/Resources","Work");
        void Make(string id,Color c,Color glow) { var p="Assets/Resources/Work/"+id+".mat"; var m=AssetDatabase.LoadAssetAtPath<Material>(p); if(!m) { m=new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m,p); } m.SetColor("_BaseColor",c); m.SetFloat("_Smoothness",.05f); if(glow!=Color.black) { m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None; m.SetColor("_EmissionColor",glow); } EditorUtility.SetDirty(m); }
        Make("Chip",Color.white,Color.black);
        void Copy(string from,string id) { var p="Assets/Resources/Work/"+id+".mat"; AssetDatabase.DeleteAsset(p); AssetDatabase.CopyAsset("Assets/Art/Effects/"+from+".mat",p); } Copy("Puff","Smoke"); Copy("BlueFire","Spark");
        var n=AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("Neighbour t:Prefab")[0])).GetComponent<Conclusion.World.Neighbour>(); var g=new GameObject("Grips"); var k=g.AddComponent<Conclusion.World.Grips64>(); k.metre=n.metre; k.tools=System.Array.FindAll(n.tools,t=>!t.always && !t.head && t.when is Conclusion.World.VillagerPose.Motion.Forge or Conclusion.World.VillagerPose.Motion.Scrape); PrefabUtility.SaveAsPrefabAsset(g,"Assets/Resources/Work/Grips.prefab"); Object.DestroyImmediate(g); Debug.Log("ART grips from "+n.tools.Length+" metre "+n.metre);
        AssetDatabase.SaveAssets(); Debug.Log("ART work done");
    }
}
