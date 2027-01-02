using UnityEngine; using UnityEngine.AI; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using Conclusion.World;
// Who falls into the river must be able to climb out.
public static class Ford50 {
 public static void Audit(){
  EditorSceneManager.OpenScene("Assets/Stage48/World48K.unity");var land=Object.FindAnyObjectByType<HamletServer>().land;Physics.SyncTransforms();
  float Ground0(float x,float z){var t=Terrain.activeTerrain;return t.SampleHeight(new Vector3(x,0,z))+t.transform.position.y;}foreach(float z in new[]{40f,66f,90f}){var s="";for(float x=370;x<=430;x+=2)s+=$"{x:0}:{Ground0(x,z):0.0} ";Debug.Log($"FORD z {z} {s}");}
  foreach(var c in Physics.OverlapSphere(new Vector3(400,0,66),18))Debug.Log($"FORD near {c.name} {c.bounds.min} {c.bounds.max} trig {c.isTrigger} parent {c.transform.parent?.name}");
  // Walk like a body: a step of one metre up to 45 degrees, nothing solid in the way.
  var goal=new HashSet<Vector2Int>();var q=new Queue<Vector2Int>();int S=2,N=1000;float Ground(float x,float z){var t=Terrain.activeTerrain;return t.SampleHeight(new Vector3(x,0,z))+t.transform.position.y;}bool Block(Vector3 a)=>Physics.CheckCapsule(a+Vector3.up*.75f,a+Vector3.up*1.6f,.3f,~0,QueryTriggerInteraction.Ignore);
  var H=new Dictionary<Vector2Int,float>();float h(Vector2Int p)=>H.TryGetValue(p,out var v)?v:H[p]=Ground(p.x*S,p.y*S);
  int wet=0,traps=0;var seen=new HashSet<Vector2Int>();
  for(int x=-N/S;x<=N/S;x++)for(int z=-N/S;z<=N/S;z++){var p0=new Vector2Int(x,z);if(h(p0)>-1.2f||!seen.Add(p0))continue;
   var part=new List<Vector2Int>{p0};q.Enqueue(p0);bool exit=false;int n=0;
   while(q.Count>0&&n<40000){var p=q.Dequeue();n++;foreach(var d in new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right}){var r=p+d;if(Mathf.Abs(r.x)>N/S||Mathf.Abs(r.y)>N/S||seen.Contains(r))continue;if(h(r)-h(p)>S*.95f)continue;if(h(r)>1){exit=true;continue;}seen.Add(r);part.Add(r);q.Enqueue(r);}}
   wet+=part.Count;if(!exit){traps++;if(traps<15)Debug.Log($"FORD trap at {p0*S} of {part.Count} cells");}}
  Debug.Log($"FORD wet {wet} traps {traps}");
 }}
