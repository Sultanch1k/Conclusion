// Block 33: the forge, the kiln, the saw bench, better houses, clay pits, the old adit and the old oaks. CHECK COPY only.
// -executeMethod FolkArt.CraftBuild (models, prefabs, icons), then FolkArt.CraftScene (places, things in the hand, navigation of MainWorld).
// The list of buildings, the goods and the recipes are not touched here: the assets are changed as text, see Docs/MainWorld.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
using Conclusion.World;
using Object=UnityEngine.Object;

public static partial class FolkArt
{
    static readonly Item[] Fresh={Item.Clay,Item.Lime,Item.Brick,Item.Steel,Item.Nails,Item.Oak,Item.Glass,Item.Pick,Item.Saw,Item.Sickle,Item.SteelAxe,Item.SteelPick};

    // The fire of a place of work and its smoke, seen only while somebody makes something there.
    static void Fire(string prefab,Vector3 coals,Vector3 chimney,Vector3 light)=>Edit(prefab,g=>
    {
        var glow=new GameObject("Glow");
        glow.transform.SetParent(g.transform,false);
        Smoke(glow.transform,chimney);
        Flames(glow.transform,coals);
        Light(g,light,new Color(1,.55f,.22f),6,5,glow);
        g.GetComponent<Lamp>().craft=true;
    });

    // A room in the rock. The hill above it keeps its shadow while the hero is inside, so only the lanterns give light.
    static void Adit()
    {
        var root=new GameObject("Adit");
        var h=root.AddComponent<House>();
        root.AddComponent<NavMeshModifier>().ignoreFromBuild=true;
        Transform Empty(string n,Transform parent) { var t=new GameObject(n).transform; t.SetParent(parent,false); return t; }
        var shell=Empty("Shell",root.transform);
        shell.localRotation=Quaternion.Euler(0,180,0);
        Transform Side(string n) { var t=Empty(n,shell); Steps(t.gameObject,.24f,.012f,n); return t; }
        Side("Adit_Floor"); Side("Adit_Props");
        h.cover=new[]{Side("Adit_Hill").gameObject,Side("Adit_Gate").gameObject};
        var names=new[]{"Front","Back","Left","Right"};
        h.walls=names.Select(n=>Side("Adit_"+n)).ToArray();
        h.stubs=names.Select(n=>Side("Adit_"+n+"Low")).ToArray();
        if(h.walls[2].GetComponentInChildren<Renderer>().bounds.center.x>0) { (h.walls[2],h.walls[3])=(h.walls[3],h.walls[2]); (h.stubs[2],h.stubs[3])=(h.stubs[3],h.stubs[2]); }
        foreach(var s in h.stubs) s.gameObject.SetActive(false);
        h.standing=true; h.whose=House.Foreign; h.dark=true;
        h.inner=new(4.4f,3); h.thick=.9f; h.high=2.7f; h.opening=.92f; h.lintel=2.2f; h.eaves=new(4.6f,3.2f); h.eavesAt=0; h.top=3.5f; h.sunk=2.35f;
        h.lamps=new[]{new Vector3(-2.55f,2.06f,.9f),new Vector3(2.55f,2.06f,-.6f)}.Select((p,i)=>{ var t=Empty("Lantern "+(i+1),root.transform); t.localPosition=p; return t; }).ToArray();
        // The rock itself is solid. The camera looks through whatever belongs to the house the hero is in.
        var rock=Whole("Adit_Hill_far",shell);
        rock.name="Rock";
        rock.gameObject.AddComponent<MeshCollider>().sharedMesh=rock.GetComponent<MeshFilter>().sharedMesh;
        Object.DestroyImmediate(rock.GetComponent<MeshFilter>());
        Debug.Log($"ART adit hill {rock.bounds.min:F2} {rock.bounds.max:F2} left {h.walls[2].GetComponentInChildren<Renderer>().bounds.center:F2}");
        Object.DestroyImmediate(rock);
        Light(root,new Vector3(1.04f,1.74f,-5.5f),new Color(1,.74f,.40f),8,3.2f,null);
        PrefabUtility.SaveAsPrefabAsset(root,Yard+"Adit.prefab");
        Object.DestroyImmediate(root);
    }

