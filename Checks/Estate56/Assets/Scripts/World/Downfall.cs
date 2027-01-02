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
        [Tooltip("Seconds a fallen relative waits for help before he is carried home")] public float kinWaits=60;
        [Tooltip("Real seconds: it gets dark, others carry him home, he comes round. The calendar does not jump")] public float fade=1.1f, pass=1.8f, wake=2.4f;
        public float bedHealth=40;
        [Tooltip("Nobody kneels down while a robber stands this close to the wounded")] public float peril=7;
        [Tooltip("Sleepers hear a cry from here")] public float wakeRange=12;
        [Tooltip("How far a robber still strikes at somebody who runs away")] public float finish=2.2f;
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

        public bool Fainting=>Hero.Fainting;
        // How black the screen is.
        public float Veil=>Hero.Veil;
        public Transform SickBed=>Hero.SickBed;
        Fighter FighterOf(Plight p)=>p.kin?null:p.guest is null?Hero:p.guest.Fighter;

        string CallName(Plight p)=>p.kin?p.kin.Name:p.guest?p.guest.Name:Link.PlayerName;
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
                var r=Array.Find(family,x=>x.Name==lifts && x.gameObject.activeSelf && IsFallen(x.transform));
                return r?r.transform:null;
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
                Herald(r.Lot,r.Name+(r.feminine?" поранена й упала":" поранений і впав")+"  •  підійдіть і допоможіть");
            }
            else if(p.guest)
            {
                p.guest.Nursing=null;
                Halt(p.guest);
                Quit(p.guest);
                Tell(p.guest.Name+" потребує допомоги");
                Say(p.guest,"Вас поранено. Чекайте на допомогу");
            }
            else
            {
                StopWork();
                nursing=null;
                Report(family.Length>0 && Array.Exists(family,r=>Able(r,p))?"Вас поранено. Родина вже біжить на допомогу":"Вас поранено");
            }
            if(!p.kin) Broke(p.guest?p.guest.Fighter:Hero);
            if(!Raiding) return;
            foreach(var r in family) if(r.Plight!=p && (r.Lot==RaidLot || r.Defending)) r.Spirit.Shake(hunt.morale.friendFell,hunt.morale);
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
            else
            {
                var f=FighterOf(p);
                p.State=Life.Active;
                f.Health=health;
                f.lastHarm=Time.time;
                // Time to walk out of the camp that struck him down, or he would fall there again and again. His own blow ends it.
                f.graceUntil=Time.time+Mathf.Max(hunt.graceSeconds,Market56?away56:0);
            }
            SaveSoon();
        }

        // ------------------------------------------------------------ who helps
        // Whose family it is. A guest without land is looked after by the people of the old yard.
        internal int HouseOf(Plight p)=>p.kin?p.kin.Lot:p.guest?EstateOf(p.guest)?.Lot ?? -1:HomeLot;
        bool Able(Relative r,Plight p)=>r.Plight!=p && !r.Plight.Down && r.State.Health>0 && r.Agent.isOnNavMesh &&
            (r.Lot==HouseOf(p) || Vector3.Distance(r.transform.position,p.who.position)<Homes.neighbours) &&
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

        // Real seconds. Hunger can bring a relative down as well, so the health is watched and not the blow.
        void LifeTick(float dt)
        {
            foreach(var r in family)
            {
                if(r.State.Health<=0) Fall(r.Plight);
                else if(r.Plight.State==Life.Recovering && !Weak(r)) r.Plight.State=Life.Active;
            }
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
            foreach(var v in Visitors) if(v.Nursing!=null && (v.Fighter.Helpless || !v.Nursing.Down || !Beside(v.transform,v.Nursing) || v.Walks)) v.Nursing=null;
            foreach(var f in Fighters) if(f.Fainting) FaintTick(f,dt);
            bool fight=Array.Exists(family,r=>r.Defending && !r.Plight.Down);
            foreach(var p in lying.ToArray())
            {
                if(FighterOf(p) is {Fainting:true}) continue;
                p.held=nursing==p || p.helper && p.helper.Tending==p.who && Beside(p.helper.transform,p) || Visitors.Exists(v=>v.Nursing==p) || Tended(p);
                p.Help=p.held?p.Help+dt:Mathf.Max(0,p.Help-dt);
                if(!p.held && !fight) p.For+=dt;
                if(p.Help>=hunt.reviveSeconds) Lifted(p);
            }
            bool lost=false;
            foreach(var p in lying.ToArray())
            {
                if(p.held) continue;
                var f=FighterOf(p);
                if(f==null) { if(p.For>=Defeat.kinWaits) CarryHome(p); continue; }
                if(f.Fainting) continue;
                bool hope=Fighters.Exists(o=>!o.Helpless) || Array.Exists(family,r=>Able(r,p)) || Hopeful(p);
                if(p.For<(hope?hunt.aloneSeconds:Defeat.hopeless)) continue;
                f.Next(Faint.Dark);
                f.last=!hope;
                lost|=!hope;
                if(hope) Defeats++;
            }
            if(!lost) return;
            // Nobody is left standing: whoever lies here shares this defeat.
            Defeats++;
            foreach(var f in Fighters) if(f.Plight.Down && !f.Fainting) f.Next(Faint.Dark);
        }

        void Lifted(Plight p)
        {
            // Thanks go to the head of the family, if it was he who came.
            bool mine=p.kin && (p.kin.Household==Owner?nursing==p:Visitors.Exists(v=>v.Nursing==p && v.Key==p.kin.Household));
            string by=p.helper && p.helper.Tending==p.who?p.helper.Name:null;
            Rise(p,hunt.reviveHealth);
            if(!p.kin && !p.guest) { Report("Вас підняли. Поїжте або перепочиньте"); return; }
            if(p.guest) Say(p.guest,"Вас підняли. Перепочиньте");
            if(mine) Feel(p.kin,Defeat.gratitude,"lifted");
            Herald(p.kin?p.kin.Lot:-1,CallName(p)+(p.kin && p.kin.feminine?" знову на ногах, але ще слабка":" знову на ногах, але ще "+(p.kin?"слабкий":"не в силі"))+(by!=null?"  •  допомога: "+by:""));
        }

        // ------------------------------------------------------------ defeat
        // Whoever fell together with him shares the defeat. Those who stayed away lose nothing.
        // Relatives have no backpack of their own yet, everything they gather is already in the pantry.
        internal void Lose(Fighter f)
        {
            if(nursing==f.Plight) nursing=null;
            foreach(var v in Visitors) if(v.Nursing==f.Plight) v.Nursing=null;
            CarryHome(f.Plight);
            if(!f.last) return;
            f.last=false;
            foreach(var b in robbers) b.Withdraw();
            foreach(var p in lying.ToArray()) if(p.kin) CarryHome(p);
        }

        void CarryHome(Plight p)
        {
            var at=p.who.position;
            if(p.kin)
            {
                var r=p.kin;
                var bed=Bed(r.id,r.Lot);
                r.Agent.Warp((bed?bed:Hearth(r.Lot)).access.position);
                Rise(p,Defeat.bedHealth);
                Herald(r.Lot,r.Name+(r.feminine?" отямилася вдома":" отямився вдома"));
                return;
            }
            var f=FighterOf(p);
            // Worn armour does not outlive a defeat. All the rest lies where he fell, the thing from his hand too.
            if(f.Armoured) Ruin(f);
            float torn=f.Bag[Item.Armour]>0?f.ArmourLeft:1;
            if(Leave(f.Bag,f.Key,f.Name,at) is {} lost && lost.Goods[Item.Armour]>0) lost.Wear=Mathf.Min(lost.Wear,torn);
            f.ArmourLeft=1;
            f.Satiety=Mathf.Max(f.Satiety,Hunger.rescued);
            int home=f.guest is null?HomeLot:EstateOf(f.guest)?.Lot ?? -1;
            // Nobody carries a stranger over the river. In the town he comes to himself on the square. The master of the old yard keeps his bed whatever he has sworn.
            var ground=f.guest && home<0 && f.Side==Side.Crown?square:null;
            f.bed=ground?null:Bed(f.Key,home);
            if(f.bed && !f.bed.TryReserve(f.Key,Act.Sleep,out _)) f.bed=null;
            Place(f.Body,ground?ground.position:(f.bed?f.bed:Hearth(home)).access.position);
            Rise(p,Defeat.bedHealth);
            p.State=Life.Recovering;
        }
        WorldSite Bed(string who,int lot=-1)=>Array.Find(sites,s=>s.kind==SiteKind.Bed && s.Lot==lot && s.CanReserve(who,Act.Sleep,out _));

        const float away56=45;
        void FaintTick(Fighter f,float dt)
        {
            f.faintFor+=dt;
            if(f.faint==Faint.Dark && f.faintFor>=Defeat.fade) { Lose(f); f.Next(Faint.Pass); }
            else if(f.faint==Faint.Pass && f.faintFor>=Defeat.pass)
            {
                f.Next(Faint.Wake);
                Say(f,Packs.Exists(b=>b.Owner==f.Key)?"Ви отямилися вдома  •  речі лишилися на місці поразки":"Ви отямилися вдома");
            }
            else if(f.faint==Faint.Wake && f.faintFor>=Defeat.wake)
            {
                f.Next(Faint.No);
                f.Plight.State=Life.Active;
                f.graceUntil=Time.time+hunt.graceSeconds;
                GetUp(f);
                SaveSoon();
            }
        }
        void GetUp(Fighter f) { if(f.bed) f.bed.Release(f.Key,Act.Sleep); f.bed=null; }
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
            if(NavMesh.SamplePosition(wounded.who.position,out var at,2,NavMesh.AllAreas)) host.Turn(agent,at.position);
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
