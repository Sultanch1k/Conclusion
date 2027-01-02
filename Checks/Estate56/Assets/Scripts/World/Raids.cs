using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    [Serializable]
    public sealed class RaidRules
    {
        [Header("LOGIC 16: a chance of 10% a day after the first three days")]
        public int firstDay=3;
        public float chance=.1f;
        [Header("Ours")]
        [Tooltip("Added for every quiet day, so that a raid does not hide for weeks")] public float growth=.1f;
        [Tooltip("Days of peace after a raid")] public int rest=3;
        public float hourFrom=9, hourTo=18;
        public int size=2;
        [Tooltip("One more robber after this many raids")] public int growsAfter=1;
        [Tooltip("Where they come from and run to")] public Vector2[] roads={new(-24,2),new(24,1),new(-3,23),new(3,-24)};
        [Tooltip("Game hours between the choice of the day and the raid on a homestead")] public float warning=1;
        public float notice=9, bowRange=15, pace=2f, stealSeconds=1.6f, staySeconds=16, leaveSeconds=40, bodyHours=1.5f;
        [Header("Homesteads of the players")]
        [Tooltip("How far from the chest a band appears, metres")] public float afar=45;
        [Tooltip("The family waits at the chest until they are this near to it, metres")] public float meet=17;
        [Tooltip("Nobody sees them step out of the air, metres")] public float unseen=28;
        [Tooltip("The alarm is heard this many times farther than a fight with an animal")] public float alarm=1.8f;
        public int sack=12, grab=2;
        public int skill=1;
        [Header("Stronger bands, the numbers are ours")]
        [Tooltip("How far the men of a band can grow")] public int grades=4;
        [Tooltip("For every grade: health, coins, heart, haste between the blows, load")] public float tougher=.2f, heart=6, quicker=.2f;
        public int richer=6, greed=5;
        [Tooltip("The leader comes from this grade on")] public int chiefFrom=2, chiefSkill=2;
        public float chiefHealth=1.7f, chiefBlow=1.25f;
        public Item[] wanted={Item.Food,Item.Hide,Item.Leather,Item.Ingot,Item.Grain,Item.Board,Item.Arrow,Item.Wood};
        [Header("LOGIC 8.3 for close combat, the base is ours")]
        public float meleeBase=70, meleeSkill=6;
    }

    [Serializable] public sealed class RaidData { public int day=-1, last=-100, quiet, seen; public double at=-1; }

    // Robbers come for the pantry, not for blood. A fallen hero is left alone.
    // Every household has its own quiet days and its own raids. There is one band in the country, so the others wait for it.
    public sealed partial class HamletServer
    {
        RaidRules Raids=>hunt.raid;
        Bandit[] robbers=Array.Empty<Bandit>();
        RaidData raid=new();
        public bool Raiding { get; private set; }
        // Whose store they are after, -1 is the old yard.
        public int RaidLot { get; private set; }=-1;
        public bool RaidOn(int lot)=>Raiding && RaidLot==lot;
        string Larder=>RaidLot<0?"комора":"скриня";
        public int RaidsSeen=>raid.seen;
        public int Alarms { get; private set; }
        int fallen, lost;

        // The leader stands last. He is not one of the usual number.
        void InitRaids()
        {
            robbers=Array.ConvertAll(Array.FindAll(wild,p=>p is Bandit and not Trooper),p=>(Bandit)p);
            Array.Sort(Array.ConvertAll(robbers,b=>b.chief?robbers.Length:Array.IndexOf(robbers,b)),robbers);
        }
        Bandit Ataman=>robbers.Length>0 && robbers[^1].chief?robbers[^1]:null;
        int Plain=>robbers.Length-(Ataman?1:0);
        // Every second visit brings better men, and so does a better house.
        internal int GradeOf(int lot) { var d=lot<0?raid:EstateAt(lot)?.Raid; return d==null?0:Mathf.Clamp(d.seen/2+Mathf.Max(0,HouseLevel(lot)-1)-(Enjoys(StateAt(lot),Outlay.Watch)?Fisc.easier:0),0,Raids.grades); }

        void RaidTick()
        {
            foreach(var r in family) r.Spirit.Tick(Time.deltaTime,hunt.morale);
            if(robbers.Length==0) return;
            if(Raiding)
            {
                if(!Array.Exists(robbers,b=>b.gameObject.activeSelf && b.Alive)) EndRaid();
                return;
            }
            LairTick();
            if(Lurking) return;
            Foresee(-1,raid);
            foreach(var e in estates) if(!Raiding && !Lands.IsRoom(e.Lot)) Foresee(e.Lot,e.Raid);
        }
        void Foresee(int lot,RaidData d)
        {
            string whose=HouseholdOf(lot);
            var master=whose==Owner?Hosted?Hero:null:Visitors.Find(v=>v.Key==whose)?.Fighter;
            // While the master of a homestead is away, nobody robs it. The old yard has peace too when the host lives elsewhere.
            if(lot<0?Hosted && HomeLot>=0:master==null) { d.at=-1; return; }
            if(Days!=d.day)
            {
                d.day=Days;
                if(Days>=Raids.firstDay && Days-d.last>Raids.rest && d.at<0)
                {
                    // The same world and day always give the same answer.
                    var dice=new System.Random(unchecked(worldSeed*17+Days*7907+(lot+1)*104729));
                    if(dice.NextDouble()<(Raids.chance+Raids.growth*d.quiet)*Boldness(lot))
                        d.at=Days*86400d-8*3600+(Raids.hourFrom+dice.NextDouble()*(Raids.hourTo-Raids.hourFrom))*3600;
                    else d.quiet++;
                    // Whoever has just come into the game is not met by a band at the gate.
                    if(lot>=0 && d.at>=0 && d.at<Seconds+Raids.warning*3600) { d.at=-1; d.quiet++; }
                }
            }
            if(d.at>=0 && Seconds>=d.at && Guarded(Place(lot))) { Repel(lot,d); return; }
            if(d.at>=0 && Seconds>=d.at && !(master?.Helpless ?? false)) StartRaid(Raids.size+d.seen/Mathf.Max(1,Raids.growsAfter),-1,lot);
        }

        // For looking at a raid in the editor without waiting for the fourth day.
        [ContextMenu("Raid now (Play Mode)")] void RaidNow() { if(Application.isPlaying) StartRaid(Raids.size); }
        [ContextMenu("Raid the first homestead now (Play Mode)")] void RaidThere() { if(Application.isPlaying && estates.Count>0) StartRaid(Raids.size,-1,estates[0].Lot); }

        internal bool StartRaid(int size,int road=-1,int lot=-1)
        {
            var d=lot<0?raid:EstateAt(lot)?.Raid;
            if(Raiding || Lurking || robbers.Length==0 || d==null) return false;
            d.at=-1;
            d.last=Days;
            d.quiet=0;
            var dice=new System.Random(unchecked(worldSeed+Days*31+(lot+1)*7919));
            var goal=Hearth(lot);
            Vector2 from;
            if(lot>=0) { if(Outskirts(goal,road<0?dice.Next(12):road) is {} edge) from=new Vector2(edge.x,edge.z); else return false; }
            else from=Raids.roads[(road<0?dice.Next(Raids.roads.Length):road)%Raids.roads.Length];
            size=Mathf.Clamp(size,1,Plain);
            int come=0, grade=GradeOf(lot);
            bool led=Ataman && grade>=Raids.chiefFrom;
            for(int i=0;i<size+(led?1:0);i++)
            {
                var b=i<size?robbers[i]:Ataman;
                b.Grade=grade;
                var at=new Vector3(from.x,0,from.y)+Quaternion.Euler(0,i*120,0)*Vector3.forward*(i==0?0:1.4f);
                if(!NavMesh.SamplePosition(at,out var ground,3,NavMesh.AllAreas)) continue;
                b.Raid(ground.position,ground.position,goal);
                come++;
            }
            if(come==0) return false;
            Raiding=true;
            RaidLot=lot;
            d.seen++;
            fallen=lost=0;
            if(lot<0 || Ours(lot)) Alarms++;
            ApplyPace();
            Cry(lot<0?"Розбійники йдуть до двору  •  бережіть комору":"Розбійники йдуть до вашої садиби  •  бережіть скриню",$"Розбійники йдуть до садиби гравця {EstateAt(lot)?.Name}  •  можна допомогти");
            return true;
        }

        // The raided household hears its own words, the neighbours hear theirs or nothing. The old yard belongs to everybody.
        internal void Cry(string own,string others=null)
        {
            if(RaidLot<0) { Tell(own); return; }
            Herald(RaidLot,own);
            if(others==null) return;
            var key=HouseholdOf(RaidLot);
            foreach(var f in Fighters) if(f.Key!=key) Say(f,others);
            if(!Hosted) Report(others);
        }

        // An open place around a homestead: not on anybody's land, out of sight and with a way to the chest.
        Vector3? Outskirts(WorldSite goal,int first)
        {
            var path=new NavMeshPath();
            foreach(float far in new[]{Raids.afar,Raids.afar*.75f})
                for(int i=0;i<12;i++)
                {
                    var at=goal.access.position+Quaternion.Euler(0,(first+i*5)%12*30,0)*Vector3.forward*far;
                    if(land.LotAt(at)>=0 || Fighters.Exists(f=>!f.Gone && Vector3.Distance(f.Place,at)<Raids.unseen) || Array.Exists(family,r=>Vector3.Distance(r.transform.position,at)<Raids.unseen*.7f)) continue;
                    if(!NavMesh.SamplePosition(at,out var ground,4,NavMesh.AllAreas) || !NavMesh.CalculatePath(ground.position,goal.access.position,NavMesh.AllAreas,path) || path.status!=NavMeshPathStatus.PathComplete) continue;
                    float way=0;
                    for(int k=1;k<path.corners.Length;k++) way+=Vector3.Distance(path.corners[k-1],path.corners[k]);
                    if(way<far*1.7f) return ground.position;
                }
            return null;
        }

        void EndRaid()
        {
            Raiding=false;
            ApplyPace();
            if(lost==0) foreach(var r in family) if(r.Lot==RaidLot) r.Spirit.Lift(hunt.morale.victory);
            Cry(lost>0?$"Розбійники втекли  •  украдено {lost}":fallen>0?"Напад відбито  •  обшукайте переможених":$"Напад відбито  •  {Larder} ціла");
            RaidLot=-1;
            SaveSoon();
        }

        // ------------------------------------------------------------ what a robber asks the host
        internal void Steal(Bandit b)
        {
            var store=StoreOf(RaidLot);
            foreach(var item in Raids.wanted)
            {
                int n=Mathf.Min(Raids.grab+b.Grade/2,Mathf.Min(store[item],Raids.sack+Raids.greed*b.Grade-b.Carried));
                if(n<=0 || !store.Take(item,n)) continue;
                b.Sack[item]=(b.Sack.TryGetValue(item,out int had)?had:0)+n;
                Cry($"Розбійник тягне {(RaidLot<0?"з комори":"зі скрині")}:  {Labels.Name(item)} ×{n}");
                return;
            }
        }
        internal int TakeBack(Bandit b)
        {
            int back=0;
            var store=StoreOf(RaidLot);
            foreach(var s in b.Sack) { int n=s.Value; while(n>0 && !store.Add(s.Key,n)) n--; back+=n; }
            b.Sack.Clear();
            return back;
        }
        internal void Escaped(Bandit b) { if(Lurking) { Thinned(); return; } lost+=b.Carried; b.Sack.Clear(); }
        // What they hold right now still belongs to this household when the world is saved.
        internal int Stolen(Item i,int lot=-1) { int n=0; if(!RaidOn(lot)) return 0; foreach(var b in robbers) if(b.Sack.TryGetValue(i,out int k)) n+=k; return n; }

        internal void Fell(Bandit b)
        {
            fallen++;
            int back=TakeBack(b);
            foreach(var x in robbers) if(x!=b && x.Alive && x.gameObject.activeSelf) x.Spirit.Shake(hunt.morale.friendFell*(b.chief?2:1),hunt.morale);
            foreach(var r in family) if(r.Defending) r.Spirit.Lift(hunt.morale.victory);
            Felled(b);
            if(Lurking) { Thinned(); return; }
            Cry((b.chief?"Ватажка здолано, ватага губить дух":"Розбійника здолано")+(back>0?"  •  награбоване повернуто":""));
        }

        // The nearest person who is a threat to him.
        internal Transform Victim(Bandit b,float notice)
        {
            Transform best=null;
            float near=notice;
            foreach(var f in Fighters) if(!f.Spared) Near(f.At,near);
            // Whoever runs away is struck only at arm's length. The fallen are left alone.
            foreach(var r in family) if(r.Defending && r.Quarry==b && !r.Plight.Down) Near(r.transform,Weak(r) || r.Spirit.Flees?Defeat.finish:5);
            return best;
            void Near(Transform t,float range)
            {
                float d=Vector3.Distance(t.position,b.transform.position);
                if(d>=Mathf.Min(best?near:range,range)) return;
                best=t;
                near=d;
            }
        }
        internal bool Outnumbers(Bandit b)
        {
            if(b is Rover) return false;
            if(b is Trooper t) return Standing(t.Attacks?guards:party)>Standing(t.Attacks?party:guards)+1;
            int ours=0, theirs=0;
            foreach(var f in Fighters) if(!f.Helpless && (f==Hero && Raiding && Ours(RaidLot) || Vector3.Distance(f.Place,b.transform.position)<30)) ours++;
            foreach(var r in family) if(r.Defending && !r.Spirit.Flees) ours++;
            foreach(var x in robbers) if(x.Alive && x.gameObject.activeSelf && x.Doing!=Bandit.Plan.Leave) theirs++;
            return ours>theirs;
        }
        // A robbed family gathers at its chest first and does not run alone into the field. Whoever carries the goods away is chased.
        internal bool Awaits(Relative r,Bandit b)=>r.Lot>=0 && RaidOn(r.Lot) && b.Doing!=Bandit.Plan.Leave &&
            Vector3.Distance(b.transform.position,r.transform.position)>Raids.meet*.6f && Vector3.Distance(b.transform.position,HomeSpot(r.Lot))>Raids.meet;
        internal bool Weak(Relative r)=>r.State.Health<hunt.morale.weakHealth;

        // LOGIC 8.3 for blades: 6 x (attack - defence).
        internal bool HitsHome(int attack,int defence)=>luck()<Mathf.Clamp(Raids.meleeBase+Raids.meleeSkill*(attack-defence),hunt.chanceMin,hunt.chanceMax)/100;
        internal bool Parried(Prey p,Relative by)
        {
            return Parries(p,LevelOf(by,Skill.Melee));
        }
        bool Parries(Prey p,int attack)=>p is Bandit b && !HitsHome(attack,b.Skill);

        static bool FromBehind(Transform man,Vector3 from) { from-=man.position; from.y=0; return Vector3.Dot(man.forward,from.normalized)<-.2f; }

        internal void Smite(Bandit b,Transform man)
        {
            if(man.TryGetComponent<Trooper>(out var other))
            {
                if(!HitsHome(b.Skill,War.skill)) return;
                other.Suffer(hunt.Damage(b.weapon==Item.Sabre?hunt.sabreDamage:b.weapon==Item.Axe?hunt.axeDamage:hunt.fistDamage,War.skill,luck(),!other.Faces(b.transform.position)),b.transform.position);
                return;
            }
            man.TryGetComponent<Relative>(out var r);
            var f=r?null:FighterAt(man);
            if(!r && f==null || !HitsHome(b.Skill,r?LevelOf(r,Skill.Melee):Level(f,Skill.Melee))) return;
            float weapon=b.weapon==Item.Sabre?hunt.sabreDamage:b.weapon==Item.Axe?hunt.axeDamage:hunt.fistDamage;
            bool behind=FromBehind(man,b.transform.position);
            Hit(r,f,hunt.Damage(weapon,b.Skill,luck(),behind)*b.Force,behind);
        }

        void Hit(Relative r,Fighter f,float damage,bool behind)
        {
            if(!r)
            {
                Harm(f,damage);
                return;
            }
            if(r.Plight.Down) return;
            bool strong=!Weak(r);
            Needs.ApplyDamage(r.State,damage);
            r.Wounds++;
            r.Spirit.Hurt(damage/100,behind,hunt.morale);
            if(r.State.Health<=0) Fall(r.Plight);
            else if(strong && Weak(r)) Herald(r.Lot,r.Name+(r.feminine?" поранена й відступає":" поранений і відступає"));
        }

        // Hidden legs, a hidden body, or nothing in sight. A side open to the shooter gives no cover by itself.
        internal float CoverOf(Bandit b,Transform man)
        {
            var from=b.transform.position+Vector3.up*1.45f;
            bool Clear(float height)=>!Physics.Linecast(from,man.position+Vector3.up*height,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || hit.transform==man;
            if(Clear(1.15f)) return Clear(.35f)?0:hunt.lightCover;
            return Clear(1.6f)?hunt.heavyCover:-1;
        }

        // The arrow flies to where the man stood. Whoever has stepped aside is safe.
        internal void Volley(Bandit b,Transform man)
        {
            man.TryGetComponent<Relative>(out var r);
            man.TryGetComponent<Trooper>(out var other);
            var f=r || other?null:FighterAt(man);
            if(!r && !other && f==null) return;
            float cover=CoverOf(b,man), d=Vector3.Distance(b.transform.position,man.position);
            var from=b.transform.position+Vector3.up*1.4f+b.transform.forward*.6f;
            var goal=man.position+Vector3.up*1.1f;
            bool moving=(other?other.Agent.velocity:r?r.Agent.velocity:f.Body.velocity).sqrMagnitude>1;
            bool hit=cover>=0 && luck()<hunt.Chance(b.Skill,d,moving,cover);
            bool behind=FromBehind(man,from);
            float damage=hunt.Damage(hunt.bowDamage,b.Skill,luck(),behind)*b.Force;
            if(!hit) goal=Landing(from,Quaternion.AngleAxis(luck()<.5?-6:6,Vector3.up)*(goal-from).normalized,hunt.range);
            Fly(from,goal,null,()=>
            {
                if(!hit || !man || Vector3.Distance(man.position+Vector3.up*1.1f,goal)>=1.5f) return;
                if(other) other.Suffer(damage,from); else Hit(r,f,damage,behind);
            });
        }
    }
}
