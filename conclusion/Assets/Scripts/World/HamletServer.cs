using UnityEngine;
using UnityEngine.AI;
using Conclusion.AI;

namespace Conclusion.World
{
    // The local listen host is the sole writer. Input submits intent, never a position or yield.
    public sealed partial class HamletServer : MonoBehaviour, INPCWorld
    {
        public const string Owner = "household-1";
        public NPCNeedsConfig needsConfig;
        public NPCBrainConfig brainConfig;
        public CharacterController player;
        public Relative[] family;
        public WorldSite[] sites;
        [Tooltip("The country around the hamlet")] public Lands land;
        [Tooltip("Relatives look for work this close to the pantry, metres")] public float homeRange=45;
        public bool localHost = true;
        public float reach = .65f, interactionRange = 2.4f, routeTimeout = 3600;
        public float walk = 3.8f, sprint = 6.4f;
        public float timberRate = 4, stoneRate = 3, berryRate = 1.5f;
        public float gameSecondsPerSecond = 12;
        [Range(.1f,240)] public float multiplier = 1;
        public bool IsServer => localHost && isActiveAndEnabled;
        public double Seconds { get; private set; }
        public NPCNeedsService Needs { get; private set; }
        public WorldSite Pantry { get; private set; }
        NPCBehaviorScheduler scheduler;
        Vector3 input;
        bool running;
        [Header("Jump")] public float jumpHeight=1.05f, gravity=20;
        [Tooltip("Game seconds before the same relative wants to talk again")] public float talkPause=1200;
        public bool Airborne => legs.Airborne;
        public int Jumps => legs.Jumps;
        double nextTick, lastDecision;

        void Start()
        {
            if(Link.Current && Link.Current.Take(this,out var theirs,out int mine,out var spot))
            {
                Visit(theirs,mine,spot);
                Link.Current.Settle();
                Link.Current.CatchUp();
                return;
            }
            if(!IsServer) return;
            Needs = new NPCNeedsService(needsConfig);
            scheduler = new NPCBehaviorScheduler(brainConfig);
            Pantry = System.Array.Find(sites,s=>s.kind==SiteKind.Pantry);
            var saved=OpenSave();
            InitFarm();
            InitHunt();
            InitQuests();
            if(saved!=null) Restore(saved);
            else if(SaveFiles.Automatic) worldSeed=System.Math.Abs(System.Guid.NewGuid().GetHashCode()%1000000)+1;
            for(int i=0;i<family.Length;i++)
            {
                var r=family[i];
                var past=saved==null?null:System.Array.Find(saved.family,p=>p.id==r.id);
                r.Spawn(this,1648+i,past);
                scheduler.Register(r.Brain);
                if(past!=null) Resume(r,past);
            }
            ApplyPace();
            AfterLoad(saved);
            if(Link.News!=null) Report(Link.News);
            Link.News=null;
        }

        public void MoveIntent(string sender,Vector3 direction,bool run)
        {
            if(!Active || sender!=Owner || float.IsInfinity(direction.sqrMagnitude) || float.IsNaN(direction.sqrMagnitude)) return;
            direction.y=0;
            input=Vector3.ClampMagnitude(direction,1);
            running=run;
        }

        public bool JumpIntent(string sender)
        {
            if(!Active || sender!=Owner || Helpless || !legs.Jump(jumpHeight,gravity)) return false;
            StopWork();
            nursing=null;
            return true;
        }

        void Update()
        {
            if(Visiting) { Stroll(Time.deltaTime); return; }
            if(!IsServer || scheduler==null) return;
            float dt=Time.deltaTime;
            if(Helpless) input=Vector3.zero;
            if(input!=Vector3.zero) nursing=null;
            if(Hosted) Lead(Hero,legs,input,running,dt);
            input=Vector3.zero;
            Advance(dt*gameSecondsPerSecond*Speed);
            HuntTick(dt);
            DealTick();
            KeepTick();
        }

        // Split at decision boundaries. Never credit travel time as work or sleep.
        internal void Advance(double duration)
        {
            if(!IsServer || scheduler==null || duration<=0) return;
            double end=Seconds+duration;
            while(nextTick<=end)
            {
                Seconds=nextTick;
                foreach(var r in family)
                {
                    var previous=r.State.ActivityMode;
                    var before=r.State.LastUpdateTime;
                    schedulerStep[r.id]=(before,previous);
                }
                FarmTick(Seconds-lastDecision);
                lastDecision=Seconds;
                scheduler.Pump(Seconds);
                foreach(var r in family)
                {
                    var (before,old)=schedulerStep[r.id];
                    var mode=r.State.ActivityMode;
                    if(old==mode && Seconds-before*3600 < 60) continue;
                    Needs.SetActivity(r.State,old);
                    Needs.AdvanceTime(r.State,System.Math.Max(0,Seconds/3600-before),r.Context.Traits);
                    Needs.SetActivity(r.State,mode);
                }
                nextTick+=System.Math.Max(.01,brainConfig.ActiveSeconds);
            }
            Seconds=end;
        }
        readonly System.Collections.Generic.Dictionary<string,(double,NPCActivityMode)> schedulerStep=new();

