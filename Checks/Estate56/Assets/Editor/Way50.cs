using UnityEngine;
using UnityEngine.AI;
using UnityEditor.SceneManagement;
using System.Linq;
using Conclusion.World;
// Does what the paths call open let a body through?
public static class Way50 {
 public static void Audit(){
  EditorSceneManager.OpenScene("Assets/Stage48/World48K.unity");
  var host=Object.FindAnyObjectByType<HamletServer>();var land=host.land;Physics.SyncTransforms();var body=host.player.GetComponent<CharacterController>();
  Debug.Log($"WAY50 body r {body.radius} h {body.height} step {body.stepOffset} slope {body.slopeLimit} agent r {land.GetComponent<Unity.AI.Navigation.NavMeshSurface>().GetBuildSettings().agentRadius} climb {land.GetComponent<Unity.AI.Navigation.NavMeshSurface>().GetBuildSettings().agentClimb}");
  foreach(var p in new[]{new Vector3(386.78f,-1.86f,66.7f),new Vector3(-738.34f,14.83f,27.95f),new Vector3(-47.4f,7.19f,97.5f)}){
   foreach(var c in Physics.OverlapSphere(p+Vector3.up,1.6f))Debug.Log($"WAY50 at {p}: {c.name} {c.transform.position} {c.bounds.size} {c.GetType().Name} mesh {(c is MeshCollider q0?q0.sharedMesh.name:"")} parent {c.transform.parent?.name}");
   Debug.Log($"WAY50 at {p} nav {NavMesh.SamplePosition(p,out var h,.5f,1)} {h.position}");}
  foreach(var b in host.GetComponent<Ferry48>().banks)Debug.Log($"WAY50 at BANK {b} ground {Terrain.activeTerrain.SampleHeight(b)+Terrain.activeTerrain.transform.position.y:0.0}");
  for(int dx=-12;dx<=12;dx+=3){var q=new Vector3(386.78f+dx,0,66.7f);var w="WAY50 at row "+q.x+": ";for(int dz=-12;dz<=12;dz+=3){var e=q+Vector3.forward*dz;w+=$"{Terrain.activeTerrain.SampleHeight(e)+Terrain.activeTerrain.transform.position.y:0.0}{(NavMesh.SamplePosition(land.Rest(e),out _,.4f,1)?"+":"-")} ";}Debug.Log(w);}
  int bad=0,all=0;var path=new NavMeshPath();
  foreach(var l in land.lots){var a=land.Rest(new Vector3(l.gate.x,0,l.gate.y));var t=host.GetComponent<Ferry48>().routes.SelectMany(r=>r.points).Select(q=>land.Rest(new Vector3(q.x,0,q.y))).OrderBy(q=>(q-a).sqrMagnitude).First();
   if(!NavMesh.SamplePosition(a,out var s,3,1)||!NavMesh.SamplePosition(t,out var e,3,1)||!NavMesh.CalculatePath(s.position,e.position,1,path)||path.status!=NavMeshPathStatus.PathComplete)continue;all++;
   for(int i=1;i<path.corners.Length;i++){var u=path.corners[i-1];var v=path.corners[i];var d=v-u;if(d.magnitude<.1f)continue;
    bool hitIt=false;for(float k=0;k<d.magnitude&&!hitIt;k+=.5f){var q=land.Rest(u+d.normalized*k);foreach(var c in Physics.OverlapCapsule(q+Vector3.up*(body.radius+body.stepOffset),q+Vector3.up*(body.height-body.radius),body.radius*.8f))if(c is not TerrainCollider&&!c.isTrigger){hitIt=true;if(++bad<25)Debug.Log($"WAY50 blocked {l.name} at {q} by {c.name} of {c.transform.parent?.name} {c.bounds.size}");break;}}
    if(hitIt)break;}
  }
  Debug.Log($"WAY50 paths {all} blocked {bad}");
 }
}
