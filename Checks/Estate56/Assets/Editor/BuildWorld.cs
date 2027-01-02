// Editor-only step for block 18. CHECK COPY: python Tools/World/world.py, Tools/Characters/land.py and village.py, then -executeMethod BuildWorld.Build
// Puts the big world around the hamlet. The hamlet itself stays: only the far hills, the old edges and firs on the new roads go. May be run again.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Unity.AI.Navigation;
using Conclusion.World;
using Object=UnityEngine.Object;

public static class BuildWorld
{
    const string Village="Assets/Art/Village/", Dir="Assets/World/", Plan="D:/CONCLUSION/Tools/World/out/", Kit="D:/CONCLUSION/Tools/Characters/out/";
    static JObject world;
    static Dictionary<string,MeshRenderer> kit;
    static float F(JToken t,string k)=>(float)t[k];

    static Texture2D Tex(string name,bool normal=false,bool clamp=false,int size=1024)
    {
        File.Copy(Plan+name+".png",Dir+name+".png",true);
        AssetDatabase.ImportAsset(Dir+name+".png");
        var i=(TextureImporter)AssetImporter.GetAtPath(Dir+name+".png");
        i.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
        i.wrapMode=clamp?TextureWrapMode.Clamp:TextureWrapMode.Repeat;
        i.maxTextureSize=size;
        i.anisoLevel=clamp?1:6;
        i.mipmapEnabled=!clamp;
        i.textureCompression=TextureImporterCompression.CompressedHQ;
        i.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+name+".png");
    }
    // What is there already keeps its number, only its contents are new.
    static T Asset<T>(T thing,string file) where T:Object
    {
        if(AssetDatabase.LoadAssetAtPath<T>(Dir+file) is {} old && old && thing is Mesh or Material) { EditorUtility.CopySerialized(thing,old); EditorUtility.SetDirty(old); Object.DestroyImmediate(thing); return old; }
        AssetDatabase.DeleteAsset(Dir+file); AssetDatabase.CreateAsset(thing,Dir+file); return thing;
    }

    static Shape Shape(string name)
    {
        var r=kit[name];
        return new Shape{mesh=r.GetComponent<MeshFilter>().sharedMesh,materials=r.sharedMaterials.Select(m=>Homestead.Paint(m.name.Split(' ')[0])).ToArray(),lie=Matrix4x4.TRS(Vector3.zero,r.transform.localRotation,r.transform.lossyScale)};
    }
    static Shape Shape(Renderer r)=>new(){mesh=r.GetComponent<MeshFilter>().sharedMesh,materials=r.sharedMaterials,lie=r.transform.root.worldToLocalMatrix*r.transform.localToWorldMatrix};

    static void Models()
    {
        Homestead.Colors(Kit+"lands.json");
        File.Copy(Kit+"Lands.fbx",Village+"Lands.fbx",true);
        AssetDatabase.ImportAsset(Village+"Lands.fbx");
        var mi=(ModelImporter)AssetImporter.GetAtPath(Village+"Lands.fbx");
        mi.animationType=ModelImporterAnimationType.None;
        mi.importNormals=ModelImporterNormals.Import;
        mi.importTangents=ModelImporterTangents.None;
        mi.importCameras=mi.importLights=mi.importBlendShapes=false;
        mi.SaveAndReimport();
        kit=AssetDatabase.LoadAssetAtPath<GameObject>(Village+"Lands.fbx").GetComponentsInChildren<MeshRenderer>(true).ToDictionary(r=>r.name);
        foreach(var n in kit.Keys.Where(k=>kit.ContainsKey(k+"_LOD1")).ToArray())
        {
            var root=new GameObject(n);
            Renderer Look(string name)
            {
                var src=kit[name];
                var g=new GameObject(name);
                g.transform.SetParent(root.transform,false);
                g.transform.localRotation=src.transform.localRotation;
                g.transform.localScale=src.transform.lossyScale;
                g.AddComponent<MeshFilter>().sharedMesh=src.GetComponent<MeshFilter>().sharedMesh;
                var r=g.AddComponent<MeshRenderer>();
                r.sharedMaterials=src.sharedMaterials.Select(m=>Homestead.Paint(m.name.Split(' ')[0])).ToArray();
                return r;
            }
            var lod=root.AddComponent<LODGroup>();
            lod.SetLODs(new[]{new LOD(n is "LandPost"?.08f:.22f,new[]{Look(n)}),new LOD(n is "Windmill" or "Sails"?.004f:.012f,new[]{Look(n+"_LOD1")})});
            lod.RecalculateBounds();
            PrefabUtility.SaveAsPrefabAsset(root,Village+n+".prefab");
            Object.DestroyImmediate(root);
        }
    }

    static GameObject Put(string prefab,Transform parent,Vector3 at,float angle,float scale=1)
    {
        var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Village+prefab+".prefab"),parent);
        g.transform.SetPositionAndRotation(at,Quaternion.Euler(0,angle,0));
        g.transform.localScale=Vector3.one*scale;
        return g;
    }
    // Nobody walks here. People bump into it, sight and arrows go over.
    static GameObject Shut(Transform parent,string name,Vector3 at,Vector3 size,float turn,bool solid=true)
    {
        var g=new GameObject(name){layer=2};
        g.transform.SetParent(parent,false);
        g.transform.SetPositionAndRotation(at,Quaternion.Euler(0,turn,0));
        if(solid) g.AddComponent<BoxCollider>().size=size;
        var v=g.AddComponent<NavMeshModifierVolume>();
        v.area=1;
        v.size=size;
        v.center=Vector3.zero;
        return g;
    }
    static void Solid(Transform parent,string name,Vector3 at,Vector3 size,float turn=0,int layer=0)
    {
        var g=new GameObject(name){layer=layer};
        g.transform.SetParent(parent,false);
        g.transform.SetPositionAndRotation(at,Quaternion.Euler(0,turn,0));
        g.AddComponent<BoxCollider>().size=size;
    }

    // Where each paint lies. Plain numbers, not colours.
    static Texture2D Mask(string name)
    {
        var t=Tex(name,false,true);
        var i=(TextureImporter)AssetImporter.GetAtPath(Dir+name+".png");
        i.sRGBTexture=false;
        i.mipmapEnabled=true;
        i.alphaSource=TextureImporterAlphaSource.FromInput;
        i.SaveAndReimport();
        return t;
    }
    static Texture Paints(int n)
    {
        File.Copy(Plan+"Layers.png",Dir+"Layers.png",true);
        AssetDatabase.ImportAsset(Dir+"Layers.png");
        var i=(TextureImporter)AssetImporter.GetAtPath(Dir+"Layers.png");
        i.textureShape=TextureImporterShape.Texture2DArray;
        var s=new TextureImporterSettings();
        i.ReadTextureSettings(s);
        s.flipbookColumns=1; s.flipbookRows=n;
        i.SetTextureSettings(s);
        i.wrapMode=TextureWrapMode.Repeat;
        i.maxTextureSize=8192;
        i.anisoLevel=6;
        i.textureCompression=TextureImporterCompression.CompressedHQ;
        i.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture>(Dir+"Layers.png");
    }

    static Terrain Ground(Transform root)
    {
        float full=2*(F(world,"half")+F(world,"rim")), low=F(world,"low"), high=F(world,"high");
        int n=(int)world["heightSize"];
        var data=new TerrainData{name="Ground",heightmapResolution=n,alphamapResolution=16,baseMapResolution=16};
        data.size=new Vector3(full,high-low,full);
        data.SetDetailResolution(32,8);
        Asset(data,"Ground.asset");
        var raw=File.ReadAllBytes(Plan+"height.raw");
        var h=new float[n,n];
        for(int z=0;z<n;z++) for(int x=0;x<n;x++) h[z,x]=BitConverter.ToUInt16(raw,(z*n+x)*2)/65535f;
        data.SetHeights(0,0,h);
        EditorUtility.SetDirty(data);
        var g=new GameObject("Land");
        g.transform.SetParent(root,false);
        g.transform.position=new Vector3(-full/2,low,-full/2);
        var terrain=g.AddComponent<Terrain>();
        terrain.terrainData=data;
        var earth=new Material(AssetDatabase.LoadAssetAtPath<Shader>(Dir+"Ground.shader"));
        earth.SetTexture("_Paint0",Mask("splat0")); earth.SetTexture("_Paint1",Mask("splat1")); earth.SetTexture("_Layers",Paints((int)world["layers"].Count()));
        earth.SetVector("_Land",new Vector4(-full/2,-full/2,full,16));
        terrain.materialTemplate=Asset(earth,"Ground.mat");
        terrain.drawInstanced=false;
        terrain.heightmapPixelError=4;
        terrain.basemapDistance=2000;
        terrain.shadowCastingMode=ShadowCastingMode.Off;
        terrain.reflectionProbeUsage=ReflectionProbeUsage.Off;
        g.AddComponent<TerrainCollider>().terrainData=data;
        return terrain;
    }

    static void Water(Transform root)
    {
        float level=F(world,"water");
        var paint=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        ColorUtility.TryParseHtmlString("#3E8A93",out var c);
        paint.SetColor("_BaseColor",c);
        paint.SetFloat("_Smoothness",.86f);
        paint.SetTexture("_BumpMap",Tex("Ripples",true,false,512));
        paint.SetFloat("_BumpScale",.35f);
        paint.EnableKeyword("_NORMALMAP");
        paint=Asset(paint,"Water.mat");
        GameObject Sheet(string name,Mesh m,Vector2 drift)
        {
            m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
            m=Asset(m,name+".asset"); // The one in the file, the new one is gone by now.
            var g=new GameObject(name);
            g.transform.SetParent(root,false);
            g.transform.position=Vector3.up*level;
            g.AddComponent<MeshFilter>().sharedMesh=m;
            var r=g.AddComponent<MeshRenderer>();
            r.sharedMaterial=paint;
            r.shadowCastingMode=ShadowCastingMode.Off;
            g.AddComponent<Turning>().drift=drift;
            return g;
        }
        var river=world["river"].ToArray();
        var v=new List<Vector3>(); var uv=new List<Vector2>(); var tri=new List<int>();
        float run=0;
        for(int i=0;i<river.Length;i++)
        {
            var at=new Vector3(F(river[i],"x"),0,F(river[i],"z"));
            var a=river[Mathf.Max(0,i-1)]; var b=river[Mathf.Min(river.Length-1,i+1)];
            var way=new Vector3(F(b,"x")-F(a,"x"),0,F(b,"z")-F(a,"z")).normalized;
            var right=Vector3.Cross(Vector3.up,way);
            float half=F(river[i],"half")+3;
            if(i>0) run+=new Vector2(at.x-F(river[i-1],"x"),at.z-F(river[i-1],"z")).magnitude;
            v.Add(at-right*half); v.Add(at+right*half);
            uv.Add(new Vector2(-half/6,run/6)); uv.Add(new Vector2(half/6,run/6));
            if(i==0) continue;
            int k=i*2;
            tri.AddRange(new[]{k-2,k,k-1,k-1,k,k+1});
        }
        var strip=new Mesh{name="River"};
        strip.SetVertices(v); strip.SetUVs(0,uv); strip.SetTriangles(tri,0);
        Sheet("River",strip,new Vector2(0,-.10f));
        var lake=world["lake"];
        v.Clear(); uv.Clear(); tri.Clear();
        v.Add(new Vector3(F(lake,"x"),0,F(lake,"z")));
        for(int i=0;i<40;i++) { float t=-i*Mathf.PI/20; v.Add(new Vector3(F(lake,"x")+F(lake,"rx")*Mathf.Cos(t),0,F(lake,"z")+F(lake,"rz")*Mathf.Sin(t))); tri.AddRange(new[]{0,i+1,(i+1)%40+1}); }
        foreach(var q in v) uv.Add(new Vector2(q.x/7,q.z/7));
        var disc=new Mesh{name="Lake"};
        disc.SetVertices(v); disc.SetUVs(0,uv); disc.SetTriangles(tri,0);
        Sheet("Lake",disc,new Vector2(.012f,.018f));
        var deep=new GameObject("Deep water").transform;
        deep.SetParent(root,false);
        foreach(var b in world["blocks"]) Shut(deep,"Deep",new Vector3(F(b,"x"),.2f,F(b,"z")),new Vector3(F(b,"wide"),4.4f,F(b,"long")),F(b,"turn"));
    }

    static void Bridge(Transform root)
    {
        var at=new Vector3(F(world["bridge"],"x"),0,F(world["bridge"],"z"));
        var g=new GameObject("Bridge").transform;
        g.SetParent(root,false);
        g.position=at;
        for(int i=0;i<4;i++) Put("BridgeSpan",g,at+Vector3.right*(i*5-7.5f)+Vector3.up*.02f,180);
        Solid(g,"Deck",at+Vector3.down*.10f,new Vector3(20.2f,.4f,3.9f));
        for(int s=-1;s<=1;s+=2)
        {
            Solid(g,"Rail",at+new Vector3(0,.6f,1.84f*s),new Vector3(20,1.2f,.12f),0,2);
            Shut(g,"Deep",at+new Vector3(0,.2f,3.35f*s),new Vector3(8.4f,4.4f,2.7f),0);
        }
    }

    // Block 41: the same water, rims, work and animals for a land that has grown.
    internal static void Widen(JObject plan,Transform root,Transform hamlet,HamletServer host)
    {
        world=plan;
        foreach(var n in new[]{"River","Lake","Deep water","Edges"}) if(root.Find(n) is {} old) Object.DestroyImmediate(old.gameObject);
        Water(root); Edges(root);
        var sites=root.Find("Work far from home");
        foreach(var t in sites.Cast<Transform>().Where(t=>t.name.EndsWith("*")).ToArray()) Object.DestroyImmediate(t.gameObject);
        if(GameObject.Find("Animals beyond") is {} beasts) Object.DestroyImmediate(beasts);
        host.sites=host.sites.Where(s=>s).ToArray();
        host.wild=host.wild.Where(p=>p).ToArray();
        var count=new Dictionary<string,int>();
        var added=new List<WorldSite>();
        foreach(var s in world["sites"].Skip((int)world["oldSites"]))
        {
            var (from,name)=work[(string)s["kind"]];
            var src=hamlet.Cast<Transform>().Single(t=>t.name==from && t.GetComponent<WorldSite>());
            count[name]=count.TryGetValue(name,out int n)?n+1:1;
            var c=Object.Instantiate(src.gameObject,sites);
            c.name=$"{name} {count[name]} *";
            c.transform.SetPositionAndRotation(host.land.Rest(new Vector3(F(s,"x"),0,F(s,"z"))),Quaternion.Euler(0,count[name]*137.5f%360,0));
            added.Add(c.GetComponent<WorldSite>());
        }
        host.sites=host.sites.Concat(added).ToArray();
        var g=new GameObject("Animals beyond").transform;
        g.SetParent(GameObject.Find("Wild animals").transform,false);
        int i=0;
        var wild=host.wild.ToList();
        foreach(var b in world["beasts"].Skip((int)world["oldBeasts"]))
        {
            var src=wild.First(p=>p.Breed==(string)b["breed"] && p.name.EndsWith("far"));
            var c=Object.Instantiate(src.gameObject,g);
            c.name=(string)b["breed"]+" beyond";
            var p=c.GetComponent<Prey>();
            p.herd=1000+(int)b["group"];
            p.size=.94f+.05f*(i++%4);
            c.transform.SetPositionAndRotation(host.land.Rest(new Vector3(F(b,"x"),0,F(b,"z"))),Quaternion.Euler(0,i*77,0));
            wild.Add(p);
        }
        host.wild=wild.ToArray();
        Debug.Log($"ART beyond {added.Count} places of work, {i} animals");
    }

    static void Edges(Transform root)
    {
        float half=F(world,"half"), rim=F(world,"rim");
        var g=new GameObject("Edges").transform;
        g.SetParent(root,false);
        for(int i=0;i<4;i++)
        {
            var way=Quaternion.Euler(0,i*90,0)*Vector3.forward;
            Shut(g,"Edge",way*(half+rim/2)+Vector3.up*14,new Vector3(2*(half+rim),40,rim),i*90);
        }
    }

    static readonly Dictionary<string,(string from,string name)> work=new(){["Timber"]=("Timber 11","Timber far"),["Berry"]=("Berry patch 0","Berry patch far"),["Stone"]=("Outcrop","Outcrop far"),["Ore"]=("Ore","Ore far"),
        ["Coal"]=("Coal","Coal far"),["Sulfur"]=("Sulfur","Sulfur far"),["Saltpeter"]=("Saltpeter","Saltpeter far"),["Snare"]=("Snare","Snare far")};

    static void Work(Transform root,Transform hamlet,HamletServer host)
    {
        var g=new GameObject("Work far from home").transform;
        g.SetParent(root,false);
        var count=new Dictionary<string,int>();
        var added=new List<WorldSite>();
        foreach(var s in world["sites"])
        {
            var (from,name)=work[(string)s["kind"]];
            var src=hamlet.Cast<Transform>().Single(t=>t.name==from && t.GetComponent<WorldSite>());
            count[name]=count.TryGetValue(name,out int n)?n+1:1;
            var c=Object.Instantiate(src.gameObject,g);
            c.name=name+" "+count[name];
            float turn=(float)(count[name]*137.5%360);
            c.transform.SetPositionAndRotation(new Vector3(F(s,"x"),F(s,"y"),F(s,"z")),Quaternion.Euler(0,turn,0));
            added.Add(c.GetComponent<WorldSite>());
        }
        host.sites=host.sites.Where(s=>s).Concat(added).ToArray();
    }

    static void Beasts(HamletServer host)
    {
        var wild=host.wild.Where(p=>p && !p.name.Contains("far")).ToList();
        var g=new GameObject("Animals of the big world").transform;
        g.SetParent(GameObject.Find("Wild animals").transform,false);
        int i=0;
        foreach(var b in world["beasts"])
        {
            var src=wild.First(p=>p.Breed==(string)b["breed"]);
            var c=Object.Instantiate(src.gameObject,g);
            c.name=(string)b["breed"]+" far";
            var p=c.GetComponent<Prey>();
            p.herd=(int)b["group"]+1;
            p.size=.92f+.05f*(i++%4);
            c.transform.SetPositionAndRotation(host.land.Rest(new Vector3(F(b,"x"),0,F(b,"z"))),Quaternion.Euler(0,i*77,0));
            wild.Add(p);
        }
        host.wild=wild.ToArray();
    }

    static void Props(Transform root,Lands land)
    {
        var g=new GameObject("Landmarks").transform;
        g.SetParent(root,false);
        foreach(var p in world["props"])
        {
            var at=land.Rest(new Vector3(F(p,"x"),0,F(p,"z")));
            switch((string)p["name"])
            {
                case "Cross": Put("WayCross",g,at,at.z>0?180:0); Solid(g,"Cross post",at+Vector3.up,new Vector3(.8f,2,.7f)); break;
                case "CraneWell":
                    Put("CraneWell",g,at,205);
                    Solid(g,"Well",at+Vector3.up*.45f,new Vector3(1.8f,.95f,1.8f),205);
                    Solid(g,"Well post",at+Quaternion.Euler(0,205,0)*new Vector3(-3.3f,1.2f,0),new Vector3(.45f,2.4f,.45f),205);
                    break;
                default:
                    Put("Windmill",g,at,0);
                    var sails=Put("Sails",g,at+new Vector3(0,5.75f,2.45f),0);
                    sails.AddComponent<Turning>().spin=11;
                    Solid(g,"Mill",at+Vector3.up*2.8f,new Vector3(3.4f,5.6f,3.5f));
                    Solid(g,"Mill stairs",at+new Vector3(0,.8f,-2.7f),new Vector3(1.3f,1.6f,2.2f));
                    break;
            }
        }
        foreach(var l in land.lots)
        {
            for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2) Put("LandPost",g,land.Rest(new Vector3(l.at.x+l.half.x*x,0,l.at.y+l.half.y*z)),x*40+z*15);
            var side=new Vector3(l.inward.y,0,-l.inward.x)*2;
            var gate=new Vector3(l.gate.x,0,l.gate.y);
            Put("LandPost",g,land.Rest(gate+side),0,1.25f); Put("LandPost",g,land.Rest(gate-side),0,1.25f);
        }
    }

    static Forest Woods(Transform root,HamletServer host)
    {
        File.Copy(Plan+"woods.bytes",Dir+"Woods.bytes",true);
        AssetDatabase.ImportAsset(Dir+"Woods.bytes");
        var plan=AssetDatabase.LoadAssetAtPath<TextAsset>(Dir+"Woods.bytes");
        var g=new GameObject("Forest");
        g.transform.SetParent(root,false);
        var forest=g.AddComponent<Forest>();
        forest.host=host; forest.view=Camera.main; forest.plan=plan;
        forest.kinds=world["kinds"].Select(k=>
        {
            var name=(string)k;
            var p=AssetDatabase.LoadAssetAtPath<GameObject>(Village+name+".prefab");
            var lods=p.GetComponent<LODGroup>().GetLODs();
            var b=lods[0].renderers[0].bounds;
            var kind=new Forest.Kind{name=name,near=Shape(lods[0].renderers[0]),far=Shape(lods[1].renderers[0]),crown=Mathf.Max(b.extents.x,b.extents.z)*.95f,trunk=.27f,tall=2.9f,gone=310};
            if(name=="Bush") { kind.trunk=0; kind.crown=0; kind.gone=95; kind.simple=14; }
            if(name=="Outcrop") { kind.trunk=.85f; kind.tall=1.15f; kind.crown=0; kind.gone=130; kind.simple=16; }
            if(name=="Stump") { kind.trunk=.26f; kind.tall=.5f; kind.crown=0; kind.gone=60; kind.simple=10; }
            if(name=="RiverStone") { kind.trunk=0; kind.crown=0; kind.gone=60; kind.simple=10; }
            return kind;
        }).ToArray();
        var m=g.AddComponent<Meadow>();
        m.land=host.land; m.view=Camera.main; m.plan=plan; m.thick=2.2f;
        m.green=new[]{Shape("Tuft_A"),Shape("Tuft_B"),Shape("Tuft_C")};
        m.dry=new[]{Shape("Dry_A"),Shape("Dry_B")};
        m.flowers=new[]{Shape("Bloom_Poppy"),Shape("Bloom_Corn"),Shape("Bloom_Daisy"),Shape("Bloom_Butter")};
        m.forest=new[]{Shape("Fern")};
        m.reeds=new[]{Shape("Reeds")};
        return forest;
    }

    // The old meadow keeps its picture and gets the first metres of the new roads.
    static void Hamlet(Transform hamlet)
    {
        foreach(var (file,to) in new[]{("Homestead.fbx",Village+"Homestead.fbx"),("MeadowGround.png",Village+"MeadowGround.png")}) { File.Copy(Kit+file,to,true); AssetDatabase.ImportAsset(to); }
        var meadow=hamlet.Find("Meadow");
        foreach(var t in meadow.Cast<Transform>().Where(t=>t.name is "Distant hills" or "Excluded footprint").ToArray()) Object.DestroyImmediate(t.gameObject);
        foreach(var c in meadow.GetComponents<BoxCollider>()) Object.DestroyImmediate(c);
        var roads=JArray.Parse(File.ReadAllText(Plan+"exits.json"));
        float Off(Vector3 p)
        {
            float best=99;
            foreach(var r in roads)
            {
                var line=r["line"].Select(q=>new Vector2((float)q[0],(float)q[1])).ToArray();
                for(int i=1;i<line.Length;i++)
                {
                    var a=line[i-1]; var d=line[i]-a; var q=new Vector2(p.x,p.z)-a;
                    best=Mathf.Min(best,(q-d*Mathf.Clamp01(Vector2.Dot(q,d)/d.sqrMagnitude)).magnitude-(float)r["w"]);
                }
            }
            return best;
        }
        int gone=0;
        foreach(var part in new[]{"Pine woods","Market & grove"})
            foreach(var t in hamlet.Find(part).Cast<Transform>().Where(t=>t.name.StartsWith("Fir") || t.name.StartsWith("Tree_") || t.name=="Trunk" || t.name.StartsWith("rock_") || t.name.StartsWith("Outcrop") || t.name=="LogPile" || t.name=="Stump").ToArray())
                if(Off(t.position)<1.1f) { Object.DestroyImmediate(t.gameObject); gone++; }
        foreach(var c in Object.FindObjectsByType<Clearing>()) c.trees=c.trees.Where(t=>t).ToArray();
        Debug.Log("ART removed from the roads "+gone);
    }

    // The only right way to count the paths again: the trunks of the forest are made at the start of a game, so they are lent for the bake.
    internal static void Bake(Transform hamlet,Forest forest)
    {
        var trunks=new GameObject("Trunks for the bake").transform;
        trunks.SetParent(hamlet,false);
        forest.Plant(trunks);
        Physics.SyncTransforms();
        var surface=hamlet.GetComponent<NavMeshSurface>();
        var watch=System.Diagnostics.Stopwatch.StartNew();
        surface.BuildNavMesh();
        Object.DestroyImmediate(trunks.gameObject);
        AssetDatabase.DeleteAsset("Assets/Hamlet/HamletNav.asset");
        AssetDatabase.CreateAsset(surface.navMeshData,"Assets/Hamlet/HamletNav.asset");
        var t=NavMesh.CalculateTriangulation();
        Debug.Log($"ART nav {watch.Elapsed.TotalSeconds:0} s, triangles {t.indices.Length/3}, file {new FileInfo("Assets/Hamlet/HamletNav.asset").Length/1024} KB");
    }

    public static void Build()
    {
        Directory.CreateDirectory(Dir);
        AssetDatabase.Refresh();
        world=JObject.Parse(File.ReadAllText(Plan+"world.json"));
        Models();
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        var host=Object.FindAnyObjectByType<HamletServer>();
        var hamlet=GameObject.Find("Sloboda 1648").transform;
        if(hamlet.Find("Big world") is {} old) Object.DestroyImmediate(old.gameObject);
        if(GameObject.Find("Animals of the big world") is {} beasts) Object.DestroyImmediate(beasts);
        host.sites=host.sites.Where(s=>s).ToArray();
        host.wild=host.wild.Where(p=>p).ToArray();
        Hamlet(hamlet);

        var root=new GameObject("Big world").transform;
        root.SetParent(hamlet,false);
        var land=root.gameObject.AddComponent<Lands>();
        host.land=land;
        land.half=F(world,"half");
        land.chartSize=2*land.half;
        land.chart=Tex("Chart",false,true);
        land.ground=Ground(root);
        land.lots=world["lands"].Select(l=>new Lands.Lot{turn=(float?)l["turn"]??0f,name=(string)l["name"],at=new Vector2(F(l,"x"),F(l,"z")),half=new Vector2(F(l,"hx"),F(l,"hz")),gate=new Vector2(F(l,"gateX"),F(l,"gateZ")),inward=new Vector2(F(l,"inX"),F(l,"inZ"))}).ToArray();
        var places=new List<Lands.Place>{new(){name="Хутір",at=Vector2.zero,radius=30}};
        places.AddRange(land.lots.Select(l=>new Lands.Place{name=l.name,at=l.at,radius=24}));
        places.AddRange(world["places"].Select(p=>new Lands.Place{name=(string)p["name"],at=new Vector2(F(p,"x"),F(p,"z")),radius=F(p,"r"),chart=(bool)p["chart"]}));
        land.places=places.ToArray();
        Water(root); Bridge(root); Edges(root); Work(root,hamlet,host);
        var forest=Woods(root,host);
        Props(root,land);
        BuildArt.Icon("a_Map");
        Physics.SyncTransforms();
        Beasts(host);

        float reach=land.half-4;
        host.hunt.land=Rect.MinMaxRect(-reach,-reach,reach,reach);
        host.hunt.raid.roads=new[]{new Vector2(-52,-1),new Vector2(50,8.5f),new Vector2(-13,46),new Vector2(20,-44)};
        EditorUtility.SetDirty(host.hunt);
        RenderSettings.fogMode=FogMode.Linear; RenderSettings.fogStartDistance=45; RenderSettings.fogEndDistance=330; RenderSettings.fogColor=new Color(.74f,.85f,.91f);
        RenderSettings.skybox=Asset(new Material(AssetDatabase.LoadAssetAtPath<Shader>(Dir+"Sky.shader")),"Sky.mat");
        Camera.main.farClipPlane=420; Camera.main.clearFlags=CameraClearFlags.Skybox;
        Bake(hamlet,forest);
        EditorUtility.SetDirty(host);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Check();
    }

    // Is everything reachable from the yard on foot?
    public static void Check()
    {
        world??=JObject.Parse(File.ReadAllText(Plan+"world.json"));
        if(!Object.FindAnyObjectByType<Lands>()) EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        var host=Object.FindAnyObjectByType<HamletServer>();
        NavMesh.SamplePosition(host.player.transform.position,out var from,2,NavMesh.AllAreas);
        var path=new NavMeshPath();
        int bad=0;
        void Try(string name,Vector3 to,float spread)
        {
            bool on=NavMesh.SamplePosition(to,out var at,spread,NavMesh.AllAreas);
            if(on) NavMesh.CalculatePath(from.position,at.position,NavMesh.AllAreas,path);
            if(on && path.status==NavMeshPathStatus.PathComplete) return;
            bad++;
            Debug.Log("ART no way to "+name+" "+to+" "+(on?path.status.ToString():"no ground"));
        }
        foreach(var s in host.sites) Try(s.name,s.access.position,.6f);
        foreach(var p in host.wild) Try(p.name,p.transform.position,1);
        foreach(var l in host.land.lots) { Try(l.name,host.land.Rest(new Vector3(l.at.x,0,l.at.y)),1); Try(l.name+" gate",host.land.Rest(new Vector3(l.gate.x,0,l.gate.y)),1); }
        foreach(var r in host.hunt.raid.roads) Try("road",new Vector3(r.x,0,r.y),1);
        foreach(var (x,z) in new[]{(-196f,10f),(196f,19f),(3f,196f),(25f,-196f)}) Try("edge",host.land.Rest(new Vector3(x,0,z)),2);
        Debug.Log($"ART world checked, unreachable {bad}, sites {host.sites.Length}, animals {host.wild.Length}, colliders {Object.FindObjectsByType<Collider>().Length}");
    }
}
