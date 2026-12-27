using System;
using UnityEngine;
using UnityEngine.AI;
using Conclusion.AI;

namespace Conclusion.World
{
    // Bow, axe, wounds and wild animals. The view only asks to draw, aim and release.
    public sealed partial class HamletServer
    {
        [Header("Hunting")]
        public HuntConfig hunt;
        public Prey[] wild=Array.Empty<Prey>();
        public ArrowFlight arrowModel;
        [Tooltip("Animals never follow anyone in here")] public Rect yard=Rect.MinMaxRect(-19,-9.5f,20,14);
        public float Health { get; private set; }=100;
        public float HealthShare => hunt?Health/hunt.health:1;
        public bool Downed { get; private set; }
        public float DownFor { get; private set; }
        public float Rescue { get; private set; }
        public int Harmed { get; private set; }
        public bool Drawing { get; private set; }
        public float DrawShare => Drawing?Mathf.Clamp01((Time.time-drawStart)/(Gun?hunt.musketDraw:hunt.draw)):0;
        public Vector3 AimWay { get; private set; }=Vector3.forward;
        bool Gun => InHand==Item.Musket;
        public float AimRange => Gun?hunt.musketRange:hunt.range;
        // The musket is loaded only while it is in the hands.
        public float Load { get; private set; }=1;
        public bool Loading => Gun && Load<1 && !Downed && Armed;
        bool Armed => Bag[Item.Bullet]>0 && Bag[Item.Powder]>0;
        public int Blasts { get; private set; }
        public Item Swung { get; private set; }=Item.Count;
        bool wears;
        public bool Armoured => wears && Bag[Item.Armour]>0;
        public bool Wear(string sender,bool on)
        {
            if(!IsServer || sender!=Owner || on && Bag[Item.Armour]==0) return false;
            wears=on;
            SaveSoon();
            return true;
        }
        public bool Striking => Time.time<strikeEnd;
        public int Shots { get; private set; }
        public int Marksman => LevelOf(null,Skill.Shooting);
        public float NextShot => Mathf.Max(0,nextShot-Time.time);
        public bool HasHunted { get; private set; }
        internal Func<double> luck=new System.Random(1648).NextDouble;
        float drawStart, nextShot, nextStrike, strikeEnd, strikeAt=float.PositiveInfinity, lastHarm=-100, graceUntil=-1;
        Relative rescuer;

        int packAt=-1;
        float packMove, packQuiet;
        bool howled;

        // The pack goes around the yard. It comes for a hero who stays in the forest and keeps away after a fight.
        void PackTick()
        {
            var trail=hunt.trail;
            var lead=Array.Find(wild,p=>p.wolf && p.Alive && p.gameObject.activeSelf);
            if(!lead || trail.Length<3) return;
            static float Off(Vector2 a,Vector3 b)=>Vector2.Distance(a,new Vector2(b.x,b.z));
            var man=player.transform.position;
            if(Array.Exists(wild,p=>p.wolf && p.Mood is Mood.Chase or Mood.Attack)) { packQuiet=Time.time+hunt.packRest; howled=false; }
            if(packAt<0)
            {
                for(int i=packAt=0;i<trail.Length;i++) if(Off(trail[i],lead.transform.position)<Off(trail[packAt],lead.transform.position)) packAt=i;
                SettlePack();
                packMove=Time.time+hunt.packPause;
            }
            if(Time.time<packMove || lead.Mood!=Mood.Calm) return;
            packMove=Time.time+hunt.packPause/Stride;
            int next=(packAt+1)%trail.Length, back=(packAt+trail.Length-1)%trail.Length;
            bool quiet=Time.time<packQuiet;
            if(InYard(man) || Spared) packAt=luck()<.5?next:back;
            else
            {
                int near=Off(trail[next],man)<Off(trail[back],man)?next:back;
                if(quiet) packAt=near==next?back:next;
                else if(Off(trail[near],man)<Off(trail[packAt],man)) packAt=near;
                if(!quiet && !howled && Off(trail[packAt],man)<26)
                {
                    howled=true;
                    lead.Howls++;
                    Report("Десь поруч виють вовки");
                }
            }
            SettlePack();
        }
        void SettlePack()
        {
            int i=0;
            foreach(var p in wild) if(p.wolf && p.Alive) p.Settle(new Vector3(hunt.trail[packAt].x,0,hunt.trail[packAt].y)+Vector3.right*(i++%2==0?1.2f:-1.2f));
        }

