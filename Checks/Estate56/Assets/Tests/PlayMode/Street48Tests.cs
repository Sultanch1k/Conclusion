#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using NUnit.Framework;
using Conclusion.World;
public class Street48Tests:Wire48Base {

 [UnityTest] public IEnumerator FiveSides(){
  foreach(Side s in System.Enum.GetValues(typeof(Side))){
   var g=Guest("guest"+s,Link.Protocol,s);
   yield return Until(()=>g.IsConnectedClient,8);
   Assert.IsTrue(g.IsConnectedClient,s.ToString());
   Assert.IsNotEmpty(WarTalk.Line(s,WarTalk.Moment.Way,1));
   Assert.IsNotEmpty(WarTalk.News(s,"Gate",WarTalk.Event.Home));
   Assert.IsFalse(float.IsNaN(host.MusterOf(s).x));
  }
 }
 [UnityTest] public IEnumerator DailyVisitsAndGround(){
  yield return null;
  var graph=host.GetComponent<Street48>();
  var way=new List<Vector3>();
  Assert.AreEqual(82,host.folk.Length);
  foreach(var n in host.folk){
   var visits=n.day.SelectMany(s=>s.spots).Where(p=>p && p.transform.parent && p.transform.parent.name=="Neighbour walks").ToArray();
   Assert.AreEqual(2,visits.Length,n.called);
   Assert.IsTrue(graph.Plan(visits[0].transform.position,visits[1].transform.position,way),n.called);
   Assert.That(n.day.Select(s=>s.from),Is.Ordered,n.called);
  }
  foreach(Side s in System.Enum.GetValues(typeof(Side)))Assert.AreEqual(58,host.land.lots.Count(l=>l.side==s));
  foreach(int x in new[]{300,322,344})foreach(int z in new[]{4,24,44})
   Assert.AreEqual(6.49f,host.land.Height(new Vector3(x,0,z)),.05f);
  Debug.Log("COURT48 "+host.Crowned?.transform.position);
 }
 [UnityTest] public IEnumerator OpposingWalkers(){
  var pair=host.folk.Where(n=>n&&n.isActiveAndEnabled&&!n.passing&&!n.Listener).Take(2).ToArray();
  var route=host.GetComponent<Street48>().towns[74];
  var ends=route.nodes.Select(v=>{var p=new GameObject("Test point").AddComponent<Standing>();p.transform.position=v;return p;}).ToArray();
  var body=host.player;body.enabled=false;body.transform.position=ends[0].transform.position+Vector3.right*3;body.enabled=true;
  void Go(int i,int to){
   pair[i].chores=System.Array.Empty<Standing>(); pair[i].chat=null; pair[i].day=new[]{new Stint{from=0,spots=new[]{ends[to]}},new Stint{from=20,spots=new[]{ends[to]}}};
  }
  for(int i=0;i<2;i++){
   Go(i,i);
   typeof(Neighbour).GetMethod("Arrive",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(pair[i],new object[]{ends[i]});
  }
  yield return Until(()=>pair.All(n=>n.Seen),5);
  Go(0,1);Go(1,0);
  yield return Until(()=>pair[0].At==ends[1]&&pair[1].At==ends[0],28);
  Assert.AreEqual(ends[1],pair[0].At);Assert.AreEqual(ends[0],pair[1].At);
  Assert.Greater(pair.Sum(n=>n.Yields48),0);Debug.Log("YIELDS48 "+pair.Sum(n=>n.Yields48));
 }
 [UnityTest] public IEnumerator ScheduledNeighbourFollowsRoad(){
  var map=host.GetComponent<Street48>();
  Assert.AreEqual(1340,map.towns.Take(23).Sum(t=>t.roads.Length));
  var town=map.towns[0];
  var r=town.roads.First(e=>e.length>14 && e.length<28 && e.via.Length>0);
  Standing Mark(int at){
   Assert.True(NavMesh.SamplePosition(town.nodes[at],out var pos,2,1));
   var obj=new GameObject("Street marker");obj.transform.position=pos.position;
   return obj.AddComponent<Standing>();
  }
  var a=Mark(r.a);var b=Mark(r.b);
  var npc=host.folk.First(n=>n && n.isActiveAndEnabled && !n.passing && !n.Listener);
  var body=host.player;body.enabled=false;body.transform.position=a.transform.position+Vector3.right*2+Vector3.up*.1f;body.enabled=true;
  Stint Go(Standing spot,float from)=>new Stint{from=from,spots=new[]{spot}};
  npc.chores=System.Array.Empty<Standing>();npc.chat=null;npc.day=new[]{Go(a,0),Go(a,20)};
  typeof(Neighbour).GetMethod("Arrive",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(npc,new object[]{a});
  yield return Until(()=>npc.At==a && npc.Seen,4);
  Assert.AreEqual(a,npc.At);Assert.True(npc.Seen);
  npc.chores=System.Array.Empty<Standing>();npc.chat=null;npc.day=new[]{Go(b,0),Go(b,20)};
  int before=npc.StreetSteps;
  yield return Until(()=>npc.Agent.enabled && npc.Agent.hasPath,4);
  Assert.True(npc.Agent.enabled && npc.Agent.hasPath);
  yield return Until(()=>npc.At==b,35);
  Assert.Greater(npc.StreetSteps,before);
  Assert.AreEqual(b,npc.At);
  Assert.Less(Vector3.Distance(npc.transform.position,b.transform.position),1.6f);
  Debug.Log($"STREET TEST {npc.called} steps {npc.StreetSteps-before}");
 }
 [UnityTest] public IEnumerator CrownArrivalAndRecovery(){
  var guest=Guest("crown-48",Link.Protocol,Side.Crown);
  yield return Until(()=>guest.IsConnectedClient && host.Visitors.Count==1,15);
  var v=host.Visitors.Single();
  var court=host.land.Rest(new Vector3(-755,0,75));
  Assert.Less(Vector3.Distance(v.transform.position,court),25);
  Assert.GreaterOrEqual(v.transform.position.y,host.land.Height(v.transform.position)-.5f);
  Put(v,court-Vector3.up*20);
  yield return Until(()=>v.transform.position.y>court.y-2,3);
  Assert.Less(Vector3.Distance(v.transform.position,court),25);
  Assert.GreaterOrEqual(v.transform.position.y,host.land.Height(v.transform.position)-.5f);
  Assert.Less(Vector3.Distance(host.trader.access.position,host.land.Rest(new Vector3(215,0,45))),1);
 }

 [UnityTest] public IEnumerator StaticDecorAndGates(){
  yield return null;
  var root=GameObject.Find("Solid scenery 48");
  Assert.Greater(root.GetComponentsInChildren<BoxCollider>().Length,5000);
  var post=root.transform.Cast<Transform>().First(t=>t.name.Contains("fence")).GetComponent<BoxCollider>();
  Assert.True(post.enabled && !post.isTrigger);
  Assert.True(post.Raycast(new Ray(post.bounds.center-post.transform.forward*2,post.transform.forward),out _,3));
  var path=new NavMeshPath();
  foreach(var lot in host.land.lots){
   Vector3 Side(float d){var v=lot.gate+lot.inward*d;return host.land.Rest(new Vector3(v.x,0,v.y));}
   Assert.True(NavMesh.SamplePosition(Side(1.6f),out var a,2,1),lot.name);
   Assert.True(NavMesh.SamplePosition(Side(-1.6f),out var b,2,1),lot.name);
   Assert.True(NavMesh.CalculatePath(a.position,b.position,1,path) && path.status==NavMeshPathStatus.PathComplete,lot.name);
  }
 }
}
#endif


