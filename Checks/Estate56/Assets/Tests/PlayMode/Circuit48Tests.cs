#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.TestTools;
using NUnit.Framework;
using Conclusion.World;
public class Circuit48Tests:Wire48Base {
 [UnityTest,Timeout(900000)]public IEnumerator FullTradeLoop(){
  var ferry=host.GetComponent<Ferry48>();
  yield return Until(()=>host.Wagon && host.Wagon.Agent && host.Wagon.Agent.isOnNavMesh,10);
  var cart=host.Wagon;
  var flags=BindingFlags.Instance|BindingFlags.NonPublic;
  var state=(LairsData)typeof(HamletServer).GetField("realmLand",flags).GetValue(host);
  var bend=typeof(HamletServer).GetField("bend",flags);
  var old=Time.timeScale;var fixedStep=Time.fixedDeltaTime;
  var previous=cart.transform.position;
  try {
   Time.timeScale=10;Time.fixedDeltaTime=.1f;
   int legs=0,stop=state.stop,cross=0;bool cargo=false;
   float end=Time.realtimeSinceStartup+780,trace=0;
   while(legs<5 && Time.realtimeSinceStartup<end){
    state.leaves=0;
    yield return null;
    var now=cart.transform.position;
    if(cart.Agent.updatePosition==false && !cargo)cross++;
    cargo=!cart.Agent.updatePosition;
    if(Time.realtimeSinceStartup>trace){
     trace=Time.realtimeSinceStartup+15;
     Debug.Log($"CIRCUIT {stop} bend {bend.GetValue(host)} at {now} velocity {cart.Agent.velocity.magnitude} cargo {cross}");
    }
    Assert.Less(Vector3.Distance(previous,now),16,"jump at "+stop+"/"+bend.GetValue(host));
    previous=now;
    if(stop==state.stop)continue;
    Assert.AreEqual((stop+1)%5,state.stop);
    stop=state.stop;legs++;Debug.Log($"ARRIVED48 {stop} legs {legs} cargo {cross}");
   }
   Assert.AreEqual(5,legs);Assert.AreEqual(2,cross);
   Assert.AreEqual(0,ferry.Rescues);
  }finally{Time.timeScale=old;Time.fixedDeltaTime=fixedStep;}
 }
}
#endif
