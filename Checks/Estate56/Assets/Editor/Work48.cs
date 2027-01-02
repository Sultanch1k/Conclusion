using UnityEngine;
using UnityEngine.AI;
using UnityEditor.SceneManagement;
using Conclusion.World;
using Newtonsoft.Json.Linq;
using System.Linq;
using System.IO;
using System.Collections.Generic;
// [ПРОПОЗИЦІЯ] Separate scenario. Keep totals fixed, retain original scene.
public static class Work48 {
 public static void Build(){
 var scene=EditorSceneManager.OpenScene("Assets/Stage48/Play48.unity",OpenSceneMode.Single);
 var host=Object.FindAnyObjectByType<HamletServer>();
 var l=host.land;
 var data=JObject.Parse(File.ReadAllText("D:/CONCLUSION/Checks/B48/Tools/World/out48/world.json"));
 var groups=data["lands"].Select((t,i)=>(key:(string)t["place"],lot:l.lots[i])).GroupBy(x=>x.key);
 var taken=new HashSet<Transform>();
 foreach(var group in groups){
 var center=group.Select(e=>e.lot.at).Aggregate(Vector2.zero,(a,b)=>a+b)/group.Count();
 Vector3 Spot(float angle){
 var best=Vector3.zero;float score=float.MaxValue;
 for(int i=0;i<180;i++){
 var q=center+new Vector2(Mathf.Sin(angle+i*2.4f),Mathf.Cos(angle+i*2.4f))*(20+i%60);
 if(!NavMesh.SamplePosition(l.Rest(new Vector3(q.x,0,q.y)),out var hit,2,1))continue;
 var p=hit.position;
 if(l.lots.Any(x=>x.Holds(p,-4))||taken.Any(x=>Vector3.Distance(x.position,p)<7))continue;
 float d=group.Max(x=>Vector2.Distance(x.lot.at,new Vector2(p.x,p.z)));
 if(d<score){score=d;best=p;}
 }
 return best;
 }
 void Move(Transform[] list,float angle,float range){
 var next=Spot(angle);if(next==Vector3.zero)return;
 if(list.Any(t=>group.All(x=>Vector2.Distance(x.lot.at,new Vector2(t.position.x,t.position.z))<range))){taken.Add(list.First(t=>group.All(x=>Vector2.Distance(x.lot.at,new Vector2(t.position.x,t.position.z))<range)));return;}
 var donor=list.Where(t=>!taken.Contains(t)).OrderByDescending(t=>l.lots.Min(x=>Vector2.Distance(x.at,new Vector2(t.position.x,t.position.z)))).FirstOrDefault();
 if(donor==null)return;
 donor.position=next;taken.Add(donor);
 }
 foreach(var kind in new[]{SiteKind.Timber,SiteKind.Stone})Move(host.sites.Where(s=>s && s.kind==kind && s.name.Contains("far")).Select(s=>s.transform).ToArray(),(int)kind,110);
 Move(host.wild.Where(p=>p && p.Breed=="Boar" && p.name.Contains("far")).Select(p=>p.transform).ToArray(),4,95);
 }
 Debug.Log("WORK48 reserved "+taken.Count);
 if(!EditorSceneManager.SaveScene(scene,"Assets/Stage48/Work48.unity"))throw new IOException();
 }
}
