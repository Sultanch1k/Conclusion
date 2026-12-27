using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Conclusion.AI;

namespace Conclusion.World
{
    // LOGIC Р1. Ordinary harm only ever leads to Downed. Deployed and Missing wait for campaigns,
    // PermanentlyDead belongs to scenarios a player has agreed to. Nothing in this file can set it.
    public enum Life { Active, Downed, Recovering, Deployed, Missing, PermanentlyDead }

    [Serializable]
    public sealed class DefeatRules
    {
        [Tooltip("Seconds until defeat when nobody is left to help")] public float hopeless=4;
        [Tooltip("Seconds a fallen relative or guest waits for help before he is carried home")] public float kinWaits=120;
        [Tooltip("Game hours that pass until the hero wakes up")] public float hours=6;
        public float fade=1.4f, pass=2.6f, wake=3.4f;
        public float bedHealth=40;
        [Tooltip("Nobody kneels down while a robber stands this close to the wounded")] public float peril=7;
        [Tooltip("Sleepers hear a cry from here")] public float wakeRange=12;
        [Tooltip("How far a robber still strikes at somebody who runs away")] public float finish=2.2f;
        [Tooltip("The thing in the hand and the armour worn stay with the owner")] public bool keepsHeld=true;
        [Tooltip("What a relative feels when the hero lifts him")] public float gratitude=8;
    }

    // How one person is doing. The same for the hero, a relative and a guest.
    public sealed class Plight
    {
        public Life State { get; internal set; }
        public float For { get; internal set; }
        public float Help { get; internal set; }
        public bool Down=>State==Life.Downed;
        public readonly Relative kin;
        internal readonly Visitor guest;
        internal readonly Transform who;
        // The relative who has taken it upon himself to come.
        internal Relative helper;
        internal bool held;
        internal Plight(Transform who,Relative kin=null,Visitor guest=null) { this.who=who; this.kin=kin; this.guest=guest; }
    }

    public sealed partial class HamletServer
    {
        DefeatRules Defeat=>hunt.defeat;
        Plight self;
        public Plight Self=>self??=new Plight(player.transform);
        public bool Downed=>Self.Down;
        // Neither moves nor works: lies wounded or is just waking up.
        public bool Helpless=>Self.State!=Life.Active;
        public float DownFor=>Self.For;
        public float Rescue=>Self.Help;
        public int Defeats { get; private set; }
        readonly List<Plight> lying=new();
        Plight nursing;

        enum Faint { No, Dark, Pass, Wake }
        Faint faint;
        float faintFor;
        public bool Fainting=>faint!=Faint.No;
        // How black the screen is.
        public float Veil=>faint switch { Faint.Dark=>Mathf.Clamp01(faintFor/Defeat.fade), Faint.Pass=>1, Faint.Wake=>Mathf.Clamp01(1-faintFor/Defeat.fade), _=>0 };
        // Hours pass in darkness only when nobody else lives in this world at the moment.
        bool Slipping=>faint==Faint.Pass && Visitors.Count==0;
        public Transform SickBed { get; private set; }
        WorldSite sickBed;

        string CallName(Plight p)=>p.kin?p.kin.id:p.guest?p.guest.Name:Link.PlayerName;
        // The name of the figure in the scene. A guest's computer uses the same ones.
        static string FigureOf(Plight p)=>p.kin?p.kin.transform.name:"Player "+(p.guest?p.guest.Slot:0);
        public bool IsFallen(Transform t)
        {
            if(!t) return false;
            if(Visiting) return t.TryGetComponent<Puppet>(out var u) && u.Now.Has(Look.Down) && !t.GetComponent<Prey>();
            return lying.Exists(p=>p.who==t);
        }
        // Whom the hero is lifting and how far it has come.
        public (string name,float share)? Lifting
        {
            get
            {
                if(Visiting) return string.IsNullOrEmpty(lifts)?null:(lifts,liftShare);
                return nursing==null?null:(CallName(nursing),nursing.Help/hunt.reviveSeconds);
            }
        }
        string lifts;
        float liftShare;
        public Transform Nursed
        {
            get
            {
                if(!Visiting) return nursing?.who;
                if(string.IsNullOrEmpty(lifts)) return null;
                foreach(var c in Company) if(c.name==lifts && IsFallen(c.who)) return c.who;
                var r=Array.Find(family,x=>x.id==lifts);
                return r && IsFallen(r.transform)?r.transform:null;
            }
        }

