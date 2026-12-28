using System;
using Conclusion.AI;
using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    // LOGIC 4.5: what a relative does without work. Walks around, has a rest, looks at the household, talks.
    internal sealed class LeisureTarget : IOrderTarget
    {
        readonly HamletServer host;
        readonly Relative actor;
        readonly Relative mate;
        readonly Transform look;
        readonly Vector3 goal;
        readonly bool found;
        // A bench at home, if one is free.
        readonly WorldSite seat;
        bool sent;
        double until, giveUp;
        public Act Action { get; }
        public int MinimumAge=>0;
        public bool Interruptible=>true;
        public float Distance=>mate?Vector3.Distance(actor.transform.position,mate.transform.position):Vector3.Distance(actor.transform.position,goal);

        public LeisureTarget(HamletServer host,Relative actor,Act action)
        {
            this.host=host;
            this.actor=actor;
            Action=action;
            goal=actor.transform.position;
            var yard=host.Hearth(actor.Lot).access.position;
            var place=goal;
            switch(action)
            {
                case Act.Idle:
                    if(UnityEngine.Random.value<.7f) seat=Array.Find(host.sites,s=>s && s.kind==SiteKind.Seat && s.Lot==actor.Lot && s.CanReserve(actor.id,Act.Idle,out _));
                    if(!seat) { found=true; return; }
                    place=seat.access.position;
                    break;
                case Act.Wander:
                    var turn=Quaternion.Euler(0,UnityEngine.Random.Range(0,360f),0);
                    place=yard+turn*Vector3.forward*UnityEngine.Random.Range(3f,host.farm.strollRadius);
                    break;
                case Act.Inspect:
                    var things=Array.FindAll(host.sites,s=>s && s.Lot==actor.Lot && s.isActiveAndEnabled && s.kind is SiteKind.Field or SiteKind.Oven or SiteKind.Bench or SiteKind.Pantry && s.Occupant==null);
                    if(things.Length==0) return;
                    var thing=things[UnityEngine.Random.Range(0,things.Length)];
                    look=thing.transform;
                    place=thing.access.position;
                    break;
                case Act.Socialize:
                    mate=Array.Find(host.family,r=>r!=actor && r.Lot==actor.Lot && r.AtLeisure && !r.Listening);
                    if(!mate) return;
                    look=mate.transform;
                    var side=actor.transform.position-mate.transform.position;
                    side.y=0;
                    place=mate.transform.position+(side.sqrMagnitude>.01f?side.normalized:Vector3.right)*1.3f;
                    break;
            }
            found=NavMesh.SamplePosition(place,out var hit,1.5f,NavMesh.AllAreas);
            if(found) goal=hit.position;
        }

        public bool Available(out string reason)
        {
            reason="Немає куди піти";
            return found && actor.Agent.isOnNavMesh;
        }
        public bool Reserve(out string reason)=>Available(out reason);

        double Real(float seconds)=>seconds*host.gameSecondsPerSecond;
        public Progress Approach(out string reason)
        {
            reason="Немає шляху";
            var agent=actor.Agent;
            if(!agent.isOnNavMesh) return Progress.Failed;
            if(Action==Act.Idle && !seat) return Progress.Done;
            if(!sent)
            {
                var path=new NavMeshPath();
                if(!agent.CalculatePath(goal,path) || path.status!=NavMeshPathStatus.PathComplete || !agent.SetPath(path)) return Progress.Failed;
                agent.isStopped=false;
                sent=true;
                giveUp=host.Seconds+Real(25)*host.Speed;
            }
            if(Vector3.Distance(actor.transform.position,goal)<=host.reach) return Progress.Done;
            return host.Seconds>giveUp?Progress.Failed:Progress.Running;
        }

        public bool Begin(out string reason)
        {
            reason=null;
            actor.Problem=null;
            if(actor.Agent.isOnNavMesh) actor.Agent.ResetPath();
            if(seat && seat.TryReserve(actor.id,Act.Idle,out _)) actor.Seat=seat;
            until=host.Seconds+Real(actor.Seat?UnityEngine.Random.Range(12f,24):Action switch { Act.Wander=>UnityEngine.Random.Range(.5f,2), Act.Socialize=>6, Act.Inspect=>4, _=>UnityEngine.Random.Range(3f,6) });
            actor.Gaze=look;
            if(Action==Act.Socialize)
            {
                actor.SpeakUntil=Time.time+3;
                if(mate.AtLeisure) { mate.Gaze=actor.transform; mate.GazeUntil=Time.time+6; }
            }
            return true;
        }

        public Progress Poll(out string reason)
        {
            reason=null;
            // The owner of the house has asked for the place.
            if(seat && !actor.Seat) return Progress.Done;
            if(Action==Act.Socialize && mate && mate.AtLeisure && Time.time>actor.SpeakUntil && mate.GazeUntil>Time.time && mate.SpeakUntil<actor.SpeakUntil) mate.SpeakUntil=mate.GazeUntil;
            return host.Seconds>=until?Progress.Done:Progress.Running;
        }
        public void Complete()=>Interrupt();
        public void Interrupt()
        {
            if(sent && actor.Agent && actor.Agent.isOnNavMesh) actor.Agent.ResetPath();
            sent=false;
            actor.Gaze=null;
            if(actor.Seat) actor.Seat.Release(actor.id,Act.Idle);
            actor.Seat=null;
        }
    }

    public sealed partial class HamletServer
    {
        // When the ordered job has nothing left for a while, a relative does the next useful thing and returns later.
        internal (WorldSite site,bool field,bool sow) Alternative(Relative r,SiteKind ordered)
        {
            if(!farm.helpersAdapt) return default;
            var store=StoreOf(r.Lot);
            bool grown=r.Context==null || r.Context.Age>=16;
            if(grown)
                foreach(bool sow in new[]{false,true})
                    foreach(var f in FieldsOf(r.Lot))
                    {
                        if(f.Plot==null || !f.Plot.CanWork(sow,store) || !f.CanReserve(r.id,Act.Work,out _)) continue;
                        // Seeds for one more sowing stay in the pantry.
                        if(sow && f.Plot.Stage==Phase.Empty && f.Plot.Pick(store) is {} c && store[c.seed]<c.sown*2) continue;
                        // With a full larder of corn they do something else, unless they are told to sow.
                        if(sow && f.Plot.Stage==Phase.Empty && store[Item.Grain]>=farm.plenty) continue;
                        if(Reachable(r,f)) return (f,true,sow);
                    }
            WorldSite best=null;
            int least=int.MaxValue;
            foreach(var kind in new[]{SiteKind.Berries,SiteKind.Timber,SiteKind.Stone,SiteKind.Ore,SiteKind.Snare,SiteKind.Clay})
            {
                if(kind==ordered || kind!=SiteKind.Berries && !grown) continue;
                var s=Closest(r,kind,Act.Work);
                if(!s || !store.Fits(s.Product,1) || store[s.Product]>=least) continue;
                best=s;
                least=store[s.Product];
            }
            return (best,false,false);
        }
        internal static bool Reachable(Relative r,WorldSite s)
        {
            var path=new NavMeshPath();
            return r.Agent.isOnNavMesh && r.Agent.CalculatePath(s.access.position,path) && path.status==NavMeshPathStatus.PathComplete;
        }
    }
}
