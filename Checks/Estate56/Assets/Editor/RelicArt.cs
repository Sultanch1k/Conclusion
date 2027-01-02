// Block 58: the eight great things. CHECK COPY only. -executeMethod RelicArt.Build
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Conclusion.World;
using Object=UnityEngine.Object;

public static partial class FolkArt
{
    static Vector3 Front(GameObject body,Transform bone,float turn,float up,float wide,string[] skip)
    {
        var visual=body.GetComponent<VillagerPose>().visual; var way=Quaternion.Euler(0,turn,0)*Vector3.forward; var list=new System.Collections.Generic.List<float>();
        foreach(var look in AssetDatabase.FindAssets("t:CharacterOutfit",new[]{Dir+"Outfits"}).Select(g=>AssetDatabase.LoadAssetAtPath<CharacterOutfit>(AssetDatabase.GUIDToAssetPath(g))))
        {
            if(!(look.name.StartsWith("Hero") || look.name.StartsWith("Guest"))) continue;
            float most=0;
            foreach(var part in visual.wardrobe)
            {
                if(Array.IndexOf(look.parts,part.name)<0) continue;
                var mesh=part.near.sharedMesh; var bones=part.near.bones; var binds=mesh.bindposes; var weights=mesh.boneWeights; var points=mesh.vertices;
                for(int i=0;i<points.Length;i++)
                {
                    var b=bones[weights[i].boneIndex0]; var name=b.name.ToLower(); if(skip.Any(name.Contains)) continue;
                    var p=body.transform.InverseTransformPoint((b.localToWorldMatrix*binds[weights[i].boneIndex0]).MultiplyPoint3x4(points[i]))-body.transform.InverseTransformPoint(bone.position);
                    if(Mathf.Abs(p.y-up)>wide) continue; p.y=0;
                    if(Vector3.Angle(p,way)<16) most=Mathf.Max(most,Vector3.Dot(p,way));
                }
            }
            if(most>0) list.Add(most);
        }
        list.Sort(); float r=list.Count==0?.15f:list[(int)(list.Count*.8f)];
        Debug.Log($"ART relic girth {bone.name} turn {turn} up {up}: {(list.Count>0?list[0]:0):F3} .. {(list.Count>0?list[^1]:0):F3} of {list.Count}, took {r:F3}");
        return way*r+Vector3.up*up;
    }
    public static void Relics()
    {
        var mi=Import(Source+"Relic.fbx",Yard+"Relic.fbx"); mi.materialImportMode=ModelImporterMaterialImportMode.ImportStandard; mi.importAnimation=false; mi.isReadable=false; mi.SaveAndReimport();
        Homestead.Colors(Source+"relic.json");
        kit=AssetDatabase.LoadAssetAtPath<GameObject>(Yard+"Relic.fbx").GetComponentsInChildren<MeshRenderer>(true).ToDictionary(r=>r.name);
        Directory.CreateDirectory("Assets/Resources/Relics");
        var body=PrefabUtility.LoadPrefabContents(Dir+"Companion.prefab"); var animator=body.GetComponent<VillagerPose>().animator;
        Transform Bone(HumanBodyBones b)=>animator.GetBoneTransform(b) ?? animator.GetBoneTransform(HumanBodyBones.Chest);
        var neck=Bone(HumanBodyBones.Neck).position.y; var chest=Bone(HumanBodyBones.UpperChest).position.y; Debug.Log($"ART relic neck over chest {neck-chest:F3}");
        void Make(string id,HumanBodyBones bone,float turn,float up,float lean,float wide,float off,float pitch=0)
        {
            Tool("Relic_"+id,Vector3.zero,Quaternion.identity);
            var root=PrefabUtility.LoadPrefabContents(Yard+"Relic_"+id+".prefab"); var b=Bone(bone);
            var at=Front(body,b,turn,up,wide,new[]{"arm","hand","finger","thumb","head","neck","leg","shoulder"});
            var way=Quaternion.Euler(0,turn,0)*Vector3.forward;
            var t=root.AddComponent<RelicThing>(); t.bone=bone; t.at=b.InverseTransformPoint(b.position+body.transform.rotation*(at+way*off)); t.lie=Quaternion.Inverse(b.rotation)*body.transform.rotation*Quaternion.Euler(0,turn,0)*Quaternion.Euler(-pitch,0,0)*Quaternion.Euler(0,0,lean);
            // The hilt looks forward, the point back.
            if(id=="Sabre") foreach(Transform c in root.transform) c.localScale=new Vector3(-1,1,1);
            foreach(var r in root.GetComponentsInChildren<MeshRenderer>()) foreach(var m in r.sharedMaterials) Shine(m);
            PrefabUtility.SaveAsPrefabAsset(root,"Assets/Resources/Relics/Relic_"+id+".prefab"); PrefabUtility.UnloadPrefabContents(root); AssetDatabase.DeleteAsset(Yard+"Relic_"+id+".prefab");
        }
        float top=neck-chest;
        Make("Pernach",HumanBodyBones.Hips,62,.07f,-18,.05f,.02f);
        Make("Sabre",HumanBodyBones.Hips,-82,.06f,0,.05f,.02f);
        Make("Dagger",HumanBodyBones.Hips,16,.08f,-12,.05f,.012f);
        Make("Fang",HumanBodyBones.UpperChest,0,top-.13f,0,.05f,.008f,16);
        Make("Clasp",HumanBodyBones.UpperChest,0,top-.10f,0,.05f,.008f);
        Make("Torc",HumanBodyBones.UpperChest,0,top-.09f,0,.05f,.004f,24);
        Make("Pectoral",HumanBodyBones.UpperChest,0,top-.10f,0,.05f,.008f,26);
        Make("Sword",HumanBodyBones.UpperChest,180,top-.20f,0,.10f,.03f);
        PrefabUtility.UnloadPrefabContents(body); AssetDatabase.SaveAssets(); Debug.Log("ART relics done");
    }
    static void Shine(Material m)
    {
        void Set(float metal,float smooth,Color? glow=null) { m.SetFloat("_Metallic",metal); m.SetFloat("_Smoothness",smooth); if(glow is {} g) { m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None; m.SetColor("_EmissionColor",g); } EditorUtility.SetDirty(m); }
        switch(m.name)
        {
            case "Gold": Set(.55f,.68f,new Color(.16f,.09f,.015f)); break; case "GoldOld": Set(.5f,.55f); break; case "SilverFine": Set(.5f,.66f); break;
            case "Diamond": Set(.1f,.95f,new Color(.55f,.68f,.8f)); break; case "Ruby": Set(.1f,.92f,new Color(.42f,.02f,.05f)); break; case "Emerald": Set(.1f,.92f,new Color(.02f,.30f,.13f)); break;
            case "Turquoise": Set(0,.7f); break; case "Scabbard": Set(0,.4f); break;
        }
    }
}
public static class RelicArt { public static void Build()=>FolkArt.Relics(); }