        // ------------------------------------------------------------ falling and rising
        void Fall(Plight p)
        {
            if(p.State==Life.Downed) return;
            p.State=Life.Downed;
            p.For=p.Help=0;
            p.helper=null;
            p.held=false;
            lying.Add(p);
            if(p.kin)
            {
                var r=p.kin;
                Needs.SetActivity(r.State,NPCActivityMode.Downed);
                if(r.Agent.isOnNavMesh) r.Agent.ResetPath();
                r.Listening=false;
                Report(r.id+(r.feminine?" поранена й упала":" поранений і впав")+"  •  підійдіть і допоможіть");
            }
            else if(p.guest)
            {
                p.guest.Nursing=null;
                Halt(p.guest);
                Quit(p.guest);
                Say(p.guest,"Вас поранено. Чекайте на допомогу");
                Report(p.guest.Name+" потребує допомоги");
            }
            else
            {
                StopWork();
                nursing=null;
                Drawing=false;
                Report(family.Length>0 && Array.Exists(family,r=>Able(r,p))?"Вас поранено. Родина вже біжить на допомогу":"Вас поранено");
            }
            if(!Raiding) return;
            foreach(var r in family) if(r.Plight!=p) r.Spirit.Shake(hunt.morale.friendFell,hunt.morale);
            foreach(var x in robbers) if(x.Alive) x.Spirit.Lift(hunt.morale.victory);
        }

        void Rise(Plight p,float health)
        {
            lying.Remove(p);
            p.For=p.Help=0;
            if(p.helper) p.helper.Tending=null;
            p.helper=null;
            if(p==nursing) nursing=null;
            foreach(var v in Visitors) if(v.Nursing==p) v.Nursing=null;
            if(p.kin)
            {
                var r=p.kin;
                p.State=Life.Recovering;
                Needs.SetActivity(r.State,NPCActivityMode.Resting);
                Needs.RestoreHealth(r.State,Mathf.Max(0,health-r.State.Health));
            }
            else if(p.guest) { p.State=Life.Active; p.guest.Health=health; p.guest.lastHarm=Time.time; }
            else
            {
                p.State=Life.Active;
                Health=health;
                lastHarm=Time.time;
                graceUntil=Time.time+hunt.graceSeconds;
            }
            SaveSoon();
        }

        // ------------------------------------------------------------ who helps
        bool Able(Relative r,Plight p)=>r.Plight!=p && !r.Plight.Down && r.State.Health>0 && r.Agent.isOnNavMesh &&
            (r.State.ActivityMode!=NPCActivityMode.Sleeping || Vector3.Distance(r.transform.position,p.who.position)<Defeat.wakeRange);
        internal Plight Charge(Relative r)=>lying.Find(p=>p.helper==r);
        bool Peril(Plight p)=>Raiding && Array.Exists(robbers,b=>b.Alive && b.gameObject.activeSelf && b.Doing!=Bandit.Plan.Leave && Vector3.Distance(b.transform.position,p.who.position)<Defeat.peril);
        bool Beside(Transform a,Plight p)=>Vector3.Distance(a.position,p.who.position)<hunt.reviveRange;

        string Nurse(Plight p)
        {
            if(nursing==p) { nursing=null; return "Допомогу перервано"; }
            StopWork();
            nursing=p;
            return "Допомагаєте:  "+CallName(p);
        }

        internal void Harm(Visitor v,float amount)
        {
            if(!IsServer || v.Plight.State!=Life.Active || !(amount>0)) return;
            v.Health=Mathf.Max(0,v.Health-amount);
            v.Hurts++;
            v.lastHarm=Time.time;
            v.Nursing=null;
            if(v.Health<=0) Fall(v.Plight);
        }

