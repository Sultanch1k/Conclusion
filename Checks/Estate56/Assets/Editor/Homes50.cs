using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Conclusion.World;
// The people, holdings and seats of the old flat map move to the new one, and what is left of the old towns is put away.
public static class Homes50 {
 static HamletServer host; static Lands land; static Transform old, root, things;
 static readonly List<Vector3> used=new();
 static Bounds Box(Component t){var rs=t.GetComponentsInChildren<Renderer>();var b=new Bounds(t.transform.position,Vector3.zero);foreach(var r in rs)b.Encapsulate(r.bounds);return b;}
 static float Far(Vector3 a,Vector3 b)=>Vector2.Distance(new Vector2(a.x,a.z),new Vector2(b.x,b.z));
 static bool Yard(Vector3 p)=>land.lots.Any(l=>l.Holds(p,-.5f));
 // A place on the ground where a man can stand and walk away.
 static Vector3 Free(Vector3 c,float from,float to,float wide=.7f,float apart=1.5f){
  for(float r=from;r<=to;r+=.6f)for(int k=0;k<16;k++){
   float a=(k*137.5f+r*40)*Mathf.Deg2Rad;var p=c+new Vector3(Mathf.Sin(a),0,Mathf.Cos(a))*r;p=land.Rest(p);
   if(p.y<.8f||!NavMesh.SamplePosition(p,out var h,.7f,1)||Far(h.position,p)>.35f)continue;
   if(NavMesh.FindClosestEdge(h.position,out var e,1)&&e.distance<wide)continue;
   if(used.Any(u=>Far(u,h.position)<apart)||Yard(h.position)||!Reach(h.position))continue;
   used.Add(h.position);return h.position;
  }
  throw new IOException("No place near "+c);
 }
 // One more building of a kind the land has already.
 static Transform Set(Vector3 c,string name,float wide){var at=Free(c,30,80,wide,wide+2);var way=c-at;way.y=0;var t=Object.Instantiate(Near(c,name).gameObject,at,Quaternion.LookRotation(way),root).transform;t.name=name;return t;}
 static NavMeshPath path;
 static Vector3[] hubs;
 static bool Reach(Vector3 p){foreach(var h in hubs.OrderBy(x=>Far(x,p)).Take(3))if(NavMesh.CalculatePath(p,h,1,path)&&path.status==NavMeshPathStatus.PathComplete)return true;return false;}
 static Transform Near(Vector3 c,params string[] names)=>things.Cast<Transform>().Where(t=>names.Contains(t.name)).OrderBy(t=>Far(t.position,c)).First();
 static readonly HashSet<Transform> taken=new();
 static Transform Take(Vector3 c,params string[] names){var t=things.Cast<Transform>().Where(x=>names.Contains(x.name)&&!taken.Contains(x)).OrderBy(x=>Far(x.position,c)).First();taken.Add(t);return t;}
 static void Bake(string file){
  var surface=land.GetComponent<Unity.AI.Navigation.NavMeshSurface>();surface.RemoveData();surface.navMeshData=null;
  var trunks=new GameObject("BakeTrunks");land.GetComponentInChildren<Forest>().Plant(trunks.transform);
  Physics.SyncTransforms();surface.BuildNavMesh();Object.DestroyImmediate(trunks);
  AssetDatabase.CreateAsset(surface.navMeshData,file);
 }
 static bool Lives(Transform t)=>t.GetComponentInChildren<Standing>(true)||t.GetComponentInChildren<Neighbour>(true)||t.GetComponentInChildren<WorldSite>(true)||t.GetComponentInChildren<Prey>(true);
 static int hidden;
 static void Hide(Transform t){
  if(t.GetComponent<Neighbour>()||t.GetComponent<Prey>())return;
  if(!Lives(t)){if(t.gameObject.activeSelf&&t.GetComponentInChildren<Renderer>())hidden++;t.gameObject.SetActive(false);return;}
  if(t.TryGetComponent<Renderer>(out var r))r.enabled=false;if(t.TryGetComponent<Collider>(out var c))c.enabled=false;
  foreach(Transform k in t.Cast<Transform>().ToArray())Hide(k);
 }
 static void Drop(Transform t){var p=t.position;p.y=land.Rest(p).y;t.position=p;}
 public static void Build(){
  var scene=EditorSceneManager.OpenScene("Assets/Stage48/World48K.unity");
  host=Object.FindAnyObjectByType<HamletServer>();land=host.land;old=GameObject.Find("Sloboda 1648").transform;things=GameObject.Find("things").transform;
  if(GameObject.Find("Homes 50"))throw new IOException("Already done");
  root=new GameObject("Homes 50").transform;
  Physics.SyncTransforms();path=new NavMeshPath();
  var ferry=host.GetComponent<Ferry48>();
  hubs=ferry.routes.SelectMany(r=>r.points).Select(p=>land.Rest(new Vector3(p.x,0,p.y))).Where(p=>NavMesh.SamplePosition(p,out _,2,1)).ToArray();
  // Who has to move: his places are far from the ground.
  var lost=new Dictionary<Standing,(string home,string who)>();
  foreach(var n in host.folk.Where(x=>x))foreach(var v in n.day.SelectMany(s=>s.spots).Where(x=>x))
   if(Mathf.Abs(v.transform.position.y-land.Rest(v.transform.position).y)>.6f&&!lost.ContainsKey(v))lost.Add(v,(n.home,n.called));
  // The benches and beds go with them. The place of the other one in a talk is not a bench.
  var seats=new Dictionary<Transform,(Vector3 at,Quaternion turn)>();
  foreach(var v in lost.Keys)if(v.rest&&!v.rest.GetComponent<Standing>()&&!seats.ContainsKey(v.rest)){seats.Add(v.rest,(v.rest.position,v.rest.rotation));}
  var origin=lost.Keys.ToDictionary(v=>v,v=>(at:v.transform.position,turn:v.transform.rotation));
  foreach(var r in seats.Keys)r.SetParent(root,true);
  foreach(var v in lost.Keys)v.transform.SetParent(root,true);
  var frames=old.Find("Krynychne").Cast<Transform>().Where(t=>t.name=="TanFrame").ToArray();
  var forges=new[]{old.Find("Krynychne/Smithy"),old.Find("Mostyshche/Smithy")};
  // The old towns.
  foreach(var name in new[]{"Krynychne","Camp","Mostyshche"})foreach(Transform t in old.Find(name).Cast<Transform>().ToArray())if(!frames.Contains(t))Hide(t);
  foreach(var name in new[]{"Lands beyond","Capitals"})foreach(Transform a in old.Find(name).Cast<Transform>().ToArray())foreach(Transform t in a.Cast<Transform>().ToArray())Hide(t);
  Debug.Log("HOMES50 put away "+hidden);
  // Small things that hang over the ground or lie under it.
  foreach(var t in old.Find("Posts").Cast<Transform>())foreach(Transform k in t)Drop(k);
  foreach(var t in old.Find("Works").Cast<Transform>())if(t.name.StartsWith("Clay"))Drop(t);
  foreach(var v in host.GetComponentsInChildren<Standing>(true).Concat(Object.FindObjectsByType<Standing>(FindObjectsInactive.Include,FindObjectsSortMode.None)).Distinct())
   if(!lost.ContainsKey(v)&&v.act!=Doing.Sleep&&Mathf.Abs(v.transform.position.y-land.Rest(v.transform.position).y)>1&&(v.name.Contains("watch")||v.name.StartsWith("Town road")))Drop(v.transform);
  var office=GameObject.Find("Village office").transform;office.position+=Vector3.up*(land.Rest(host.office.transform.position).y-host.office.transform.position.y);
  // The holdings stand where they were unless there is water or somebody's yard now. The thrones go to the new courts.
  var places=new List<Ferry48.Site>(ferry.sites);
  foreach(var l in host.farm.lairs.places){
   Vector3 at=land.Rest(new Vector3(l.at.x,0,l.at.y));float turn=l.turn;
   if(l.throne){var seat=GameObject.Find((l.seat==Side.Free?"Sich":l.seat.ToString())+"_Seat").transform;
    bool found=false;for(float d=14;d<34&&!found;d+=2)foreach(var side in new[]{0f,20,-20,40,-40}){var p=land.Rest(seat.position+Quaternion.Euler(0,side,0)*seat.forward*d);
     if(!NavMesh.SamplePosition(p,out var h,1,1)||!Reach(h.position)||NavMesh.FindClosestEdge(h.position,out var e,1)&&e.distance<3)continue;at=h.position;turn=seat.eulerAngles.y;found=true;break;}
    if(!found)throw new IOException(l.id);
   }else{
    bool Good(Vector3 p,float wide){p=land.Rest(p);if(p.y<1.2f||!NavMesh.SamplePosition(p,out var h,1,1)||!Reach(h.position))return false;for(int k=0;k<8;k++){var q=land.Rest(p+Quaternion.Euler(0,k*45,0)*Vector3.forward*wide);if(q.y<1||Yard(q)||Mathf.Abs(q.y-p.y)>3.5f)return false;}
     return !land.lots.Any(t=>Vector2.Distance(t.at,new Vector2(p.x,p.z))<45)&&!host.farm.firms.places.Any(f=>places.Any(s=>s.id==f.id&&Vector2.Distance(s.at,new Vector2(p.x,p.z))<45));}
    if(!Good(at,12)){bool found=false;for(float r=10;r<260&&!found;r+=10)for(int k=0;k<24&&!found;k++){var p=at+Quaternion.Euler(0,k*15,0)*Vector3.forward*r;if(Good(p,12)){at=land.Rest(p);found=true;}}if(!found)throw new IOException(l.id);}
    var group=old.Find("Holdings/"+l.id);var shift=at-group.position;shift.y=0;
    foreach(Transform k in group){k.position+=shift;Drop(k);}
   }
   Debug.Log($"HOMES50 {l.id} {l.at} -> {at}");
   places.Add(new Ferry48.Site{id=l.id,at=new Vector2(at.x,at.z),turn=turn});
  }
  ferry.sites=places.ToArray();
  Physics.SyncTransforms();Bake("Assets/Stage48/NavL.asset");
  // The households.
  var heart=new Dictionary<string,Vector3>{["Host"]=new(-75,0,70),["Market"]=new(195,0,40),["Tsar"]=GameObject.Find("Tsar_Seat").transform.position,["Khan"]=GameObject.Find("Khan_Seat").transform.position,["Sich"]=GameObject.Find("Sich_Seat").transform.position};
  Transform Post(string home){
   var h=heart["Host"];var m=heart["Market"];
   switch(home){
    case "Smith":return Take(h,"Smithy");case "Keeper":return Take(h,"Tavern","Inn");
    case "Tanner":case "Miller":case "Healer":return Take(h,"Khata");
    case "Stall":return Take(m,"StallFood");case "Gunsmith":return Set(m,"Smithy",6);
    case "Potter":case "Beekeeper":case "Weaver":case "Carter":return Take(m,"StallCloth");
    case "Armourer":return Take(heart["Tsar"],"Smithy","Khata");case "Herdsman":return Take(heart["Khan"],"Haystack","Khata");
    case "Bazaar":return Set(heart["Khan"]+GameObject.Find("Khan_Seat").transform.forward*30,"StallCloth",4);case "Murza 2":return Take(heart["Khan"],"Khan_House");case "Roses":return Take(heart["Khan"],"Bed");
    case "Boat":return Take(heart["Sich"],"Boat");case "Cook":return Take(heart["Sich"],"Campfire","Kegs");
   }
   throw new IOException(home);
  }
  var posts=new Dictionary<string,Transform>();
  var inn=Near(heart["Host"],"Tavern","Inn");var done=new HashSet<Standing>();
  var square=heart["Host"]+new Vector3(-10,0,5);
  void Put(Standing v,Vector3 at,Quaternion turn){
   var was=origin[v];v.transform.SetPositionAndRotation(at,turn);done.Add(v);
   if(v.rest&&seats.TryGetValue(v.rest,out var s)){v.rest.SetPositionAndRotation(at+turn*Quaternion.Inverse(was.turn)*(s.at-was.at),turn*Quaternion.Inverse(was.turn)*s.turn);}
  }
  Quaternion To(Vector3 from,Vector3 to){to.y=from.y;return (to-from).sqrMagnitude<.01f?Quaternion.identity:Quaternion.LookRotation(to-from);}
  foreach(var (v,who) in lost.OrderBy(p=>p.Key.act==Doing.Talk?1:0).ThenBy(p=>p.Key.act==Doing.Forge?0:1).ThenBy(p=>p.Key.name,System.StringComparer.Ordinal).Select(p=>(p.Key,p.Value))){
   if(done.Contains(v))continue;
   if(!posts.TryGetValue(who.home,out var anchor))posts[who.home]=anchor=Post(who.home);
   var c=Box(anchor).center;c.y=anchor.position.y;float edge=Mathf.Max(Box(anchor).extents.x,Box(anchor).extents.z);
   if(v.act==Doing.Sleep){
    var hut=Near(c,"Khata","House","TownHouse","Khan_House","Sich_House");var mid=Box(hut).center;mid.y=hut.position.y;
    var at=Free(mid,4,14,.4f,.8f);Put(v,at,To(at,mid));
    v.rest.position=mid+Vector3.up*.6f+Vector3.right*(done.Count%3-1);foreach(var r in v.rest.GetComponentsInChildren<Renderer>())r.enabled=false;foreach(var r in v.rest.GetComponentsInChildren<Collider>())r.enabled=false;
    continue;
   }
   if(v.act==Doing.Talk&&v.rest&&v.rest.GetComponent<Standing>() is {} other&&other){
    if(done.Contains(other)){var at=Free(other.transform.position,1.1f,4,.4f,1);Put(v,at,To(at,other.transform.position));other.transform.rotation=To(other.transform.position,at);}
    else{var at=Free(v.name.StartsWith("Talk")?(who.home is "Stall" or "Gunsmith"?heart["Market"]:square):c,1,16);Put(v,at,To(at,c));}
    continue;
   }
   if(v.name is "Anvil" or "Town anvil" or "Trough" or "Town trough"){
    var forge=forges[v.name.StartsWith("Town")?1:0];var local=Quaternion.Inverse(forge.rotation)*(origin[v].at-forge.position);
    var at=land.Rest(anchor.position+anchor.rotation*local);used.Add(at);Put(v,at,anchor.rotation*Quaternion.Inverse(forge.rotation)*origin[v].turn);continue;
   }
   if(v.act==Doing.Scrape){
    var frame=frames.OrderBy(f=>Far(f.position,origin[v].at)).First();var at=Free(c,edge+1.2f,16,2);var turn=To(at,c);var rel=Quaternion.Inverse(origin[v].turn);
    var fp=frame.position;var fr=frame.rotation;Put(v,at,turn);frame.SetParent(root,true);frame.SetPositionAndRotation(land.Rest(at+turn*rel*(fp-origin[v].at)),turn*rel*fr);used.Add(frame.position);continue;
   }
   Vector3 near=c;float start=edge*.7f;
   if(v.name.StartsWith("Inn ")||who.home=="Keeper"&&v.act!=Doing.Dine){near=Box(inn).center;near.y=inn.position.y;start=3.5f;}
   else if(v.name.StartsWith("Square ")){near=square;start=0;}
   else if(v.name.StartsWith("Well ")){var well=GameObject.Find("props").transform.Cast<Transform>().Concat(things.Cast<Transform>().Where(t=>t.name=="Well")).Where(t=>t.name.Contains("Well")).OrderBy(t=>Far(t.position,c)).First();if(Far(well.position,c)<120){near=well.position;start=1.6f;}}
   else if(v.name.StartsWith("Garden")){var bed=Near(c,"Bed");if(Far(bed.position,c)<40){near=bed.position;start=1.5f;}}
   else if(v.name=="Mill"){near=Near(c,"Komora","StoneStore").position;start=4;}
   bool sits=v.act is Doing.Sit or Doing.Dine or Doing.Read;
   var spot=Free(near,start,start+18,sits?.9f:.5f,sits?1.9f:1.4f);
   Put(v,spot,sits?To(near,spot):To(spot,near));
  }
  Debug.Log($"HOMES50 moved {done.Count} of {lost.Count}");
  // Benches where a tired man sits down.
  foreach(var s in host.sites.Where(x=>x&&x.kind==SiteKind.Seat&&Mathf.Abs(x.transform.position.y-land.Rest(x.transform.position).y)>.6f)){
   var c=s.name.Contains("camp")?new Vector3(-98,0,102):s.name.Contains("town")?heart["Market"]:s.name.Contains("Sich")?heart["Sich"]:s.name.Contains("inn")?inn.position:square;
   var at=Free(c,s.name.Contains("inn")?4:2,30,1.2f,2);
   var off=s.access.position-s.transform.position;off.y=0;var turn=To(c,at);var side=Quaternion.LookRotation(off);
   s.transform.SetParent(root,true);s.access.SetParent(root,true);
   var bench=Object.Instantiate(Near(c,"LogSeat").gameObject,at,turn,root);bench.name="LogSeat";
   s.transform.SetPositionAndRotation(at,turn*Quaternion.Inverse(side)*s.transform.rotation);s.access.SetPositionAndRotation(land.Rest(at+turn*Vector3.forward*off.magnitude),turn*Quaternion.Inverse(side)*s.access.rotation);
  }
  foreach(var n in host.folk.Where(x=>x)){var p=n.day.SelectMany(s=>s.spots).FirstOrDefault(x=>x);if(p&&lost.ContainsKey(p))n.transform.position=p.transform.position;}
  int bad=0;foreach(var n in host.folk.Where(x=>x))foreach(var v in n.day.SelectMany(s=>s.spots).Where(x=>x).Distinct())
   if(Mathf.Abs(v.transform.position.y-land.Rest(v.transform.position).y)>1&&v.act!=Doing.Sleep){bad++;Debug.Log($"HOMES50 still {n.called} {v.name} {v.transform.position}");}
  foreach(var p in posts)Debug.Log($"HOMES50 {p.Key} by {p.Value.name} {p.Value.position}");
  Debug.Log("HOMES50 bad "+bad);
  foreach(var a in Object.FindObjectsByType<NavMeshAgent>(FindObjectsInactive.Include,FindObjectsSortMode.None))
   if(NavMesh.SamplePosition(land.Rest(a.transform.position),out var hit,12,a.areaMask))a.transform.position=hit.position;
  EditorUtility.SetDirty(ferry);EditorSceneManager.MarkSceneDirty(scene);
  if(!EditorSceneManager.SaveScene(scene))throw new IOException();
  AssetDatabase.SaveAssets();Debug.Log("HOMES50 saved");
 }
}
