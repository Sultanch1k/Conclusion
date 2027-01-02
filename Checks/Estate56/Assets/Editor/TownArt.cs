// Block 32: the town over the river, its castle, its people and two more lots. CHECK COPY only.
// -executeMethod FolkArt.TownBuild (models, looks, prefabs), then FolkArt.TownScene (ground, walls, houses, people, navigation of MainWorld).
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
    static Dictionary<string,MeshRenderer> Kit(string fbx)=>AssetDatabase.LoadAssetAtPath<GameObject>(fbx).GetComponentsInChildren<MeshRenderer>(true).ToDictionary(r=>r.name);
    static MeshRenderer Whole(string name,Transform parent)
    {
        var src=kit[name];
        return Cut(src.GetComponent<MeshFilter>().sharedMesh,src.sharedMaterials.Select(m=>Paint(m.name.Split(' ')[0])).ToArray(),m=>false,false,parent,name,src);
    }
    static void Steps(GameObject on,float near,float gone,params string[] parts)
    {
        var a=parts.Select(p=>(Renderer)Whole(p,on.transform)).ToArray();
        var b=parts.Where(p=>kit.ContainsKey(p+"_far")).Select(p=>(Renderer)Whole(p+"_far",on.transform)).ToArray();
        if(b.Length<a.Length) return;
        var lod=on.AddComponent<LODGroup>();
        lod.SetLODs(new[]{new LOD(near,a),new LOD(gone,b)});
        lod.RecalculateBounds();
    }
    // The same room, doors and walls as the house of the hamlet, in logs and under shingles.
    static void TownHouse()=>Room("HouseTown","Town_");
    // The crown is the roof and the porch, when they are not of the same kind as the walls.
    static void Room(string name,string part,string crown=null,float top=0)
    {
        var root=new GameObject(name);
        var h=root.AddComponent<House>();
        root.AddComponent<NavMeshModifier>().ignoreFromBuild=true;
        Transform Empty(string n,Transform parent) { var t=new GameObject(n).transform; t.SetParent(parent,false); return t; }
        var shell=Empty("Shell",root.transform);
        shell.localRotation=Quaternion.Euler(0,180,0);
        Transform Side(string n) { var t=Empty(n,shell); Steps(t.gameObject,.24f,.012f,n); return t; }
        var town=kit;
        kit=Kit(Village+"House.fbx");
        Whole("House_Floor",shell);
        var hinge=Empty("Hinge",shell);
        hinge.localPosition=new Vector3(.62f,0,2.80f);
        Whole("House_Door",hinge);
        h.door=hinge;
        kit=town;
        crown??=part;
        if(top>0) h.top=top;
        h.cover=new[]{Side(crown+"Roof").gameObject,Side(crown+"Porch").gameObject};
        var names=new[]{"Front","Back","Left","Right"};
        h.walls=names.Select(n=>Side(part+n)).ToArray();
        h.stubs=names.Select(n=>Side(part+n+"Low")).ToArray();
        if(h.walls[2].GetComponentInChildren<Renderer>().bounds.center.x>0) { (h.walls[2],h.walls[3])=(h.walls[3],h.walls[2]); (h.stubs[2],h.stubs[3])=(h.stubs[3],h.stubs[2]); }
        foreach(var w in h.walls) Debug.Log("ART wall "+w.name+" "+w.GetComponentInChildren<Renderer>().bounds);
        foreach(var s in h.stubs) s.gameObject.SetActive(false);
        Debug.Log("ART roof "+h.cover[0].GetComponentInChildren<Renderer>().bounds+" door "+hinge.GetComponentInChildren<Renderer>().bounds);
        PrefabUtility.SaveAsPrefabAsset(root,Yard+name+".prefab");
        Object.DestroyImmediate(root);
    }
    // A building with a room above the head of whoever walks through it.
    static void Raised(string name,string low,string high,float near,float gone,params (Vector3 at,Vector3 size)[] solid)
    {
        var root=new GameObject(name);
        var shell=new GameObject("Shell").transform;
        shell.SetParent(root.transform,false);
        shell.localRotation=Quaternion.Euler(0,180,0);
        Renderer a=Whole(low,shell), b=Whole(high,shell), c=Whole(low+"_far",shell), d=Whole(high+"_far",shell);
        var lod=root.AddComponent<LODGroup>();
        lod.SetLODs(new[]{new LOD(near,new[]{a,b}),new LOD(gone,new[]{c,d})});
        lod.RecalculateBounds();
        var s=root.AddComponent<Shelter>();
        s.cover=new[]{b,d};
        s.crown=b.bounds;
        foreach(var (at,size) in solid) { var x=root.AddComponent<BoxCollider>(); x.center=at; x.size=size; }
        PrefabUtility.SaveAsPrefabAsset(root,Yard+name+".prefab");
        Object.DestroyImmediate(root);
        Debug.Log($"ART raised {name} {s==null}");
    }

    public static void TownBuild()
    {
        var mi=Import(Source+"Town.fbx",Yard+"Town.fbx");
        mi.animationType=ModelImporterAnimationType.None;
        mi.importNormals=ModelImporterNormals.Import;
        mi.importTangents=ModelImporterTangents.None;
        mi.importCameras=mi.importLights=false;
        mi.isReadable=true;
        mi.SaveAndReimport();
        Homestead.Colors(Source+"town.json");
        kit=Kit(Yard+"Town.fbx");
        Debug.Log("ART kit "+string.Join(" ",kit.Keys));
        (Vector3,Vector3) B(float x,float y,float z,float w,float h,float d)=>(new Vector3(x,y,z),new Vector3(w,h,d));
        TownHouse();
        var posts=new List<(Vector3,Vector3)>();
        foreach(float x in new[]{-3.25f,-1.1f,1.1f,3.25f}) posts.Add(B(x,1.4f,-2.65f,.32f,2.8f,.32f));
        foreach(float x in new[]{-3.25f,3.25f}) posts.Add(B(x,1.4f,0,.32f,2.8f,.32f));
        posts.Add(B(0,1.4f,2.65f,6.8f,2.8f,.3f));
        Raised("TownHall","HallBase","HallTop",.20f,.008f,posts.ToArray());
        Raised("TownGate","GateBase","GateTop",.20f,.008f,B(-2.57f,1.7f,0,1.2f,3.4f,2.8f),B(2.57f,1.7f,0,1.2f,3.4f,2.8f),B(-1.8f,1.6f,2.1f,.14f,3.1f,1.7f),B(1.8f,1.6f,2.1f,.14f,3.1f,1.7f));
        Prop("Tower",.24f,.006f,B(0,1.8f,0,4.7f,3.6f,4.7f),B(0,5.9f,0,5.2f,4.8f,5.2f));
        Prop("Rampart",.14f,.008f,B(0,.2f,0,4,.9f,2.9f),B(0,.85f,0,4,.8f,1.7f),B(0,2.1f,0,4,2.4f,.34f));
        Prop("Palisade",.14f,.008f,B(0,1.3f,0,4,2.8f,.34f));
        Prop("PalisadeSlope",.14f,.008f);
        Edit("PalisadeSlope",g=>Solid(g,new Vector3(0,1.25f,0),new Vector3(4.6f,2.7f,.34f),Quaternion.Euler(0,0,-Mathf.Atan(.52f)*Mathf.Rad2Deg)));
        foreach(var n in new[]{"StallCloth","StallFood"}) Prop(n,.12f,.010f,B(0,.47f,-.28f,2.5f,.94f,.72f));
        Prop("TownWell",.12f,.010f,B(0,.52f,0,1.7f,1.04f,1.6f));
        // On market days two more stalls of each kind come and go, and the paths go round them.
        foreach(var n in new[]{"StallCloth","StallFood"})
        {
            var g=PrefabUtility.LoadPrefabContents(Yard+n+".prefab");
            g.name=n+"Fair";
            g.AddComponent<NavMeshModifier>().ignoreFromBuild=true;
            var o=g.AddComponent<NavMeshObstacle>();
            o.shape=NavMeshObstacleShape.Box; o.center=new Vector3(0,.47f,-.28f); o.size=new Vector3(2.4f,.94f,.62f); o.carving=true; o.carvingTimeToStationary=0;
            PrefabUtility.SaveAsPrefabAsset(g,Yard+n+"Fair.prefab");
            PrefabUtility.UnloadPrefabContents(g);
        }
        Looks();
        // Whoever builds on a lot over the river builds as people do there.
        var look=AssetDatabase.LoadAssetAtPath<GameObject>(Yard+"HouseTown.prefab");
        foreach(var id in AssetDatabase.FindAssets("t:FarmConfig"))
        {
            var c=AssetDatabase.LoadAssetAtPath<FarmConfig>(AssetDatabase.GUIDToAssetPath(id));
            // Saving writes every number of the code into the file, and from then on the code is not heard. So only when it is needed, and without the rules.
            foreach(var b in c.build.list) if(b.id=="House" && b.across!=look) { b.across=look; EditorUtility.SetDirty(c); Debug.LogWarning("ART take folk, camp, ranks and sides out of "+c.name+".asset again"); }
        }
        AssetDatabase.SaveAssets();
        Debug.Log("ART town built");
    }

    // The new ground: the same land with an even place for the town, the hill of the castle and two more lots.
    static void Reground(JObject world,Transform hamlet)
    {
        foreach(var n in new[]{"Chart.png","splat0.png","splat1.png"}) File.Copy(Plan+n,World+n,true);
        File.Copy(Plan+"woods.bytes",World+"Woods.bytes",true);
        AssetDatabase.Refresh();
        var land=host.land;
        var all=hamlet.Find("Big world").Cast<Transform>().Where(t=>!t.GetComponent<Terrain>()).SelectMany(t=>t.childCount>0?t.Cast<Transform>():new[]{t}).Concat(host.wild.Where(w=>w).Select(w=>w.transform)).Concat(host.sites.Where(s=>s && s.transform.position.x>100).Select(s=>s.transform)).Distinct().ToArray();
        var was=all.Select(t=>land.Height(t.position)).ToArray();
        var data=land.ground.terrainData;
        int size=data.heightmapResolution;
        var raw=File.ReadAllBytes(Plan+"height.raw");
        if(raw.Length!=size*size*2) throw new Exception("Another size of the land");
        var h=new float[size,size];
        for(int z=0;z<size;z++) for(int x=0;x<size;x++) h[z,x]=BitConverter.ToUInt16(raw,(z*size+x)*2)/65535f;
        data.SetHeights(0,0,h);
        EditorUtility.SetDirty(data);
        for(int i=0;i<all.Length;i++)
        {
            float by=land.Height(all[i].position)-was[i];
            if(Mathf.Abs(by)<.01f) continue;
            Debug.Log($"ART moved with the ground {all[i].parent.name}/{all[i].name} {all[i].position:F1} by {by:F2}");
            all[i].position+=Vector3.up*by;
        }

        static float F(JToken t,string k)=>(float)t[k];
        Side Of(JToken l)=>(bool?)l["crown"]==true?Side.Crown:Side.Host;
        var lots=world["lands"].ToArray();
        for(int i=0;i<land.lots.Length;i++) { if((string)lots[i]["name"]!=land.lots[i].name) throw new Exception("The lots have another order"); land.lots[i].side=Of(lots[i]); }
        foreach(var l in lots.Skip(land.lots.Length)) land.lots=land.lots.Append(new Lands.Lot{name=(string)l["name"],at=new Vector2(F(l,"x"),F(l,"z")),half=new Vector2(F(l,"hx"),F(l,"hz")),gate=new Vector2(F(l,"gateX"),F(l,"gateZ")),inward=new Vector2(F(l,"inX"),F(l,"inZ")),side=Of(l)}).ToArray();
        foreach(var l in land.lots) if(!land.places.Any(p=>p.name==l.name)) land.places=land.places.Append(new Lands.Place{name=l.name,at=l.at,radius=24}).ToArray();
        land.places=land.places.Where(p=>p.name!="Мостище").Append(new Lands.Place{name="Мостище",at=new Vector2(154,41),radius=30,chart=true,side=Side.Crown}).ToArray();
        foreach(var p in land.places) if(Array.Find(land.lots,l=>l.name==p.name) is {} own) p.side=own.side;
        EditorUtility.SetDirty(land);
        Debug.Log("ART lots "+string.Join(", ",land.lots.Select(l=>l.name+(l.side==Side.Crown?"*":""))));
    }

    public static void TownScene()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        host=Object.FindAnyObjectByType<HamletServer>();
        var world=JObject.Parse(File.ReadAllText(Plan+"world.json"));
        var hamlet=GameObject.Find("Sloboda 1648").transform;
        if(hamlet.Find("Mostyshche") is {} old) Object.DestroyImmediate(old.gameObject);
        host.sites=host.sites.Where(s=>s).ToArray();
        host.folk=host.folk.Where(n=>n).ToArray();
        host.watch=host.watch.Where(s=>s).ToArray();
        Reground(world,hamlet);
        var (_,pike,_)=Carried();
        at.Clear(); seats.Clear();
        place=new GameObject("Mostyshche").transform;
        place.SetParent(hamlet,false);
        spots=new GameObject("Spots").transform;
        spots.SetParent(place,false);
        new GameObject("People").transform.SetParent(place,false);
        var land=host.land;

        // ---------------------------------------------------------------- walls and gates
        var middle=new Vector2(154,41);
        float Out(Vector2 a,Vector2 b) { var d=(b-a).normalized; var o=new Vector2(-d.y,d.x); if(Vector2.Dot((a+b)/2-middle,o)<0) o=-o; return Mathf.Atan2(-o.x,-o.y)*Mathf.Rad2Deg; }
        void Row(string what,Vector2 a,Vector2 b,float yaw)
        {
            float length=(b-a).magnitude;
            int n=Mathf.Max(1,Mathf.RoundToInt(length/4));
            for(int i=0;i<n;i++)
            {
                var c=Vector2.Lerp(a,b,(i+.5f)/n);
                var g=Put(what,c.x,c.y,yaw);
                g.transform.localScale=new Vector3(length/n/4,1,1);
            }
        }
        Vector2 V(float x,float z)=>new(x,z);
        var walls=world["town"]["wall"].Select(p=>V((float)p[0],(float)p[1])).ToArray();
        Vector2 nw=walls[1], sw=walls[2], se=walls[3], ne=walls[4], north=walls[0];
        void Wall(Vector2 a,Vector2 b,Vector2? gate,string name)
        {
            float yaw=Out(a,b);
            var d=(b-a).normalized;
            if(gate is not {} g) { Row("Rampart",a-d*.5f,b+d*.5f,yaw); return; }
            var on=a+d*Vector2.Dot(g-a,d);
            Row("Rampart",a-d*.5f,on-d*3.1f,yaw); Row("Rampart",on+d*3.1f,b+d*.5f,yaw);
            Put("TownGate",on.x,on.y,yaw).name=name;
        }
        Wall(north,nw,null,null);
        Wall(nw,sw,V(135,43),"West gate");
        Wall(sw,se,V(150,23.2f),"South gate");
        Wall(se,ne,null,null);
        // The hill of the castle has a ring of its own, open to the town.
        var hill=V(173,55);
        const float R=9.95f;
        Vector2 On(float a,float r)=>hill+r*new Vector2(Mathf.Cos(a*Mathf.Deg2Rad),Mathf.Sin(a*Mathf.Deg2Rad));
        const int ring=15;
        for(int i=0;i<ring;i++)
        {
            float from=180+13+(360-26)*i/(float)ring, to=180+13+(360-26)*(i+1)/(float)ring;
            Row("Palisade",On(from,R),On(to,R),90-(from+to)/2+180);
        }
        void Climb(Vector2 foot)
        {
            var d=(foot-hill).normalized;
            Vector2 a=hill+d*R, b=foot;
            var g=Put("PalisadeSlope",0,0,Mathf.Atan2(-d.y,d.x)*Mathf.Rad2Deg);
            Vector3 p=Rest(a.x,a.y), q=Rest(b.x,b.y);
            g.transform.position=(p+q)/2;
            g.transform.localScale=new Vector3((b-a).magnitude/4,Mathf.Clamp((p.y-q.y)/(b-a).magnitude/.52f,.8f,1.2f),1);
            Debug.Log($"ART climb {(b-a).magnitude:F2} down {p.y-q.y:F2}");
        }
        Climb(north); Climb(ne);

        // ---------------------------------------------------------------- houses
        Home("Stall",139.8f,31,270,false,"HouseTown");
        Home("Reeve",140.8f,52.3f,0,true,"HouseTown");
        Home("Haiduks",150.2f,52.6f,0,false,"HouseTown");
        Home("Stores",160.2f,43.8f,0,true,"HouseTown");
        Home("Gunsmith",167,33.6f,90,false,"HouseTown");
        Home("Castle",174.6f,58,0,true,"HouseTown");
        var hall=Put("TownHall",151,43.7f,0).transform;
        Put("Tower",176,49.7f,0);

        // ---------------------------------------------------------------- the town hall: a table for the book, scales and sacks
        var desk=Put("ScribeTable",151-1.75f,43.7f+.55f,0).transform;
        Put("Stool",151-1.75f,43.7f+1.23f,0);
        Put("ScribeChest",151-.2f,43.7f+2.05f,0);
        By("Town table",Doing.Sit,desk,0,1.32f,180,Seat("Town chair",desk,0,.68f,180));
        By("Town book",Doing.Read,desk,0,1.32f,180,at["Town table"].rest);
        var bales=Put("Sacks",151+2.05f,43.7f+1.6f,180).transform;
        By("Town scales",Doing.Tend,bales,0,1.15f,180);
        By("Town scales Yan",Doing.Stand,bales,1.15f,1.1f,200);
        void Talk(string a,string b,float ax,float az,float bx,float bz)
        {
            float yaw=Mathf.Atan2(bx-ax,bz-az)*Mathf.Rad2Deg;
            var p=Spot(a,Doing.Talk,new Vector3(ax,0,az),yaw); var q=Spot(b,Doing.Talk,new Vector3(bx,0,bz),yaw+180);
            p.rest=q.transform; q.rest=p.transform;
        }
        Talk("Talk Pavlo","Talk Sydir",151.6f,39.4f,150.6f,39.0f);
        Talk("Talk Zosia","Talk Yurko",155.2f,37.9f,156.1f,37.4f);
        Talk("Talk Tomash","Talk Yan",157.2f,39.2f,158.2f,38.9f);

        // ---------------------------------------------------------------- the square
        Vector3 Behind(Transform stall,float x)=>stall.TransformPoint(new Vector3(x,0,.36f));
        void Sells(string name,Transform stall,float x) { var p=Behind(stall,x); Spot(name,Doing.Stand,p,stall.eulerAngles.y+180); }
        var cloth=Put("StallCloth",146.2f,32.2f,270).transform;
        var food=Put("StallFood",146.2f,35.8f,270).transform;
        Sells("Stall Tomash",cloth,.1f); Sells("Stall Zosia",food,.55f);
        var well=Put("TownWell",157.4f,35.4f,0).transform;
        By("Well Yan",Doing.Tend,well,0,-1.3f,0); By("Well Zosia",Doing.Tend,well,0,1.3f,180); By("Well Yurko",Doing.Tend,well,-.5f,-1.3f,8);
        Transform Log(float x,float z,float yaw)=>Lean(Put("LogSeat",x,z,yaw),.9f,.2f);
        void Sits(string name,Transform log,float x) { var s=Seat(name+" seat",log,x,0,180); Spot(name,Doing.Sit,s.position+s.forward*.72f,s.eulerAngles.y,s); }
        var a1=Log(143.6f,38.9f,0); var a2=Log(160.6f,34.4f,270); 
        Sits("Rest Sydir",a1,-.5f); Sits("Rest Yan",a1,.5f); Sits("Rest Yurko",a2,-.5f);
        Bench("Seat of the town 1",a2,.5f,0,180,.72f);
        void Lantern(float x,float z,float tx,float tz)=>Put("Lantern",x,z,Mathf.Atan2(-(tz-z),tx-x)*Mathf.Rad2Deg);
        Lantern(147.0f,40.1f,151,40); Lantern(148.0f,27.4f,150,27); Lantern(138.6f,40.0f,138.6f,43); Lantern(155.6f,33.2f,157.4f,35.4f); Lantern(162.4f,52.6f,163.4f,55); Lantern(170.6f,52.4f,172,54); Lantern(145.2f,48.2f,146,44);

        // ---------------------------------------------------------------- the smithy of the gunsmiths
        var forge=Put("Smithy",160,29,90).transform;
        var anvil=By("Town anvil",Doing.Forge,forge,-.02f,.49f,180);
        By("Town trough",Doing.Tend,forge,1.72f,-1.55f,0);
        var rack=Put("ArmsRack",165.4f,28.2f,270).transform;
        By("Gun rack",Doing.Tend,rack,0,-.95f,0);
        Spot("Gunner yard",Doing.Stand,new Vector3(161.2f,0,33.2f),300);
        Put("Barrels",163.2f,39.4f,180);

        // ---------------------------------------------------------------- the store yard and the castle
        var grain=Put("Sacks",164.9f,41.6f,0).transform;
        By("Store sacks",Doing.Tend,grain,-.35f,-1f,0);
        Spot("Stores yard",Doing.Stand,new Vector3(160.4f,0,38.9f),200);
        var kegs=Lean(Put("Kegs",171.6f,47.5f,180),.7f,.3f);
        By("Castle kegs",Doing.Tend,kegs,0,-1f,0);
        var arms=Lean(Put("ArmsRack",168.2f,48.9f,220),.8f,.3f);
        By("Castle rack",Doing.Tend,arms,0,-.95f,0);
        var table=Put("Feast",167.0f,58.6f,90).transform;
        void Guest(string name,float x,float side,Doing act) { var s=Seat(name+" seat",table,x,.72f*side,side>0?180:0); By(name,act,table,x,1.36f*side,side>0?180:0,s); }
        Guest("Castle meal 1",-.55f,-1,Doing.Dine); Guest("Castle meal 2",.55f,-1,Doing.Dine); Guest("Castle rest 1",-.55f,1,Doing.Sit); Guest("Castle rest 2",.55f,1,Doing.Sit);
        Spot("Castle yard",Doing.Stand,new Vector3(170.4f,0,53.6f),250);
        Spot("Castle look",Doing.Stand,new Vector3(166.2f,0,54.0f),265);
        // By day the gates of the town are kept, by night the gate of the castle.
        Spot("Castle gate 1",Doing.Stand,new Vector3(162.6f,0,53.4f),268); Spot("Castle gate 2",Doing.Stand,new Vector3(162.6f,0,56.7f),268);
        Spot("South gate",Doing.Stand,new Vector3(152.3f,0,20.6f),180); Spot("West gate look",Doing.Stand,new Vector3(137.4f,0,45.6f),260);
        var road=new[]{Spot("Town road 1",Doing.Stand,new Vector3(132.4f,0,45.7f),272),Spot("Town road 2",Doing.Stand,new Vector3(132.4f,0,40.3f),272)};
        host.townRoad=road;

        // Yards.
        Spot("Reeve yard",Doing.Stand,new Vector3(144.6f,0,47.4f),160);
        Spot("Stall yard",Doing.Stand,new Vector3(143.9f,0,28.6f),75);
        Fence(136.9f,36.6f,136.9f,39.4f);

        // ---------------------------------------------------------------- market days
        var fair=new GameObject("Fair").transform;
        fair.SetParent(place,false);
        fair.position=Rest(150.5f,32);
        var gone=new List<GameObject>();
        Transform Comes(string what,float x,float z,float yaw) { var g=Put(what,x,z,yaw,1,fair); gone.Add(g); return g.transform; }
        Sells("Fair Hnat",Comes("StallFoodFair",146.2f,28.6f,270),.55f);
        Sells("Fair Panas",Comes("StallClothFair",153.9f,28.6f,90),-.1f);
        Sells("Fair Nastia",Comes("StallClothFair",153.9f,32.2f,90),.1f);
        Sells("Fair Dorosh",Comes("StallFoodFair",153.9f,35.8f,90),.55f);
        var cart=Lean(Put("WagonOpen",142.6f,26.2f,4,1,fair),1.1f,.85f);
        cart.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild=true;
        gone.Add(cart.gameObject);

        // ---------------------------------------------------------------- people
        var people=new List<Neighbour>
        {
            Person("Павло Загорський","урядник","Folk_Steward",false,"Castle",(6.4f,"Castle yard"),(7.6f,"Castle table 1"),(9,"Castle look|Castle yard"),(11.4f,"Talk Pavlo"),(12.9f,"Castle table 1"),(14,"Castle look"),(16.5f,"Castle yard"),(18.6f,"Castle hearth"),(21.7f,"Castle bed 1")),
            Person("Сидір","війт","Folk_Reeve",false,"Reeve",(6.3f,"Reeve yard"),(7.5f,"Town book"),(9.4f,"Town table"),(11.4f,"Talk Sydir"),(12.7f,"Reeve table 1"),(13.7f,"Town scales|Town table"),(16,"Town table"),(18.3f,"Rest Sydir"),(21.3f,"Reeve bed 1")),
            Person("Ян Сосна","шафар","Folk_Stores",false,"Stores",(6,"Well Yan"),(7.1f,"Store sacks"),(10.4f,"Castle kegs"),(12.3f,"Stores table 1"),(13.4f,"Town scales Yan|Store sacks"),(16.2f,"Castle kegs"),(18,"Talk Yan"),(19.3f,"Rest Yan"),(21.8f,"Stores bed 1")),
            Person("Томаш","крамар","Folk_Trader",false,"Stall",(5.9f,"Stall yard"),(7,"Stall Tomash"),(12.2f,"Stall table 1"),(13,"Stall Tomash"),(18,"Talk Tomash"),(19.4f,"Stall table 1"),(21.4f,"Stall bed 1")),
            Person("Зося","крамарка","Folk_TraderWife",true,"Stall",(6.2f,"Well Zosia"),(7.4f,"Stall hearth"),(9.2f,"Stall Zosia"),(12.2f,"Stall table 2"),(13.2f,"Stall Zosia"),(16.9f,"Talk Zosia"),(18.4f,"Stall hearth"),(21,"Stall bed 2")),
            Person("Мартин","зброяр","Folk_Gunner",false,"Gunsmith",(5.9f,"Gunner yard"),(7,"Town anvil"),(12.1f,"Gunsmith table 1"),(13.1f,"Town anvil"),(17.8f,"Gunner yard"),(19,"Gunsmith table 1"),(21,"Gunsmith bed 1")),
            Person("Юрко","учень зброяра","Folk_GunnerBoy",false,"Gunsmith",(6.5f,"Well Yurko"),(7.5f,"Town trough"),(10,"Gun rack"),(12.1f,"Gunsmith table 2"),(13.2f,"Town trough|Gun rack"),(16.4f,"Talk Yurko"),(18.3f,"Rest Yurko"),(21.5f,"Gunsmith bed 2")),
            Person("Стефан","десятник гайдуків","Folk_Haiduk1",false,"Haiduks",(6,"Town road 1"),(18,"Castle meal 1"),(19.3f,"Castle rest 1"),(22,"Haiduks bed 1")),
            Person("Міхал","гайдук","Folk_Haiduk2",false,"Haiduks",(6,"South gate"),(12,"West gate look|South gate"),(18.1f,"Castle meal 2"),(19.4f,"Castle rest 2"),(21.8f,"Haiduks bed 2")),
            Person("Лесько","гайдук","Folk_Haiduk3",false,"Haiduks",(6.4f,"Castle meal 1"),(7.3f,"Haiduks bed 1"),(13.8f,"Haiduks table 1"),(15,"Castle rack"),(17.3f,"Castle gate 1")),
            Person("Андрій","гайдук","Folk_Haiduk4",false,"Haiduks",(6.4f,"Castle meal 2"),(7.2f,"Haiduks bed 2"),(13.9f,"Haiduks table 2"),(15.2f,"Castle rest 2"),(17.3f,"Castle gate 2")),
            Guestly("Панас","гончар","Folk_Potter",false,"Fair Panas","Potter"),
            Guestly("Дорош","пасічник","Folk_Beekeeper",false,"Fair Dorosh","Beekeeper"),
            Guestly("Настя","ткаля","Folk_Weaver",true,"Fair Nastia","Weaver"),
            Guestly("Гнат","чумак","Folk_Carter",false,"Fair Hnat","Carter")
        };
        Neighbour Guestly(string name,string craft,string look,bool feminine,string spot,string home)
        {
            var n=Person(name,craft,look,feminine,home,(6,spot),(12,spot),(18,spot));
            n.passing=true;
            gone.Add(n.gameObject);
            return n;
        }
        foreach(var n in people)
        {
            bool haiduk=n.home=="Haiduks";
            if(haiduk) n.tools=new[]{pike}; else if(n.home!="Gunsmith") n.tools=Array.Empty<Grip>();
            // Two of them go where the patrol is sent, one by day and one by night.
            if(n.called=="Стефан") { n.beat=2; n.day[0].duty=true; }
            if(n.called=="Андрій") { n.beat=3; n.day[^1].duty=true; }
            EditorUtility.SetDirty(n);
            PrefabUtility.RecordPrefabInstancePropertyModifications(n);
        }
        host.folk=host.folk.Concat(people).ToArray();
        var fire=forge.GetComponent<Lamp>();
        fire.master=anvil;
        fire.keeper=people.Find(n=>n.called=="Мартин");
        var days=fair.gameObject.AddComponent<Fairground>();
        days.host=host;
        days.things=gone.ToArray();
        host.sites=host.sites.Concat(seats).ToArray();
        host.town=Rect.MinMaxRect(133,21,186,69);
        // Whoever belongs to this side arrives on the square, before the town hall.
        host.square=new GameObject("Arrival").transform;
        host.square.SetParent(place,false);
        host.square.SetPositionAndRotation(Rest(150,30.5f),Quaternion.identity);
        // The men of the other side wear their signs in the same way.
        host.badges=host.badges.Where(b=>b.rank is not ("Sergeant" or "Councillor" or "Aide")).ToArray();
        foreach(var (rank,like) in new[]{("Sergeant","Otaman"),("Councillor","Penman"),("Aide","Steward")}) { var b=Array.Find(host.badges,x=>x.rank==like); b.rank=rank; host.badges=host.badges.Append(b).ToArray(); }

        // ---------------------------------------------------------------- the new lots
        var posts=new GameObject("Lots").transform;
        posts.SetParent(place,false);
        foreach(var l in land.lots.Skip(8))
        {
            for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2) Put("LandPost",l.at.x+l.half.x*x,l.at.y+l.half.y*z,x*40+z*15,1,posts);
            Put("LandPost",l.gate.x+l.inward.y*2,l.gate.y-l.inward.x*2,0,1.25f,posts); Put("LandPost",l.gate.x-l.inward.y*2,l.gate.y+l.inward.x*2,0,1.25f,posts);
        }
        // The herds leave the town and the new lots to people.
        bool Taken(Vector2 p)=>host.town.xMin-10<p.x && p.x<host.town.xMax+10 && host.town.yMin-10<p.y && p.y<host.town.yMax+10 || land.lots.Skip(8).Any(l=>Mathf.Abs(p.x-l.at.x)<l.half.x+8 && Mathf.Abs(p.y-l.at.y)<l.half.y+8);
        foreach(var h in host.herds)
        {
            var kept=h.glades.Where(p=>!Taken(p)).ToArray();
            if(kept.Length<h.glades.Length) Debug.Log($"ART herd {h.id} gives up {string.Join(" ",h.glades.Where(Taken))}, has {kept.Length}");
            if(kept.Length<2) throw new Exception("A herd without a place");
            h.glades=kept;
        }
        foreach(var p in host.wild)
        {
            var here=new Vector2(p.transform.position.x,p.transform.position.z);
            if(!Taken(here)) continue;
            var herd=Array.Find(host.herds,h=>h.id==p.herd);
            if(herd==null) { Debug.Log($"ART ERROR {p.name} lives at {here}"); continue; }
            var to=herd.glades.OrderBy(q=>(q-here).sqrMagnitude).First()+new Vector2(Mathf.Sin(p.size*40),Mathf.Cos(p.size*40))*2.2f;
            Debug.Log($"ART {p.name} from {here} to {to}");
            p.transform.position=Rest(to.x,to.y);
            PrefabUtility.RecordPrefabInstancePropertyModifications(p.transform);
        }
        EditorUtility.SetDirty(host);

        Physics.SyncTransforms();
        foreach(var r in place.GetComponentsInChildren<House>()) foreach(var c in Physics.OverlapBox(r.transform.position+Vector3.up*1.6f,new Vector3(3.9f,1.2f,2.6f),r.transform.rotation).Where(c=>!c.transform.IsChildOf(place) && c is not TerrainCollider)) Debug.Log("ART in the way "+c.name+" "+c.bounds.center);
        foreach(var g in gone) g.SetActive(false);
        BuildWorld.Bake(hamlet,Object.FindAnyObjectByType<Forest>());
        foreach(var g in gone) g.SetActive(true);

        // Two of the patrol at the gate of every new lot, after all others.
        foreach(var l in land.lots.Skip((host.watch.Length-4)/2))
        {
            var inward=new Vector3(l.inward.x,0,l.inward.y); var side=new Vector3(l.inward.y,0,-l.inward.x)*2.9f;
            var gate=new Vector3(l.gate.x,0,l.gate.y)-inward*1.3f;
            for(int i=0;i<2;i++)
            {
                var p=land.Rest(gate+(i==0?side:-side));
                if(!NavMesh.SamplePosition(p,out var hit,1.2f,NavMesh.AllAreas)) throw new Exception("No ground for the patrol at "+l.name);
                host.watch=host.watch.Append(Spot($"{l.name} watch {i+1}",Doing.Stand,hit.position,Mathf.Atan2(-inward.x,-inward.z)*Mathf.Rad2Deg)).ToArray();
            }
        }
        EditorUtility.SetDirty(host);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"ART town {people.Count} people, all {host.folk.Length}, watch {host.watch.Length}, tris {place.GetComponentsInChildren<MeshFilter>().Where(m=>!m.name.EndsWith("_far")).Sum(m=>m.sharedMesh.triangles.Length/3)}");
        Reach();
        BuildWorld.Check();
    }
}