        public WorldSite Closest(Relative r,SiteKind kind,Act action)
        {
            float best=float.PositiveInfinity;
            WorldSite result=null;
            if(!r.Agent.isOnNavMesh) return null;
            var path=new NavMeshPath();
            foreach(var s in sites)
            {
                if(!s || s.Lot>=0 || s.kind!=kind || !s.CanReserve(r.id,action,out _) || Pantry && (s.access.position-Pantry.access.position).sqrMagnitude>homeRange*homeRange) continue;
                float dist=(s.access.position-r.transform.position).sqrMagnitude;
                if(dist>=best || !r.Agent.CalculatePath(s.access.position,path) ||
                    path.status!=NavMeshPathStatus.PathComplete) continue;
                result=s;
                best=dist;
            }
            return result;
        }

        public IOrderTarget Find(NPCDecisionContext c,Act a)
        {
            if(!IsServer || a is not (Act.Eat or Act.Sleep or Act.Defend or Act.Wander or Act.Idle or Act.Inspect or Act.Socialize or Act.Protect)) return null;
            var r=System.Array.Find(family,f=>f.Context==c);
            if(!r) return null;
            if(a==Act.Defend) return new DefendTarget(this,r);
            if(a==Act.Protect) return new RescueTarget(this,r);
            if(a is Act.Wander or Act.Idle or Act.Inspect or Act.Socialize) return new LeisureTarget(this,r,a);
            var site=Closest(r,a==Act.Eat?SiteKind.Pantry:SiteKind.Bed,a);
            if(a==Act.Sleep && site) r.Bed=site.transform;
            return site ? new NavMeshNeedTarget(r.id,r.Agent,site,a,reach) : null;
        }
        public IOrderTarget Resolve(string character,string targetId,Kind kind)
        {
            if(!IsServer) return null;
            foreach(var r in family)
                if(r.id==character && r.Context!=null) return OrderFor(r,targetId,kind);
            return null;
        }
        public bool CanOrder(string sender,string character,Kind kind,IOrderTarget target,out string reason)
        {
            reason="Наказ недоступний";
            return IsServer && sender==Owner && target!=null &&
                System.Array.Exists(family,r=>r.id==character && r.Context?.Owner==sender &&
                (r.transform.position-player.transform.position).sqrMagnitude<=farm.commandRange*farm.commandRange);
        }

        public Transform Nearby()
        {
            Transform result=null;
            float best=float.MaxValue;
            void Consider(Transform t,Vector3 p,float favour=0)
            {
                float distance=Vector3.Distance(p,player.transform.position)-favour;
                if(distance>=best || distance+Mathf.Min(favour,0)>=interactionRange || Physics.Linecast(player.transform.position+Vector3.up,p+Vector3.up,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) return;
                result=t;
                best=distance;
            }
            // Beside a work place E means the work, not an exchange with a neighbour who works there too.
            if(!Work) foreach(var c in Company) if(c.who) Consider(c.who,c.who.position,IsFallen(c.who)?.9f:-1.2f);
            foreach(var b in Packs) if(Mine(b)) Consider(b.transform,b.transform.position,.4f);
            if(Visiting)
            {
                foreach(var r in family) if(IsFallen(r.transform)) Consider(r.transform,r.transform.position,.9f);
                foreach(var s in sites) if(s==trader || s.Product!=Item.Count && s.units>0 || s.Lot>=0 && Ours(s.Lot)) Consider(s.transform,s.access.position);
                Game();
                return result;
            }
            foreach(var r in family) Consider(r.transform,r.transform.position,r.Plight.Down?.9f:0);
            foreach(var s in sites) if(s.Lot<0) Consider(s.transform,s.access.position);
            Game();
            return result;
            void Game() { foreach(var p in wild) if(!p.Alive && p.gameObject.activeSelf && p.Loot+p.Arrows>0) Consider(p.transform,p.transform.position,.9f); } // helpers often stand over the game
        }

        public string Interact(string sender,Transform requested)
        {
            if(Helpless) return "Ви поранені";
            if(!IsServer || sender!=Owner || !requested || requested!=Nearby()) return "Підійдіть ближче";
            if(lying.Find(p=>p.who==requested) is {} wounded) return Nurse(wounded);
            if(requested.TryGetComponent<Belongings>(out var mine)) return Collect(mine,Bag,Owner);
            if(requested.TryGetComponent<Prey>(out var prey)) return TakeCarcass(Hero,prey);
            if(requested.TryGetComponent<Relative>(out var r))
            {
                return Talk(sender,r) ? r.id+" • Розмова" : "Зараз не час для розмови";
            }
            var s=requested.GetComponent<WorldSite>();
            if(s.Product!=Item.Count || s.kind==SiteKind.Field) return BeginWork(s);
            return s.kind switch
            {
                SiteKind.Pantry=>"Комора • "+s.units+" порцій",
                SiteKind.Bed=>s.Occupant==null?"Ліжко вільне":"Відпочиває "+s.Occupant,
                SiteKind.Oven=>"Піч • відкрийте ремесло [C]",
                SiteKind.Bench=>"Майстерня • теслярський верстат",
                _ => "Залишок ресурсу • "+s.units
            };
        }
        void OnDestroy()
        {
            foreach(var r in family) if(r) r.Brain?.Dispose();
        }
    }
}
