// Editor-only step. CHECK COPY: -executeMethod BuildArt.Build adds the building icons and writes the list of buildings to the farm configs.
using System.Linq;
using UnityEngine;
using UnityEditor;
using Conclusion.World;
public static class BuildArt
{
    public static Texture2D Icon(string name)
    {
        string to="Assets/UI/Icons/"+name+".png";
        System.IO.File.Copy("D:/CONCLUSION/Tools/Characters/out/icons/"+name+".png",to,true);
        if(!System.IO.File.Exists(to+".meta"))
            System.IO.File.WriteAllLines(to+".meta",System.IO.File.ReadAllLines("Assets/UI/Icons/a_Orders.png.meta").Select(l=>l.StartsWith("guid:")?"guid: "+System.Guid.NewGuid().ToString("N"):l));
        AssetDatabase.ImportAsset(to);
        var kit=Resources.Load<UiKit>("UiKit");
        var icon=AssetDatabase.LoadAssetAtPath<Texture2D>(to);
        if(!kit.symbols.Contains(icon)) kit.symbols=kit.symbols.Append(icon).ToArray();
        EditorUtility.SetDirty(kit);
        return icon;
    }
    public static void Build()
    {
        foreach(var n in new[]{"a_Build","b_Storage","b_Oven","b_Bench","b_Bed","b_Fence"}) Icon(n);
        GameObject Look(string n)=>AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Village/"+n+".prefab");
        var list=new[]{
            new Buildable{id="Storage",icon="b_Storage",name="Склад",note="Ще 200 місць. Їжу й речі можна брати й тут",first=Item.Wood,a=30,hours=3,look=Look("Komora"),scale=.62f,turn=180,size=new(5,2.9f,3.7f),access=2.9f,station=true,kind=SiteKind.Pantry,slots=200,most=4},
            new Buildable{id="Oven",icon="b_Oven",name="Піч",note="Пече хліб. Кожна піч працює окремо",first=Item.Stone,a=20,hours=1.5f,look=Look("ClayOven"),turn=180,size=new(1.9f,2,1.7f),access=1.7f,station=true,kind=SiteKind.Oven},
            new Buildable{id="Bench",icon="b_Bench",name="Майстерня",note="Ще один верстат із власною чергою",first=Item.Board,a=30,second=Item.Stone,b=10,hours=2,look=Look("Workbench"),turn=180,size=new(2.3f,1.1f,1.15f),access=1.5f,station=true,kind=SiteKind.Bench},
            new Buildable{id="Bed",icon="b_Bed",name="Ліжко",note="Родина спить у найближчому вільному",first=Item.Board,a=4,hours=.5f,look=Look("Bed"),turn=180,size=new(2.34f,.6f,1.17f),access=1.55f,station=true,kind=SiteKind.Bed},
            new Buildable{id="Fence",icon="b_Fence",name="Паркан",note="Стримує звіра. Люди переступають",first=Item.Wood,a=3,hours=.25f,look=Look("Wattle"),shift=new(.85f,0,0),size=new(1.7f,.95f,.2f),strength=60,most=80}
        };
        foreach(var g in AssetDatabase.FindAssets("t:FarmConfig"))
        {
            var c=AssetDatabase.LoadAssetAtPath<FarmConfig>(AssetDatabase.GUIDToAssetPath(g));
            c.build.list=list;
            EditorUtility.SetDirty(c);
            Debug.Log("ART builds "+c.name+" "+c.build.list.Count(b=>b.look));
        }
        AssetDatabase.SaveAssets();
    }
}
