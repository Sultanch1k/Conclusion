// Editor-only step for block 23. CHECK COPY: -executeMethod WildArt.Build says what the trees, bushes and boulders of the forest give.
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Conclusion.World;

public static class WildArt
{
    const string dir="Assets/Art/Village/";
    static Shape Of(Renderer r)=>new(){mesh=r.GetComponent<MeshFilter>().sharedMesh,materials=r.sharedMaterials,lie=r.transform.root.worldToLocalMatrix*r.transform.localToWorldMatrix};
    // The berries are a model of their own that lies over the bush. Here both become one shape.
    static Shape Both(int level)
    {
        Renderer R(string n)=>AssetDatabase.LoadAssetAtPath<GameObject>(dir+n+".prefab").GetComponent<LODGroup>().GetLODs()[level].renderers[0];
        var parts=new[]{Of(R("Bush")),Of(R("Berries"))};
        var path=dir+"BerryBush"+level+".asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path); bool fresh=!mesh; if(fresh) mesh=new Mesh(); mesh.Clear(); mesh.name="BerryBush"+level;
        mesh.CombineMeshes(parts.Select(p=>new CombineInstance{mesh=p.mesh,transform=p.lie}).ToArray(),false,true);
        mesh.RecalculateBounds();
        if(fresh) AssetDatabase.CreateAsset(mesh,path); else { EditorUtility.SetDirty(mesh); AssetDatabase.SaveAssetIfDirty(mesh); }
        Debug.Log("ART "+mesh.name+" parts "+mesh.subMeshCount+" of "+parts.Sum(p=>p.mesh.subMeshCount)+" bounds "+mesh.bounds);
        return new Shape{mesh=mesh,materials=parts.SelectMany(p=>p.materials).ToArray()};
    }
    public static void Build()
    {
        AssetDatabase.Refresh();
        var ai=(AudioImporter)AssetImporter.GetAtPath("Assets/Art/Sounds/fall.wav");
        var like=(AudioImporter)AssetImporter.GetAtPath("Assets/Art/Sounds/musket.wav");
        ai.forceToMono=like.forceToMono; ai.defaultSampleSettings=like.defaultSampleSettings; ai.SaveAndReimport();
        var kit=AssetDatabase.LoadAssetAtPath<SoundKit>("Assets/Art/Sounds/SoundKit.asset");
        kit.fall=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/Sounds/fall.wav");
        EditorUtility.SetDirty(kit); AssetDatabase.SaveAssetIfDirty(kit);

        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        var forest=Object.FindAnyObjectByType<Forest>();
        forest.kinds=forest.kinds.Where(k=>k.name!="Berries").Append(new Forest.Kind{name="Berries",near=Both(0),far=Both(1),trunk=0,crown=0,simple=14,gone=95}).ToArray();
        foreach(var k in forest.kinds)
        {
            if(k.name.StartsWith("Fir_") || k.name.StartsWith("Tree_")) { k.gives=SiteKind.Timber; k.units=6; k.hours=96; k.spent="Stump"; }
            if(k.name=="Outcrop") { k.gives=SiteKind.Stone; k.units=8; k.hours=72; k.spent="RiverStone"; }
            if(k.name=="Berries") { k.gives=SiteKind.Berries; k.units=3; k.hours=48; k.spent="Bush"; }
            if(k.name=="Bush") { k.rich="Berries"; k.every=3; }
            Debug.Log($"ART {k.name} gives {k.gives} {k.units} hours {k.hours} spent {k.spent} rich {k.rich} mesh {(k.near.mesh?k.near.mesh.vertexCount:0)}/{(k.far.mesh?k.far.mesh.vertexCount:0)} materials {string.Join(" ",k.near.materials.Select(m=>m.name))} lie {k.near.lie.rotation.eulerAngles} {k.near.lie.lossyScale}");
        }
        EditorUtility.SetDirty(forest);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("ART saved "+EditorSceneManager.SaveScene(scene));
    }
}