        // The animal a relative should help with. Anyone awake nearby answers an attack, a companion also joins the hunt.
        internal Prey Foe(Relative r)
        {
            if(!hunt || Downed && (!Raiding || r==rescuer) || r.State.ActivityMode==NPCActivityMode.Sleeping) return null;
            var act=r.Brain.Orders.Get(Conclusion.AI.Kind.Situational)?.Target.Action;
            if(act==Act.Retreat) return null;
            Prey best=null;
            float near=HelpRange(r);
            if(Raiding)
            {
                near*=Raids.alarm;
                // The wounded and the frightened only keep away from the nearest robber.
                if(r.Spirit.Flees || Weak(r)) near=9;
                foreach(var b in robbers)
                {
                    float d=Vector3.Distance(b.transform.position,r.transform.position);
                    if(!b.Alive || !b.gameObject.activeSelf || b.Doing==Bandit.Plan.Leave && b.Carried==0 || d>=near) continue;
                    best=b;
                    near=d;
                }
                if(best) return best;
            }
            foreach(var p in wild)
            {
                if(!p.Alive || !p.gameObject.activeSelf || !(Time.time<p.TroubleUntil || act==Act.Escort && Time.time<p.MarkedUntil)) continue;
                float d=Vector3.Distance(p.transform.position,r.transform.position);
                if(d>=near || Vector3.Distance(p.transform.position,player.transform.position)>hunt.helpLeash) continue;
                best=p;
                near=d;
            }
            return best;
        }

        // Animals leave a fallen hero alone and give them time to walk away.
        internal bool Spared => Downed || Time.time<graceUntil;
        internal bool Night { get { double h=(Seconds/3600+8)%24; return h<5 || h>=21; } }
        internal bool Rushing => player.velocity.sqrMagnitude>25;
        internal bool Sneaking => player.velocity.sqrMagnitude<.3f || Drawing;
        // Keeps wild animals in step with relatives when the calendar runs faster.
        internal float Stride => Mathf.Clamp(Mathf.Sqrt(Speed/farm.normal),1,2);
        public bool InYard(Vector3 p) => yard.Contains(new Vector2(p.x,p.z));

        void InitHunt()
        {
            if(!hunt) return;
            Health=hunt.health;
            Store.Add(Item.Bow,hunt.pantryBows);
            Store.Add(Item.Arrow,hunt.pantryArrows);
            for(int i=0;i<wild.Length;i++) wild[i].Spawn(this,2648+i);
            InitRaids();
        }

        public bool Draw(string sender,bool on)
        {
            if(!IsServer || sender!=Owner || !hunt) return false;
            if(!on) { Drawing=false; return true; }
            if(Drawing) return true;
            if(Downed || Airborne || !(Gun || InHand==Item.Bow) || Time.time<nextShot) return false;
            if(Gun && !Armed) { Report("Для пострілу потрібні куля й порох у наплічнику"); return false; }
            if(Gun && Load<1) { Report("Мушкет ще заряджається"); return false; }
            if(!Gun && Bag[Item.Arrow]==0) { Report("Немає стріл. Їх роблять на верстаті"); return false; }
            StopWork();
            Drawing=true;
            drawStart=Time.time;
            return true;
        }

        public void Aim(string sender,Vector3 way)
        {
            if(!IsServer || sender!=Owner || !(way.sqrMagnitude>.001f) || float.IsInfinity(way.sqrMagnitude)) return;
            AimWay=way.normalized;
        }

