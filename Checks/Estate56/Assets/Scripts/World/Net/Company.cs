using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    // A guest as the host sees him. The guest sends wishes, the host walks.
    public sealed class Visitor : MonoBehaviour
    {
        internal readonly Walker Legs=new();
        internal CharacterController Body;
        internal HamletServer Host;
        internal string Id, Name, Key;
        // The print of his key.
        internal string Pass;
        internal float Since, MutedUntil;
        internal int Slot, Look;
        internal Stock Bag;
        internal readonly Worker Skills=new();
        // The practice in trade, and what the course of trade adds to it.
        internal readonly int[] Trade={0,0};
        internal StudyData Study=new();
        internal readonly Errands Errands=new();
        internal readonly Ties Ties=new();
        internal Item Grip=Item.Count;
        Plight plight;
        public Plight Plight=>plight??=new Plight(transform,null,this);
        Fighter fighter;
        public Fighter Fighter=>fighter??=new Fighter(Host,this);
        public float Health { get=>Fighter.Health; internal set=>Fighter.Health=value; }
        // Whom this guest is lifting.
        internal Plight Nursing;
        internal bool Walks=>way!=Vector3.zero;
        public WorldSite Work { get; internal set; }
        // The work goes on only while the button is held.
        internal bool Hews;
        public Item InHand=>Bag!=null && (uint)Grip<(uint)Item.Count && Bag[Grip]>0?Grip:Item.Count;
        public int Has(Item i)=>Bag[i];
        Vector3 way;
        bool run;
        int jumps=-1;
        float heard, late;
        static int came;
        readonly int odd=came++;
        public uint Heard { get; private set; }

        internal void Wish(in Step s)
        {
            // Late and repeated wishes do nothing.
            if(Heard!=0 && (int)(s.number-Heard)<=0) return;
            Heard=s.number;
            heard=Time.time;
            way=Vector3.ClampMagnitude(new Vector3(s.x,0,s.z),1);
            run=s.run;
            if(jumps>=0 && jumps!=s.jumps && !Fighter.Helpless && Legs.Jump(Host.jumpHeight,Host.gravity)) { Host.Halt(this); Host.StandUp(Fighter); }
            jumps=s.jumps;
            if(HamletServer.Sound(s.aim)) Fighter.AimWay=s.aim.normalized;
        }
        void Update()
        {
            if(Time.time-heard>.5f || Fighter.Helpless) way=Vector3.zero;
            if(Walks) Host.StandUp(Fighter);
            // In a crowd everybody takes one longer step in two frames, others see twenty places a second anyway.
            late+=Time.deltaTime;
            if(Link.Current && Link.Current.Crowded && ((Time.frameCount^odd)&1)!=0 && !Legs.Airborne && !Fighter.Drawing && late<.085f) return;
            using(Gauge.At("walk")) Host.Lead(Fighter,Legs,way,run,late);
            late=0;
        }
    }

    public readonly struct Step
    {
        public readonly uint number;
        public readonly float x, z;
        public readonly bool run;
        public readonly byte jumps;
        // Zero while the weapon is down.
        public readonly Vector3 aim;
        public Step(uint number,float x,float z,bool run,byte jumps,Vector3 aim) { this.number=number; this.x=x; this.z=z; this.run=run; this.jumps=jumps; this.aim=aim; }
        public bool Good=>number>0 && !float.IsNaN(x+z) && !float.IsInfinity(x+z);
    }

    // The people other players lead, and the life of a guest in somebody else's world.
    public sealed partial class HamletServer
    {
        [Header("Playing together")] public GameObject companion;
        [Tooltip("The host is 0, guests take the next ones")] public CharacterOutfit[] companionLooks;
        // This world is a picture of another one. Nothing here is decided or saved.
        public bool Visiting { get; private set; }
        public bool Active=>IsServer || Visiting;
        public readonly List<(Transform who,string name,int slot)> Company=new();
        readonly Walker legs=new();

        // One rule of walking for everybody. Whoever aims looks along the weapon and goes slowly.
        internal void Lead(Fighter f,Walker legs,Vector3 way,bool run,float dt)
        {
            var body=f.Body;
            if(Below48(body.transform.position)){
                Place(body,Doorstep(f.Side));Falls48++;return;
            }
            float depth=DepthAt(body.transform.position);
            // Whoever works, sits down, falls or goes under a roof gets down first.
            if(f.InHand==Item.Horse && (f.Helpless || f.Work || f.Seat || House.Around(f.Place))) f.Dismount();
            bool rides=f.Rides;
            float gait=rides?RidePace(f,ref run):Swift(f);
            var from=body.transform.position;
            // A rider turns in the saddle, not the horse.
            if(f.Drawing && !rides) body.transform.forward=Vector3.RotateTowards(body.transform.forward,Flatten(f.AimWay),14*dt,0);
            else if(!rides && f.Striking && f.foe && f.foe.Alive) body.transform.forward=Vector3.RotateTowards(body.transform.forward,Flatten(f.foe.transform.position-f.Place),12*dt,0);
            else if(way.sqrMagnitude>.001f) body.transform.forward=Vector3.RotateTowards(body.transform.forward,way.normalized,(rides?6*RideTurn(f)*Mathf.Lerp(1,.6f,f.pace/19):12)*dt,0);
            if(!rides) f.pace=0;
            legs.Move(body,(rides && !f.Drawing?Canter(f,way,(run?sprint:walk)*gait,dt):way*((run?sprint:walk)*gait))*((rides?1:Burden(f.Bag))*Wade(depth,rides)*(f.Drawing?rides?.8f:.4f:f.Striking && !rides?.75f:1)),gravity,dt,depth>(rides?Draft:Chin)?Level59-(rides?Draft:Chin):float.NegativeInfinity);
            if(rides && (way.sqrMagnitude>.001f || f.pace>1)) Rode(f,Flatten48(body.transform.position-from),run);
        }

        static float Flatten48(Vector3 v) { v.y=0; return v.magnitude; }

        // Four people and four suits make sixteen different players. The first four wear their own.
        internal CharacterOutfit LookOf(int look,CharacterVisual visual)
        {
            int n=companionLooks.Length, change=look/n%n;
            var person=companionLooks[look%n];
            return change==0?person:visual.Dress(person,companionLooks[(look+change)%n]);
        }
        internal int Looks=>companionLooks.Length*companionLooks.Length;

        internal GameObject Welcome(int slot,int look,Vector3 at,bool live)
        {
            var g=Instantiate(companion,at,Quaternion.identity,transform);
            g.name="Player "+slot;
            var visual=g.GetComponent<VillagerPose>().visual;
            visual.remote48=!live;
            visual.Apply(LookOf(look,visual));
            var body=g.GetComponent<CharacterController>();
            if(live)
            {
                var v=g.AddComponent<Visitor>();
                v.Host=this;
                v.Body=body;
                v.Look=look;
            }
            else { body.enabled=false; g.AddComponent<Puppet>(); }
            return g;
        }

        // Free ground beside the hero. On a server newcomers meet by the pantry. A person fits between any two of them.
        // Whoever belongs to the other side of the river arrives in its town.
        internal bool FairTrial48;
        internal int Falls48;
        internal bool Below48(Vector3 p)=>land && land.ground && p.y<land.Height(p)-2f;
        int spawnTurn48;
        internal Vector3 Doorstep(Side side=Side.Host)
        {
            bool beside=Hosted && side==MySide;
            var c=FairTrial48?trader.access.position:beside?player.transform.position:side==Side.Crown && square?square.position:Pantry.access.position;
            if(!FairTrial48 && !beside && side>Side.Crown && land && System.Array.FindIndex(land.lots,l=>l.side==side) is int index && index>=0){var g=land.lots[index].gate;c=new Vector3(g.x,0,g.y);}
            if(land && land.ground){
                c=land.Rest(c);
                var fallback=c+Vector3.up*.2f;
                bool found=false;
                int first=spawnTurn48++;
                for(int attempt=0;attempt<520;attempt++){
                    int i=(first+attempt)%520;
                    float dist=1.6f+Mathf.Sqrt(i)*.83f;
                    if(!FairTrial48 && attempt<32) dist=1.6f+attempt*.14f;
                    var point=land.Rest(c+Quaternion.Euler(0,i*137.508f,0)*Vector3.right*dist);
                    if(!NavMesh.SamplePosition(point,out var ground,.9f,1) || Below48(ground.position))continue;
                    var spot=ground.position;
                    if(Physics.CheckCapsule(spot+Vector3.up*.55f,spot+Vector3.up*1.6f,.35f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
                    if(!found){fallback=spot+Vector3.up*.12f;found=true;}
                    bool taken=false;
                    foreach(var other in Company)if(other.who && (other.who.position-spot).sqrMagnitude<2.2f){taken=true;break;}
                    if(!taken)return spot+Vector3.up*.12f;
                }
                return fallback;
            }
            for(float far=beside?1.6f:.1f;far<6;far+=1.1f) for(int a=0;a<360;a+=45)
            {
                var p=c+Quaternion.Euler(0,player.transform.eulerAngles.y+a,0)*Vector3.right*far;
                if(NavMesh.SamplePosition(p,out var hit,.4f,NavMesh.AllAreas) && !Company.Exists(m=>m.who && (m.who.position-hit.position).sqrMagnitude<2.2f) && !Physics.CheckCapsule(hit.position+Vector3.up*.5f,hit.position+Vector3.up*1.6f,.35f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) return hit.position;
            }
            return c;
        }

        // ------------------------------------------------------------ being a guest
        void Visit(SaveData d,int look,Vector3 at)
        {
            Visiting=true;
            localHost=false;
            Needs=new NPCNeedsService(needsConfig);
            Pantry=Array.Find(sites,s=>s.kind==SiteKind.Pantry);
            InitFarm();
            InitHunt();
            InitQuests();
            InitFolk();
            Restore(d);
            SeeMarket();
            Place(at);
            var visual=player.GetComponent<VillagerPose>().visual;
            visual.remote48=false;
            visual.Apply(LookOf(look,visual));
            grip=Item.Count;
            Health=hunt.health;
            Hero.wears=false;
            // Only what the host tells is ours here.
            Fill(Bag,Array.Empty<Amount>());
            for(int i=0;i<family.Length;i++)
            {
                var r=family[i];
                r.Spawn(this,1648+i);
                r.Agent.enabled=false;
                r.gameObject.AddComponent<Puppet>();
            }
            foreach(var p in wild) { p.Agent.enabled=false; p.gameObject.AddComponent<Puppet>(); }
        }

        internal void Place(Vector3 at)=>Place(player,at);
        internal static void Place(CharacterController body,Vector3 at)
        {
            // Nobody is put into a room that has no floor yet.
            if(Lands.Beyond(at) && Lands.RoomAt(at) is >=0 and var lot && ruling) ruling.Chamber(lot);
            body.enabled=false;
            body.transform.position=at+Vector3.up*.03f;
            body.enabled=true;
            Physics.SyncTransforms();
        }

        internal float Burden(Stock bag)=>bag.Used>=bag.Capacity?farm.overload:1;
        double greened;
        void Stroll(float dt)
        {
            if(Helpless) input=Vector3.zero;
            Handle(Hero,dt);
            DigTick(Hero,dt);
            SeeRoom();
            RhythmTick();
            LineShow(dt);
            HandShow();
            if(Hero.Seat && input!=Vector3.zero) { Hero.Seat=null; roseAt=Time.time; }
            Hero.Fresh=Mathf.Max(0,Hero.Fresh-dt);
            Hero.Full=Mathf.Max(0,Hero.Full-dt);
            Digest(Hero,dt);
            Hero.Keen=Mathf.Max(0,Hero.Keen-dt);
            if(Hero.Fainting) Hero.faintFor+=dt;
            Lead(Hero,legs,input,running,dt);
            if(Link.Current) Link.Current.Say(input,running,legs.Jumps,Drawing?AimWay:Vector3.zero);
            input=Vector3.zero;
            if(Math.Abs(Seconds-greened)<30) return;
            greened=Seconds;
            foreach(var f in Fields) f.Refresh(Seconds,farm);
            foreach(var f in Croplands()) f.Refresh(Seconds,farm);
            Tidy();
        }

        internal void SetClock(double seconds) => Seconds=seconds;

        // Fields, trees and buildings change rarely and come on their own.
        internal Land Survey()
        {
            var d=new SaveData();
            CaptureBuildings(d,b=>!b || !Lands.IsRoom(b.Lot));
            return new Land{buildings=d.buildings,crafts=d.crafts,estates=CaptureEstates(false),kin=Cards(),plots=CapturePlots(),
                sites=CaptureSites(false),cut=Woods?Woods.Cuts():Array.Empty<int>(),packs=CapturePacks(false)};
        }
        internal void Redraw(Land l)
        {
            outer56=l;
            SeeEstates(l.estates.Concat(inner56.estates).ToArray());
            SeeWoods(l);
            foreach(var b in buildings.ToArray()) if(!Lands.IsRoom(b.Lot) && !Array.Exists(l.buildings,x=>x.id==b.name && x.estate==b.Lot+1)) Remove(b);
            SeeBuildings(l.buildings);
            OutfitAll();
            SeeKin(l.kin);
            RestorePlots(l.plots);
            SeeCrafts(l.crafts.Concat(inner56.crafts).ToArray());
            RestorePacks(l.packs);
            SeeVenues(heardVenues);
            greened=double.NegativeInfinity;
        }
        void SeeBuildings(BuildData[] list)
        {
            foreach(var x in list)
            {
                var b=buildings.Find(y=>y.name==x.id);
                var rule=Array.Find(farm.build.list,r=>r.id==x.kind);
                if(!b && rule!=null && rule.look) b=Put(rule,x.id,x.at,x.turn,x.started,x.done,x.estate-1,x.level,x.planned);
                else if(b && ((b.transform.position-x.at).sqrMagnitude>1e-4f || Mathf.Abs(Mathf.DeltaAngle(b.transform.eulerAngles.y,x.turn))>.1f)) { b.Shift(x.at,x.turn); BuildRevision++; }
                if(b && b.Planned && !x.planned) { b.Rise(x.started,x.done); BuildRevision++; }
                if(b && SeeOwed(b,x)) BuildRevision++;
                if(b && x.ready && !b.Ready) Open(b);
                if(!b || b.Level==x.level && b.UpTo==x.upTo) continue;
                b.Improve(Mathf.Clamp(x.level,0,b.Rule.steps.Length));
                if(b.Ready) Outfit(b);
                b.Begin(x.upFrom,x.upTo);
                BuildRevision++;
            }
        }
        internal void Loose(int number,Vector3 from,Vector3 to,int prey,bool whole,float air)
            => Instantiate(arrowModel,transform).Launch(from,to,hunt.arrowSpeed*Stride,(uint)prey<(uint)wild.Length?wild[prey]:null,null,whole,number,Mathf.Clamp(air,0,20));
        internal void Vanish(int number)
        {
            foreach(var a in GetComponentsInChildren<ArrowFlight>()) if(a.Number==number && !a.Stuck) Destroy(a.gameObject);
        }

        // Own world first goes to the disk, then the scene opens again as a guest.
        internal void Depart()
        {
            WriteNow();
            leaving=true;
            UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.name);
        }
    }

    [Serializable] public sealed class Land { public PlotData[] plots={}; public SiteData[] sites={}; public int[] cut={}; public BuildData[] buildings={}; public PackData[] packs={}; public EstateData[] estates={}; public CraftData[] crafts={}; public KinCard[] kin={}; }
}



