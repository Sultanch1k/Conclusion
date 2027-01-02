using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Conclusion.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

// Gives every address of the stock its number and puts the missing buildings where there is room. Yards and buildings of the approved map are never moved.
public static class Estate56 {
 const string Scene="Assets/Stage48/World48K.unity";
 static float Far(Vector2 a,Vector2 b)=>Vector2.Distance(a,b);
 static Vector2 Flat(Vector3 p)=>new(p.x,p.z);
 static readonly Side[] sides={Side.Host,Side.Crown,Side.Free,Side.Tsar,Side.Khan};
 static readonly string[] mark={"Г","Р","С","М","К"};
 static Bounds Size(Transform t){
  var q=Quaternion.Inverse(Quaternion.Euler(0,t.eulerAngles.y,0));var b=new Bounds();bool any=false;
  foreach(var m in t.GetComponentsInChildren<MeshFilter>(true)){if(!m.sharedMesh)continue;var s=m.sharedMesh.bounds;for(int c=0;c<8;c++){var p=q*(m.transform.TransformPoint(s.center+Vector3.Scale(s.extents,new Vector3((c&1)*2-1,(c&2)-1,(c&4)/2-1)))-t.position);if(any)b.Encapsulate(p);else{b=new Bounds(p,Vector3.zero);any=true;}}}
  return b;}
 public static void Place(){
  var scene=EditorSceneManager.OpenScene(Scene);var host=Object.FindAnyObjectByType<HamletServer>();var land=host.land;
  if(GameObject.Find("Market 56") is {} old)Object.DestroyImmediate(old);
  var root=new GameObject("Market 56");var book=root.AddComponent<Addresses>();var built=new GameObject("Added buildings").transform;built.SetParent(root.transform);book.added=built;
  var things=GameObject.Find("things").transform;var ferry=host.GetComponent<Ferry48>();Physics.SyncTransforms();
  var list=new List<Address>();var path=new NavMeshPath();
  Side Near(Vector2 p)=>land.lots.OrderBy(l=>(l.at-p).sqrMagnitude).First().side;
  string Town(Vector2 p){var l=land.lots.OrderBy(x=>(x.at-p).sqrMagnitude).First();return l.name.Split(", ")[0];}
  // ---- 290 yards. The eight small ones nearest to the seat of the country are houses of townspeople, the two large ones nearest to it are mansions.
  foreach(var side in sides){
   var mine=Enumerable.Range(0,land.lots.Length).Where(i=>land.lots[i].side==side).ToArray();
   var name=side switch{Side.Crown=>"Crown_Seat",Side.Tsar=>"Tsar_Seat",Side.Khan=>"Khan_Seat",Side.Free=>"Sich_Seat",_=>"Host_Seat"};
   var seat=Flat(things.Cast<Transform>().First(t=>t.name==name).position);
   var small=mine.Where(i=>land.lots[i].half.x<10).OrderBy(i=>Far(land.lots[i].at,seat)).ToArray();var big=mine.Except(small).OrderBy(i=>Far(land.lots[i].at,seat)).ToArray();
   foreach(int i in mine){var l=land.lots[i];
    list.Add(new Address{id="Д-"+(i+1).ToString("000"),name=l.name,deed=Deed56.Yard,lot=i,side=side,at=l.at,half=l.half,gate=l.gate,turn=l.turn,
     grade=Array.IndexOf(small,i) is >=0 and <8?Grade.TownHouse:Array.IndexOf(small,i)>=0?Grade.Cottage:Array.IndexOf(big,i)<2?Grade.Mansion:Grade.Farmstead});}
  }
  list=list.OrderBy(a=>a.lot).ToList();
  // ---- free ground
  var blocked=new List<(Vector2 at,float r)>();
  foreach(Transform t in things)if(t.gameObject.activeSelf){var b=Size(t);blocked.Add((Flat(t.position),Mathf.Min(9,Mathf.Max(b.extents.x,b.extents.z))));}
  foreach(var s in Object.FindObjectsByType<Standing>(FindObjectsInactive.Include,FindObjectsSortMode.None))blocked.Add((Flat(s.transform.position),1.5f));
  foreach(var s in host.sites)if(s)blocked.Add((Flat(s.transform.position),2.5f));
  foreach(var n in host.folk)if(n)blocked.Add((Flat(n.transform.position),1.5f));
  foreach(var s in ferry.sites)blocked.Add((s.at,13));
  foreach(var b in ferry.banks)blocked.Add((Flat(b),9));
  var taken=new List<(Vector2 at,Vector2 half,float turn)>();
  bool InBox(Vector2 p,Vector2 at,Vector2 half,float turn,float more){var q=Quaternion.Euler(0,-turn,0)*new Vector3(p.x-at.x,0,p.y-at.y);return Mathf.Abs(q.x)<half.x+more&&Mathf.Abs(q.z)<half.y+more;}
  float Road(Vector2 o){float best=1e9f;foreach(var w in ferry.routes)for(int i=1;i<w.points.Length;i++){Vector2 u=w.points[i-1],v=w.points[i];float t=Mathf.Clamp01(Vector2.Dot(o-u,v-u)/Mathf.Max(.01f,(v-u).sqrMagnitude));best=Mathf.Min(best,Far(o,u+(v-u)*t));}return best;}
  // Every metre of the ground can be walked on and lies nearly flat, nothing stands there and no road crosses it.
  bool Free(Vector2 at,Vector2 half,float turn,float ring,float slope,float road){
   if(Mathf.Abs(at.x)>970||Mathf.Abs(at.y)>970)return false;float reach=half.magnitude;
   if(land.lots.Any(l=>Far(l.at,at)<reach+l.half.magnitude+1))return false;
   if(blocked.Any(b=>InBox(b.at,at,half,turn,b.r+.6f)))return false;
   if(taken.Any(b=>Far(b.at,at)<reach+b.half.magnitude+1.5f))return false;
   if(Road(at)<road+Mathf.Min(half.x,half.y))return false;
   float lo=1e9f,hi=-1e9f;var q=Quaternion.Euler(0,turn,0);
   for(float x=-half.x-ring;x<=half.x+ring+.1f;x+=1.25f)for(float z=-half.y-ring;z<=half.y+ring+.1f;z+=1.25f){
    var p=land.Rest(new Vector3(at.x,0,at.y)+q*new Vector3(x,0,z));lo=Mathf.Min(lo,p.y);hi=Mathf.Max(hi,p.y);if(hi-lo>slope||p.y<.15f)return false;
    if(!NavMesh.SamplePosition(p,out var h,.45f,1)||Far(Flat(h.position),Flat(p))>.35f)return false;}
   return !Physics.CheckBox(new Vector3(at.x,(lo+hi)/2+1.6f,at.y),new Vector3(half.x+.3f,1.2f,half.y+.3f),q,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);}
  bool Way(Vector2 a,Vector2 b)=>NavMesh.SamplePosition(land.Rest(new Vector3(a.x,0,a.y)),out var x,2,1)&&NavMesh.SamplePosition(land.Rest(new Vector3(b.x,0,b.y)),out var y,2,1)&&NavMesh.CalculatePath(x.position,y.position,1,path)&&path.status==NavMeshPathStatus.PathComplete;
  var towns=land.lots.GroupBy(l=>l.name.Split(", ")[0]).Select(g=>(name:g.Key,side:g.First().side,n:g.Count(),mid:new Vector2(g.Average(l=>l.at.x),g.Average(l=>l.at.y)),gate:g.First().gate,lots:g.ToArray())).ToArray();
  int fails=0;
  // The place of a building: as near to the middle of the settlement as possible, with the door to the middle.
  (Vector2 at,float turn)? Seek(string town,Vector2 half,float ring,float slope,float road,float from,float to,float fixedTurn=-1){
   var t=towns.First(x=>x.name==town);
   for(float r=from;r<to;r+=2.5f)for(int k=0;k<Mathf.Max(12,(int)(r*.9f));k++){
    float a=k*360f/Mathf.Max(12,(int)(r*.9f))+r*17;var p=t.mid+Flat(Quaternion.Euler(0,a,0)*Vector3.forward*r);if(Near(p)!=t.side)continue;
    var d=t.mid-p;float face=Mathf.Round(Mathf.Atan2(d.x,d.y)*Mathf.Rad2Deg/15)*15;
    foreach(float turn in fixedTurn>=0?new[]{fixedTurn,fixedTurn+45}:new[]{face,face+90,face-90})if(Free(p,half,turn,ring,slope,road)&&Way(p,t.gate))return (p,Mathf.Repeat(turn,360));}
   return null;}
  GameObject Like(string name)=>things.Cast<Transform>().First(t=>t.name==name&&t.gameObject.activeSelf).gameObject;
  Transform Copy(GameObject like,Vector2 at,float turn){
   GameObject g;var src=PrefabUtility.GetCorrespondingObjectFromSource(like);if(src&&PrefabUtility.IsAnyPrefabInstanceRoot(like)){g=(GameObject)PrefabUtility.InstantiatePrefab(src,built);g.transform.localScale=like.transform.localScale;}else g=Object.Instantiate(like,built);
   g.name=like.name;g.transform.SetPositionAndRotation(land.Rest(new Vector3(at.x,0,at.y))+Vector3.up*.02f,Quaternion.Euler(0,turn,0));return g.transform;}
  Vector2 Front(Vector2 at,float turn,float x,float z)=>at+Flat(Quaternion.Euler(0,turn,0)*new Vector3(x,0,z));
  // ---- houses with many rooms
  void Houses(string model,Deed56 deed,Grade grade,int each,string letter,string word,float doorX){
   var like=Like(model);var b=Size(like.transform);var half=new Vector2(b.extents.x+Mathf.Abs(b.center.x),b.extents.z+Mathf.Abs(b.center.z));int number=0;
   var all=new List<Address>();
   foreach(var side in sides){
    var have=things.Cast<Transform>().Where(t=>t.name==model&&t.gameObject.activeSelf&&Near(Flat(t.position))==side).OrderBy(t=>t.position.x).ToArray();int n=0;
    void Add(Vector2 at,float turn,bool added)=>all.Add(new Address{name=word+" • "+Town(at),deed=deed,grade=grade,side=side,at=at,half=half,turn=turn,gate=Front(at,turn,doorX,half.y+.9f),model=model,added=added});
    foreach(var t in have){if(n<each)Add(Flat(t.position),t.eulerAngles.y,false);else Debug.Log($"ESTATE56 spare {model} at {t.position}");n++;}
    var order=towns.Where(t=>t.side==side).OrderBy(t=>all.Count(a=>a.side==side&&Town(a.at)==t.name)).ThenByDescending(t=>t.n).ToList();
    for(int k=0;n<each&&k<40;k++){var t=order[k%order.Count];if(Seek(t.name,half,1.4f,1.3f,2.5f,6,170) is not {} p){fails++;continue;}
     Copy(like,p.at,p.turn);taken.Add((p.at,half,p.turn));Add(p.at,p.turn,true);n++;}
    if(n<each)Debug.LogError($"ESTATE56 {model} {side} only {n} of {each}");}
   foreach(var a in all){a.id=letter+"-"+(++number).ToString("00");list.Add(a);}
   Debug.Log($"ESTATE56 {model} {all.Count} new {all.Count(a=>a.added)} half {half}");}
  Houses("Inn",Deed56.Inn,Grade.Room,2,"З","Заїзд",2);
  Houses("Flats",Deed56.Flats,Grade.Flat,5,"К","Дім на вісім квартир",0);
  // ---- trade: ten kinds in every country and one station
  string Kind(string id)=>id switch{"Shynok"=>"Шинок","Bakery"=>"Проскурня","Smoke"=>"Коптильня","Banya"=>"Лазня","Barber"=>"Цирульня","Kavyarnia"=>"Кав’ярня","Hunters"=>"Мисливський двір","Archery"=>"Стрільбище","Fence"=>"Фехтувальна зала","Store"=>"Крамниця",_=>"Станція"};
  var places=host.farm.firms.places;int shop=0,post=0;
  foreach(var side in sides){
   string tail=side switch{Side.Crown=>"Crown",Side.Tsar=>"Tsar",Side.Khan=>"Khan",Side.Free=>"Sich",_=>"Host"};
   var shops=things.Cast<Transform>().Concat(Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude,FindObjectsSortMode.None)).ToArray();
   Vector2 Where(Firm f)=>ferry.sites.FirstOrDefault(s=>s.id==f.id)?.at ?? f.at;float Turn(Firm f)=>ferry.sites.FirstOrDefault(s=>s.id==f.id)?.turn ?? f.turn;
   var mine=towns.Where(t=>t.side==side).OrderByDescending(t=>t.n).ToArray();int k=0;
   foreach(var kind in new[]{"Store","Shynok","Bakery","Smoke","Banya","Barber","Kavyarnia","Hunters","Archery","Fence"}){
    var f=places.FirstOrDefault(p=>p.id==kind&&p.side==side);string id="Т-"+(++shop).ToString("00");
    if(f!=null){var at=Where(f);list.Add(new Address{id=id,name=f.name,deed=Deed56.Shop,grade=Grade.Trade,side=side,at=at,half=new(5,4),turn=Turn(f),gate=Front(at,Turn(f),0,-5),firm=f.id});continue;}
    string model=kind is "Shynok" or "Kavyarnia" or "Banya"?"Tavern":kind is "Smoke"?"Smithy":"Shop";var like=Like(model);var b=Size(like.transform);var half=new Vector2(b.extents.x+Mathf.Abs(b.center.x),b.extents.z+Mathf.Abs(b.center.z));
    (Vector2 at,float turn)? spot=null;string town="";for(int i=0;i<mine.Length*2&&spot==null;i++){town=mine[k++%mine.Length].name;spot=Seek(town,half,1.3f,1.3f,2.5f,6,170);}
    if(spot is not {} p){Debug.LogError($"ESTATE56 no room for {kind} {side}");continue;}
    Copy(like,p.at,p.turn);taken.Add((p.at,half,p.turn));
    list.Add(new Address{id=id,name=Kind(kind)+" • "+town,deed=Deed56.Shop,grade=Grade.Trade,side=side,at=p.at,half=half,turn=p.turn,gate=Front(p.at,p.turn,0,half.y+.9f),model=model,firm=kind+"_"+tail,added=true});}
   var yam=places.First(p=>p.station&&p.side==side);var y=Where(yam);list.Add(new Address{id="С-"+(++post),name=yam.name,deed=Deed56.Station,grade=Grade.Post,side=side,at=y,half=new(5,4),turn=Turn(yam),gate=Front(y,Turn(yam),0,-5),firm=yam.id});
  }
  // ---- land to work on. No forest, no road, no yard: open ground around the villages
  int acre=0,common=0;
  foreach(var side in sides){
   var mine=towns.Where(t=>t.side==side).OrderByDescending(t=>t.n).ToArray();int k=0;
   for(int i=0;i<2;i++){(Vector2 at,float turn)? p=null;string town="";for(int j=0;j<mine.Length*2&&p==null;j++){town=mine[k++%mine.Length].name;p=Seek(town,new(13,9),.3f,2.6f,2,15,260,0);}
    if(p is not {} s){Debug.LogError("ESTATE56 no common "+side);continue;}taken.Add((s.at,new(13,9),s.turn));
    list.Add(new Address{id="Л-"+(++common).ToString("00"),name="Громадський лан • "+town,deed=Deed56.Common,grade=Grade.Common,side=side,at=s.at,half=new(13,9),turn=s.turn,gate=Front(s.at,s.turn,0,-9.5f),added=true});}
   for(int i=0,miss=0;i<20&&miss<mine.Length*2;){string town=mine[k++%mine.Length].name;
    if(Seek(town,new(6,6),.3f,1.9f,1.5f,12,300,0) is not {} s){miss++;continue;}miss=0;i++;taken.Add((s.at,new(6,6),s.turn));
    list.Add(new Address{id="П-"+(++acre).ToString("000"),name="Поле "+acre+" • "+town,deed=Deed56.Field,grade=Grade.Acre,side=side,lot=Lands.Acre+acre-1,at=s.at,half=new(6,6),turn=s.turn,gate=Front(s.at,s.turn,0,-6.5f),added=true});}
  }
  book.list=list.ToArray();EditorUtility.SetDirty(book);
  Debug.Log($"ESTATE56 addresses {list.Count(a=>a.deed<Deed56.Field)} fields {list.Count(a=>a.deed>=Deed56.Field)} failed searches {fails}");
  Report(host,book);
  EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("save");Debug.Log("ESTATE56 saved");
 }
 public static void Check(){EditorSceneManager.OpenScene(Scene);Report(Object.FindAnyObjectByType<HamletServer>(),Object.FindAnyObjectByType<Addresses>());}
 static void Report(HamletServer host,Addresses book){
  var land=host.land;var path=new NavMeshPath();var csv=new StringBuilder("План;ID карти;x;z;ZoneId;Тип;Клас;Двері x;Двері z;Право;Походження;Двері досяжні;Місця родичів;Накладання;Статус\n");
  string[] plan={"Хата","Садиба","Міський дім","Маєток","Будинок на 8 квартир","Заїзд","Комерційна адреса","Станція перевезень","Додаткове поле","Громадський лан"};
  string[] right={"власність","власність","власність","власність","оренда ×8","кімнати без строку","право вести справу","право вести справу","користування","громадське"};
  var count=new Dictionary<string,int>();int bad=0;var roads=host.GetComponent<Ferry48>().routes.SelectMany(r=>r.points).ToArray();var plain=System.Threading.Thread.CurrentThread.CurrentCulture;System.Threading.Thread.CurrentThread.CurrentCulture=System.Globalization.CultureInfo.InvariantCulture;
  foreach(var a in book.list){
   bool On(Vector2 v,float r,out Vector3 p){bool ok=NavMesh.SamplePosition(land.Rest(new Vector3(v.x,0,v.y)),out var h,r,1);p=h.position;return ok;}
   bool door=On(a.gate,a.added?1.5f:3,out var d);bool way=door&&roads.OrderBy(r=>Far(r,a.gate)).Take(8).Concat(land.lots.Where((l,i)=>i!=a.lot).Select(l=>l.gate).OrderBy(r=>Far(r,a.gate)).Take(6)).Any(r=>On(r,2,out var t)&&NavMesh.CalculatePath(d,t,1,path)&&path.status==NavMeshPathStatus.PathComplete);
   // Two relatives come through the gate of a yard.
   string kin="-";if(a.deed==Deed56.Yard){var l=land.lots[a.lot];var into=new Vector3(l.inward.x,0,l.inward.y);int n=0;for(int i=0;i<2;i++){var p=new Vector3(l.gate.x,0,l.gate.y)+into*(1-i*1.4f)+Vector3.Cross(Vector3.up,into)*(i*1.2f-.6f);if(NavMesh.SamplePosition(land.Rest(p),out _,3,1))n++;}kin=n+"/2";}
   var over=book.list.Where(b=>b!=a&&(a.added||b.added||a.deed==Deed56.Yard&&b.deed==Deed56.Yard)&&Overlap(a,b)).Select(b=>b.id).ToArray();
   bool fine=door&&way&&over.Length==0&&kin is ("-" or "2/2");if(!fine)bad++;
   string key=(int)a.side+":"+(int)a.grade;count[key]=count.GetValueOrDefault(key)+1;
   int g=a.grade switch{Grade.Cottage=>0,Grade.Farmstead=>1,Grade.TownHouse=>2,Grade.Mansion=>3,Grade.Flat=>4,Grade.Room=>5,Grade.Trade=>6,Grade.Post=>7,Grade.Acre=>8,_=>9};
   csv.Append($"{plan[g]};{a.id};{a.at.x:0.0};{a.at.y:0.0};{(int)a.side}-{a.side};{a.deed};{a.grade};{a.gate.x:0.0};{a.gate.y:0.0};{right[g]};{(a.added?"додано в тестовій копії":"затверджена карта")};{(door?way?"так":"немає шляху":"немає порога")};{kin};{(over.Length==0?"-":string.Join(" ",over))};{(fine?"гаразд":"перевірити")}\n");}
  int twice=book.list.GroupBy(a=>a.id).Count(g=>g.Count()>1)+book.list.Where(a=>a.lot>=0).GroupBy(a=>a.lot).Count(g=>g.Count()>1);
  File.WriteAllText("D:/CONCLUSION/Docs/Research/Estate56.csv",csv.ToString(),new UTF8Encoding(true));
  foreach(var side in sides)Debug.Log($"ESTATE56 {side}: "+string.Join(" ",Enumerable.Range(0,10).Select(g=>((Grade)g)+"="+count.GetValueOrDefault((int)side+":"+g))));
  Debug.Log($"ESTATE56 report rows {book.list.Length} twice {twice} bad {bad}");
 }
 static bool Overlap(Address a,Address b){
  if(Far(a.at,b.at)>a.half.magnitude+b.half.magnitude)return false;
  foreach(var (p,q) in new[]{(a,b),(b,a)})foreach(float turn in new[]{p.turn,p.turn+90}){
   var axis=Flat(Quaternion.Euler(0,turn,0)*Vector3.right);float Span(Address s){var x=Flat(Quaternion.Euler(0,s.turn,0)*Vector3.right);var z=Flat(Quaternion.Euler(0,s.turn,0)*Vector3.forward);return Mathf.Abs(Vector2.Dot(x,axis))*s.half.x+Mathf.Abs(Vector2.Dot(z,axis))*s.half.y;}
   if(Mathf.Abs(Vector2.Dot(a.at-b.at,axis))>=Span(a)+Span(b)-.05f)return false;}
  return true;}
}
