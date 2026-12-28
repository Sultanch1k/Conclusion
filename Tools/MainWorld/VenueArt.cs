// Block 34: shops, taverns and schools of the players in three steps each, hives, the brewery and what they give. CHECK COPY only.
// -executeMethod FolkArt.VenueBuild (models, prefabs, icons), then FolkArt.VenueHands (the new things in every hand).
// The list of buildings and the goods of the market are changed as text, see Docs/MainWorld.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Conclusion.World;
using Object=UnityEngine.Object;

public static partial class FolkArt
{
    static readonly Item[] Sweet={Item.Comb,Item.Mead,Item.Beer,Item.Candle};
    // Everything above the head of the hero: roofs, upper floors, bells. It steps out of sight when he walks in.
    static bool Above(string m)=>m.EndsWith("U") || m is "Thatch" or "Shake" or "Tile" or "Shingle" or "CanvasA" or "CanvasR" or "GreenRoof";

    static Standing Post(Transform on,string name,Doing act,float x,float z,float yaw,Transform rest=null)
    {
        var g=new GameObject(name);
        g.transform.SetParent(on,false);
        g.transform.SetLocalPositionAndRotation(new Vector3(x,0,z),Quaternion.Euler(0,yaw,0));
        var s=g.AddComponent<Standing>();
        s.act=act;
        s.rest=rest;
        return s;
    }
    static Transform Rests(Transform on,string name,float x,float z,float yaw)
    {
        var t=new GameObject(name).transform;
        t.SetParent(on,false);
        t.SetLocalPositionAndRotation(new Vector3(x,0,z),Quaternion.Euler(0,yaw,0));
        return t;
    }
    static Premises.Block K(float x,float z,float w,float h,float d)=>new(){at=new Vector3(x,h*.5f,z),size=new Vector3(w,h,d)};

    // keeper, desk: x and z. guests: for a shop where they stand, for a tavern the tables.
    static void Premise(string name,Vector2 keeper,Vector2 desk,Premises.Block[] blocks,Action<Premises> more)=>Edit(name,g=>
    {
        var p=g.AddComponent<Premises>();
        p.keeper=Post(g.transform,"Keeper",Doing.Stand,keeper.x,keeper.y,180);
        p.desk=Rests(g.transform,"Desk",desk.x,desk.y,0);
        p.blocks=blocks;
        more(p);
    });
    static void Buyers(Premises p,float z,params float[] xs)=>p.guests=xs.Select((x,i)=>Post(p.transform,"Guest "+(i+1),Doing.Stand,x,z,0)).ToArray();
    // One group of goods for each shelf in use, from the eyes down.
    static void Wares(Premises p,float z,float[] heights,params float[] xs)
    {
        var list=new List<GameObject>();
        int n=0;
        foreach(float y in heights) foreach(float x in xs)
        {
            var g=new GameObject("Ware "+(++n));
            g.transform.SetParent(p.transform,false);
            g.transform.SetLocalPositionAndRotation(new Vector3(x,y,z),Quaternion.Euler(0,180,0));
            var r=Whole("Ware"+((n*5+(int)(y*2))%6+1),g.transform);
            var lod=g.AddComponent<LODGroup>();
            lod.SetLODs(new[]{new LOD(.012f,new Renderer[]{r})});
            lod.RecalculateBounds();
            g.SetActive(false);
            list.Add(g);
        }
        p.wares=list.ToArray();
    }
    // Four places at a table that lies along x.
    static void Along(Premises p,params Vector2[] tables)
    {
        var list=new List<Standing>();
        foreach(var (sx,side) in new[]{(-.52f,1),(.52f,-1),(.52f,1),(-.52f,-1)})
            foreach(var t in tables)
            {
                float yaw=side>0?180:0;
                string n="Guest "+(list.Count+1);
                list.Add(Post(p.transform,n,Doing.Dine,t.x+sx,t.y+1.36f*side,yaw,Rests(p.transform,n+" seat",t.x+sx,t.y+.72f*side,yaw)));
            }
        p.guests=list.ToArray();
    }
    // The same at a table that lies along z, for the inn.
    static void Across(Premises p,params Vector2[] tables)
    {
        var list=new List<Standing>();
        foreach(var (sz,side,step) in new[]{(.48f,1,.70f),(-.48f,-1,-.65f),(-.48f,1,-.90f),(.48f,-1,.42f)})
            foreach(var t in tables)
            {
                float yaw=side>0?270:90;
                string n="Guest "+(list.Count+1);
                list.Add(Post(p.transform,n,Doing.Dine,t.x+1.24f*side,t.y+step,yaw,Rests(p.transform,n+" seat",t.x+.68f*side,t.y+sz,yaw)));
            }
        p.guests=list.ToArray();
    }

