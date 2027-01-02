// Editor-only step for block 10. CHECK COPY: -executeMethod Arms.Build adds the sabre, the musket, armour and the bear.
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.AI;
using Conclusion.World;
using Object=UnityEngine.Object;

public static class Arms
{
    const string Snd="Assets/Art/Sounds/", Items="Assets/Art/Items/", Fx="Assets/Art/Effects/", Out="D:/CONCLUSION/Tools/Characters/out/";
    // A point of icons.py, tilted by the same angle, in Unity axes.
    static Vector3 P(float x,float z,float tilt)
    {
        float a=tilt*Mathf.Deg2Rad, c=Mathf.Cos(a), s=Mathf.Sin(a);
        return new Vector3(x*c+z*s,-x*s+z*c,0);
    }

    static AudioClip Clip(string n)
    {
        File.Copy("D:/CONCLUSION/Tools/Sounds/out/"+n+".wav",Snd+n+".wav",true);
        AssetDatabase.ImportAsset(Snd+n+".wav");
        var a=(AudioImporter)AssetImporter.GetAtPath(Snd+n+".wav");
        var s=a.defaultSampleSettings;
        s.loadType=AudioClipLoadType.DecompressOnLoad; s.compressionFormat=AudioCompressionFormat.ADPCM;
        a.defaultSampleSettings=s; a.forceToMono=true;
        a.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<AudioClip>(Snd+n+".wav");
    }