        // Real seconds. Hunger can bring a relative down as well, so the health is watched and not the blow.
        void LifeTick(float dt)
        {
            foreach(var r in family)
            {
                if(r.State.Health<=0) Fall(r.Plight);
                else if(r.Plight.State==Life.Recovering && !Weak(r)) r.Plight.State=Life.Active;
            }
            foreach(var v in Visitors)
                if(v.Plight.State==Life.Active && Time.time-v.lastHarm>hunt.mendDelay) v.Health=Mathf.Min(hunt.health,v.Health+hunt.mendPerSecond*dt);
            foreach(var p in lying) if(p.helper && !Able(p.helper,p)) p.helper=null;
            foreach(var p in lying)
            {
                if(p.helper) continue;
                float best=float.PositiveInfinity;
                foreach(var r in family)
                {
                    float d=(r.transform.position-p.who.position).sqrMagnitude;
                    if(d>=best || Charge(r)!=null && p.helper!=r || !Able(r,p)) continue;
                    best=d;
                    p.helper=r;
                }
                if(p.helper) p.helper.Listening=false;
            }
            foreach(var r in family) r.Context.Help=Charge(r)!=null;
            ApplyPace();
            if(nursing!=null && (Helpless || !nursing.Down || !Beside(player.transform,nursing))) nursing=null;
            foreach(var v in Visitors) if(v.Nursing!=null && (v.Plight.Down || !v.Nursing.Down || !Beside(v.transform,v.Nursing) || v.Walks)) v.Nursing=null;
            if(Fainting) { FaintTick(dt); return; }
            bool fight=Array.Exists(family,r=>r.Defending && !r.Plight.Down);
            foreach(var p in lying.ToArray())
            {
                p.held=nursing==p || p.helper && p.helper.Tending==p.who && Beside(p.helper.transform,p) || Visitors.Exists(v=>v.Nursing==p);
                p.Help=p.held?p.Help+dt:Mathf.Max(0,p.Help-dt);
                if(!p.held && !fight) p.For+=dt;
                if(p.Help>=hunt.reviveSeconds) Lifted(p);
            }
            if(Downed)
            {
                bool hope=Visitors.Exists(v=>!v.Plight.Down) || Array.Exists(family,r=>Able(r,Self));
                if(!Self.held && DownFor>=(hope?hunt.aloneSeconds:Defeat.hopeless)) { faint=Faint.Dark; faintFor=0; }
                return;
            }
            foreach(var p in lying.ToArray()) if(!p.held && p.For>=Defeat.kinWaits) CarryHome(p);
        }

        void Lifted(Plight p)
        {
            bool mine=nursing==p;
            string by=p.helper && p.helper.Tending==p.who?p.helper.id:null;
            Rise(p,hunt.reviveHealth);
            if(!p.kin && !p.guest) { Report("Вас підняли. Поїжте або перепочиньте"); return; }
            if(p.guest) Say(p.guest,"Вас підняли. Перепочиньте");
            if(p.kin && mine) Feel(p.kin,Defeat.gratitude,"lifted");
            Report(CallName(p)+(p.kin && p.kin.feminine?" знову на ногах, але ще слабка":" знову на ногах, але ще "+(p.kin?"слабкий":"не в силі"))+(by!=null?"  •  допомога: "+by:""));
        }

        // ------------------------------------------------------------ defeat
        // Whoever was with the fallen hero and fell too shares the defeat. Those who stayed away lose nothing.
        // Relatives have no backpack of their own yet, everything they gather is already in the pantry.
        void Lose()
        {
            Defeats++;
            Break();
            if(Raiding)
            {
                foreach(var b in robbers) if(b.Alive && b.gameObject.activeSelf) { b.gameObject.SetActive(false); Escaped(b); }
                EndRaid();
            }
            CarryHome(Self);
            foreach(var p in lying.ToArray()) CarryHome(p);
        }
        void Break() { nursing=null; foreach(var v in Visitors) v.Nursing=null; }