    public static void CraftBuild()
    {
        var mi=Import(Source+"Works.fbx",Yard+"Works.fbx");
        mi.animationType=ModelImporterAnimationType.None;
        mi.importNormals=ModelImporterNormals.Import;
        mi.importTangents=ModelImporterTangents.None;
        mi.importCameras=mi.importLights=false;
        mi.isReadable=true;
        mi.SaveAndReimport();
        Homestead.Colors(Source+"works.json");
        kit=Kit(Yard+"Works.fbx");
        Debug.Log("ART kit "+string.Join(" ",kit.Keys));
        (Vector3,Vector3) B(float x,float y,float z,float w,float h,float d)=>(new Vector3(x,y,z),new Vector3(w,h,d));
        // What people build has one solid block of its own, only what stands in the scene brings colliders.
        Prop("Forge",.16f,.008f);
        Prop("Kiln",.14f,.008f);
        Prop("Trestle",.12f,.010f);
        Prop("Wall",.10f,.008f);
        Prop("StoneStore",.22f,.008f);
        Prop("Anvil",.08f,.010f,B(0,.45f,0,.8f,.9f,.6f));
        Prop("ClayPit",.14f,.008f,B(0,.35f,1.72f,4.2f,.9f,.8f),B(-2.32f,.35f,.15f,.8f,.9f,3),B(2.32f,.35f,.15f,.8f,.9f,3),B(-1.72f,.3f,-1.55f,1.2f,.8f,.7f),B(1.72f,.3f,-1.55f,1.2f,.8f,.7f));
        Room("HouseGood","Good_");
        Room("HouseStone","Stone_");
        Room("HousePalace","Stone_","Palace_",7.8f);
        Adit();
        Fire("Forge",new Vector3(-.82f,.88f,.62f),new Vector3(-.82f,4.15f,.84f),new Vector3(-.7f,1.35f,.1f));
        Fire("Kiln",new Vector3(0,.42f,-.72f),new Vector3(0,2.35f,0),new Vector3(0,.7f,-1.35f));
        CraftIcons();
        AssetDatabase.SaveAssets();
        foreach(var n in new[]{"Forge","Kiln","Trestle","Wall","StoneStore","HouseGood","HouseStone","HousePalace"})
        {
            var p=AssetDatabase.LoadAssetAtPath<GameObject>(Yard+n+".prefab");
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(p,out string guid,out long id);
            Debug.Log($"ART look {n} {{fileID: {id}, guid: {guid}, type: 3}}");
        }
        Debug.Log("ART crafts built");
    }

    static void CraftIcons()
    {
        var ui=Resources.Load<UiKit>("UiKit");
        var list=ui.items.ToList();
        foreach(var i in Fresh)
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
        foreach(var n in new[]{"b_Forge","b_Kiln","b_Trestle","b_Wall","b_House2","b_House3","b_House4","b_Storage2","a_Yes"}) BuildArt.Icon(n);
        Debug.Log($"ART icons {ui.items.Length} of {(int)Item.Count}, empty {string.Join(" ",Enumerable.Range(0,ui.items.Length).Where(i=>!ui.items[i]).Select(i=>(Item)i))}");
    }

