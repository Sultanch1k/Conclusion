using UnityEngine;
using UnityEngine.AI;
using UnityEditor.SceneManagement;
using Conclusion.World;
using Newtonsoft.Json.Linq;
using System.IO;
using System.Linq;
public static class Stage48D {
 public static void Build(){
 var scene=EditorSceneManager.OpenScene("Assets/Stage48/Work48.unity",OpenSceneMode.Single);
 var land=Object.FindAnyObjectByType<Lands>();
var host=Object.FindAnyObjectByType<HamletServer>();
 var items=GameObject.Find("things").transform.Cast<Transform>().ToList();
 var yards=JObject.Parse(File.ReadAllText("D:/CONCLUSION/Checks/B48/Tools/World/out48d/yards.json"));
 var plan=JObject.Parse(File.ReadAllText("D:/CONCLUSION/Checks/B48/Tools/World/out48/world.json"));
 var moved=new System.Collections.Generic.HashSet<int>();
 foreach(var p in yards["homesteads"].SelectMany(y=>y["things"]).Concat(yards["outside"].Select(y=>y["move"]).Where(y=>y is JObject))){
 int index=(int)p["index"];if(!moved.Add(index))continue;
 var src=plan["things"][index];
 var old=new Vector2((float)src["x"],(float)src["z"]);
 var obj=items.FirstOrDefault(t=>t.name.Replace("Proxy ","")==(string)src["name"] && Vector2.Distance(new Vector2(t.position.x,t.position.z),old)<.03f);
 if(!obj)throw new System.Exception("Missing object "+index+" "+src["name"]);
 items.Remove(obj);
 obj.SetPositionAndRotation(new Vector3((float)p["x"],obj.position.y+(float)p["y"]-(float)src["y"],(float)p["z"]),Quaternion.Euler(0,(float)p["turn"],0));
 }
 Debug.Log("48D mapped "+moved.Count);
 var ferry=host.gameObject.AddComponent<Ferry48>();ferry.host=host;
 var routes=JObject.Parse(File.ReadAllText("D:/CONCLUSION/Checks/B48/Tools/World/out48/routes.json"));
 var crossings=routes["edges"].Where(e=>(string)e["crossing"]=="ferry").ToArray();
 ferry.names=crossings.Select(e=>(string)plan["bridges"][(int)e["number"]]["road"]).ToArray();
 ferry.banks=crossings.SelectMany(e=>new[]{(int)e["a"],(int)e["b"]}).Select(i=>routes["nodes"][i]).Select(p=>new Vector3((float)p["x"],(float)p["y"],(float)p["z"])).ToArray();
 foreach(var bank in ferry.banks){
 var post=GameObject.CreatePrimitive(PrimitiveType.Cylinder);post.name="Ferry post";
 post.transform.position=bank+new Vector3(0,1.7f,1.7f);post.transform.localScale=new Vector3(.35f,1.7f,.35f);
 post.GetComponent<Renderer>().sharedMaterial=UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Stage48/C_Brass.mat");
 }
 var surface=land.GetComponent<Unity.AI.Navigation.NavMeshSurface>(); surface.RemoveData();surface.navMeshData=null;
 var trunks=new GameObject("BakeTrunks");land.GetComponentInChildren<Forest>().Plant(trunks.transform);
 Physics.SyncTransforms();surface.BuildNavMesh();Object.DestroyImmediate(trunks);
 UnityEditor.AssetDatabase.CreateAsset(surface.navMeshData,"Assets/Stage48/NavD.asset");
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
 if(!EditorSceneManager.SaveScene(scene,"Assets/Stage48/World48D.unity"))throw new IOException();
 }
}



