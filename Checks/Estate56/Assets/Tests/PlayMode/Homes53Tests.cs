#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using System.Reflection;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

// Free yards: houses are solid, some can be entered and differ inside, and a settler gets an empty yard.
public class Homes53Tests : Wire48Base
{
    const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    [UnityTest,Timeout(300000)] public IEnumerator HousesAreSolidAndGiveWayToASettler()
    {
        yield return Until(()=>host.Bag[Item.Horse]==1,5); yield return new WaitForSeconds(2);
        var h=Homesteads.Current; Assert.IsNotNull(h); Assert.Greater(h.Walls,500); Assert.Greater(h.Rooms,50);
        var things=h.things.Cast<Transform>().Where(t=>t.gameObject.activeSelf).ToArray();
        foreach(var t in things.Where(t=>t.name is "Khata" or "Komora").Take(40)) Assert.IsTrue(Physics.CheckSphere(t.position+Vector3.up*1.2f,.3f),t.name+" is solid "+t.position);
        // In through the door and not through the wall.
        var open=House.All.Where(x=>x.Called!=null && x.name=="House").ToArray(); int reached=0; var path=new NavMeshPath();
        foreach(var x in open)
        {
            Assert.IsFalse(Physics.CheckSphere(x.Doorway+Vector3.up*1.1f,.35f,~0,QueryTriggerInteraction.Ignore),"free doorway "+x.transform.position);
            Assert.IsFalse(Physics.CheckSphere(x.Doorway+x.transform.forward*1.1f+Vector3.up*1.1f,.35f,~0,QueryTriggerInteraction.Ignore),"room behind the door of "+x.Called+" "+x.transform.position);
            Assert.IsTrue(Physics.CheckSphere(x.transform.TransformPoint(2.5f,1.2f,-2.66f),.2f),"front wall");
            var from=x.Doorway-x.transform.forward*2.5f;
            if(NavMesh.SamplePosition(from,out var a,1.5f,1) && NavMesh.SamplePosition(x.Doorway+x.transform.forward*1.2f,out var b,1,1) && NavMesh.CalculatePath(a.position,b.position,1,path) && path.status==NavMeshPathStatus.PathComplete) reached++; else Debug.Log("HOMES53 no way into "+x.transform.position);
        }
        Debug.Log($"HOMES53 open {open.Length} reached {reached} kinds {open.Select(x=>x.Called).Distinct().Count()}"); Assert.Greater(open.Select(x=>x.Called).Distinct().Count(),9); Assert.Greater(reached,open.Length*9/10);
        int lot=Enumerable.Range(0,host.land.lots.Length).First(i=>!host.Taken(i) && things.Any(t=>t.name=="House" && host.land.lots[i].Holds(t.position)));
        typeof(HamletServer).GetMethods(F).First(m=>m.Name=="Found" && m.GetParameters().Length==3).Invoke(host,new object[]{lot,"homes-53","Сусід"});
        Assert.IsFalse(things.Any(t=>t.name!="Manor" && t.gameObject.activeSelf && host.land.lots[lot].Holds(t.position)),"the yard is empty");
        Assert.IsFalse(House.All.Any(x=>x.Called!=null && host.land.lots[lot].Holds(x.transform.position)));
    }
    // Walks in from the street on his own feet, past the porch, and the outside gives way to the hall.
    [UnityTest,Timeout(300000)] public IEnumerator BigHousesHaveHalls()
    {
        yield return Until(()=>host.Bag[Item.Horse]==1,5); yield return new WaitForSeconds(2);
        foreach(var n in host.folk) if(n) foreach(var k in n.GetComponentsInChildren<Collider>()) k.enabled=false; var halls=House.All.Where(x=>x.name.StartsWith("Hall of ")).ToArray(); Assert.AreEqual(16,halls.Length); var town=halls.Where(x=>x.name=="Hall of TownHouse").ToArray(); Assert.AreEqual(2,town.Length);
        var c=host.player.GetComponent<CharacterController>(); string bad="";
        foreach(var h in halls.Except(town))
        {
            var start=h.Doorway-h.transform.forward*6.5f; start=host.land.Rest(start); for(int k=1;k<8 && Physics.CheckCapsule(start+Vector3.up*.6f,start+Vector3.up*1.6f,.45f);k++) start=host.land.Rest(h.Doorway-h.transform.forward*6.5f+h.transform.right*(k%2==0?-k:k)*.5f); c.enabled=false; host.player.transform.position=start+Vector3.up*.1f; c.enabled=true; Physics.SyncTransforms();
            for(int i=0;i<260;i++) { var to=h.Doorway+h.transform.forward*.1f-host.player.transform.position; to.y=0; if(h.transform.InverseTransformPoint(host.player.transform.position).z>-h.inner.y-.2f) to=h.transform.forward; c.Move((to.normalized*4+Vector3.down*6)*.02f); if(i%60==0) yield return null; if(h.Inside(host.player.transform.position) && h.transform.InverseTransformPoint(host.player.transform.position).z>-h.inner.y+1) break; }
            var l=h.transform.InverseTransformPoint(host.player.transform.position);
            Debug.Log($"HOMES53 hall {h.name} feet {l}"); if(!h.Inside(host.player.transform.position) || l.z<-h.inner.y+.6f || l.y<-.2f) bad+=string.Join(",",Physics.RaycastAll(h.Doorway+Vector3.up-h.transform.forward*7,h.transform.forward,9).Select(x=>x.transform.parent?.name+"/"+x.transform.name+" "+x.distance))+" | "+string.Join(",",Physics.OverlapSphere(host.player.transform.position+Vector3.up+h.transform.forward*.4f,.6f).Select(x=>x.transform.parent?.name+"/"+x.name+x.transform.position))+$"{h.name} {l} ";
        }
        // Up the steps along the wall, over the porch and through the door at the side.
        foreach(var h in town)
        {
            var me=host.player.transform; c.enabled=false; me.position=host.land.Rest(h.transform.TransformPoint(-5,0,-3.6f))+Vector3.up*.1f; c.enabled=true; Physics.SyncTransforms();
            foreach(var way in new[]{new Vector3(0,0,-3.6f),new Vector3(0,0,-.5f)}) for(int i=0;i<160;i++) { var to=h.transform.TransformPoint(way)-me.position; to.y=0; if(to.magnitude<.2f) break; c.Move((to.normalized*4+Vector3.down*6)*.02f); if(i%60==0) yield return null; }
            var l=h.transform.InverseTransformPoint(me.position); Debug.Log($"HOMES53 town {h.Called} feet {l}"); if(!h.Inside(me.position) || l.y<-.2f || l.z<-1.5f) bad+=h.Called+l+h.transform.position+"; ";
        }
        Assert.AreEqual("",bad);
    }
}
#endif