    // The new things as they look in the hand. The sickle lies in the fist like the sabre, the rest is carried.
    static void CraftHands()
    {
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
        HeldItem Make(Item i,bool bulky,float size,Vector3 offset=default,Vector3 turn=default)
        {
            var r=found["Item_"+i];
            return new HeldItem{item=i,mesh=r.GetComponent<MeshFilter>().sharedMesh,materials=r.sharedMaterials.Select(Dye).ToArray(),bulky=bulky,size=size*r.transform.lossyScale.x,offset=offset,turn=(Quaternion.Euler(turn)*r.transform.rotation).eulerAngles};
        }
        var things=new[]
        {
            Make(Item.Clay,true,.20f,new Vector3(0,.08f,.03f)), Make(Item.Lime,true,.20f,new Vector3(0,.10f,.04f)), Make(Item.Brick,true,.22f,new Vector3(0,.08f,.03f)), Make(Item.Steel,true,.22f,new Vector3(0,.07f,.02f)),
            Make(Item.Nails,false,.13f,new Vector3(0,.07f,.02f)), Make(Item.Oak,true,.26f,new Vector3(0,.10f,.03f),new Vector3(0,180,0)), Make(Item.Glass,true,.24f,new Vector3(0,.12f,.04f),new Vector3(0,180,0)), Make(Item.Saw,true,.30f,new Vector3(0,.06f,.05f),new Vector3(0,180,0))
        };

        // The fist of the hero, measured on the axe that belongs to his model.
        static Vector3 P(float x,float z,float tilt) { float a=tilt*Mathf.Deg2Rad, c=Mathf.Cos(a), s=Mathf.Sin(a); return new Vector3(x*c+z*s,-x*s+z*c,0); }
        var pose=host.player.GetComponent<VillagerPose>();
        var axe=pose.visual.Find("Tool_Axe");
        var mesh=axe.near.sharedMesh;
        var bind=mesh.bindposes[Array.IndexOf(axe.near.bones,pose.animator.GetBoneTransform(HumanBodyBones.RightHand))];
        var v=mesh.vertices;
        Vector3[] Of(string surface)=>mesh.GetTriangles(Array.IndexOf(axe.surfaces,surface)).Distinct().Select(i=>bind.MultiplyPoint3x4(v[i])).ToArray();
        static Vector3 Mean(Vector3[] a)=>a.Aggregate(Vector3.zero,(s,p)=>s+p)/a.Length;
        Vector3[] wood=Of("Wood"), metal=Of("Metal");
        var middle=Mean(wood);
        var axis=(wood.OrderByDescending(p=>(p-middle).sqrMagnitude).First()-middle).normalized;
        if(Vector3.Dot(axis,Mean(metal)-middle)<0) axis=-axis;
        float lo=wood.Min(p=>Vector3.Dot(p-middle,axis)), hi=wood.Max(p=>Vector3.Dot(p-middle,axis));
        var fist=middle+axis*Mathf.Lerp(lo,hi,.2f/.7f);
        var edge=Vector3.ProjectOnPlane(Mean(metal)-middle,axis).normalized;
        float unit=(hi-lo)/.7f;
        const float reap=.27f, bent=-8;
        var sickle=Make(Item.Sickle,false,reap);
        Vector3 up=(P(-.29f,-.45f,bent)-P(-.40f,-1.02f,bent)).normalized, sharp=Vector3.ProjectOnPlane(P(1,0,bent),up).normalized;
        sickle.wielded=true;
        sickle.lie=Quaternion.LookRotation(edge,axis)*Quaternion.Inverse(Quaternion.LookRotation(sharp,up))*found["Item_Sickle"].transform.rotation;
        sickle.grip=fist-Quaternion.LookRotation(edge,axis)*Quaternion.Inverse(Quaternion.LookRotation(sharp,up))*P(-.35f,-.74f,bent)*reap*unit;

        bool Take(HandView view)
        {
            var fresh=view.items.Length>5?things.Append(sickle).ToArray():new[]{sickle};
            view.items=view.items.Where(i=>!fresh.Any(f=>f.item==i.item)).Concat(fresh).ToArray();
            EditorUtility.SetDirty(view);
            return true;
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
        Debug.Log($"ART hands {n}, the sickle in {fist:F3} along {axis:F2}");
    }

    static WorldSite Dig(GameObject g,SiteKind kind,int units,Vector3 stand,Item gives=Item.Count)
    {
        var s=g.AddComponent<WorldSite>();
        s.kind=kind;
        s.units=units;
        s.access=new GameObject("Approach").transform;
        s.access.SetParent(g.transform,false);
        s.access.localPosition=stand;
        if(gives!=Item.Count) { var o=new SerializedObject(s); o.FindProperty("vein").intValue=(int)gives; o.ApplyModifiedPropertiesWithoutUndo(); }
        return s;
    }

    public static void CraftScene()
    {
        foreach(var n in new[]{"Chart.png","splat0.png","splat1.png"}) File.Copy(Plan+n,World+n,true);
        File.Copy(Plan+"woods.bytes",World+"Woods.bytes",true);
        AssetDatabase.Refresh();
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        host=Object.FindAnyObjectByType<HamletServer>();
        var world=JObject.Parse(File.ReadAllText(Plan+"world.json"));
        var hamlet=GameObject.Find("Sloboda 1648").transform;
        if(hamlet.Find("Works") is {} old) Object.DestroyImmediate(old.gameObject);
        host.sites=host.sites.Where(s=>s).ToArray();
        place=new GameObject("Works").transform;
        place.SetParent(hamlet,false);
        var land=host.land;
        var added=new List<WorldSite>();
        static float F(JToken t,string k)=>(float)t[k];
        GameObject Group(string name,float x,float z,float yaw)
        {
            var g=new GameObject(name);
            g.transform.SetParent(place,false);
            g.transform.SetPositionAndRotation(Rest(x,z),Quaternion.Euler(0,yaw,0));
            return g;
        }
        void Block(Transform parent,string name,Vector3 at,Vector3 size)
        {
            var g=new GameObject(name);
            g.transform.SetParent(parent,false);
            g.transform.localPosition=at;
            g.AddComponent<BoxCollider>().size=size;
        }

        // ---------------------------------------------------------------- clay by the water and one pit near the yard
        int count=0;
        foreach(var p in world["pits"])
        {
            var g=Group("Clay pit "+(++count),F(p,"x"),F(p,"z"),F(p,"turn"));
            Put("ClayPit",F(p,"x"),F(p,"z"),F(p,"turn"),1,g.transform);
            added.Add(Dig(g,SiteKind.Clay,30,new Vector3(0,0,-.75f)));
        }

        // ---------------------------------------------------------------- the old adit under the cliff of the quarry
        float ax=F(world["adit"],"x"), az=F(world["adit"],"z");
        var adit=Put("Adit",ax,az,0).transform;
        void Vein(string name,float x,float z,float yaw,Item gives)
        {
            var g=Group(name,ax+x,az+z,yaw);
            var look=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Village+"Vein.prefab"),g.transform);
            look.transform.localScale=Vector3.one*1.22f;
            var nugget=AssetDatabase.LoadAssetAtPath<Material>(Village+"Materials/Nugget_"+(gives==Item.Ore?"B45A37":"2E2C31")+".mat");
            if(!nugget) throw new Exception("No colour for "+gives);
            foreach(var r in look.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterials=r.sharedMaterials.Select(m=>m.name.StartsWith("Nugget")?nugget:m).ToArray();
            var box=g.AddComponent<BoxCollider>();
            box.center=new Vector3(0,.6f,0); box.size=new Vector3(2,1.3f,1.5f);
            added.Add(Dig(g,SiteKind.Vein,24,new Vector3(0,0,1.62f),gives));
        }
        Vein("Deep ore 1",-1.15f,2.62f,180,Item.Ore);
        Vein("Deep coal 1",1.5f,2.62f,180,Item.Coal);
        Vein("Deep ore 2",-4.0f,1.1f,90,Item.Ore);
        Vein("Deep coal 2",-4.0f,-1.75f,90,Item.Coal);
        Vein("Deep ore 3",4.0f,-.55f,270,Item.Ore);
        var things=Group("Things in the adit",ax,az,0).transform;
        Block(things,"Truck",new Vector3(0,.5f,.45f),new Vector3(.95f,1,1.3f));
        Block(things,"Ladder",new Vector3(3.64f,1.2f,2.76f),new Vector3(.6f,2.4f,.4f));
        for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2) Block(things,"Prop",new Vector3(2.55f*x,1.2f,2.8f*z),new Vector3(.24f,2.4f,.24f));
        // Places in the open that were in its way. Their names stay, so a game saved before still finds them.
        void Move(string name,float x,float z,float yaw)
        {
            var s=host.sites.Single(q=>q.name==name);
            s.transform.SetPositionAndRotation(Rest(x,z),Quaternion.Euler(0,yaw,0));
            Debug.Log($"ART moved {name} to {s.transform.position:F1}, people stand at {s.access.position:F1}");
        }
        Move("Coal far 1",136.4f,123.2f,205);
        Move("Coal far 2",159.6f,120.4f,225);
        Move("Coal far 3",139.6f,117.4f,170);
        land.places=land.places.Where(p=>p.name!="Стара штольня").Append(new Lands.Place{name="Стара штольня",at=new Vector2(ax,az+.6f),radius=18,chart=false}).ToArray();
        EditorUtility.SetDirty(land);

