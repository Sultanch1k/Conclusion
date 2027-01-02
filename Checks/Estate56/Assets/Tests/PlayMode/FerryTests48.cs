#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;
using NUnit.Framework;
using UnityEngine.TestTools;
using Conclusion.World;
public class FerryTests48:Wire48Base {
 [UnityTest] public IEnumerator WagonCrossesOnTheTradeCircuit(){
 var ferry=host.GetComponent<Ferry48>();
 yield return Until(()=>host.Wagon && host.Wagon.Agent && host.Wagon.Agent.isOnNavMesh,8);
 var wagon=host.Wagon;Assert.IsTrue(wagon && wagon.Agent && wagon.Agent.isOnNavMesh);
 var pair=ferry.routes.SelectMany(r=>r.points.Zip(r.points.Skip(1),(a,b)=>
 (i:ferry.Near(host.land.Rest(new Vector3(a.x,0,a.y))),j:ferry.Near(host.land.Rest(new Vector3(b.x,0,b.y)))))).First(x=>x.i>=0 && x.j==(x.i^1));
 Assert.True(UnityEngine.AI.NavMesh.SamplePosition(ferry.banks[pair.i],out var pos,3,1));
 Assert.True(wagon.Agent.Warp(pos.position));
 Assert.True(ferry.Carry(wagon,ferry.banks[pair.j]));
 yield return new WaitForSecondsRealtime(3);
 Assert.True(ferry.Busy(pair.i));
 Assert.Greater(Vector3.Distance(wagon.transform.position,pos.position),6);
 yield return Until(()=>!ferry.Busy(pair.i),8);
 Assert.True(wagon.Agent.updatePosition && wagon.Agent.isOnNavMesh);
 Assert.Less(Vector3.Distance(wagon.transform.position,ferry.banks[pair.j]),4);
 }
 [UnityTest] public IEnumerator CrossAll(){
 var f=host.GetComponent<Ferry48>();Assert.AreEqual(6,f.banks.Length);
 var g=Guest("sailor");yield return Until(()=>g.IsConnectedClient && host.Company.Count==1,15);
 var visitor=host.Visitors.First(v=>v.Id=="sailor");
 for(int i=0;i<6;i++){
 Assert.True(f.HasBoat(i)); Put(visitor,f.banks[i]);yield return null;
 Tell(g,w=>{w.Write((byte)43);w.Write((byte)(i^1));},"ask");
 yield return new WaitForSecondsRealtime(.2f);
 Assert.Less(Vector3.Distance(visitor.transform.position,f.banks[i]),5,"remote denied");
 Tell(g,w=>{w.Write((byte)43);w.Write((byte)i);},"ask");
 yield return Until(()=>f.Busy(i),2);
 Assert.True(f.Busy(i));yield return new WaitForSecondsRealtime(1.7f);
 Assert.Greater(Vector3.Distance(visitor.transform.position,f.banks[i]),5);
 Assert.Greater(Vector3.Distance(visitor.transform.position,f.banks[i^1]),5);
 Assert.Less(Vector3.Distance(f.SafePosition(visitor.transform),f.banks[i]),.1f);
 yield return Until(()=>!f.Busy(i),10);
 Assert.Less(Vector3.Distance(visitor.transform.position,f.banks[i^1]),4,"departure "+i);
 }
 }
}
#endif

