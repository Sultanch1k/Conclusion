using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using Conclusion.World;
// Who lives where and what lies near: to choose witnesses and places.
public static class Cast60 {
 public static void Dump(){
  EditorSceneManager.OpenScene("Assets/Stage48/World48K.unity"); var host=Object.FindAnyObjectByType<HamletServer>(FindObjectsInactive.Include); var land=Object.FindAnyObjectByType<Lands>(FindObjectsInactive.Include);
  var seat=new (Side s,Vector2 at)[]{(Side.Host,new(-99,104)),(Side.Crown,new(-722,88)),(Side.Free,new(609,-361)),(Side.Tsar,new(24,680)),(Side.Khan,new(-67,-701))};
  Side Near(Vector3 p,out float d){ var b=seat.OrderBy(x=>(x.at-new Vector2(p.x,p.z)).sqrMagnitude).First(); d=(b.at-new Vector2(p.x,p.z)).magnitude; return b.s; }
  foreach(var n in Object.FindObjectsByType<Neighbour>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(n=>n.gameObject.activeInHierarchy).OrderBy(n=>Near(n.transform.position,out _)).ThenBy(n=>{Near(n.transform.position,out var d);return d;})){ var s=Near(n.transform.position,out var d); Debug.Log($"CAST {s} {d:0} {n.called}, {n.craft} [{n.home}] {n.transform.position.x:0},{n.transform.position.z:0} {(n.passing?"passing":"")} chores {n.chores?.Length}"); }
  foreach(var p in land.places.OrderBy(p=>Near(new Vector3(p.at.x,0,p.at.y),out _)).ThenBy(p=>{Near(new Vector3(p.at.x,0,p.at.y),out var d);return d;})){ var s=Near(new Vector3(p.at.x,0,p.at.y),out var d); Debug.Log($"PLACE {s} {d:0} {p.name} {p.at.x:0},{p.at.y:0} r {p.radius:0}"); }
 }
}
