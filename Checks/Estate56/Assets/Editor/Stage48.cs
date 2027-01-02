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

public static class Stage48
{
    const string Village="Assets/Art/Village/", Dir="Assets/Stage48/", Plan="D:/CONCLUSION/Checks/B48/Tools/World/out48/", Kit="D:/CONCLUSION/Tools/Characters/out/";
    static JObject world;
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
        var earth=new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/World/Ground.shader"));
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

    static void Connect(Lands land,Terrain terrain){
        land.ground=terrain;
        land.chartSize=2*F(world,"half");
        land.chart=Tex("Chart",false,true,4096);
        land.places=world["places"].Select(p=>new Lands.Place{name=(string)p["name"],at=new Vector2(F(p,"x"),F(p,"z")),radius=F(p,"r"),chart=(bool?)p["chart"]??true,side=Enum.Parse<Side>((string)p["side"])}).ToArray();
        EditorUtility.SetDirty(land);
    }
    public static void Finish(){
        var scene=EditorSceneManager.OpenScene(Dir+"Terrain48.unity",OpenSceneMode.Single);
        world=JObject.Parse(File.ReadAllText(Plan+"world.json"));
        var land=GameObject.Find("Land48").GetComponent<Lands>();
        Connect(land,land.GetComponentInChildren<Terrain>());
        if(!EditorSceneManager.SaveScene(scene))throw new IOException();
    }


    public static void Build(){
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        if(!AssetDatabase.IsValidFolder("Assets/Stage48"))AssetDatabase.CreateFolder("Assets","Stage48");
        world=JObject.Parse(File.ReadAllText(Plan+"world.json"));
        var root=new GameObject("Land48").transform;
        var terrain=Ground(root);
        var land=root.gameObject.AddComponent<Lands>();land.half=F(world,"half");
        land.lots=world["lands"].Select(l=>new Lands.Lot{name=(string)l["name"],turn=F(l,"turn"),side=Enum.Parse<Side>((string)l["side"]),at=new Vector2(F(l,"x"),F(l,"z")),half=new Vector2(F(l,"hx"),F(l,"hz")),gate=new Vector2(F(l,"gateX"),F(l,"gateZ")),inward=new Vector2(F(l,"inX"),F(l,"inZ"))}).ToArray();
        Connect(land,terrain); var water=GameObject.CreatePrimitive(PrimitiveType.Plane);water.name="Water48";
        Object.DestroyImmediate(water.GetComponent<Collider>());
        water.transform.localScale=Vector3.one*208;water.transform.position=Vector3.up*F(world,"water");
        water.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/World/Water.mat");
        var models=AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Art/Village"}).Select(AssetDatabase.GUIDToAssetPath).ToDictionary(p=>Path.GetFileNameWithoutExtension(p));
        int proxies=0;
        foreach(string key in new[]{"things","props","bridges"}){
            var group=new GameObject(key).transform;
            foreach(var p in world[key]){
                string name=(string)(p["name"]??p["kind"]);
                string model=(string)p["model"]??name;
                var at=new Vector3(F(p,"x"),F(p,"y"),F(p,"z"));
                var turn=Quaternion.Euler(0,F(p,"turn"),0);
                if(key=="bridges" && name!="bridge"){var marker=new GameObject(name);marker.transform.SetParent(group);marker.transform.SetPositionAndRotation(at,turn);continue;}
                bool proxy=!models.ContainsKey(model);
                if(proxy)model=name switch{
                    "Manor" or "Inn" or "Flats" or "TownHouse" or "School" or "Tavern" or "Shop"=>"House",
                    "Outpost" or "Customs" or "StoneStore"=>"Komora","Stall" or "StallCloth" or "StallFood"=>"MarketStall",
                    "Smithy" or "Forge"=>"Kuznia","Oven" or "Kiln"=>"ClayOven","Well"=>"CraneWell","Woodpile"=>"LogPile","Wagon" or "WagonCovered"=>"Cart","Boulder"=>"Outcrop","Snare"=>"SnareTrap",_=>model};
                if(proxy)proxies++;
                GameObject g;
                if(models.TryGetValue(model,out var path))g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),group);
                else{
                    g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.transform.SetParent(group);
                    g.transform.localScale=name switch{"bridge"=>new Vector3(6,.4f,F(p,"length")),"Pier"=>new Vector3(3,.35f,6),"Ferry" or "Boat"=>new Vector3(2,.5f,4),_=>Vector3.one*.65f};
                    g.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Preview48/Roof.mat");
                    at.y+=g.transform.localScale.y*.5f;
                }
                g.name=(proxy?"Proxy ":"")+name;g.transform.SetPositionAndRotation(at,turn);
            }
        }
        var cam=new GameObject("Overview").AddComponent<Camera>();cam.orthographic=true;cam.orthographicSize=1040;
        cam.transform.SetPositionAndRotation(Vector3.up*1500,Quaternion.Euler(90,0,0));cam.farClipPlane=2400;
        var sun=new GameObject("Sun").AddComponent<Light>();sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(55,-30,0);
        RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=Color.gray;
        if(!EditorSceneManager.SaveScene(scene,Dir+"Terrain48.unity"))throw new IOException();
        AssetDatabase.SaveAssets();Debug.Log("48B imported lots="+land.lots.Length+" proxies="+proxies);
    }
}

