// Editor-only step for 38.2: -executeMethod HorseArt.Build imports the saddle horse, its picture and its sounds and makes the prefab in Resources.
// The scene is not touched: whoever sits in the saddle loads the horse by name (see Mount).
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEditor;
using Conclusion.World;
using Object=UnityEngine.Object;

public static class HorseArt
{
    const string Fauna="Assets/Art/Fauna/", Icons="Assets/UI/Icons/", Snd="Assets/Art/Sounds/", From="D:/CONCLUSION/Tools/Characters/out/", Tunes="D:/CONCLUSION/Tools/Sounds/out/";
    static JObject info;
    static Dictionary<string,MeshRenderer> kit;
    static void Bring(string from,string to,string like)
    {
        File.Copy(from,to,true);
        if(!File.Exists(to+".meta")) File.WriteAllLines(to+".meta",File.ReadAllLines(like+".meta").Select(l=>l.StartsWith("guid:")?"guid: "+Guid.NewGuid().ToString("N"):l));
        AssetDatabase.ImportAsset(to);
    }
    static Material Paint(string surface)
    {
        var path=Fauna+"Materials/"+surface+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m && surface=="EyeDark") return m;
        if(!m) { m=new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m,path); }
        m.enableInstancing=true;
        ColorUtility.TryParseHtmlString("#"+(string)info["colors"][surface],out var c);
        m.SetColor("_BaseColor",c);
        m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Characters/VillagerRamp.png"));
        m.SetFloat("_Smoothness",surface switch{"Iron" or "Silver" or "Gold"=>.55f,"Leather" or "LeatherDark"=>.28f,"Horse" or "HorseLeg"=>.22f,_=>.1f});
        m.SetFloat("_Metallic",surface is "Iron" or "Silver" or "Gold"?.5f:0);
        EditorUtility.SetDirty(m);
        return m;
    }
    static Transform Part(string mesh,Transform parent,Vector3 at,string name)
    {
        var src=kit[mesh];
        var joint=new GameObject(name).transform;
        joint.SetParent(parent,false);
        joint.localPosition=at;
        var g=new GameObject(mesh);
        g.transform.SetParent(joint,false);
        g.transform.localRotation=src.transform.localRotation;
        g.transform.localScale=src.transform.lossyScale;
        g.AddComponent<MeshFilter>().sharedMesh=src.GetComponent<MeshFilter>().sharedMesh;
        g.AddComponent<MeshRenderer>().sharedMaterials=src.sharedMaterials.Select(m=>Paint(m.name.Split(' ')[0])).ToArray();
        return joint;
    }
    static Vector3 Joint(string n) { var a=(JArray)info["joints"][n]; return new Vector3(0,(float)a[2],-(float)a[1]); }

    public static void Build()
    {
        AssetDatabase.Refresh();
        info=JObject.Parse(File.ReadAllText(From+"horse.json"));
        Bring(From+"Horse.fbx",Fauna+"Horse.fbx",Fauna+"Fauna.fbx");
        Bring(From+"icons/Horse.png",Icons+"Horse.png",Icons+"Axe.png");
        var tunes=new[]{"hoof_0","hoof_1","hoof_2","neigh"};
        foreach(var t in tunes) Bring(Tunes+t+".wav",Snd+t+".wav",Snd+"musket.wav");
        AudioClip Clip(string n)=>AssetDatabase.LoadAssetAtPath<AudioClip>(Snd+n+".wav");
        kit=AssetDatabase.LoadAssetAtPath<GameObject>(Fauna+"Horse.fbx").GetComponentsInChildren<MeshRenderer>().ToDictionary(r=>r.name);

        var root=new GameObject("Horse");
        var s=root.AddComponent<AudioSource>();
        s.playOnAwake=false; s.spatialBlend=1; s.dopplerLevel=0; s.rolloffMode=AudioRolloffMode.Linear; s.minDistance=4; s.maxDistance=34;
        var m=root.AddComponent<Mount>();
        m.source=s; m.hoofs=tunes.Take(3).Select(Clip).ToArray(); m.neigh=Clip("neigh");
        m.model=new GameObject("Model").transform;
        m.model.SetParent(root.transform,false);
        var core=Joint("Horse_Body");
        m.body=Part("Horse_Body",m.model,core,"Body");
        m.head=Part("Horse_Head",m.body,Joint("Horse_Head")-core,"Head");
        m.tail=new GameObject("Tail").transform; m.tail.SetParent(m.body,false); m.tail.localPosition=Joint("Tail_0")-core;
        var gear=new List<GameObject>();
        void Wear(string mesh,Transform on) { var t=Part(mesh,on,Vector3.zero,mesh+" at"); var g=t.GetChild(0).gameObject; g.SetActive(mesh is "Tack_Cloth" or "Tack_Girth" or "Tack_Saddle0" or "Tack_Stirrup0" or "Tack_Bridle0" or "Mane_0" or "Tail_0"); gear.Add(g); }
        foreach(var n in kit.Keys.OrderBy(k=>k))
        {
            if(!(n.StartsWith("Tack_") || n.StartsWith("Mane_") || n.StartsWith("Tail_") || n.StartsWith("Face_"))) continue;
            var joint=Joint(n); Wear(n,joint==Joint("Tail_0")?m.tail:joint==Joint("Horse_Head")?m.head:m.body);
        }
        m.thighs=new Transform[4]; m.shins=new Transform[4];
        for(int i=0;i<4;i++)
        {
            string leg=i<2?"Horse_Fore":"Horse_Hind";
            var hip=Joint(leg);
            m.thighs[i]=Part(leg,m.model,hip+Vector3.right*((i<2?.125f:.13f)*(i%2==0?-1:1)),(i<2?"Fore ":"Hind ")+(i%2==0?"left":"right"));
            m.shins[i]=Part(leg+"Shin",m.thighs[i],Joint(leg+"Shin")-hip,"Shin");
            foreach(var n in new[]{"Fringe_","Sock_"}) Wear(n+(i<2?"Fore":"Hind"),m.shins[i]);
        }
        m.gear=gear.ToArray();
        Directory.CreateDirectory(Fauna+"Resources"); AssetDatabase.Refresh();
        PrefabUtility.SaveAsPrefabAsset(root,Fauna+"Resources/Horse.prefab");
        var b=new Bounds(Vector3.up,Vector3.zero); foreach(var r in root.GetComponentsInChildren<MeshRenderer>()) b.Encapsulate(r.bounds);
        Debug.Log("ART horse bounds "+b.min+" "+b.max);
        Object.DestroyImmediate(root);

        var ui=AssetDatabase.LoadAssetAtPath<UiKit>("Assets/UI/Resources/UiKit.asset");
        var list=ui.items.ToList();
        while(list.Count<=(int)Item.Horse) list.Add(null);
        list[(int)Item.Horse]=AssetDatabase.LoadAssetAtPath<Texture2D>(Icons+"Horse.png");
        ui.items=list.ToArray();
        EditorUtility.SetDirty(ui);
        AssetDatabase.SaveAssets();
        Debug.Log($"ART icons {ui.items.Length} of {(int)Item.Count}, empty {ui.items.Count(t=>!t)}, clips {m==null} {Clip("neigh")}");
    }
}
