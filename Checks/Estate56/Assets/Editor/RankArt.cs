// Block 31: signs of service at the belt, and the places of the patrol. CHECK COPY only.
// -executeMethod FolkArt.RankBuild (models, prefabs), then FolkArt.RankScene (MainWorld: who goes where, places of the patrol, signs).
// If CampScene is ever run again, RankScene has to follow it.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Conclusion.World;
using Object=UnityEngine.Object;

public static partial class FolkArt
{
    static readonly string[] Signs={"Pirnach","PenCase","Keys"};
    public static void RankBuild()
    {
        var mi=Import(Source+"Rank.fbx",Yard+"Rank.fbx");
        mi.animationType=ModelImporterAnimationType.None;
        mi.importNormals=ModelImporterNormals.Import;
        mi.importTangents=ModelImporterTangents.None;
        mi.importCameras=mi.importLights=false;
        mi.isReadable=true;
        mi.SaveAndReimport();
        Homestead.Colors(Source+"rank.json");
        kit=AssetDatabase.LoadAssetAtPath<GameObject>(Yard+"Rank.fbx").GetComponentsInChildren<MeshRenderer>(true).ToDictionary(r=>r.name);
        foreach(var n in Signs) Tool(n,Vector3.zero,Quaternion.identity);
        AssetDatabase.SaveAssets();
        Debug.Log("ART ranks built");
    }

    // How far the clothes stand off the hips in this direction, at the height of the belt.
    static float Girth(GameObject body,Transform hips,float turn,float up,out string widest)
    {
        var visual=body.GetComponent<VillagerPose>().visual;
        var way=Quaternion.Euler(0,turn,0)*Vector3.forward;
        var list=new List<(float r,string name)>();
        foreach(var path in AssetDatabase.FindAssets("t:CharacterOutfit",new[]{Dir+"Outfits"}).Select(AssetDatabase.GUIDToAssetPath))
        {
            var look=AssetDatabase.LoadAssetAtPath<CharacterOutfit>(path);
            if(!(look.name.StartsWith("Hero") || look.name.StartsWith("Guest") || look.name.StartsWith("Folk_Guard"))) continue;
            float most=0;
            foreach(var part in visual.wardrobe)
            {
                if(Array.IndexOf(look.parts,part.name)<0) continue;
                var mesh=part.near.sharedMesh;
                var bones=part.near.bones; var binds=mesh.bindposes; var weights=mesh.boneWeights; var points=mesh.vertices;
                for(int i=0;i<points.Length;i++)
                {
                    // Sleeves are not the belly.
                    var bone=bones[weights[i].boneIndex0].name.ToLower();
                    if(bone.Contains("arm") || bone.Contains("hand") || bone.Contains("finger") || bone.Contains("shoulder")) continue;
                    var p=body.transform.InverseTransformPoint((bones[weights[i].boneIndex0].localToWorldMatrix*binds[weights[i].boneIndex0]).MultiplyPoint3x4(points[i]))-body.transform.InverseTransformPoint(hips.position);
                    if(Mathf.Abs(p.y-up)>.05f) continue;
                    p.y=0;
                    if(Vector3.Angle(p,way)<14) most=Mathf.Max(most,Vector3.Dot(p,way));
                }
            }
            list.Add((most,look.name));
        }
        widest=string.Join(" ",list.OrderBy(x=>x.r).Select(x=>$"{x.name}={x.r:F3}"));
        return list.Select(x=>x.r).OrderBy(x=>x).ElementAt(list.Count/2);
    }

    public static void RankScene()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        host=Object.FindAnyObjectByType<HamletServer>();
        place=GameObject.Find("Sloboda 1648").transform.Find("Camp");
        spots=place.Find("Spots");
        if(spots.Find("Patrol") is {} old) Object.DestroyImmediate(old.gameObject);
        at.Clear();
        foreach(var s in spots.GetComponentsInChildren<Standing>()) at[s.name]=s;
        var all=spots;
        spots=new GameObject("Patrol").transform;
        spots.SetParent(all,false);

