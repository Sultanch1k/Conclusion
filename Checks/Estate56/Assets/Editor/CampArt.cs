// Block 30: the camp of the army and the seven people who live in it. CHECK COPY only.
// -executeMethod FolkArt.CampBuild (models, looks, prefabs), then FolkArt.CampScene (tents, wagons, people, navigation of MainWorld).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Conclusion.World;
using Object=UnityEngine.Object;

public static partial class FolkArt
{
    static void Edit(string prefab,Action<GameObject> change)
    {
        var g=PrefabUtility.LoadPrefabContents(Yard+prefab+".prefab");
        change(g);
        PrefabUtility.SaveAsPrefabAsset(g,Yard+prefab+".prefab");
        PrefabUtility.UnloadPrefabContents(g);
    }
    static void Solid(GameObject on,Vector3 at,Vector3 size,Quaternion turn)
    {
        var g=new GameObject("Solid");
        g.transform.SetParent(on.transform,false);
        g.transform.SetLocalPositionAndRotation(at,turn);
        g.AddComponent<BoxCollider>().size=size;
    }
    static ParticleSystem Flames(Transform parent,Vector3 at)
    {
        var p=Smoke(parent,at);
        p.name="Flames";
        var a=p.main;
        a.simulationSpace=ParticleSystemSimulationSpace.Local; a.maxParticles=40; a.duration=2;
        a.startLifetime=new ParticleSystem.MinMaxCurve(.35f,.75f); a.startSize=new ParticleSystem.MinMaxCurve(.16f,.34f); a.startSpeed=new ParticleSystem.MinMaxCurve(.45f,.85f);
        a.startColor=new ParticleSystem.MinMaxGradient(new Color(1,.42f,.08f,.85f),new Color(1,.78f,.26f,.8f));
        var e=p.emission; e.rateOverTime=34;
        var s=p.shape; s.angle=9; s.radius=.17f;
        var z=p.sizeOverLifetime; z.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.7f),new Keyframe(.25f,1),new Keyframe(1,.12f)));
        var w=p.velocityOverLifetime; w.enabled=false;
        return p;
    }

    public static void CampBuild()
    {
        var mi=Import(Source+"Camp.fbx",Yard+"Camp.fbx");
        mi.animationType=ModelImporterAnimationType.None;
        mi.importNormals=ModelImporterNormals.Import;
        mi.importTangents=ModelImporterTangents.None;
        mi.importCameras=mi.importLights=false;
        mi.isReadable=true;
        mi.SaveAndReimport();
        Homestead.Colors(Source+"camp.json");
        kit=AssetDatabase.LoadAssetAtPath<GameObject>(Yard+"Camp.fbx").GetComponentsInChildren<MeshRenderer>(true).ToDictionary(r=>r.name);
        Debug.Log("ART kit "+string.Join(" ",kit.Keys));
        (Vector3,Vector3) B(float x,float y,float z,float w,float h,float d)=>(new Vector3(x,y,z),new Vector3(w,h,d));
        Prop("Pavilion",.20f,.010f,B(0,2.5f,0,.18f,5,.18f));
        Edit("Pavilion",g=>
        {
            // The wall is a ring that is open at the door.
            const int parts=14;
            const float r=3.05f;
            float gap=Mathf.Asin(.95f/r)*Mathf.Rad2Deg, step=(360-gap*2)/parts;
            for(int i=0;i<parts;i++)
            {
                float a=180+gap+step*(i+.5f);
                var turn=Quaternion.Euler(0,a,0);
                Solid(g,turn*Vector3.forward*r+Vector3.up,new Vector3(2*r*Mathf.Sin(step/2*Mathf.Deg2Rad)+.04f,2,.12f),turn);
            }
            Light(g,new Vector3(0,2.2f,.35f),new Color(1,.74f,.42f),7,2.6f,null);
        });
        Prop("Tent",.14f,.010f,B(0,.8f,.12f,2.1f,1.6f,3.1f));
        Prop("Pallet",.08f,.012f);
        var wagon=new[]{B(0,.75f,0,3.2f,1.5f,1.9f),B(2.45f,.45f,0,1.8f,.3f,.3f)};
        Prop("WagonCovered",.24f,.010f,B(0,1.05f,0,3.3f,2.1f,1.9f),wagon[1]);
        Prop("WagonOpen",.24f,.010f,wagon);
        Prop("Cannon",.10f,.010f,B(0,.6f,-.1f,1.3f,1.2f,1.7f),B(0,.25f,1.35f,.5f,.5f,1.3f));
        Prop("Shot",.06f,.012f,B(0,.2f,0,.52f,.4f,.52f));
        Prop("Banner",.12f,.006f,B(0,1.2f,0,.3f,2.4f,.3f));
        Prop("Campfire",.10f,.010f,B(0,.3f,0,1.5f,.6f,1.5f));
        Edit("Campfire",g=>
        {
            var glow=new GameObject("Glow");
            glow.transform.SetParent(g.transform,false);
            Flames(glow.transform,new Vector3(0,.16f,0));
            var s=Smoke(glow.transform,new Vector3(0,1.05f,0));
            var m=s.main; m.startSize=new ParticleSystem.MinMaxCurve(.4f,.75f); m.startColor=new ParticleSystem.MinMaxGradient(new Color(.66f,.64f,.62f,.16f),new Color(.8f,.79f,.77f,.10f));
            Light(g,new Vector3(0,.95f,0),new Color(1,.56f,.24f),11,5.5f,null);
        });
        Prop("LogSeat",.08f,.012f,B(0,.23f,0,2,.46f,.44f));
        Prop("ScribeTable",.10f,.012f,B(0,.4f,0,1.6f,.8f,.72f));
        Prop("ScribeChest",.08f,.012f,B(0,.3f,0,.86f,.6f,.5f));
        Prop("Stool",.06f,.012f);
        Prop("Kegs",.10f,.012f,B(-.22f,.4f,.13f,1.05f,.8f,.55f),B(.77f,.22f,.06f,.72f,.44f,.58f));
        Prop("ArmsRack",.10f,.010f,B(0,.7f,0,1.9f,1.4f,.6f));
        Prop("Drum",.08f,.012f,B(0,.37f,0,.84f,.74f,.84f));
        Tool("Mace",Vector3.zero,Quaternion.identity);
        Tool("Pike",Vector3.zero,Quaternion.identity);
        Tool("Plume",Vector3.zero,Quaternion.identity);
        Looks();
        Holds();
        AssetDatabase.SaveAssets();
        Debug.Log("ART camp built");
    }

    // The reading pose needs its book. The pike stands upright in the arm that holds it, the plume sits on the rim of the hat.
    static void Holds()
    {
        var g=PrefabUtility.LoadPrefabContents(Dir+"Neighbour.prefab");
        var pose=g.GetComponent<VillagerPose>();
        var kin=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Kin.prefab").GetComponent<VillagerPose>();
        pose.book=kin.book; pose.metre=kin.metre;
        PrefabUtility.SaveAsPrefabAsset(g,Dir+"Neighbour.prefab");
        PrefabUtility.UnloadPrefabContents(g);
    }
    static (Grip mace,Grip pike,Grip plume) Carried()
    {
        var g=PrefabUtility.LoadPrefabContents(Dir+"Neighbour.prefab");
        var n=g.GetComponent<Neighbour>();
        var pose=g.GetComponent<VillagerPose>();
        var hand=pose.animator.GetBoneTransform(HumanBodyBones.RightHand);
        var head=pose.animator.GetBoneTransform(HumanBodyBones.Head);
        GameObject Thing(string t)=>AssetDatabase.LoadAssetAtPath<GameObject>(Yard+t+".prefab");
        // The hat as it is drawn on the head bone.
        var hat=pose.visual.Find("Hat_Fur").near;
        var bind=hat.sharedMesh.bindposes[Array.IndexOf(hat.bones,head)];
        var rim=hat.sharedMesh.GetTriangles(Array.IndexOf(pose.visual.Find("Hat_Fur").surfaces,"Fur")).Distinct().Select(i=>head.TransformPoint(bind.MultiplyPoint3x4(hat.sharedMesh.vertices[i]))).Select(p=>g.transform.InverseTransformPoint(p)).ToArray();
        float top=rim.Max(p=>p.y), front=rim.Max(p=>p.z);
        var side=rim.Where(p=>p.y>top-.035f && p.x<-.03f && p.x>-.075f).OrderByDescending(p=>p.z).First();
        var where=g.transform.TransformPoint(side+new Vector3(0,-.012f,.004f));
        var plume=new Grip{thing=Thing("Plume"),head=true,at=head.InverseTransformPoint(where),lie=Quaternion.Inverse(head.rotation)*(g.transform.rotation*Quaternion.Euler(0,24,0)*Quaternion.LookRotation(Vector3.forward))};
        // How the fist lies in the pose that holds things.
        var hold=AssetDatabase.LoadAllAssetsAtPath(Dir+"Villager.fbx").OfType<AnimationClip>().First(c=>c.name=="Hold");
        pose.animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        var play=UnityEngine.Playables.AnimationPlayableUtilities.PlayClip(pose.animator,hold,out var graph);
        UnityEngine.Playables.PlayableExtensions.SetTime(play,0); graph.Evaluate(0);
        var axe=n.tools[0];
        var upright=Quaternion.Inverse(hand.rotation)*g.transform.rotation;
        Debug.Log($"ART hold fist {g.transform.InverseTransformPoint(hand.TransformPoint(axe.at)):F3} axe up {hand.TransformDirection(axe.lie*Vector3.up):F2} rim top {top:F3} front {front:F3} plume {side:F3} metre {n.metre}");
        var lean=Quaternion.Slerp(axe.lie,upright,.55f);
        graph.Destroy();
        PrefabUtility.UnloadPrefabContents(g);
        return (new Grip{thing=Thing("Mace"),always=true,at=axe.at,lie=lean},new Grip{thing=Thing("Pike"),always=true,at=axe.at,lie=upright},plume);
    }

    // Tents and wagons lie on the slope as it is.
    static Transform Lean(GameObject g,float x,float z)
    {
        var t=g.transform;
        Vector3 At(float a,float b) { var p=t.TransformPoint(new Vector3(a,0,b)); return Rest(p.x,p.z); }
        var up=Vector3.Cross(At(0,z)-At(0,-z),At(x,0)-At(-x,0)).normalized;
        var middle=(At(0,z)+At(0,-z)+At(x,0)+At(-x,0))/4;
        t.SetPositionAndRotation(new Vector3(t.position.x,middle.y,t.position.z),Quaternion.FromToRotation(Vector3.up,up)*t.rotation);
        return t;
    }
    static readonly Vector2 Heart=new(-4,-73);
    public static void CampScene()
    {
        foreach(var n in new[]{"Chart.png","splat0.png","splat1.png"}) File.Copy(Plan+n,World+n,true);
        File.Copy(Plan+"woods.bytes",World+"Woods.bytes",true);
        AssetDatabase.Refresh();
        var (mace,pike,plume)=Carried();

        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        host=Object.FindAnyObjectByType<HamletServer>();
        var hamlet=GameObject.Find("Sloboda 1648").transform;
        if(hamlet.Find("Camp") is {} old) Object.DestroyImmediate(old.gameObject);
        host.sites=host.sites.Where(s=>s).ToArray();
        host.folk=host.folk.Where(n=>n).ToArray();
        at.Clear(); seats.Clear();
        place=new GameObject("Camp").transform;
        place.SetParent(hamlet,false);
        spots=new GameObject("Spots").transform;
        spots.SetParent(place,false);
        new GameObject("People").transform.SetParent(place,false);
        var land=host.land;
        land.places=land.places.Where(p=>p.name!="Військовий табір").Append(new Lands.Place{name="Військовий табір",at=Heart,radius=24,chart=true}).ToArray();
        EditorUtility.SetDirty(land);

        // The fire is the heart of the camp.
        Put("Campfire",Heart.x,Heart.y,0);
        var logs=new Dictionary<int,Transform>();
        foreach(int h in new[]{45,135,225,315}) logs[h]=Lean(Put("LogSeat",Heart.x+2.45f*Mathf.Sin(h*Mathf.Deg2Rad),Heart.y+2.45f*Mathf.Cos(h*Mathf.Deg2Rad),h),.9f,.2f);
        void Fire(string name,int log,float x)
        {
            var s=Seat(name+" seat",logs[log],x,0,180);
            Spot(name+" eats",Doing.Dine,s.position+s.forward*.72f,log+180,s);
            Spot(name+" sits",Doing.Sit,s.position+s.forward*.72f,log+180,s);
        }
        Fire("Bohdan",315,-.5f); Fire("Vyhovsky",315,.5f); Fire("Chornota",225,.5f); Fire("Cossack 1",45,.5f); Fire("Cossack 2",135,-.5f);
        Bench("Seat of the camp 1",logs[45],-.5f,0,180,.72f); Bench("Seat of the camp 2",logs[135],.5f,0,180,.72f); Bench("Seat of the camp 3",logs[225],-.5f,0,180,.72f);

        // The tent of the hetman.
        var hall=Put("Pavilion",-11.7f,-73,270).transform;
        Transform Furnish(string thing,float fx,float fz,float turn,bool solid=true)
        {
            var b=Array.Find(host.farm.build.list,q=>q.id==thing);
            var t=new GameObject(thing).transform;
            t.SetParent(place,false);
            var on=hall.TransformPoint(new Vector3(fx,0,fz));
            t.SetPositionAndRotation(Rest(on.x,on.z),hall.rotation*Quaternion.Euler(0,turn,0));
            var look=(GameObject)PrefabUtility.InstantiatePrefab(b.look,t);
            look.transform.localPosition=b.shift;
            look.transform.localRotation=Quaternion.Euler(0,b.turn,0);
            look.transform.localScale=b.look.transform.localScale*b.scale;
            if(solid) { var c=t.gameObject.AddComponent<BoxCollider>(); c.center=Vector3.up*b.size.y/2; c.size=b.size; }
            Debug.Log($"ART furniture {thing} {b.size}");
            return t;
        }
        var bed=Furnish("Bed",0,2.05f,0);
        By("Hetman bed",Doing.Sleep,hall,-.3f,1.05f,0,bed);
        Furnish("Table",1.35f,-.75f,0);
        Put("Stool",0,0,0).transform.SetPositionAndRotation(hall.TransformPoint(new Vector3(1.35f,.03f,.02f)),hall.rotation);
        By("Hetman table",Doing.Sit,hall,.55f,.35f,180,Seat("Hetman seat",hall,1.35f,.02f,180));
        Furnish("Trunk",2.05f,1.0f,270);
        Put("ArmsRack",0,0,0).transform.SetPositionAndRotation(hall.TransformPoint(new Vector3(-2.35f,.03f,-.35f)),hall.rotation*Quaternion.Euler(0,270,0));
        Put("Banner",-7.3f,-68.4f,12);
        Put("Drum",-7.4f,-77.6f,0);
        Spot("Banner stand",Doing.Stand,new Vector3(-6.9f,0,-69.9f),110);

        Spot("Road look",Doing.Stand,new Vector3(4.4f,0,-72.2f),90);

        // Small tents. Two sleep in a tent, on straw.
        Transform Tent(string name,float x,float z,float yaw,int beds)
        {
            var t=Lean(Put("Tent",x,z,yaw),1.4f,1.6f);
            var hs=Enumerable.Range(0,9).Select(i=>t.TransformPoint(new Vector3((i%3-1)*1.4f,0,(i/3-1)*1.6f))).Select(p=>Rest(p.x,p.z).y).ToArray();
            Debug.Log($"ART ground {name} {hs.Min():F2} {hs.Max():F2}");
            for(int i=0;i<beds;i++)
            {
                float side=beds==1?.35f:i==0?-.53f:.53f;
                var p=Put("Pallet",0,0,0).transform;
                p.SetPositionAndRotation(t.TransformPoint(new Vector3(side,0,.35f)),t.rotation);
                var rest=new GameObject("Rest").transform;
                rest.SetParent(p,false);
                rest.SetLocalPositionAndRotation(new Vector3(0,.24f+.17f-bedAt.y,0),Quaternion.Euler(0,90,0));
                By(name+" bed "+(i+1),Doing.Sleep,t,side,-2.35f,0,rest);
            }
            return t;
        }
        bedAt=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Neighbour.prefab").GetComponent<VillagerPose>().bedOffset;
        Tent("Scribe",-5.4f,-60.2f,0,1);
        Tent("Quarter",4.6f,-83,139,1);
        Tent("Guard A",4.8f,-63.4f,42,2);
        Tent("Guard B",-11.7f,-63.9f,320,2);

        // The table of the scribe.
        var desk=Lean(Put("ScribeTable",-1.9f,-63.4f,0),.7f,.3f);
        Put("Stool",-1.9f,-62.72f,0);
        Put("ScribeChest",-.35f,-62.8f,-12);
        var chair=Seat("Scribe seat",desk,0,.68f,180);
        By("Scribe table",Doing.Sit,desk,0,1.32f,180,chair);
        By("Scribe reads",Doing.Read,desk,0,1.32f,180,chair);
        Spot("Scribe yard",Doing.Stand,new Vector3(-3.6f,0,-65),200);

        // The stores.
        var kegs=Lean(Put("Kegs",-6.3f,-82.4f,180),.7f,.3f);
        By("Stores",Doing.Tend,kegs,0,-1f,0);
        By("Stores look",Doing.Stand,kegs,-.5f,-1.4f,180);
        Put("Barrels",-9.6f,-81.8f,215); Put("Sacks",-3.4f,-82.9f,170);

        // The wagons stand in a ring around the camp.
        Transform Wagon(string kind,float heading,float r)=>Lean(Put(kind,Heart.x+r*Mathf.Sin(heading*Mathf.Deg2Rad),Heart.y+r*Mathf.Cos(heading*Mathf.Deg2Rad),heading),1.1f,.85f);
        Wagon("WagonCovered",322,17.4f); Wagon("WagonCovered",352,18); Wagon("WagonOpen",21,18); Wagon("WagonCovered",50,17.6f);
        Wagon("WagonCovered",128,17.6f); var near=Wagon("WagonOpen",155,17); var far=Wagon("WagonCovered",183,17.4f); Wagon("WagonCovered",212,16.8f);
        Wagon("WagonOpen",238,18.4f); Wagon("WagonCovered",270,20.2f); Wagon("WagonCovered",298,19);
        By("Wagon 1",Doing.Tend,near,.2f,-1.45f,0);
        By("Wagon 2",Doing.Tend,far,-.4f,-1.45f,0);

        // The gate to the road: two cannons, two men with pikes.
        var north=Lean(Put("Cannon",7.8f,-68.2f,268),.55f,1);
        var south=Lean(Put("Cannon",7.8f,-77.8f,272),.55f,1);
        Put("Shot",5.9f,-66.7f,20); Put("Shot",5.9f,-79.4f,200);
        By("Cannon 1",Doing.Tend,north,-1.2f,.3f,90);
        By("Cannon 2",Doing.Tend,south,1.2f,.3f,270);
        Spot("Gate 1",Doing.Stand,new Vector3(10.2f,0,-70.7f),90); Spot("Gate 2",Doing.Stand,new Vector3(10.2f,0,-75.2f),90);
        Spot("Night 1",Doing.Stand,new Vector3(8.9f,0,-70.9f),90); Spot("Night 2",Doing.Stand,new Vector3(8.9f,0,-75f),90);
        Lean(Put("ArmsRack",1.4f,-66.3f,28),.8f,.3f);
        void Lantern(float x,float z,float tx,float tz)=>Put("Lantern",x,z,Mathf.Atan2(-(tz-z),tx-x)*Mathf.Rad2Deg);
        Lantern(11.2f,-69.4f,12,-73); Lantern(11.2f,-76.6f,12,-73); Lantern(-4.2f,-63.9f,-1.9f,-63.4f); Lantern(-8.2f,-81.4f,-6.3f,-81.4f);

        // Two who stop to talk.
        {
            var a=new Vector3(-7.7f,0,-74.9f); var b=new Vector3(-6.7f,0,-75.3f);
            float yaw=Mathf.Atan2(b.x-a.x,b.z-a.z)*Mathf.Rad2Deg;
            var p=Spot("Talk Bohdan",Doing.Talk,a,yaw); var q=Spot("Talk Vyhovsky",Doing.Talk,b,yaw+180);
            p.rest=q.transform; q.rest=p.transform;
        }

        // Three offices known from the sources, see Docs/Research/leaders-1648.md. The four cossacks are ours.
        var people=new List<Neighbour>
        {
            Person("Богдан Хмельницький","гетьман","Folk_Hetman",false,"Hetman",(6,"Banner stand"),(8.4f,"Hetman table"),(11.3f,"Talk Bohdan"),(12.6f,"Bohdan eats"),(13.6f,"Banner stand|Road look"),(15.8f,"Hetman table"),(19,"Bohdan sits"),(22.4f,"Hetman bed")),
            Person("Іван Виговський","писар","Folk_Scribe",false,"Scribe",(6.4f,"Scribe yard"),(7.4f,"Scribe table"),(11.3f,"Talk Vyhovsky"),(12.6f,"Vyhovsky eats"),(13.5f,"Scribe reads"),(15,"Scribe table"),(19.2f,"Vyhovsky sits"),(22,"Scribe bed 1")),
            Person("Іван Чорнота","обозний","Folk_Quarter",false,"Quarter",(5.7f,"Wagon 1"),(8,"Stores"),(10.4f,"Wagon 2|Cannon 2"),(12.5f,"Chornota eats"),(13.4f,"Stores look"),(15.8f,"Cannon 2|Wagon 1"),(18.7f,"Chornota sits"),(21.6f,"Quarter bed 1")),
            Person("Данило","вартовий","Folk_Guard1",false,"Guard",(6,"Gate 1"),(12,"Gate 1"),(18,"Cossack 1 eats"),(19.2f,"Cossack 1 sits"),(22,"Guard A bed 1")),
            Person("Семен","вартовий","Folk_Guard2",false,"Guard",(6,"Gate 2"),(12,"Gate 2"),(18.1f,"Cossack 2 eats"),(19.4f,"Cossack 2 sits"),(21.8f,"Guard A bed 2")),
            Person("Яків","вартовий","Folk_Guard3",false,"Guard",(6.4f,"Cossack 1 eats"),(7.2f,"Guard B bed 1"),(13.8f,"Cannon 1"),(15.4f,"Cossack 1 sits"),(17.3f,"Night 1")),
            Person("Грицько","вартовий","Folk_Guard4",false,"Guard",(6.4f,"Cossack 2 eats"),(7.1f,"Guard B bed 2"),(13.9f,"Wagon 2"),(15.6f,"Cossack 2 sits"),(17.3f,"Night 2"))
        };
        for(int i=0;i<people.Count;i++)
        {
            people[i].tools=i==0?new[]{mace,plume}:i>2?new[]{pike}:Array.Empty<Grip>();
            EditorUtility.SetDirty(people[i]);
            PrefabUtility.RecordPrefabInstancePropertyModifications(people[i]);
        }
        host.folk=host.folk.Concat(people).ToArray();
        host.sites=host.sites.Concat(seats).ToArray();
        host.camp=Rect.MinMaxRect(-25,-94,14,-53);
        EditorUtility.SetDirty(host);

        Physics.SyncTransforms();
        BuildWorld.Bake(hamlet,Object.FindAnyObjectByType<Forest>());
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"ART camp {people.Count} people, all {host.folk.Length}, tris {place.GetComponentsInChildren<MeshFilter>().Where(m=>!m.name.EndsWith("_far")).Sum(m=>m.sharedMesh.triangles.Length/3)}");
        Reach();
    }
    static Vector3 bedAt;
}