    static ParticleSystem Smoke()
    {
        Directory.CreateDirectory(Fx);
        const int n=64;
        var t=new Texture2D(n,n,TextureFormat.RGBA32,false);
        for(int y=0;y<n;y++) for(int x=0;x<n;x++)
        {
            float d=new Vector2((x+.5f)/n*2-1,(y+.5f)/n*2-1).magnitude, puff=Mathf.PerlinNoise(x*.11f,y*.11f);
            t.SetPixel(x,y,new Color(1,1,1,Mathf.SmoothStep(0,1,Mathf.Clamp01((1-d)*1.5f))*Mathf.Lerp(.55f,1,puff)));
        }
        File.WriteAllBytes(Fx+"Puff.png",t.EncodeToPNG());
        AssetDatabase.ImportAsset(Fx+"Puff.png");
        var ti=(TextureImporter)AssetImporter.GetAtPath(Fx+"Puff.png");
        ti.alphaIsTransparency=true; ti.wrapMode=TextureWrapMode.Clamp; ti.SaveAndReimport();
        var m=AssetDatabase.LoadAssetAtPath<Material>(Fx+"Puff.mat");
        if(!m) { m=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m,Fx+"Puff.mat"); }
        m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Fx+"Puff.png"));
        m.SetFloat("_Surface",1); m.SetFloat("_Blend",0); m.SetFloat("_ZWrite",0);
        m.SetFloat("_SrcBlend",5); m.SetFloat("_DstBlend",10); m.SetFloat("_SrcBlendAlpha",1); m.SetFloat("_DstBlendAlpha",10);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType","Transparent"); m.renderQueue=3000;
        EditorUtility.SetDirty(m);
        ParticleSystem Make(string name,Transform parent,int count,Vector2 life,Vector2 size,Vector2 speed,float angle,Color from,Color to,float grow,float drag)
        {
            var g=new GameObject(name);
            if(parent) g.transform.SetParent(parent,false);
            var p=g.AddComponent<ParticleSystem>();
            p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var a=p.main;
            a.duration=.3f; a.loop=false; a.simulationSpace=ParticleSystemSimulationSpace.World; a.maxParticles=60;
            a.startLifetime=new ParticleSystem.MinMaxCurve(life.x,life.y); a.startSize=new ParticleSystem.MinMaxCurve(size.x,size.y);
            a.startSpeed=new ParticleSystem.MinMaxCurve(speed.x,speed.y); a.startRotation=new ParticleSystem.MinMaxCurve(0,6.28f); a.startColor=new ParticleSystem.MinMaxGradient(from,to);
            var e=p.emission; e.rateOverTime=0; e.SetBursts(new[]{new ParticleSystem.Burst(0,(short)count)});
            var s=p.shape; s.shapeType=ParticleSystemShapeType.Cone; s.angle=angle; s.radius=.02f;
            var z=p.sizeOverLifetime; z.enabled=true; z.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.35f),new Keyframe(.3f,.8f),new Keyframe(1,grow)));
            var c=p.colorOverLifetime; c.enabled=true;
            var fade=new Gradient(); fade.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.75f,.25f),new GradientAlphaKey(0,1)}); c.color=fade;
            var l=p.limitVelocityOverLifetime; l.enabled=drag>0; l.dampen=drag; l.limit=.35f;
            p.GetComponent<ParticleSystemRenderer>().sharedMaterial=m;
            return p;
        }
        var root=Make("MusketSmoke",null,30,new(1.1f,2.6f),new(.5f,1.1f),new(1.5f,7),13,new Color(.93f,.92f,.88f,.75f),new Color(.78f,.77f,.74f,.6f),1.5f,.13f);
        var main=root.main; main.stopAction=ParticleSystemStopAction.Destroy; main.gravityModifier=-.015f;
        Make("Flash",root.transform,9,new(.05f,.11f),new(.25f,.6f),new(1,5),18,new Color(1,.86f,.42f,1),new Color(1,.6f,.2f,1),1.1f,0);
        var saved=PrefabUtility.SaveAsPrefabAsset(root.gameObject,Fx+"MusketSmoke.prefab");
        Object.DestroyImmediate(root.gameObject);
        return saved.GetComponent<ParticleSystem>();
    }

    static void Goods()
    {
        foreach(var g in AssetDatabase.FindAssets("t:MarketConfig"))
        {
            var c=AssetDatabase.LoadAssetAtPath<MarketConfig>(AssetDatabase.GUIDToAssetPath(g));
            foreach(var good in new[]{new Good(Item.Sabre,72,2,1,2),new Good(Item.Musket,180,1,1,1)})
                if(!c.goods.Any(x=>x.item==good.item)) c.goods=c.goods.Append(good).ToArray();
            EditorUtility.SetDirty(c);
        }
        foreach(var g in AssetDatabase.FindAssets("t:FarmConfig"))
        {
            var c=AssetDatabase.LoadAssetAtPath<FarmConfig>(AssetDatabase.GUIDToAssetPath(g));
            if(!c.recipes.Any(r=>r.product==Item.Sabre)) c.recipes=c.recipes.Append(new Recipe(Item.Sabre,1,4,Item.Ingot,3,Item.Leather,1)).ToArray();
            Debug.Log("ART recipes "+string.Join(" ",c.recipes.Select(r=>$"{r.product}={r.a}{r.first}+{r.b}{r.second}"))+" | "+string.Join(" ",c.build.list.Select(b=>b.id+":"+b.second)));
            EditorUtility.SetDirty(c);
        }
        var h=AssetDatabase.LoadAssetAtPath<HuntConfig>("Assets/Configs/Hunt.asset");
        Debug.Log($"ART bear {h.bear.name} {h.bear.health} {h.bear.damage} musket {h.musketDamage}");
        EditorUtility.SetDirty(h);
    }

    static void Icons()
    {
        var kit=Resources.Load<UiKit>("UiKit");
        var list=kit.items.ToList();
        foreach(var i in new[]{Item.Sabre,Item.Musket})
        {
            string to="Assets/UI/Icons/"+i+".png";
            File.Copy(Out+"icons/"+i+".png",to,true);
            if(!File.Exists(to+".meta"))
                File.WriteAllLines(to+".meta",File.ReadAllLines("Assets/UI/Icons/Axe.png.meta").Select(l=>l.StartsWith("guid:")?"guid: "+System.Guid.NewGuid().ToString("N"):l));
            AssetDatabase.ImportAsset(to);
            while(list.Count<=(int)i) list.Add(null);
            list[(int)i]=AssetDatabase.LoadAssetAtPath<Texture2D>(to);
        }
        kit.items=list.ToArray();
        EditorUtility.SetDirty(kit);
        var k=AssetDatabase.LoadAssetAtPath<SoundKit>(Snd+"SoundKit.asset");
        k.musket=Clip("musket"); k.reload=Clip("reload"); k.blade=Clip("blade"); k.roar=Clip("roar"); k.bear=Clip("bear");
        EditorUtility.SetDirty(k);
    }

    static CharacterOutfit Armour()
    {
        const string dir="Assets/Art/Characters/Outfits/";
        var hero=AssetDatabase.LoadAssetAtPath<CharacterOutfit>(dir+"Hero.asset");
        var o=AssetDatabase.LoadAssetAtPath<CharacterOutfit>(dir+"Hero_Armour.asset");
        if(!o) { o=Object.Instantiate(hero); AssetDatabase.CreateAsset(o,dir+"Hero_Armour.asset"); }
        o.parts=hero.parts.Select(p=>p=="Sash_M"?"Belt_Leather":p).ToArray();
        o.scale=hero.scale;
        o.dyes=hero.dyes.Select(d=>d.surface switch
        {
            "ClothA"=>new Dye{surface="ClothA",material=VillageArt.Paint("Leather","7A4B2C")}, "Trim"=>new Dye{surface="Trim",material=VillageArt.Paint("Leather","4A2F22")}, _=>d
        }).ToArray();
        EditorUtility.SetDirty(o);
        return o;
    }

    public static void Build()
    {
        File.Copy(Out+"Fauna.fbx","Assets/Art/Fauna/Fauna.fbx",true);
        File.Copy(Out+"HandItems.fbx",Items+"HandItems.fbx",true);
        AssetDatabase.Refresh();
        Goods(); Icons(); Smoke(); Armour();
        Hunt.Open();
        Hunt.Animal("Bear",false,AssetDatabase.LoadAssetAtPath<SoundKit>(Snd+"SoundKit.asset"));
        AssetDatabase.SaveAssets();

        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        var host=Object.FindAnyObjectByType<HamletServer>();
        var found=AssetDatabase.LoadAssetAtPath<GameObject>(Items+"HandItems.fbx").GetComponentsInChildren<MeshRenderer>(true).ToDictionary(r=>r.name);
        var colors=Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(Out+"items.json"));
        Material Dye(Material m)
        {
            var n=m.name.Split(' ')[0].Substring(2);
            return VillageArt.Paint(n is "steel" or "iron" or "lead"?"Metal":n=="brass"?"Brass":n is "leather" or "dark"?"Leather":n,(string)colors[n]);
        }
        HeldItem Make(Item i,float size,bool bulky)
        {
            var r=found["Item_"+i];
            var f=r.GetComponent<MeshFilter>().sharedMesh;
            Debug.Log($"ART item {i} turn {r.transform.eulerAngles} scale {r.transform.lossyScale.x} bounds {f.bounds.min} {f.bounds.max}");
            return new HeldItem{item=i,mesh=f,materials=r.sharedMaterials.Select(Dye).ToArray(),bulky=bulky,size=size*r.transform.lossyScale.x};
        }
        var pose=host.player.GetComponent<VillagerPose>();
        var view=host.player.GetComponent<HandView>();

        // The sabre lies in the hand exactly like the axe of the character model.
        var axe=pose.visual.Find("Tool_Axe");
        var mesh=axe.near.sharedMesh;
        int bone=System.Array.IndexOf(axe.near.bones,pose.animator.GetBoneTransform(HumanBodyBones.RightHand));
        var bind=mesh.bindposes[bone];
        var v=mesh.vertices;
        Vector3[] Of(string surface)=>mesh.GetTriangles(System.Array.IndexOf(axe.surfaces,surface)).Distinct().Select(i=>bind.MultiplyPoint3x4(v[i])).ToArray();
        static Vector3 Mean(Vector3[] a)=>a.Aggregate(Vector3.zero,(s,p)=>s+p)/a.Length;
        var wood=Of("Wood"); var metal=Of("Metal");
        // The haft runs from .20 below the fist to .50 above it.
        var middle=Mean(wood); var far=wood.OrderByDescending(p=>(p-middle).sqrMagnitude).First();
        var axis=(far-middle).normalized;
        if(Vector3.Dot(axis,Mean(metal)-middle)<0) axis=-axis;
        float lo=wood.Min(p=>Vector3.Dot(p-middle,axis)), hi=wood.Max(p=>Vector3.Dot(p-middle,axis));
        var fist=middle+axis*Mathf.Lerp(lo,hi,.2f/.7f);
        var edge=Vector3.ProjectOnPlane(Mean(metal)-middle,axis).normalized;
        float unit=(hi-lo)/.7f;
        var sabre=Make(Item.Sabre,.46f,false);
        var model=found["Item_Sabre"].transform.rotation;
        Vector3 up=(P(0,1,28)-P(0,0,28)).normalized, sharp=(P(-1,0,28)-P(0,0,28)).normalized;
        sabre.wielded=true;
        sabre.lie=Quaternion.LookRotation(edge,axis)*Quaternion.Inverse(Quaternion.LookRotation(sharp,up))*model;
        var hold=P(-.09f,-.82f,28)*.46f;
        sabre.grip=fist-Quaternion.LookRotation(edge,axis)*Quaternion.Inverse(Quaternion.LookRotation(sharp,up))*hold*unit;
        Debug.Log($"ART sabre bone {bone} unit {unit} fist {fist} axis {axis} edge {edge}");

        var musket=Make(Item.Musket,.62f,true);
        const float slope=-32;
        Vector3 along=(P(1,0,slope)-P(0,0,slope)).normalized, top=(P(0,1,slope)-P(0,0,slope)).normalized;
        var level=Quaternion.Inverse(Quaternion.LookRotation(along,top));
        musket.turn=(Quaternion.LookRotation(new Vector3(-.62f,.78f,.12f),new Vector3(.3f,.2f,1))*level*found["Item_Musket"].transform.rotation).eulerAngles;
        musket.offset=new Vector3(.02f,.03f,.05f);
        Vector3 At(float x,float z)=>level*P(x,z,slope)*.62f;
        view.items=view.items.Where(i=>i.item!=Item.Sabre && i.item!=Item.Musket).Append(sabre).Append(musket).ToArray();
        view.butt=At(-1.10f,-.16f); view.trigger=At(-.52f,-.08f); view.fore=At(-.10f,-.07f); view.muzzle=At(1.15f,.05f);
        view.level=level*found["Item_Musket"].transform.rotation;
        view.smoke=AssetDatabase.LoadAssetAtPath<GameObject>(Fx+"MusketSmoke.prefab").GetComponent<ParticleSystem>();
        Debug.Log($"ART musket butt {view.butt:F3} muzzle {view.muzzle:F3} fore {view.fore:F3}");
        pose.armoured=AssetDatabase.LoadAssetAtPath<CharacterOutfit>("Assets/Art/Characters/Outfits/Hero_Armour.asset");
        EditorUtility.SetDirty(view); EditorUtility.SetDirty(pose);

        var pack=GameObject.Find("Wild animals").transform;
        foreach(var old in host.wild.Where(p=>p && p.bear).ToArray()) Object.DestroyImmediate(old.gameObject);
        var spot=new Vector3(-21,0,21);
        if(!NavMesh.SamplePosition(spot,out var ground,2,NavMesh.AllAreas)) throw new System.Exception("No ground for the bear");
        var bear=((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Fauna/Bear.prefab"),pack)).GetComponent<Prey>();
        bear.transform.SetPositionAndRotation(ground.position,Quaternion.Euler(0,140,0));
        // Last, so that the names in older save files keep pointing at the same animals.
        host.wild=host.wild.Where(p=>p).Append(bear).ToArray();
        Debug.Log("ART wild "+string.Join(", ",host.wild.Select((p,i)=>p.name+i)));
        foreach(var s in host.sites) if((s.access.position-ground.position).magnitude<17) Debug.Log($"ART near the bear {s.name} {(s.access.position-ground.position).magnitude:0}");
        EditorUtility.SetDirty(host);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        SliceAudit.Check();
    }
}
