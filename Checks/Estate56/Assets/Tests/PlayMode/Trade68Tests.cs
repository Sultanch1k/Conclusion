using System.Collections;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

// Block 68: fourteen trades stand in real houses, their people can be reached, nobody is shut inside a wall.
public sealed class Trade68Tests : Wire48Base
{
    [OneTimeSetUp] public void On()=>HamletServer.Market56Wanted=true;
    [OneTimeTearDown] public void Off()=>HamletServer.Market56Wanted=null;

    [UnityTest,Timeout(300000)] public IEnumerator EveryTradeHasAHouseAndAWayToItsKeeper()
    {
        yield return Until(()=>Trade68.All.Count>0,30); yield return new WaitForSeconds(4);
        Assert.AreEqual(Trade68.Plans.Count,Trade68.All.Count); Assert.IsTrue(Trade68.All.All(g=>g && g.GetComponentInChildren<LODGroup>()));
        foreach(var g in Trade68.All)
        {
            string id=g.name.Replace("Trade 68 ",""); var hall=Trade68.HallOf(g.transform.parent.Find("Things")); Assert.IsFalse(hall && hall.enabled,"the box of the old house is gone: "+id);
            foreach(var n in host.folk.Where(n=>n && Vector3.Distance(n.transform.position,g.transform.position)<12)) { var q=n.transform.position+Vector3.up; Assert.IsFalse(g.GetComponentsInChildren<BoxCollider>().Any(b=>b.ClosestPoint(q)==q),n.name+" in the wall of "+id); }
            foreach(var s in Object.FindObjectsByType<Standing>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(s=>s.name.StartsWith(id+" ")))
            {
                var from=host.land.Rest(g.transform.position+g.transform.forward*11); Assert.IsTrue(NavMesh.SamplePosition(from,out var a,3,NavMesh.AllAreas),"no ground before "+id); Assert.IsTrue(NavMesh.SamplePosition(s.transform.position,out var b,1.2f,NavMesh.AllAreas),"no ground at "+s.name);
                var way=new NavMeshPath(); NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,way); Assert.AreEqual(NavMeshPathStatus.PathComplete,way.status,"the way to "+s.name);
            }
        }
    }
    [UnityTest,Timeout(300000)] public IEnumerator TheRawThingsAreGone()
    {
        yield return Until(()=>Trade68.Stood.Count>0,30); yield return new WaitForSeconds(3); foreach(var k in new[]{"Camel","FurRack","Chair","Chaika","TaxDesk","NagRail"}) Assert.IsTrue(Trade68.Stood.Any(g=>g && g.name==k+" 68"),k);
        foreach(var f in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Where(f=>f.sharedMesh && f.sharedMesh.name=="Inn")) Assert.AreEqual(f.sharedMesh.subMeshCount,f.GetComponent<MeshRenderer>().sharedMaterials.Length);
        Assert.IsFalse(Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Any(t=>t.name=="Post horse")); Assert.Greater(Object.FindObjectsByType<Mount>(FindObjectsSortMode.None).Count(m=>m.name=="Post horse 68"),4);
    }
}
