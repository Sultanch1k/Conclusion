using System; using System.IO; using System.Linq; using UnityEditor; using UnityEngine; using Conclusion.World;
// Block 43: icons of the kitchen and the garden into the kit. No scene is touched.
public static class GardenArt
{
    const string Source="D:/CONCLUSION/Tools/Characters/out/icons/";
    public static void Icons()
    {
        var ui=AssetDatabase.LoadAssetAtPath<UiKit>("Assets/UI/Resources/UiKit.asset");
        string dir=Path.GetDirectoryName(AssetDatabase.GetAssetPath(ui.items[(int)Item.Axe])).Replace('\\','/')+"/";
        var list=ui.items.ToList(); while(list.Count<(int)Item.Count) list.Add(null);
        for(var i=Item.Crumbs;i<Item.Count;i++)
        {
            string to=dir+i+".png"; File.Copy(Source+i+".png",to,true);
            if(!File.Exists(to+".meta")) File.WriteAllLines(to+".meta",File.ReadAllLines(dir+"Axe.png.meta").Select(l=>l.StartsWith("guid:")?"guid: "+Guid.NewGuid().ToString("N"):l));
            AssetDatabase.ImportAsset(to); list[(int)i]=AssetDatabase.LoadAssetAtPath<Texture2D>(to);
        }
        // The faces of the foreign courts.
        foreach(var from in Directory.GetFiles(Source,"p_Folk_*.png"))
        {
            string name=Path.GetFileNameWithoutExtension(from), to=dir+name+".png";
            if(ui.symbols.Any(t=>t && t.name==name)) continue;
            File.Copy(from,to,true);
            if(!File.Exists(to+".meta")) File.WriteAllLines(to+".meta",File.ReadAllLines(dir+"p_Ostap.png.meta").Select(l=>l.StartsWith("guid:")?"guid: "+Guid.NewGuid().ToString("N"):l));
            AssetDatabase.ImportAsset(to); ui.symbols=ui.symbols.Append(AssetDatabase.LoadAssetAtPath<Texture2D>(to)).ToArray();
        }
        Debug.Log($"ART symbols {ui.symbols.Length} empty {ui.symbols.Count(t=>!t)}");
        ui.items=list.ToArray(); EditorUtility.SetDirty(ui); AssetDatabase.SaveAssets();
        Debug.Log($"ART garden icons {ui.items.Length} empty {ui.items.Count(t=>!t)}");
        EditorApplication.Exit(ui.items.Any(t=>!t)?1:0);
    }
}
