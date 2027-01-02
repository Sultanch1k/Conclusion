using System.Linq;
using UnityEditor;
using UnityEngine;
using Conclusion.World;

// Block 19: the chest every settler gets and the field he can plough. Adds two entries, keeps all the numbers around them.
public static class EstateArt
{
    public static void Build()
    {
        GameObject Look(string n)=>AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Village/"+n+".prefab");
        foreach(var n in new[]{"Pantry","Soil"})
        {
            var g=Object.Instantiate(Look(n));
            var b=new Bounds(); foreach(var r in g.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            Debug.Log("ART size "+n+" "+b.min+" "+b.max+" readable "+g.GetComponentInChildren<MeshFilter>().sharedMesh.isReadable);
            Object.DestroyImmediate(g);
        }
        var field=new Buildable{id="Field",icon="a_Field",name="Поле",note="Своя пшениця. Засівайте й жніть самі, зерно лягає у скриню",first=Item.Wood,a=6,hours=1,look=Look("Soil"),size=new(5.8f,.3f,8),access=4.7f,station=true,kind=SiteKind.Field,most=3,lotOnly=true};
        var chest=new Buildable{id="Chest",icon="b_Storage",name="Скриня",note="Стоїть на вашій землі від першого дня",look=Look("Pantry"),turn=180,size=new(2,1.2f,1.3f),access=1.65f,station=true,kind=SiteKind.Pantry,most=1,lotOnly=true,gift=true};
        foreach(var id in AssetDatabase.FindAssets("t:FarmConfig"))
        {
            var c=AssetDatabase.LoadAssetAtPath<FarmConfig>(AssetDatabase.GUIDToAssetPath(id));
            c.build.list=c.build.list.Where(b=>b.id!="Field" && b.id!="Chest").Append(field).Append(chest).ToArray();
            c.build.estate=new EstateRules{chest=40,gifts=new[]{
                new Gift{item=Item.Board,n=30},new Gift{item=Item.Stone,n=10},new Gift{item=Item.Wood,n=12},new Gift{item=Item.Food,n=8},new Gift{item=Item.Seeds,n=10}}};
            EditorUtility.SetDirty(c);
            Debug.Log("ART builds "+c.name+" "+string.Join(" ",c.build.list.Select(b=>b.id+(b.look?"":"?"))));
        }
        AssetDatabase.SaveAssets();
    }
}
