using Conclusion.World;
using UnityEngine;
using NUnit.Framework;
using System.IO;
public class Lot48Tests {
 [Test] public void AllMappedLotsRespectCornersAndMargins(){
 var map=JsonUtility.FromJson<Map48ImportTests.Plan>(File.ReadAllText(Path.Combine(Application.dataPath,"../map48.json")));
 Assert.AreEqual(290,map.plots.Length);
 foreach(var p in map.plots){
 var h=p.size/2;
 var lot=new Lands.Lot{at=new Vector2(p.x,p.z),half=Vector2.one*h,turn=p.turn};
 var rot=Quaternion.Euler(0,p.turn,0);
 Vector3 Pos(float x,float z)=>new Vector3(p.x,0,p.z)+rot*new Vector3(x,0,z);
 foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1}){
 Assert.True(lot.Holds(Pos(i*(h-.1f),j*(h-.1f))),p.id);
 Assert.False(lot.Holds(Pos(i*(h+.1f),0)),p.id);
 Assert.False(lot.Holds(Pos(0,j*(h-.1f)),.2f),p.id);
 }}}
}