        void CarryHome(Plight p)
        {
            var at=p.who.position;
            if(p.kin)
            {
                var r=p.kin;
                var bed=Bed(r.id);
                r.Agent.Warp((bed?bed:Pantry).access.position);
                Rise(p,Defeat.bedHealth);
                Report(r.id+(r.feminine?" отямилася вдома":" отямився вдома"));
                return;
            }
            if(p.guest)
            {
                var v=p.guest;
                bool left=Leave(v.Bag,v.InHand,false,v.Key,v.Name,at);
                v.Body.enabled=false;
                v.transform.position=Pantry.access.position+Vector3.up*.05f;
                v.Body.enabled=true;
                Rise(p,Defeat.bedHealth);
                Say(v,left?"Ви отямилися біля комори. Речі лишилися там, де ви впали":"Ви отямилися біля комори");
                return;
            }
            Leave(Bag,InHand,wears,Owner,Link.PlayerName,at);
            sickBed=Bed(Owner);
            if(sickBed && sickBed.TryReserve(Owner,Act.Sleep,out _)) SickBed=sickBed.transform; else sickBed=null;
            Place(sickBed?sickBed.access.position:Pantry.access.position);
            Rise(p,Defeat.bedHealth);
            p.State=Life.Recovering;
        }
        WorldSite Bed(string who)=>Array.Find(sites,s=>s.kind==SiteKind.Bed && s.CanReserve(who,Act.Sleep,out _));

        void FaintTick(float dt)
        {
            faintFor+=dt;
            if(faint==Faint.Dark && faintFor>=Defeat.fade) { Lose(); Next(Faint.Pass); }
            else if(faint==Faint.Pass && faintFor>=(Visitors.Count==0?Defeat.pass:.5f))
            {
                Next(Faint.Wake);
                graceUntil=Time.time+hunt.graceSeconds;
                Report(Packs.Exists(Mine)?"Ви отямилися вдома  •  речі лишилися на місці поразки":"Ви отямилися вдома");
            }
            else if(faint==Faint.Wake && faintFor>=Defeat.wake)
            {
                Next(Faint.No);
                Self.State=Life.Active;
                if(sickBed) sickBed.Release(Owner,Act.Sleep);
                SickBed=null;
                sickBed=null;
                SaveSoon();
            }
            void Next(Faint f) { faint=f; faintFor=0; ApplyPace(); }
        }
    }

    // Goes to the wounded and stays with him until he stands. The brain calls it when no robber is in the way.
    internal sealed class RescueTarget : IOrderTarget
    {
        readonly HamletServer host;
        readonly Relative actor;
        Plight wounded;
        float repath;
        public Act Action=>Act.Protect;
        public int MinimumAge=>12;
        public bool Interruptible=>true;
        public float Distance=>wounded!=null?Vector3.Distance(actor.transform.position,wounded.who.position):float.PositiveInfinity;
        public RescueTarget(HamletServer host,Relative actor) { this.host=host; this.actor=actor; }
        public bool Available(out string reason)
        {
            reason="Допомога вже не потрібна";
            wounded=host.Charge(actor);
            return wounded!=null && actor.Agent.isOnNavMesh;
        }
        public bool Reserve(out string reason) { reason=null; return true; }
        public Progress Approach(out string reason) { reason=null; return Progress.Done; }
        public bool Begin(out string reason) { reason=null; actor.Rescuing=true; actor.Problem=null; return true; }
        public Progress Poll(out string reason)
        {
            reason="Немає дороги до пораненого";
            var now=host.Charge(actor);
            if(now==null) return Progress.Done;
            if(now!=wounded) { wounded=now; actor.Tending=null; }
            var agent=actor.Agent;
            if(!agent.isOnNavMesh) return Progress.Failed;
            if(Distance<host.hunt.reviveRange*.6f)
            {
                if(agent.hasPath) agent.ResetPath();
                actor.Tending=wounded.who;
                return Progress.Running;
            }
            actor.Tending=null;
            if(Time.time<repath) return Progress.Running;
            repath=Time.time+.3f;
            agent.isStopped=false;
            if(NavMesh.SamplePosition(wounded.who.position,out var at,2,NavMesh.AllAreas)) agent.SetDestination(at.position);
            return Progress.Running;
        }
        public void Complete()=>Interrupt();
        public void Interrupt()
        {
            if(actor.Agent && actor.Agent.isOnNavMesh) actor.Agent.ResetPath();
            actor.Tending=null;
            actor.Rescuing=false;
            wounded=null;
        }
    }
}
