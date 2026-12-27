using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.AI.Navigation;
using UnityEngine;
public static class FixSurface
{
    public static void Bake()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        foreach(var box in Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None))
        {
            if(box.name=="Grassland") continue;
            var volume=new GameObject("Excluded footprint").AddComponent<NavMeshModifierVolume>();
            volume.transform.SetParent(box.transform,false);
            volume.transform.localPosition=box.center;
            volume.size=new Vector3(box.size.x,box.size.y+2,box.size.z);
            volume.area=1;
        }
        var surface=Object.FindFirstObjectByType<NavMeshSurface>();
        Physics.SyncTransforms();
        surface.BuildNavMesh();
        AssetDatabase.CreateAsset(surface.navMeshData,"Assets/Hamlet/HamletNav.asset");
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        SliceAudit.Check();
    }
}