        // ---------------------------------------------------------------- the smithy of the old yard works again
        var smithy=hamlet.Cast<Transform>().Single(t=>t.name=="Smithy");
        var forge=Group("Smithy anvil",7.75f,5.35f,0);
        Put("Anvil",7.75f,5.35f,0,1,forge.transform);
        added.Add(Dig(forge,SiteKind.Forge,0,new Vector3(0,0,-1.05f)));
        var top=smithy.GetComponentsInChildren<MeshFilter>().Where(m=>!m.name.EndsWith("_far") && m.sharedMesh.isReadable).SelectMany(m=>m.sharedMesh.vertices.Select(m.transform.TransformPoint)).ToArray();
        float high=top.Length>0?top.Max(p=>p.y):0;
        var mouth=top.Where(p=>p.y>high-.12f).Aggregate(Vector3.zero,(a,b)=>a+b)/Mathf.Max(1,top.Count(p=>p.y>high-.12f));
        Debug.Log($"ART smithy {smithy.position:F2} chimney {mouth:F2} of {top.Length} points");
        var fire=Group("Smithy fire",smithy.position.x,smithy.position.z,0);
        var glow=new GameObject("Glow").transform;
        glow.SetParent(fire.transform,false);
        Smoke(glow,fire.transform.InverseTransformPoint(mouth)+Vector3.up*.1f);
        Light(fire,new Vector3(7.75f-smithy.position.x,1.3f,5.9f-smithy.position.z),new Color(1,.6f,.28f),4.5f,2.4f,glow.gameObject);
        fire.GetComponent<Lamp>().craft=true;
        fire.GetComponent<Lamp>().site=added[^1];

