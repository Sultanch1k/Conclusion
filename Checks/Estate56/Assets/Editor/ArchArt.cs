// Block 65: landmarks, gardens and trees of the streets. CHECK COPY only. -executeMethod ArchArt.Build
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static partial class FolkArt
{
    public static void Arch(string set,string json)
    {
        var mi=Import(Source+set,Yard+set); mi.materialImportMode=ModelImporterMaterialImportMode.ImportStandard; mi.importAnimation=false; mi.isReadable=false; mi.SaveAndReimport();
        Homestead.Colors(Source+json); kit=AssetDatabase.LoadAssetAtPath<GameObject>(Yard+set).GetComponentsInChildren<MeshRenderer>(true).ToDictionary(r=>r.name); Directory.CreateDirectory("Assets/Resources/Arch");
        foreach(var id in kit.Keys.Where(k=>!k.EndsWith("_far")).ToArray())
        {
            var root=new GameObject(id); var group=root.AddComponent<LODGroup>(); Renderer One(string n) { var src=kit[n]; var g=new GameObject(n); g.transform.SetParent(root.transform,false); g.transform.localRotation=Quaternion.Euler(0,180,0)*src.transform.localRotation; g.transform.localScale=src.transform.lossyScale; g.AddComponent<MeshFilter>().sharedMesh=src.GetComponent<MeshFilter>().sharedMesh; var r=g.AddComponent<MeshRenderer>(); r.sharedMaterials=src.sharedMaterials.Select(m=>Homestead.Paint(m.name.Split(' ')[0])).ToArray(); return r; }
            var near=One(id); var far=One(id+"_far"); far.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; bool great=id.StartsWith("Arch_") || id.EndsWith("_S") && id.StartsWith("In_"), small=id is "Seat65" or "Lamp65" || id.StartsWith("In_") && !id.EndsWith("_S"); group.SetLODs(new[]{new LOD(great?.16f:small?.07f:.13f,new[]{near}),new LOD(great?.008f:small?.018f:.022f,new[]{far})}); group.RecalculateBounds();
            foreach(var m in near.sharedMaterials) { if(m.name.Contains("A65Gold") || m.name.Contains("A65Copper") || m.name.Contains("A65Steel") || m.name.Contains("A65Bronze")) { m.SetFloat("_Metallic",.35f); m.SetFloat("_Smoothness",.55f); } if(m.name.Contains("A65Glow")) { m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None; m.SetColor("_EmissionColor",new Color(1.6f,1.0f,.35f)); } if(m.name.Contains("A65Water")) { m.SetFloat("_Smoothness",.85f); } EditorUtility.SetDirty(m); }
            PrefabUtility.SaveAsPrefabAsset(root,"Assets/Resources/Arch/"+id+".prefab"); Debug.Log($"ART {id} {near.bounds.min} {near.bounds.max}"); Object.DestroyImmediate(root);
        }
        AssetDatabase.SaveAssets(); Debug.Log("ART arch done "+set+"");
    }
}
public static class ArchArt { public static void Build() { FolkArt.Arch("Arch.fbx","arch.json"); FolkArt.Arch("Inside.fbx","inside.json"); } }
