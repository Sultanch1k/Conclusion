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
        [Tooltip("One more robber after this many raids")] public int growsAfter=2;
        [Tooltip("Where they come from and run to")] public Vector2[] roads={new(-24,2),new(24,1),new(-3,23),new(3,-24)};
        public float notice=9, bowRange=15, pace=2.3f, stealSeconds=1.6f, staySeconds=16, leaveSeconds=40, bodyHours=1.5f;
        [Tooltip("The alarm is heard this many times farther than a fight with an animal")] public float alarm=1.8f;
        public int sack=12, grab=2;
        public int skill=1;
        public Item[] wanted={Item.Food,Item.Hide,Item.Leather,Item.Ingot,Item.Grain,Item.Board,Item.Arrow,Item.Wood};
        [Header("LOGIC 8.3 for close combat, the base is ours")]
        public float meleeBase=70, meleeSkill=6;
    }

    [Serializable] public sealed class RaidData { public int day=-1, last=-100, quiet, seen; public double at=-1; }

    // Robbers come for the pantry, not for blood. A fallen hero is left alone.
    public sealed partial class HamletServer
    {
        RaidRules Raids=>hunt.raid;
        Bandit[] robbers=Array.Empty<Bandit>();
        RaidData raid=new();
        public bool Raiding { get; private set; }
        public int RaidsSeen=>raid.seen;
        public int Alarms { get; private set; }
        int fallen, lost;

        void InitRaids() => robbers=Array.ConvertAll(Array.FindAll(wild,p=>p is Bandit),p=>(Bandit)p);

        void RaidTick()
        {
            foreach(var r in family) r.Spirit.Tick(Time.deltaTime,hunt.morale);
            if(robbers.Length==0) return;
            if(Raiding)
            {
                if(!Array.Exists(robbers,b=>b.gameObject.activeSelf && b.Alive)) EndRaid();
                return;
            }
            if(Days!=raid.day)
            {
                raid.day=Days;
                if(Days>=Raids.firstDay && Days-raid.last>Raids.rest && raid.at<0)
                {
                    // The same world and day always give the same answer.
                    var dice=new System.Random(unchecked(worldSeed*17+Days*7907));
                    if(dice.NextDouble()<Raids.chance+Raids.growth*raid.quiet)
                        raid.at=Days*86400d-8*3600+(Raids.hourFrom+dice.NextDouble()*(Raids.hourTo-Raids.hourFrom))*3600;
                    else raid.quiet++;
                }
            }
            if(raid.at>=0 && Seconds>=raid.at && !Helpless) StartRaid(Raids.size+raid.seen/Mathf.Max(1,Raids.growsAfter));
        }

        // For looking at a raid in the editor without waiting for the fourth day.
        [ContextMenu("Raid now (Play Mode)")] void RaidNow() { if(Application.isPlaying) StartRaid(Raids.size); }

        internal bool StartRaid(int size,int road=-1)
        {
            if(Raiding || robbers.Length==0) return false;
            raid.at=-1;
            raid.last=Days;
            raid.quiet=0;
            if(road<0) road=new System.Random(unchecked(worldSeed+Days*31)).Next(Raids.roads.Length);
            var from=Raids.roads[road%Raids.roads.Length];
            size=Mathf.Clamp(size,1,robbers.Length);
            int come=0;
            for(int i=0;i<size;i++)
            {
                var at=new Vector3(from.x,0,from.y)+Quaternion.Euler(0,i*120,0)*Vector3.forward*(i==0?0:1.4f);
                if(!NavMesh.SamplePosition(at,out var ground,3,NavMesh.AllAreas)) continue;
                robbers[i].Raid(ground.position,ground.position);
                come++;
            }
            if(come==0) return false;
            Raiding=true;
            raid.seen++;
            fallen=lost=0;
            Alarms++;
            ApplyPace();
            Tell("Розбійники йдуть до двору  •  бережіть комору");
            return true;
        }

        void EndRaid()
        {
            Raiding=false;
            ApplyPace();
            if(lost==0) foreach(var r in family) if(r.Lot<0) r.Spirit.Lift(hunt.morale.victory);
            Tell(lost>0?$"Розбійники втекли  •  украдено {lost}":fallen>0?"Напад відбито  •  обшукайте переможених":"Напад відбито  •  комора ціла");
            SaveSoon();
        }

        // ------------------------------------------------------------ what a robber asks the host
        internal void Steal(Bandit b)
        {
            foreach(var item in Raids.wanted)
            {
                int n=Mathf.Min(Raids.grab,Mathf.Min(Store[item],Raids.sack-b.Carried));
                if(n<=0 || !Store.Take(item,n)) continue;
                b.Sack[item]=(b.Sack.TryGetValue(item,out int had)?had:0)+n;
                Tell($"Розбійник тягне з комори:  {Labels.Name(item)} ×{n}");
                return;
            }
        }
        internal int TakeBack(Bandit b)
        {
            int back=0;
            foreach(var s in b.Sack) { int n=s.Value; while(n>0 && !Store.Add(s.Key,n)) n--; back+=n; }
            b.Sack.Clear();
            return back;
        }
        internal void Escaped(Bandit b) { lost+=b.Carried; b.Sack.Clear(); }
        internal int Stolen(Item i) { int n=0; foreach(var b in robbers) if(b.Sack.TryGetValue(i,out int k)) n+=k; return n; }

        internal void Fell(Bandit b)
        {
            fallen++;
            int back=TakeBack(b);
            foreach(var x in robbers) if(x!=b && x.Alive && x.gameObject.activeSelf) x.Spirit.Shake(hunt.morale.friendFell,hunt.morale);
            foreach(var r in family) if(r.Defending) r.Spirit.Lift(hunt.morale.victory);
            Felled(b);
            Tell("Розбійника здолано"+(back>0?"  •  награбоване повернуто":""));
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
            int ours=0, theirs=0;
            foreach(var f in Fighters) if(!f.Helpless && (f==Hero || Vector3.Distance(f.Place,b.transform.position)<30)) ours++;
            foreach(var r in family) if(r.Defending && !r.Spirit.Flees) ours++;
            foreach(var x in robbers) if(x.Alive && x.gameObject.activeSelf && x.Doing!=Bandit.Plan.Leave) theirs++;
            return ours>theirs;
        }
        internal bool Weak(Relative r)=>r.State.Health<hunt.morale.weakHealth;

        // LOGIC 8.3 for blades: 6 x (attack - defence).
        internal bool Lands(int attack,int defence)=>luck()<Mathf.Clamp(Raids.meleeBase+Raids.meleeSkill*(attack-defence),hunt.chanceMin,hunt.chanceMax)/100;
        internal bool Parried(Prey p,Relative by)
        {
            return Parries(p,LevelOf(by,Skill.Melee));
        }
        bool Parries(Prey p,int attack)=>p is Bandit && !Lands(attack,Raids.skill);

        static bool FromBehind(Transform man,Vector3 from) { from-=man.position; from.y=0; return Vector3.Dot(man.forward,from.normalized)<-.2f; }

        internal void Smite(Bandit b,Transform man)
        {
            man.TryGetComponent<Relative>(out var r);
            var f=r?null:FighterAt(man);
            if(!r && f==null || !Lands(Raids.skill,r?LevelOf(r,Skill.Melee):Level(f,Skill.Melee))) return;
            float weapon=b.weapon==Item.Sabre?hunt.sabreDamage:b.weapon==Item.Axe?hunt.axeDamage:hunt.fistDamage;
            bool behind=FromBehind(man,b.transform.position);
            Hit(r,f,hunt.Damage(weapon,Raids.skill,luck(),behind),behind);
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
            var f=r?null:FighterAt(man);
            if(!r && f==null) return;
            float cover=CoverOf(b,man), d=Vector3.Distance(b.transform.position,man.position);
            var from=b.transform.position+Vector3.up*1.4f+b.transform.forward*.6f;
            var goal=man.position+Vector3.up*1.1f;
            bool moving=(r?r.Agent.velocity:f.Body.velocity).sqrMagnitude>1;
            bool hit=cover>=0 && luck()<hunt.Chance(Raids.skill,d,moving,cover);
            bool behind=FromBehind(man,from);
            float damage=hunt.Damage(hunt.bowDamage,Raids.skill,luck(),behind);
            if(!hit) goal=Landing(from,Quaternion.AngleAxis(luck()<.5?-6:6,Vector3.up)*(goal-from).normalized,hunt.range);
            Fly(from,goal,null,()=>
            {
                if(hit && man && Vector3.Distance(man.position+Vector3.up*1.1f,goal)<1.5f) Hit(r,f,damage,behind);
            });
        }
    }
}
