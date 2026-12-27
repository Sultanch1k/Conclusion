using UnityEngine;
using UnityEngine.AI;
using Conclusion.AI;

namespace Conclusion.World
{
    public sealed partial class HamletServer
    {
        long sequence;
        IOrderTarget OrderFor(Relative r,string key,Kind kind)
        {
            if(kind==Kind.Permanent && System.Enum.TryParse(key,out SiteKind job) &&
                job is SiteKind.Berries or SiteKind.Timber or SiteKind.Stone or SiteKind.Ore or SiteKind.Snare)
                return new GatherTarget(this,r,job);
            if(kind==Kind.Permanent && key==nameof(SiteKind.Hunt)) return new HuntTarget(this,r);
            if(kind==Kind.Forced && key is "Sow0" or "Sow1" or "Reap0" or "Reap1")
                return new GatherTarget(this,r,SiteKind.Field,Fields[key.EndsWith("0")?0:1],key.StartsWith("Sow"));
            if(kind!=Kind.Situational) return null;
            if(key=="Sleep" && r.State.Energy<needsConfig.Thresholds.EnergyTarget)
                return Find(r.Context,Act.Sleep);
            return key switch
            {
                "Follow"=>new MoveTarget(this,r,Act.Escort),
                "Guard"=>new MoveTarget(this,r,Act.Guard),
                "Retreat"=>new MoveTarget(this,r,Act.Retreat),
                _=>null
            };
        }

        // A job that was impossible when it was asked for, for example after loading, is asked for again.
        void AskAgain(Relative r)
        {
            var q=r.Brain.Orders;
            if(q.Get(Kind.Permanent)==null && q.RequestGiveOrder(Owner,"job-"+(++sequence),Kind.Permanent,r.job.ToString(),q.Revision,Seconds)) r.Problem=null;
        }

        public bool Command(string sender,Relative r,string key)
        {
            if(!IsServer || sender!=Owner || !r || System.Array.IndexOf(family,r)<0 || string.IsNullOrEmpty(key)) return false;
            if(r.Plight.Down) return false;
            var q=r.Brain.Orders;
            void Cancel(Kind k)
            {
                var order=q.Get(k);
                if(order!=null) q.Cancel(sender,k,order.OrderId);
            }
            if(key=="Resume")
            {
                Cancel(Kind.Forced);
                Cancel(Kind.Situational);
                q.ConditionsChanged();
                r.Problem=null;
                return true;
            }
            var kind=key.StartsWith("Sow") || key.StartsWith("Reap")?Kind.Forced:
                key is "Follow" or "Guard" or "Retreat" or "Sleep"?Kind.Situational:Kind.Permanent;
            bool woken=r.State.ActivityMode==NPCActivityMode.Sleeping && key!="Sleep" && Needs.NeedsSleep(r.State);
            if(!q.RequestGiveOrder(sender,"cmd-"+(++sequence),kind,key,q.Revision,Seconds)) return false;
            if(kind!=Kind.Forced) Cancel(Kind.Forced);
            if(kind!=Kind.Situational) Cancel(Kind.Situational);
            if(woken) { Feel(r,-Kin.wakeUp,"woken"); Report(r.id+(r.feminine?" не виспалася":" не виспався")+" й ображається"); }
            if(kind==Kind.Permanent) r.job=System.Enum.Parse<SiteKind>(key);
            r.Problem=null;
            return true;
        }
    }

    internal sealed class MoveTarget : IOrderTarget
    {
        readonly HamletServer host;
        readonly Relative actor;
        readonly Vector3 post;
        Vector3 destination;
        internal Vector3 Post=>post;
        bool sent;
        double repath;
        int direction=1;
        public bool Finished { get; private set; }
        public Act Action {get;}
        public bool Interruptible=>true;
        public int MinimumAge=>Action==Act.Guard?16:6;
        public float Distance=>Vector3.Distance(actor.transform.position,destination);

        public MoveTarget(HamletServer host,Relative actor,Act action)
        {
            this.host=host;
            this.actor=actor;
            Action=action;
            post=action==Act.Retreat ? host.Pantry.access.position+Vector3.right*2 : action==Act.Guard && actor.Post.HasValue ? actor.Post.Value : host.player.transform.position;
        }
        public bool Available(out string reason)
        {
            reason="Недоступний маршрут";
            return actor.Agent.isOnNavMesh;
        }
        public bool Reserve(out string reason)=>Available(out reason);
        public bool Begin(out string reason)=>Available(out reason);
        public Progress Approach(out string reason)=>Available(out reason)?Progress.Done:Progress.Failed;

        public Progress Poll(out string reason)
        {
            reason="Маршрут заблоковано";
            var agent=actor.Agent;
            if(!agent.isOnNavMesh) return Progress.Failed;
            Vector3 goal=post;
            if(Action==Act.Escort)
            {
                goal=host.player.transform.position;
                if(Vector3.Distance(actor.transform.position,goal)<host.farm.followGap)
                {
                    if(sent) agent.ResetPath();
                    sent=false;
                    return Progress.Running;
                }
            }
            else if(sent && !agent.pathPending && Distance<=host.reach)
            {
                if(Action==Act.Retreat)
                {
                    Finished=true;
                    return Progress.Done;
                }
                direction*=-1;
                sent=false;
            }
            if(Action==Act.Guard) goal+=Vector3.right*(host.farm.patrolRadius*direction);
            if(!sent || (Action==Act.Escort && host.Seconds>=repath && (goal-destination).sqrMagnitude>.25f))
            {
                var path=new NavMeshPath();
                if(!NavMesh.SamplePosition(goal,out var hit,2,NavMesh.AllAreas) ||
                   !agent.CalculatePath(hit.position,path) || path.status!=NavMeshPathStatus.PathComplete ||
                   !agent.SetPath(path))
                    return Progress.Failed;
                agent.isStopped=false;
                destination=hit.position;
                repath=host.Seconds+host.gameSecondsPerSecond*host.Speed*.25;
                sent=true;
            }
            return !agent.pathPending && agent.pathStatus!=NavMeshPathStatus.PathComplete ? Progress.Failed : Progress.Running;
        }

        public void Complete()=>Interrupt();
        public void Interrupt()
        {
            if(sent && actor.Agent && actor.Agent.isOnNavMesh) actor.Agent.ResetPath();
            sent=false;
        }
    }
}
