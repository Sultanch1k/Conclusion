using UnityEngine;
using UnityEngine.AI;
using UnityEditor.SceneManagement;
using Conclusion.World;
using Newtonsoft.Json.Linq;
using System.IO;
using System.Linq;
public static class Align48 {
 public static void Build(){
 var scene=EditorSceneManager.OpenScene("Assets/Stage48/Play48.unity",OpenSceneMode.Single);
 var land=Object.FindAnyObjectByType<Lands>();
 var deck=GameObject.Find("bridges").transform.GetChild(7);
 if(Vector3.Distance(deck.position,new Vector3(587.4f,0,639.5f))>2)throw new System.Exception("Wrong crossing");
 deck.localScale=new Vector3(6,.4f,22);deck.position=new Vector3(587.4f,0,639.5f);
 var terrain=land.ground;var td=Object.Instantiate(terrain.terrainData);
 int ix=1590,iz=1625;var heights=td.GetHeights(ix,iz,28,58);
 for(int z=0;z<58;z++)for(int x=0;x<28;x++){
 var point=terrain.transform.position+new Vector3((ix+x)*td.heightmapScale.x,0,(iz+z)*td.heightmapScale.z);
 var local=Quaternion.Inverse(deck.rotation)*(point-deck.position);
 float weight=Mathf.Clamp01((6-Mathf.Abs(local.x))/3)*Mathf.Clamp01((12-Mathf.Abs(local.z))/4);
 heights[z,x]=Mathf.Lerp(heights[z,x],Mathf.Min(heights[z,x],4.12f/32),weight);
 }
 td.SetHeights(ix,iz,heights);UnityEditor.AssetDatabase.CreateAsset(td,"Assets/Stage48/BridgeGround.asset");
 terrain.terrainData=td;terrain.GetComponent<TerrainCollider>().terrainData=td;
 var surface=land.GetComponent<Unity.AI.Navigation.NavMeshSurface>();
 surface.RemoveData();surface.navMeshData=null;
 var trunks=new GameObject("BakeTrunks");land.GetComponentInChildren<Forest>().Plant(trunks.transform);
 Physics.SyncTransforms();surface.BuildNavMesh();Object.DestroyImmediate(trunks);
 UnityEditor.AssetDatabase.CreateAsset(surface.navMeshData,"Assets/Stage48/PlayNavFixed.asset");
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
 if(!EditorSceneManager.SaveScene(scene))throw new IOException();
 }
}



