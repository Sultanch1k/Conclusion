using UnityEngine;
using UnityEngine.AI;
using Conclusion.AI;
using System.Collections.Generic;
using System.IO;
namespace Conclusion.World {
 [DefaultExecutionOrder(-1000)]
 public sealed class Ferry48:MonoBehaviour {
  public Vector3[] banks;
  public string[] names;
  public HamletServer host;
  
  [System.Serializable] public class Route { public Vector2[] points; }
  [System.Serializable] public class Site { public string id; public Vector2 at; public float turn; }
  public Route[] routes;
  public Site[] sites;
  public Vector2[] Leg(int stop)=>routes?.Length>0?routes[stop%routes.Length].points:null;
  public bool Carry(Carter c,Vector3 next){
   foreach(var trip in trips)if(trip.cargo)return true;
   int i=Near(c.transform.position);
   if(i<0||Vector3.Distance(banks[i^1],next)>6||!c.Agent||!c.Agent.isOnNavMesh)return false;
   c.Agent.ResetPath();
   var t=trips[i/2];
   if(!t.busy){c.Agent.updatePosition=false;Begin(t,i,true);}
   return true;
  }
  // [ТЕСТ] Travel time in real seconds.
  public float duration=7;
  class Trip {
   public Transform boat;
   public int start;
   public float began;
   public Fighter rider;
   public bool busy,cargo;
   public readonly List<Relative> escorts=new();
  }
  Trip[] trips;
  public int Rescues {get;internal set;}
  Vector3[] moorings;
  public Vector3 Mooring(int i)=>moorings[i];
  void Awake(){
   moorings=new Vector3[banks.Length];
   for(int i=0;i<banks.Length;i++){
    var start=banks[i];var into=banks[i^1]-start;into.y=0;
    float shore=0;
    while(shore<into.magnitude*.25f && host.land.Height(start+into.normalized*shore)>-.12f)shore+=.25f;
    var dock=start+into.normalized*Mathf.Min(shore+5.25f,into.magnitude*.42f);
    dock.y=-.12f;moorings[i]=dock;
   }
   if(routes?.Length>0){
    var cfg=host.farm=Instantiate(host.farm);
    cfg.lairs.stops=System.Array.ConvertAll(routes,r=>r.points[0]);
    foreach(var site in sites)foreach(var firm in cfg.firms.places)
     if(firm.id==site.id){firm.at=site.at;firm.turn=site.turn;}
    foreach(var site in sites)foreach(var lair in cfg.lairs.places)
     if(lair.id==site.id){lair.at=site.at;lair.turn=site.turn;}
   }
   trips=new Trip[banks.Length/2];
   var items=GameObject.Find("things");
   for(int i=0;i<trips.Length;i++){
    var t=trips[i]=new Trip{start=i*2};
    if(items)foreach(Transform child in items.transform){
     if(child.name!="Ferry")continue;
     var a=Vector3.Distance(child.position,banks[2*i]);
     var b=Vector3.Distance(child.position,banks[2*i+1]);
     if(Mathf.Min(a,b)>22)continue;
     if(SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null){
      var wood=child.GetComponentInChildren<MeshRenderer>();
      if(wood)for(int side=2*i;side<2*i+2;side++){
       var from=banks[side];var direction=(moorings[side]-from);direction.y=0;
       var to=moorings[side]-direction.normalized*4.3f;to.y=.43f;
       var ramp=GameObject.CreatePrimitive(PrimitiveType.Cube);
       ramp.name="Boarding ramp";ramp.GetComponent<Collider>().enabled=false;
       ramp.GetComponent<MeshRenderer>().sharedMaterial=wood.sharedMaterial;
       ramp.transform.SetPositionAndRotation((from+to)*.5f,Quaternion.LookRotation(to-from));
       ramp.transform.localScale=new Vector3(2,.12f,Vector3.Distance(from,to));
       ramp.transform.SetParent(items.transform,true);
      }
     }
     t.boat=child;t.start=2*i+(a<b?0:1);
     foreach(var c in child.GetComponentsInChildren<Collider>()) c.enabled=false;
     break;
    }
   }
  }
  void Start(){Debug.Log($"WORLD48I lots={host.land.lots.Length} terminals={banks.Length}");}
  public int Near(Vector3 p){
   for(int i=0;i<banks.Length;i++)if((p-banks[i]).sqrMagnitude<=25)return i;
   return -1;
  }
  public Vector3 SafePosition(Transform actor){
   foreach(var t in trips)if(t.busy && t.rider!=null && !t.rider.Gone){
    if(t.rider.At==actor)return banks[t.start];
    foreach(var r in t.escorts)if(r && r.transform==actor)return banks[t.start];
   }
   return actor.position;
  }
  public bool Busy(int i)=>trips[i/2].busy;
  public bool HasBoat(int i)=>trips[i/2].boat;
  internal string Board(Fighter f,int i){
   if(!host.Active||host.Visiting||f==null||f.Helpless||(uint)i>=(uint)banks.Length||Near(f.Place)!=i)return "Підійдіть до порома";
   var t=trips[i/2];
   foreach(var other in trips)if(other.busy && other.rider==f)return "Ви вже на поромі";
   if(t.busy)return "Пором у дорозі";
   if(!NavMesh.SamplePosition(banks[i^1],out _,3,1))return "Пристань недоступна";
   t.rider=f;
   foreach(var r in host.family){
    if(!r||!r.Agent||!r.Agent.isOnNavMesh||r.Brain==null||r.Brain.Current!=Act.Escort||host.LeaderOf(r)!=f||Vector3.Distance(r.transform.position,banks[i])>9)continue;
    t.escorts.Add(r);r.Agent.updatePosition=false;
   }
   Begin(t,i,false);return "Переправа • "+names[i/2];
  }
  void Begin(Trip t,int i,bool cargo){
   t.cargo=cargo;t.busy=true;t.start=i;t.began=Time.unscaledTime;
   Sync();
  }
  void Sync(){if(Link.Current)Link.Current.SendFerries(this);}
  internal void Write(BinaryWriter w){
   foreach(var t in trips){w.Write((byte)t.start);w.Write(t.busy);w.Write(t.cargo);w.Write(Time.unscaledTime-t.began);}
  }
  internal void Read(BinaryReader r,float elapsed=0){
   foreach(var t in trips){t.start=r.ReadByte();t.busy=r.ReadBoolean();t.cargo=r.ReadBoolean();t.began=Time.unscaledTime-r.ReadSingle()-elapsed;}
  }
  void LateUpdate(){
   if(!host||!host.Active)return;

   foreach(var t in trips){
    int i=t.start;
    float u=t.busy?Mathf.Clamp01((Time.unscaledTime-t.began)/duration):0;
    var a=banks[i];var b=banks[i^1];var forward=(b-a).normalized;
    var point=Vector3.Lerp(moorings[i],moorings[i^1],Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.88f,u)));point.y=-.12f;
    if(t.boat)t.boat.position=point;
    if(!t.busy)continue;

