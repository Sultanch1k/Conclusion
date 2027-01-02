using UnityEngine; using UnityEngine.AI; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using Conclusion.World;
// Bands must not sit where peaceful people work.
public static class Lairs50 {
 static float Flat(Vector3 a,Vector3 b){a.y=b.y=0;return Vector3.Distance(a,b);}
 static List<Vector3> ways;
 static void Ways(HamletServer host){ways=new List<Vector3>();var path=new NavMeshPath();var land=host.land;var ends=new List<Vector3>{host.trader.access.position,host.office.access.position};
  foreach(var f in host.GetComponent<Ferry48>().banks)ends.Add(f);
  for(int i=0;i<land.lots.Length;i+=5){var a=land.Rest(new Vector3(land.lots[i].gate.x,0,land.lots[i].gate.y));if(!NavMesh.SamplePosition(a,out var s,4,1))continue;
   foreach(var e in ends)if(NavMesh.SamplePosition(e,out var h,4,1)&&NavMesh.CalculatePath(s.position,h.position,1,path))for(int k=1;k<path.corners.Length;k++){var d=path.corners[k]-path.corners[k-1];for(float m=0;m<d.magnitude;m+=8)ways.Add(path.corners[k-1]+d.normalized*m);}}
  Debug.Log("LAIR ways "+ways.Count);}
 static (float d,string n) Near(HamletServer host,Vector3 p,string self){
  var l=new List<(float,string)>();var land=host.land;
  foreach(var s in host.sites)if(s&&s.isActiveAndEnabled)l.Add((Flat(s.access.position,p),"site "+s.kind));
  foreach(var o in land.lots)l.Add((Flat(new Vector3(o.gate.x,0,o.gate.y),p)-40,"lot "+o.name));
  foreach(var o in host.GetComponent<Ferry48>().sites)if(o.id!=self)l.Add((Flat(new Vector3(o.at.x,0,o.at.y),p),"place "+o.id));
  foreach(var o in HorseRoads.spots)l.Add((Flat(o,p),"letter"));
  foreach(var o in host.folk)if(o)l.Add((Flat(o.transform.position,p),"folk "+o.called));
  float way=float.MaxValue;foreach(var w in ways)way=Mathf.Min(way,(new Vector2(w.x-p.x,w.z-p.z)).sqrMagnitude);l.Add((Mathf.Sqrt(way)+20,"way"));
  return l.OrderBy(x=>x.Item1).First();}
 public static void Audit(){Do(false);} public static void Move(){Do(true);}
 static void Do(bool move){
  var scene=EditorSceneManager.OpenScene("Assets/Stage48/World48K.unity");var host=Object.FindAnyObjectByType<HamletServer>();var land=host.land;Physics.SyncTransforms();var ferry=host.GetComponent<Ferry48>();
  Ways(host);var cfg=ferry.sites;int n=0;var path=new NavMeshPath();
  foreach(var l in host.farm.lairs.places){int i=System.Array.FindIndex(cfg,s=>s.id==l.id);if(i<0){Debug.Log("LAIR no site "+l.id);continue;}
   var p=land.Rest(new Vector3(cfg[i].at.x,0,cfg[i].at.y));var near=Near(host,p,l.id);Debug.Log($"LAIR {l.id} throne {l.throne} at {p} nearest {near.d:0} {near.n}");
   if(l.throne||near.d>=60)continue;
   Vector3 best=default;float far=0;
   for(int r=20;r<=160&&far<70;r+=10)for(int a=0;a<360;a+=15){var q=land.Rest(p+Quaternion.Euler(0,a,0)*Vector3.forward*r);if(q.y<.6f)continue;
    if(!NavMesh.SamplePosition(q,out var h,.6f,1)||!NavMesh.SamplePosition(p,out var h0,3,1)||!NavMesh.CalculatePath(h0.position,h.position,1,path)||path.status!=NavMeshPathStatus.PathComplete)continue;
    float lo=q.y,hi=q.y;bool solid=false;for(int k=0;k<8;k++){var e=land.Rest(q+Quaternion.Euler(0,k*45,0)*Vector3.forward*7);lo=Mathf.Min(lo,e.y);hi=Mathf.Max(hi,e.y);}
    foreach(var c in Physics.OverlapSphere(q+Vector3.up,6))if(!(c is TerrainCollider)&&!c.isTrigger)solid=true;
    if(solid||hi-lo>1.8f)continue;var w=Near(host,q,l.id).d;if(w>far){far=w;best=q;}}
   Debug.Log($"LAIR   {l.id} -> {best} clear {far:0}");
   if(move&&far>near.d+10){cfg[i].at=new Vector2(best.x,best.z);n++;var shift=best-p;shift.y=0;
    foreach(Transform k in GameObject.Find("Sloboda 1648").transform.Find("Holdings/"+l.id)){var was=k.position;var to=was+shift;to.y=was.y-land.Rest(was).y+land.Rest(to).y;k.position=to;}}}
  if(move){UnityEditor.EditorUtility.SetDirty(ferry);
   // Rails: nobody rides off the side of a bridge.
   if(!GameObject.Find("Rail bridge"))foreach(var b in Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None).Where(c=>c.name.StartsWith("Proxy bridge")).ToArray()){
    var t=b.transform;var half=Vector3.Scale(b.size,t.lossyScale)*.5f;var c=t.TransformPoint(b.center);bool lx=half.x>half.z;var ax=lx?t.right:t.forward;var side=lx?t.forward:t.right;float L=lx?half.x:half.z,W=lx?half.z:half.x;
    foreach(int e in new[]{-1,1}){var g=new GameObject("Rail bridge");g.layer=b.gameObject.layer;g.isStatic=b.gameObject.isStatic;g.transform.SetParent(t.parent,true);g.transform.rotation=Quaternion.LookRotation(ax,Vector3.up);g.transform.position=c+side*e*(W-.05f)+Vector3.up*(half.y+.6f);g.AddComponent<BoxCollider>().size=new Vector3(.1f,1.2f,L*2+1.5f);}}
   var surface=land.GetComponent<Unity.AI.Navigation.NavMeshSurface>();surface.RemoveData();surface.navMeshData=null;
   var trunks=new GameObject("BakeTrunks");land.GetComponentInChildren<Forest>().Plant(trunks.transform);Physics.SyncTransforms();surface.BuildNavMesh();Object.DestroyImmediate(trunks);
   UnityEditor.AssetDatabase.CreateAsset(surface.navMeshData,"Assets/Stage48/NavR.asset");
   EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);}
  Debug.Log($"LAIR moved {n}");
 }}