    static CharacterOutfit[] Children()
    {
        CharacterOutfit One(string name,string from,string hair,float scale,string shirt,string coat,string belt)
        {
            var old=AssetDatabase.LoadAssetAtPath<CharacterOutfit>(Dir+"Outfits/"+from+".asset");
            string to=Dir+"Outfits/"+name+".asset";
            var o=AssetDatabase.LoadAssetAtPath<CharacterOutfit>(to);
            if(!o) { o=ScriptableObject.CreateInstance<CharacterOutfit>(); AssetDatabase.CreateAsset(o,to); }
            o.parts=old.parts.Where(q=>q!="Bracers" && q!="Pouch").Select(q=>q.StartsWith("Hair_") && hair.StartsWith("Hair_")?hair:q=="Wreath" && !hair.StartsWith("Hair_")?hair:q).ToArray();
            o.scale=scale;
            o.dyes=old.dyes.Select(d=>new Dye{surface=d.surface,material=d.surface=="Hair"?VillageArt.Paint("Hair",shirt):d.surface=="ClothA"?VillageArt.Paint("ClothA",coat):d.surface=="Accent"?VillageArt.Paint("Accent",belt):d.material}).ToArray();
            EditorUtility.SetDirty(o);
            return o;
        }
        return new[]
        {
            One("Pupil_1","Folk_GunnerBoy","Hair_Bowl",.75f,"7A4526","4F7350","B23A34"), One("Pupil_2","Folk_FurrierSon","Hair_Short",.78f,"B98448","34495A","C08A3C"),
            One("Pupil_3","Folk_HealerGirl","Ribbon",.74f,"4A3528","7E3340","D9B25F"), One("Pupil_4","Folk_GunnerBoy","Hair_Swept",.80f,"4A3528","7C5A3A","2F6470"),
            One("Pupil_5","Folk_HealerGirl","Wreath",.72f,"C99A4E","5F8F6A","B4553A"), One("Pupil_6","Folk_FurrierSon","Hair_Bowl",.72f,"6A3B22","6F4560","B9A06A")
        };
    }
    // A figure that only sits and learns. It has no name, no needs and no way of its own.
    static void Pupil()
    {
        var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Neighbour.prefab"));
        PrefabUtility.UnpackPrefabInstance(g,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        g.name="Pupil";
        for(int pass=0;pass<4;pass++)
            foreach(var c in g.GetComponents<Component>()) if(c && c is not Transform && c is not VillagerPose) try { Object.DestroyImmediate(c); } catch(Exception) { }
        var pose=g.GetComponent<VillagerPose>();
        pose.animator.cullingMode=AnimatorCullingMode.CullCompletely;
        pose.visual.Apply(Children()[0]);
        Debug.Log("ART pupil keeps "+string.Join(" ",g.GetComponents<Component>().Select(c=>c.GetType().Name)));
        PrefabUtility.SaveAsPrefabAsset(g,Dir+"Pupil.prefab");
        Object.DestroyImmediate(g);
    }
    static void Class(Premises p,params Vector2[] seats)
    {
        var looks=Children();
        var one=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Pupil.prefab");
        p.pupils=seats.Select((s,i)=>
        {
            var g=(GameObject)PrefabUtility.InstantiatePrefab(one,p.transform);
            g.name="Pupil "+(i+1);
            g.transform.SetLocalPositionAndRotation(new Vector3(s.x,0,s.y),Quaternion.identity);
            var pose=g.GetComponent<VillagerPose>();
            pose.post=Post(g.transform,"Place",i%3==1?Doing.Read:Doing.Sit,0,0,0,Rests(g.transform,"Seat",0,0,0));
            pose.visual.Apply(looks[(i*5+i/6)%looks.Length]);
            foreach(var c in g.GetComponentsInChildren<Component>(true)) { EditorUtility.SetDirty(c); PrefabUtility.RecordPrefabInstancePropertyModifications(c); PrefabUtility.RecordPrefabInstancePropertyModifications(c.gameObject); }
            g.SetActive(false);
            return g;
        }).ToArray();
    }
    // The hearth of a tavern burns in the evening like every lamp.
    static void Hearth(string prefab,Vector3 coals,Vector3 chimney)=>Edit(prefab,g=>
    {
        var glow=new GameObject("Glow");
        glow.transform.SetParent(g.transform,false);
        Smoke(glow.transform,chimney);
        Flames(glow.transform,coals);
        Light(g,new Vector3(0,2.1f,-.3f),new Color(1,.70f,.38f),8,3.6f,glow);
    });
    static void Lantern(string prefab,Vector3 at,float range,float strength)=>Edit(prefab,g=>Light(g,at,new Color(1,.76f,.46f),range,strength,null));

    public static void VenueBuild()
    {
        var mi=Import(Source+"Venues.fbx",Yard+"Venues.fbx");
        mi.animationType=ModelImporterAnimationType.None;
        mi.importNormals=ModelImporterNormals.Import;
        mi.importTangents=ModelImporterTangents.None;
        mi.importCameras=mi.importLights=false;
        mi.isReadable=true;
        mi.SaveAndReimport();
        Homestead.Colors(Source+"venues.json");
        kit=Kit(Yard+"Venues.fbx");
        Debug.Log("ART kit "+string.Join(" ",kit.Keys));
        var all=new[]{"Shop1","Shop2","Shop3","Tavern1","Tavern2","Tavern3","School1","School2","School3"};
        foreach(var n in all) Prop(n,.20f,.008f);
        Prop("Hive",.12f,.010f);
        Prop("Brew",.12f,.010f);
        Pupil();

        // Trade: the counter, the shelves behind it, posts and what stands beside.
        Premise("Shop1",new(0,.40f),new(-.1f,-1.30f),new[]{K(-.37f,-.35f,2.6f,.96f,.7f),K(0,1.06f,3.6f,2,.45f),K(-1.85f,-1.38f,.16f,2.3f,.16f),K(1.85f,-1.38f,.16f,2.3f,.16f),K(1.55f,-1.02f,.58f,.72f,.5f),K(-1.74f,-1.0f,.46f,.6f,.5f)},
            p=>{ Buyers(p,-1.25f,.55f,-.85f,-.15f); Wares(p,1.03f,new[]{.98f,1.50f},-.8f,.8f); });
        Premise("Shop2",new(-.6f,.88f),new(-.3f,-1.0f),new[]{K(-.67f,-.07f,3.5f,.96f,.7f),K(0,1.89f,5.2f,2.7f,.58f),K(-2.5f,.97f,.2f,2.7f,2.45f),K(2.5f,.97f,.2f,2.7f,2.45f),K(-2.5f,-1.75f,.2f,2.4f,.2f),K(-.95f,-1.75f,.2f,2.4f,.2f),K(.95f,-1.75f,.2f,2.4f,.2f),K(2.5f,-1.75f,.2f,2.4f,.2f),K(2.12f,-1.18f,.6f,.8f,.6f),K(-2.05f,-.92f,.6f,.7f,.9f)},
            p=>{ Buyers(p,-.98f,.65f,-1.25f,-.35f); Wares(p,1.78f,new[]{1.02f,1.54f},-1.9f,-.6f,.6f,1.9f); });
        Premise("Shop3",new(-.6f,1.0f),new(-.4f,-1.1f),new[]{K(-.65f,-.1f,4.4f,.96f,.7f),K(0,2.29f,6.44f,3,.62f),K(-3.11f,1.12f,.22f,3,2.95f),K(3.11f,1.12f,.22f,3,2.95f),K(-3,-2.05f,.5f,3,.46f),K(-1,-2.05f,.5f,3,.46f),K(1,-2.05f,.5f,3,.46f),K(3,-2.05f,.5f,3,.46f),K(2.62f,-.96f,.55f,.86f,1.2f),K(-2.6f,-1.08f,.6f,.7f,1.1f)},
            p=>{ Buyers(p,-1.05f,.7f,-1.5f,-.4f,1.5f); Wares(p,2.17f,new[]{1.04f,1.58f,2.12f},-2.2f,-.75f,.75f,2.2f); });

        // Taverns: the bar and the tables. People walk between them.
        Premise("Tavern1",new(-.4f,1.45f),new(-.4f,-.15f),new[]{K(-.47f,.63f,2.85f,.96f,.72f),K(-1.08f,2.38f,1.65f,1.1f,1),K(1.17f,2.7f,1.7f,2,.5f),K(0,2.9f,4.3f,2,.12f),K(-2.15f,.3f,.18f,2.4f,.18f),K(2.15f,.3f,.18f,2.4f,.18f),K(-2.15f,2.85f,.18f,2.4f,.18f),K(2.15f,2.85f,.18f,2.4f,.18f),K(2.75f,.3f,.14f,3.4f,.14f),K(-1.95f,-1.6f,2.3f,.8f,1.7f),K(1.95f,-1.6f,2.3f,.8f,1.7f)},
            p=>Along(p,new(-1.95f,-1.6f),new(1.95f,-1.6f)));
        Premise("Tavern2",new(-.5f,2.05f),new(-.2f,.30f),new[]{K(-.55f,1.23f,3.75f,.96f,.72f),K(-3.08f,2.52f,1.65f,1.1f,1),K(-.1f,2.77f,3.4f,2.2f,.42f),K(0,3.05f,8.4f,2.7f,.22f),K(-4.1f,1.97f,.2f,2.7f,2.35f),K(4.1f,1.97f,.2f,2.7f,2.35f),K(-4,-2.75f,.22f,2.5f,.22f),K(-1.35f,-2.75f,.22f,2.5f,.22f),K(1.35f,-2.75f,.22f,2.5f,.22f),K(4,-2.75f,.22f,2.5f,.22f),K(-4.05f,-.95f,.2f,2.6f,.2f),K(4.05f,-.95f,.2f,2.6f,.2f),K(2.9f,2.43f,1.75f,2,1),K(-2.25f,-1.05f,2.3f,.8f,1.7f),K(2.25f,-1.05f,2.3f,.8f,1.7f)},
            p=>Along(p,new(-2.25f,-1.05f),new(2.25f,-1.05f)));
        Premise("Tavern3",new(-.8f,2.24f),new(-1.45f,.60f),new[]{K(-.87f,1.39f,4.8f,.96f,.72f),K(-3.01f,2.72f,2.4f,1.1f,1),K(.22f,2.95f,3.1f,2.4f,.42f),K(0,3.26f,9.3f,3,.24f),K(-4.53f,2.16f,.24f,3,2.4f),K(4.53f,2.16f,.24f,3,2.4f),K(-4.4f,-2.95f,.5f,3,.46f),K(-1.5f,-2.95f,.5f,3,.46f),K(1.5f,-2.95f,.5f,3,.46f),K(4.4f,-2.95f,.5f,3,.46f),K(-4.44f,-.95f,.36f,3,.28f),K(4.44f,-.95f,.36f,3,.28f),K(3.1f,2.62f,1.75f,3,1.05f),K(-2.95f,-.8f,1.5f,.8f,1.85f),K(0,-.8f,1.5f,.8f,1.85f),K(2.95f,-.8f,1.5f,.8f,1.85f)},
            p=>Across(p,new(-2.95f,-.8f),new(0,-.8f),new(2.95f,-.8f)));

        // Schools: the benches look at the board, the teacher at the benches.
        Premise("School1",new(-.10f,.42f),new(.75f,-.30f),new[]{K(0,2.05f,6.3f,2.6f,2.2f),K(-3.1f,-2.85f,.2f,2.4f,.2f),K(-1.05f,-2.85f,.2f,2.4f,.2f),K(1.05f,-2.85f,.2f,2.4f,.2f),K(3.1f,-2.85f,.2f,2.4f,.2f),K(-3.1f,-.95f,.16f,2.4f,.16f),K(3.1f,-.95f,.16f,2.4f,.16f),K(-.78f,.28f,.42f,1.1f,.34f),K(0,-1.05f,3.1f,.4f,.3f),K(0,-2.05f,3.1f,.4f,.3f)},
            p=>Class(p,new Vector2(-1.05f,-1.05f),new(0,-1.05f),new(1.05f,-1.05f),new(-.55f,-2.05f),new(.6f,-2.05f)));
        Vector2[] Rows(float x,float half,params float[] zs)=>zs.SelectMany(z=>new[]{new Vector2(-x-half,z),new Vector2(x+half,z),new Vector2(-x+half,z),new Vector2(x-half,z)}).ToArray();
        Premise("School2",new(-.40f,.50f),new(.70f,.25f),new[]{K(0,2.2f,7.6f,3,2.5f),K(-3.6f,-3.55f,.2f,2.4f,.2f),K(-1.3f,-3.55f,.2f,2.4f,.2f),K(1.3f,-3.55f,.2f,2.4f,.2f),K(3.6f,-3.55f,.2f,2.4f,.2f),K(-3.62f,-1.25f,.18f,2.6f,.18f),K(3.62f,-1.25f,.18f,2.6f,.18f),K(-1.05f,.32f,.42f,1.1f,.34f)}
            .Concat(new[]{-.85f,-1.85f,-2.85f}.SelectMany(z=>new[]{K(-1.42f,z+.235f,2.05f,.7f,.78f),K(1.42f,z+.235f,2.05f,.7f,.78f)})).ToArray(),p=>Class(p,Rows(1.42f,.50f,-.85f,-1.85f,-2.85f).Take(10).ToArray()));
        Premise("School3",new(-.60f,.90f),new(.70f,.75f),new[]{K(0,2.75f,9.3f,4,2.85f)}.Concat(new[]{-4.4f,-2.64f,-.88f,.88f,2.64f,4.4f}.Select(x=>K(x,-3.75f,.42f,3,.42f))).Concat(new[]{-1.95f,-.3f}.SelectMany(z=>new[]{K(-4.42f,z,.36f,3,.26f),K(4.42f,z,.36f,3,.26f)})).Append(K(-1.40f,.64f,.42f,1.1f,.34f))
            .Concat(new[]{-.45f,-1.38f,-2.31f,-3.18f}.SelectMany(z=>new[]{K(-1.6f,z+.22f,2.4f,.7f,.76f),K(1.6f,z+.22f,2.4f,.7f,.76f)})).ToArray(),p=>Class(p,Rows(1.60f,.60f,-.45f,-1.38f,-2.31f,-3.18f)));

        Hearth("Tavern2",new Vector3(2.9f,1.12f,2.36f),new Vector3(2.9f,6.1f,2.5f));
        Hearth("Tavern3",new Vector3(3.1f,1.12f,2.52f),new Vector3(3.1f,9.2f,1.9f));
        Lantern("Tavern1",new Vector3(0,2.0f,.1f),7,3);
        foreach(var n in new[]{"Shop1","Shop2","Shop3"}) Lantern(n,new Vector3(0,1.95f,-.2f),6,2.6f);
        Fire("Brew",new Vector3(-.85f,.16f,-.2f),new Vector3(-.85f,1.15f,.18f),new Vector3(-.7f,.6f,-.9f));

        var ui=Resources.Load<UiKit>("UiKit");
        var list=ui.items.ToList();
        foreach(var i in Sweet)
        {
            string to=Icons+i+".png";
            File.Copy(Source+"icons/"+i+".png",to,true);
            if(!File.Exists(to+".meta")) File.WriteAllLines(to+".meta",File.ReadAllLines(Icons+"Axe.png.meta").Select(l=>l.StartsWith("guid:")?"guid: "+Guid.NewGuid().ToString("N"):l));
            AssetDatabase.ImportAsset(to);
            while(list.Count<=(int)i) list.Add(null);
            list[(int)i]=AssetDatabase.LoadAssetAtPath<Texture2D>(to);
        }
        ui.items=list.ToArray();
        EditorUtility.SetDirty(ui);
        foreach(var n in new[]{"b_Shop","b_Shop2","b_Shop3","b_Tavern","b_Tavern2","b_Tavern3","b_School","b_School2","b_School3","b_Hive","b_Brew"}) BuildArt.Icon(n);
        AssetDatabase.SaveAssets();
        foreach(var n in all.Append("Hive").Append("Brew"))
        {
            var p=AssetDatabase.LoadAssetAtPath<GameObject>(Yard+n+".prefab");
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(p,out string guid,out long id);
            Debug.Log($"ART look {n} {{fileID: {id}, guid: {guid}, type: 3}}");
        }
        Debug.Log("ART venues built");
    }

    // Honey, mead, beer and candles as they look in the hand of the hero and of everybody else.
    public static void VenueHands()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        const string path="Assets/Art/Items/HandItems.fbx";
        File.Copy(Source+"HandItems.fbx",path,true);
        AssetDatabase.ImportAsset(path);
        var colors=JObject.Parse(File.ReadAllText(Source+"items.json"));
        Material Dye(Material m)
        {
            var n=m.name.Split(' ')[0].Substring(2);
            return VillageArt.Paint(n is "steel" or "iron" or "lead" or "blued" or "pale2"?"Metal":n=="brass"?"Brass":n is "leather" or "dark"?"Leather":n,(string)colors[n]);
        }
        var found=AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<MeshRenderer>(true).ToDictionary(r=>r.name);
        HeldItem Make(Item i,bool bulky,float size,Vector3 offset)
        {
            var r=found["Item_"+i];
            return new HeldItem{item=i,mesh=r.GetComponent<MeshFilter>().sharedMesh,materials=r.sharedMaterials.Select(Dye).ToArray(),bulky=bulky,size=size*r.transform.lossyScale.x,offset=offset,turn=r.transform.rotation.eulerAngles};
        }
        var things=new[]{Make(Item.Comb,true,.19f,new Vector3(0,.10f,.04f)),Make(Item.Mead,true,.20f,new Vector3(0,.12f,.04f)),Make(Item.Beer,false,.12f,new Vector3(0,.07f,.03f)),Make(Item.Candle,false,.13f,new Vector3(0,.09f,.02f))};
        void Take(HandView view)
        {
            if(view.items.Length<=5) return;
            view.items=view.items.Where(i=>!things.Any(f=>f.item==i.item)).Concat(things).ToArray();
            EditorUtility.SetDirty(view);
        }
        int n=0;
        foreach(var view in Object.FindObjectsByType<HandView>(FindObjectsInactive.Include,FindObjectsSortMode.None)) { Take(view); PrefabUtility.RecordPrefabInstancePropertyModifications(view); n++; }
        foreach(var id in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets"}))
        {
            var to=AssetDatabase.GUIDToAssetPath(id);
            if(!AssetDatabase.LoadAssetAtPath<GameObject>(to).GetComponentInChildren<HandView>(true)) continue;
            var g=PrefabUtility.LoadPrefabContents(to);
            foreach(var view in g.GetComponentsInChildren<HandView>(true)) Take(view);
            PrefabUtility.SaveAsPrefabAsset(g,to);
            PrefabUtility.UnloadPrefabContents(g);
            Debug.Log("ART hands of "+to);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"ART hands {n}");
    }
}
