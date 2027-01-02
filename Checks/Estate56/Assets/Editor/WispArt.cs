// Editor-only step for 38.3: -executeMethod WispArt.Build makes the prefab of the blue fire over a treasure in Resources. The scene is not touched.
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using Conclusion.World;

public static class WispArt
{
    const string Village="Assets/Art/Village/";
    static ParticleSystem Fire(Transform root,string name,Material m,Vector3 at,float rate,float life,float speed,float size,float radius,Color from,Color to,int most)
    {
        var g=new GameObject(name); g.transform.SetParent(root,false); g.transform.localPosition=at; g.transform.localRotation=Quaternion.Euler(-90,0,0);
        var p=g.AddComponent<ParticleSystem>();
        p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var a=p.main; a.startLifetime=new ParticleSystem.MinMaxCurve(life*.7f,life); a.startSpeed=new ParticleSystem.MinMaxCurve(speed*.6f,speed); a.startSize=new ParticleSystem.MinMaxCurve(size*.6f,size);
        a.startRotation=new ParticleSystem.MinMaxCurve(0,6.28f); a.maxParticles=most; a.simulationSpace=ParticleSystemSimulationSpace.World; a.playOnAwake=true; a.loop=true; a.prewarm=true;
        var e=p.emission; e.rateOverTime=rate;
        var s=p.shape; s.shapeType=ParticleSystemShapeType.Cone; s.angle=6; s.radius=radius;
        var c=p.colorOverLifetime; c.enabled=true; var h=new Gradient();
        h.SetKeys(new[]{new GradientColorKey(from,0),new GradientColorKey(to,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(from.a,.2f),new GradientAlphaKey(0,1)}); c.color=h;
        var z=p.sizeOverLifetime; z.enabled=true; z.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,1,1,.35f));
        var r=g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial=m; r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return p;
    }
    public static void Build()
    {
        AssetDatabase.Refresh();
        var path="Assets/Art/Effects/BlueFire.mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m) { AssetDatabase.CopyAsset("Assets/Art/Effects/Puff.mat",path); m=AssetDatabase.LoadAssetAtPath<Material>(path); }
        // The light of the fire adds itself to the dark behind it.
        m.SetFloat("_Surface",1); m.SetFloat("_Blend",2); m.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.One); m.SetFloat("_ZWrite",0);
        m.SetColor("_BaseColor",Color.white); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.DisableKeyword("_ALPHAPREMULTIPLY_ON"); m.renderQueue=3000;
        EditorUtility.SetDirty(m);
        Debug.Log("ART fire "+m.shader.name+" "+string.Join(" ",m.shaderKeywords));

        var root=new GameObject("Wisp"); var w=root.AddComponent<Wisp>();
        Color core=new(.62f,.86f,1,.85f), deep=new(.10f,.30f,1,1), pale=new(.30f,.55f,1,.16f);
        w.fires=new[]{Fire(root.transform,"Flame",m,new Vector3(0,.05f,0),26,1.1f,1.3f,.55f,.28f,core,deep,60),
            Fire(root.transform,"Column",m,new Vector3(0,.5f,0),5,3.4f,1.7f,2.6f,.25f,pale,deep,24)};
        var l=new GameObject("Glow").AddComponent<Light>(); l.transform.SetParent(root.transform,false); l.transform.localPosition=Vector3.up*1.2f;
        l.type=LightType.Point; l.color=new Color(.35f,.6f,1); l.range=13; l.intensity=5; l.shadows=LightShadows.None; w.glow=l; w.strength=5;

        // A ring of thrown out earth with a dark hole in the middle.
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Art/Effects/Pit.asset"); bool fresh=!mesh; if(fresh) mesh=new Mesh{name="Pit"}; mesh.Clear();
        const int around=22; float[] far={0,.34f,.50f,.68f,.92f,1.12f}, high={.015f,.02f,.20f,.26f,.10f,-.03f};
        var v=new System.Collections.Generic.List<Vector3>(); var uv=new System.Collections.Generic.List<Vector2>(); var inner=new System.Collections.Generic.List<int>(); var outer=new System.Collections.Generic.List<int>(); var dice=new System.Random(5);
        for(int r=0;r<far.Length;r++) for(int i=0;i<around;i++)
        {
            float a=i*Mathf.PI*2/around, k=r is >1 and <5?.82f+.36f*(float)dice.NextDouble():1;
            v.Add(new Vector3(Mathf.Cos(a)*far[r]*(r>1?.9f+.2f*(float)dice.NextDouble():1),high[r]*k,Mathf.Sin(a)*far[r]*(r>1?.9f+.2f*(float)dice.NextDouble():1))); uv.Add(new Vector2(.5f,.5f));
            if(r==0) continue;
            int b=(r-1)*around+i, c=(r-1)*around+(i+1)%around, d=r*around+i, e=r*around+(i+1)%around;
            (r==1?inner:outer).AddRange(new[]{b,c,d,c,e,d});
        }
        mesh.SetVertices(v); mesh.SetUVs(0,uv); mesh.subMeshCount=2; mesh.SetTriangles(inner,0); mesh.SetTriangles(outer,1); mesh.RecalculateNormals(); mesh.RecalculateBounds();
        if(mesh.normals[2*around].y<0) { mesh.SetTriangles(inner.AsEnumerable().Reverse().ToArray(),0); mesh.SetTriangles(outer.AsEnumerable().Reverse().ToArray(),1); mesh.RecalculateNormals(); }
        if(fresh) AssetDatabase.CreateAsset(mesh,"Assets/Art/Effects/Pit.asset"); else EditorUtility.SetDirty(mesh);
        var pit=new GameObject("Earth"); pit.transform.SetParent(root.transform,false); pit.AddComponent<MeshFilter>().sharedMesh=mesh;
        pit.AddComponent<MeshRenderer>().sharedMaterials=new[]{AssetDatabase.LoadAssetAtPath<Material>(Village+"Materials/Soot.mat"),AssetDatabase.LoadAssetAtPath<Material>(Village+"Materials/Soil.mat")}; w.earth=pit.transform;

        // The chest is the household trunk, smaller and without its colliders.
        w.chest=new GameObject("Chest").transform; w.chest.SetParent(root.transform,false);
        var trunk=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Village+"Home_Trunk.prefab")); PrefabUtility.UnpackPrefabInstance(trunk,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        foreach(var x in trunk.GetComponentsInChildren<Component>(true).Where(x=>x && x is not Transform and not Renderer and not MeshFilter and not LODGroup).ToArray()) Object.DestroyImmediate(x);
        var box=new Bounds(); bool any=false; foreach(var r in trunk.GetComponentsInChildren<Renderer>()) { if(any) box.Encapsulate(r.bounds); else { box=r.bounds; any=true; } }
        trunk.transform.SetParent(w.chest,false); trunk.transform.localScale*=.62f/Mathf.Max(box.size.x,box.size.z); trunk.transform.localRotation=Quaternion.Euler(0,0,7);
        Debug.Log("ART trunk "+box);
        Directory.CreateDirectory("Assets/Art/Effects/Resources"); AssetDatabase.Refresh();
        PrefabUtility.SaveAsPrefabAsset(root,"Assets/Art/Effects/Resources/Wisp.prefab");
        Object.DestroyImmediate(root); AssetDatabase.SaveAssets();
        Debug.Log("ART wisp done");
    }
}
