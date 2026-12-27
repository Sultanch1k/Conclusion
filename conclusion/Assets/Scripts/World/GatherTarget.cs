using UnityEngine;
using UnityEngine.AI;
using Conclusion.AI;

namespace Conclusion.World
{
    // One persistent job, a fresh reservation and route for each visit.
    internal sealed class GatherTarget : IOrderTarget
    {
        readonly Relative actor;
        readonly HamletServer host;
        readonly SiteKind job;
        internal const string Nothing="Немає доступного ресурсу";
        readonly WorldSite field;
        readonly bool sowing;
        // The place of this visit. It differs from the order while the ordered resource grows back.
        WorldSite plot;
        bool sow, instead;
        int collected;
        double previous;
        WorldSite site;
        bool routed;
        double lastMove;
        float bestDistance;
        public Act Action => Act.Work;
        public int MinimumAge => job == SiteKind.Berries ? 6 : 16;
        public float Distance => site ? Vector3.Distance(actor.transform.position,site.access.position) : float.PositiveInfinity;
        public bool Interruptible => true;
        public GatherTarget(HamletServer host,Relative actor,SiteKind job,WorldSite plot=null,bool sow=false)
        {
            this.host = host;
            this.actor = actor;
            this.job=job;
            field=plot;
            sowing=sow;
        }
        public bool Available(out string reason)
        {
            reason = "Немає настрою працювати";
            if(host.Refuses(actor)) return false;
            reason = Nothing;
            plot=field;
            sow=sowing;
            instead=false;
            if(plot)
            {
                site=plot;
                reason="Перевірте стан поля, насіння та зайнятість";
                return plot.Plot.CanWork(sow,host.StoreOf(actor.Lot)) && plot.CanReserve(actor.id,Act.Work,out _);
            }
            site = host.Closest(actor,job,Act.Work);
            if(!site)
            {
                (site,instead,sow)=host.Alternative(actor,job);
                if(instead) plot=site;
                instead=site;
            }
            else if(!host.StoreOf(actor.Lot).Fits(site.Product,1)) { reason=actor.Lot<0?"У коморі немає місця":"У скрині немає місця"; site=null; }
            return site;
        }
        public bool Reserve(out string reason) => site.TryReserve(actor.id,Act.Work,out reason);

        public Progress Approach(out string reason)
        {
            reason = "Немає шляху";
            var agent = actor.Agent;
            if(!agent.isOnNavMesh || !site || !site.Holds(actor.id,Act.Work)) return Progress.Failed;
            if(!routed)
            {
                var path = new NavMeshPath();
                if(!agent.CalculatePath(site.access.position,path) || path.status != NavMeshPathStatus.PathComplete ||
                    !agent.SetPath(path)) return Progress.Failed;
                agent.isStopped = false;
                bestDistance=float.PositiveInfinity;
                lastMove=host.Seconds;
                routed = true;
            }
            if(agent.pathPending) return Progress.Running;
            if(agent.pathStatus != NavMeshPathStatus.PathComplete) return Progress.Failed;
            if(Distance <= host.reach && agent.remainingDistance <= host.reach) return Progress.Done;
            if(agent.remainingDistance<bestDistance-.1f)
            {
                bestDistance=agent.remainingDistance;
                lastMove=host.Seconds;
            }
            return !agent.hasPath || host.Seconds-lastMove>host.routeTimeout ? Progress.Failed : Progress.Running;
        }
        public bool Begin(out string reason)
        {
            reason = "Немає доступу";
            if(!site.Holds(actor.id,Act.Work) || Distance > host.reach) return false;
            if(plot && !plot.Plot.Begin(sow,host.StoreOf(actor.Lot))) return false;
            previous=host.Seconds;
            collected=actor.Collected;
            actor.ActiveSite=site;
            actor.Problem = null;
            actor.Agent.ResetPath();
            return true;
        }
        public Progress Poll(out string reason)
        {
            reason = "Збір перервано";
            if(!site || !site.Holds(actor.id,Act.Work) || Distance > host.reach) return Progress.Failed;
            double dt=host.Seconds-previous;
            previous=host.Seconds;
            var result=host.Produce(site,actor,dt,out reason);
            if(result!=Progress.Running || !instead || plot || actor.Collected==collected) return result;
            // After each piece of other work: is the ordered one possible again?
            collected=actor.Collected;
            return host.Closest(actor,job,Act.Work)?Progress.Done:result;
        }
        public void Complete() => Interrupt();
        public void Interrupt()
        {
            if(routed && actor.Agent && actor.Agent.isOnNavMesh) actor.Agent.ResetPath();
            if(site) site.Release(actor.id,Act.Work);
            actor.ActiveSite=null;
            routed = false;
            site = null;
        }
    }
}
