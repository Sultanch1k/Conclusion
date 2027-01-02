using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    // LOGIC 9. From 0 to 100, apart from the mood. Falling below zero scatters a man for ten seconds.
    public sealed class Morale
    {
        public float Value { get; private set; }=70;
        public float Base { get; internal set; }=70;
        float routed=-1, wounds, calm;
        public bool Routed=>Time.time<routed;
        public bool Flees=>Value<20 || Routed;
        public bool Wavers=>Value<40;
        public void Reset(float value) { Value=Base=value; routed=-1; wounds=0; }
        public void Shake(float loss,MoraleRules rules)
        {
            calm=Time.time+rules.calmAfter;
            Value-=loss;
            if(Value<0) { routed=Time.time+rules.routSeconds; Value=0; }
            Value=Mathf.Min(100,Value);
        }
        public void Lift(float gain)=>Value=Mathf.Min(100,Value+gain);
        // Every fifth of the health costs heart.
        public void Hurt(float share,bool behind,MoraleRules rules)
        {
            wounds+=share;
            float loss=behind?rules.back:0;
            while(wounds>=.2f) { wounds-=.2f; loss+=rules.wound; }
            if(loss>0) Shake(loss,rules);
        }
        public void Tick(float dt,MoraleRules rules)
        {
            if(Time.time<calm || Value>=Base) return;
            Value=Mathf.Min(Base,Value+rules.perMinute*dt/60);
        }
    }

    [System.Serializable]
    public sealed class MoraleRules
    {
        [Header("LOGIC 9, the middle of each range")]
        public float back=12, wound=7, friendFell=18, victory=7, perMinute=5, routSeconds=10;
        [Header("Ours")] public float start=70, brave=15, timid=15, shot=10, outnumbered=10, calmAfter=6, weakHealth=25;
    }

    // A robber. Shares targeting, wounds and loot with the animals, but thinks like a man: comes for the pantry, fights, loses heart.
    public class Bandit : Prey
    {
        public enum Plan { Come, Rob, Leave, Lurk }
        public Item weapon=Item.Axe;
        [Tooltip("The leader of the band. He comes only with a strong one")] public bool chief;
        // How seasoned he is. A rich homestead and a band that has already been beaten bring better men.
        internal int Grade;
        internal int Skill=>config.raid.skill+(Grade+1)/2+(chief?Rules.chiefSkill:0);
        internal virtual float Force=>(1+Rules.tougher*.5f*Grade)*(chief?Rules.chiefBlow:1);
        public override float Whole=>Kind.health*(1+Rules.tougher*Grade)*(chief?Rules.chiefHealth:1);
        protected override int Pocket=>(Kind.amount+Rules.richer*Grade)*(chief?3:1);
        public Plan Doing { get; protected set; }
        public Morale Spirit { get; }=new();
        public bool Aiming { get; protected set; }
        public Vector3 AimAt { get; private set; }
        public int Shots { get; private set; }
        public bool Striking=>Time.time<strikeUntil;
        public bool Robbing { get; private set; }
        public bool Fights=>target;
        internal readonly Dictionary<Item,int> Sack=new();
        internal int Carried { get { int n=0; foreach(var s in Sack) n+=s.Value; return n; } }
        public override string Breed=>"Bandit";
        public override string Victim=>chief?"ватажка":"розбійника";
        public override Vector3 Heart=>transform.position+Vector3.up*1.15f;
        public override float Girth=>.38f;
        float strikeUntil, strike, steal, stay, aimed, left, grudge=-1;
        bool judged;
        protected Vector3 exit;
        Vector3 centre;
        protected Transform target;
        WorldSite goal;
        RaidRules Rules=>config.raid;

        internal override void Spawn(HamletServer server,int seed)
        {
            base.Spawn(server,seed);
            Agent.areaMask=NavMesh.AllAreas;
            gameObject.SetActive(false);
        }
        protected override Species Nature()=>config.bandit;
        // A raid is never restored from a file. What they carried is back in the pantry there.
        internal override void Restore(AnimalData d) { }

        internal void Raid(Vector3 from,Vector3 away,WorldSite larder)
        {
            goal=larder;
            Appear(from,away,goal.access.position,Plan.Come);
        }
        // Sits at a hideout with the others and waits for travellers.
        internal void Lurk(Vector3 from,Vector3 seat,Vector3 away,Vector3 middle)
        {
            goal=null;
            centre=middle;
            Appear(from,away,middle,Plan.Lurk);
            home=seat;
        }
        protected void Appear(Vector3 from,Vector3 away,Vector3 to,Plan plan)
        {
            home=from;
            Restore();
            transform.rotation=Quaternion.LookRotation(Vector3.Scale(to-from,new Vector3(1,0,1)));
            Spirit.Reset(Mathf.Min(100,config.morale.start+Rules.heart*Grade+(chief?20:0)));
            Sack.Clear();
            Doing=plan;
            exit=away;
            target=null;
            grudge=-1;
            Aiming=Robbing=judged=false;
            strike=steal=stay=left=0;
        }

        protected override void Rest()
        {
            if(gameObject.activeSelf && host.Seconds>=goneAt) gameObject.SetActive(false);
        }

        internal override void Tick(float dt)
        {
            if(!gameObject.activeSelf) return;
            if(Mood==Mood.Dead) { Rest(); return; }
            cooldown-=dt;
            Spirit.Tick(dt,config.morale);
            if(Spirit.Flees && Doing!=Plan.Leave) Scatter();
            Land(dt);
            if(Striking) { if(target) Face(target.position,dt); return; }
            target=Doing==Plan.Leave?null:host.Victim(this,Doing==Plan.Lurk?Time.time<grudge?40:host.farm.camp.notice*(host.Night && !host.Awaited?host.farm.nights.doze:1):Time.time<grudge?22:Rules.notice);
            Robbing=false;
            if(target) { TroubleUntil=Time.time+1; Fight(dt); return; }
            Aiming=false;
            aimed=0;
            Mood=Doing==Plan.Leave?Mood.Flee:Mood.Calm;
            Agent.speed=(Doing==Plan.Leave?Kind.run:Kind.walk)*host.Stride;
            if(Doing==Plan.Lurk)
            {
                if(Flat(transform.position,home)>1.2f) { Walk(home,dt); return; }
                if(Agent.hasPath) Agent.ResetPath();
                Face(centre,dt);
                return;
            }
            var way=Doing==Plan.Leave?exit:goal.access.position;
            if(Doing==Plan.Leave) left+=dt;
            // Nobody runs forever, even if a new fence closed the road.
            if(left<Rules.leaveSeconds && Flat(transform.position,way)>(Doing==Plan.Leave?1.2f:1.7f)) { Walk(way,dt); return; }
            if(Doing==Plan.Leave) { gameObject.SetActive(false); host.Escaped(this); return; }
            if(Agent.hasPath) Agent.ResetPath();
            Face(goal.transform.position,dt);
            Doing=Plan.Rob;
            Robbing=true;
            steal+=dt;
            stay+=dt;
            if(steal>=Rules.stealSeconds) { steal=0; host.Steal(this); }
            if(Carried>=Rules.sack+Rules.greed*Grade || stay>Rules.staySeconds) Doing=Plan.Leave;
        }

        protected void Land(float dt)
        {
            if(strike<=0) return;
            strike-=dt;
            if(strike<=0 && target && Flat(transform.position,target.position)<Kind.reach+(Mounted>0?1.3f:.7f)) host.Smite(this,target);
        }
        protected void Part(Vector3 to) { exit=to; Doing=Plan.Leave; target=null; repath=strike=0; Aiming=false; }

        protected void Walk(Vector3 to,float dt)
        {
            repath-=dt;
            if(repath>0) return;
            repath=.5f;
            Agent.isStopped=false;
            // The bounds of the forest are for animals. Robbers use the whole ground.
            if(Agent.isOnNavMesh && NavMesh.SamplePosition(to,out var at,3,NavMesh.AllAreas)) Agent.SetDestination(at.position);
        }

        // The gallop of a mounted man.
        internal float Mounted;
        protected float Run=>Mounted>0?Mounted:Kind.run;
        protected void Fight(float dt)
        {
            if(!judged) { judged=true; if(host.Outnumbers(this)) Spirit.Shake(config.morale.outnumbered,config.morale); }
            float d=Flat(transform.position,target.position);
            Agent.speed=Run*host.Stride;
            float pace=Mathf.Max(1.2f,Rules.pace-Rules.quicker*Grade)*(Spirit.Wavers?2:1);
            if(weapon==Item.Bow && d>2.6f)
            {
                Mood=Mood.Attack;
                if(d>Rules.bowRange || host.CoverOf(this,target)<0) { Aiming=false; aimed=0; Mood=Mood.Chase; Walk(target.position,dt); return; }
                if(Agent.hasPath) Agent.ResetPath();
                Face(target.position,dt);
                Aiming=true;
                AimAt=target.position+Vector3.up*1.15f;
                aimed+=dt;
                if(aimed<.9f || cooldown>0) return;
                cooldown=config.bowInterval*pace;
                aimed=0;
                Shots++;
                host.Volley(this,target);
                return;
            }
            Aiming=false;
            // A man who wavers keeps out of reach between his blows.
            if(Spirit.Wavers && cooldown>.6f && d<3.6f)
            {
                Mood=Mood.Chase;
                Agent.speed=Kind.walk*host.Stride;
                Walk(transform.position+(transform.position-target.position).normalized*2,dt);
                return;
            }
            if(d>Kind.reach) { Mood=Mood.Chase; repath=Mathf.Min(repath,.2f); Walk(target.position,dt); return; }
            Mood=Mood.Attack;
            // On horseback he strikes as he goes.
            if(Mounted>0 && d>1.8f) { repath=Mathf.Min(repath,.2f); Walk(target.position,dt); } else if(Agent.hasPath) Agent.ResetPath();
            Face(target.position,dt);
            if(cooldown>0) return;
            cooldown=(weapon==Item.Sabre?config.sabreInterval:weapon==Item.Axe?config.axeInterval:config.fistInterval)*pace;
            strike=config.strikeLand;
            strikeUntil=Time.time+config.strikeTime;
            Blows++;
        }

        void Scatter()
        {
            Doing=Plan.Leave;
            target=null;
            repath=0;
            if(host.TakeBack(this)>0) host.Cry("Розбійник кинув награбоване й тікає");
        }

        // The fight is over for him: he goes away with what he already has.
        internal void Withdraw()
        {
            if(!Alive || !gameObject.activeSelf) return;
            target=null;
            // At his hideout he only sits down again.
            if(Doing==Plan.Lurk) { grudge=-1; Aiming=false; return; }
            Doing=Plan.Leave;
            strike=repath=0;
            Aiming=false;
        }

        internal override void Startle(Vector3 from) { if(Alive && gameObject.activeSelf) Spirit.Shake(config.morale.shot,config.morale); }
        internal override void Provoke(bool hurt,Fighter by=null) { grudge=Time.time+12; }
        internal override void Wound(float amount,Fighter hunter,Relative helper=null)
        {
            if(!Alive || !gameObject.activeSelf) return;
            Suffer(amount,helper?helper.transform.position:hunter is {Gone:false}?hunter.Place:transform.position+transform.forward,hunter,helper);
        }
        internal virtual void Suffer(float amount,Vector3 by,Fighter hunter=null,Relative helper=null)
        {
            if(!Alive || !gameObject.activeSelf) return;
            Health-=amount;
            Hits++;
            if(hunter!=null) Hands.Add(hunter.Key);
            if(helper) Hands.Add(helper.Household);
            grudge=Time.time+12;
            Spirit.Hurt(amount/Whole,!Faces(by),config.morale);
            if(Health>0) return;
            Health=0;
            Mood=Mood.Dead;
            Aiming=Robbing=false;
            strike=0;
            target=null;
            goneAt=host.Seconds+Rules.bodyHours*3600;
            Agent.enabled=false;
            Finish();
        }
        protected virtual void Finish() => host.Fell(this);
    }
}
