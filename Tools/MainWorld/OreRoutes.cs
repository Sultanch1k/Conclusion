using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Conclusion.World;
using Unity.AI.Navigation;
public static class OreRoutes
{
    public static void Fix()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        foreach(var s in Object.FindObjectsByType<WorldSite>())
        {
            if(s.kind is SiteKind.Ore or SiteKind.Coal or SiteKind.Sulfur or SiteKind.Saltpeter)
            {
                s.transform.position=new Vector3(s.kind switch { SiteKind.Ore=>6,SiteKind.Coal=>9,SiteKind.Sulfur=>14,_=>17 },0,-17.8f);
                s.access.localPosition=new Vector3(0,0,1.66f);
            }
        }
        var surface=Object.FindAnyObjectByType<NavMeshSurface>();
        Physics.SyncTransforms();
        surface.BuildNavMesh();
        AssetDatabase.CreateAsset(surface.navMeshData,"Assets/Hamlet/HamletNav.asset");
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        SliceAudit.Check();
    }
}
