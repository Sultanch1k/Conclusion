// Block 58: the five post stations. CHECK COPY only. -executeMethod Station58.Art (models, prefabs), then Station58.Place (the scene and its navigation).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Conclusion.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

public static partial class FolkArt
{
    public static void Stations()
    {
        var mi=Import(Source+"Station.fbx",Yard+"Station.fbx"); mi.animationType=ModelImporterAnimationType.None; mi.importNormals=ModelImporterNormals.Import; mi.importTangents=ModelImporterTangents.None; mi.importCameras=mi.importLights=false; mi.isReadable=true; mi.SaveAndReimport();
        Homestead.Colors(Source+"station.json"); kit=AssetDatabase.LoadAssetAtPath<GameObject>(Yard+"Station.fbx").GetComponentsInChildren<MeshRenderer>(true).ToDictionary(r=>r.name);
        (Vector3,Vector3) B(float x0,float x1,float z0,float z1,float h)=>(new Vector3((x0+x1)/2,h/2,(z0+z1)/2),new Vector3(x1-x0,h,z1-z0));
        foreach(var id in new[]{"Host","Tsar","Crown","Khan","Free"})
        {
            bool arch=id is "Crown" or "Khan"; var posts=arch?new[]{-6f,-3.1f,-.15f,2.9f,6f}:new[]{-6.05f,-3.15f,-.15f,2f,4.1f,6.05f}; float r=arch?.26f:.13f, z=arch?-2.68f:-2.8f;
            var solid=new List<(Vector3,Vector3)>{B(-6.2f,6.2f,2.68f,2.92f,2.95f),B(-6.22f,-5.98f,-1.3f,2.9f,2.95f),B(5.98f,6.22f,-1.3f,2.9f,2.95f),B(-.26f,-.04f,-1.2f,2.9f,2.95f),
                B(-5.4f,-2.12f,-.28f,.42f,.98f),B(-3.65f,-.7f,2.26f,2.7f,2.2f),B(-5.95f,-5.15f,1.3f,1.9f,.6f),B(1.94f,2.06f,-1,2.68f,1.3f),B(4.04f,4.16f,-1,2.68f,1.3f),B(.05f,1.85f,2,2.7f,1),B(2.15f,3.95f,2,2.7f,1),B(4.2f,6,2,2.7f,1)};
            foreach(var x in posts) solid.Add(B(x-r,x+r,z-r,z+r,2.8f));
            solid.Add((new Vector3(0,3.6f,0),new Vector3(12.6f,1,6)));
            Prop("Station_"+id,.20f,.010f,solid.ToArray());
        }
        AssetDatabase.SaveAssets(); Debug.Log("ART stations done");
    }
}
public static class Station58
{
    static Vector2 Flat(Vector3 p)=>new(p.x,p.z);
    static float Far(Vector2 a,Vector2 b)=>Vector2.Distance(a,b);
    public static void Art()
    {
        for(int i=0;i<6;i++) { var t=(TextureImporter)AssetImporter.GetAtPath($"Assets/Resources/Seals/Seal_{i}.png"); t.textureType=TextureImporterType.GUI; t.alphaIsTransparency=true; t.mipmapEnabled=true; t.wrapMode=TextureWrapMode.Clamp; t.textureCompression=TextureImporterCompression.CompressedHQ; t.SaveAndReimport(); }
        FolkArt.Stations();
    }
    public static void Place()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Stage48/World48K.unity"); var host=Object.FindAnyObjectByType<HamletServer>(); var land=host.land; var ferry=host.GetComponent<Ferry48>(); var book=Object.FindAnyObjectByType<Addresses>();
        if(GameObject.Find("Stations 58") is {} old) Object.DestroyImmediate(old);
        var root=new GameObject("Stations 58").transform; var surface=land.GetComponent<Unity.AI.Navigation.NavMeshSurface>(); var path=new NavMeshPath(); var half=new Vector2(6.9f,3.7f);
        void Bake(string file)
        {
            surface.RemoveData(); surface.navMeshData=null; var trunks=new GameObject("BakeTrunks"); land.GetComponentInChildren<Forest>().Plant(trunks.transform); Physics.SyncTransforms(); surface.BuildNavMesh(); Object.DestroyImmediate(trunks);
            if(file!=null) AssetDatabase.CreateAsset(surface.navMeshData,file);
        }
        Bake(null);
        bool InBox(Vector2 p,Vector2 at,float turn,float more) { var q=Quaternion.Euler(0,-turn,0)*new Vector3(p.x-at.x,0,p.y-at.y); return Mathf.Abs(q.x)<half.x+more && Mathf.Abs(q.z)<half.y+more; }
        float Road(Vector2 o) { float best=1e9f; foreach(var w in ferry.routes) for(int i=1;i<w.points.Length;i++) { Vector2 u=w.points[i-1],v=w.points[i]; float t=Mathf.Clamp01(Vector2.Dot(o-u,v-u)/Mathf.Max(.01f,(v-u).sqrMagnitude)); best=Mathf.Min(best,Far(o,u+(v-u)*t)); } return best; }
        // The small decoration is drawn by the card, not by objects: where it lies is read from its own list.
        var decor=new List<Vector2>(); var s48=Object.FindAnyObjectByType<Settlement48>();
        using(var r=new BinaryReader(new MemoryStream(s48.map.bytes))) { int total=r.ReadInt32(),groups=r.ReadInt32(); r.ReadInt32(); for(int i=0;i<groups;i++) { r.ReadInt32(); r.ReadInt32(); for(int k=0;k<5;k++) r.ReadSingle(); } for(int i=0;i<total;i++) { r.ReadInt32(); float x=r.ReadSingle(); r.ReadSingle(); float z=r.ReadSingle(); r.ReadSingle(); decor.Add(new(x,z)); } }
        var stand=Object.FindObjectsByType<Standing>(FindObjectsInactive.Include,FindObjectsSortMode.None);
        foreach(var side in new[]{Side.Host,Side.Crown,Side.Free,Side.Tsar,Side.Khan})
        {
            var yam=host.farm.firms.places.First(p=>p.station && p.side==side); var site=ferry.sites.First(s=>s.id==yam.id); var man=host.folk.First(n=>n && n.called==yam.keeper); var his=new HashSet<Standing>(man.day.SelectMany(d=>d.spots).Concat(man.chores)); if(man.chat) his.Add(man.chat);
            // The first placing is remembered in the address, so that a second run begins from the same ground.
            var home=book.list.First(a=>a.firm==yam.id); var start=Flat(man.day.SelectMany(d=>d.spots).First(s=>s && s.act==Doing.Stand).transform.position); start=site.at;
            bool Free(Vector2 at,float turn,float ring)
            {
                if(land.lots.Any(l=>Far(l.at,at)<half.magnitude+l.half.magnitude-1) || Road(at)<half.y+2.2f) return false;
                if(book.list.Any(a=>a!=home && a.deed!=Deed56.Yard && Far(a.at,at)<half.magnitude+a.half.magnitude)) return false;
                if(decor.Any(d=>InBox(d,at,turn,.9f)) || stand.Any(s=>s && !his.Contains(s) && InBox(Flat(s.transform.position),at,turn,.7f))) return false;
                var q=Quaternion.Euler(0,turn,0); float lo=1e9f,hi=-1e9f;
                for(float x=-half.x-ring;x<=half.x+ring+.1f;x+=1.2f) for(float z=-half.y-ring-3;z<=half.y+ring+.1f;z+=1.2f)
                {
                    var p=land.Rest(new Vector3(at.x,0,at.y)+q*new Vector3(x,0,z)); lo=Mathf.Min(lo,p.y); hi=Mathf.Max(hi,p.y); if(hi-lo>1.3f || p.y<.2f) return false;
                    if(!NavMesh.SamplePosition(p,out var h,.5f,1) || Far(Flat(h.position),Flat(p))>.4f) return false;
                }
                return !Physics.CheckBox(new Vector3(at.x,(lo+hi)/2+2,at.y),new Vector3(half.x+.3f,1.5f,half.y+.3f),q,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            }
            (Vector2 at,float turn)? spot=null; var mid=land.lots.Where(l=>l.side==side).OrderBy(l=>Far(l.at,start)).First(); float to=90;
            for(float r=0;r<to && spot==null;r+=1.5f) for(int k=0;k<Mathf.Max(1,(int)(r*1.6f)) && spot==null;k++)
            {
                float a=k*360f/Mathf.Max(1,(int)(r*1.6f))+r*17; var p=start+Flat(Quaternion.Euler(0,a,0)*Vector3.forward*r);
                // The front looks at the nearest road.
                float near=1e9f; Vector2 way=Vector2.down; foreach(var w in ferry.routes) for(int i=1;i<w.points.Length;i++) { Vector2 u=w.points[i-1],v=w.points[i]; float t=Mathf.Clamp01(Vector2.Dot(p-u,v-u)/Mathf.Max(.01f,(v-u).sqrMagnitude)); var c=u+(v-u)*t; if(Far(p,c)<near) { near=Far(p,c); way=c-p; } }
                float face=Mathf.Atan2(-way.x,-way.y)*Mathf.Rad2Deg;
                foreach(float turn in new[]{face,face+30,face-30,face+90,face-90,face+180}) if(Free(p,turn,1.1f)) { spot=(p,Mathf.Repeat(turn,360)); break; }
            }
            if(spot is not {} s0) { Debug.LogError("STATION58 no room "+side); continue; }
            var rot=Quaternion.Euler(0,s0.turn,0); float low=1e9f,high=-1e9f; for(float x=-6;x<=6;x+=1.5f) for(float z=-3;z<=3;z+=1.5f) { float y=land.Rest(new Vector3(s0.at.x,0,s0.at.y)+rot*new Vector3(x,0,z)).y; low=Mathf.Min(low,y); high=Mathf.Max(high,y); }
            var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Village/Folk/Station_"+side+".prefab"),root); g.name="Station "+side; g.transform.SetPositionAndRotation(new Vector3(s0.at.x,high+.02f,s0.at.y),rot);
            if(g.GetComponent<Shelter>() is {} roof) roof.host=host;
            // A floor of boards and stone under it, where the ground falls away. People walk on it.
            var floor=new GameObject("Floor").AddComponent<BoxCollider>(); floor.transform.SetParent(g.transform,false); floor.center=new(0,-.48f,0); floor.size=new(12.7f,1,6.1f);
            if(high-low>.25f)
            {
                var skirt=GameObject.CreatePrimitive(PrimitiveType.Cube); skirt.name="Footing"; Object.DestroyImmediate(skirt.GetComponent<Collider>()); skirt.transform.SetParent(g.transform,false); skirt.transform.localPosition=new(0,-.09f-(high-low)/2,0); skirt.transform.localScale=new(12.5f,high-low+.1f,5.95f); skirt.GetComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Stage48/C_Stone.mat");
                // A step in front for whoever comes from below.
                float drop=high+.02f-land.Rest(g.transform.position+rot*new Vector3(-3,0,-3.9f)).y; if(drop>.3f) { var ramp=GameObject.CreatePrimitive(PrimitiveType.Cube); ramp.name="Ramp"; ramp.transform.SetParent(g.transform,false); float len=Mathf.Max(1.2f,drop*2.4f); ramp.transform.localPosition=new(0,-drop/2-.1f,-3.05f-len/2); ramp.transform.localRotation=Quaternion.Euler(-Mathf.Atan2(drop,len)*Mathf.Rad2Deg,0,0); ramp.transform.localScale=new(12.2f,.2f,Mathf.Sqrt(len*len+drop*drop)+.1f); ramp.GetComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Stage48/C_Stone.mat"); }
            }
            var post=new GameObject("Keeper").AddComponent<Standing>(); post.transform.SetParent(g.transform,false); post.transform.localPosition=new(-3.3f,.05f,.95f); post.transform.localRotation=Quaternion.Euler(0,180,0); post.act=Doing.Stand;
            man.post58=post; man.transform.SetPositionAndRotation(post.transform.position,post.transform.rotation);
            site.at=s0.at; site.turn=s0.turn; home.at=s0.at; home.half=half; home.turn=s0.turn; home.gate=s0.at+Flat(rot*new Vector3(-3.1f,0,-5)); EditorUtility.SetDirty(man); PrefabUtility.RecordPrefabInstancePropertyModifications(man);
            for(int i=0;i<ferry.sites.Length;i++) if(ferry.sites[i].id==yam.id) ferry.sites[i]=site;
            Debug.Log($"STATION58 {side} {start:0} -> {s0.at:0.0} turn {s0.turn:0} moved {Far(start,s0.at):0} m, falls {high-low:0.00}");
            Physics.SyncTransforms();
        }
        EditorUtility.SetDirty(ferry); EditorUtility.SetDirty(book); Bake("Assets/Stage48/NavU.asset");
        foreach(var n in host.folk.Where(n=>n && n.post58))
        {
            var t=n.post58.transform; var at=t.parent; bool on=NavMesh.SamplePosition(t.position,out var h,.6f,1); var front=at.position+at.rotation*new Vector3(-3.1f,-.3f,-5.5f); bool seen=NavMesh.SamplePosition(front,out var f,2,1);
            bool way=on && seen && NavMesh.CalculatePath(f.position,h.position,1,path) && path.status==NavMeshPathStatus.PathComplete; Vector3 yard=new(); var lot=land.lots.OrderBy(l=>Far(l.gate,Flat(t.position))).First(); NavMesh.SamplePosition(land.Rest(new Vector3(lot.gate.x,0,lot.gate.y)),out var y,3,1);
            bool town=seen && NavMesh.CalculatePath(y.position,f.position,1,path) && path.status==NavMeshPathStatus.PathComplete; if(on) { t.position=h.position; n.transform.position=h.position; EditorUtility.SetDirty(t); }
            Debug.Log($"STATION58 {n.called} on {on} way {way} town {town}"+(on && way && town?"":"  ERROR"));
        }
        EditorSceneManager.MarkSceneDirty(scene); if(!EditorSceneManager.SaveScene(scene)) throw new IOException("save"); Debug.Log("STATION58 saved");
    }
}
