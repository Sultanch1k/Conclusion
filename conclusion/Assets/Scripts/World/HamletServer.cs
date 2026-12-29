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
            // Everything that is rolled for a new world needs its number first.
            if(saved==null && SaveFiles.Automatic) worldSeed=System.Math.Abs(System.Guid.NewGuid().GetHashCode()%1000000)+1;
            InitFarm();
            InitHunt();
            InitQuests();
            InitFolk();
            if(saved!=null) Restore(saved);
            else if(Chosen!=null) Arrive(Chosen);
            // A new world of a player asks first who he is and where he lives.
            else Choosing=Asks && files!=null && !locked;
            Chosen=null;
            foreach(var r in family) if(r.Lot<0) r.Household=HouseholdOf(-1);
            // Before the relatives, because they look for their beds at once.
            Adopt();
            Furnish();
            for(int i=0;i<family.Length;i++)
            {
                var r=family[i];
                Enlist(r,i,saved==null?null:System.Array.Find(saved.family,p=>p.id==r.id));
            }
            RestoreKin(saved);
            ApplyPace();
            AfterLoad(saved);
            if(Link.News!=null) Report(Link.News);
            Link.News=null;
        }

        public void MoveIntent(string sender,Vector3 direction,bool run)
        {
            if(!Active || Choosing || sender!=Owner || float.IsInfinity(direction.sqrMagnitude) || float.IsNaN(direction.sqrMagnitude)) return;
            direction.y=0;
            input=Vector3.ClampMagnitude(direction,1);
            running=run;
        }

        public bool JumpIntent(string sender)
        {
            if(!Active || Choosing || sender!=Owner || Helpless || !legs.Jump(jumpHeight,gravity)) return false;
            StopWork();
            nursing=null;
            StandUp(Hero);
            return true;
        }

        void Update()
        {
            if(Active) Adorn();
            if(Visiting) { Stroll(Time.deltaTime); return; }
            if(!IsServer || scheduler==null || Choosing) return;
            float dt=Time.deltaTime;
            if(Helpless) input=Vector3.zero;
            if(input!=Vector3.zero) { nursing=null; StandUp(Hero); }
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
                    if(!schedulerStep.TryGetValue(r.id,out var was)) continue;
                    var (before,old)=was;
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

        readonly System.Collections.Generic.List<(float far,WorldSite site,int wild)> nearby=new();
        readonly System.Collections.Generic.List<int> grown=new();
        public WorldSite Closest(Relative r,SiteKind kind,Act action)
        {
            if(!r.Agent.isOnNavMesh) return null;
            var home=Hearth(r.Lot);
            float range=r.Lot<0?homeRange:Homes.workRange;
            nearby.Clear();
            foreach(var s in sites)
            {
                // Beds, stores and fields belong to a household. The forest and the rocks belong to nobody.
                if(!s || s.kind!=kind || s.Lot!=r.Lot && (s.Product==Item.Count || kind==SiteKind.Hive) || !s.CanReserve(r.id,action,out _) || home && (s.access.position-home.access.position).sqrMagnitude>range*range) continue;
                nearby.Add((Way(s.access.position),s,-1));
            }
            // Of two trees equally near, the one closer to home, so that nobody wanders off from one to the next.
            var hearth=home?home.access.position:r.transform.position;
            float Way(Vector3 to)=>Vector3.Distance(to,r.transform.position)+Vector3.Distance(to,home?home.access.position:to)*.4f;
            grown.Clear();
            if(action==Act.Work && Woods) Woods.Collect(kind,hearth,range,grown);
            foreach(int id in grown)
                if(!wilds.TryGetValue(id,out var w) || !w || w.CanReserve(r.id,action,out _)) nearby.Add((Way(Woods.Place(id)),null,id));
            nearby.Sort((a,b)=>a.far.CompareTo(b.far));
            // Long ways are dear to look for, so the first one that leads there is enough.
            var path=new NavMeshPath();
            int tries=0;
            foreach(var (_,s,id) in nearby)
            {
                if(s ? Leads(s.access.position) : tries++<12 && StandBy(id,r.transform.position,out var stand) && Leads(stand) && Claim(id,stand)) return s?s:Wild(id);
            }
            bool Leads(Vector3 to)=>r.Agent.CalculatePath(to,path) && path.status==NavMeshPathStatus.PathComplete;
            return null;
        }

        public IOrderTarget Find(NPCDecisionContext c,Act a)
        {
            if(!IsServer || a is not (Act.Eat or Act.Sleep or Act.Defend or Act.Wander or Act.Idle or Act.Inspect or Act.Socialize or Act.Protect)) return null;
            var r=System.Array.Find(family,f=>f.Context==c);
            if(!r) return null;
            if(a==Act.Defend) return new DefendTarget(this,r);
            if(a==Act.Protect) return new RescueTarget(this,r);
            if(a is Act.Wander or Act.Idle or Act.Inspect or Act.Socialize) return new LeisureTarget(this,r,a);
            if(a==Act.Eat) return Meal(r);
            var site=Closest(r,SiteKind.Bed,a);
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
            return IsServer && target!=null && System.Array.Exists(family,r=>r.id==character && r.Context?.Owner==sender);
        }

        public Transform Nearby()
        {
            Transform result=null;
            float best=float.MaxValue;
            void AtWork(WorldSite s) { if(s.Inner) return; float d=s.Away(player.transform.position,out var spot); if(d<interactionRange) Consider(s.transform,spot,Vector3.Distance(spot,player.transform.position)-d); }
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
            foreach(var n in folk) if(n && n.isActiveAndEnabled) Consider(n.transform,n.Within(player.transform.position),-.4f);
            foreach(var b in Packs) if(b.Free || Mine(b)) Consider(b.transform,b.transform.position,b.Free?0:.4f);
            // Whoever lives on a lot has nothing to do with the stores and the beds of others.
            if(Visiting || HomeLot>=0)
            {
                foreach(var r in family) if(r.gameObject.activeSelf && (IsFallen(r.transform) || Ours(r.Lot))) Consider(r.transform,r.transform.position,IsFallen(r.transform)?.9f:0);
                foreach(var s in sites) if(s==trader || s==office || Keeps(s.kind) || s.Product!=Item.Count && s.units>0 && (s.kind!=SiteKind.Hive || Ours(s.Lot)) || s.kind==SiteKind.Seat || s.Lot>=0 && Ours(s.Lot)) AtWork(s);
                Game();
                Marks();
                Thicket();
                return result;
            }
            foreach(var r in family) Consider(r.transform,r.transform.position,r.Plight.Down?.9f:0);
            foreach(var s in sites) if(s.Lot<0 || Keeps(s.kind)) AtWork(s);
            Game();
            Marks();
            Thicket();
            return result;
            // Places that wait for materials. A house that is lived in calls only where nothing else does.
            void Marks()
            {
                foreach(var b in buildings) if(b.Planned && Ours(b.Lot)) Consider(b.transform,b.Closest(player.transform.position),.3f);
                if(result) return;
                foreach(var b in buildings) if(!b.Planned && ByHand(b) && Ours(b.Lot) && Vector3.Distance(b.Closest(player.transform.position),player.transform.position)<1.6f) result=b.transform;
            }
            // Trees stand everywhere, so they offer themselves only where nothing else does.
            void Thicket()
            {
                if(Work && Work.Wild>=0 && !Woods.Gone(Work.Wild)) AtWork(Work);
                if(!Woods) return;
                // Somebody who only works near by does not stand between a man and his tree.
                bool aside=result && best>1.3f && !IsFallen(result) && (result.GetComponent<Relative>() || result.GetComponent<Visitor>() || result.GetComponent<Neighbour>());
                if(result && !aside) return;
                int id=Woods.Near(player.transform.position,Arm);
                if(id<0 || aside && Wild(id).Occupant is {} who && who!=Owner) return;
                best=float.MaxValue;
                AtWork(Wild(id));
            }
            void Game() { if(king && king.Alive && king.gameObject.activeSelf && Campaign.court is 0 or 2 && (Campaign.stage==March.Peace || Campaign.court==2)) Consider(king.transform,king.transform.position,.9f); foreach(var p in wild) if(!p.Alive && p.gameObject.activeSelf && p.Loot+p.Arrows>0 && (p is not Trooper t || !Ally(t) || CanRaise(t))) Consider(p.transform,p.transform.position,.9f); } // helpers often stand over the game
        }

        public string Interact(string sender,Transform requested)
        {
            if(Helpless) return "Ви поранені";
            if(!IsServer || sender!=Owner || !requested || requested!=Nearby()) return "Підійдіть ближче";
            if(lying.Find(p=>p.who==requested) is {} wounded) return Nurse(wounded);
            if(requested.TryGetComponent<Belongings>(out var mine)) return Collect(mine,Hero);
            if(requested.TryGetComponent<Prey>(out var prey)) return TakeCarcass(Hero,prey);
            if(requested.TryGetComponent<Relative>(out var r))
            {
                return Talk(sender,r) ? r.Name+" • Розмова" : "Зараз не час для розмови";
            }
            if(requested.TryGetComponent<Neighbour>(out var n)) return n.Name+(n.Asleep?" спить":"");
            if(requested.TryGetComponent<Building>(out var plan) && ByHand(plan)) return Give(Here,plan,CraftPace) ?? Notice;
            var s=requested.GetComponent<WorldSite>();
            if(s.Product!=Item.Count || s.kind==SiteKind.Field) return BeginWork(s);
            return s.kind switch
            {
                SiteKind.Pantry=>(s.Lot<0?"Комора • ":"Скриня • ")+s.units+" порцій",
                SiteKind.Bed or SiteKind.Seat=>Settle(Hero,s),
                _ when s.Shop!=null=>Labels.Station(s.kind)+" • відкрийте ремесло [C]",
                _ => "Залишок ресурсу • "+s.units
            };
        }
        void OnDestroy()
        {
            foreach(var r in family) if(r) r.Brain?.Dispose();
        }
    }
}
