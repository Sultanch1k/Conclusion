using UnityEngine;
using UnityEngine.AI;
using UnityEditor.SceneManagement;
using Newtonsoft.Json.Linq;
using System.IO;
using System.Collections.Generic;
public static class WalkAudit48 {
 public static void Check(){
  EditorSceneManager.OpenScene("Assets/Stage48/World48H.unity");
  var map=JObject.Parse(File.ReadAllText("D:/CONCLUSION/Checks/B48/Tools/World/out48h/walks.json"));
  using var log=new StreamWriter("D:/CONCLUSION/Checks/H48walks.tsv");
  int total=0,passed=0,missing=0,nodes=0,detours=0;
  var path=new NavMeshPath();
  foreach(var town in map["settlements"]){
   var pos=new Dictionary<string,Vector3>();
   foreach(var n in town["nodes"]){
    nodes++;
    var p=new Vector3((float)n["x"],(float)n["y"],(float)n["z"]);
    if(NavMesh.SamplePosition(p,out var hit,2,1))pos[(string)n["id"]]=hit.position;
    else{missing++;log.WriteLine($"MISS\t{town["id"]}\t{n["id"]}\t{p}");}
   }
   foreach(var e in town["edges"]){
    total++;
    if(!pos.TryGetValue((string)e["a"],out var a)||!pos.TryGetValue((string)e["b"],out var b)||
     !NavMesh.CalculatePath(a,b,1,path)||path.status!=NavMeshPathStatus.PathComplete){
     log.WriteLine($"NO_PATH\t{town["id"]}\t{e["id"]}");continue;
    }
    passed++;var pts=path.corners;float length=0;
    for(int i=1;i<pts.Length;i++)length+=Vector3.Distance(pts[i-1],pts[i]);
    if(length>(float)e["length"]*1.5f+4){detours++;log.WriteLine($"DETOUR\t{town["id"]}\t{e["id"]}\t{length}\t{e["length"]}");}
   }
  }
  string result=$"WALK48 points {nodes-missing}/{nodes} paths {passed}/{total} detours {detours}";
  log.WriteLine(result);Debug.Log(result);
 }
}
