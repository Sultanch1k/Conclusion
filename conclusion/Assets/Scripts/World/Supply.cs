using System;
using System.Collections.Generic;
using Conclusion.AI;
using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    // Relatives help to build: what lies in the chest they carry over, the rest they gather or make, and then they go back to their own work.
    // One order, and a new small errand every time.
    internal sealed class SupplyTarget : IOrderTarget
    {
        readonly HamletServer host;
        readonly Relative actor;
        IOrderTarget step;
        internal SupplyTarget(HamletServer host,Relative actor) { this.host=host; this.actor=actor; }
        public Act Action=>Act.Work;
        public int MinimumAge=>16;
        public bool Interruptible=>true;
        public float Distance=>step?.Distance ?? float.PositiveInfinity;
        public bool Available(out string reason) { step=host.Chore(actor,out reason); return step!=null; }
        public bool Reserve(out string reason) { reason=GatherTarget.Nothing; return step!=null && step.Reserve(out reason); }
        public Progress Approach(out string reason) { reason=GatherTarget.Nothing; return step==null?Progress.Failed:step.Approach(out reason); }
        public bool Begin(out string reason) { reason=GatherTarget.Nothing; return step!=null && step.Begin(out reason); }
        public Progress Poll(out string reason) { reason=GatherTarget.Nothing; return step==null?Progress.Failed:step.Poll(out reason); }
        public void Complete()=>step?.Complete();
        public void Interrupt()=>step?.Interrupt();
    }

    // Somebody who walks to a place and does something there.
    internal abstract class Errander : IOrderTarget
    {
        protected readonly HamletServer host;
        protected readonly Relative actor;
        protected Vector3 goal;
        bool sent;
        double giveUp;
        protected Errander(HamletServer host,Relative actor) { this.host=host; this.actor=actor; }
        public Act Action=>Act.Work;
        public int MinimumAge=>16;
        public bool Interruptible=>true;
        public float Distance=>Vector3.Distance(actor.transform.position,goal);
        protected abstract string Words { get; }

        protected bool Go(Vector3 to)
        {
            var path=new NavMeshPath();
            var agent=actor.Agent;
            if(!agent.isOnNavMesh || !NavMesh.SamplePosition(to,out var hit,1.6f,NavMesh.AllAreas) || !agent.CalculatePath(hit.position,path) || path.status!=NavMeshPathStatus.PathComplete || !agent.SetPath(path)) return false;
            goal=hit.position;
            agent.isStopped=false;
            sent=true;
            giveUp=host.Seconds+host.routeTimeout*Math.Max(1,host.Speed);
            return true;
        }
        protected Progress Walk()=>!actor.Agent.isOnNavMesh?Progress.Failed:!actor.Agent.pathPending && Distance<=host.reach+.25f?Progress.Done:host.Seconds>giveUp?Progress.Failed:Progress.Running;
        public abstract bool Available(out string reason);
        public virtual bool Reserve(out string reason) { reason=null; return true; }
        public virtual Progress Approach(out string reason)
        {
            reason="Немає шляху";
            if(!sent && !Go(goal)) return Progress.Failed;
            actor.Doing=Words;
            return Walk();
        }
        public virtual bool Begin(out string reason) { reason=null; Halt(); actor.Problem=null; actor.Doing=Words; return true; }
        public abstract Progress Poll(out string reason);
        protected void Halt() { if(sent && actor.Agent && actor.Agent.isOnNavMesh) actor.Agent.ResetPath(); sent=false; }
        public void Complete()=>Interrupt();
        public virtual void Interrupt() { Halt(); actor.Doing=null; actor.Carries=Item.Count; actor.Toils=null; }
    }

    // From the chest to the marked place. Nothing leaves the chest before it lies there, so nothing is ever lost on the way.
    internal sealed class HaulTarget : Errander
    {
        readonly Building to;
        readonly WorldSite chest;
        bool loaded;
        double until;
        internal HaulTarget(HamletServer host,Relative actor,Building to) : base(host,actor)
        {
            this.to=to;
            chest=host.Hearth(actor.Lot);
            if(chest) goal=chest.access.position;
        }
        protected override string Words=>(loaded?"Несе на будову:  ":"Бере зі скрині для будови:  ")+(to?to.Rule.name.ToLower():"");
        public override bool Available(out string reason) { reason=GatherTarget.Nothing; return chest && to && HamletServer.Reachable(actor,chest) && host.Carried(actor.Lot,to)!=Item.Count; }
        public override bool Begin(out string reason) { until=host.Seconds+60; actor.Toils=chest.transform; actor.Craft=SiteKind.Pantry; return base.Begin(out reason); }
        public override Progress Poll(out string reason)
        {
            reason=GatherTarget.Nothing;
            if(!to || !to.Waits) return Progress.Done;
            if(!loaded)
            {
                if(host.Seconds<until) return Progress.Running;
                var what=host.Carried(actor.Lot,to);
                if(what==Item.Count) return Progress.Done;
                loaded=true;
                actor.Toils=null;
                actor.Carries=what;
                actor.Doing=Words;
                var edge=to.Closest(actor.transform.position);
                var way=Vector3.Scale(actor.transform.position-edge,new Vector3(1,0,1));
                reason="Немає шляху до будови";
                return Go(edge+(way.sqrMagnitude>.04f?way.normalized:-to.transform.forward)*.95f)?Progress.Running:Progress.Failed;
            }
            var now=Walk();
            if(now!=Progress.Done) { reason="Немає шляху до будови"; return now; }
            host.Unload(actor,to);
            return Progress.Done;
        }
        public override void Interrupt() { base.Interrupt(); loaded=false; }
    }

    // One piece of work at the workshop of the household, or with bare hands beside the chest.
    internal sealed class MakeTarget : Errander
    {
        readonly WorldSite at;
        readonly Recipe recipe;
        double done;
        internal MakeTarget(HamletServer host,Relative actor,WorldSite at,Recipe recipe) : base(host,actor) { this.at=at; this.recipe=recipe; if(at) goal=at.access.position; }
        bool Bare=>recipe.station==SiteKind.Hands;
        protected override string Words=>"Робить для будови:  "+Labels.Name(recipe.product).ToLower();
        public override bool Available(out string reason) { reason="Немає шляху до майстерні"; return at && (Bare || !at.Shop.Busy) && HamletServer.Reachable(actor,at); }
        public override bool Begin(out string reason)
        {
            base.Begin(out reason);
            reason="Майстерня зайнята";
            var store=host.StoreOf(actor.Lot);
            if(!Bare && !at.Shop.Start(store,recipe,host.Seconds,(float)host.PaceOf(actor))) return false;
            done=Bare?host.Seconds+recipe.hours*3600/host.PaceOf(actor):at.Shop.Finish;
            actor.Toils=at.transform;
            actor.Craft=recipe.station;
            return true;
        }
        public override Progress Poll(out string reason)
        {
            reason="Немає місця";
            if(host.Seconds<done) return Progress.Running;
            if(Bare && !host.Whittle(actor,recipe)) return Progress.Failed;
            if(!Bare) host.Practice(actor,Skill.Crafting,recipe.hours*host.farm.xpPerHour);
            return Progress.Done;
        }
    }

    public sealed partial class HamletServer
    {
        // [ТЕСТ] Pieces a relative carries at once, and how much has to lie there before he goes.
        const int Armful=40, Enticing=12;
        internal double PaceOf(Relative r)=>PaceOf(r.Skills,r.Lot)*farm.helperPace*MoodPace(r);

        // The thing of which the chest has most for this place, or nothing.
        internal Item Carried(int lot,Building b)
        {
            var store=StoreOf(lot);
            var best=Item.Count;
            int most=0;
            if(store!=null) foreach(var p in b.Owed) { int n=Mathf.Min(p.n,store[p.item]); if(n>most) { most=n; best=p.item; } }
            return best;
        }
        int AtHand(int lot,Building b) { var store=StoreOf(lot); int sum=0; if(store!=null) foreach(var p in b.Owed) sum+=Mathf.Min(p.n,store[p.item]); return sum; }
        static int Left(Building b) { int sum=0; foreach(var p in b.Owed) sum+=p.n; return sum; }
        internal void Unload(Relative r,Building b)
        {
            int n=Stack(b,StoreOf(r.Lot),PaceOf(r),Armful,null,r);
            if(n==0) return;
            r.Collected+=n;
            Deed(r.Household,Course.Administration,n);
        }
        internal bool Whittle(Relative r,Recipe recipe)
        {
            var store=StoreOf(r.Lot);
            if(store==null) return false;
            var after=store.Copy();
            if(!after.Spend(recipe) || !after.Add(recipe.product,recipe.count)) return false;
            store.Commit(after);
            Practice(r,Skill.Crafting,recipe.hours*farm.xpPerHour);
            SaveSoon();
            return true;
        }

        // What a relative does next for the buildings of his household.
        internal IOrderTarget Chore(Relative r,out string reason)
        {
            reason="Немає настрою працювати";
            if(Refuses(r)) return null;
            reason=GatherTarget.Nothing;
            var list=Pending(r.Lot);
            if(list.Count==0) return null;
            // A full armful first, then what is missing, and at last the few things that lie there.
            foreach(var b in list) if(AtHand(r.Lot,b)>=Mathf.Min(Enticing,Left(b)) && Try(new HaulTarget(this,r,b))) return found;
            string trouble=null;
            foreach(var b in list) foreach(var p in b.Owed)
            {
                if(StoreOf(r.Lot)[p.item]>=p.n) continue;
                if(Source(r,p.item,0,ref trouble) is {} t) return t;
            }
            foreach(var b in list) if(AtHand(r.Lot,b)>0 && Try(new HaulTarget(this,r,b))) return found;
            if(trouble!=null) reason=trouble;
            return null;
        }
        IOrderTarget found;
        bool Try(IOrderTarget t) { found=t; return t.Available(out _); }

        static SiteKind? Origin(Item i)=>i switch
        {
            Item.Wood=>SiteKind.Timber, Item.Stone=>SiteKind.Stone, Item.Ore=>SiteKind.Ore, Item.Clay=>SiteKind.Clay, Item.Coal=>SiteKind.Coal, Item.Hide=>SiteKind.Snare,
            Item.Oak=>SiteKind.Oak, Item.Comb=>SiteKind.Hive, Item.Sulfur=>SiteKind.Sulfur, Item.Saltpeter=>SiteKind.Saltpeter, _=>null
        };
        IOrderTarget Source(Relative r,Item item,int depth,ref string trouble)
        {
            if(depth>4) return null;
            var store=StoreOf(r.Lot);
            if(Origin(item) is {} kind)
            {
                if(kind==SiteKind.Oak && store[Item.SteelAxe]==0) { trouble??="Дуб на бруси бере сталева сокира, покладіть її до скрині"; return null; }
                var place=Closest(r,kind,Act.Work);
                if(place && !store.Fits(item,1)) { trouble=r.Lot<0?"У коморі немає місця":"У скрині немає місця"; return null; }
                if(place && Try(new GatherTarget(this,r,kind))) return found;
            }
            bool busy=false;
            int skill=LevelOf(r,Skill.Crafting);
            // The way that gives most for the material comes first, the bare hands last.
            var ways=new List<Recipe>(Array.FindAll(farm.recipes,x=>x.product==item && x.level<=skill));
            ways.Sort((a,b)=>(a.station==SiteKind.Hands).CompareTo(b.station==SiteKind.Hands)!=0?(a.station==SiteKind.Hands).CompareTo(b.station==SiteKind.Hands):(b.count/(float)Mathf.Max(1,b.a)).CompareTo(a.count/(float)Mathf.Max(1,a.a)));
            foreach(var way in ways)
            {
                var shops=way.station==SiteKind.Hands?new[]{Hearth(r.Lot)}:Array.FindAll(sites,s=>s.kind==way.station && s.Lot==r.Lot);
                if(shops.Length==0) continue;
                if(store.CanMake(way))
                {
                    foreach(var s in shops) if(Try(new MakeTarget(this,r,s,way))) return found;
                    busy=true;
                    continue;
                }
                foreach(var p in FarmConfig.CostOf(way)) if(store[p.item]<p.n && Source(r,p.item,depth+1,ref trouble) is {} t) return t;
            }
            if(!busy) trouble??=$"Для будови бракує:  {Labels.Name(item).ToLower()}  •  {Labels.From(item)}";
            return null;
        }

        // Asks the grown-up people of the household to look after the building. How many have heard it.
        public int CallToBuild(string sender)
        {
            int n=0;
            foreach(var r in Household) if(r.job!=SiteKind.Supply && r.job!=SiteKind.Learn && Command(sender,r,nameof(SiteKind.Supply))) n++;
            return n;
        }

        double supplied;
        // Everything is there: back to the work they had before.
        void SupplyTick()
        {
            bool look=Seconds>=supplied;
            if(look) supplied=Seconds+600;
            foreach(var r in family)
            {
                if(r.job!=SiteKind.Supply || r.Brain==null) continue;
                var q=r.Brain.Orders;
                if(Pending(r.Lot).Count>0) { if(look) { q.ConditionsChanged(); AskAgain(r); } continue; }
                if(q.Get(Kind.Permanent) is {} old) q.Cancel(r.Household,Kind.Permanent,old.OrderId);
                r.job=r.Before ?? (r.feminine?SiteKind.Berries:SiteKind.Timber);
                r.Before=null;
                AskAgain(r);
                Herald(r.Lot,r.Name+(r.feminine?" донесла":" доніс")+" усе для будови й повертається до своєї роботи");
            }
        }
    }
}