        // The arrow obeys LOGIC 8.3: the aim picks the animal, skill, distance and movement decide the hit.
        public bool Release(string sender)
        {
            if(!IsServer || sender!=Owner || !Drawing) return false;
            bool ready=DrawShare>=1;
            Drawing=false;
            if(ready && Gun) return Blast();
            if(!ready || InHand!=Item.Bow || !Bag.Take(Item.Arrow,1)) return false;
            nextShot=Time.time+hunt.bowInterval-hunt.draw;
            Shots++;
            graceUntil=-1;
            var from=Eye;
            var prey=Sight(out float chance,out _);
            float distance=prey?Vector3.Distance(from,prey.Heart):0;
            if(prey && luck()<chance)
            {
                float damage=hunt.Damage(hunt.bowDamage,Marksman,luck(),!prey.Faces(from));
                Fly(from,prey.Heart,prey,()=>Struck(prey,damage));
                return true;
            }
            var way=AimWay;
            if(prey) way=Quaternion.AngleAxis(Mathf.Atan2(prey.size*.8f,distance)*Mathf.Rad2Deg*(luck()<.5?-1:1),Vector3.up)*way;
            Fly(from,Landing(from,way),null,()=>{ if(prey) prey.Provoke(false); });
            return true;
        }

        // One loud shot. The bullet arrives at once, everything around hears it.
        bool Blast()
        {
            if(!Armed || Load<1) return false;
            Bag.Take(Item.Bullet,1);
            Bag.Take(Item.Powder,1);
            Load=0;
            Shots++;
            Blasts++;
            graceUntil=-1;
            var from=Eye;
            var prey=Sight(out float chance,out _);
            bool hit=prey && luck()<chance;
            float damage=hit?hunt.Damage(hunt.musketDamage,Marksman,luck(),!prey.Faces(from)):0;
            foreach(var p in wild) if((p!=prey || !hit) && Vector3.Distance(p.transform.position,from)<hunt.noise) p.Startle(from);
            if(hit) Struck(prey,damage);
            return true;
        }

        static Vector3 Flatten(Vector3 v) { v.y=0; return v.normalized; }

