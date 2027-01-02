using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using Conclusion.World;
// How high is the step onto every bridge.
public static class Bridge50 {
 static float Ground(Vector3 p){var t=Terrain.activeTerrain;return t.SampleHeight(p)+t.transform.position.y;}
 public static void Audit(){
  EditorSceneManager.OpenScene("Assets/Stage48/World48K.unity");Physics.SyncTransforms();
  foreach(var b in Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None).Where(c=>c.name.StartsWith("Proxy bridge"))){
   var t=b.transform;var half=Vector3.Scale(b.size,t.lossyScale)*.5f;var c=t.TransformPoint(b.center);bool lx=half.x>half.z;var ax=lx?t.right:t.forward;var side=lx?t.forward:t.right;float L=lx?half.x:half.z,W=lx?half.z:half.x;
   var s=$"BRIDGE {c} long {L*2:0.0} wide {W*2:0.0} top {c.y+half.y:0.00} yaw {t.eulerAngles} parent {t.parent.name}/{t.parent.parent?.name}";
   foreach(int e in new[]{-1,1}){s+=$" | end {e}:";for(int k=-1;k<=1;k++){var p=c+ax*e*(L+.15f)+side*k*(W-.6f);s+=$" {c.y+half.y-Ground(p):0.00}";}}
   Debug.Log(s);
   foreach(var o in Physics.OverlapSphere(c,L+2).Where(x=>x!=b&&!(x is TerrainCollider)&&Mathf.Abs(Vector3.Dot(x.bounds.center-c,side))<W+1))Debug.Log($"BRIDGE   by {o.name} {o.bounds.min} {o.bounds.max} {o.transform.parent?.name}");
  }}
 // One low slope at every end that stands higher than a man can step.
 public static void Ramps(){
  var scene=EditorSceneManager.OpenScene("Assets/Stage48/World48K.unity");Physics.SyncTransforms();
  if(GameObject.Find("Ramp bridge")){Debug.Log("BRIDGE ramps stand already");return;}
  int n=0;
  foreach(var b in Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None).Where(c=>c.name.StartsWith("Proxy bridge"))){
   var t=b.transform;var half=Vector3.Scale(b.size,t.lossyScale)*.5f;var c=t.TransformPoint(b.center);bool lx=half.x>half.z;var ax=lx?t.right:t.forward;float L=lx?half.x:half.z,W=lx?half.z:half.x;
   foreach(int e in new[]{-1,1}){
    var top=c+ax*e*(L-.05f);top.y=c.y+half.y;var foot=c+ax*e*(L+2.4f);foot.y=Ground(foot)-.03f;
    if(top.y-Ground(c+ax*e*(L+.15f))<.2f)continue;
    var way=foot-top;var g=new GameObject("Ramp bridge");g.layer=b.gameObject.layer;g.isStatic=b.gameObject.isStatic;g.transform.SetParent(t.parent,true);
    g.transform.rotation=Quaternion.LookRotation(way,Vector3.up);g.transform.position=(top+foot)*.5f-g.transform.up*.1f;
    g.AddComponent<BoxCollider>().size=new Vector3(W*2,.2f,way.magnitude);n++;Debug.Log($"BRIDGE ramp {top} to {foot} slope {Vector3.Angle(way,new Vector3(way.x,0,way.z)):0}");}}
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Debug.Log($"BRIDGE made {n}");
 }}
