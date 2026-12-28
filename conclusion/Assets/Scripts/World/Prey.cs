using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    public enum Mood { Calm, Alert, Flee, Chase, Attack, Retreat, Dead }

    // One wild animal. The host ticks it, PreyPose draws it.
    [RequireComponent(typeof(NavMeshAgent))]
    public class Prey : MonoBehaviour
    {
        public bool wolf, bear, deer;
        public virtual string Breed=>bear?"Bear":wolf?"Wolf":deer?"Deer":"Boar";
        public virtual string Victim=>bear?"ведмедя":wolf?"вовка":deer?"козулю":"кабана";
        // Half of the body width for aiming.
        public virtual float Girth=>(bear?.72f:deer?.42f:.48f)*size;
        public bool Faces(Vector3 at) { at-=transform.position; at.y=0; return Vector3.Dot(transform.forward,at.normalized)>.2f; }
        public float size=1;
        [Tooltip("0 belongs to the hamlet. Others live far away and keep to their own part of the forest")] public int herd;
        public Mood Mood { get; protected set; }
        public float Health { get; protected set; }
        public int Loot { get; private set; }
        public int More { get; private set; }
        public int Blows { get; protected set; }
        public int Hits { get; protected set; }
        public NavMeshAgent Agent { get; private set; }
        public Species Kind { get; private set; }
        public Relative Hunter { get; internal set; }
        public bool Alive => Mood!=Mood.Dead;
        // His health when nobody has touched him, and what can be taken from him.
        public virtual float Whole=>Kind.health;
        protected virtual int Pocket=>Kind.amount;
        public virtual Vector3 Heart => transform.position+Vector3.up*(bear?.95f:deer?.80f:wolf?.68f:.62f)*size;
        internal int Arrows;
        float shown=-1;
        public float Pace => shown>=0?shown:Agent && Agent.enabled?Agent.velocity.magnitude:0;
        internal Beast Describe()=>new(){mood=Mood,health=Health,pace=Pace,hits=(byte)Hits,blows=(byte)Blows,howls=(byte)Howls,loot=(byte)(Loot+More),arrows=(byte)Arrows};
        // On a guest's computer only.
        internal void Mimic(in Beast b) { Mood=b.mood; Health=b.health; shown=b.pace; Hits=b.hits; Blows=b.blows; Howls=b.howls; Loot=b.loot; Arrows=b.arrows; }
        public int Howls { get; internal set; }
        // The hero is in trouble because of this animal, or has just hurt it.
        internal float TroubleUntil=-1, MarkedUntil=-1;
        // Households whose people have hurt it.
        internal readonly System.Collections.Generic.HashSet<string> Hands=new();
        internal void Settle(Vector3 place)
        {
            home=place;
            if(Mood!=Mood.Calm || !Agent.isOnNavMesh) return;
            busy=0;
            Agent.ResetPath();
            Agent.speed=config.packWalk*host.Stride;
        }
        protected HamletServer host;
        protected HuntConfig config;
        protected Vector3 home;
        System.Random luck;
        protected float repath, cooldown;
        float timer, busy, blow, calmUntil;
        float side;
        bool angry;
        // The player it is afraid of or angry with.
        Fighter mark;
        protected double goneAt;
        protected virtual Species Nature()=>bear?config.bear:wolf?config.wolf:deer?config.deer:config.boar;

        internal virtual void Spawn(HamletServer server,int seed)
        {
            host=server;
            config=server.hunt;
            Kind=Nature();
            Agent=GetComponent<NavMeshAgent>();
            Agent.areaMask=~(1<<Building.Hop);
            home=transform.position;
            luck=new System.Random(seed);
            side=seed%2==0?.8f:-.8f;
            Restore();
        }

        protected void Restore()
        {
            Health=Whole;
            Loot=Pocket;
            More=Kind.more;
            Arrows=0;
            Hunter=null;
            angry=false;
            Hands.Clear();
            TroubleUntil=MarkedUntil=-1;
            Agent.enabled=true;
            Agent.Warp(home);
            gameObject.SetActive(true);
            Enter(Mood.Calm);
        }

        internal AnimalData Capture(string id)=>new(){id=id,at=transform.position,turn=transform.eulerAngles.y,health=Health,loot=Loot,more=More,arrows=Arrows,
            dead=!Alive,gone=!gameObject.activeSelf,goneAt=goneAt};
        // Animals wake up calm. A carcass keeps what is left on it.
        internal virtual void Restore(AnimalData d)
        {
            Agent.Warp(d.at);
            transform.rotation=Quaternion.Euler(0,d.turn,0);
            if(!d.dead) { Health=Mathf.Clamp(d.health,1,Kind.health); Arrows=d.arrows; return; }
            Health=0;
            Loot=Mathf.Min(d.loot,Kind.amount);
            More=Mathf.Min(d.more,Kind.more);
            Arrows=d.arrows;
            goneAt=d.goneAt;
            Enter(Mood.Dead);
            Agent.enabled=false;
            if(d.gone) gameObject.SetActive(false);
        }

        float Roll(float a,float b)=>a+(float)luck.NextDouble()*(b-a);

        void Enter(Mood m)
        {
            Mood=m;
            timer=0;
            repath=0;
            busy=m==Mood.Calm?Roll(1,5):0;
            if(m==Mood.Dead || !Agent.isOnNavMesh) return;
            Agent.speed=(m is Mood.Calm?Kind.walk:Kind.run)*host.Stride;
            if(m is Mood.Calm or Mood.Alert or Mood.Attack) Agent.ResetPath();
        }

        protected bool Go(Vector3 at,float spread=3)
        {
            at.x=Mathf.Clamp(at.x,config.land.xMin,config.land.xMax);
            at.z=Mathf.Clamp(at.z,config.land.yMin,config.land.yMax);
            if(!Agent.isOnNavMesh || !NavMesh.SamplePosition(at,out var hit,spread,NavMesh.AllAreas)) return false;
            return Agent.SetDestination(hit.position);
        }

        // Off at once. A long way that waits for its turn would leave the frightened standing for a second.
        bool Bolt(Vector3 at)
        {
            way??=new NavMeshPath();
            return Agent.isOnNavMesh && NavMesh.SamplePosition(at,out var hit,3,Agent.areaMask) && Agent.CalculatePath(hit.position,way) && way.status==NavMeshPathStatus.PathComplete ? Agent.SetPath(way) : Go(at);
        }

        bool Arrived=>!Agent.pathPending && (!Agent.hasPath || Agent.remainingDistance<.6f);

        protected static float Flat(Vector3 a,Vector3 b) { a.y=b.y; return Vector3.Distance(a,b); }

        internal virtual void Tick(float dt)
        {
            if(Mood==Mood.Dead) { Rest(); return; }
            if(blow<=0 || mark==null || mark.Gone) mark=host.Mark(transform.position,mark is {Gone:false}?mark:null);
            var man=mark.Place;
            float d=Flat(transform.position,man);
            bool safe=mark.Spared || host.InYard(man);
            if(Mood is Mood.Chase or Mood.Attack) TroubleUntil=Time.time+config.helpMemory;
            timer+=dt;
            cooldown-=dt;
            float senses=Kind.notice*(mark.Sneaking?.6f:mark.Rushing?1.35f:1)*(wolf && host.Night?1.4f:1);
            bool aware=!safe && d<senses && Time.time>=calmUntil;
            switch(Mood)
            {
                case Mood.Calm:
                    if(aware) { Enter(Mood.Alert); break; }
                    if(!Arrived) break;
                    if((wolf || herd>0) && Flat(transform.position,home)<7) Agent.speed=Kind.walk*host.Stride;
                    busy-=dt;
                    if(busy>0) break;
                    busy=Roll(3,9);
                    Go(home+Quaternion.Euler(0,Roll(0,360),0)*Vector3.forward*Roll(1,6));
                    break;
                case Mood.Alert:
                    Face(man,dt);
                    if(!aware && d>senses*1.25f) Enter(Mood.Calm);
                    else if(timer>(Kind.shy?.5f:1.1f)) Provoke(false);
                    break;
                case Mood.Flee:
                    if(angry && !Kind.shy && d<2.6f && !safe) { Enter(Mood.Chase); break; }
                    if(timer>1 && Arrived) { if(d>senses*1.2f || safe) Enter(Mood.Calm); else Run(man); }
                    else if(repath<=0) Run(man);
                    break;
                case Mood.Chase:
                    if(safe || timer>14 || Flat(man,home)>Kind.leash) { GiveUp(); break; }
                    if(Blocked(man,d,dt)) break;
                    if(d<Kind.reach) { Enter(Mood.Attack); break; }
                    repath-=dt;
                    if(repath<=0) { repath=.2f; Go(man+Vector3.Cross(Vector3.up,man-transform.position).normalized*side,2); }
                    break;
                case Mood.Attack:
                    if(safe) { GiveUp(); break; }
                    Face(man,dt);
                    if(blow>0)
                    {
                        blow-=dt;
                        if(blow<=0 && d<Kind.reach+.55f) host.Harm(mark,Kind.damage);
                        break;
                    }
                    if(d>Kind.reach+.5f || host.Barrier(transform.position,man)) Enter(Mood.Chase);
                    else if(cooldown<=0) { cooldown=Kind.interval; blow=.38f; Blows++; }
                    break;
                case Mood.Retreat:
                    if(Arrived || timer>12) Enter(Mood.Calm);
                    break;
            }
        }

        protected void Face(Vector3 at,float dt)
        {
            var way=at-transform.position;
            way.y=0;
            if(way.sqrMagnitude>.01f) transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(way),320*dt);
        }

        // Goes around a fence when the way is short, otherwise breaks it.
        Building wall;
        float think;
        bool Blocked(Vector3 man,float d,float dt)
        {
            think-=dt;
            if(think<=0)
            {
                think=.5f;
                wall=host.Barrier(transform.position,man);
                if(wall && Way(man)<d*2+5) wall=null;
            }
            if(!wall) return host.Barrier(transform.position,man) && d<Kind.reach && Go(man,2);
            var at=wall.Closest(transform.position);
            if(Flat(at,transform.position)>1.35f) { repath-=dt; if(repath<=0) { repath=.3f; Go(at,2); } return true; }
            if(Agent.hasPath) Agent.ResetPath();
            Face(at,dt);
            if(cooldown>0) return true;
            cooldown=Kind.interval;
            Blows++;
            host.Batter(wall,Kind.damage);
            return true;
        }
        float Way(Vector3 to)
        {
            way??=new NavMeshPath();
            if(!NavMesh.SamplePosition(to,out var hit,1.5f,Agent.areaMask) || !Agent.CalculatePath(hit.position,way) || way.status!=NavMeshPathStatus.PathComplete) return float.PositiveInfinity;
            float sum=0;
            var c=way.corners;
            for(int i=1;i<c.Length;i++) sum+=Vector3.Distance(c[i-1],c[i]);
            return sum;
        }
        NavMeshPath way;

        void GiveUp()
        {
            angry=false;
            blow=0;
            calmUntil=Time.time+5;
            Enter(Mood.Retreat);
            Go(home);
        }

        // Runs away from the hunter but stays in its own part of the forest.
        void Run(Vector3 from)
        {
            repath=1;
            // The timid do not dodge about, they leave for another glade.
            if(Kind.shy) { host.Scare(this,from,mark); if(Flat(home,transform.position)>12 && Bolt(home)) return; }
            var away=transform.position-from;
            away.y=0;
            away=away.sqrMagnitude<.01f?Vector3.forward:away.normalized;
            for(int i=0;i<6;i++)
            {
                var goal=transform.position+Quaternion.Euler(0,Roll(-30,30)*(1+i),0)*away*Roll(7,11);
                if(config.land.Contains(new Vector2(goal.x,goal.z)) && Flat(goal,home)<Kind.leash && !host.InYard(goal) && Go(goal,2)) return;
            }
            Go(home);
        }

        internal void Flee(Vector3 from,Fighter by)
        {
            if(by is {Gone:false}) mark=by;
            Enter(Mood.Flee);
            Run(from);
        }

        internal virtual void Provoke(bool hurt,Fighter by=null)
        {
            if(!Alive) return;
            mark=by is {Gone:false}?by:host.Mark(transform.position,mark is {Gone:false}?mark:null);
            bool weak=Health<Kind.health*.25f;
            bool turn=!Kind.shy && (Kind.predator?!weak:hurt && !weak && luck.NextDouble()<.45);
            if(turn && !mark.Spared && !host.InYard(mark.Place) &&
                Flat(mark.Place,home)<Kind.leash) { if(Mood is not (Mood.Chase or Mood.Attack)) Enter(Mood.Chase); }
            else { Enter(Mood.Flee); Run(mark.Place); }
        }

        // A shot from a musket. Even an attacker may lose heart, only a bear does not care.
        internal virtual void Startle(Vector3 from)
        {
            if(!Alive || bear || !gameObject.activeSelf || Mood is Mood.Chase or Mood.Attack && luck.NextDouble()>=config.scare) return;
            calmUntil=Time.time+4;
            Enter(Mood.Flee);
            Run(from);
        }

        // The pack answers when one of them is hurt.
        internal void Wound(float amount,bool byHero,Relative helper=null)=>Wound(amount,byHero?host.Hero:null,helper);
        internal virtual void Wound(float amount,Fighter by,Relative helper=null)
        {
            if(!Alive) return;
            Health-=amount;
            Hits++;
            if(by!=null) Hands.Add(by.Key);
            if(helper) Hands.Add(helper.Household);
            angry=true;
            if(Health<=0)
            {
                Health=0;
                Enter(Mood.Dead);
                goneAt=host.Seconds+config.carcassHours*3600;
                Agent.enabled=false;
                host.Felled(this);
                return;
            }
            if(by is {Gone:false}) Provoke(true,by);
            else if(helper && Mood is Mood.Chase or Mood.Attack && Health>Kind.health*.25f && luck.NextDouble()<.6) return;
            else { Enter(Mood.Flee); Run(helper?helper.transform.position:Hunter?Hunter.transform.position:transform.position+transform.forward*-1); }
        }

        internal int TakeLoot(Stock stock)
        {
            int n=0;
            while(Loot>0 && stock.Add(Kind.loot,1)) { Loot--; n++; }
            while(More>0 && stock.Add(Kind.second,1)) { More--; n++; }
            if(Loot+More==0) goneAt=System.Math.Min(goneAt,host.Seconds+600);
            return n;
        }

        protected virtual void Rest()
        {
            if(host.Seconds<goneAt) return;
            if(gameObject.activeSelf)
            {
                gameObject.SetActive(false);
                Hunter=null;
                goneAt=host.Seconds+(herd==0?config.returnHours:config.herds.returnHours)*3600;
            }
            else if(host.Unseen(this,home)) Restore();
        }
    }
}
