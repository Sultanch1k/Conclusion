using System;
using UnityEngine;
using UnityEngine.AI;
using Conclusion.AI;

namespace Conclusion.World
{
    // Block 45. Nobody starves beside a full chest: any dish is food, what is raw is cooked, and with an empty chest people go and look for something.
    public sealed partial class HamletServer
    {
        // What the family takes for itself: bread first, the good dishes last. Big fish, beer and mead are the master's.
        static readonly Item[] table={Item.Food,Item.FriedFish,Item.Soup,Item.Borscht};
        internal static Item Portion(Stock store)
        {
            foreach(var i in table) if(store[i]>0) return i;
            return Item.Count;
        }
        // Something that can be cooked from what lies in the store.
        internal Recipe? Cookable(Stock store)
        {
            foreach(var i in table) foreach(var r in farm.recipes)
                if(r.product==i && r.station==SiteKind.Oven && r.first!=Item.BigFish && store.Has(FarmConfig.CostOf(r))) return r;
            return null;
        }
        internal IOrderTarget Meal(Relative r)
        {
            if(Closest(r,SiteKind.Pantry,Act.Eat) is {} chest && chest) return new NavMeshNeedTarget(r.id,r.Agent,chest,Act.Eat,reach);
            return StoreOf(r.Lot)==null?null:new MealTarget(this,r);
        }
        // The stove of the house if there is one, otherwise a fire by the chest.
        internal Transform Stove(Relative r)
        {
            foreach(var s in sites) if(s && s.isActiveAndEnabled && s.kind==SiteKind.Oven && s.Lot==r.Lot && !s.Inner && Reaches(r,s.access.position)) return s.access;
            var hearth=Hearth(r.Lot);
            return hearth && hearth.Lot==r.Lot?hearth.access:null;
        }
        internal bool Reaches(Relative r,Vector3 to)
        {
            var path=new NavMeshPath();
            return r.Agent.isOnNavMesh && r.Agent.CalculatePath(to,path) && path.status==NavMeshPathStatus.PathComplete;
        }
        // Mushrooms, roots and berries: a place not far from home that can be walked to.
        internal Vector3? Forage(Relative r,int turn)
        {
            var bush=Closest(r,SiteKind.Berries,Act.Work);
            if(bush && turn%3!=2) return bush.access.position;
            var home=Hearth(r.Lot)?Hearth(r.Lot).access.position:r.transform.position;
            for(int i=0;i<10;i++)
            {
                var way=Quaternion.Euler(0,(turn*77+i*41+r.id.Length*53)%360,0)*Vector3.forward*(14+i%4*4);
                if(NavMesh.SamplePosition(home+way,out var spot,3,NavMesh.AllAreas) && !House.Around(spot.position) && Reaches(r,spot.position)) return spot.position;
            }
            return r.transform.position;
        }
    }

    // Cooking a meal at home, or looking for one. It ends with a full mouth, the rest goes into the chest.
    internal sealed class MealTarget : IOrderTarget
    {
        // [ТЕСТ] Game seconds of work and what a walk through the wood brings.
        const double Cooking=1500, Searching=2400;
        const int Found=5, Batch=3;
        readonly HamletServer host;
        readonly Relative actor;
        Recipe? recipe;
        Vector3 spot;
        Transform stove;
        bool routed;
        double until, moved;
        float best;
        public MealTarget(HamletServer host,Relative actor) { this.host=host; this.actor=actor; }
        public Act Action=>Act.Eat;
        public int MinimumAge=>6;
        public bool Interruptible=>true;
        public float Distance=>Vector3.Distance(actor.transform.position,spot);
        string Words=>recipe!=null?"Готує їсти":"Шукає їжу";
        public bool Available(out string reason)
        {
            reason="Немає шляху";
            if(!actor.Agent.isActiveAndEnabled || !actor.Agent.isOnNavMesh) return false;
            // After a failure it is tried another way.
            recipe=actor.Foiled%3==1?null:host.Cookable(host.StoreOf(actor.Lot));
            stove=recipe!=null?host.Stove(actor):null;
            if(!stove) recipe=null;
            if((stove?stove.position:host.Forage(actor,actor.Foiled+host.Days)) is not {} at) return false;
            spot=at;
            return true;
        }
        public bool Reserve(out string reason) { reason=null; return true; }
        public Progress Approach(out string reason)
        {
            reason="Немає шляху";
            var agent=actor.Agent;
            if(!agent.isOnNavMesh) return Lost();
            if(!routed)
            {
                var path=new NavMeshPath();
                if(!agent.CalculatePath(spot,path) || path.status!=NavMeshPathStatus.PathComplete || !agent.SetPath(path)) return Lost();
                agent.isStopped=false;
                routed=true;
                best=float.PositiveInfinity;
                moved=host.Seconds;
                actor.Doing=Words;
            }
            if(agent.pathPending) return Progress.Running;
            if(Distance<=host.reach+.4f) return Progress.Done;
            if(agent.remainingDistance<best-.1f) { best=agent.remainingDistance; moved=host.Seconds; }
            return !agent.hasPath || host.Seconds-moved>host.routeTimeout?Lost():Progress.Running;
        }
        Progress Lost() { actor.Foiled++; return Progress.Failed; }
        public bool Begin(out string reason)
        {
            reason=null;
            actor.Agent.ResetPath();
            actor.Problem=null;
            actor.Doing=Words;
            if(stove) { actor.Toils=stove; actor.Craft=SiteKind.Oven; }
            until=host.Seconds+(recipe!=null?Cooking:Searching);
            return true;
        }
        public Progress Poll(out string reason)
        {
            reason=null;
            if(host.Seconds<until) return Progress.Running;
            var store=host.StoreOf(actor.Lot);
            int made=0;
            var what=Item.Food;
            if(recipe is {} pot)
            {
                what=pot.product;
                for(int i=0;i<Batch && store.Has(FarmConfig.CostOf(pot));i++)
                {
                    foreach(var p in FarmConfig.CostOf(pot)) store.Take(p.item,p.n);
                    made+=pot.count;
                }
                // Somebody has taken it from under his hands.
                if(made==0) { reason="Немає з чого варити"; return Lost(); }
            }
            else made=Found;
            for(int left=made-1;left>0 && store.Fits(what,1);left--) store.Add(what,1);
            actor.Foiled=0;
            return Progress.Done;
        }
        public void Complete()=>Interrupt();
        public void Interrupt()
        {
            if(routed && actor.Agent && actor.Agent.isOnNavMesh) actor.Agent.ResetPath();
            routed=false;
            actor.Doing=null;
            actor.Toils=null;
        }
    }
}
