using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

// CHECK COPY ONLY (47U). Puts the land of the generator (Checks/47U/gen) into a scene of its own, bakes the ways and tries them. MainWorld is not touched.
public static class LandTrial
{
    const string Plan="D:/CONCLUSION/Checks/47U/gen/", Dir="Assets/Land47/", Village="Assets/Art/Village/", Shots="D:/CONCLUSION/Checks/47U/shots/";
    static float[,] h; static int n;
    static float At(float x,float z) => -4+32*h[Mathf.Clamp(Mathf.RoundToInt((z+1000)/2000*(n-1)),0,n-1),Mathf.Clamp(Mathf.RoundToInt((x+1000)/2000*(n-1)),0,n-1)];

    static Texture2D Tex(string name,bool mask)
    {
        File.Copy(Plan+name,Dir+name,true); AssetDatabase.ImportAsset(Dir+name);
        var i=(TextureImporter)AssetImporter.GetAtPath(Dir+name);
        i.sRGBTexture=!mask; i.wrapMode=TextureWrapMode.Clamp; i.maxTextureSize=4096; i.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+name);
    }
    static GameObject Solid(Transform to,string name,Vector3 at,Vector3 size,Material look=null)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube); g.name=name; g.transform.SetParent(to,false); g.transform.position=at; g.transform.localScale=size;
        if(look) g.GetComponent<Renderer>().sharedMaterial=look; else Object.DestroyImmediate(g.GetComponent<Renderer>());
        return g;
    }

    public static void Build()
    {
        var clock=System.Diagnostics.Stopwatch.StartNew();
        Directory.CreateDirectory(Dir); Directory.CreateDirectory(Shots); AssetDatabase.Refresh();
        var world=JObject.Parse(File.ReadAllText(Plan+"world.json"));
        n=(int)world["heightSize"];
        var raw=File.ReadAllBytes(Plan+"height.raw");
        Debug.Log($"LAND height bytes {raw.Length} wanted {n*n*2}");
        h=new float[n,n];
        for(int z=0;z<n;z++) for(int x=0;x<n;x++) h[z,x]=BitConverter.ToUInt16(raw,(z*n+x)*2)/65535f;
        var scene=EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects,NewSceneMode.Single);
        var root=new GameObject("Land 47").transform;
        var data=new TerrainData{heightmapResolution=n,alphamapResolution=16,baseMapResolution=16};
        data.size=new Vector3(2000,32,2000); data.SetHeights(0,0,h);
        AssetDatabase.CreateAsset(data,Dir+"Ground.asset");
        var land=new GameObject("Ground"); land.transform.SetParent(root,false); land.transform.position=new Vector3(-1000,-4,-1000);
        var terrain=land.AddComponent<Terrain>(); terrain.terrainData=data; terrain.drawInstanced=false; terrain.heightmapPixelError=4;
        land.AddComponent<TerrainCollider>().terrainData=data;
        var earth=new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/World/Ground.shader"));
        earth.SetTexture("_Paint0",Tex("splat0.png",true)); earth.SetTexture("_Paint1",Tex("splat1.png",true));
        File.Copy(Plan+"Layers.png",Dir+"Layers.png",true); AssetDatabase.ImportAsset(Dir+"Layers.png");
        var li=(TextureImporter)AssetImporter.GetAtPath(Dir+"Layers.png"); li.textureShape=TextureImporterShape.Texture2DArray;
        var ls=new TextureImporterSettings(); li.ReadTextureSettings(ls); ls.flipbookColumns=1; ls.flipbookRows=world["layers"].Count(); li.SetTextureSettings(ls); li.maxTextureSize=8192; li.SaveAndReimport();
        earth.SetTexture("_Layers",AssetDatabase.LoadAssetAtPath<Texture>(Dir+"Layers.png")); earth.SetVector("_Land",new Vector4(-1000,-1000,2000,16));
        AssetDatabase.CreateAsset(earth,Dir+"Ground.mat"); terrain.materialTemplate=earth;
        // The edge of every quarter of the terrain is the same surface: a ray from above must meet what the file says.
        Physics.SyncTransforms();
        float worst=0; int holes=0;
        for(int s=1;s<8;s++) for(float k=-990;k<990;k+=7.3f) foreach(var p in new[]{new Vector2(-1000+s*250,k),new Vector2(k,-1000+s*250)})
            if(Physics.Raycast(new Vector3(p.x,100,p.y),Vector3.down,out var hit,200)) worst=Mathf.Max(worst,Mathf.Abs(hit.point.y-At(p.x,p.y))); else holes++;
        Debug.Log($"LAND seams of 64 sectors: holes {holes}, worst difference {worst:0.00} m");

        // Water: deep places are closed for walking except at the bridges and the fords.
        var water=GameObject.CreatePrimitive(PrimitiveType.Plane); water.name="Water"; water.transform.SetParent(root,false); water.transform.localScale=Vector3.one*200; Object.DestroyImmediate(water.GetComponent<Collider>());
        var blue=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=new Color(.22f,.4f,.5f)}; blue.SetFloat("_Smoothness",.9f); AssetDatabase.CreateAsset(blue,Dir+"Water.mat"); water.GetComponent<Renderer>().sharedMaterial=blue;
        var wood=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=new Color(.45f,.33f,.22f)}; AssetDatabase.CreateAsset(wood,Dir+"Wood.mat");
        var wall=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=new Color(.86f,.83f,.74f)}; AssetDatabase.CreateAsset(wall,Dir+"Wall.mat");
        var rows=File.ReadLines(Plan+"placements.jsonl").Select(JArray.Parse).ToList();
        var ways=rows.Where(r=>(string)r[1] is "Міст" or "Брід" or "Пором").Select(r=>(kind:(string)r[1],at:new Vector2((float)r[4],(float)r[5]),road:(string)r[6])).ToList();
        bool Along(string road) { var p=road.TrimStart('r').Split('-'); return int.Parse(p[1])==int.Parse(p[0])+1; }
        var banks=new GameObject("Deep water").transform; banks.SetParent(root,false);
        int walls=0; const float cell=4;
        for(float z=-1000;z<1000;z+=cell)
        {
            float from=float.NaN;
            for(float x=-1000;x<=1000;x+=cell)
            {
                bool deep=x<1000 && At(x+cell/2,z+cell/2)<-.6f && !ways.Exists(w=>w.kind!="Пором" && (Along(w.road)?Mathf.Abs(z+cell/2-w.at.y)<4 && Mathf.Abs(x-w.at.x)<60:Mathf.Abs(x+cell/2-w.at.x)<4 && Mathf.Abs(z-w.at.y)<60));
                if(deep && float.IsNaN(from)) from=x;
                if(!deep && !float.IsNaN(from)) { Solid(banks,"Deep",new Vector3((from+x)/2,0,z+cell/2),new Vector3(x-from,5,cell)); walls++; from=float.NaN; }
            }
        }
        foreach(var w in ways.Where(w=>w.kind=="Міст"))
        {
            bool along=Along(w.road); float a=0,b=0;
            float Bed(float t)=>along?At(w.at.x+t,w.at.y):At(w.at.x,w.at.y+t);
            while(a<90 && Bed(a)<.35f) a++; while(b>-90 && Bed(b)<.35f) b--;
            float mid=(a+b)/2, length=a-b+4;
            Solid(root,"Bridge "+w.road,new Vector3(w.at.x+(along?mid:0),.3f,w.at.y+(along?0:mid)),along?new Vector3(length,.3f,5):new Vector3(5,.3f,length),wood);
            Debug.Log($"LAND bridge {w.road} at {w.at} length {length:0}");
        }

        // What has a model stands as the model, the rest as a box of its lot, so that it is seen how much is missing.
        var models=new Dictionary<string,string>{["Хата"]="Khata",["Садиба"]="House",["Комора"]="Komora",["Амбар"]="Komora",["Громадська комора"]="Komora",["Кузня"]="Kuznia",["Вітряк"]="Windmill",["Ринковий прилавок"]="MarketStall",["Статичний віз"]="Cart",["Колодязь"]="CraneWell",["Стіжок сіна"]="Haystack",["Дорожній вказівник"]="WayCross",["Верстат"]="Workbench",["Піч"]="ClayOven",["Деревина"]="Fir_Work",["Ягідний кущ"]="Berries",["Сильце"]="SnareTrap",["Залізна руда"]="Vein",["Граничний камінь"]="LandPost",["Лавка"]="Home_Bench",["Стіл"]="Home_Table",["Скриня"]="Home_Trunk"};
        var none=new Dictionary<string,int>(); int put=0;
        var town=new GameObject("Things").transform; town.SetParent(root,false);
        var lots=((JArray)world["lands"]).ToDictionary(l=>(string)l["name"]);
        foreach(var r in rows)
        {
            var kind=(string)r[1]; var at=new Vector2((float)r[4],(float)r[5]); var home=(string)r[6];
            var stand=new Vector3(at.x,At(at.x,at.y),at.y);
            if(models.TryGetValue(kind,out var model))
            {
                var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Village+model+".prefab"),town);
                g.transform.position=stand; put++;
                if(lots.TryGetValue(home,out var l)) { var way=new Vector3((float)l["gateX"]-at.x,0,(float)l["gateZ"]-at.y); if(way!=Vector3.zero) g.transform.rotation=Quaternion.LookRotation(-way); }
                if(!g.GetComponentInChildren<Collider>() && home!="") { var b=g.AddComponent<BoxCollider>(); b.center=Vector3.up*1.5f; b.size=new Vector3(6,3,5); }
            }
            else if(lots.ContainsKey(home)) { Solid(town,kind,stand+Vector3.up*2,new Vector3(9,4,8),wall); none[kind]=none.GetValueOrDefault(kind)+1; }
            else if(!kind.Contains("Ялина") && kind is not ("Дуб" or "Береза" or "Липа" or "Декоративний кущ" or "Річковий камінь" or "Валун" or "Пень")) none[kind]=none.GetValueOrDefault(kind)+1;
        }
        Debug.Log($"LAND things with a model {put}; kinds without one {none.Count}, pieces {none.Values.Sum()}: {string.Join(", ",none.OrderByDescending(k=>k.Value).Take(20).Select(k=>k.Key+" "+k.Value))}");

        // Trees: a trunk for the bake everywhere, the picture only around the places we look from.
        var views=Views(world);
        var kinds=world["kinds"].Select(k=>(string)k).ToArray();
        var trunks=new GameObject("Trunks for the bake").transform; int trees=0, seen=0;
        var grove=new GameObject("Trees near the views").transform; grove.SetParent(root,false);
        using(var f=new BinaryReader(File.OpenRead(Plan+"woods.bytes")))
        {
            f.ReadBytes(4); int all=(int)f.ReadUInt32(); f.ReadUInt32(); f.ReadSingle();
            float off=0;
            for(int i=0;i<all;i++)
            {
                int k=f.ReadByte(); var at=new Vector3(f.ReadSingle(),f.ReadSingle(),f.ReadSingle()); float size=f.ReadSingle(), turn=f.ReadSingle();
                off=Mathf.Max(off,Mathf.Abs(at.y-At(at.x,at.z)));
                if(k<5) { var g=new GameObject("t"); g.transform.SetParent(trunks,false); g.transform.position=at; var c=g.AddComponent<CapsuleCollider>(); c.radius=.27f; c.height=3; c.center=Vector3.up*1.4f; trees++; }
                if(!views.Exists(v=>new Vector2(at.x-v.eye.x,at.z-v.eye.z).sqrMagnitude<(k<5?150*150:50*50))) continue;
                var p=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Village+kinds[k]+".prefab"),grove);
                p.transform.SetPositionAndRotation(at,Quaternion.Euler(0,turn*(Mathf.Abs(turn)<7?Mathf.Rad2Deg:1),0)); p.transform.localScale*=size; seen++;
            }
            Debug.Log($"LAND trees {trees} of {all}, shown {seen}, farthest from the ground {off:0.00} m");
        }
        Physics.SyncTransforms();
        var surface=root.gameObject.AddComponent<NavMeshSurface>();
        surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders; surface.collectObjects=CollectObjects.All; surface.overrideVoxelSize=true; surface.voxelSize=.16f; surface.overrideTileSize=true; surface.tileSize=256;
        var watch=System.Diagnostics.Stopwatch.StartNew();
        surface.BuildNavMesh();
        AssetDatabase.CreateAsset(surface.navMeshData,Dir+"Nav.asset");
        Object.DestroyImmediate(trunks.gameObject);
        Debug.Log($"LAND nav {watch.Elapsed.TotalSeconds:0} s, triangles {NavMesh.CalculateTriangulation().indices.Length/3}, file {new FileInfo(Dir+"Nav.asset").Length>>20} MB, walls in water {walls}");
        Ways(world,ways);
        EditorSceneManager.SaveScene(scene,Dir+"Land47.unity"); AssetDatabase.SaveAssets();
        Look(views);
        Debug.Log($"LAND done in {clock.Elapsed.TotalSeconds:0} s");
    }

    // A long way may fail only because the search gives up. So every road is walked in pieces, and what hangs together is counted.
    public static void Reach()
    {
        EditorSceneManager.OpenScene(Dir+"Land47.unity");
        var world=JObject.Parse(File.ReadAllText(Plan+"world.json"));
        var path=new NavMeshPath(); var up=Enumerable.Range(0,25).ToArray();
        int Top(int i) { while(up[i]!=i) i=up[i]; return i; }
        Vector2 Zone(int i)=>new((float)world["zones"][i]["x"]-1000,1000-(float)world["zones"][i]["y"]);
        bool Go(Vector2 a,Vector2 b)
        {
            bool On(Vector2 p,out Vector3 at) { bool ok=NavMesh.SamplePosition(new Vector3(p.x,1,p.y),out var hit,12,NavMesh.AllAreas); at=hit.position; return ok; }
            return On(a,out var x) && On(b,out var y) && NavMesh.CalculatePath(x,y,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete;
        }
        foreach(var r in world["roads"])
        {
            int a=(int)r["a"], b=(int)r["b"]; Vector2 p=Zone(a), q=Zone(b); int bad=0;
            for(int i=0;i<4;i++) if(!Go(Vector2.Lerp(p,q,i/4f),Vector2.Lerp(p,q,(i+1)/4f)) || !Go(Vector2.Lerp(p,q,(i+1)/4f),Vector2.Lerp(p,q,i/4f))) bad++;
            if(bad==0) up[Top(a)]=Top(b); else Debug.Log($"LAND road {r["id"]} ({r["crossing"]}) broken pieces {bad} of 4");
        }
        Debug.Log("LAND zones joined with the fair by roads: "+Enumerable.Range(0,25).Count(i=>Top(i)==Top(13))+" of 25");
        int near=0, all=0;
        foreach(var l in world["lands"]) { all++; var g=new Vector2((float)l["gateX"],(float)l["gateZ"]); int z=Enumerable.Range(0,25).OrderBy(i=>(Zone(i)-g).sqrMagnitude).First(); if(Top(z)==Top(13) && Go(g,Zone(z)) && Go(Zone(z),g)) near++; }
        Debug.Log($"LAND lots from which the fair is reached by pieces and back: {near} of {all}");
    }

    static List<(string name,Vector3 eye,Vector3 to)> Views(JObject world)
    {
        Vector3 Eye(float x,float z)=>new(x,Mathf.Max(0,At(x,z))+1.7f,z);
        Vector3 To(float x,float z)=>new(x,Mathf.Max(0,At(x,z))+1.5f,z);
        return new(){("1-putyvl",Eye(-6,770),To(6,840)),("2-bridge",Eye(-240,802),To(-180,800)),("3-fair",Eye(395,-30),To(402,30)),("4-forest",Eye(-800,770),To(-790,830)),("5-sich",Eye(400,-430),To(405,-370))};
    }

    static void Ways(JObject world,List<(string kind,Vector2 at,string road)> crossings)
    {
        var path=new NavMeshPath();
        bool On(Vector2 p,out Vector3 at) { bool ok=NavMesh.SamplePosition(new Vector3(p.x,Mathf.Max(0,At(p.x,p.y)),p.y),out var hit,3,NavMesh.AllAreas); at=hit.position; return ok; }
        float Length() { float s=0; for(int i=1;i<path.corners.Length;i++) s+=Vector3.Distance(path.corners[i-1],path.corners[i]); return s; }
        On(new Vector2(400,0),out var fair);
        var groups=new SortedDictionary<string,(int all,int there,int back,int ground)>(); var lengths=new List<float>(); var bad=new List<string>();
        foreach(var l in world["lands"])
        {
            var name=(string)l["name"]; var side=name.Split('-')[0];
            groups.TryGetValue(side,out var g); g.all++;
            if(On(new Vector2((float)l["gateX"],(float)l["gateZ"]),out var gate))
            {
                g.ground++;
                NavMesh.CalculatePath(gate,fair,NavMesh.AllAreas,path); if(path.status==NavMeshPathStatus.PathComplete) { g.there++; lengths.Add(Length()); } else bad.Add(name);
                NavMesh.CalculatePath(fair,gate,NavMesh.AllAreas,path); if(path.status==NavMeshPathStatus.PathComplete) g.back++;
            }
            else bad.Add(name+" (no ground)");
            groups[side]=g;
        }
        lengths.Sort();
        foreach(var g in groups) Debug.Log($"LAND ways {g.Key}: lots {g.Value.all}, ground at the gate {g.Value.ground}, home to the fair {g.Value.there}, back {g.Value.back}");
        if(lengths.Count>0) Debug.Log($"LAND length to the fair median {lengths[lengths.Count/2]:0} m, p95 {lengths[(int)(lengths.Count*.95f)]:0} m, at 4 m/s {lengths[lengths.Count/2]/4:0} s");
        Debug.Log("LAND no way from: "+string.Join(", ",bad.Take(25))+(bad.Count>25?" ...":""));
        foreach(var c in crossings)
        {
            var p=c.road.TrimStart('r').Split('-'); bool along=int.Parse(p[1])==int.Parse(p[0])+1; var d=along?Vector2.right:Vector2.up;
            bool a=On(c.at-d*70,out var from), b=On(c.at+d*70,out var to);
            string say="no ground beside";
            if(a && b) { NavMesh.CalculatePath(from,to,NavMesh.AllAreas,path); say=path.status+" "+Length().ToString("0")+" m"; }
            float wide=On(c.at,out var mid) && NavMesh.FindClosestEdge(mid,out var edge,NavMesh.AllAreas)?edge.distance:-1;
            Debug.Log($"LAND crossing {c.kind} {c.road}: {say}, free to the side {wide:0.0} m, a cart needs 1.0");
        }
        foreach(var z in world["zones"]) { bool on=On(new Vector2((float)z["x"]-1000,1000-(float)z["y"]),out var at); if(on) NavMesh.CalculatePath(at,fair,NavMesh.AllAreas,path); if(!on || path.status!=NavMeshPathStatus.PathComplete) Debug.Log($"LAND zone without a way to the fair: {z["name"]} {(on?path.status.ToString():"no ground")}"); }
        float steep=0; foreach(var l in world["lands"]) { float x=(float)l["x"], z=(float)l["z"], hx=(float)l["hx"], hz=(float)l["hz"]; var c=new[]{At(x-hx,z-hz),At(x+hx,z-hz),At(x-hx,z+hz),At(x+hx,z+hz)}; steep=Mathf.Max(steep,c.Max()-c.Min()); }
        Debug.Log($"LAND worst height difference inside a lot {steep:0.00} m");
    }

    static void Look(List<(string name,Vector3 eye,Vector3 to)> views)
    {
        var cam=Camera.main; cam.fieldOfView=60; cam.farClipPlane=900;
        RenderSettings.fog=true; RenderSettings.fogMode=FogMode.Linear; RenderSettings.fogStartDistance=45; RenderSettings.fogEndDistance=330; RenderSettings.fogColor=new Color(.74f,.85f,.91f);
        var rt=new RenderTexture(1600,900,24); var flat=new Texture2D(1600,900,TextureFormat.RGB24,false);
        foreach(var v in views)
        {
            cam.transform.position=v.eye; cam.transform.LookAt(v.to); cam.targetTexture=rt; cam.Render(); RenderTexture.active=rt; flat.ReadPixels(new Rect(0,0,1600,900),0,0); flat.Apply();
            File.WriteAllBytes(Shots+v.name+".png",flat.EncodeToPNG()); Debug.Log("LAND picture "+v.name);
        }
        cam.targetTexture=null; RenderTexture.active=null;
    }
}
