using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Unity.AI.Navigation;
using Conclusion.World;
using static UnityEngine.Mathf;
using Random = UnityEngine.Random;

public static class BuildHamlet
{
    const string Dir = "Assets/Hamlet/";
    const string Timber="74452E", Oak="AB6839", Dark="49312B", Straw="DD9B45", White="F5DFAB", Blue="34777B";
    static Transform root;
    static readonly Dictionary<string,Material> palette = new Dictionary<string,Material>();
    static Mesh cone;
    public static Material Paint(string hex)
    {
        if (palette.TryGetValue(hex, out var mat)) return mat;
        var path = Dir + hex + ".mat";
        mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!mat)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            ColorUtility.TryParseHtmlString("#" + hex, out var color);
            mat.color = color;
            mat.SetFloat("_Smoothness",hex=="4DABB0" ? .75f : .07f);
            AssetDatabase.CreateAsset(mat,path);
        }
        return palette[hex] = mat;
    }

    static Transform Group(string name,float x=0,float z=0)
    {
        var g=new GameObject(name).transform;
        g.SetParent(root,false);
        g.position=new Vector3(x,0,z);
        return g;
    }

    public static GameObject Part(Transform p,string name,string hex,Vector3 pos,Vector3 size,
        PrimitiveType shape=PrimitiveType.Cube,bool solid=false)
    {
        var go=GameObject.CreatePrimitive(shape);
        go.name=name;
        go.transform.SetParent(p,false);
        go.transform.localPosition=pos;
        go.transform.localScale=size;
        if(!solid) Object.DestroyImmediate(go.GetComponent<Collider>());
        go.GetComponent<Renderer>().sharedMaterial=Paint(hex);
        return go;
    }

    static GameObject Box(Transform p,string name,string color,float x,float y,float z,float w,float h,float d,bool solid=false)
        => Part(p,name,color,new Vector3(x,y,z),new Vector3(w,h,d),PrimitiveType.Cube,solid);

    static GameObject Round(Transform p,string name,string color,float x,float y,float z,float w,float h,float d)
        => Part(p,name,color,new Vector3(x,y,z),new Vector3(w,h,d),PrimitiveType.Sphere);

    static void Block(Transform p, Vector3 pos,Vector3 size)
    {
        var col=p.gameObject.AddComponent<BoxCollider>();
        col.center=pos;
        col.size=size;
    }

    static void Site(Transform g,SiteKind kind,float x,float z,int units=0)
    {
        var s=g.gameObject.AddComponent<WorldSite>();
        s.kind=kind;
        s.units=units;
        s.access=new GameObject("Approach").transform;
        s.access.SetParent(g,false);
        s.access.localPosition=new Vector3(x,0,z);
    }

    static void Cottage(string name,int x,int z,string color)
    {
        var g=Group(name,x,z);
        Box(g,"Limewash",color,0,1.42f,0,7,2.84f,4.6f,true);
        Box(g,"Sill",Timber,0,.24f,0,7.15f,.48f,4.72f);
        Box(g,"Eaves",Dark,0,2.69f,0,7.3f,.23f,4.85f);
        for(int i=-1;i<=1;i+=2)
        {
            foreach(float a in new[]{-3.42f,-.79f,.79f,3.42f})
                Box(g,"Timber",Timber,a,1.45f,i*2.33f,.16f,2.9f,.19f);
            if(i==1) for(int j=0;j<7;j++)
                Box(g,"Gable",Oak,0,2.9f+j*.29f,0,7,.3f,4.6f-j*.65f);
            Box(g,"Thatch",Straw,0,3.66f,i*1.5f,8,.35f,3.92f).transform.localRotation=Quaternion.Euler(i*36,0,0);
            for(int j=0;j<16;j++)
                Box(g,"Sheaf",j%3==0?"CE8535":"E5A94F",j*.49f-3.68f,3.79f,i*1.62f,.48f,.24f,3.92f)
                    .transform.localRotation=Quaternion.Euler(i*36,0,0);
            float wx=i*2.08f;
            Box(g,"Shutters",Blue,wx,1.56f,-2.36f,1.94f,1.3f,.1f);
            Box(g,"Window",Dark,wx,1.56f,-2.44f,1.12f,1.15f,.12f);
            Box(g,"Pane","F5AE49",wx,1.56f,-2.51f,.92f,.95f,.05f);
            Box(g,"Frame",Timber,wx,1.56f,-2.55f,.08f,1,.05f);
            Box(g,"Frame",Timber,wx,1.56f,-2.55f,1,.08f,.05f);
            Box(g,"Ledge",Oak,wx,.95f,-2.55f,1.34f,.13f,.46f);
        }
        Box(g,"Ridge",Timber,0,4.97f,0,8.2f,.25f,.31f);
        Box(g,"Chimney",White,2.7f,4.2f,.55f,.65f,2.55f,.72f);
        Box(g,"Cap","984836",2.7f,5.48f,.55f,.81f,.25f,.85f);
        Box(g,"Door",Dark,0,1.17f,-2.36f,1.4f,2.35f,.2f);
        for(int i=-2;i<=2;i++) Box(g,"Door board",Oak,i*.241f,1.11f,-2.49f,.23f,2.2f,.09f);
        foreach(float y in new[]{.38f,1.87f}) Box(g,"Brace",Timber,0,y,-2.56f,1.26f,.13f,.07f);
        Round(g,"Latch",Dark,.41f,1,-2.6f,.16f,.16f,.16f);
    }

    static void Nature()
    {
        var woods=Group("Pine woods");
        cone=new Mesh();
        var vertices=new List<Vector3>();
        var indices=new List<int>();
        for(int i=0;i<9;i++)
        {
            float a=i*PI*2/9,b=(i+1)*PI*2/9;
            indices.AddRange(new[]{i*3,i*3+1,i*3+2});
            vertices.AddRange(new[]{new Vector3(Cos(a),0,Sin(a)),Vector3.up,new Vector3(Cos(b),0,Sin(b))});
        }
        cone.SetVertices(vertices);
        cone.SetTriangles(indices,0);
        cone.RecalculateNormals();
        AssetDatabase.CreateAsset(cone,Dir+"Fir.asset");
        for(int i=0;i<155;i++)
        {
            float x=Random.Range(-30f,30f),z=Random.Range(-28f,28f);
            if(Abs(x)<20 && z>-19 && z<16) continue;
            if(x>9 && x<23 && z>-14 && z<4) continue;
            Tree(woods,x,z,Random.Range(.76f,1.48f));
        }
        foreach(int x in new[]{-16,-11,5,11})
        {
            var tree=Group("Timber "+x,x,-15);
            Tree(tree,0,0,1);
            Site(tree,SiteKind.Timber,0,1.35f,4);
        }
        for(int i=0;i<6;i++)
        {
            var bush=Group("Berry patch "+i,-6+i*2.45f,-10.6f);
            Block(bush,new Vector3(0,.5f,0),new Vector3(1.45f,1,.95f));
            for(int j=-1;j<=1;j++) Round(bush,"Leaves",j==0?"53833E":"729A39",j*.46f,.58f,0,1,j==0?1.32f:.95f,1);
            for(int j=0;j<12;j++)
                Round(bush,"Berries","CA3247",Random.Range(-.73f,.73f),Random.Range(.53f,1.04f),j%2==0?.41f:-.41f,.17f,.17f,.17f);
            Site(bush,SiteKind.Berries,0,1.35f,3);
        }
        var quarry=Group("Outcrop",9,-11);
        Block(quarry,new Vector3(0,.55f,0),new Vector3(2,1.1f,1.4f));
        for(int j=-1;j<=1;j++) Round(quarry,"Granite","898785",j*.7f,.28f,0,1.1f,j==0?1.9f:1.2f,1.5f);
        Site(quarry,SiteKind.Stone,0,1.6f,12);
        for(int i=0;i<460;i++)
        {
            float x=Random.Range(-29f,29f),z=Random.Range(-26f,26f);
            if(Abs(x)<2 || Abs(z-3)<1.9f || (x>8&&x<22&&z>-11&&z<1) || (x<-4&&x>-18&&z>-9&&z<1)) continue;
            var tuft=Box(woods,"Grass",i%4==0?"E7C15D":"80983D",x,.13f,z,.13f,.32f,.11f);
            tuft.transform.localRotation=Quaternion.Euler(0,i*35,i%2==0?24:-23);
        }
    }

    static void Tree(Transform g,float x,float z,float s)
    {
        Box(g,"Trunk",Timber,x,1.36f*s,z,.54f*s,2.8f*s,.54f*s,true);
        for(int k=0;k<3;k++)
        {
            float w=(1.68f-k*.29f)*s;
            var o=Box(g,"Fir",new[]{"245647","357459","55915A"}[k],x,(1.25f+k*1.17f)*s,z,w,2.65f*s,w);
            o.GetComponent<MeshFilter>().sharedMesh=cone;
        }
    }
    static void Yard()
    {
        Cottage("Homestead",0,10,White);
        Cottage("Granary",-11,9,"D4A467");
        Cottage("Smithy",11,9,"E3C598");
        var oven=Group("Clay oven",15.6f,6);
        Box(oven,"Base","BD6241",0,.58f,0,1.9f,1.16f,1.7f,true);
        Round(oven,"Dome","E18A51",0,1.22f,0,2,1.9f,1.7f);
        Round(oven,"Mouth",Dark,0,1.15f,-.79f,1.1f,1,.21f);
        Round(oven,"Embers","FF872F",0,.93f,-.89f,.72f,.24f,.11f);
        var bench=Group("Carpenter",11,5.25f);
        Box(bench,"Table",Oak,0,1,0,2.4f,.24f,1.1f);
        Block(bench,new Vector3(0,.6f,0),new Vector3(2.4f,1.2f,1.1f));
        for(int i=-1;i<=1;i+=2)
        {
            Box(bench,"Leg",Timber,i,.47f,0,.24f,.94f,.87f);
            var bed=Group("Bed "+i,i*2.35f,6.45f);
            Box(bed,"Frame",Timber,0,.3f,0,2.34f,.6f,1.17f,true);
            Box(bed,"Sheet",White,0,.69f,0,2.2f,.19f,1.07f);
            Box(bed,"Quilt",i<0?Blue:"AB4337",.34f,.81f,0,1.6f,.13f,1.1f);
            Box(bed,"Stripe",White,-.25f,.89f,0,.11f,.02f,1.1f);
            Round(bed,"Pillow","FFF5DB",-.81f,.86f,0,.49f,.24f,.95f);
            Site(bed,SiteKind.Bed,0,-1.55f);
        }
        Site(bench,SiteKind.Bench,0,-1.5f);
        var chest=Group("Household pantry",-11,5.2f);
        Box(chest,"Chest",Oak,0,.52f,0,2,1.04f,1.15f,true);
        Box(chest,"Lid",Timber,0,1.09f,0,2.13f,.19f,1.2f);
        foreach(float x in new[]{-.72f,.72f}) Box(chest,"Band","494646",x,.62f,0,.15f,1.22f,1.24f);
        Box(chest,"Lock","FAB746",0,.79f,-.61f,.31f,.31f,.09f);
        Site(chest,SiteKind.Pantry,0,-1.65f,20);
        for(int k=0;k<2;k++)
        {
            var field=Group("Plot "+(k+1),-14+6.6f*k,-4);
            Box(field,"Soil","905635",0,.02f,0,5.8f,.06f,8);
            for(int i=-4;i<=4;i++) Box(field,"Furrow","AD7042",i*.61f,.075f,0,.39f,.11f,7.8f);
            Site(field,SiteKind.Field,0,4.7f);
        }
        var fence=Group("Split rail");
        for(int k=0;k<3;k++)
        {
            var line=new GameObject("Fence").transform;
            line.SetParent(fence,false);
            line.position=k==0?new Vector3(-17.7f,0,-8.7f):new Vector3(k==1?-17.7f:-4.1f,0,-8.7f);
            if(k!=0) line.localRotation=Quaternion.Euler(0,-90,0);
            int n=k==0?8:5;
            for(int i=0;i<=n;i++) Box(line,"Post",Timber,1.7f*i,.68f,0,.2f,1.36f,.2f);
            foreach(float y in new[]{.43f,1.03f}) Box(line,"Rail",Oak,n*.85f,y,0,n*1.7f,.13f,.17f);
            Block(line,new Vector3(n*.85f,.6f,0),new Vector3(n*1.7f,1.2f,.23f));
        }
    }

    public static void Generate()
    {
        Random.InitState(1648);
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        if(!AssetDatabase.IsValidFolder("Assets/Hamlet")) AssetDatabase.CreateFolder("Assets","Hamlet");
        root=new GameObject("Sloboda 1648").transform;
        var land=Group("Meadow");
        Box(land,"Grassland","9BAB55",0,-.3f,0,64,.6f,60,true);
        for(int i=-1;i<=1;i+=2)
        {
            Block(land,new Vector3(31.8f*i,1,0),new Vector3(.3f,3,60));
            Block(land,new Vector3(0,1,29.8f*i),new Vector3(64,3,.3f));
        }
        Box(land,"Village road","D0A563",0,.005f,3,33,.01f,2.7f);
        Box(land,"Lane","D0A563",0,.009f,-5,2.85f,.012f,25);
        for(int i=0;i<80;i++)
            Round(land,"Pebble",i%2==0?"E5BF80":"B88B54",Random.Range(-1.6f,1.6f),.017f,Random.Range(-16f,6f),.28f,.026f,.16f);
        var pond=Group("Mill pond",15,-5);
        Round(pond,"Bank","C6AC62",0,.004f,0,13,.057f,10);
        Round(pond,"Water","4DABB0",0,.04f,0,12,.09f,9);
        // Polygonal shore, colliders only. Physics and the baked surface share the same exclusion.
        for(int i=-5;i<=5;i++)
        {
            float depth=8.9f*Sqrt(1-i*i/36f);
            Block(pond,new Vector3(i,1,0),new Vector3(1.02f,2,depth));
            Box(pond,"Ripple","B0DED1",i,.1f,Random.Range(-1f,1f),.78f,.014f,.073f);
        }
        for(int i=0;i<28;i++)
        {
            float a=i*PI/14;
            float x=Cos(a)*6,z=Sin(a)*4.5f;
            Round(pond,"River stone","92917B",x,.14f,z,.72f,.53f,.68f);
            if(i%3==0) for(int j=0;j<4;j++) Box(pond,"Rush","627432",x+j*.1f,.42f,z,.057f,Random.Range(.7f,1.44f),.063f);
        }
        for(int i=0;i<24;i++)
        {
            float a=i*PI/12;
            Round(land,"Distant hills",i%2==0?"678559":"64846B",Cos(a)*51,-3,Sin(a)*48,33,Random.Range(15f,30f),28);
        }
        Yard();
        Nature();
        var sun=new GameObject("Late afternoon").AddComponent<Light>();
        sun.type=LightType.Directional;
        sun.color=new Color(1,.86f,.67f);
        sun.intensity=1.65f;
        sun.shadows=LightShadows.Soft;
        sun.transform.rotation=Quaternion.Euler(39,-38,0);
        RenderSettings.sun=sun;
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.71f,.79f,.91f);
        RenderSettings.ambientEquatorColor=new Color(.65f,.59f,.51f);
        RenderSettings.ambientGroundColor=new Color(.47f,.4f,.36f);
        RenderSettings.fog=true;
        RenderSettings.fogMode=FogMode.Linear;
        RenderSettings.fogStartDistance=16;
        RenderSettings.fogEndDistance=65;
        RenderSettings.fogColor=new Color(.77f,.84f,.83f);
        var cam=new GameObject("Main Camera").AddComponent<Camera>();
        cam.tag="MainCamera";
        cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=RenderSettings.fogColor;
        cam.transform.position=new Vector3(4,21,-24);
        cam.transform.LookAt(new Vector3(0,0,1));
        cam.gameObject.AddComponent<AudioListener>();
        var surface=root.gameObject.AddComponent<NavMeshSurface>();
        surface.collectObjects=CollectObjects.Children;
        surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;
        surface.overrideVoxelSize=true;
        surface.voxelSize=.11f;
        Physics.SyncTransforms();
        surface.BuildNavMesh();
        AssetDatabase.CreateAsset(surface.navMeshData,Dir+"HamletNav.asset");
        EditorSceneManager.SaveScene(scene,"Assets/Scenes/MainWorld.unity");
        AssetDatabase.SaveAssets();
        SliceAudit.Check();
    }
}
