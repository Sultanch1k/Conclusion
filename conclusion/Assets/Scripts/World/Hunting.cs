using System;
using System.Collections.Generic;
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
        [Tooltip("The same for the settlement")] public Rect village;
        [Tooltip("And for the camp of the army")] public Rect camp;
        // The players of this world: the hero first, then the guests.
        internal readonly List<Fighter> Fighters=new();
        Fighter self1;
        public Fighter Hero=>self1??=new Fighter(this);
        internal Worker HeroSkills=>hero;
        public float Health { get=>Hero.Health; private set=>Hero.Health=value; }
        public float HealthShare => hunt?Health/hunt.health:1;
        public int Harmed=>Hero.Harmed;
        public bool Drawing { get=>Hero.Drawing; private set=>Hero.Drawing=value; }
        public float DrawShare=>Hero.DrawShare;
        public Vector3 AimWay=>Hero.AimWay;
        public float AimRange=>Hero.AimRange;
        public float Load=>Hero.Load;
        public bool Loading=>Hero.Loading;
        public int Blasts=>Hero.Blasts;
        public Item Swung=>Hero.Swung;
        public bool Armoured=>Hero.Armoured;
        public bool Striking=>Hero.Striking;
        public int Shots=>Hero.Shots;
        public int Marksman => LevelOf(null,Skill.Shooting);
        public float NextShot => Mathf.Max(0,Hero.nextShot-Time.time);
        public bool HasHunted { get; private set; }
        internal Func<double> luck=new System.Random(1648).NextDouble;

        internal Fighter FighterAt(Transform t)=>Fighters.Find(f=>!f.Gone && f.At==t);
        // The word goes to the one it is about.
        internal void Say(Fighter f,string text) { if(!f.Gone) Say(f.guest,text); }
        internal void Tell(string text)
        {
            foreach(var f in Fighters) Say(f,text);
            if(!Hosted) Report(text);
        }
        internal int Level(Fighter f,Skill s)=>farm.Level(f.Skills.xp[(int)s]);
        // Where everybody stands is the same for all animals of one frame.
        readonly List<(Fighter f,Vector2 place,float away)> mustered=new();
        int musteredAt=-1;
        void Muster()
        {
            if(musteredAt==Time.frameCount && mustered.Count==Fighters.Count) return;
            musteredAt=Time.frameCount;
            mustered.Clear();
            foreach(var f in Fighters) { var p=f.Place; mustered.Add((f,new Vector2(p.x,p.z),f.Spared || InYard(p)?1000:0)); }
        }
        // Whom an animal has in mind. It does not jump from one person to another at every step.
        internal Fighter Mark(Vector3 at,Fighter keep)
        {
            Fighter best=Hero;
            float near=float.PositiveInfinity;
            Muster();
            var from=new Vector2(at.x,at.z);
            foreach(var (f,place,away) in mustered)
            {
                float d=Vector2.Distance(from,place)*(f==keep?.7f:1)+away;
                if(d>=near) continue;
                best=f;
                near=d;
            }
            return best;
        }

        int packAt=-1;
        float packMove, packQuiet;
        bool howled;

        // The pack goes around the yard. It comes for a hero who stays in the forest and keeps away after a fight.
        void PackTick()
        {
            var trail=hunt.trail;
            var lead=Array.Find(wild,p=>p.wolf && p.herd==0 && p.Alive && p.gameObject.activeSelf);
            if(!lead || trail.Length<3) return;
            static float Off(Vector2 a,Vector3 b)=>Vector2.Distance(a,new Vector2(b.x,b.z));
            // The nearest of those who walk in the forest.
            Fighter prey=null;
            foreach(var f in Fighters) if(!f.Spared && !InYard(f.Place) && (prey==null || Off(new Vector2(f.Place.x,f.Place.z),lead.transform.position)<Off(new Vector2(prey.Place.x,prey.Place.z),lead.transform.position))) prey=f;
            var man=prey?.Place ?? default;
            if(Array.Exists(wild,p=>p.wolf && p.herd==0 && p.Mood is Mood.Chase or Mood.Attack)) { packQuiet=Time.time+hunt.packRest; howled=false; }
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
            if(prey==null) packAt=luck()<.5?next:back;
            else
            {
                int near=Off(trail[next],man)<Off(trail[back],man)?next:back;
                if(quiet) packAt=near==next?back:next;
                else if(Off(trail[near],man)<Off(trail[packAt],man)) packAt=near;
                if(!quiet && !howled && Off(trail[packAt],man)<26)
                {
                    howled=true;
                    lead.Howls++;
                    Say(prey,"Десь поруч виють вовки");
                }
            }
            SettlePack();
        }
        void SettlePack()
        {
            int i=0;
            foreach(var p in wild) if(p.wolf && p.herd==0 && p.Alive) p.Settle(new Vector3(hunt.trail[packAt].x,0,hunt.trail[packAt].y)+Vector3.right*(i++%2==0?1.2f:-1.2f));
        }

        // The animal a relative should help with. Anyone awake nearby answers an attack, a companion also joins the hunt.
        internal Prey Foe(Relative r)
        {
            if(!hunt || r.Plight.Down || !Raiding && Fighters.TrueForAll(f=>f.Helpless) || r.State.ActivityMode==NPCActivityMode.Sleeping) return null;
            // Whoever goes to the wounded fights only when a robber stands over them.
            if(Charge(r) is {} wounded && !Peril(wounded)) return null;
            var act=r.Brain.Orders.Get(Conclusion.AI.Kind.Situational)?.Target.Action;
            if(act==Act.Retreat) return null;
            Prey best=null;
            float near=HelpRange(r);
            if(Raiding)
            {
                near*=Raids.alarm;
                // Those who work far from their homestead run back when it is robbed.
                if(r.Lot>=0 && r.Lot==RaidLot && near>0) near=Homes.workRange+Raids.afar;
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
                if(p is Trooper || !p.Alive || !p.gameObject.activeSelf || !(Time.time<p.TroubleUntil || act==Act.Escort && Time.time<p.MarkedUntil)) continue;
                float d=Vector3.Distance(p.transform.position,r.transform.position);
                if(d>=near || !Fighters.Exists(f=>Vector3.Distance(p.transform.position,f.Place)<=hunt.helpLeash)) continue;
                best=p;
                near=d;
            }
            return best;
        }

        internal bool Night { get { double h=(Seconds/3600+8)%24; return h<5 || h>=21; } }
        // Keeps wild animals in step with relatives when the calendar runs faster.
        internal float Stride => Mathf.Clamp(Mathf.Sqrt(Speed/farm.normal),1,2);
        public bool InYard(Vector3 p) => InHaven(new Vector2(p.x,p.z)) || yard.Contains(new Vector2(p.x,p.z)) || village.Contains(new Vector2(p.x,p.z)) || camp.Contains(new Vector2(p.x,p.z)) || town.Contains(new Vector2(p.x,p.z));

        void InitHunt()
        {
            Fighters.Clear();
            Fighters.Add(Hero);
            if(!hunt) return;
            Health=hunt.health;
            Store.Add(Item.Bow,hunt.pantryBows);
            Store.Add(Item.Arrow,hunt.pantryArrows);
            for(int i=0;i<wild.Length;i++) wild[i].Spawn(this,2648+i);
            InitRaids();
            InitWar();
            InitLairs();
        }

        // Orders of the player at this computer. In somebody else's world they are shown at once and decided over there.
        bool Commands(string sender)=>Active && sender==Owner && hunt;
        Link Away=>Visiting?Link.Current:null;
        public bool Draw(string sender,bool on)
        {
            if(!Commands(sender)) return false;
            bool was=Drawing, done=Draw(Hero,on);
            if(Away && Drawing!=was) Away.AskDraw(on);
            return done;
        }
        public void Aim(string sender,Vector3 way)
        {
            if(Commands(sender) && Sound(way)) Hero.AimWay=way.normalized;
        }
        public bool Release(string sender)
        {
            if(!Commands(sender) || !Drawing) return false;
            if(!Away) return Release(Hero);
            bool ready=DrawShare>=1;
            Drawing=false;
            if(!ready) { Away.AskDraw(false); return false; }
            Away.AskRelease(AimWay);
            // The bang and the pause are ours, the arrow comes from the host.
            Hero.Shots++;
            if(Hero.Gun) { Hero.Blasts++; Hero.Load=0; } else Hero.nextShot=Time.time+hunt.bowInterval-hunt.draw;
            return true;
        }
        public bool Swing(string sender)
        {
            if(!Commands(sender) || !Swing(Hero)) return false;
            if(!Away) return true;
            Hero.strikeAt=float.PositiveInfinity;
            Away.AskSwing();
            return true;
        }
        public bool Eat(string sender)
        {
            if(!Commands(sender)) return false;
            if(!Away) return Eat(Hero);
            if(Helpless || !Meals.Is(InHand)) return false;
            Away.AskEat();
            return true;
        }
        public bool Wear(string sender,bool on)
        {
            if(!Commands(sender) || Helpless || on && Bag[Item.Armour]==0) return false;
            if(!Away) return Wear(Hero,on);
            Away.AskWear(on);
            return true;
        }

        internal static bool Sound(Vector3 way)=>way.sqrMagnitude>.001f && !float.IsInfinity(way.sqrMagnitude);
        internal bool Wear(Fighter f,bool on)
        {
            if(f.Helpless || on && f.Bag[Item.Armour]==0) return false;
            f.wears=on;
            SaveSoon();
            return true;
        }

        void Quiet(Fighter f)
        {
            if(f.guest is null) { StopWork(); nursing=null; } else { Halt(f.guest); f.guest.Nursing=null; }
            StandUp(f);
        }

        internal bool Draw(Fighter f,bool on)
        {
            if(!on) { f.Drawing=false; return true; }
            if(f.Drawing) return true;
            if(f.Helpless || f.Airborne || !(f.Gun || f.InHand==Item.Bow) || Time.time<f.nextShot-f.Spare) return false;
            if(f.Gun && !f.Armed) { Say(f,"Для пострілу потрібні куля й порох у наплічнику"); return false; }
            if(f.Gun && f.Load<1-f.Spare*.2f) { Say(f,"Мушкет ще заряджається"); return false; }
            if(!f.Gun && f.Bag[Item.Arrow]==0) { Say(f,"Немає стріл. Зробіть їх руками або на верстаті (C)"); return false; }
            Quiet(f);
            f.Drawing=true;
            f.drawStart=Time.time;
            return true;
        }

        // The arrow obeys LOGIC 8.3: the aim picks the animal, skill, distance and movement decide the hit.
        internal bool Release(Fighter f)
        {
            if(!f.Drawing) return false;
            bool ready=f.DrawShare>=1-f.Spare*1.5f;
            f.Drawing=false;
            if(ready && f.Gun) return Blast(f);
            if(!ready || f.InHand!=Item.Bow || !f.Bag.Take(Item.Arrow,1)) return false;
            f.nextShot=Time.time+hunt.bowInterval-hunt.draw;
            f.Shots++;
            f.graceUntil=-1;
            var from=f.Eye;
            var prey=Sight(f,out float chance,out _);
            float distance=prey?Vector3.Distance(from,prey.Heart):0;
            if(prey && luck()<chance)
            {
                float damage=hunt.Damage(hunt.bowDamage,Level(f,Skill.Shooting),luck(),!prey.Faces(from))*Trained(f);
                Fly(from,prey.Heart,prey,()=>Struck(f,prey,damage));
                return true;
            }
            var way=f.AimWay;
            if(!prey)
            {
                var end=Lob(from,way*hunt.arrowSpeed,out float air);
                Fly(from,end,null,null,air);
                return true;
            }
            way=Quaternion.AngleAxis(Mathf.Atan2(prey.size*.8f,distance)*Mathf.Rad2Deg*(luck()<.5?-1:1),Vector3.up)*way;
            Fly(from,Landing(from,way,f.AimRange),null,()=>{ if(prey) prey.Provoke(false,f); });
            return true;
        }

        // One loud shot. The bullet arrives at once, everything around hears it.
        bool Blast(Fighter f)
        {
            if(!f.Armed || f.Load<1-f.Spare*.2f) return false;
            f.Bag.Take(Item.Bullet,1);
            f.Bag.Take(Item.Powder,1);
            f.Load=0;
            f.Shots++;
            f.Blasts++;
            f.graceUntil=-1;
            var from=f.Eye;
            var prey=Sight(f,out float chance,out _);
            bool hit=prey && luck()<chance;
            float damage=hit?hunt.Damage(hunt.musketDamage,Level(f,Skill.Shooting),luck(),!prey.Faces(from))*Trained(f):0;
            foreach(var p in wild) if((p!=prey || !hit) && Vector3.Distance(p.transform.position,from)<hunt.noise) p.Startle(from);
            if(hit) Struck(f,prey,damage);
            return true;
        }

        internal static Vector3 Flatten(Vector3 v) { v.y=0; return v.normalized; }

        // Where an arrow comes down when nothing is in its way sooner, and how long it flies.
        static Vector3 Lob(Vector3 from,Vector3 speed,out float air)
        {
            const float step=.04f;
            var at=from;
            for(air=0;air<12;)
            {
                air+=step;
                var next=from+speed*air+Vector3.down*(ArrowFlight.Weight*air*air/2);
                if(Physics.Linecast(at,next,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) { air-=step*(1-hit.distance/Vector3.Distance(at,next)); return hit.point; }
                if(next.y<=0) { air-=step*Mathf.Clamp01(-next.y/Mathf.Max(.001f,at.y-next.y)); next.y=0; return next; }
                at=next;
            }
            return at;
        }

        Vector3 Landing(Vector3 from,Vector3 way,float range)
        {
            if(Physics.Raycast(from,way,out var hit,range,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) return hit.point;
            var end=from+way*range;
            end.y=0;
            return end;
        }

        // What the weapon points at and how likely it is to hit.
        public Prey Sight(out float chance,out float cover)=>Sight(Hero,out chance,out cover);
        internal Prey Sight(Fighter f,out float chance,out float cover)
        {
            var eye=f.Eye;
            var p=Along(f,eye,f.AimWay,f.AimRange,out float d);
            cover=p?Cover(eye,p):0;
            chance=p?hunt.Chance(Level(f,Skill.Shooting),d,f.Body.velocity.sqrMagnitude>1,cover,f.Gun):0;
            return p;
        }

        Prey Along(Fighter f,Vector3 from,Vector3 way,float range,out float distance)
        {
            Prey best=null;
            distance=range;
            foreach(var p in wild)
            {
                if(!p.Alive || !p.gameObject.activeSelf || !MayStrike(f,p)) continue;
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

        void Fly(Vector3 from,Vector3 to,Prey prey,Action landed,float air=0)
        {
            var a=Instantiate(arrowModel,transform);
            a.Launch(from,to,hunt.arrowSpeed*Stride,prey,landed,luck()<hunt.arrowSurvives,++flown,air);
            if(Link.Current) Link.Current.Shot(flown,from,to,prey?Array.IndexOf(wild,prey):-1,a.Whole,air);
        }

        int flown;
        void Struck(Fighter f,Prey prey,float damage,Skill with=Skill.Shooting)
        {
            if(!prey.Alive) return;
            Angered(f,prey);
            Train(f,with,hunt.hitXp);
            prey.MarkedUntil=Time.time+hunt.helpHunt;
            prey.Wound(damage,f);
            foreach(var p in wild) if(p!=prey && p.wolf && prey.wolf && p.Alive && (p.transform.position-prey.transform.position).sqrMagnitude<144) p.Provoke(true,f);
            if(prey is Trooper and not Rover && !prey.Alive) { Say(f,"Вояк більше не б’ється"); return; }
            if(prey is Bandit && !prey.Alive) return;
            Say(f,prey.Alive?$"Влучно  •  {prey.Kind.name}: {Mathf.CeilToInt(prey.Health)}":$"{char.ToUpper(prey.Victim[0])+prey.Victim.Substring(1)} уполювано  •  заберіть здобич");
        }

        internal bool Swing(Fighter f)
        {
            if(f.Helpless || f.Airborne || f.Work || Time.time<f.nextStrike-f.Spare) return false;
            if(f.InHand==Item.Count) { if(!Array.Exists(wild,p=>p.Alive && p.gameObject.activeSelf && MayStrike(f,p) && Vector3.Distance(p.transform.position,f.Place)<4)) return false; }
            else if(f.InHand!=Item.Sabre && !Gear.Heavy(f.InHand)) return false;
            Quiet(f);
            f.foe=null;
            float near=3.2f;
            foreach(var p in wild)
            {
                float d=Vector3.Distance(p.transform.position,f.Place);
                if(!p.Alive || !p.gameObject.activeSelf || d>=near || !MayStrike(f,p)) continue;
                near=d;
                f.foe=p;
            }
            f.Swung=f.InHand;
            f.nextStrike=Time.time+(Gear.Heavy(f.Swung)?hunt.axeInterval:f.Swung==Item.Sabre?hunt.sabreInterval:hunt.fistInterval);
            f.strikeAt=Time.time+hunt.strikeLand;
            f.strikeEnd=Mathf.Min(f.nextStrike-.06f,Time.time+hunt.strikeTime);
            f.Strikes++;
            return true;
        }

        void Land(Fighter f)
        {
            f.strikeAt=float.PositiveInfinity;
            if(f.Helpless) return;
            Prey best=null;
            float reach=2.5f;
            foreach(var p in wild)
            {
                if(!p.Alive || !p.gameObject.activeSelf || !MayStrike(f,p)) continue;
                var to=p.transform.position-f.Place;
                to.y=0;
                if(to.magnitude>=reach || Vector3.Dot(to.normalized,f.At.forward)<.3f) continue;
                best=p;
                reach=to.magnitude;
            }
            if(!best) return;
            if(Parries(best,Level(f,Skill.Melee))) { Say(f,best is Trooper and not Rover?"Вояк відбив удар":best is Bandit {chief:true}?"Ватажок відбив удар":"Розбійник відбив удар"); return; }
            float weapon=Gear.Heavy(f.Swung)?hunt.axeDamage*(Gear.Steel(f.Swung)?Tools.blow:1):f.Swung==Item.Sabre?hunt.sabreDamage:hunt.fistDamage;
            Struck(f,best,hunt.Damage(weapon,Level(f,Skill.Melee),luck(),!best.Faces(f.Place))*Trained(f),Skill.Melee);
        }

        internal bool Eat(Fighter f)
        {
            if(f.Helpless || !Meals.Is(f.InHand)) return false;
            return Eat(f,f.InHand);
        }
        // From the hand or straight out of the backpack.
        internal bool Eat(Fighter f,Item what)
        {
            var dish=Meals.Of(what);
            if(f.Helpless || dish==null) return false;
            if(f.Health>=hunt.health && f.Satiety>=95) { Say(f,"Ви здорові й ситі"); return false; }
            if(!f.Bag.Take(what,1)) return false;
            f.Health=Mathf.Min(hunt.health,f.Health+Mathf.Max(hunt.mealHealth,dish.heals));
            Feed(f,what==Item.Food?Hunger.bread:dish.sates);
            if(dish.hearty) f.Full=Mathf.Max(f.Full,Rest.full);
            Say(f,$"{(dish.hearty?"Наїлися досхочу, праця йде жвавіше":"Смачно")}  •  ситість {Mathf.RoundToInt(f.Satiety)} зі 100");
            SaveSoon();
            return true;
        }

        public void Harm(float amount,Prey by) { if(IsServer) Harm(Hero,amount); }
        internal void Harm(Visitor v,float amount) { if(IsServer) Harm(v.Fighter,amount); }
        internal void Harm(Fighter f,float amount)
        {
            if(f.Gone || f.Helpless || !(amount>0)) return;
            if(f.Armoured)
            {
                // What the leather takes upon itself is torn out of it.
                float soaked=amount*hunt.leatherArmour;
                amount-=soaked;
                f.ArmourLeft-=soaked/hunt.armourStrength;
                if(f.ArmourLeft<=0) { Ruin(f); Say(f,"Броня зламалася"); }
            }
            f.Health=Mathf.Max(0,f.Health-amount);
            f.Harmed++;
            f.lastHarm=Time.time;
            Quiet(f);
            f.Drawing=false;
            if(f.Health<=0) Fall(f.Plight);
        }
        // Broken armour is gone for good.
        void Ruin(Fighter f)
        {
            f.Bag.Take(Item.Armour,1);
            f.wears=false;
            f.ArmourLeft=1;
        }

        // The same on both sides of the wire: what the hands are busy with.
        void Handle(Fighter f,float dt)
        {
            if(f.Drawing && (!(f.Gun || f.InHand==Item.Bow) || f.Airborne || f.Helpless)) f.Drawing=false;
            if(!f.Loading) return;
            f.Load=Mathf.Min(1,f.Load+dt/hunt.musketLoad);
            if(f.Load>=1 && f.guest is null) Report("Мушкет заряджено");
        }

        void HuntTick(float dt)
        {
            if(!hunt) return;
            foreach(var p in wild) p.Tick(dt*Stride);
            PackTick();
            HerdTick();
            RaidTick();
            WarTick(dt);
            LairTick(dt);
            FirmTick();
            RhythmTick();
            AngleTick(dt);
            {
                // Many relatives look around in turn, everybody ten times a second.
                int share=family.Length>40?4:1;
                for(int i=Time.frameCount%share;i<family.Length;i+=share) family[i].Context.Threat=Foe(family[i]);
            }
            foreach(var f in Fighters)
            {
                if(Time.time>=f.strikeAt) Land(f);
                Handle(f,dt);
                DigTick(f,dt);
                RestTick(f,dt);
                if(!f.Helpless && Time.time-f.lastHarm>hunt.mendDelay) f.Health=Mathf.Min(hunt.health,f.Health+hunt.mendPerSecond*(float)Mending(f)*dt);
            }
            NightTick();
            LifeTick(dt);
            ListenTick();
        }

        string TakeCarcass(Fighter f,Prey p)
        {
            if(p is King k && k.Alive) return Audience(f,k);
            if(p is Trooper t && t is not Rover && t.side==Flag(f)) return Raise(f,t);
            if(p.Alive) return "Ще живий";
            var bag=f.Bag;
            int arrows=0;
            while(p.Arrows>0 && bag.Add(Item.Arrow,1)) { p.Arrows--; arrows++; }
            int hides=bag[p.Kind.loot], food=bag[p.Kind.second];
            int n=p.TakeLoot(bag);
            hides=bag[p.Kind.loot]-hides;
            food=p.Kind.more>0?bag[p.Kind.second]-food:0;
            if(n>0 && p is not Bandit && f==Hero) HasHunted=true;
            SaveSoon();
            if(n+arrows==0) return "Наплічник повний";
            return (hides>0?$"+{hides}  {Labels.Name(p.Kind.loot)}":"")+(food>0?$"{(hides>0?"  •  ":"")}+{food}  {Labels.Name(p.Kind.second)}":"")+(arrows>0?$"{(n>0?"  •  ":"")}+{arrows}  {Labels.Name(Item.Arrow)}":"");
        }

        internal bool CollectArrow(Vector3 at,int number)
        {
            foreach(var f in Fighters)
            {
                var d=at-f.Place;
                d.y=0;
                if(d.sqrMagnitude>=1.7f || f.Helpless || !f.Bag.Add(Item.Arrow,1)) continue;
                Say(f,"+1  "+Labels.Name(Item.Arrow)+"  •  підібрано");
                if(Link.Current) Link.Current.Picked(number);
                return true;
            }
            return false;
        }

        internal Prey Game(Relative r)
        {
            if(!r.Agent.isOnNavMesh) return null;
            game.Clear();
            foreach(var p in wild)
                if(p.Alive && !p.Kind.predator && p.gameObject.activeSelf && (!p.Hunter || p.Hunter==r) && FromHome(r,p)<hunt.herds.reach)
                    game.Add((Vector3.Distance(p.transform.position,r.transform.position)+FromHome(r,p)*.4f,p));
            game.Sort((a,b)=>a.far.CompareTo(b.far));
            // Long ways are dear to look for, so the first one that leads there is enough.
            var path=new NavMeshPath();
            for(int i=0;i<game.Count && i<8;i++)
                if(NavMesh.SamplePosition(game[i].prey.transform.position,out var at,2,NavMesh.AllAreas) && r.Agent.CalculatePath(at.position,path) && path.status==NavMeshPathStatus.PathComplete) return game[i].prey;
            return null;
        }
        readonly List<(float far,Prey prey)> game=new();
        internal float FromHome(Relative r,Prey p)
        {
            var home=Hearth(r.Lot);
            return home?Vector3.Distance(p.transform.position,home.access.position):0;
        }

        internal void Helped(Relative r,Prey p,float damage)
        {
            if(!p.Alive) return;
            p.Wound(damage,null,r);
            if(!p.Alive && p is not Bandit) Herald(r.Lot,r.Name+(r.feminine?" здолала ":" здолав ")+p.Victim+"  •  заберіть здобич");
        }

        // A relative spends arrows from the pantry. The game goes straight home, like every other yield.
        internal void Loose(Relative r,Prey p,bool helps=false)
        {
            var store=StoreOf(r.Lot);
            store.Take(Item.Arrow,1);
            r.Shots++;
            var from=r.transform.position+Vector3.up*1.4f+r.transform.forward*.6f;
            int skill=LevelOf(r,Skill.Shooting);
            float d=Vector3.Distance(from,p.Heart);
            bool hit=luck()<hunt.Chance(skill,d,false);
            float damage=hunt.Damage(hunt.bowDamage,skill,luck());
            var to=hit?p.Heart:Landing(from,Quaternion.AngleAxis(luck()<.5?-7:7,Vector3.up)*(p.Heart-from).normalized,hunt.range);
            Fly(from,to,hit?p:null,()=>
            {
                if(!hit || !p.Alive) return;
                Practice(r,Skill.Shooting,hunt.hitXp);
                if(helps) { Helped(r,p,damage); return; }
                p.Hands.Add(r.Household);
                p.Wound(damage,null);
                if(p.Alive) return;
                int n=p.TakeLoot(store);
                while(p.Arrows>0 && store.Add(Item.Arrow,1)) p.Arrows--;
                r.Collected+=n;
                Herald(r.Lot,r.Name+" • уполював"+(r.feminine?"ла":"")+" "+p.Victim+", до "+(r.Lot<0?"комори":"скрині")+" +"+n);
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
            if(foe is Bandit thief && host.Awaits(actor,thief)) { Gather(); return Progress.Running; }
            bool bow=Distance>4.5f && Distance<host.hunt.relativeRange && host.StoreOf(actor.Lot)[Item.Bow]>0 && host.StoreOf(actor.Lot)[Item.Arrow]>0 &&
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
                actor.StrikeUntil=Time.time+host.hunt.strikeTime;
                actor.Strikes++;
                land=Time.time+host.hunt.strikeLand;
                return Progress.Running;
            }
            if(Time.time<repath) return Progress.Running;
            repath=Time.time+.2f;
            agent.isStopped=false;
            if(NavMesh.SamplePosition(foe.transform.position,out var at,2,NavMesh.AllAreas)) agent.SetDestination(at.position);
            return Progress.Running;
        }
        // Beside the chest, with the face to the danger.
        void Gather()
        {
            actor.Aiming=actor.Melee=false;
            var post=host.Hearth(actor.Lot).access.position;
            var way=foe.transform.position-post;
            way.y=0;
            post+=way.normalized*2+Vector3.Cross(Vector3.up,way.normalized)*(actor.feminine?1.2f:-1.2f);
            var agent=actor.Agent;
            if(Vector3.Distance(actor.transform.position,post)<1.5f)
            {
                if(agent.hasPath) agent.ResetPath();
                actor.transform.rotation=Quaternion.RotateTowards(actor.transform.rotation,Quaternion.LookRotation(way),360*Time.deltaTime);
                return;
            }
            if(Time.time<repath) return;
            repath=Time.time+.4f;
            agent.isStopped=false;
            if(NavMesh.SamplePosition(post,out var at,3,NavMesh.AllAreas)) agent.SetDestination(at.position);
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
                if(!NavMesh.SamplePosition(goal,out var at,1,NavMesh.AllAreas) || actor.Lot<0 && !host.hunt.land.Contains(new Vector2(goal.x,goal.z))) continue;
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
            var store=host.StoreOf(actor.Lot);
            reason=actor.Lot<0?"Покладіть до комори лук і стріли":"Покладіть до скрині лук і стріли";
            if(!host.hunt || store[Item.Bow]==0 || store[Item.Arrow]==0) return false;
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
            // Nobody runs after an animal to the end of the world.
            if(host.FromHome(actor,prey)>host.hunt.herds.reach*1.4f) { reason="Звір утік"; return Progress.Failed; }
            if(host.StoreOf(actor.Lot)[Item.Arrow]==0) { reason="Закінчилися стріли"; return Progress.Failed; }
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
