// Editor-only step. CHECK COPY: -executeMethod QuestArt.Build adds the letter icon and writes the task rules to Farm.asset.
using System.Linq;
using UnityEngine;
using UnityEditor;
using Conclusion.World;
public static class QuestArt
{
    public static void Build()
    {
        const string to="Assets/UI/Icons/a_Quest.png";
        System.IO.File.Copy("D:/CONCLUSION/Tools/Characters/out/icons/a_Quest.png",to,true);
        if(!System.IO.File.Exists(to+".meta"))
        {
            // Same import settings as its neighbours, own identity.
            var meta=System.IO.File.ReadAllLines("Assets/UI/Icons/a_Orders.png.meta").Select(l=>l.StartsWith("guid:")?"guid: "+System.Guid.NewGuid().ToString("N"):l);
            System.IO.File.WriteAllLines(to+".meta",meta);
        }
        AssetDatabase.ImportAsset(to);
        var kit=Resources.Load<UiKit>("UiKit");
        var icon=AssetDatabase.LoadAssetAtPath<Texture2D>(to);
        if(!kit.symbols.Contains(icon)) kit.symbols=kit.symbols.Append(icon).ToArray();
        EditorUtility.SetDirty(kit);
        foreach(var g in AssetDatabase.FindAssets("t:FarmConfig")) { var p=AssetDatabase.GUIDToAssetPath(g); EditorUtility.SetDirty(AssetDatabase.LoadAssetAtPath<FarmConfig>(p)); Debug.Log("ART rules "+p); }
        AssetDatabase.SaveAssets();
        Debug.Log("ART icon "+icon+" "+kit.symbols.Length);
    }
}
