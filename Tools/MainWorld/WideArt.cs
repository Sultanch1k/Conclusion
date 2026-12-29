// Block 41: the land four times larger. A fortress of the Tsardom in the north, the gate of the Khanate in the south, the Sich in the west, a cloister in the east,
// ruins, a mine and wild woods. CHECK COPY only. -executeMethod FolkArt.WideScene. It runs after CourtScene and may be run again: it takes away only what it has made itself.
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
    const string WideDir="Assets/Art/Village/Wide/", WideRoot="Lands beyond";

    // Simple solids of one colour each, joined into one mesh for every colour.
    sealed class Bricks
    {
        public readonly Transform root;
        readonly Dictionary<string,List<CombineInstance>> heap=new();
        readonly Dictionary<int,Mesh> cones=new();
        readonly List<Mesh> made=new();
        static Mesh cube;
        public Matrix4x4 at=Matrix4x4.identity;
        public Bricks(Transform parent) { root=parent; cube=Resources.GetBuiltinResource<Mesh>("Cube.fbx"); }
        void Add(string c,Mesh m,Matrix4x4 t) { if(!heap.TryGetValue(c,out var l)) heap[c]=l=new(); l.Add(new CombineInstance{mesh=m,transform=at*t}); }
        public void Box(string c,float x,float y,float z,float w,float h,float d,float yaw=0,float roll=0)=>Add(c,cube,Matrix4x4.TRS(new Vector3(x,y,z),Quaternion.Euler(0,yaw,roll),new Vector3(w,h,d)));
        // Turned on a wheel: pairs of radius and height from below, flat sides.
        public void Turned(string c,float x,float y,float z,int n,float yaw,params (float r,float h)[] line)
        {
            var v=new List<Vector3>(); var tri=new List<int>();
            for(int j=1;j<line.Length;j++) for(int i=0;i<n;i++)
            {
                Vector3 P(int k,(float r,float h) q) { float a=(k+.5f)/n*Mathf.PI*2; return new Vector3(Mathf.Sin(a)*q.r,q.h,Mathf.Cos(a)*q.r); }
                int b=v.Count;
                v.Add(P(i,line[j-1])); v.Add(P(i+1,line[j-1])); v.Add(P(i,line[j])); v.Add(P(i+1,line[j]));
                tri.AddRange(new[]{b,b+1,b+2,b+2,b+1,b+3});
            }
            var m=new Mesh(); m.SetVertices(v); m.SetTriangles(tri,0); m.RecalculateNormals(); made.Add(m);
            Add(c,m,Matrix4x4.TRS(new Vector3(x,y,z),Quaternion.Euler(0,yaw,0),Vector3.one));
        }
        public void Solid(float x,float y,float z,float w,float h,float d,float yaw=0)
        {
            var g=new GameObject("Solid").transform; g.SetParent(root,false);
            g.SetPositionAndRotation(at.MultiplyPoint3x4(new Vector3(x,y,z)),at.rotation*Quaternion.Euler(0,yaw,0));
            g.gameObject.AddComponent<BoxCollider>().size=new Vector3(w,h,d);
        }
        public void Finish(Func<Mesh,Mesh> keep,string name)
        {
            foreach(var (c,l) in heap)
            {
                var m=new Mesh{name=name+"_"+c,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
                m.CombineMeshes(l.ToArray()); m.RecalculateBounds();
                string at=WideDir+"Paint_"+c+".mat";
                var paint=AssetDatabase.LoadAssetAtPath<Material>(at);
                if(!paint) { paint=CourtKit.Paint(c,c is "D9A93C"?.5f:.05f); AssetDatabase.CreateAsset(paint,at); }
                CourtKit.Piece(root,m.name,keep(m),paint,Vector3.zero,Vector3.one).gameObject.isStatic=true;
            }
            foreach(var m in made) Object.DestroyImmediate(m);
        }
    }
    const string LogC="7A5234", LogD="5E3E28", Shingle="6B5A4C", PlankC="A07448", Lime="F1E8D6", Copper="4E8C78", GoldC="D9A93C", StoneC="B9AC92", StoneD="93866E", Felt="E9DDC4", RedC="A33B32", Slit="2B2622", BlueC="4A6E8C";

    static void On(Bricks b,float x,float z,float yaw)=>b.at=Matrix4x4.TRS(Rest(x,z),Quaternion.Euler(0,yaw,0),Vector3.one);
    // A log tower with a room that hangs over and a steep tent of a roof.
    static void LogTower(Bricks b,float x,float z,float h=6.4f)
    {
        On(b,x,z,0);
        for(int i=0;i<h/.5f;i++) b.Box(i%2==0?LogC:LogD,0,.25f+i*.5f,0,3.9f+(i%2)*.12f,.48f,3.9f+(i%2)*.12f);
        foreach(int s in new[]{-1,1}) foreach(int q in new[]{-1,1}) b.Box(LogD,s*1.95f,h/2,q*1.95f,.42f,h,.42f);
        b.Box(PlankC,0,h+.75f,0,5f,1.5f,5f); b.Box(LogD,0,h+.05f,0,5.2f,.18f,5.2f);
        foreach(int s in new[]{-1,1}) for(int i=-1;i<2;i++) { b.Box(Slit,i*1.4f,h+.8f,s*2.5f,.55f,.6f,.08f); b.Box(Slit,s*2.5f,h+.8f,i*1.4f,.08f,.6f,.55f); }
        b.Turned(Shingle,0,h+1.5f,0,4,0,(4.1f,-.15f),(2.1f,1.6f),(.35f,4.3f),(0,4.7f));
        b.Box(LogD,0,h+6.6f,0,.12f,1.2f,.12f); b.Box(GoldC,.25f,h+6.9f,0,.6f,.34f,.05f);
        b.Solid(0,h/2,0,4,h,4);
    }
    static void Cross(Bricks b,float x,float y,float z) { b.Box(GoldC,x,y+.55f,z,.1f,1.1f,.1f); b.Box(GoldC,x,y+.72f,z,.56f,.1f,.1f); b.Box(GoldC,x,y+.38f,z,.34f,.08f,.1f,0,18); }
    static void Onion(Bricks b,string c,float x,float y,float z,float r) { b.Turned(c,x,y,z,10,0,(r*.72f,0),(r*1.02f,r*.42f),(r*.98f,r*.78f),(r*.55f,r*1.3f),(r*.16f,r*1.75f),(0,r*2.05f)); Cross(b,x,y+r*1.95f,z); }
    static void Church(Bricks b,float x,float z,float yaw,bool stone)
    {
        On(b,x,z,yaw);
        string wall=stone?Lime:LogC, dark=stone?"D8CBB2":LogD, roof=stone?Copper:Shingle;
        float w=stone?6:5;
        b.Box(StoneD,0,.2f,0,w+.6f,.4f,w+3.6f);
        b.Box(wall,0,2.6f,0,w,4.6f,w); b.Box(wall,0,1.9f,-w/2-1.1f,w*.62f,3.4f,2.4f); b.Box(wall,0,1.9f,w/2+.9f,w*.62f,3.4f,2f);
        foreach(int s in new[]{-1,1}) { b.Box(dark,s*w/2,2.6f,-w/2,.4f,4.7f,.4f); b.Box(dark,s*w/2,2.6f,w/2,.4f,4.7f,.4f); b.Box(Slit,s*w/2,2.9f,0,.08f,1.5f,.6f); b.Box(GoldC,s*w/2,3.8f,0,.1f,.12f,.9f); }
        b.Box(LogD,0,1.35f,-w/2-2.32f,1.3f,2.1f,.1f); b.Box(GoldC,0,2.75f,-w/2-2.33f,.5f,.5f,.06f,0,45);
        b.Turned(roof,0,4.85f,0,4,0,(w*.78f,0),(w*.42f,1.5f),(w*.34f,1.6f)); b.Turned(roof,0,3.6f,-w/2-1.1f,4,0,(w*.5f,0),(.05f,1.3f)); b.Turned(roof,0,3.6f,w/2+.9f,4,0,(w*.5f,0),(.05f,1.3f));
        b.Turned(wall,0,6.2f,0,8,0,(w*.27f,0),(w*.27f,1.7f)); Onion(b,stone?GoldC:Copper,0,7.8f,0,w*.31f);
        if(stone) foreach(int s in new[]{-1,1}) { b.Turned(wall,s*w*.34f,5.4f,-w*.34f,8,0,(w*.13f,0),(w*.13f,1.3f)); Onion(b,Copper,s*w*.34f,6.6f,-w*.34f,w*.16f); }
        b.Solid(0,2.5f,0,w,5,w); b.Solid(0,1.9f,0,w*.62f,3.8f,w+4.2f);
    }
    static void StoneTower(Bricks b,float x,float z,float yaw,float h=6.6f)
    {
        On(b,x,z,yaw);
        b.Box(StoneD,0,.5f,0,4.7f,1,4.7f); b.Box(StoneC,0,h/2,0,4.2f,h,4.2f); b.Box(StoneD,0,h-.2f,0,4.7f,.35f,4.7f);
        for(int i=-2;i<=2;i+=2) foreach(int s in new[]{-1,1}) { b.Box(StoneC,i*1f,h+.45f,s*2.05f,.9f,.95f,.5f); b.Box(StoneC,s*2.05f,h+.45f,i*1f,.5f,.95f,.9f); }
        foreach(int s in new[]{-1,1}) { b.Box(Slit,0,h*.6f,s*2.11f,.3f,1.2f,.06f); b.Box(Slit,s*2.11f,h*.6f,0,.06f,1.2f,.3f); }
        for(int i=0;i<9;i++) b.Box(i%2==0?StoneD:"CBBFA6",-1.5f+i*37%31*.1f,.9f+i*.55f,-2.11f,.7f,.32f,.06f);
        b.Solid(0,h/2,0,4.4f,h,4.4f);
    }
    static void StoneRow(Bricks b,Vector2 from,Vector2 to,float h=4)
    {
        var d=to-from; float l=d.magnitude, yaw=Mathf.Atan2(-d.y,d.x)*Mathf.Rad2Deg; var c=(from+to)/2;
        On(b,c.x,c.y,yaw);
        b.Box(StoneD,0,.35f,0,l,.7f,1.9f); b.Box(StoneC,0,h/2,0,l,h,1.5f); b.Box(StoneD,0,h,0,l,.2f,1.8f);
        for(float x=-l/2+.8f;x<l/2-.3f;x+=1.7f) foreach(int s in new[]{-1,1}) b.Box(StoneC,x,h+.5f,s*.68f,.95f,.9f,.3f);
        for(int i=0;i<l*.8f;i++) foreach(int s in new[]{-1,1}) b.Box(i%3==0?"CBBFA6":StoneD,-l/2+.7f+i*1.23f%Mathf.Max(1,l-1.4f),.95f+i*47%23*.11f,s*.76f,.6f,.28f,.05f);
        b.Solid(0,h/2,0,l,h,1.7f);
    }
    static void Yurt(Bricks b,float x,float z,float yaw,float r,string band)
    {
        On(b,x,z,yaw);
        b.Turned(Felt,0,0,0,14,0,(r,0),(r,1.75f)); b.Turned(band,0,1.45f,0,14,0,(r+.03f,0),(r+.03f,.3f)); b.Turned("D9CBAA",0,1.75f,0,14,0,(r+.18f,-.06f),(r*.66f,.75f),(r*.2f,1.15f)); b.Turned(LogD,0,2.85f,0,8,0,(r*.22f,0),(r*.2f,.16f),(0,.18f));
        b.Box(LogD,0,.85f,-r-.02f,1.15f,1.7f,.14f); b.Box(band,0,.85f,-r-.08f,.86f,1.45f,.1f);
        b.Solid(0,1.2f,0,r*1.7f,2.4f,r*1.7f); b.Solid(0,1.2f,0,r*1.7f,2.4f,r*1.7f,45);
    }
    static void Minaret(Bricks b,float x,float z)
    {
        On(b,x,z,0);
        b.Box(StoneD,0,.6f,0,2.6f,1.2f,2.6f);
        b.Turned(Lime,0,1.2f,0,10,0,(1.05f,0),(.9f,8.6f)); b.Turned(StoneC,0,9.4f,0,10,0,(.9f,-.3f),(1.5f,.1f),(1.5f,.8f),(1.32f,.8f)); b.Turned(Lime,0,9.8f,0,10,0,(.72f,0),(.72f,1.9f)); b.Turned(BlueC,0,11.6f,0,10,0,(.95f,0),(.1f,2.7f),(0,2.8f));
        b.Box(GoldC,0,14.7f,0,.09f,.7f,.09f); b.Turned(GoldC,0,14.9f,0,6,0,(0,0),(.17f,.17f),(0,.34f));
        b.Solid(0,5,0,2.4f,10,2.4f);
    }

    // The place where a ruler receives people: a carpet, a canopy on posts, his seat. Local -z looks at whoever comes.
    static void Throne(Bricks b,Vector3 mid,float yaw,string cloth,string post,string trim,bool round)
    {
        b.at=Matrix4x4.TRS(mid,Quaternion.Euler(0,yaw,0),Vector3.one);
        b.Box(trim,0,.02f,-1.6f,3.1f,.05f,7.6f); b.Box(cloth,0,.035f,-1.6f,2.7f,.06f,7.5f);
        foreach(int s in new[]{-1,1}) foreach(int q in new[]{-1,1}) { b.Turned(post,s*2.9f,0,q*1.7f,8,0,(.24f,0),(.24f,.3f),(.14f,.36f),(.14f,3.1f),(.26f,3.35f)); b.Solid(s*2.9f,1.6f,q*1.7f,.35f,3.2f,.35f); }
        b.Box(trim,0,3.45f,0,6.5f,.22f,4.1f);
        if(round) { b.Turned(cloth,0,3.55f,0,16,0,(3.1f,0),(2.9f,.6f),(2.1f,1.4f),(.9f,1.95f),(0,2.1f)); b.Box(GoldC,0,6,0,.1f,.9f,.1f); b.Turned(GoldC,0,5.6f,0,8,0,(0,0),(.22f,.2f),(0,.42f)); }
        else { b.Turned(cloth,0,3.55f,0,4,0,(4.3f,0),(2.2f,1f),(.3f,2.5f),(0,2.6f)); b.Turned(GoldC,0,6.05f,0,8,0,(0,0),(.24f,.22f),(0,.5f)); }
        for(int i=-6;i<=6;i++) b.Box(i%2==0?cloth:trim,i*.49f,3.18f,-2.03f,.47f,.42f,.05f);
        foreach(int s in new[]{-1,1}) b.Box(cloth,s*2.35f,1.75f,1.75f,1.1f,3.1f,.08f);
        // The seat: as high as every bench, with a tall back.
        b.Box(post,0,.22f,1.05f,1.15f,.44f,.62f); b.Box(cloth,0,.45f,1.02f,.92f,.05f,.55f); b.Box(post,0,1.15f,1.42f,1.2f,2.1f,.16f); b.Box(cloth,0,1.15f,1.33f,.86f,1.35f,.05f); b.Box(GoldC,0,2.25f,1.42f,.5f,.36f,.12f,0,45);
        foreach(int s in new[]{-1,1}) { b.Box(post,s*.6f,.66f,1.05f,.13f,.1f,.62f); b.Box(GoldC,s*.56f,2.2f,1.42f,.16f,.22f,.18f); }
        b.Solid(0,1,1.5f,1.3f,2,.25f);
    }
    // What a ruler has on his head. Built around the head bone, so it goes with him.
    static void Cap(GameObject man,string name,Func<Mesh,Mesh> keep,Action<Bricks> shape)
    {
        var head=man.GetComponent<VillagerPose>().animator.GetBoneTransform(HumanBodyBones.Head);
        var hat=new GameObject(name).transform;
        hat.position=head.position+Vector3.up*.2f; hat.rotation=man.transform.rotation;
        var b=new Bricks(hat); shape(b); b.Finish(keep,name);
        foreach(Transform t in hat.GetComponentsInChildren<Transform>()) t.gameObject.isStatic=false;
        hat.SetParent(head,true);
    }

    static CharacterOutfit Wear(string name,string like,params (string on,string hex)[] dyes)
    {
        string path=Dir+"Outfits/"+name+".asset";
        var o=AssetDatabase.LoadAssetAtPath<CharacterOutfit>(path);
        if(!o) { AssetDatabase.CopyAsset(Dir+"Outfits/"+like+".asset",path); o=AssetDatabase.LoadAssetAtPath<CharacterOutfit>(path); }
        for(int i=0;i<o.dyes.Length;i++)
        {
            int k=Array.FindIndex(dyes,d=>d.on==o.dyes[i].surface.ToString());
            if(k<0) continue;
            string at=WideDir+"Cloth_"+dyes[k].hex+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(at);
            if(!m) { m=new Material(o.dyes[i].material); ColorUtility.TryParseHtmlString("#"+dyes[k].hex,out var c); m.SetColor("_BaseColor",c); AssetDatabase.CreateAsset(m,at); }
            o.dyes[i].material=m;
        }
        EditorUtility.SetDirty(o);
        return o;
    }

    // The ground, the paint, the trees and the chart of the larger land. Whatever stands on it goes up or down with it.
    static void Stretch(JObject world,Transform hamlet)
    {
        static float F(JToken t,string k)=>(float)t[k];
        var land=host.land;
        var root=hamlet.Find("Big world");
        Vector3[] stand; var movers=root.Cast<Transform>().Where(t=>!t.GetComponent<Terrain>()).SelectMany(t=>t.childCount>0?t.Cast<Transform>():new[]{t}).Concat(host.wild.Where(w=>w).Select(w=>w.transform)).Concat(host.sites.Where(s=>s).Select(s=>s.transform)).Distinct().ToArray();
        stand=movers.Select(t=>t.position).ToArray();
        var was=stand.Select(p=>land.Height(p)).ToArray();
        foreach(var n in new[]{"Chart.png","splat0.png","splat1.png"})
        {
            File.Copy(Plan+n,World+n,true);
            AssetDatabase.ImportAsset(World+n);
            var i=(TextureImporter)AssetImporter.GetAtPath(World+n);
            i.maxTextureSize=2048; i.SaveAndReimport();
        }
        File.Copy(Plan+"woods.bytes",World+"Woods.bytes",true);
        AssetDatabase.ImportAsset(World+"Woods.bytes");
        float half=F(world,"half"), full=2*(half+F(world,"rim")), low=F(world,"low"), high=F(world,"high");
        var data=land.ground.terrainData;
        int size=(int)world["heightSize"];
        var raw=File.ReadAllBytes(Plan+"height.raw");
        if(raw.Length!=size*size*2) throw new Exception("Another size of the land");
        data.heightmapResolution=size;
        data.size=new Vector3(full,high-low,full);
        var h=new float[size,size];
        for(int z=0;z<size;z++) for(int x=0;x<size;x++) h[z,x]=BitConverter.ToUInt16(raw,(z*size+x)*2)/65535f;
        data.SetHeights(0,0,h);
        EditorUtility.SetDirty(data);
        land.ground.transform.position=new Vector3(-full/2,low,-full/2);
        land.ground.materialTemplate.SetVector("_Land",new Vector4(-full/2,-full/2,full,16));
        EditorUtility.SetDirty(land.ground.materialTemplate);
        land.half=half; land.chartSize=2*half;
        Physics.SyncTransforms();
        int moved=0; float most=0;
        for(int i=0;i<movers.Length;i++)
        {
            float by=land.Height(stand[i])-was[i];
            if(Mathf.Abs(by)<.01f) continue;
            movers[i].position+=Vector3.up*by; moved++; if(Mathf.Abs(by)>Mathf.Abs(most)) most=by;
            PrefabUtility.RecordPrefabInstancePropertyModifications(movers[i]);
        }
        Debug.Log($"ART stretched to {full}, moved {moved}, most {most:F2}");
        // Block 42: the lots of the far countries and more of the near ones. The first ten were there before.
        const int Elder=10;
        var fresh=world["lands"].Skip(Elder).Select(l=>new Lands.Lot{name=(string)l["name"],at=new Vector2(F(l,"x"),F(l,"z")),half=new Vector2(F(l,"hx"),F(l,"hz")),gate=new Vector2(F(l,"gateX"),F(l,"gateZ")),inward=new Vector2(F(l,"inX"),F(l,"inZ")),side=Enum.Parse<Side>((string)l["side"])}).ToArray();
        land.lots=land.lots.Take(Elder).Concat(fresh).ToArray();
        land.places=land.places.Where(p=>fresh.All(l=>l.name!=p.name)).Concat(fresh.Select(l=>new Lands.Place{name=l.name,at=l.at,radius=24,side=l.side is Side.Tsar or Side.Khan?l.side:Side.Host})).ToArray();
        foreach(var p in world["places"])
        {
            string name=(string)p["name"];
            if(land.places.FirstOrDefault(q=>q.name==name) is {} known) { known.at=new Vector2(F(p,"x"),F(p,"z")); continue; }
            land.places=land.places.Append(new Lands.Place{name=name,at=new Vector2(F(p,"x"),F(p,"z")),radius=F(p,"r"),chart=(bool)p["chart"],side=Enum.TryParse<Side>((string)p["side"],out var s)?s:Side.Host}).ToArray();
        }
        EditorUtility.SetDirty(land);
        float reach=half-4;
        host.hunt.land=Rect.MinMaxRect(-reach,-reach,reach,reach);
        EditorUtility.SetDirty(host.hunt);
    }

    public static void WideScene()
    {
        Directory.CreateDirectory(WideDir); AssetDatabase.Refresh();
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        host=Object.FindAnyObjectByType<HamletServer>();
        var hamlet=GameObject.Find("Sloboda 1648").transform;
        if(hamlet.Find(WideRoot) is {} old) Object.DestroyImmediate(old.gameObject);
        host.sites=host.sites.Where(s=>s).ToArray(); host.folk=host.folk.Where(n=>n).ToArray();
        var world=JObject.Parse(File.ReadAllText(Plan+"world.json"));
        Stretch(world,hamlet);
        BuildWorld.Widen(world,hamlet.Find("Big world"),hamlet,host);
        var (_,pike,_)=Carried();
        at.Clear(); seats.Clear();
        var top=new GameObject(WideRoot).transform; top.SetParent(hamlet,false);
        const string book=WideDir+"WideMeshes.asset";
        var kept=AssetDatabase.LoadAllAssetsAtPath(book).OfType<Mesh>().ToDictionary(m=>m.name);
        bool first=kept.Count==0;
        Mesh Keep(Mesh m)
        {
            if(kept.TryGetValue(m.name,out var o)) { EditorUtility.CopySerialized(m,o); Object.DestroyImmediate(m); return o; }
            if(first) { AssetDatabase.CreateAsset(m,book); first=false; } else AssetDatabase.AddObjectToAsset(m,book);
            return m;
        }
        var folk=new List<Neighbour>();
        var armed=new HashSet<Neighbour>();
        var havens=new List<Rect>();

        // Walls of four sides with one gate. The rows are pieces of four metres.
        void Ring(JToken w,string what,Action<Vector2,Vector2> row,float half)
        {
            float x=(float)w["x"], z=(float)w["z"], hx=(float)w["hx"]-1, hz=(float)w["hz"]-1; var gate=new Vector2((float)w["gate"][0],(float)w["gate"][1]);
            var c=new[]{new Vector2(x-hx,z-hz),new Vector2(x+hx,z-hz),new Vector2(x+hx,z+hz),new Vector2(x-hx,z+hz)};
            for(int i=0;i<4;i++)
            {
                Vector2 a=c[i], b=c[(i+1)%4], d=(b-a).normalized; float on=Vector2.Dot(gate-a,d);
                if(Vector2.Distance(a+d*on,gate)<3) { row(a,a+d*(on-half)); row(a+d*(on+half),b); } else row(a,b);
            }
            havens.Add(Rect.MinMaxRect(x-hx-4,z-hz-4,x+hx+4,z+hz+4));
        }
        Action<Vector2,Vector2> Rows(string prefab,Vector2 middle)=>(a,b)=>
        {
            var d=(b-a).normalized; var o=new Vector2(-d.y,d.x); if(Vector2.Dot((a+b)/2-middle,o)<0) o=-o;
            int n=Mathf.Max(1,Mathf.RoundToInt((b-a).magnitude/4));
            for(int i=0;i<n;i++) { var p=Vector2.Lerp(a,b,(i+.5f)/n); var g=Put(prefab,p.x,p.y,Mathf.Atan2(-o.x,-o.y)*Mathf.Rad2Deg); g.transform.localScale=new Vector3((b-a).magnitude/n/4,1,1); }
        };
        // A house with a yard before the door, something to work at and a day for each of its people.
        void Live(JToken h,string look,string thing)
        {
            // Those who decide stand and look at the yard, everybody else has work for the hands.
            string id=(string)h[0]; float yaw=(string)h[3] switch{"E"=>270,"W"=>90,"N"=>180,_=>0};
            var t=Home(id,(float)h[1],(float)h[2],yaw,(id.Length&1)==0,look);
            Vector3 P(float x,float z)=>t.TransformPoint(new Vector3(x,0,z));
            Spot(id+" yard",Doing.Stand,P(1.9f,-5.2f),yaw+180); Spot(id+" yard 2",Doing.Stand,P(3.1f,-4.9f),yaw+200);
            var at0=P(-2.7f,-4.6f); var g=Put(thing,at0.x,at0.z,yaw).transform;
            if(id is "Voivode" or "OrBey" or "Kosh" or "Abbot" or "Prikaz" or "Customs") By(id+" work",Doing.Stand,g,0,-1.4f,180); else By(id+" work",Doing.Tend,g,0,-1.25f,0);
            var a=Spot(id+" talk",Doing.Talk,P(.6f,-6.6f),yaw+90); var b=Spot(id+" talk 2",Doing.Talk,P(1.6f,-6.6f),yaw-90); a.rest=b.transform; b.rest=a.transform;
        }
        Neighbour Man(string name,string craft,string look,string id,int bed,bool feminine=false)
        {
            string two=bed==1?"":" 2";
            var n=Person(name,craft,look,feminine,id,bed==1?new(float,string)[]{(5.9f,id+" yard"),(6.8f,id+" work"),(12.1f,id+" table 1"),(13,id+" work|"+id+" yard"),(18.2f,id+" talk"),(19.4f,id+" table 1"),(21.6f,id+" bed 1")}
                :new(float,string)[]{(6.3f,id+" hearth"),(7.6f,id+" yard 2"),(12.2f,id+" table 2"),(13.2f,id+" yard 2"),(18.2f,id+" talk 2"),(19.4f,id+" hearth"),(21.2f,id+" bed 2")});
            folk.Add(n); return n;
        }
        // One keeps the gate by day, the other by night.
        void Watch(string id,Vector2 gate,float yaw,(string name,string craft,string look) day,(string name,string craft,string look) night)
        {
            var s=Quaternion.Euler(0,yaw,0)*Vector3.right*2.9f; var o=Quaternion.Euler(0,yaw,0)*Vector3.forward*1.6f; var g=new Vector3(gate.x,0,gate.y);
            Spot(id+" gate 1",Doing.Stand,g+o+s,yaw); Spot(id+" gate 2",Doing.Stand,g+o-s,yaw);
            var a=Person(day.name,day.craft,day.look,false,id,(6,id+" gate 1"),(12.5f,id+" gate 1"),(18,id+" table 1"),(19.3f,id+" yard"),(21.8f,id+" bed 1"));
            var b=Person(night.name,night.craft,night.look,false,id,(6.4f,id+" table 2"),(7.4f,id+" bed 2"),(13.8f,id+" table 2"),(15,id+" work"),(17.6f,id+" gate 2"));
            foreach(var n in new[]{a,b}) { n.tools=new[]{pike}; armed.Add(n); }
            folk.Add(a); folk.Add(b);
        }
        // The ruler receives by day, his adviser stands to his right and a guard to his left.
        Neighbour Reign(string id,Vector3 mid,float yaw,(string name,string craft,string look) lord,(string name,string craft,string look) second,(string name,string craft,string look) guard)
        {
            Vector3 P(float x,float z)=>mid+Quaternion.Euler(0,yaw,0)*new Vector3(x,0,z);
            var seat=new GameObject(id+" throne seat").transform; seat.SetParent(spots,false); seat.SetPositionAndRotation(P(0,1.02f),Quaternion.Euler(0,yaw+180,0));
            Spot(id+" throne",Doing.Sit,P(0,.3f),yaw+180,seat);
            Spot(id+" side",Doing.Stand,P(1.75f,.5f),yaw+180); Spot(id+" watch",Doing.Stand,P(-1.75f,.5f),yaw+180);
            var a=Person(lord.name,lord.craft,lord.look,false,id,(6.2f,id+" yard"),(8,id+" throne"),(9,id+" throne"),(13,id+" table 1"),(14,id+" throne"),(19.5f,id+" table 1"),(21.4f,id+" bed 1"));
            var c=Person(second.name,second.craft,second.look,false,id,(6.6f,id+" yard 2"),(8,id+" side"),(12.6f,id+" table 2"),(13.6f,id+" side"),(18.4f,id+" work"),(20,id+" table 2"),(21.2f,id+" bed 2"));
            var g=Person(guard.name,guard.craft,guard.look,false,id,(5,id+" watch"),(12,id+" watch"),(20.5f,id+" yard"));
            g.tools=new[]{pike}; armed.Add(g);
            folk.Add(a); folk.Add(c); folk.Add(g); return a;
        }
        void Begin(string name) { place=new GameObject(name).transform; place.SetParent(top,false); spots=new GameObject("Spots").transform; spots.SetParent(place,false); new GameObject("People").transform.SetParent(place,false); }
        void Lantern(float x,float z,float yaw)=>Put("Lantern",x,z,yaw);

        var wide=world["wide"].ToDictionary(w=>(string)w["name"]);
        // ---------------------------------------------------------------- Putyvl, the Tsardom of Muscovy
        {
            var w=wide["Путивль"]; Begin("Putyvl"); var middle=new Vector2(0,322);
            var b=new Bricks(new GameObject("Towers").transform); b.root.SetParent(place,false);
            Ring(w,"Rampart",Rows("Rampart",middle),3.1f);
            Put("TownGate",0,295,0);
            foreach(var (x,z) in new[]{(-34f,294f),(34f,294f),(-34f,350f),(34f,350f)}) LogTower(b,x,z,x*z>0?7.2f:6.4f);
            Church(b,-20.5f,321.5f,90,false);
            // The palace behind the house: a long upper hall between two painted towers.
            On(b,0,346.9f,0); b.Box("8A4A34",0,3.1f,0,15,6.2f,2.9f); b.Box(GoldC,0,6.25f,0,15.4f,.25f,3.3f); b.Box(LogD,0,3.2f,-1.48f,15.1f,.22f,.1f);
            for(int i=-3;i<=3;i++) { b.Box(Lime,i*2,4.7f,-1.5f,1.05f,1.75f,.12f); b.Box(Slit,i*2,4.7f,-1.57f,.7f,1.35f,.08f); b.Box(GoldC,i*2,5.75f,-1.55f,.5f,.5f,.1f,0,45); }
            b.Turned(Copper,-3.7f,6.35f,0,4,0,(4.1f,0),(2.1f,1.3f),(.2f,3.4f),(0,3.5f)); b.Turned(Copper,3.7f,6.35f,0,4,0,(4.1f,0),(2.1f,1.3f),(.2f,3.4f),(0,3.5f)); b.Turned("8A4A34",0,6.3f,0,8,0,(1.5f,0),(1.5f,2.6f)); Onion(b,GoldC,0,8.8f,0,1.75f); b.Solid(0,3,0,15,6,2.9f);
            foreach(int s in new[]{-1,1}) { On(b,s*9.2f,346.2f,0); b.Box("A2563A",0,4.2f,0,3.8f,8.4f,3.8f); b.Box(Lime,0,.4f,0,4.1f,.8f,4.1f); b.Box(GoldC,0,8.4f,0,4.4f,.28f,4.4f); b.Box(Lime,0,6.6f,-1.93f,1.1f,1.8f,.1f); b.Box(Slit,0,6.6f,-1.99f,.72f,1.4f,.08f); b.Turned(RedC,0,8.5f,0,4,0,(3.3f,0),(1.7f,2.2f),(.3f,5.2f),(0,5.3f)); Onion(b,GoldC,0,13.3f,0,.6f); b.Solid(0,4.2f,0,4,8.4f,4); }
            var hall=Rest(0,330.4f); Throne(b,hall,0,"8A2230","7A4A2A",GoldC,false);
            Manor(b,0,342,0,Side.Tsar);
            b.Finish(Keep,"Putyvl");
            Wear("Folk_Voivode","Folk_Steward",("ClothA","8A2230"),("ClothB","D2A24A"),("Trim","E4C46A")); Wear("Folk_Clerk","Folk_Scribe",("ClothA","2F4468"),("ClothB","6C5A48"));
            Wear("Folk_Strelets1","Folk_Guard1",("ClothA","B62F2C"),("ClothB","7C2422"),("Trim","E4AC46")); Wear("Folk_Strelets2","Folk_Guard3",("ClothA","B62F2C"),("ClothB","5B2C28"),("Trim","E9D7A0"));
            Wear("Folk_Guest","Folk_Trader",("ClothA","2F5A43"),("ClothB","B98A3E")); Wear("Folk_GuestWife","Folk_TraderWife",("ClothA","B0413A"),("ClothB","E9D7A0")); Wear("Folk_Armourer","Folk_Gunner",("ClothA","5C4A3A"),("ClothB","8C6A44"));
            foreach(var h in w["houses"]) Live(h,(string)h[0]=="Voivode"?"HousePalace":"HouseTown",(string)h[0] switch{"Voivode"=>"Kegs","Prikaz"=>"ScribeChest","Streltsy"=>"ArmsRack","Merchant"=>"Sacks",_=>"Barrels"});
            Put("StallCloth",-9.6f,316.5f,270); Put("StallFood",9.6f,316.5f,90); Put("TownWell",5.4f,322.6f,0);
            Wear("Folk_Tsar","Folk_King",("ClothA","D8A83A"),("ClothB","8A2230"),("Trim","F0E2B8"));
            var tsar=Reign("Voivode",hall,0,("Олексій","цар московський","Folk_Tsar"),("Никифор","воєвода","Folk_Voivode"),("Єфим","стрілець охорони","Folk_Strelets1"));
            Cap(tsar.gameObject,"Cap_Tsar",Keep,k=>{ k.Turned("5B3A26",0,-.02f,0,14,0,(.15f,0),(.215f,.02f),(.225f,.07f),(.16f,.11f)); k.Turned(GoldC,0,.08f,0,10,0,(.165f,0),(.15f,.09f),(.07f,.2f),(0,.23f)); k.Box(RedC,0,.17f,.125f,.05f,.05f,.03f,0,45); k.Box(GoldC,0,.36f,0,.022f,.13f,.022f); k.Box(GoldC,0,.375f,0,.08f,.022f,.022f); }); Man("Гаврило","піддячий","Folk_Clerk","Prikaz",1);
            Watch("Streltsy",new Vector2(0,294),180,("Тимофій","стрілецький сотник","Folk_Strelets1"),("Єрмолай","стрілець","Folk_Strelets2"));
            Man("Савелій","торговий гість","Folk_Guest","Merchant",1); Man("Акулина","торгова господиня","Folk_GuestWife","Merchant",2,true); Man("Кузьма","зброяр","Folk_Armourer","Armourer",1);
            Lantern(-3.4f,299,0); Lantern(4.6f,331,180); Lantern(-13,327,90); Lantern(13,327,270);
        }
        // ---------------------------------------------------------------- Or Qapi, the Crimean Khanate
        {
            var w=wide["Ор-Капи"]; Begin("Or Qapi");
            var b=new Bricks(new GameObject("Walls").transform); b.root.SetParent(place,false);
            Ring(w,"Stone",(a,c)=>StoneRow(b,a,c),3.1f);
            foreach(var (x,z) in new[]{(-12f,-348f),(56f,-348f),(-12f,-296f),(56f,-296f)}) StoneTower(b,x,z,x<0?0:180);
            StoneTower(b,17.2f,-297,180,8); StoneTower(b,26.8f,-297,180,8);
            On(b,22,-297,0); b.Box(StoneC,0,6.1f,0,5.6f,2f,2.6f); b.Box(StoneD,0,5,0,5.6f,.3f,2.9f); b.Box(BlueC,0,6.2f,1.36f,1.7f,1.1f,.08f); b.Box(GoldC,0,6.2f,1.42f,.5f,.5f,.05f,0,45); b.Solid(0,6.1f,0,5.6f,2,2.6f);
            // The earth wall of the isthmus goes on to both sides.
            foreach(var (a,c) in new[]{(new Vector2(-74,-297),new Vector2(-15,-297)),(new Vector2(59,-297),new Vector2(88,-297))}) StoneRow(b,a,c,2.6f);
            Minaret(b,9,-343.4f);
            Yurt(b,-4.5f,-318,270,2.5f,RedC); Yurt(b,-5.2f,-339.5f,225,2.8f,BlueC); Yurt(b,49.4f,-341.5f,140,2.8f,RedC); Yurt(b,37.6f,-342.6f,180,2.3f,Copper); Yurt(b,49,-318,90,2.3f,BlueC);
            // The palace of the khan: a white hall with blue arches, a dome over it and two small ones beside.
            On(b,22,-346.5f,180); b.Box(Lime,0,2.7f,0,14.4f,5.4f,2.9f); b.Box(BlueC,0,5.45f,0,14.8f,.3f,3.3f); b.Box(StoneD,0,.3f,0,14.8f,.6f,3.2f);
            for(int i=-3;i<=3;i++) { b.Box(BlueC,i*1.95f,3.5f,-1.48f,1.25f,2.5f,.1f); b.Box(Slit,i*1.95f,3.3f,-1.55f,.85f,1.9f,.08f); b.Box(GoldC,i*1.95f,4.55f,-1.55f,.42f,.42f,.08f,0,45); }
            b.Turned(Lime,0,5.6f,0,12,0,(1.75f,0),(1.75f,1.1f)); b.Turned(BlueC,0,6.7f,0,16,0,(1.95f,0),(2.05f,.6f),(1.6f,1.6f),(.7f,2.3f),(0,2.5f)); b.Box(GoldC,0,9.7f,0,.1f,1.1f,.1f);
            foreach(int s in new[]{-1,1}) { b.Turned(Lime,s*5,5.6f,0,10,0,(1.1f,0),(1.1f,.5f)); b.Turned(Copper,s*5,6.1f,0,14,0,(1.25f,0),(1.3f,.4f),(.95f,1.1f),(0,1.65f)); b.Box(GoldC,s*5,8,0,.08f,.7f,.08f); }
            b.Solid(0,2.7f,0,14.4f,5.4f,2.9f);
            var hall=Rest(22,-330.4f); Throne(b,hall,180,"1F6E78",Lime,GoldC,true);
            // Camps of herdsmen in the open steppe.
            Yurt(b,-150,-292,20,2.8f,RedC); Yurt(b,-157,-297,60,2.4f,BlueC); Yurt(b,-146,-300,330,2.4f,Copper);
            Manor(b,22,-342,180,Side.Khan);
            b.Finish(Keep,"OrQapi");
            Wear("Folk_OrBey","Folk_Reeve",("ClothA","1F6354"),("ClothB","D2A24A"),("Trim","E4C46A")); Wear("Folk_Tollman","Folk_Stores",("ClothA","2F5580"),("ClothB","C9B27A"));
            Wear("Folk_Garrison1","Folk_Guard2",("ClothA","2F6F66"),("ClothB","A5682C"),("Trim","E4AC46")); Wear("Folk_Garrison2","Folk_Guard4",("ClothA","4C7A8C"),("ClothB","A33B32"),("Trim","E9D7A0"));
            Wear("Folk_Herdsman","Folk_Miller",("ClothA","96683C"),("ClothB","5C4430")); Wear("Folk_Bazaar","Folk_Trader",("ClothA","8E3F63"),("ClothB","D9A441")); Wear("Folk_BazaarWife","Folk_Weaver",("ClothA","3F8296"),("ClothB","E9C46A"));
            foreach(var h in w["houses"]) Live(h,(string)h[0]=="OrBey"?"HousePalace":"House",(string)h[0] switch{"OrBey"=>"Kegs","Customs"=>"ScribeChest","Garrison"=>"ArmsRack","Herdsman"=>"Barrels",_=>"Sacks"});
            Dye(22,-342,Side.Khan);
            Put("StallCloth",13.4f,-321.4f,90); Put("StallFood",13.4f,-316,90); Put("StallCloth",30.6f,-321.4f,270); Put("TownWell",29.6f,-314.6f,0);
            Wear("Folk_Khan","Folk_King",("ClothA","1F7A6A"),("ClothB","F0E6CE"),("Trim","E4C46A"));
            var khan=Reign("OrBey",hall,180,("Іслам Ґерай","кримський хан","Folk_Khan"),("Каплан","ор-бей","Folk_OrBey"),("Ґазі","ханський вартовий","Folk_Garrison1"));
            Cap(khan.gameObject,"Cap_Khan",Keep,k=>{ k.Turned("F4ECDA",0,-.03f,0,14,0,(.15f,0),(.215f,.03f),(.235f,.08f),(.215f,.13f),(.15f,.16f)); k.Turned("E2D6BC",0,.09f,0,14,12,(.2f,0),(.205f,.05f),(.15f,.1f)); k.Turned("1F7A6A",0,.14f,0,10,0,(.15f,0),(.12f,.09f),(0,.15f)); k.Box(GoldC,0,.12f,.225f,.07f,.07f,.03f,0,45); k.Box("F4ECDA",0,.24f,.2f,.035f,.2f,.03f); }); Man("Мустафа","митник","Folk_Tollman","Customs",1);
            Watch("Garrison",new Vector2(22,-296),0,("Сеїт","старшина варти","Folk_Garrison1"),("Джантемір","вартовий","Folk_Garrison2"));
            Man("Темір","табунник","Folk_Herdsman","Herdsman",1); Man("Арслан","купець","Folk_Bazaar","Bazaar",1); Man("Айше","купчиха","Folk_BazaarWife","Bazaar",2,true);
            Lantern(18.4f,-301.5f,0); Lantern(26.4f,-334,180); Lantern(11,-331.5f,90); Lantern(33,-331.5f,270);
        }
        // ---------------------------------------------------------------- the Sich
        {
            // Block 46: drawn where it stood before, then the whole of it is turned round and set down on the bank of the Dnipro.
            havens.Add(Rect.MinMaxRect(139,-249,197,-195)); int before=havens.Count;
            var w=JObject.Parse("{x:-322,z:6,hx:25,hz:23,gate:[-298,6],houses:[['Kosh',-338,16,'E'],['Kurin',-338,-4,'E'],['Forge',-318,22,'S']]}"); Begin("Sich"); var middle=new Vector2(-322,6);
            var b=new Bricks(new GameObject("Towers").transform); b.root.SetParent(place,false);
            Ring(w,"Palisade",Rows("Palisade",middle),2.9f);
            Put("TownGate",-299,6,270);
            LogTower(b,-346,28,5.4f); LogTower(b,-346,-16,5.4f); LogTower(b,-298.5f,-16,6.4f); Church(b,-326,-9.5f,0,false);
            // The hall of the kosh: logs, a steep roof, banners of the Host.
            On(b,-343.9f,16,90+180); b.Box(LogC,0,2.6f,0,13,5.2f,2.8f); for(int i=0;i<10;i++) b.Box(i%2==0?LogC:LogD,0,.28f+i*.52f,-1.42f,13.2f,.46f,.14f); b.Box(LogD,0,5.3f,0,13.6f,.25f,3.4f);
            foreach(int s in new[]{-1,1}) { b.Turned(Shingle,s*3.4f,5.4f,0,4,0,(3.9f,-.1f),(2,1.3f),(.25f,3.6f),(0,3.7f)); b.Box(LogD,s*4.6f,3.2f,-1.56f,1.1f,1.3f,.1f); b.Box(Slit,s*4.6f,3.2f,-1.62f,.75f,.95f,.08f); b.Box(BlueC,s*2.4f,3.6f,-1.6f,.95f,2.4f,.06f); b.Box(GoldC,s*2.4f,3.8f,-1.65f,.42f,.42f,.06f,0,45); }
            b.Turned(LogC,0,5.4f,0,8,0,(1.2f,0),(1.2f,2.4f)); b.Turned(Shingle,0,7.8f,0,8,0,(1.75f,-.1f),(.9f,1.3f),(0,3.2f)); b.Box(LogD,0,11.6f,0,.09f,1.8f,.09f); b.Box(BlueC,.62f,12,0,1.2f,.7f,.05f); b.Box(GoldC,.62f,12,0,.3f,.3f,.08f,0,45); b.Solid(0,2.6f,0,13.2f,5.2f,2.9f);
            var hall=Rest(-327.4f,16); Throne(b,hall,270,"2F4F8A",LogC,GoldC,false);
            Manor(b,-338,16,270,Side.Free);
            b.Finish(Keep,"Sich");
            Wear("Folk_Koshovy","Folk_Guard1",("ClothA","3C5E92"),("ClothB","B62F2C"),("Trim","E4AC46"),("Accent","E4AC46")); Wear("Folk_Sich1","Folk_Guard2",("ClothA","A8672E"),("ClothB","37566B")); Wear("Folk_Sich2","Folk_Guard3",("ClothA","6B7C3F"),("ClothB","A33B32"));
            Wear("Folk_SichSmith","Folk_Smith",("ClothA","6E4A34"),("ClothB","3F4A55"));
            foreach(var h in w["houses"]) Live(h,(string)h[0]=="Kosh"?"HousePalace":"House",(string)h[0]=="Kurin"?"Barrels":(string)h[0]=="Kosh"?"Kegs":"ArmsRack");
            Dye(-338,16,Side.Free);
            Wear("Folk_Osavul","Folk_Guard4",("ClothA","7C2F2A"),("ClothB","37566B"),("Trim","E4AC46"));
            Reign("Kosh",hall,270,("Лук’ян","кошовий отаман","Folk_Koshovy"),("Захар","військовий осавул","Folk_Osavul"),("Панько","козак варти","Folk_Sich1"));
            Watch("Kurin",new Vector2(-298,6),90,("Овсій","козак куреня","Folk_Sich1"),("Тиміш","козак куреня","Folk_Sich2"));
            Man("Сава","січовий коваль","Folk_SichSmith","Forge",1);
            var feast=Put("Feast",-317.5f,1.4f,0).transform; Bench("Seat of the Sich 1",feast,-.55f,.72f,180,-.64f); Bench("Seat of the Sich 2",feast,.55f,-.72f,0,-.64f);
            Lantern(-303.5f,9.6f,0); Lantern(-329,10,90);
            Downriver(place); havens.RemoveRange(before,havens.Count-before);
        }
        // ---------------------------------------------------------------- the cloister
        {
            var w=wide["Печерний монастир"]; Begin("Cloister"); var middle=new Vector2(322,24);
            var b=new Bricks(new GameObject("Church").transform); b.root.SetParent(place,false);
            Ring(w,"Lime",(a,c)=>{ var d=c-a; float l=d.magnitude; On(b,(a.x+c.x)/2,(a.y+c.y)/2,Mathf.Atan2(-d.y,d.x)*Mathf.Rad2Deg); b.Box(Lime,0,1.2f,0,l,2.4f,.7f); b.Box(Copper,0,2.5f,0,l+.2f,.25f,1.1f); b.Box(StoneD,0,.2f,0,l,.4f,.95f); b.Solid(0,1.2f,0,l,2.4f,.8f); },2.4f);
            Church(b,322,38,180,true);
            foreach(int s in new[]{-1,1}) { On(b,301,24+s*3.2f,0); b.Box(Lime,0,2.3f,0,1.7f,4.6f,1.7f); b.Turned(Copper,0,4.6f,0,4,0,(1.45f,0),(.05f,1.5f)); b.Solid(0,2.3f,0,1.7f,4.6f,1.7f); }
            On(b,312,9.5f,0); b.Box(Lime,0,3.4f,0,3.4f,6.8f,3.4f); b.Box(Slit,0,5.4f,-1.72f,1.2f,1.7f,.06f); b.Box(Slit,-1.72f,5.4f,0,.06f,1.7f,1.2f); b.Turned(GoldC,0,5.2f,-1.8f,8,0,(.42f,0),(.3f,.5f),(.1f,.62f)); b.Turned(Copper,0,6.8f,0,4,0,(2.7f,0),(1.1f,1.3f),(.9f,1.4f)); Onion(b,GoldC,0,8.1f,0,.95f); b.Solid(0,3.4f,0,3.5f,6.8f,3.5f);
            // The ruins of a castle and the props of an old mine. Nobody lives there.
            var dice=new System.Random(1240);
            float R(float x,float y)=>x+(float)dice.NextDouble()*(y-x);
            void Broken(Vector2 a,Vector2 c)
            {
                var d=(c-a).normalized; float l=(c-a).magnitude;
                for(float u=0;u<l;u+=1.6f)
                {
                    if(R(0,1)<.16f) continue;
                    float h=R(.7f,4.2f); var p=a+d*(u+.8f);
                    On(b,p.x,p.y,Mathf.Atan2(-d.y,d.x)*Mathf.Rad2Deg); b.Box(h>2?StoneC:StoneD,0,h/2-.1f,0,1.7f,h,1.5f); if(h>2) b.Box(StoneD,R(-.4f,.4f),h+.1f,0,.8f,.5f,1.2f,R(-12,12)); b.Solid(0,h/2,0,1.7f,h,1.5f);
                    if(R(0,1)<.5f) b.Box(StoneD,R(-.6f,.6f),.2f,R(1.3f,2.6f)*(R(0,1)<.5f?-1:1),R(.5f,1),R(.4f,.7f),R(.5f,.9f),R(0,90));
                }
            }
            Vector2 v0=new(274,-304), v1=new(306,-304), v2=new(306,-274), v3=new(274,-274);
            Broken(v0,v1); Broken(v1,v2); Broken(v2,v3+Vector2.right*19); Broken(v3+Vector2.right*7,v3); Broken(v3,v0); Broken(new Vector2(290,-303),new Vector2(290,-292));
            StoneTower(b,274,-304,0,5.2f); StoneTower(b,306,-304,0,7.6f); On(b,306,-274,20); b.Box(StoneC,0,1.4f,0,4.2f,2.8f,4.2f); b.Box(StoneD,.8f,3.1f,-.9f,2.2f,1.2f,1.9f,14); b.Solid(0,1.5f,0,4.3f,3,4.3f);
            On(b,252,308,0); foreach(int s in new[]{-1,1}) b.Box(LogD,s*1.5f,1.5f,0,.35f,3,.35f); b.Box(LogC,0,3.1f,0,4,.4f,.5f); b.Box(Slit,0,1.4f,.5f,2.7f,2.8f,.1f); b.Turned(StoneD,0,-.4f,4.6f,9,10,(5.4f,0),(4.9f,1.9f),(3.7f,3.9f),(1.9f,5.3f),(0,5.7f)); b.Turned(StoneC,-3.6f,-.3f,2.2f,6,25,(2.2f,0),(1.9f,1.4f),(1,2.6f),(0,2.9f)); b.Turned(StoneC,3.9f,-.3f,2.4f,6,0,(2.4f,0),(2,1.7f),(.9f,3.1f),(0,3.4f)); b.Box(LogC,0,3.45f,1,4.6f,.25f,2.4f); b.Solid(0,2.2f,4.2f,8,4.4f,7);
            b.Finish(Keep,"Cloister");
            Wear("Folk_Abbot","Folk_Scribe",("ClothA","26242B"),("ClothB","1E1C22"),("Hair","C9C4BA"),("Trim","3A363E")); Wear("Folk_Brother","Folk_KeeperMan",("ClothA","34313A"),("ClothB","2A272E")); Wear("Folk_Sister","Folk_Healer",("ClothA","3D3A46"),("ClothB","E9E2D2"));
            foreach(var h in w["houses"]) Live(h,"House",(string)h[0]=="Abbot"?"ScribeChest":"Barrels");
            Man("Варлаам","ігумен","Folk_Abbot","Abbot",1); Man("Никон","чернець-лікар","Folk_Brother","Hospice",1); Man("Марфа","помічниця шпиталю","Folk_Sister","Hospice",2,true);
            var log=Put("LogSeat",314,30,90).transform; Bench("Seat of the cloister",log,0,0,180,.72f);
            Lantern(304.5f,20.6f,0); Lantern(328,25,180);
        }
        // The hospice and the camps of guards never close: somebody is always there.
        foreach(var n in folk)
        {
            if(!armed.Contains(n)) n.tools=Array.Empty<Grip>();
            EditorUtility.SetDirty(n); PrefabUtility.RecordPrefabInstancePropertyModifications(n);
        }
        host.folk=host.folk.Concat(folk).ToArray();
        host.sites=host.sites.Concat(seats).ToArray();
        host.havens=havens.ToArray();
        // The spare meadow of the old edge is forest and road now: whoever stood in a wall goes out of it.
        foreach(var p in host.wild) if(havens.Any(r=>r.Contains(new Vector2(p.transform.position.x,p.transform.position.z)))) Debug.Log("ART ERROR lives in a town "+p.name+" "+p.transform.position);
        EditorUtility.SetDirty(host);
        Physics.SyncTransforms();
        foreach(var r in top.GetComponentsInChildren<House>()) foreach(var c in Physics.OverlapBox(r.transform.position+Vector3.up*1.6f,new Vector3(3.9f,1.2f,2.6f),r.transform.rotation).Where(c=>!c.transform.IsChildOf(r.transform) && !c.GetComponentInParent<Standing>() && c is not TerrainCollider && !c.transform.parent.parent.name.StartsWith("Room ") && !c.transform.parent.name.StartsWith("Room "))) Debug.Log("ART in the way "+r.name+" "+c.transform.parent.name+"/"+c.name+" "+c.bounds.center);
        var land=host.land; const int Elder=10; var fresh=land.lots.Skip(Elder).ToArray();
        var yards=new GameObject("Lots").transform; yards.SetParent(top,false); spots=new GameObject("Watch").transform; spots.SetParent(yards,false);
        // Posts at the corners and at the gate of every new lot, and nobody wild lives on it.
        foreach(var l in fresh)
        {
            for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2) Put("LandPost",l.at.x+l.half.x*x,l.at.y+l.half.y*z,x*40+z*15,1,yards);
            Put("LandPost",l.gate.x+l.inward.y*2,l.gate.y-l.inward.x*2,0,1.25f,yards); Put("LandPost",l.gate.x-l.inward.y*2,l.gate.y+l.inward.x*2,0,1.25f,yards);
            foreach(var p in host.wild)
            {
                var q=p.transform.position; float dx=q.x-l.at.x, dz=q.z-l.at.y;
                if(Mathf.Abs(dx)>l.half.x+6 || Mathf.Abs(dz)>l.half.y+6) continue;
                p.transform.position=Rest(l.at.x+dx,l.at.y+(dz<0?-1:1)*(l.half.y+8)); PrefabUtility.RecordPrefabInstancePropertyModifications(p.transform);
                Debug.Log("ART moved off "+l.name+": "+p.name);
            }
        }
        BuildWorld.Bake(hamlet,Object.FindAnyObjectByType<Forest>());
        // Two of the patrol at the gate of every lot, in the order of the lots.
        host.watch=host.watch.Take((2+Elder)*2).ToArray();
        foreach(var l in fresh)
        {
            var inward=new Vector3(l.inward.x,0,l.inward.y); var side=new Vector3(l.inward.y,0,-l.inward.x)*2.9f;
            var gate=new Vector3(l.gate.x,0,l.gate.y)-inward*1.3f;
            for(int i=0;i<2;i++)
            {
                if(!NavMesh.SamplePosition(land.Rest(gate+(i==0?side:-side)),out var hit,1.2f,NavMesh.AllAreas)) throw new Exception("No ground for the patrol at "+l.name);
                host.watch=host.watch.Append(FolkArt.Spot($"{l.name} watch {i+1}",Doing.Stand,hit.position,Mathf.Atan2(-inward.x,-inward.z)*Mathf.Rad2Deg)).ToArray();
            }
        }
        if(host.watch.Length!=(2+land.lots.Length)*2 || host.watch.Any(s=>!s)) throw new Exception("The patrol "+host.watch.Length);

        // A herd grazes where people can come to it: not in a yard of a king.
        var court=hamlet.Find("Royal court"); int away=0;
        bool Shutin(Vector2 g) { var l=court.InverseTransformPoint(Rest(g.x,g.y)); return Mathf.Abs(l.x)<26 && l.z>-18 && l.z<46 || havens.Any(r=>r.Contains(g)) || fresh.Any(q=>Mathf.Abs(g.x-q.at.x)<q.half.x+8 && Mathf.Abs(g.y-q.at.y)<q.half.y+8); }
        foreach(var h in host.herds) for(int i=0;i<h.glades.Length;i++)
        {
            var g=h.glades[i]; if(!Shutin(g)) continue;
            for(float r=4;r<80 && Shutin(h.glades[i]);r+=3) for(int a=0;a<360;a+=20)
            {
                var q=g+new Vector2(Mathf.Sin(a*Mathf.Deg2Rad),Mathf.Cos(a*Mathf.Deg2Rad))*r; var at0=Rest(q.x,q.y); var way=new NavMeshPath();
                if(Shutin(q) || host.land.LotAt(at0)>=0 || host.InYard(at0) || !NavMesh.SamplePosition(at0,out var hit,1,NavMesh.AllAreas) || !NavMesh.CalculatePath(Rest(-118,8),hit.position,NavMesh.AllAreas,way) || way.status!=NavMeshPathStatus.PathComplete) continue;
                h.glades[i]=q; away++; break;
            }
            Debug.Log($"ART glade {g} goes to {h.glades[i]}");
        }
        EditorUtility.SetDirty(host);

        // Every spot can be reached from the road before the gate, every road from the hamlet by its own steps.
        int bad=0;
        NavMeshPath path=new();
        bool Way(Vector3 a,Vector3 b) { if(!NavMesh.SamplePosition(a,out var p,2,NavMesh.AllAreas) || !NavMesh.SamplePosition(b,out var q,1.4f,NavMesh.AllAreas)) return false; NavMesh.CalculatePath(p.position,q.position,NavMesh.AllAreas,path); return path.status==NavMeshPathStatus.PathComplete; }
        foreach(Transform town in top)
        {
            if(!town.Find("Spots")) continue;
            var w=wide.Values.OrderBy(q=>Vector2.Distance(new Vector2((float)q["x"],(float)q["z"]),new Vector2(town.Find("Spots").GetChild(0).position.x,town.Find("Spots").GetChild(0).position.z))).First();
            var c=new Vector2((float)w["x"],(float)w["z"]); var g=new Vector2((float)w["gate"][0],(float)w["gate"][1]); var o=g+(g-c).normalized*6; var from=Rest(o.x,o.y);
            foreach(var s in town.GetComponentsInChildren<Standing>()) if(!Way(from,s.transform.position)) { bad++; Debug.Log("ART no way to "+town.name+"/"+s.name+" "+s.transform.position); }
        }
        foreach(var line in new[]{new[]{(0f,100f),(-6f,140f),(1f,200f),(3f,250f),(0f,300f)},new[]{(17f,-90f),(20f,-150f),(26f,-200f),(23f,-270f),(22f,-316f)},new[]{(-118f,8f),(-182f,10f),(-246f,12f),(-298f,6f),(-320f,6f)},new[]{(150f,14f),(214f,18f),(262f,23f),(300f,24f),(318f,24f)},
            new[]{(3f,250f),(-96f,250f),(-214f,256f),(-270f,262f),(-272f,150f),(-272f,8f)},new[]{(27f,-250f),(-80f,-250f),(-200f,-262f),(-284f,-214f),(-270f,-140f),(-270f,6f)},new[]{(262f,23f),(262f,-90f),(276f,-150f),(268f,-214f),(284f,-262f)},new[]{(258f,24f),(258f,134f),(274f,190f),(256f,268f)}})
            for(int i=1;i<line.Length;i++) if(!Way(Rest(line[i-1].Item1,line[i-1].Item2),Rest(line[i].Item1,line[i].Item2))) { bad++; Debug.Log($"ART no road {line[i-1]} {line[i]} {path.status}"); }
        foreach(var s in host.sites.Where(s=>s && s.name.EndsWith("*"))) if(!NavMesh.SamplePosition(s.access?s.access.position:s.transform.position,out _,2,NavMesh.AllAreas)) { bad++; Debug.Log("ART no ground "+s.name+" "+s.transform.position); }
        // People stand exactly on the ground they can walk.
        foreach(var s in host.sites.Where(s=>s && s.name.EndsWith("*") && s.access)) if(NavMesh.SamplePosition(s.access.position,out var foot,2,NavMesh.AllAreas) && Vector3.Distance(foot.position,s.access.position)>.05f) { s.access.position=foot.position; EditorUtility.SetDirty(s.access); }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"ART wide {folk.Count} people, all {host.folk.Length}, houses {top.GetComponentsInChildren<House>().Length}, wild {host.wild.Length}, sites {host.sites.Length}, bad {bad}, tris {top.GetComponentsInChildren<MeshFilter>().Where(m=>m.sharedMesh && !m.name.EndsWith("_far")).Sum(m=>m.sharedMesh.triangles.Length/3)}");
    }
}
