using System.IO;
using System.Linq;
using Conclusion.World;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

// The invisible walls of the small things were made from a table in which some models lie mirrored: a wattle fence closed the gate beside it.
// Here every wall is measured by the picture that is really drawn.
public static class Gates56 {
 const string Input="D:/CONCLUSION/Checks/B48/Tools/World/out48g/";
 public static void Build(){
  var scene=EditorSceneManager.OpenScene("Assets/Stage48/World48K.unity");var land=Object.FindAnyObjectByType<HamletServer>().land;
  var all=(JArray)JObject.Parse(File.ReadAllText(Input+"decor.json"))["items"];var models=JObject.Parse(File.ReadAllText(Input+"models.json"));
  var names=models.Properties().Select(p=>p.Name).ToArray();var shapes=Object.FindAnyObjectByType<Settlement48>().near;
  var boxes=names.Select((n,i)=>{
   var s=shapes[i];var b=s.mesh.bounds;Vector3 lo=Vector3.one*1e9f,hi=-lo;
   for(int c=0;c<8;c++){var p=s.lie.MultiplyPoint3x4(b.center+Vector3.Scale(b.extents,new Vector3((c&1)*2-1,(c&2)-1,(c&4)/2-1)));lo=Vector3.Min(lo,p);hi=Vector3.Max(hi,p);}
   var t=models[n]["box"];if(Mathf.Abs(lo.x-(float)t[0])>.06f||Mathf.Abs(hi.x-(float)t[1])>.06f||Mathf.Abs(lo.z-(float)t[2])>.06f||Mathf.Abs(hi.z-(float)t[3])>.06f)Debug.Log($"GATES56 {n} drawn x {lo.x:0.00}..{hi.x:0.00} z {lo.z:0.00}..{hi.z:0.00}, table {t.ToString(Newtonsoft.Json.Formatting.None)}");
   return new float[]{lo.x,hi.x,lo.z,hi.z};}).ToArray();
  var solid=GameObject.Find("Solid scenery 48").transform.Cast<Transform>().ToDictionary(t=>t.name);
  Vector3 Pos(JToken x)=>land.Rest(new Vector3((float)x["x"],0,(float)x["z"]));
  int moved=0,same=0,gone=0;
  for(int k=0;k<all.Count;){
   var it=all[k];string key=(string)it["model"];var old=models[key]["box"];var box=boxes[System.Array.IndexOf(names,key)];
   float left=box[0],right=box[1],height=(float)models[key]["high"],yaw=(float)it["turn"];var q=Quaternion.Euler(0,yaw,0);
   bool fence=key=="Fence"||key=="Wall"||key=="Wattle";var origin=Pos(it);int j=k+1;float prior=0;
   if(fence)while(j<all.Count&&j-k<8){
    var next=all[j];if((string)next["model"]!=key||(string)next["group"]!=(string)it["group"]||Mathf.Abs(Mathf.DeltaAngle(yaw,(float)next["turn"]))>.25f)break;
    var d=Quaternion.Inverse(q)*(Pos(next)-origin);
    if(Mathf.Abs(d.z)>.07f||Mathf.Abs(d.y)>.13f||Mathf.Abs(d.x-prior)>(float)old[1]-(float)old[0]+.12f)break;
    prior=d.x;left=Mathf.Min(left,d.x+box[0]);right=Mathf.Max(right,d.x+box[1]);j++;}
   if(solid.TryGetValue((string)it["id"],out var g)&&g.TryGetComponent<BoxCollider>(out var c)){
    float scale=fence?1:key=="MarketStall"||key.StartsWith("Stall")?.75f:.86f;
    var at=new Vector3((left+right)*.5f,(height-.18f)*.5f,(box[2]+box[3])*.5f);var size=new Vector3(Mathf.Max(.12f,(right-left)*scale),height+.18f,Mathf.Max(.16f,(box[3]-box[2])*scale));
    if((c.center-at).magnitude>.06f||(c.size-size).magnitude>.12f){c.center=at;c.size=size;moved++;}else same++;
   }else gone++;
   k=j;}
  Debug.Log($"GATES56 moved {moved} same {same} not there {gone}");
  var surface=land.GetComponent<Unity.AI.Navigation.NavMeshSurface>();surface.RemoveData();surface.navMeshData=null;
  var trunks=new GameObject("BakeTrunks");land.GetComponentInChildren<Forest>().Plant(trunks.transform);
  Physics.SyncTransforms();surface.BuildNavMesh();Object.DestroyImmediate(trunks);
  AssetDatabase.CreateAsset(surface.navMeshData,"Assets/Stage48/NavS.asset");
  int off=0;foreach(var a in Object.FindObjectsByType<NavMeshAgent>(FindObjectsInactive.Include,FindObjectsSortMode.None))if(!NavMesh.SamplePosition(a.transform.position,out _,1.5f,a.areaMask)){off++;Debug.Log("GATES56 off the ground: "+a.name+" "+a.transform.position);}
  Debug.Log("GATES56 off "+off);
  EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("save");Debug.Log("GATES56 saved");
 }
}
