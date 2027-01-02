// Editor-only step for block 39. CHECK COPY: -executeMethod FairArt.Build gives each of the four traders of the market days a trade of his own.
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Conclusion.World;

public static class FairArt
{
    public static void Build()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        foreach(var (called,home) in new[]{("Панас","Potter"),("Дорош","Beekeeper"),("Настя","Weaver"),("Гнат","Carter")})
        {
            var n=Object.FindObjectsByType<Neighbour>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(x=>x.passing && x.called==called);
            n.home=home;
            EditorUtility.SetDirty(n);
            PrefabUtility.RecordPrefabInstancePropertyModifications(n);
            Debug.Log("ART "+called+" "+home);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }
}