        Vector3 Landing(Vector3 from,Vector3 way)
        {
            if(Physics.Raycast(from,way,out var hit,AimRange,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) return hit.point;
            var end=from+way*AimRange;
            end.y=0;
            return end;
        }

        Vector3 Eye => player.transform.position+Vector3.up*1.45f+Flatten(AimWay)*.7f;

        // What the weapon points at and how likely it is to hit.
        public Prey Sight(out float chance,out float cover)
        {
            var p=Along(Eye,AimWay,out float d);
            cover=p?Cover(Eye,p):0;
            chance=p?hunt.Chance(Marksman,d,player.velocity.sqrMagnitude>1,cover,Gun):0;
            return p;
        }

        Prey Along(Vector3 from,Vector3 way,out float distance)
        {
            Prey best=null;
            distance=AimRange;
            foreach(var p in wild)
            {
                if(!p.Alive || !p.gameObject.activeSelf) continue;
                var to=p.Heart-from;
                float along=Vector3.Dot(to,way);
                if(along<0 || along>distance) continue;
                float off=(to-way*along).magnitude;
                if(off>p.Girth+hunt.assist || Cover(from,p)<0) continue;
                best=p;
                distance=along;
            }
            return best;
        }

        static bool Open(Vector3 from,Vector3 to)=>!Physics.Linecast(from,to,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        internal static bool Sees(Vector3 from,Prey p)=>Open(from,p.Heart);
        // LOGIC 8.3. Hidden legs are light cover, a body with only the back in sight is heavy cover. Below zero nothing can be seen.
        internal float Cover(Vector3 from,Prey p)
        {
            var up=Vector3.up*p.size;
            if(Open(from,p.Heart)) return Open(from,p.transform.position+up*.22f)?0:hunt.lightCover;
            return Open(from,p.Heart+up*.32f)?hunt.heavyCover:-1;
        }

        void Fly(Vector3 from,Vector3 to,Prey prey,Action landed)
        {
            var a=Instantiate(arrowModel,transform);
            a.Launch(from,to,hunt.arrowSpeed*Stride,prey,landed,luck()<hunt.arrowSurvives);
            if(Link.Current) Link.Current.Shot(from,to);
        }

        void Struck(Prey prey,float damage,Skill with=Skill.Shooting)
        {
            if(!prey.Alive) return;
            Practice(null,with,hunt.hitXp);
            prey.MarkedUntil=Time.time+hunt.helpHunt;
            prey.Wound(damage,true);
            foreach(var p in wild) if(p!=prey && p.wolf && prey.wolf && p.Alive && (p.transform.position-prey.transform.position).sqrMagnitude<144) p.Provoke(true);
            if(prey is Bandit && !prey.Alive) return;
            Report(prey.Alive?$"Влучно  •  {prey.Kind.name}: {Mathf.CeilToInt(prey.Health)}":$"{char.ToUpper(prey.Victim[0])+prey.Victim.Substring(1)} уполювано  •  заберіть здобич");
        }

        public bool Swing(string sender)
        {
            if(!IsServer || sender!=Owner || !hunt || Downed || Airborne || Work || Time.time<nextStrike) return false;
            if(InHand==Item.Count) { if(!Array.Exists(wild,p=>p.Alive && p.gameObject.activeSelf && Vector3.Distance(p.transform.position,player.transform.position)<4)) return false; }
            else if(InHand is not (Item.Axe or Item.Sabre)) return false;
            Swung=InHand;
            nextStrike=Time.time+(Swung==Item.Axe?hunt.axeInterval:Swung==Item.Sabre?hunt.sabreInterval:hunt.fistInterval);
            strikeAt=Time.time+.75f;
            strikeEnd=Mathf.Min(nextStrike-.03f,Time.time+1.05f);
            return true;
        }

        void Land()
        {
            strikeAt=float.PositiveInfinity;
            Prey best=null;
            float reach=2.5f;
            foreach(var p in wild)
            {
                if(!p.Alive || !p.gameObject.activeSelf) continue;
                var to=p.transform.position-player.transform.position;
                to.y=0;
                if(to.magnitude>=reach || Vector3.Dot(to.normalized,player.transform.forward)<.3f) continue;
                best=p;
                reach=to.magnitude;
            }
            if(best && !Parried(best,null)) Struck(best,MeleeDamage(null,Swung==Item.Axe?hunt.axeDamage:Swung==Item.Sabre?hunt.sabreDamage:hunt.fistDamage,!best.Faces(player.transform.position)),Skill.Melee);
        }

        public bool Eat(string sender)
        {
            if(!IsServer || sender!=Owner || !hunt || Downed || InHand!=Item.Food) return false;
            if(Health>=hunt.health) { Report("Ви здорові й ситі"); return false; }
            if(!Bag.Take(Item.Food,1)) return false;
            Health=Mathf.Min(hunt.health,Health+hunt.mealHealth);
            Report("Смачно  •  здоров’я +"+hunt.mealHealth);
            return true;
        }

        public void Harm(float amount,Prey by)
        {
            if(!IsServer || Downed || !(amount>0)) return;
            if(Armoured) amount*=1-hunt.leatherArmour;
            Health=Mathf.Max(0,Health-amount);
            Harmed++;
            lastHarm=Time.time;
            StopWork();
            Drawing=false;
            if(Health>0) return;
            Downed=true;
            DownFor=Rescue=0;
            Report("Вас поранено. Родина вже біжить на допомогу");
            rescuer=null;
            float best=float.PositiveInfinity;
            foreach(var r in family)
            {
                float d=(r.transform.position-player.transform.position).sqrMagnitude;
                if(d>=best || r.State.ActivityMode==NPCActivityMode.Sleeping || r.Brain.Orders.Get(Conclusion.AI.Kind.Situational)!=null) continue;
                best=d;
                rescuer=r;
            }
            if(rescuer && !Command(Owner,rescuer,"Follow")) rescuer=null;
        }

        void Rise(float health,string text)
        {
            Downed=false;
            Health=health;
            lastHarm=Time.time;
            graceUntil=Time.time+hunt.graceSeconds;
            if(rescuer) Command(Owner,rescuer,"Resume");
            rescuer=null;
            SaveSoon();
            Report(text);
        }

        void HuntTick(float dt)
        {
            if(!hunt) return;
            foreach(var p in wild) p.Tick(dt*Stride);
            PackTick();
            RaidTick();
            foreach(var r in family) r.Context.Threat=Foe(r);
            if(Time.time>=strikeAt) Land();
            if(Drawing && (!(Gun || InHand==Item.Bow) || Airborne)) Drawing=false;
            if(Loading)
            {
                Load=Mathf.Min(1,Load+dt/hunt.musketLoad);
                if(Load>=1) Report("Мушкет заряджено");
            }
            if(!Downed)
            {
                if(Time.time-lastHarm>hunt.mendDelay) Health=Mathf.Min(hunt.health,Health+hunt.mendPerSecond*dt);
                return;
            }
            DownFor+=dt;
            bool help=Array.Exists(family,r=>r.State.ActivityMode!=NPCActivityMode.Sleeping && Vector3.Distance(r.transform.position,player.transform.position)<hunt.reviveRange);
            Rescue=help?Rescue+dt:0;
            if(Rescue>=hunt.reviveSeconds) Rise(hunt.reviveHealth,"Вас підняли. Поїжте або перепочиньте");
            else if(DownFor>=hunt.aloneSeconds && !help)
            {
                // Losing the hero for good needs a separate decision of the owner, see LOGIC 8.6.
                player.enabled=false;
                player.transform.position=Pantry.access.position+Vector3.up*.05f;
                player.enabled=true;
                Rise(hunt.reviveHealth,"Вас принесли додому");
            }
        }

        string TakeCarcass(Prey p)
        {
            if(p.Alive) return "Ще живий";
            int arrows=0;
            while(p.Arrows>0 && Bag.Add(Item.Arrow,1)) { p.Arrows--; arrows++; }
            int hides=Bag[p.Kind.loot], food=Bag[p.Kind.second];
            int n=p.TakeLoot(Bag);
            hides=Bag[p.Kind.loot]-hides;
            food=p.Kind.more>0?Bag[p.Kind.second]-food:0;
            if(n>0 && p is not Bandit) HasHunted=true;
            SaveSoon();
            if(n+arrows==0) return "Наплічник повний";
            return (hides>0?$"+{hides}  {Labels.Name(p.Kind.loot)}":"")+(food>0?$"{(hides>0?"  •  ":"")}+{food}  {Labels.Name(p.Kind.second)}":"")+(arrows>0?$"{(n>0?"  •  ":"")}+{arrows}  {Labels.Name(Item.Arrow)}":"");
        }

        internal bool CollectArrow()
        {
            if(Downed || !Bag.Add(Item.Arrow,1)) return false;
            Report("+1  "+Labels.Name(Item.Arrow)+"  •  підібрано");
            return true;
        }

        internal Prey Game(Relative r)
        {
            Prey best=null;
            float near=float.PositiveInfinity;
            var path=new NavMeshPath();
            foreach(var p in wild)
            {
                if(!p.Alive || p.Kind.predator || !p.gameObject.activeSelf || p.Hunter && p.Hunter!=r) continue;
                float d=(p.transform.position-r.transform.position).sqrMagnitude;
                if(d>=near || !r.Agent.isOnNavMesh || !NavMesh.SamplePosition(p.transform.position,out var at,2,NavMesh.AllAreas) ||
                    !r.Agent.CalculatePath(at.position,path) || path.status!=NavMeshPathStatus.PathComplete) continue;
                best=p;
                near=d;
            }
            return best;
        }

        internal void Helped(Relative r,Prey p,float damage)
        {
            if(!p.Alive) return;
            p.Wound(damage,false,r);
            if(!p.Alive && p is not Bandit) Report(r.id+(r.feminine?" здолала ":" здолав ")+p.Victim+"  •  заберіть здобич");
        }

        // A relative spends arrows from the pantry. The game goes straight home, like every other yield.
        internal void Loose(Relative r,Prey p,bool helps=false)
        {
            Store.Take(Item.Arrow,1);
            r.Shots++;
            var from=r.transform.position+Vector3.up*1.4f+r.transform.forward*.6f;
            int skill=LevelOf(r,Skill.Shooting);
            float d=Vector3.Distance(from,p.Heart);
            bool hit=luck()<hunt.Chance(skill,d,false);
            float damage=hunt.Damage(hunt.bowDamage,skill,luck());
            var to=hit?p.Heart:Landing(from,Quaternion.AngleAxis(luck()<.5?-7:7,Vector3.up)*(p.Heart-from).normalized);
            Fly(from,to,hit?p:null,()=>
            {
                if(!hit || !p.Alive) return;
                Practice(r,Skill.Shooting,hunt.hitXp);
                if(helps) { Helped(r,p,damage); return; }
                p.Wound(damage,false);
                if(p.Alive) return;
                int n=p.TakeLoot(Store);
                while(p.Arrows>0 && Store.Add(Item.Arrow,1)) p.Arrows--;
                r.Collected+=n;
                Report(r.id+" • уполював"+(r.feminine?"ла":"")+" кабана, до комори +"+n);
            });
        }
    }

    // Shoots from afar when the pantry has a bow, otherwise runs in with the axe. The kill stays for the hero.
    internal sealed class DefendTarget : IOrderTarget
    {
        readonly HamletServer host;
        readonly Relative actor;
        Prey foe;
        float repath, ready, land=float.PositiveInfinity;
        public Act Action=>Act.Defend;
        public int MinimumAge=>16;
        public bool Interruptible=>true;
        public float Distance=>foe?Vector3.Distance(actor.transform.position,foe.transform.position):float.PositiveInfinity;
        public DefendTarget(HamletServer host,Relative actor) { this.host=host; this.actor=actor; }

        public bool Available(out string reason)
        {
            reason="Небезпека минула";
            foe=host.Foe(actor);
            return foe && actor.Agent.isOnNavMesh;
        }
        public bool Reserve(out string reason) { reason=null; return true; }
        public Progress Approach(out string reason) { reason=null; return Progress.Done; }
        public bool Begin(out string reason)
        {
            reason=null;
            actor.Quarry=foe;
            actor.Defending=true;
            actor.Problem=null;
            ready=Time.time+.5f;
            return true;
        }

        public Progress Poll(out string reason)
        {
            reason="Небезпека минула";
            var agent=actor.Agent;
            if(!agent.isOnNavMesh) return Progress.Failed;
            if(Time.time>=land)
            {
                land=float.PositiveInfinity;
                if(foe && foe.Alive && Distance<3)
                {
                    host.Practice(actor,Skill.Melee,host.hunt.hitXp);
                    if(!host.Parried(foe,actor)) host.Helped(actor,foe,host.MeleeDamage(actor,host.hunt.axeDamage,!foe.Faces(actor.transform.position)));
                }
            }
            if(actor.Striking) return Progress.Running;
            if(!foe || !foe.Alive || !foe.gameObject.activeSelf || host.Foe(actor)!=foe)
            {
                foe=host.Foe(actor);
                if(!foe) return Progress.Done;
                actor.Quarry=foe;
            }
            if(foe is Bandit && (actor.Spirit.Flees || host.Weak(actor))) { KeepAway(); return Progress.Running; }
            bool bow=Distance>4.5f && Distance<host.hunt.relativeRange && host.Store[Item.Bow]>0 && host.Store[Item.Arrow]>0 &&
                HamletServer.Sees(actor.transform.position+Vector3.up*1.4f,foe);
            actor.Melee=!bow;
            if(bow)
            {
                if(agent.hasPath) agent.ResetPath();
                if(!actor.Aiming) { actor.Aiming=true; ready=Mathf.Max(ready,Time.time+.7f); }
                if(Time.time<ready) return Progress.Running;
                ready=Time.time+host.hunt.bowInterval/host.Stride;
                host.Loose(actor,foe,true);
                return Progress.Running;
            }
            actor.Aiming=false;
            if(Distance<2.1f)
            {
                if(agent.hasPath) agent.ResetPath();
                if(Time.time<ready) return Progress.Running;
                ready=Time.time+host.hunt.axeInterval;
                actor.StrikeUntil=Time.time+1.05f;
                land=Time.time+.75f;
                return Progress.Running;
            }
            if(Time.time<repath) return Progress.Running;
            repath=Time.time+.2f;
            agent.isStopped=false;
            if(NavMesh.SamplePosition(foe.transform.position,out var at,2,NavMesh.AllAreas)) agent.SetDestination(at.position);
            return Progress.Running;
        }
        void KeepAway()
        {
            actor.Aiming=actor.Melee=false;
            if(Time.time<repath) return;
            repath=Time.time+.5f;
            var away=actor.transform.position-foe.transform.position;
            away.y=0;
            for(int turn=0;turn<180;turn+=30) for(int side=-1;side<2;side+=2)
            {
                var goal=actor.transform.position+Quaternion.Euler(0,turn*side,0)*away.normalized*5;
                if(!NavMesh.SamplePosition(goal,out var at,1,NavMesh.AllAreas) || !host.hunt.land.Contains(new Vector2(goal.x,goal.z))) continue;
                actor.Agent.isStopped=false;
                actor.Agent.SetDestination(at.position);
                return;
            }
        }
        public void Complete()=>Interrupt();
        public void Interrupt()
        {
            if(actor.Agent && actor.Agent.isOnNavMesh) actor.Agent.ResetPath();
            actor.Quarry=null;
            actor.Aiming=actor.Defending=actor.Melee=false;
            actor.StrikeUntil=0;
            foe=null;
        }
    }

    // Follow the nearest boar, shoot from a distance, repeat until it falls.
    internal sealed class HuntTarget : IOrderTarget
    {
        readonly HamletServer host;
        readonly Relative actor;
        Prey prey;
        double repath, ready;
        public Act Action=>Act.Work;
        public int MinimumAge=>16;
        public bool Interruptible=>true;
        public float Distance=>prey?Vector3.Distance(actor.transform.position,prey.transform.position):float.PositiveInfinity;
        public HuntTarget(HamletServer host,Relative actor) { this.host=host; this.actor=actor; }

        public bool Available(out string reason)
        {
            reason="Немає настрою працювати";
            if(host.Refuses(actor)) return false;
            reason="Покладіть до комори лук і стріли";
            if(!host.hunt || host.Store[Item.Bow]==0 || host.Store[Item.Arrow]==0) return false;
            reason="Поблизу немає звірини";
            prey=host.Game(actor);
            return prey;
        }
        public bool Reserve(out string reason)
        {
            reason="Звір утік";
            if(!prey || !prey.Alive || prey.Hunter && prey.Hunter!=actor) return false;
            prey.Hunter=actor;
            return true;
        }
        public Progress Approach(out string reason) { reason=null; return Progress.Done; }
        public bool Begin(out string reason)
        {
            reason="Звір утік";
            if(!prey || prey.Hunter!=actor) return false;
            actor.Quarry=prey;
            actor.Problem=null;
            return true;
        }

        public Progress Poll(out string reason)
        {
            reason="Полювання перервано";
            var agent=actor.Agent;
            if(!prey || !agent.isOnNavMesh) return Progress.Failed;
            if(!prey.Alive) return Progress.Done;
            if(host.Store[Item.Arrow]==0) { reason="Закінчилися стріли"; return Progress.Failed; }
            double second=host.gameSecondsPerSecond*host.Speed;
            bool close=Distance<host.hunt.relativeRange && HamletServer.Sees(actor.transform.position+Vector3.up*1.4f,prey);
            if(!close)
            {
                actor.Aiming=false;
                ready=host.Seconds+second*.9;
                if(host.Seconds<repath) return Progress.Running;
                repath=host.Seconds+second*.5;
                agent.isStopped=false;
                if(NavMesh.SamplePosition(prey.transform.position,out var at,2,NavMesh.AllAreas)) agent.SetDestination(at.position);
                return Progress.Running;
            }
            if(agent.hasPath) agent.ResetPath();
            actor.Aiming=true;
            if(host.Seconds<ready) return Progress.Running;
            ready=host.Seconds+second*host.hunt.bowInterval/host.Stride;
            host.Loose(actor,prey);
            return Progress.Running;
        }
        public void Complete()=>Interrupt();
        public void Interrupt()
        {
            if(actor.Agent && actor.Agent.isOnNavMesh) actor.Agent.ResetPath();
            if(prey && prey.Hunter==actor) prey.Hunter=null;
            actor.Quarry=null;
            actor.Aiming=false;
            prey=null;
        }
    }
}