    if(host.Visiting)continue;
    bool valid=t.rider!=null&&!t.rider.Gone&&t.rider.Body;
    bool done=u>=1||!valid&&!t.cargo;
    var at=point+Vector3.up*.68f;
    if(u<.12f)at=Vector3.Lerp(a,at,u/.12f);
    if(u>.88f)at=Vector3.Lerp(at,b,(u-.88f)/.12f);
    if(done)at=NavMesh.SamplePosition(b,out var hit,3,1)?hit.position:a;
    if(t.cargo&&host.Wagon){
     var c=host.Wagon;
     if(done){c.Agent.updatePosition=true;if(c.Agent.enabled)c.Agent.Warp(at);}
     else c.transform.position=at;
    }
    if(valid)HamletServer.Place(t.rider.Body,at);
    for(int k=0;k<t.escorts.Count;k++){
     var r=t.escorts[k];if(!r||!r.Agent)continue;
     if(done){
      var dest=at+Vector3.Cross(Vector3.up,forward)*(k%2==0?1:-1);
      if(r.Agent.enabled)r.Agent.Warp(NavMesh.SamplePosition(dest,out var foot,2,1)?foot.position:at);
      r.Agent.updatePosition=true;
     }else r.transform.position=at+Vector3.Cross(Vector3.up,forward)*(k%2==0?1:-1);
    }
    if(!done)continue;
    t.escorts.Clear();t.start=i^1;t.busy=t.cargo=false;t.rider=null;Sync();host.SaveSoon();
   }
  }
  void OnGUI(){
   if(!host||!host.Active||!host.player||Application.isBatchMode)return;
   int i=Near(host.player.transform.position);
   if(i<0)return;
   var rect=new Rect(Screen.width/2-160,Screen.height-148,320,44);
   if(Busy(i)){GUI.Box(rect,"Пором у дорозі");return;}
   if(GUI.Button(rect,"Пором • "+names[i/2]+" →")){
    if(host.Visiting){if(Link.Current)Link.Current.AskFerry(i);}
    else host.Report(host.ServeFerry(host.Hero,i));
   }
  }
 }
 public sealed partial class HamletServer {
  internal string ServeFerry(Fighter f,int i)=>TryGetComponent<Ferry48>(out var ferry)?ferry.Board(f,i):"Немає порома";
  internal Vector3 SavePosition48(Transform actor)=>TryGetComponent<Ferry48>(out var ferry)?ferry.SafePosition(actor):actor.position;
 }
}


