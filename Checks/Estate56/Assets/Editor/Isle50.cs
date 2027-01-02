using UnityEngine; using UnityEngine.AI; using UnityEditor.SceneManagement; using System.Linq; using Conclusion.World;
// Where the bots were left without a way.
public static class Isle50 {
 public static void Audit(){
  EditorSceneManager.OpenScene("Assets/Stage48/World48K.unity");var land=Object.FindAnyObjectByType<HamletServer>().land;Physics.SyncTransforms();var path=new NavMeshPath();
  foreach(var p in new[]{new Vector2(151.1f,297.4f),new Vector2(-738.3f,28f)})foreach(var q in new[]{new Vector2(150,350),new Vector2(100,400),new Vector2(60,500),new Vector2(44.8f,663.4f),new Vector2(195,40),new Vector2(-700,20),new Vector2(-421,-2)}){
   var a=land.Rest(new Vector3(p.x,0,p.y));var b=land.Rest(new Vector3(q.x,0,q.y));bool A=NavMesh.SamplePosition(a,out var s,2,1),B=NavMesh.SamplePosition(b,out var e,4,1);string w=A&&B&&NavMesh.CalculatePath(s.position,e.position,1,path)?path.status.ToString():"-";
   Debug.Log($"ISLE {a} on {A} {(A?(s.position-a).magnitude:0):0.0} to {b} on {B}: {w}");}
  // What is cut off, on a grid.
  var hub=land.Rest(new Vector3(-95,0,91));NavMesh.SamplePosition(hub,out var h,3,1);int on=0,off=0;
  for(int x=-1000;x<=1000;x+=25)for(int z=-1000;z<=1000;z+=25){var a=land.Rest(new Vector3(x,0,z));if(!NavMesh.SamplePosition(a,out var s,1,1))continue;NavMesh.CalculatePath(s.position,h.position,1,path);if(path.status==NavMeshPathStatus.PathComplete)on++;else{off++;}}
  Debug.Log($"ISLE grid reached {on} cut {off}");
 }}