        host.sites=host.sites.Concat(added).ToArray();
        foreach(var twice in host.sites.GroupBy(s=>s.name).Where(q=>q.Count()>1)) Debug.Log("ART ERROR two places are called "+twice.Key);

        // ---------------------------------------------------------------- one oak of six is old
        var forest=Object.FindAnyObjectByType<Forest>();
        var oak=forest.kinds.First(k=>k.name=="Tree_Oak");
        const float big=1.45f;
        Shape Aged(Shape s)=>new(){mesh=s.mesh,lie=Matrix4x4.Scale(Vector3.one*big)*s.lie,materials=s.materials.Select(m=>
        {
            var c=m.GetColor("_BaseColor");
            if(c.g<=c.r) return m;
            string to=World+"Old_"+m.name+".mat";
            var leaf=AssetDatabase.LoadAssetAtPath<Material>(to);
            if(!leaf) { leaf=new Material(m); AssetDatabase.CreateAsset(leaf,to); }
            leaf.CopyPropertiesFromMaterial(m);
            leaf.SetColor("_BaseColor",new Color(c.r*.92f,c.g*.80f,c.b*.72f,1));
            EditorUtility.SetDirty(leaf);
            return leaf;
        }).ToArray()};
        oak.rich="Oak_Old"; oak.every=6;
        forest.kinds=forest.kinds.Where(k=>k.name!="Oak_Old").Append(new Forest.Kind{name="Oak_Old",near=Aged(oak.near),far=Aged(oak.far),simple=oak.simple*1.3f,gone=oak.gone,trunk=oak.trunk*big,tall=oak.tall*big,crown=oak.crown*big,gives=SiteKind.Oak,units=6,hours=160,spent="Stump"}).ToArray();
        // Where its leaves are: people stand and work under them, only what hangs before the eyes gives way.
        var aged=forest.kinds[^1];
        var tops=Enumerable.Range(0,aged.near.mesh.subMeshCount).Where(i=>aged.near.materials[i].name.StartsWith("Old_")).SelectMany(i=>aged.near.mesh.GetTriangles(i)).Distinct().Select(i=>aged.near.lie.MultiplyPoint3x4(aged.near.mesh.vertices[i])).ToArray();
        aged.leaves=new Vector2(tops.Min(p=>p.y),tops.Max(p=>p.y));
        aged.crown=tops.Max(p=>new Vector2(p.x,p.z).magnitude);
        Debug.Log($"ART old oak leaves {aged.leaves:F2} half width {aged.crown:F2}, of the common one {oak.crown:F2}");
        EditorUtility.SetDirty(forest);
        Debug.Log("ART old oak "+string.Join(" ",forest.kinds[^1].near.materials.Select(m=>m.name)));

