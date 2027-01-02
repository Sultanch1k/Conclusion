using UnityEngine;
using UnityEngine.AI;
using UnityEditor.SceneManagement;
using Conclusion.World;
using Newtonsoft.Json.Linq;
using System.IO;
using System.Linq;
public static class Stage48I {
 public static void Build(){
 var scene=EditorSceneManager.OpenScene("Assets/Stage48/World48H.unity",OpenSceneMode.Single);
 var land=Object.FindAnyObjectByType<Lands>();
var host=Object.FindAnyObjectByType<HamletServer>();


 const string input="D:/CONCLUSION/Checks/B48/Tools/World/";
 var objects=GameObject.Find("things").transform.Cast<Transform>().ToList();
 foreach(var move in JObject.Parse(File.ReadAllText(input+"out48i/fixes.json"))["things"]){
  var old=move["from"];var pos=new Vector2((float)old[0],(float)old[1]);
  var obj=objects.Single(t=>t.name.Replace("Proxy ","")==(string)move["name"] && Vector2.Distance(new Vector2(t.position.x,t.position.z),pos)<.08f);
  var dest=land.Rest(new Vector3((float)move["x"],0,(float)move["z"]));
  dest.y+=obj.position.y-land.Height(obj.position);
  obj.SetPositionAndRotation(dest,Quaternion.Euler(0,(float)move["turn"],0));
 }
 host.square.position=land.Rest(new Vector3(-755,0,75));
 host.trader.transform.position+=land.Rest(new Vector3(215,0,45))-host.trader.access.position;
 Debug.Log($"FIX48 Crown {host.square.position} fair {host.trader.access.position}");
 var all=(JArray)JObject.Parse(File.ReadAllText(input+"out48g/decor.json"))["items"];
 var models=JObject.Parse(File.ReadAllText(input+"out48g/models.json"));
 var parent=new GameObject("Solid scenery 48").transform;
 Vector3 Pos(JToken x)=>land.Rest(new Vector3((float)x["x"],0,(float)x["z"]));
 int solids=0;
 for(int k=0;k<all.Count;){
  var it=all[k];string key=(string)it["model"];
  var def=models[key];var box=def["box"];
  float left=(float)box[0],right=(float)box[1],back=(float)box[2],front=(float)box[3],height=(float)def["high"];
  float yaw=(float)it["turn"];var q=Quaternion.Euler(0,yaw,0);
  bool fence=key=="Fence"||key=="Wall"||key=="Wattle";
  var origin=Pos(it);int j=k+1;float prior=0;
  if(fence)while(j<all.Count && j-k<8){
   var next=all[j];
   if((string)next["model"]!=key || (string)next["group"]!=(string)it["group"] || Mathf.Abs(Mathf.DeltaAngle(yaw,(float)next["turn"]))>.25f)break;
   var d=Quaternion.Inverse(q)*(Pos(next)-origin);
   if(Mathf.Abs(d.z)>.07f || Mathf.Abs(d.y)>.13f || Mathf.Abs(d.x-prior)>(float)box[1]-(float)box[0]+.12f)break;
   prior=d.x;left=Mathf.Min(left,d.x+(float)box[0]);right=Mathf.Max(right,d.x+(float)box[1]);j++;
  }
  var g=new GameObject((string)it["id"]);g.isStatic=true;g.transform.SetParent(parent,false);g.transform.SetPositionAndRotation(origin,q);
  var c=g.AddComponent<BoxCollider>();float scale=fence?1:key=="MarketStall"||key.StartsWith("Stall")?.75f:.86f;
  c.center=new Vector3((left+right)*.5f,(height-.18f)*.5f,(front+back)*.5f);
  c.size=new Vector3(Mathf.Max(.12f,(right-left)*scale),height+.18f,Mathf.Max(.16f,(front-back)*scale));
  solids++;k=j;
 }
 Debug.Log($"SOLID48 {all.Count} items in {solids} colliders");
 var surface=land.GetComponent<Unity.AI.Navigation.NavMeshSurface>(); surface.voxelSize=.125f;surface.RemoveData();surface.navMeshData=null;
 var trunks=new GameObject("BakeTrunks");land.GetComponentInChildren<Forest>().Plant(trunks.transform);
 Physics.SyncTransforms();surface.BuildNavMesh();Object.DestroyImmediate(trunks);
 UnityEditor.AssetDatabase.CreateAsset(surface.navMeshData,"Assets/Stage48/NavI3.asset");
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
 int edges=0,total=0,gates=0,inside=0;
 foreach(var e in m["edges"]){
 if((string)e["crossing"]=="ferry")continue;
 total++;if(PathTo(nodes[(int)e["a"]],nodes[(int)e["b"]]))edges++;else Debug.Log("BADROUTE "+e.ToString(Newtonsoft.Json.Formatting.None)+" "+nodes[(int)e["a"]]+" "+nodes[(int)e["b"]]);
 }
 var ids=JObject.Parse(File.ReadAllText("D:/CONCLUSION/Checks/B48/Tools/World/out48/world.json"))["lands"];
 for(int i=0;i<land.lots.Length;i++){
 var lot=land.lots[i];
 var start=lot.gate+lot.inward*1.6f;
 if(PathTo(land.Rest(new Vector3(start.x,0,start.y)),nodes[(int)m["gates"][(string)ids[i]["id"]]]))inside++;else Debug.Log("BLOCKED "+ids[i]["id"]);
 if(PathTo(land.Rest(new Vector3(lot.gate.x,0,lot.gate.y)),nodes[(int)m["gates"][(string)ids[i]["id"]]]))gates++;
 }
 Debug.Log($"ALIGN48 agents {count}/{agents.Length} max {max} edges {edges}/{total} gates {gates} inside {inside}");
 EditorSceneManager.MarkSceneDirty(scene);
 if(!EditorSceneManager.SaveScene(scene,"Assets/Stage48/World48I.unity"))throw new IOException();
 StreetScene48.Build();
 }
}




