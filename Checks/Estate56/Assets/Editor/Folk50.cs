using UnityEngine;
using UnityEngine.AI;
using UnityEditor.SceneManagement;
using System.Linq;
using Conclusion.World;
// Where everybody stands through the day against the ground of the new map. Only reads.
public static class Folk50 {
 public static void Audit(){
  EditorSceneManager.OpenScene("Assets/Stage48/World48K.unity");
  var host=Object.FindAnyObjectByType<HamletServer>();
  Physics.SyncTransforms();
  foreach(var n in host.folk.Where(x=>x))foreach(var s in n.day)foreach(var v in s.spots.Where(x=>x)){
   var p=v.transform.position;float g=host.land.Rest(p).y;
   bool nav=NavMesh.SamplePosition(p,out var hit,2,1);
   string over="";foreach(var h in Physics.RaycastAll(p+Vector3.up*30,Vector3.down,60).OrderBy(h=>-h.point.y).Take(3))over+=h.collider.name+"@"+h.point.y.ToString("0.0")+" ";
   if(Mathf.Abs(p.y-g)>.6f||!nav)Debug.Log($"SPOT {n.called}|{n.home}|{s.from}|{v.act}|{v.name}|{p}|ground {g:0.0}|nav {nav}|{v.transform.parent?.name}/{v.transform.parent?.parent?.name}|{over}");
  }
 }
}
