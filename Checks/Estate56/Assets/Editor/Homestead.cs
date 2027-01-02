// Editor-only scene step for block 4C. Run once in a CHECK COPY: -executeMethod Homestead.Build
// Swaps the look only: colliders, footprints, WorldSite, approach points and the baked navigation stay as they are.
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using Conclusion.World;

public static class Homestead
{
    const string Village="Assets/Art/Village/", Source="D:/CONCLUSION/Tools/Characters/out/";
    static JObject colors;
    static Dictionary<string,MeshRenderer> kit;

    public static void Colors(string file)=>colors=JObject.Parse(File.ReadAllText(file));
    public static Material Paint(string surface,string hex=null)
    {
        Directory.CreateDirectory(Village+"Materials");
        var path=Village+"Materials/"+surface+(hex==null?"":"_"+hex)+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m) { m=new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m,path); }
        m.enableInstancing=true;
        ColorUtility.TryParseHtmlString("#"+(hex??(string)colors[surface]),out var c);
        m.SetColor("_BaseColor",c);
        m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Characters/VillagerRamp.png"));
        m.SetFloat("_Smoothness",surface switch{"Iron"=>.45f,"Brass"=>.6f,"Berry"=>.55f,"Glass"=>.6f,"Nugget"=>.35f,_=>.08f});
        m.SetFloat("_Metallic",surface is "Iron"?.35f:surface=="Brass"?.55f:0);
        if(surface is "Glass" or "Ember")
        {
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
            m.SetColor("_EmissionColor",surface=="Ember"?new Color(1.6f,.52f,.10f):new Color(.24f,.13f,.04f));
        }
        if(surface is "Grass" or "GrassDry" or "Reed" or "Wheat" or "Poppy" or "Corn" or "Daisy" or "Butter")
        {
            m.SetFloat("_Cull",(float)CullMode.Off);
            m.doubleSidedGI=true;
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Mesh(string name,Transform parent)
    {
        var src=kit[name];
        var go=new GameObject(name);
        go.transform.SetParent(parent,false);
        go.transform.localRotation=src.transform.localRotation;
        go.transform.localScale=src.transform.lossyScale;
        go.AddComponent<MeshFilter>().sharedMesh=src.GetComponent<MeshFilter>().sharedMesh;
        go.AddComponent<MeshRenderer>().sharedMaterials=src.sharedMaterials.Select(m=>Paint(m.name.Split(' ')[0])).ToArray();
        return go;
    }

    static void Import()
    {
        AssetDatabase.Refresh();
        colors=JObject.Parse(File.ReadAllText(Source+"homestead.json"));
        var mi=(ModelImporter)AssetImporter.GetAtPath(Village+"Homestead.fbx");
        mi.animationType=ModelImporterAnimationType.None;
        mi.importNormals=ModelImporterNormals.Import;
        mi.importTangents=ModelImporterTangents.None;
        mi.importCameras=mi.importLights=mi.importBlendShapes=false;
        mi.SaveAndReimport();
        var ti=(TextureImporter)AssetImporter.GetAtPath(Village+"MeadowGround.png");
        ti.wrapMode=TextureWrapMode.Clamp;
        ti.maxTextureSize=2048;
        ti.anisoLevel=8;
        ti.textureCompression=TextureImporterCompression.CompressedHQ;
        ti.SaveAndReimport();
        kit=AssetDatabase.LoadAssetAtPath<GameObject>(Village+"Homestead.fbx").GetComponentsInChildren<MeshRenderer>(true).ToDictionary(r=>r.name);
        foreach(var n in kit.Keys.Where(k=>kit.ContainsKey(k+"_LOD1")).ToArray())
        {
            var root=new GameObject(n);
            var near=Mesh(n,root.transform).GetComponent<Renderer>();
            var far=Mesh(n+"_LOD1",root.transform).GetComponent<Renderer>();
            var lod=root.AddComponent<LODGroup>();
            bool small=n is "LogPile" or "Wattle" or "WattleEnd" or "RiverStone" or "Stump" or "Berries" or "SnareTrap";
            lod.SetLODs(new[]{new LOD(n.StartsWith("Fir")?.34f:small?.10f:.20f,new[]{near}),new LOD(.008f,new[]{far})});
            lod.RecalculateBounds();
            Debug.Log("ART "+n+" "+near.bounds.min.ToString("F2")+" "+near.bounds.max.ToString("F2"));
            PrefabUtility.SaveAsPrefabAsset(root,Village+n+".prefab");
            Object.DestroyImmediate(root);
        }
    }

    // Removes looks below g. An object that also carries physics or a navigation footprint only loses its renderer.
    static void Strip(Transform g,System.Func<Transform,bool> which=null)
    {
        foreach(var r in g.GetComponentsInChildren<MeshRenderer>(true))
        {
            if(!r || which!=null && !which(r.transform)) continue;
            if(r.GetComponent<Collider>() || r.transform.childCount>0 || r.GetComponent<MonoBehaviour>())
            {
                var go=r.gameObject;
                Object.DestroyImmediate(r);
                Object.DestroyImmediate(go.GetComponent<MeshFilter>());
            }
            else Object.DestroyImmediate(r.gameObject);
        }
    }

    // The kit faces the lane after a half turn.
    static GameObject Put(string prefab,Transform parent,Vector3 at,float angle=180,float scale=1)
    {
        var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Village+prefab+".prefab"),parent);
        g.transform.SetPositionAndRotation(at,Quaternion.Euler(0,angle,0));
        g.transform.localScale=Vector3.one*scale;
        return g;
    }
    static void Tint(GameObject g,string surface,string hex)
    {
        foreach(var r in g.GetComponentsInChildren<MeshRenderer>())
            r.sharedMaterials=r.sharedMaterials.Select(m=>m.name==surface?Paint(surface,hex):m).ToArray();
    }

    public static void Build()
    {
        Import();
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        var root=GameObject.Find("Sloboda 1648").transform;
        Transform Find(string n)=>root.Cast<Transform>().Single(t=>t.name==n);
        // Every look turns to the side people work from.
        void Swap(string group,string prefab)
        {
            var g=Find(group); Strip(g);
            var site=g.GetComponent<WorldSite>();
            Put(prefab,g,g.position,site && site.access.position.z>g.position.z?0:180);
        }
        Swap("Homestead","Khata"); Swap("Granary","Komora"); Swap("Smithy","Kuznia");
        Swap("Clay oven","ClayOven"); Swap("Carpenter","Workbench"); Swap("Household pantry","Pantry");
        Swap("Bed -1","Bed"); Swap("Bed 1","Bed"); Swap("Outcrop","Outcrop"); Swap("Snare","SnareTrap");
        Tint(Find("Bed 1").GetComponentInChildren<LODGroup>().gameObject,"Quilt","7E3340");
        foreach(var (n,hex) in new[]{("Ore","B45A37"),("Coal","2E2C31"),("Sulfur","DCC445"),("Saltpeter","ECE7DB")})
        {
            Swap(n,"Vein");
            Tint(Find(n).GetComponentInChildren<LODGroup>().gameObject,"Nugget",hex);
        }
        foreach(var t in root.Cast<Transform>().Where(t=>t.name=="Hay").ToArray()) Object.DestroyImmediate(t.gameObject);
        Put("Haystack",root,new Vector3(-15.37f,0,5.51f));

        foreach(Transform g in root)
        {
            float turn=g.position.x*53;
            if(g.name.StartsWith("Timber "))
            {
                Strip(g);
                Put("Fir_Work",g,g.position,turn).name="Fir";
                Put("Stump",g,g.position,turn);
            }
            if(g.name.StartsWith("Berry patch "))
            {
                Strip(g);
                float yaw=((int)turn&1)*180;
                Put("Bush",g,g.position,yaw,.92f);
                Put("Berries",g,g.position,yaw,.92f);
            }
            if(g.name.StartsWith("Plot "))
            {
                var site=g.GetComponent<WorldSite>();
                Strip(g,t=>t!=site.crop);
                Put("Soil",g,g.position);
                var wheat=kit["Wheat"];
                site.crop.GetComponent<MeshFilter>().sharedMesh=wheat.GetComponent<MeshFilter>().sharedMesh;
                site.crop.position=new Vector3(g.position.x,.07f,g.position.z);
                site.green=Paint("Wheat","86A247"); site.ripe=Paint("Wheat");
                site.crop.GetComponent<MeshRenderer>().sharedMaterial=site.green;
                Debug.Log("ART wheat transform "+wheat.transform.localRotation+" "+wheat.transform.lossyScale);
            }
        }
        foreach(Transform f in Find("Split rail"))
        {
            float length=f.GetComponent<BoxCollider>().size.x;
            Strip(f);
            int n=Mathf.RoundToInt(length/1.7f);
            for(int i=0;i<n;i++) Put("Wattle",f,f.TransformPoint(new Vector3(i*1.7f,0,0)),f.eulerAngles.y+180);
            Put("WattleEnd",f,f.TransformPoint(new Vector3(n*1.7f,0,0)),f.eulerAngles.y);
        }

        var woods=Find("Pine woods");
        var trunks=woods.Cast<Transform>().Where(t=>t.name=="Trunk").ToArray();
        for(int i=0;i<trunks.Length;i++)
        {
            float s=trunks[i].lossyScale.x/.54f;
            var p=trunks[i].position; p.y=0;
            Put(i%3==1?"Fir_B":"Fir_A",woods,p,i*77,s);
        }
        Strip(woods,t=>t.name is "Trunk" or "Fir" or "Grass");

        var pond=Find("Mill pond");
        foreach(var t in pond.Cast<Transform>().Where(t=>t.name=="River stone").ToArray())
            Put("RiverStone",pond,new Vector3(t.position.x,0,t.position.z),t.position.x*171,.85f+.35f*Mathf.Sin(t.position.z*9));
        Strip(pond,t=>t.name is "River stone" or "Rush" or "Bank" or "Ripple");

        // Old kit pieces that no longer match keep their collider on the parent.
        foreach(Transform t in Find("Market & grove"))
        {
            var look=t.name switch{"rock_single_B"=>"Outcrop","resource_lumber"=>"LogPile","resource_stone"=>"Outcrop",_=>null};
            if(look==null) continue;
            var size=t.GetComponent<Collider>().bounds.size;
            Strip(t);
            Put(look,t,t.position,t.eulerAngles.y+(look=="LogPile"?0:140),1).transform.localScale=Vector3.one*(look=="LogPile"?1:size.x/2.6f)/t.lossyScale.x;
        }
        // The rest of that kit only turns from brick red to brown.
        var atlas=AssetDatabase.LoadAssetAtPath<Material>("Assets/Hamlet/KayAtlas.mat");
        atlas.SetColor("_BaseColor",new Color(.90f,.98f,.82f));
        EditorUtility.SetDirty(atlas);

        var land=Find("Meadow");
        Strip(land,t=>t.name is "Grassland" or "Village road" or "Lane");
        var quad=new Mesh{name="MeadowGround"};
        quad.vertices=new[]{new Vector3(-32,0,-30),new Vector3(-32,0,30),new Vector3(32,0,30),new Vector3(32,0,-30)};
        quad.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
        quad.normals=Enumerable.Repeat(Vector3.up,4).ToArray();
        quad.triangles=new[]{0,1,2,0,2,3};
        AssetDatabase.DeleteAsset(Village+"MeadowGround.asset");
        AssetDatabase.CreateAsset(quad,Village+"MeadowGround.asset");
        var earth=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        earth.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Village+"MeadowGround.png"));
        earth.SetFloat("_Smoothness",.05f);
        AssetDatabase.CreateAsset(earth,Village+"Materials/MeadowGround.mat");
        var ground=new GameObject("Ground");
        ground.transform.SetParent(land,false);
        ground.transform.position=Vector3.up*.004f;
        ground.AddComponent<MeshFilter>().sharedMesh=quad;
        ground.AddComponent<MeshRenderer>().sharedMaterial=earth;
        Object.DestroyImmediate(GameObject.Find("Garden • wildflowers"));
        var grass=new GameObject("Grass & flowers").transform;
        grass.SetParent(land,false);
        grass.rotation=Quaternion.Euler(0,180,0);
        foreach(var n in kit.Keys.Where(k=>k.StartsWith("Meadow_")))
            Mesh(n,grass).GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("ART colliders "+Object.FindObjectsByType<Collider>().Length+" sites "+Object.FindObjectsByType<WorldSite>().Length+" renderers "+Object.FindObjectsByType<MeshRenderer>().Length);
        SliceAudit.Check();
    }
}
