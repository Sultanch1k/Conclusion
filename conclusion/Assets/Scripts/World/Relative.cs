using Conclusion.AI;
using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class Relative : MonoBehaviour
    {
        [Tooltip("Never changes, saves and orders use it")] public string id;
        [Tooltip("What people call this person. Empty means the same as the id")] public string called;
        public string Name=>string.IsNullOrEmpty(called)?id:called;
        // The lot where this person lives, -1 is the old yard, and the key of the player he listens to.
        public int Lot { get; internal set; }=-1;
        public string Household { get; internal set; }=HamletServer.Owner;
        internal int Look;
        public SiteKind job;
        public bool feminine;
        public float initialFood, initialEnergy;
        public NavMeshAgent Agent { get; private set; }
        public NPCNeedsState State { get; internal set; }
        public NPCBrain Brain { get; private set; }
        public NPCDecisionContext Context { get; private set; }
        // What the relative is busy with. On a guest's computer the host tells it.
        public Act Does=>Brain!=null?Brain.Current:seen;
        internal Act seen;
        internal bool hunts;
        public bool Hunting=>Quarry || hunts;
        internal string Told;
        public int Collected { get; internal set; }
        public string Problem { get; internal set; }
        public Transform Bed { get; internal set; }
        // The bench of a free hour.
        public WorldSite Seat { get; internal set; }
        internal readonly Worker Skills=new Worker();
        public Morale Spirit { get; }=new Morale();
        public int Wounds { get; internal set; }
        public Character Nature { get; }=new Character();
        public WorldSite ActiveSite { get; internal set; }
        // The shop, the tavern or the school he keeps at this moment.
        public WorldSite Keeps { get; internal set; }
        internal float walkSpeed, acceleration;
        internal double LastTalk = -10000;
        // Set while the owner holds a conversation. The body waits, the simulation goes on.
        public bool Listening { get; internal set; }
        public float SpeakUntil { get; internal set; }
        // What the relative looks at in free time.
        internal Transform Gaze;
        internal float GazeUntil;
        public bool AtLeisure => Brain!=null && !Quarry && !Plight.Down && State.ActivityMode==NPCActivityMode.Resting && Brain.Current is Act.None or Act.Wander or Act.Idle or Act.Inspect or Act.Socialize;
        public Prey Quarry { get; internal set; }
        Plight plight;
        public Plight Plight=>plight??=new Plight(transform,this);
        // On the way to somebody wounded, and beside him.
        public bool Rescuing { get; internal set; }
        public Transform Tending { get; internal set; }
        public bool Aiming { get; internal set; }
        public int Shots { get; internal set; }
        public bool Defending { get; internal set; }
        public bool Melee { get; internal set; }
        internal float StrikeUntil;
        internal int Strikes;
        public bool Striking => Time.time<StrikeUntil;
        // The book he is reading, the hours that are left of it in game seconds, and the work he goes back to.
        public Skill? Learns { get; internal set; }
        internal double LearnLeft;
        // The level that was paid for.
        internal int LearnTo;
        internal SiteKind? Before;
        public bool Reading { get; internal set; }
        // Work for a building: what he says he does, what he has in his arms, and the place he bends over.
        public string Doing { get; internal set; }
        public Item Carries { get; internal set; }=Item.Count;
        // How often he has failed to get something to eat, so that he tries another way.
        internal int Foiled;
        public Transform Toils { get; internal set; }
        internal SiteKind Craft;
        // Where a restored guard stood. Used once, when the order is given again.
        internal Vector3? Post;

        public HamletServer Host { get; private set; }
        internal void Spawn(HamletServer host, int seed, PersonData past=null)
        {
            Host=host;
            host.Shape(this,seed-1648,past);
            var m=host.hunt?host.hunt.morale:new MoraleRules();
            Spirit.Reset(m.start+(Nature.Has("Brave")?m.brave:Nature.Has("Timid")?-m.timid:0));
            Agent = GetComponent<NavMeshAgent>();
            Agent.enabled=true;
            walkSpeed=Agent.speed;
            acceleration=Agent.acceleration;
            if(past!=null)
            {
                if(NavMesh.SamplePosition(past.at,out var ground,3,NavMesh.AllAreas)) Agent.Warp(ground.position);
                transform.rotation=Quaternion.Euler(0,past.turn,0);
                if(System.Enum.TryParse(past.job,out SiteKind was)) job=was;
                HamletServer.Reopen(this,past);
            }
            State = past==null ? new NPCNeedsState(id,initialFood,initialEnergy,100,80) :
                new NPCNeedsState(id,past.satiety,past.energy,past.health,past.social,NPCActivityMode.Resting,host.Seconds/3600);
            Context = new NPCDecisionContext(State,Household,20,new System.Collections.Generic.HashSet<string>(Nature.Traits));
            // Somebody else decides for the relatives of another household.
            if(host.Visiting) return;
            Brain = new NPCBrain(host,Context,host.Needs,host.brainConfig,seed);
            Brain.Failed += (act,reason) => Problem = act==Act.Eat?"Немає їжі":act==Act.Sleep?"Немає вільного ліжка":reason;
            Brain.NotifyOwner += (_,_,reason) =>
            {
                reason=reason.Split('.')[0];
                // Nothing to gather for a while is no trouble, there is free time until it grows back.
                if(reason==GatherTarget.Nothing) { Problem=null; return; }
                Problem=reason;
                host.Herald(Lot,Name+" • "+reason);
            };
            var queue = Brain.Orders;
            string refusal=null;
            void Hear(string sender,string order,bool ok,string reason) => refusal=reason;
            queue.Reply+=Hear;
            if (!queue.RequestGiveOrder(Context.Owner,"home-"+id,Kind.Permanent,job.ToString(),queue.Revision,host.Seconds))
                Problem = refusal ?? "Робота недоступна";
            queue.Reply-=Hear;
        }

        // Two people who meet in a narrow passage would stand before each other for ever. Whoever cannot move slips past.
        const float Patience=.9f, Slip=1.8f;
        float jam, slipUntil;
        ObstacleAvoidanceType usual;
        bool slips;
        void Update()
        {
            if(!Host || Host.Visiting || !Agent || !Agent.enabled || !Agent.isOnNavMesh) return;
            bool held=Agent.hasPath && !Agent.isStopped && !Agent.isOnOffMeshLink && Agent.velocity.sqrMagnitude<.04f &&
                (Agent.destination-transform.position).sqrMagnitude>.3f;
            jam=held?jam+Time.deltaTime:0;
            if(jam>Patience) { jam=0; slipUntil=Time.time+Slip; }
            if(slips==Time.time<slipUntil) return;
            slips=!slips;
            if(slips) usual=Agent.obstacleAvoidanceType;
            Agent.obstacleAvoidanceType=slips?ObstacleAvoidanceType.NoObstacleAvoidance:usual;
        }
    }
}
