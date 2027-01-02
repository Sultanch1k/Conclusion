#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using NUnit.Framework;
using Conclusion.World;
public class Court48Tests:Wire48Base {
 [UnityTest] public IEnumerator FifteenAppointments(){
 yield return null;
 const System.Reflection.BindingFlags F=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
 var study=host.StudyOf(host.Hero);study.passed=System.Enum.GetNames(typeof(Course));study.days=new int[study.passed.Length];
 host.Hero.Bag.Grow(1000);
 var rules=host.farm.ranks;
 foreach(var n in host.folk){
 var r=host.RegardOf(host.Ties,n.home);r.opinion=100;r.done=20;
 }
 foreach(var k in rules.list){
 host.Hero.Side=host.SideOf(k);
 Assert.True(host.Hero.Bag.Add(Item.Coin,rules.feast),k.id);
 Assert.IsNull(host.Unfit(k),k.id);
 var request=new object[]{host.Hero,host.Ties,k,false};
 var answer=typeof(HamletServer).GetMethod("Plead",F).Invoke(host,request);
 Assert.True((bool)request[3],k.id+" "+answer);
 var data=typeof(HamletServer).GetMethod("Now",F,null,new[]{typeof(Rank)},null).Invoke(host,new object[]{k});
 typeof(HamletServer).GetMethod("Decide",F,null,new[]{typeof(RankData),typeof(Rank)},null).Invoke(host,new[]{data,k});
 Assert.AreEqual(k.id,host.MyRank?.id,k.id);
 var issue=typeof(HamletServer).GetMethod("Proclaim",F,null,new[]{typeof(Fighter),typeof(Rank),typeof(int),typeof(bool).MakeByRefType()},null);
 var args=new object[]{host.Hero,k,0,false};
 issue.Invoke(host,args);Assert.True((bool)args[3],k.id);
 issue.Invoke(host,args);Assert.False((bool)args[3],"second order "+k.id);
 var resign=new object[]{host.Hero,k,false};
 typeof(HamletServer).GetMethod("Resign",F).Invoke(host,resign);Assert.True((bool)resign[2],k.id);
 Assert.IsNull(host.MyRank,k.id);
 }
 Debug.Log("SERVICE48 appointed 15, issued 15, duplicate denied 15, resigned 15");
 }
 [UnityTest] public IEnumerator CourtsAndGuards(){
 yield return null;
 Assert.AreEqual(5,host.folk.Count(n=>n.audience48));
 Assert.AreEqual(14,host.folk.Count(n=>n.station48));
 Assert.AreEqual(15,host.Ranks.Length);
 var path=new NavMeshPath();
 bool Reach(Vector3 from,Vector3 to)=>NavMesh.SamplePosition(from,out var a,3,1)&&NavMesh.SamplePosition(to,out var b,3,1)&&NavMesh.CalculatePath(a.position,b.position,1,path)&&path.status==NavMeshPathStatus.PathComplete;
 foreach(var n in host.folk.Where(n=>n.audience48)){
 Assert.AreSame(n.audience48,n.Planned(7200),n.called);
 Assert.Less(Vector3.Distance(n.transform.position,n.audience48.transform.position),25,n.called);
 }
 foreach(var n in host.folk.Where(n=>n.station48)){
 Assert.AreEqual(8,n.patrol48.Length);
 for(int j=0;j<8;j++)Assert.True(Reach(n.patrol48[j].transform.position,n.patrol48[(j+1)%8].transform.position),n.called);
 Assert.True(Reach(n.station48.transform.position,n.patrol48[0].transform.position),n.called);
 }
 Assert.Less(Vector3.Distance(host.Within(0,20.5f),host.Crowned.transform.position),3);
 var court=host.farm.war.posts.Single(p=>p.id=="Court");
 Assert.True(Reach(new Vector3(court.at.x,host.Crowned.transform.position.y,court.at.y),host.Within(0,15)),"Gate");
 Assert.True(Reach(GameObject.Find("Crown_Seat").transform.position+GameObject.Find("Crown_Seat").transform.forward*7,host.Within(0,15)),"Crown seat");
 foreach(Side side in System.Enum.GetValues(typeof(Side))){
 var ranks=host.farm.ranks.list.Where(k=>host.SideOf(k)==side).ToArray();
 Assert.AreEqual(3,ranks.Length,side.ToString());
 foreach(var k in ranks){
 var n=host.folk.First(p=>p.home==k.home);
 Assert.True(HamletServer.Leads(host.HomeOf(n)),k.id);
 Assert.IsNotNull(host.NewsOf(k),k.id);
 Assert.IsTrue(host.Choices(k).Contains(host.NewsOf(k).pick),k.id);
 Assert.IsNotEmpty(host.StepsTo(k),k.id);
 Assert.IsNotNull(host.Unfit(k),k.id);
 }
 }
 Assert.AreEqual(584,host.watch.Length);
 for(int i=0;i<host.land.lots.Length;i++){
 var lot=host.land.lots[i];
 for(int j=0;j<2;j++){
 var post=host.watch[4+2*i+j].transform.position;
 Assert.Less(Vector2.Distance(lot.gate,new Vector2(post.x,post.z)),6.2f,lot.name);
 }
 }
 foreach(var k in host.farm.ranks.list.Where(k=>k.decree==Decree.Watch)){
 var side=host.SideOf(k);
 int lot=System.Array.FindIndex(host.land.lots,l=>l.side==side);
 var other=host.farm.ranks.list.First(p=>host.SideOf(p)!=side);
 host.Order(k.id,"lot"+lot);
 Assert.AreSame(host.watch[4+2*lot],host.Dispatch48(side,0));
 Assert.True(host.Guarded("lot"+lot));
 Assert.AreNotSame(host.Dispatch48(side,0),host.Dispatch48(host.SideOf(other),0));
 }
 Debug.Log("COURTS48 king "+host.Crowned.transform.position+" guards 14 offices 15 watch "+host.watch.Length);
 }
}
#endif