        // Two at the bridge, two at the southern way out of the hamlet, two at the gate of every lot. They look outwards.
        var watch=new List<Standing>();
        void Pair(string name,Vector3 a,Vector3 b,float yaw)
        {
            foreach(var (p,i) in new[]{(a,1),(b,2)})
            {
                var g=host.land.Rest(p);
                if(!NavMesh.SamplePosition(g,out var hit,1.2f,NavMesh.AllAreas)) throw new Exception("No ground for "+name+" "+i);
                watch.Add(Spot($"{name} {i}",Doing.Stand,hit.position,yaw));
                Debug.Log($"ART watch {name} {i} moved {Vector3.Distance(hit.position,g):F2} at {hit.position:F1}");
            }
        }
        Pair("Bridge watch",new(85.4f,0,8.9f),new(85.6f,0,15.4f),90);
        Pair("Yard watch",new(14.4f,0,-15.6f),new(19.4f,0,-15.2f),180);
        foreach(var l in host.land.lots)
        {
            var inward=new Vector3(l.inward.x,0,l.inward.y); var side=new Vector3(l.inward.y,0,-l.inward.x)*2.9f;
            var gate=new Vector3(l.gate.x,0,l.gate.y)-inward*1.3f;
            Pair(l.name+" watch",gate+side,gate-side,Mathf.Atan2(-inward.x,-inward.z)*Mathf.Rad2Deg);
        }
        host.watch=watch.ToArray();

        // By day one of them keeps the gate and one goes where the patrol is sent, by night the other two do the same.
        void Day(string who,int beat,params (float from,string spots,bool duty)[] day)
        {
            var n=Array.Find(host.folk,x=>x.called==who);
            n.beat=beat;
            n.day=day.Select(d=>new Stint{from=d.from,duty=d.duty,spots=d.spots.Split('|').Select(s=>at[s]).ToArray()}).ToArray();
            EditorUtility.SetDirty(n);
            PrefabUtility.RecordPrefabInstancePropertyModifications(n);
        }
        Day("Данило",0,(6,"Gate 1",true),(18,"Cossack 1 eats",false),(19.2f,"Cossack 1 sits",false),(22,"Guard A bed 1",false));
        Day("Семен",0,(6,"Gate 2",false),(18.1f,"Cossack 2 eats",false),(19.4f,"Cossack 2 sits",false),(21.8f,"Guard A bed 2",false));
        Day("Яків",0,(6.4f,"Cossack 1 eats",false),(7.2f,"Guard B bed 1",false),(13.8f,"Cannon 1",false),(15.4f,"Cossack 1 sits",false),(17.3f,"Night 1",false));
        Day("Грицько",1,(6.4f,"Cossack 2 eats",false),(7.1f,"Guard B bed 2",false),(13.9f,"Wagon 2",false),(15.6f,"Cossack 2 sits",false),(17.3f,"Night 2",true));

        // The signs at the belt: the mace on the left, the case and the keys on the right, all a little to the front.
        var body=PrefabUtility.LoadPrefabContents(Dir+"Companion.prefab");
        var hips=body.GetComponent<VillagerPose>().animator.GetBoneTransform(HumanBodyBones.Hips);
        Badge Sign(string rank,string thing,float turn,float up,float lean)
        {
            float r=Girth(body,hips,turn,up,out var all31);
            Debug.Log($"ART girth {rank} {r:F3}: {all31}");
            var world=hips.position+body.transform.rotation*(Quaternion.Euler(0,turn,0)*Vector3.forward*(r+.008f)+Vector3.up*up);
            var lie=body.transform.rotation*Quaternion.Euler(0,turn,0)*Quaternion.Euler(0,0,lean);
            return new Badge{rank=rank,thing=AssetDatabase.LoadAssetAtPath<GameObject>(Yard+thing+".prefab"),at=hips.InverseTransformPoint(world),lie=Quaternion.Inverse(hips.rotation)*lie};
        }
        host.badges=new[]{Sign("Otaman","Pirnach",-52,.07f,24),Sign("Penman","PenCase",48,.05f,0),Sign("Steward","Keys",48,.05f,0)};
        PrefabUtility.UnloadPrefabContents(body);
        EditorUtility.SetDirty(host);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        // Everybody of the patrol can walk from the camp to his place.
        var path=new NavMeshPath();
        NavMesh.SamplePosition(at["Gate 1"].transform.position,out var from,2,NavMesh.AllAreas);
        foreach(var s in watch)
        {
            bool ok=NavMesh.CalculatePath(from.position,s.transform.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete;
            if(!ok) Debug.Log("ART ERROR no way to "+s.name);
        }
        Debug.Log($"ART ranks scene {watch.Count} places, {host.badges.Length} signs");
    }
}
