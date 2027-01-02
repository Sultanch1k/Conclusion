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
        var houses = Object.FindObjectsByType<House>();
        Assert.AreEqual(1, houses.Count(h => h.standing && h.whose == -1), "Beds are the first furniture of this house");
        Assert.AreEqual(11+15, houses.Count(h => h.standing && h.whose == House.Foreign && !h.dark), "Five families of the settlement, six of the town and fifteen beyond");
        Assert.AreEqual(1, houses.Count(h => h.dark), "The old adit is a room without windows");
        Assert.AreEqual(20, sites.Single(s => s.kind == SiteKind.Pantry).units);
        Assert.True(sites.Any(s => s.kind == SiteKind.Berries));
        Assert.True(sites.Any(s => s.kind == SiteKind.Timber));
    }

    [Test] public void Navigation()
    {
        Assert.NotNull(Object.FindAnyObjectByType<NavMeshSurface>().navMeshData);
        Assert.False(NavMesh.SamplePosition(new Vector3(15,0,-5), out _, 1, NavMesh.AllAreas));
        // The room can be walked, its walls are cut out when the world starts (HousePlayTests).
        var path = new NavMeshPath();
        var inside = new Vector3(0,0,10);
        Assert.True(NavMesh.CalculatePath(new Vector3(0,0,3),inside,NavMesh.AllAreas,path));
        Assert.AreEqual(NavMeshPathStatus.PathComplete,path.status);
        Assert.Less(Vector3.Distance(path.corners.Last(),inside),.6f);
    }

    // The trunks are made when a game starts, so a careless bake forgets them.
    [Test] public void NobodyWalksThroughTrees()
    {
        var woods = Object.FindAnyObjectByType<Forest>();
        woods.Near(Vector3.zero, 1); // reads the plan of the forest
        int trees = 0, open = 0;
        for (int id = 0; id < woods.Count; id += 5)
        {
            var at = woods.Place(id);
            if (woods.Of(id) == null || woods.Of(id).trunk <= 0 || woods.Of(id).tall < 2 || Mathf.Max(Mathf.Abs(at.x),Mathf.Abs(at.z)) > 190) continue;
            trees++;
            if (NavMesh.SamplePosition(at, out _, .12f, NavMesh.AllAreas)) open++;
        }
        Assert.Greater(trees, 300);
        Assert.AreEqual(0, open, "of " + trees);
    }

    // A step is 35 cm. With a higher one the ways lead over barrows, benches and tables.
    [Test] public void NobodyClimbsOverThings()
    {
        Physics.SyncTransforms();
        var things = Object.FindObjectsByType<Collider>().Where(c => !c.isTrigger && (c.name is "wheelbarrow" or "Table" or "Seat")).ToArray();
        Assert.Greater(things.Length, 10);
        foreach (var c in things)
        {
            var top = new Vector3(c.bounds.center.x, c.bounds.max.y, c.bounds.center.z);
            Assert.False(NavMesh.SamplePosition(top, out _, .2f, NavMesh.AllAreas), c.name + " " + top);
        }
    }

    [Test] public void AllSitesReachable()
    {
        // The engine gives up on very long ways: a far place is reached over the nearer ones.
        var known = new System.Collections.Generic.List<Vector3>{new Vector3(0,0,-7)};
        foreach (var s in sites.OrderBy(s => s.access.position.sqrMagnitude))
        {
            var path = new NavMeshPath();
            foreach (var k in known.OrderBy(k => (k-s.access.position).sqrMagnitude).Take(40).Append(known[0])) if (NavMesh.CalculatePath(k, s.access.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete) break;
            known.Add(s.access.position);
            Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, s.name);
            Assert.Less(Vector3.Distance(path.corners.Last(),s.access.position),.4f, s.name);
        }
    }
}