        CraftHands();
        EditorUtility.SetDirty(host);

        // ---------------------------------------------------------------- who stands in the way
        Physics.SyncTransforms();
        foreach(var s in added)
        {
            var hits=Physics.OverlapSphere(s.access.position+Vector3.up*.9f,.32f).Where(c=>c is not TerrainCollider && !c.transform.IsChildOf(adit)).Select(c=>c.name+" of "+(c.transform.parent?c.transform.parent.name:"")).Distinct().ToArray();
            if(hits.Length>0) Debug.Log($"ART in the way of {s.name}: {string.Join(", ",hits)}");
        }
        foreach(var c in Physics.OverlapBox(new Vector3(7.75f,1,5.35f),new Vector3(1.4f,.9f,1.4f))) Debug.Log("ART beside the anvil "+c.name+" "+c.bounds.min.ToString("F2")+" "+c.bounds.max.ToString("F2"));

        // The hill is not there for the paths while its walls are made at the start of a game, so solid rock is lent for the count.
        var rock=Group("Rock for the bake",ax,az,0).transform;
        Block(rock,"West",new Vector3(-6.05f,2,.3f),new Vector3(2.9f,5,8.8f));
        Block(rock,"East",new Vector3(6.05f,2,.3f),new Vector3(2.9f,5,8.8f));
        Block(rock,"Back",new Vector3(0,2,4.5f),new Vector3(12,5,2.8f));
        for(int s=-1;s<=1;s+=2) { Block(rock,"Front",new Vector3(3.55f*s,2,-4.05f),new Vector3(4.9f,5,1.9f)); Block(rock,"Boulders",new Vector3(2.5f*s,.5f,-5.25f),new Vector3(1.9f,1.4f,1.1f)); }
        var fair=Object.FindAnyObjectByType<Fairground>(FindObjectsInactive.Include);
        foreach(var g in fair.things) g.SetActive(false);
        BuildWorld.Bake(hamlet,forest);
        foreach(var g in fair.things) g.SetActive(true);
        Object.DestroyImmediate(rock.gameObject);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"ART crafts: {added.Count} new places, all {host.sites.Length}, old oaks of {forest.Count}");
        place=hamlet.Find("Mostyshche");
        Reach();
        BuildWorld.Check();
    }
}
