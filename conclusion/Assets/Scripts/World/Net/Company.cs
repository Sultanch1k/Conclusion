using System;
using System.Collections.Generic;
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
        internal int Slot;
        internal Stock Bag;
        internal readonly Worker Skills=new();
        internal readonly int[] Trade={0};
        internal Item Grip=Item.Count;
        Plight plight;
        public Plight Plight=>plight??=new Plight(transform,null,this);
        public float Health { get; internal set; }=100;
        public int Hurts { get; internal set; }
        internal float lastHarm=-100;
        // Whom this guest is lifting.
        internal Plight Nursing;
        internal bool Walks=>way!=Vector3.zero;
        public WorldSite Work { get; internal set; }
        public Item InHand=>Bag!=null && (uint)Grip<(uint)Item.Count && Bag[Grip]>0?Grip:Item.Count;
        public int Has(Item i)=>Bag[i];
        Vector3 way;
        bool run;
        int jumps=-1;
        float heard;
        public uint Heard { get; private set; }

        internal void Wish(in Step s)
        {
            // Late and repeated wishes do nothing.
            if(Heard!=0 && (int)(s.number-Heard)<=0) return;
            Heard=s.number;
            heard=Time.time;
            way=Vector3.ClampMagnitude(new Vector3(s.x,0,s.z),1);
            run=s.run;
            if(jumps>=0 && jumps!=s.jumps && !Plight.Down && Legs.Jump(Host.jumpHeight,Host.gravity)) Host.Halt(this);
            jumps=s.jumps;
        }
        void Update()
        {
            if(Time.time-heard>.5f || Plight.Down) way=Vector3.zero;
            HamletServer.Lead(Body,Legs,way,(run?Host.sprint:Host.walk)*Host.Burden(Bag),Host.gravity,Time.deltaTime);
        }
    }

    public readonly struct Step
    {
        public readonly uint number;
        public readonly float x, z;
        public readonly bool run;
        public readonly byte jumps;
        public Step(uint number,float x,float z,bool run,byte jumps) { this.number=number; this.x=x; this.z=z; this.run=run; this.jumps=jumps; }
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

        internal static void Lead(CharacterController body,Walker legs,Vector3 way,float pace,float gravity,float dt)
        {
            if(way.sqrMagnitude>.001f) body.transform.forward=Vector3.RotateTowards(body.transform.forward,way.normalized,12*dt,0);
            legs.Move(body,way*pace,gravity,dt);
        }

        internal GameObject Welcome(int slot,Vector3 at,bool live)
        {
            var g=Instantiate(companion,at,Quaternion.identity,transform);
            g.name="Player "+slot;
            g.GetComponent<VillagerPose>().visual.Apply(companionLooks[slot%companionLooks.Length]);
            var body=g.GetComponent<CharacterController>();
            if(live)
            {
                var v=g.AddComponent<Visitor>();
                v.Host=this;
                v.Body=body;
            }
            else { body.enabled=false; g.AddComponent<Puppet>(); }
            return g;
        }

        // Free ground beside the hero.
        internal Vector3 Doorstep()
        {
            var c=player.transform.position;
            for(float far=1.6f;far<6;far+=1.1f) for(int a=0;a<360;a+=45)
            {
                var p=c+Quaternion.Euler(0,player.transform.eulerAngles.y+a,0)*Vector3.right*far;
                if(NavMesh.SamplePosition(p,out var hit,.4f,NavMesh.AllAreas) && !Company.Exists(m=>m.who && (m.who.position-hit.position).sqrMagnitude<.8f) && !Physics.CheckCapsule(hit.position+Vector3.up*.5f,hit.position+Vector3.up*1.6f,.35f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) return hit.position;
            }
            return c;
        }

        // ------------------------------------------------------------ being a guest
        void Visit(SaveData d,int slot,Vector3 at)
        {
            Visiting=true;
            localHost=false;
            Needs=new NPCNeedsService(needsConfig);
            Pantry=Array.Find(sites,s=>s.kind==SiteKind.Pantry);
            InitFarm();
            InitHunt();
            InitQuests();
            Restore(d);
            Place(at);
            player.GetComponent<VillagerPose>().visual.Apply(companionLooks[slot%companionLooks.Length]);
            grip=Item.Count;
            Health=hunt.health;
            wears=false;
            // Only what the host tells is ours here.
            Fill(Bag,Array.Empty<Amount>());
            for(int i=0;i<family.Length;i++)
            {
                var r=family[i];
                r.Spawn(this,1648+i,Array.Find(d.family,p=>p.id==r.id));
                r.Agent.enabled=false;
                r.gameObject.AddComponent<Puppet>();
            }
            foreach(var p in wild) { p.Agent.enabled=false; p.gameObject.AddComponent<Puppet>(); }
        }

        internal void Place(Vector3 at)
        {
            player.enabled=false;
            player.transform.position=at+Vector3.up*.03f;
            player.enabled=true;
            Physics.SyncTransforms();
        }

        internal float Burden(Stock bag)=>bag.Used>=bag.Capacity?farm.overload:1;
        double greened;
        void Stroll(float dt)
        {
            if(Helpless) input=Vector3.zero;
            Lead(player,legs,input,(running?sprint:walk)*Burden(Bag),gravity,dt);
            if(Link.Current) Link.Current.Say(input,running,legs.Jumps);
            input=Vector3.zero;
            if(Math.Abs(Seconds-greened)<30) return;
            greened=Seconds;
            foreach(var f in Fields) f.Refresh(Seconds,farm);
        }

        internal void SetClock(double seconds) => Seconds=seconds;

        // Fields, trees and buildings change rarely and come on their own.
        internal Land Survey()
        {
            var d=new SaveData();
            CaptureBuildings(d);
            return new Land{buildings=d.buildings,plots=Array.ConvertAll(Fields,f=>f.Plot.Capture(f.name)),
                sites=Array.ConvertAll(Array.FindAll(sites,s=>s.Product!=Item.Count),s=>s.Capture()),packs=CapturePacks(false)};
        }
        internal void Redraw(Land l)
        {
            foreach(var p in l.plots) Array.Find(Fields,f=>f.name==p.id)?.Plot.Restore(p);
            foreach(var s in l.sites) Array.Find(sites,x=>x.name==s.id && x.Product!=Item.Count)?.Restore(s);
            foreach(var b in buildings.ToArray()) if(!Array.Exists(l.buildings,x=>x.id==b.name)) Remove(b);
            foreach(var x in l.buildings)
            {
                var b=buildings.Find(y=>y.name==x.id);
                var rule=Array.Find(farm.build.list,r=>r.id==x.kind);
                if(!b && rule!=null && rule.look) b=Put(rule,x.id,x.at,x.turn,x.started,x.done);
                if(b && x.ready && !b.Ready) Open(b);
            }
            RestorePacks(l.packs);
            greened=double.NegativeInfinity;
        }
        internal void Loose(Vector3 from,Vector3 to) => Instantiate(arrowModel,transform).Launch(from,to,hunt.arrowSpeed*Stride,null,null,false);

        // Own world first goes to the disk, then the scene opens again as a guest.
        internal void Depart()
        {
            WriteNow();
            leaving=true;
            UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.name);
        }
    }

    [Serializable] public sealed class Land { public PlotData[] plots={}; public SiteData[] sites={}; public BuildData[] buildings={}; public PackData[] packs={}; }
}
