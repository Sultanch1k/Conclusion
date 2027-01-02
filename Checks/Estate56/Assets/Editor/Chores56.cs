using System.Collections.Generic;
using System.IO;
using System.Linq;
using Conclusion.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

// Gives the people of the settlements something to do: the goods, the wood and the benches that stand around them, and somebody to talk to.
public static class Chores56 {
 struct Prop {public string name;public Vector3 at;public float turn;public Vector2 half;public Vector2 mid;}
 static readonly string[] tend={"Barrel","Barrels","Crate","Sack","Sacks","LogPile","Kegs","Haystack","Cart","HitchRail","Quern","ClayOven","HerbBed","HerbRack","TanVats","TanFrame","FishRack","Hive","ArmsRack","Anvil","Trestle","StallFood","StallCloth","MarketStall","TownWell","Woodpile","Cannon","Drum","Komora","ScribeTable","ScribeChest"}, seats={"LogSeat","Stool","RoundBench"};
 static float Far(Vector3 a,Vector3 b)=>Vector2.Distance(new Vector2(a.x,a.z),new Vector2(b.x,b.z));
 public static void Build(){
  var scene=EditorSceneManager.OpenScene("Assets/Stage48/World48K.unity");var host=Object.FindAnyObjectByType<HamletServer>();var land=host.land;var farm=host.farm;
  var surface=land.GetComponent<Unity.AI.Navigation.NavMeshSurface>();
  void Bake(string file){surface.RemoveData();surface.navMeshData=null;var trunks=new GameObject("BakeTrunks");land.GetComponentInChildren<Forest>().Plant(trunks.transform);Physics.SyncTransforms();surface.BuildNavMesh();Object.DestroyImmediate(trunks);if(file!=null)AssetDatabase.CreateAsset(surface.navMeshData,file);}
  // A second run starts from the ground as it was before the first.
  if(GameObject.Find("Chores 56")){Object.DestroyImmediate(GameObject.Find("Chores 56"));Bake(null);}
  var root=new GameObject("Chores 56").transform;var props=new List<Prop>();
  var s48=Object.FindAnyObjectByType<Settlement48>();
  var names=Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText("D:/CONCLUSION/Checks/B48/Tools/World/out48g/models.json")).Properties().Select(p=>p.Name).ToArray();
  using(var r=new BinaryReader(new MemoryStream(s48.map.bytes))){
   int total=r.ReadInt32(),groups=r.ReadInt32();r.ReadInt32();for(int i=0;i<groups;i++){r.ReadInt32();r.ReadInt32();for(int k=0;k<5;k++)r.ReadSingle();}
   for(int i=0;i<total;i++){int k=r.ReadInt32();var at=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());float turn=r.ReadSingle();
    var shape=s48.near[k];var b=shape.mesh.bounds;var a=shape.lie.MultiplyPoint3x4(b.min);var c=shape.lie.MultiplyPoint3x4(b.max);
    props.Add(new Prop{name=names[k],at=at,turn=turn,mid=new Vector2(a.x+c.x,a.z+c.z)*.5f,half=new Vector2(Mathf.Abs(a.x-c.x),Mathf.Abs(a.z-c.z))*.5f});}}
  foreach(Transform t in GameObject.Find("things").transform)if(t.gameObject.activeInHierarchy&&(tend.Contains(t.name)||seats.Contains(t.name))){
   var q=Quaternion.Inverse(Quaternion.Euler(0,t.eulerAngles.y,0));Vector3 lo=Vector3.one*1e9f,hi=-lo;
   foreach(var m in t.GetComponentsInChildren<MeshFilter>()){var b=m.sharedMesh.bounds;for(int c=0;c<8;c++){var p=q*(m.transform.TransformPoint(b.center+Vector3.Scale(b.extents,new Vector3((c&1)*2-1,(c&2)-1,(c&4)/2-1)))-t.position);lo=Vector3.Min(lo,p);hi=Vector3.Max(hi,p);}}
   if(hi.x>lo.x)props.Add(new Prop{name=t.name,at=t.position,turn=t.eulerAngles.y,mid=new Vector2(lo.x+hi.x,lo.z+hi.z)*.5f,half=new Vector2(hi.x-lo.x,hi.z-lo.z)*.5f});}
  Physics.SyncTransforms();var path=new NavMeshPath();var used=Object.FindObjectsByType<Standing>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(x=>x.act!=Doing.Sleep).Select(x=>x.transform.position).ToList();
  bool Reach(Vector3 a,Vector3 b,float most){if(!NavMesh.SamplePosition(a,out var h,1.5f,1)||!NavMesh.CalculatePath(h.position,b,1,path)||path.status!=NavMeshPathStatus.PathComplete)return false;float d=0;for(int i=1;i<path.corners.Length;i++)d+=Vector3.Distance(path.corners[i-1],path.corners[i]);return d<most;}
  bool Free(Vector3 p,float gap)=>!used.Any(u=>Far(u,p)<gap)&&!land.lots.Any(l=>l.Holds(p,-.3f));
  Standing Spot(string name,Doing act,Vector3 at,Vector3 look){var g=new GameObject(name);g.transform.SetParent(root);look.y=0;g.transform.SetPositionAndRotation(at,Quaternion.LookRotation(look));var s=g.AddComponent<Standing>();s.act=act;used.Add(at);return s;}
  var folk=host.folk.Where(n=>n&&n.day.Length>0).ToArray();var main=new Dictionary<Neighbour,Vector3>();
  foreach(var n in folk){
   // Where he spends the most hours on his feet.
   var hours=new Dictionary<Standing,float>();for(int i=0;i<n.day.Length;i++){float len=(i+1<n.day.Length?n.day[i+1].from:n.day[0].from+24)-n.day[i].from;foreach(var s in n.day[i].spots.Where(x=>x&&x.act is Doing.Stand or Doing.Tend or Doing.Forge or Doing.Scrape))hours[s]=(hours.TryGetValue(s,out var h)?h:0)+len/n.day[i].spots.Length;}
   var best=n.audience48?n.audience48:hours.OrderByDescending(p=>p.Value).First().Key;main[n]=best.transform.position;n.chores=new Standing[0];n.chat=null;n.friend=null;}
  int few=0,sum=0,put=0;
  GameObject Art(string id)=>AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Village/Folk/"+id+".prefab")??AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Village/"+id+".prefab")??throw new IOException(id);
  Prop Place(string id,Vector3 p,float turn){
   var g=(GameObject)PrefabUtility.InstantiatePrefab(Art(id),root);g.transform.SetPositionAndRotation(p,Quaternion.Euler(0,turn,0));var q=Quaternion.Inverse(Quaternion.Euler(0,turn,0));Vector3 lo=Vector3.one*1e9f,hi=-lo;
   foreach(var m in g.GetComponentsInChildren<MeshFilter>()){var b=m.sharedMesh.bounds;for(int c=0;c<8;c++){var v=q*(m.transform.TransformPoint(b.center+Vector3.Scale(b.extents,new Vector3((c&1)*2-1,(c&2)-1,(c&4)/2-1)))-p);lo=Vector3.Min(lo,v);hi=Vector3.Max(hi,v);}}
   foreach(var c in g.GetComponentsInChildren<Collider>())Object.DestroyImmediate(c);
   if(id!="Banner"&&id!="Home_Rug"){var wall=new GameObject("Wall");wall.transform.SetParent(g.transform,false);wall.transform.SetPositionAndRotation(p,Quaternion.Euler(0,turn,0));var box=wall.AddComponent<BoxCollider>();var k=wall.transform.lossyScale;box.center=Vector3.Scale((lo+hi)*.5f,new Vector3(1/k.x,1/k.y,1/k.z));box.size=Vector3.Scale(hi-lo,new Vector3(.9f/k.x,1/k.y,.9f/k.z));}
   put++;return new Prop{name=id,at=p,turn=turn,mid=new Vector2(lo.x+hi.x,lo.z+hi.z)*.5f,half=new Vector2(hi.x-lo.x,hi.z-lo.z)*.5f};}
  string[] Kit(Neighbour n)=>n.audience48?new[]{"ScribeTable","LogSeat"}:n.station48||n.tools.Any(t=>t.thing.name=="Pike")?new[]{"ArmsRack","LogSeat"}:n.home switch{"Scribe" or "Dyak" or "Prikaz" or "Reeve" or "Customs"=>new[]{"ScribeTable","ScribeChest","LogSeat"},"Healer" or "Hospice" or "Abbot"=>new[]{"HerbRack","HerbBed","LogSeat"},"Boat" or "Hunters" or "Miller"=>new[]{"LogPile","Sacks","LogSeat"},"Gunsmith" or "Armourer"=>new[]{"Anvil","ArmsRack","LogSeat"},"OrBey" or "Murza" or "Murza 2"=>new[]{"RoundBench","ScribeChest"},_=>new[]{"Sacks","Barrels","LogSeat"}};
  // Where a thing stands in nobody's way.
  void Furnish(Neighbour n,Vector3 at,int have){
   foreach(var id in Kit(n).Skip(have>0?1:0)){bool done=false;
    for(float r=3.2f;r<9&&!done;r+=.7f)for(int k=0;k<14&&!done;k++){float a=k*360f/14+r*31;var p=land.Rest(at+Quaternion.Euler(0,a,0)*Vector3.forward*r);
     if(!NavMesh.SamplePosition(p,out var h,.3f,1)||Mathf.Abs(h.position.y-p.y)>.3f||!NavMesh.FindClosestEdge(h.position,out var e,1)||e.distance<1.5f||!Free(h.position,1.7f)||props.Any(x=>Far(x.at,h.position)<2.2f)||!Reach(at,h.position,r*1.6f))continue;
     // Off the roads: their corners are where people walk.
     if(host.GetComponent<Ferry48>().routes.Any(w=>Enumerable.Range(1,w.points.Length-1).Any(i=>{Vector2 u=w.points[i-1],v=w.points[i],o=new Vector2(p.x,p.z);float t=Mathf.Clamp01(Vector2.Dot(o-u,v-u)/Mathf.Max(.01f,(v-u).sqrMagnitude));return Vector2.Distance(o,Vector2.Lerp(u,v,t))<2.4f;})))continue;
     var look=at-p;props.Add(Place(id,p,Mathf.Atan2(look.x,look.z)*Mathf.Rad2Deg));done=true;}}
  }
  // The five who rule receive people seated, under their colours.
  foreach(var n in folk.Where(n=>n.audience48)){
   var s=n.audience48.transform;var back=s.position-s.forward*.62f;s.gameObject.GetComponent<Standing>().act=Doing.Sit;
   var old=s.Find("Seat 56");if(old)Object.DestroyImmediate(old.gameObject);var rest=new GameObject("Seat 56").transform;rest.SetParent(s,false);rest.SetPositionAndRotation(land.Rest(back)+Vector3.up*.44f,s.rotation);n.audience48.rest=rest;
   Place("Home_Bench",land.Rest(back),s.eulerAngles.y);if(n.called.StartsWith("Богдан"))foreach(int e in new[]{-1,1})Place("Banner",land.Rest(back+s.right*e*1.7f-s.forward*.5f),s.eulerAngles.y);EditorUtility.SetDirty(n.audience48);}
  for(int pass=0;pass<2;pass++)foreach(var n in folk){
   if(pass==1){if(n.chores.Length>=2)continue;Furnish(n,main[n],n.chores.Length);sum-=n.chores.Length;}
   var at=main[n];bool ruler=n.audience48,armed=n.station48||n.tools.Any(t=>t.thing.name=="Pike");float wide=ruler?10:14;var got=new List<Standing>();var kinds=new Dictionary<string,int>();
   foreach(var p in props.Where(p=>Far(p.at,at)<wide+3&&Mathf.Abs(p.at.y-at.y)<2.5f).OrderBy(p=>Far(p.at,at))){
    if(got.Count>=5)break;bool seat=seats.Contains(p.name);if(!seat&&(!tend.Contains(p.name)||armed&&p.name!="ArmsRack"&&p.name!="Cannon"&&p.name!="HitchRail"&&p.name!="Barrel"))continue;
    if(ruler&&!seat&&p.name!="ScribeTable")continue;kinds.TryGetValue(p.name,out int same);if(same>=(seat?2:2))continue;
    var q=Quaternion.Euler(0,p.turn,0);var mid=p.at+q*new Vector3(p.mid.x,0,p.mid.y);
    foreach(var side in new[]{Vector3.forward,Vector3.back,Vector3.right,Vector3.left}.OrderBy(d=>Far(mid+q*d*1.2f,at))){
     if(seat&&p.name=="LogSeat"&&side.x!=0)continue;
     float deep=Mathf.Abs(side.x)>0?p.half.x:p.half.y;var spot=mid+q*side*(deep+.48f);
     if(!NavMesh.SamplePosition(spot,out var h,.45f,1)||Far(h.position,spot)>.4f||Far(h.position,at)>wide||!Free(h.position,.9f)||!Reach(at,h.position,wide*2.2f))continue;
     var s=Spot(n.called+" "+p.name,seat?Doing.Sit:p.name=="Anvil"&&n.tools.Any(t=>t.thing.name=="Hammer")?Doing.Forge:Doing.Tend,h.position,seat?q*side:-(q*side));
     if(seat){var rest=new GameObject("Rest").transform;rest.SetParent(s.transform,false);rest.SetPositionAndRotation(mid+Vector3.up*(p.name=="RoundBench"?.45f:.42f),Quaternion.LookRotation(q*side));s.rest=rest;}
     got.Add(s);kinds[p.name]=same+1;break;}}
   if(pass==1)got.InsertRange(0,n.chores);n.chores=got.ToArray();sum+=got.Count;
  }
  // The nearest two talk. Nobody has two such friends.
  var lone=folk.ToList();int pairs=0;
  foreach(var (a,b) in folk.SelectMany(a=>folk.Where(b=>string.CompareOrdinal(a.called,b.called)<0).Select(b=>(a,b))).Where(x=>Far(main[x.a],main[x.b])<24&&Mathf.Abs(main[x.a].y-main[x.b].y)<2.5f).OrderBy(x=>Far(main[x.a],main[x.b])+(x.a.home==x.b.home?4:0))){
   if(!lone.Contains(a)||!lone.Contains(b))continue;var mid=(main[a]+main[b])*.5f;bool done=false;
   for(float r=0;r<8&&!done;r+=.8f)for(int k=0;k<12&&!done;k++){
    var c=mid+Quaternion.Euler(0,k*30,0)*Vector3.forward*r;var d=Quaternion.Euler(0,k*57,0)*Vector3.right*.62f;
    if(!NavMesh.SamplePosition(land.Rest(c+d),out var p,.5f,1)||!NavMesh.SamplePosition(land.Rest(c-d),out var q,.5f,1)||Far(p.position,q.position)<1||Far(p.position,q.position)>1.5f||!Free(p.position,1)||!Free(q.position,1)||!Reach(main[a],p.position,34)||!Reach(main[b],q.position,34))continue;
    var x=Spot(a.called+" talks",Doing.Talk,p.position,q.position-p.position);var y=Spot(b.called+" talks",Doing.Talk,q.position,p.position-q.position);x.rest=y.transform;y.rest=x.transform;
    a.chat=x;b.chat=y;a.friend=b;b.friend=a;done=true;pairs++;}
   if(done){lone.Remove(a);lone.Remove(b);}}
  Bake("Assets/Stage48/NavT.asset");
  bool Cut(Neighbour n,Standing c){if(Reach(main[n],c.transform.position,60)||NavMesh.SamplePosition(c.transform.position,out var h,.6f,1)&&Reach(main[n],h.position,60))return false;Debug.Log("CHORE56 cut off "+c.name);return true;}
  foreach(var n in folk){n.chores=n.chores.Where(c=>!Cut(n,c)).ToArray();if(n.chat&&Cut(n,n.chat)){var f=n.friend;f.chat=null;f.friend=null;n.chat=null;n.friend=null;}}
  few=folk.Count(n=>n.chores.Length<2);Debug.Log("CHORE56 things "+put);
  foreach(var n in folk){EditorUtility.SetDirty(n);PrefabUtility.RecordPrefabInstancePropertyModifications(n);if(n.chores.Length<2)Debug.Log($"CHORE56 few {n.home} {n.called} {n.chores.Length} friend {n.friend?.called} at {main[n]}");}
  Debug.Log($"CHORE56 people {folk.Length} chores {sum} few {few} pairs {pairs}");
  EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("save");Debug.Log("CHORE56 saved");
 }
}
