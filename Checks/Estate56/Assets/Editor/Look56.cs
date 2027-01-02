using System.Linq; using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using Conclusion.World;
public static class Look56 {
 public static void Dump(){
  EditorSceneManager.OpenScene("Assets/Stage48/World48K.unity");
  foreach(var n in Object.FindObjectsByType<Neighbour>(FindObjectsInactive.Include,FindObjectsSortMode.None).OrderBy(n=>n.home)) Debug.Log($"N56 {n.home}|{n.called}|{n.craft}|aud {(n.audience48?n.audience48.transform.position.ToString()+n.audience48.act:"")}|sta {(n.station48?n.station48.transform.position.ToString():"")}|{n.country48}|pass {n.passing}|tools {string.Join(",",n.tools.Select(t=>t.thing.name+":"+t.when+(t.always?"*":"")))}");
  foreach(var s in new[]{"Host_Seat","Crown_Seat","Tsar_Seat","Khan_Seat","Sich_Seat"}){var g=GameObject.Find(s);Debug.Log($"N56 {s} {g?.transform.position} {g?.transform.eulerAngles}");}
  var c=new Vector3(-99,0,104);
  foreach(Transform t in GameObject.Find("things").transform)if(t.gameObject.activeInHierarchy&&Vector3.ProjectOnPlane(t.position-c,Vector3.up).magnitude<60)Debug.Log($"N56 near {t.name} {t.position} {t.eulerAngles.y:0}");
  foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))if(Vector3.ProjectOnPlane(r.bounds.center-c,Vector3.up).magnitude<30&&r.transform.root.name!="things")Debug.Log($"N56 mesh {r.transform.root.name}/{r.transform.parent?.name}/{r.name} {r.bounds.center} {r.bounds.size}");
 }
}
