using UnityEngine;
using UnityEngine.AI;
using UnityEditor.SceneManagement;
using Conclusion.World;
using Newtonsoft.Json.Linq;
using System.IO;
using System.Linq;
public static class Stage48F {
 public static void Build(){
 var scene=EditorSceneManager.OpenScene("Assets/Stage48/World48D.unity",OpenSceneMode.Single);
 var land=Object.FindAnyObjectByType<Lands>();
var host=Object.FindAnyObjectByType<HamletServer>();

 var ferry=host.GetComponent<Ferry48>();
 ferry.routes=JArray.Parse(File.ReadAllText("stops48.json")).Select(list=>new Ferry48.Route{points=list.Select(pair=>new Vector2((float)pair[0],(float)pair[1])).ToArray()}).ToArray();
 var data=JObject.Parse(File.ReadAllText("D:/CONCLUSION/Checks/B48/Tools/World/out48f/firms.json"));
 var business=GameObject.Find("Business").transform;
 ferry.sites=data["firms"].Select(row=>{
 var id=(string)row["id"];var firm=host.farm.firms.places.Single(p=>p.id==id);
 var target=row["new"];var site=new Ferry48.Site{id=id,at=new Vector2((float)target["x"],(float)target["z"]),turn=(float)target["turn"]};
 var g=business.Find(id);var first=g.Find("Spots/"+id+" a");
 var mid=new Vector3(firm.at.x,first.position.y,firm.at.y);
 var rot=Quaternion.Euler(0,site.turn-firm.turn,0);
 var dest=land.Rest(new Vector3(site.at.x,0,site.at.y));
 g.SetPositionAndRotation(dest+rot*(g.position-mid),rot*g.rotation);
 foreach(Transform spot in g.Find("Spots"))spot.position=land.Rest(spot.position);
 g.GetComponentInChildren<Neighbour>(true).transform.position=first.position;
 return site;
 }).ToArray();
 var surface=land.GetComponent<Unity.AI.Navigation.NavMeshSurface>(); surface.RemoveData();surface.navMeshData=null;
 var trunks=new GameObject("BakeTrunks");land.GetComponentInChildren<Forest>().Plant(trunks.transform);
 Physics.SyncTransforms();surface.BuildNavMesh();Object.DestroyImmediate(trunks);
 UnityEditor.AssetDatabase.CreateAsset(surface.navMeshData,"Assets/Stage48/NavF.asset");
 var agents=Object.FindObjectsByType<NavMeshAgent>(FindObjectsInactive.Include,FindObjectsSortMode.None);
 int count=0;float max=0;
 foreach(var a in agents){
 var pos=a.transform.position;
 if(NavMesh.SamplePosition(land.Rest(pos),out var hit,30,a.areaMask)){
 var d=Vector2.Distance(new Vector2(pos.x,pos.z),new Vector2(hit.position.x,hit.position.z));
 max=Mathf.Max(max,d);a.transform.position=hit.position;count++;
 }}
 var m=JObject.Parse(File.ReadAllText("D:/CONCLUSION/Checks/B48/Tools/World/out48/routes.json"));
 var nodes=m["nodes"].Select(p=>new Vector3((float)p["x"],(float)p["y"],(float)p["z"])).ToArray();
 bool PathTo(Vector3 a,Vector3 b){
 var path=new NavMeshPath();
 return NavMesh.SamplePosition(a,out var x,4,1)&&NavMesh.SamplePosition(b,out var y,4,1)&&NavMesh.CalculatePath(x.position,y.position,1,path)&&path.status==NavMeshPathStatus.PathComplete;}
 int edges=0,total=0,gates=0;
 foreach(var e in m["edges"]){
 if((string)e["crossing"]=="ferry")continue;
 total++;if(PathTo(nodes[(int)e["a"]],nodes[(int)e["b"]]))edges++;else Debug.Log("BADROUTE "+e.ToString(Newtonsoft.Json.Formatting.None)+" "+nodes[(int)e["a"]]+" "+nodes[(int)e["b"]]);
 }
 var ids=JObject.Parse(File.ReadAllText("D:/CONCLUSION/Checks/B48/Tools/World/out48/world.json"))["lands"];
 for(int i=0;i<land.lots.Length;i++){
 var lot=land.lots[i];
 if(PathTo(land.Rest(new Vector3(lot.gate.x,0,lot.gate.y)),nodes[(int)m["gates"][(string)ids[i]["id"]]]))gates++;
 }
 Debug.Log($"ALIGN48 agents {count}/{agents.Length} max {max} edges {edges}/{total} gates {gates}");
 EditorSceneManager.MarkSceneDirty(scene);
 if(!EditorSceneManager.SaveScene(scene,"Assets/Stage48/World48F.unity"))throw new IOException();
 }
}



