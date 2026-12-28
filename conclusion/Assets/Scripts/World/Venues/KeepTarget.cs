using System;
using UnityEngine;
using UnityEngine.AI;
using Conclusion.AI;

namespace Conclusion.World
{
    // A relative keeps the shop, the tavern or the school of the household during its hours, and goes about his former work in the others.
    internal sealed class KeepTarget : IOrderTarget
    {
        readonly HamletServer host;
        readonly Relative actor;
        readonly SiteKind kind;
        GatherTarget spare;
        WorldSite place;
        bool serves, sent;
        double giveUp;
        internal KeepTarget(HamletServer host,Relative actor,SiteKind kind) { this.host=host; this.actor=actor; this.kind=kind; }

        Standing Post=>place?place.Premises?.keeper:null;
        public Act Action=>Act.Work;
        public int MinimumAge=>12;
        public bool Interruptible=>true;
        public float Distance=>!serves?spare?.Distance ?? float.PositiveInfinity:Post?Flat(Post.transform.position):float.PositiveInfinity;
        float Flat(Vector3 to) { to-=actor.transform.position; to.y=0; return to.magnitude; }

        public bool Available(out string reason)
        {
            reason="Немає настрою працювати";
            if(host.Refuses(actor)) return false;
            reason="Спершу збудуйте:  "+Labels.Station(kind).ToLower();
            place=host.CounterOf(actor.Lot,kind);
            if(!place) return false;
            serves=host.OpenSoon(kind);
            if(serves)
            {
                reason="За прилавком уже хтось є";
                return Post && (place.Occupant==actor.id || place.CanReserve(actor.id,Act.Work,out _));
            }
            spare=new GatherTarget(host,actor,HamletServer.Spare(actor));
            return spare.Available(out reason);
        }
        public bool Reserve(out string reason)
        {
            if(!serves) return spare.Reserve(out reason);
            reason="За прилавком уже хтось є";
            return place && (place.Occupant==actor.id || place.TryReserve(actor.id,Act.Work,out reason));
        }
        public Progress Approach(out string reason)
        {
            if(!serves) return spare.Approach(out reason);
            reason="Немає шляху до прилавка";
            var agent=actor.Agent;
            if(!agent.isOnNavMesh || !Post || !place.Holds(actor.id,Act.Work)) return Progress.Failed;
            if(!sent)
            {
                var path=new NavMeshPath();
                if(!NavMesh.SamplePosition(Post.transform.position,out var ground,.6f,NavMesh.AllAreas) || !agent.CalculatePath(ground.position,path) || path.status!=NavMeshPathStatus.PathComplete || !agent.SetPath(path)) return Progress.Failed;
                agent.isStopped=false;
                sent=true;
                giveUp=host.Seconds+host.routeTimeout*Math.Max(1,host.Speed)*3;
            }
            if(!agent.pathPending && Distance<=Mathf.Max(.7f,host.reach)) return Progress.Done;
            return host.Seconds>giveUp?Progress.Failed:Progress.Running;
        }
        public bool Begin(out string reason)
        {
            if(!serves) return spare.Begin(out reason);
            reason="Немає доступу";
            if(!place || !place.Holds(actor.id,Act.Work)) return false;
            actor.Agent.ResetPath();
            actor.Problem=null;
            actor.Keeps=place;
            return true;
        }
        public Progress Poll(out string reason)
        {
            // The hour to open has come: this visit to the forest is over.
            if(!serves) { var went=spare.Poll(out reason); return went==Progress.Running && host.OpenSoon(kind)?Progress.Done:went; }
            reason="Прилавок покинуто";
            if(!place || !Post || !place.Holds(actor.id,Act.Work) || actor.Keeps!=place) return Progress.Failed;
            return host.OpenSoon(kind)?Progress.Running:Progress.Done;
        }
        public void Complete()=>Interrupt();
        public void Interrupt()
        {
            if(!serves) { spare?.Interrupt(); return; }
            if(sent && actor.Agent && actor.Agent.isOnNavMesh) actor.Agent.ResetPath();
            sent=false;
            actor.Keeps=null;
            if(place) place.Release(actor.id,Act.Work);
        }
    }
}
