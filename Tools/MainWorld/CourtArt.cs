// Block 40: the court of the king behind the last post, the king, his retinue and more soldiers, the war music. CHECK COPY only.
// -executeMethod FolkArt.CourtScene. It runs after every other scene step and may be run again: it takes away only what it has made itself.
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Conclusion.World;
using Conclusion.Capital;
using Object=UnityEngine.Object;

public static partial class FolkArt
{
    const string CourtDir="Assets/Art/Village/Court/", WarSounds="Assets/Art/Sounds/Resources/War/";

    // The rod, the fish and the float: hands, pictures, sounds.
    static void RodHands()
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
        HeldItem Make(Item i,float size,Vector3 offset)
        {
            var r=found["Item_"+i];
            return new HeldItem{item=i,mesh=r.GetComponent<MeshFilter>().sharedMesh,materials=r.sharedMaterials.Select(Dye).ToArray(),size=size*r.transform.lossyScale.x,offset=offset,turn=r.transform.rotation.eulerAngles};
        }
        var things=new[]{Make(Item.Rod,.5f,new Vector3(0,.1f,.1f)),Make(Item.Fish,.2f,new Vector3(0,-.02f,.05f))};
        var rod=found["Item_Rod"]; var mesh=rod.GetComponent<MeshFilter>().sharedMesh; var v=mesh.vertices;
        Vector3[] Of(string n)=>mesh.GetTriangles(Array.FindIndex(rod.sharedMaterials,m=>m.name.Split(' ')[0].Substring(2)==n)).Distinct().Select(i=>v[i]).ToArray();
        var dark=Of("dark"); var thick=dark.Aggregate(Vector3.zero,(s,q)=>s+q)/dark.Length;
        var tip=Of("reed").OrderByDescending(q=>(q-thick).sqrMagnitude).First(); var butt=dark.OrderByDescending(q=>(q-tip).sqrMagnitude).First();
        var bob=found["Item_Float"];
        void Take(HandView view)
        {
            if(view.items.Length<=5) return;
            view.items=view.items.Where(i=>!things.Any(f=>f.item==i.item)).Concat(things).ToArray();
            view.rodButt=butt; view.rodTip=tip; view.bob=bob.GetComponent<MeshFilter>().sharedMesh; view.bobMaterials=bob.sharedMaterials.Select(Dye).ToArray();
            EditorUtility.SetDirty(view);
        }
        foreach(var view in Object.FindObjectsByType<HandView>(FindObjectsInactive.Include,FindObjectsSortMode.None)) { Take(view); PrefabUtility.RecordPrefabInstancePropertyModifications(view); }
        foreach(var id in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets"}))
        {
            var to=AssetDatabase.GUIDToAssetPath(id);
            if(!AssetDatabase.LoadAssetAtPath<GameObject>(to).GetComponentInChildren<HandView>(true)) continue;
            var g=PrefabUtility.LoadPrefabContents(to);
            foreach(var view in g.GetComponentsInChildren<HandView>(true)) Take(view);
            PrefabUtility.SaveAsPrefabAsset(g,to);
            PrefabUtility.UnloadPrefabContents(g);
        }
        var ui=AssetDatabase.LoadAssetAtPath<UiKit>("Assets/UI/Resources/UiKit.asset");
        var list=ui.items.ToList();
        while(list.Count<(int)Item.Count) list.Add(null);
        foreach(var i in new[]{Item.Rod,Item.Fish})
        {
            string to=Icons+i+".png";
            File.Copy(Source+"icons/"+i+".png",to,true);
            if(!File.Exists(to+".meta")) File.WriteAllLines(to+".meta",File.ReadAllLines(Icons+"Axe.png.meta").Select(l=>l.StartsWith("guid:")?"guid: "+Guid.NewGuid().ToString("N"):l));
            AssetDatabase.ImportAsset(to);
            list[(int)i]=AssetDatabase.LoadAssetAtPath<Texture2D>(to);
        }
        ui.items=list.ToArray();
        EditorUtility.SetDirty(ui);
        for(int i=0;i<3;i++) File.Copy($"D:/CONCLUSION/Tools/Sounds/out/splash_{i}.wav",Snd+$"splash_{i}.wav",true);
        AssetDatabase.Refresh();
        var kit=host.player.GetComponent<VillagerSound>().kit;
        kit.splash=Enumerable.Range(0,3).Select(i=>AssetDatabase.LoadAssetAtPath<AudioClip>(Snd+$"splash_{i}.wav")).ToArray();
        EditorUtility.SetDirty(kit);
        Debug.Log($"ART rod butt {butt} tip {tip} icons empty {ui.items.Count(t=>!t)} splash {kit.splash.Count(c=>c)}");
    }
    static void CourtMusic()
    {
        Directory.CreateDirectory(WarSounds);
        foreach(var f in Directory.GetFiles("D:/CONCLUSION/Tools/Sounds/out/","war_*.wav")) File.Copy(f,WarSounds+Path.GetFileName(f),true);
        AssetDatabase.Refresh();
        foreach(var f in Directory.GetFiles(WarSounds,"*.wav"))
        {
            var a=(AudioImporter)AssetImporter.GetAtPath(f);
            bool loop=f.Contains("drums") || f.Contains("storm") || f.Contains("duel");
            a.forceToMono=true;
            a.defaultSampleSettings=new AudioImporterSampleSettings{loadType=loop?AudioClipLoadType.CompressedInMemory:AudioClipLoadType.DecompressOnLoad,compressionFormat=AudioCompressionFormat.Vorbis,quality=.6f,sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate,preloadAudioData=true};
            a.SaveAndReimport();
        }
    }
    static CharacterOutfit KingWear()
    {
        const string path=Dir+"Outfits/Folk_King.asset";
        var o=AssetDatabase.LoadAssetAtPath<CharacterOutfit>(path);
        if(!o) { AssetDatabase.CopyAsset(Dir+"Outfits/Folk_Hetman.asset",path); o=AssetDatabase.LoadAssetAtPath<CharacterOutfit>(path); }
        o.parts=o.parts.Where(p=>!p.StartsWith("Hat_")).ToArray();
        o.scale=1.1f;
        Material Cloth(string name,string hex,Material like)
        {
            string at=CourtDir+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(at);
            if(!m) { m=new Material(like); AssetDatabase.CreateAsset(m,at); }
            ColorUtility.TryParseHtmlString("#"+hex,out var c); m.SetColor("_BaseColor",c); EditorUtility.SetDirty(m);
            return m;
        }
        for(int i=0;i<o.dyes.Length;i++)
        {
            string hex=o.dyes[i].surface switch{"ClothA"=>"9E1B32","ClothB"=>"5A1226","Trim"=>"E4AC46","Accent"=>"E4AC46","Hair"=>"6B4A34",_=>null};
            if(hex!=null) o.dyes[i].material=Cloth("King_"+o.dyes[i].surface,hex,o.dyes[i].material);
        }
        EditorUtility.SetDirty(o);
        return o;
    }
    static Transform CourtBuild(Transform hamlet)
    {
        Directory.CreateDirectory(CourtDir); AssetDatabase.Refresh();
        var root=new GameObject("Royal court").transform;
        root.SetParent(hamlet,false);
        var kit=new CourtKit(root);
        kit.Build();
        // What was made in memory becomes assets, so that the scene stays small.
        foreach(var m in kit.Paints)
        {
            string at=CourtDir+m.name.Replace(' ','_')+".mat";
            var old=AssetDatabase.LoadAssetAtPath<Material>(at);
            if(old) { old.CopyPropertiesFromMaterial(m); EditorUtility.SetDirty(old); foreach(var r in root.GetComponentsInChildren<Renderer>()) if(r.sharedMaterial==m) r.sharedMaterial=old; }
            else AssetDatabase.CreateAsset(m,at);
        }
        const string book=CourtDir+"CourtMeshes.asset";
        var kept=AssetDatabase.LoadAllAssetsAtPath(book).OfType<Mesh>().ToDictionary(m=>m.name);
        bool first=kept.Count==0;
        Mesh Keep(Mesh m)
        {
            if(kept.TryGetValue(m.name,out var old)) { EditorUtility.CopySerialized(m,old); return old; }
            if(first) { AssetDatabase.CreateAsset(m,book); first=false; } else AssetDatabase.AddObjectToAsset(m,book);
            return m;
        }
        foreach(var f in root.GetComponentsInChildren<MeshFilter>()) if(f.sharedMesh.name.StartsWith("Courtyard")) { f.sharedMesh.name=f.sharedMesh.name.Replace(" / ","_"); f.name=f.sharedMesh.name; f.sharedMesh=Keep(f.sharedMesh); f.gameObject.isStatic=true; }

        var walls=new GameObject("Walls").transform; walls.SetParent(root,false);
        BoxCollider Wall(float x,float y,float z,float w,float h,float d) { var c=walls.gameObject.AddComponent<BoxCollider>(); c.center=new Vector3(x,y,z); c.size=new Vector3(w,h,d); return c; }
        foreach(int s in new[]{-1,1})
        {
            Wall(s*12,3.2f,0,19,6.4f,2.8f); Wall(s*5.5f,4.6f,0,5.5f,9.3f,5.5f); // the front wall and the towers of the gate
            Wall(s*19.6f,3.2f,19.5f,2.8f,6.4f,39); Wall(s*19.6f,4,0,4.6f,8,4.6f); Wall(s*19.6f,4,39,4.6f,8,4.6f);
            for(int i=0;i<4;i++) Wall(s*13.9f,3.2f,5+i*6.6f,6.7f,6.4f,6.4f);
            for(int i=1;i<3;i++) Wall(s*9.65f,.7f,5+i*6.6f,1.5f,1.4f,5.1f);
            Wall(s*9.9f,1.5f,6.8f,.6f,3,.6f); Wall(s*10.4f,1.5f,21,.6f,3,.6f);
            Wall(s*2.45f,1.4f,25.7f,.3f,2.8f,.3f);
        }
        Wall(0,6.5f,0,5.4f,2.8f,2.7f); Wall(0,3.2f,39,38,6.4f,2.8f); Wall(0,4.6f,31.6f,24.6f,9.2f,7.4f); Wall(0,.45f,26.9f,6,.9f,2.4f);

        // Low ring that shows how far the great blow is felt.
        var ring=new Mesh{name="Ring"}; int n=48; var v=new List<Vector3>(); var idx=new List<int>();
        for(int i=0;i<n;i++) { float a=i*Mathf.PI*2/n; var d=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a)); v.Add(d*.93f); v.Add(d); int k=i*2,q=(i+1)%n*2; idx.AddRange(new[]{k,k+1,q,q,k+1,q+1}); }
        ring.SetVertices(v); ring.SetTriangles(idx,0); ring.RecalculateNormals(); ring.RecalculateBounds(); ring=Keep(ring);
        const string glow=CourtDir+"Warning.mat";
        var red=AssetDatabase.LoadAssetAtPath<Material>(glow);
        if(!red) { red=new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(red,glow); }
        red.SetColor("_BaseColor",new Color(1f,.27f,.12f)); red.SetFloat("_Cull",0); EditorUtility.SetDirty(red);
        var mark=CourtKit.Piece(root,"Warning",ring,red,Vector3.up*.1f,Vector3.one);
        mark.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;

        var court=root.gameObject.AddComponent<RoyalCourt>();
        court.host=host; court.grille=kit.grille; court.pennants=kit.flags.ToArray(); court.fires=kit.flames.ToArray(); court.warning=mark;
        var bars=new GameObject("Bars"); bars.transform.SetParent(root,false); bars.transform.localPosition=Vector3.up*2.5f;
        court.bars=bars.AddComponent<BoxCollider>(); court.bars.size=new Vector3(5.4f,5,.9f);
        court.block=bars.AddComponent<NavMeshObstacle>(); court.block.shape=NavMeshObstacleShape.Box; court.block.size=new Vector3(5.6f,5,1.2f); court.block.carving=true;
        court.bars.enabled=court.block.enabled=false;
        court.source=root.gameObject.AddComponent<AudioSource>(); court.source.playOnAwake=false; court.source.spatialBlend=1; court.source.minDistance=14; court.source.maxDistance=110; court.source.rolloffMode=AudioRolloffMode.Linear;
        court.gate=AssetDatabase.LoadAssetAtPath<AudioClip>(WarSounds+"war_gate.wav");
        foreach(var l in kit.flames) { l.shadows=LightShadows.None; l.range=8; }
        root.SetPositionAndRotation(Rest(-138,-92)+Vector3.up*.03f,Quaternion.Euler(0,270,0));
        return root;
    }
    static void Crown(GameObject man)
    {
        var a=man.GetComponent<VillagerPose>().animator;
        var head=a.GetBoneTransform(HumanBodyBones.Head);
        var crown=new GameObject("Crown").transform;
        crown.position=head.position+Vector3.up*.228f*1.1f; crown.rotation=man.transform.rotation;
        crown.SetParent(head,true);
        var cube=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        Material Paint(string hex) { string at=CourtDir+"Crown_"+hex+".mat"; var m=AssetDatabase.LoadAssetAtPath<Material>(at); if(!m) { m=CourtKit.Paint(hex,.55f); m.SetFloat("_Metallic",hex=="A90C26"?0:.35f); AssetDatabase.CreateAsset(m,at); } return m; }
        void Bit(string name,string hex,Vector3 at,Vector3 size,Quaternion turn) => CourtKit.Piece(crown,name,cube,Paint(hex),at,size).localRotation=turn;
        for(int j=0;j<12;j++)
        {
            var rot=Quaternion.Euler(0,30*j,0); var at=rot*Vector3.forward*.165f;
            Bit("Band","F2B341",at,new Vector3(.096f,.074f,.032f),rot);
            if(j%2!=0) continue;
            Bit("Fleuron","FFCE52",at+Vector3.up*.07f,new Vector3(.067f,.097f,.027f),rot*Quaternion.Euler(0,0,45));
            Bit("Ruby","A90C26",at*1.14f,new Vector3(.031f,.04f,.018f),rot);
        }
    }

    public static void CourtScene()
    {
        CourtMusic();
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        host=Object.FindAnyObjectByType<HamletServer>();
        var hamlet=GameObject.Find("Sloboda 1648").transform;
        RodHands();
        if(hamlet.Find("Royal court") is {} old) Object.DestroyImmediate(old.gameObject);
        if(hamlet.Find("Posts/Court") is {} fort) Object.DestroyImmediate(fort.gameObject);
        if(GameObject.Find("Royal soldiers") is {} men) Object.DestroyImmediate(men);
        host.wild=host.wild.Where(p=>p).ToArray();
        Reground(JObject.Parse(File.ReadAllText(Plan+"world.json")),hamlet);
        var rules=new WarRules();
        var post=rules.posts.First(p=>p.id=="Court");
        var land=host.land;
        land.places=land.places.Where(p=>p.name!=post.name).Append(new Lands.Place{name=post.name,at=new Vector2(-156,-92),radius=30,chart=true,side=Side.Crown}).ToArray();
        EditorUtility.SetDirty(land);
        Fort(post,hamlet.Find("Posts"));
        var court=CourtBuild(hamlet);
        EditorUtility.SetDirty(host);
        Physics.SyncTransforms();
        BuildWorld.Bake(hamlet,Object.FindAnyObjectByType<Forest>());

        var pack=new GameObject("Royal soldiers").transform;
        Vector2 In(float x,float z) { var w=court.TransformPoint(new Vector3(x,0,z)); return new Vector2(w.x,w.z); }
        KingWear();
        var king=Enlist<King>("King",Side.Crown,"Folk_King",Item.Sabre,In(0,20.5f),12,pack);
        king.royal=true; king.called="Король"; Crown(king.gameObject);
        for(int i=0;i<4;i++) { var t=Enlist<Trooper>("Royal guard "+(i+1),Side.Crown,"Folk_Haiduk"+(i+1),i==3?Item.Axe:Item.Sabre,In(-4.5f+i*3,22),24+i,pack); t.royal=true; t.called="Королівський гвардієць"; }
        var more=new[]{Item.Sabre,Item.Bow,Item.Axe,Item.Sabre,Item.Bow,Item.Sabre};
        for(int i=0;i<6;i++) Enlist<Trooper>("Haiduk "+(9+i),Side.Crown,"Folk_Haiduk"+(i%4+1),more[i],In(-7+i*2.6f,12),62+i*3,pack);
        for(int i=0;i<4;i++) Enlist<Trooper>("Cossack "+(9+i),Side.Host,"Folk_Guard"+new[]{2,3,4}[i%3],more[i],rules.muster[(int)Side.Host]+new Vector2((i-1.5f)*1.4f,2.8f),62+i*3,pack);
        EditorUtility.SetDirty(host);
        foreach(var to in new[]{In(0,-11),In(0,8),In(0,15),In(0,20.5f)})
            foreach(var m in rules.muster)
            {
                var path=new NavMeshPath();
                bool ok=NavMesh.SamplePosition(Rest(m.x,m.y),out var a,3,NavMesh.AllAreas) & NavMesh.SamplePosition(Rest(to.x,to.y),out var b,3,NavMesh.AllAreas);
                NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path);
                Debug.Log($"ART court {to} from {m} {ok} {path.status} gap {Vector3.Distance(b.position,Rest(to.x,to.y)):F2}");
            }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"ART court wild {host.wild.Length} parts {court.GetComponentsInChildren<Renderer>().Length} tris {court.GetComponentsInChildren<MeshFilter>().Sum(m=>m.sharedMesh.triangles.Length/3)}");
    }
}
