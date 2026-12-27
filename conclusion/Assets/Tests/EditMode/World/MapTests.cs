using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using Unity.AI.Navigation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

public class MapTests
{
    WorldSite[] sites;
    [OneTimeSetUp] public void Load()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        sites = Object.FindObjectsByType<WorldSite>();
    }

    [Test] public void Household()
    {
        Assert.AreEqual(2, sites.Count(s => s.kind == SiteKind.Field));
        Assert.GreaterOrEqual(sites.Count(s => s.kind == SiteKind.Bed), 2);
        Assert.AreEqual(20, sites.Single(s => s.kind == SiteKind.Pantry).units);
        Assert.True(sites.Any(s => s.kind == SiteKind.Berries));
        Assert.True(sites.Any(s => s.kind == SiteKind.Timber));
    }

    [Test] public void Navigation()
    {
        Assert.NotNull(Object.FindAnyObjectByType<NavMeshSurface>().navMeshData);
        Assert.False(NavMesh.SamplePosition(new Vector3(15,0,-5), out _, 1, NavMesh.AllAreas));
        var path = new NavMeshPath();
        NavMesh.CalculatePath(new Vector3(-5,0,10),new Vector3(5,0,10),NavMesh.AllAreas,path);
        Assert.AreEqual(NavMeshPathStatus.PathComplete,path.status);
        Assert.True(path.corners.Any(p => Mathf.Abs(p.z - 10) > 2.3f));
        Assert.True(NavMesh.Raycast(new Vector3(-5,0,10),new Vector3(5,0,10),out _,NavMesh.AllAreas));
        var inside = new Vector3(0,0,10);
        bool reachable = NavMesh.CalculatePath(new Vector3(-5,0,10),inside,NavMesh.AllAreas,path)
            && path.status == NavMeshPathStatus.PathComplete && Vector3.Distance(path.corners.Last(),inside)<.6f;
        Assert.False(reachable, string.Join(" / ",path.corners));
    }

    [Test] public void AllSitesReachable()
    {
        foreach (var s in sites)
        {
            var path = new NavMeshPath();
            Assert.True(NavMesh.CalculatePath(new Vector3(0,0,-7), s.access.position, NavMesh.AllAreas, path), s.name);
            Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, s.name);
            Assert.Less(Vector3.Distance(path.corners.Last(),s.access.position),.4f, s.name);
        }
    }
}
