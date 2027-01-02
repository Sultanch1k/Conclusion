using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEditor.SceneManagement;
using Conclusion.World;
public static class StreetScene48 {
 public static void Build(){
  var scene=EditorSceneManager.OpenScene("Assets/Stage48/World48I.unity");
  var host=Object.FindAnyObjectByType<HamletServer>();
  var graph=host.GetComponent<Street48>()??host.gameObject.AddComponent<Street48>();
  var source=JObject.Parse(File.ReadAllText("D:/CONCLUSION/Checks/walks48i.json"));
  graph.towns=source["settlements"].Select(t=>{
   var ids=t["nodes"].Select((n,i)=>(n,i)).ToDictionary(x=>(string)x.n["id"],x=>x.i);
   var nodes=t["nodes"].Select(n=>new Vector3((float)n["x"],(float)n["y"],(float)n["z"])).ToArray();
   var roads=t["edges"].Select(e=>{
    var points=e["points"].Select(v=>new Vector3((float)v[0],(float)v[1],(float)v[2])).ToArray();
    var via=new System.Collections.Generic.List<Vector3>();
    for(int k=1;k+1<points.Length;k++)if(Vector3.Angle(points[k]-points[k-1],points[k+1]-points[k])>4 || (points[k]-(via.Count==0?points[0]:via.Last())).sqrMagnitude>100)via.Add(points[k]);
    return new Street48.Road{a=ids[(string)e["a"]],b=ids[(string)e["b"]],length=(float)e["length"],via=via.ToArray()};
   }).ToArray();
   return new Street48.Town{nodes=nodes,roads=roads};
  }).ToArray();
  var way=new System.Collections.Generic.List<Vector3>();int linked=0;
  foreach(var n in host.folk){
   var spots=n.day.SelectMany(s=>s.spots).Where(s=>s).Distinct().ToArray();
   if(spots.Any(a=>spots.Any(b=>graph.Plan(a.transform.position,b.transform.position,way))))linked++;
  }
  Debug.Log($"STREET48 scheduled {linked}/{host.folk.Length} graphs {graph.towns.Length}");
  EditorSceneManager.MarkSceneDirty(scene);
  if(!EditorSceneManager.SaveScene(scene))throw new IOException();
  WalkAudit48I.Check();
 }
}
