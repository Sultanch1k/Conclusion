using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
using Conclusion.World;
// Dens that stood on the very places people fight for go back into the wild: a fight for a holding is a fight with its band.
public static class Wolf51 {
 static float Flat(Vector3 a,Vector3 b){a-=b;a.y=0;return a.magnitude;}
 public static void Move(){
  var scene=EditorSceneManager.OpenScene("Assets/Stage48/World48K.unity");
  var host=Object.FindAnyObjectByType<HamletServer>();var land=host.land;
  var places=host.Wilds.places.Where(l=>!l.throne).Select(l=>land.Rest(new Vector3(l.at.x,0,l.at.y))).ToArray();
  var lots=land.lots.Select(l=>new Vector3(l.gate.x,0,l.gate.y)).ToArray();
  var roads=host.GetComponent<Ferry48>().routes.SelectMany(r=>r.points).Select(q=>new Vector3(q.x,0,q.y)).ToArray();
  var all=Object.FindObjectsByType<Prey>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(p=>p.wolf&&p.herd!=0).GroupBy(p=>p.herd).ToArray();
  var dens=all.ToDictionary(g=>g.Key,g=>g.First().transform.position);int moved=0;
  foreach(var g in all){
   var at=dens[g.Key];float near=places.Min(p=>Flat(p,at));if(near>118)continue;
   Vector3 best=default;bool found=false;
   for(float far=60;far<420&&!found;far+=12)for(int a=0;a<360;a+=15){
    var q=land.Rest(at+Quaternion.Euler(0,a,0)*Vector3.forward*far);if(Mathf.Abs(q.x)>960||Mathf.Abs(q.z)>960)continue;
    if(places.Min(p=>Flat(p,q))<125||lots.Min(p=>Flat(p,q))<110||roads.Min(p=>Flat(p,q))<55||dens.Any(d=>d.Key!=g.Key&&Flat(d.Value,q)<140))continue;
    if(q.y<.8f||!NavMesh.SamplePosition(q,out var h,1.5f,NavMesh.AllAreas))continue;
    var path=new NavMeshPath();var goal=at;if(!NavMesh.SamplePosition(goal,out var e,6,NavMesh.AllAreas)||!NavMesh.CalculatePath(h.position,e.position,NavMesh.AllAreas,path)||path.status!=NavMeshPathStatus.PathComplete)continue;
    best=h.position;found=true;break;}
   if(!found){Debug.Log($"WOLF51 den {g.Key} at {at} has nowhere to go");continue;}
   foreach(var p in g){var q=land.Rest(best+(p.transform.position-at));if(NavMesh.SamplePosition(q,out var h,4,NavMesh.AllAreas))q=h.position;Undo.RecordObject(p.transform,"den");p.transform.position=q;PrefabUtility.RecordPrefabInstancePropertyModifications(p.transform);}
   Debug.Log($"WOLF51 den {g.Key} was {near:0} m from a holding, {at} -> {best}, now {places.Min(p=>Flat(p,best)):0} m");dens[g.Key]=best;moved++;}
  if(moved>0){EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);}
  Debug.Log($"WOLF51 moved {moved}");
 }
}
