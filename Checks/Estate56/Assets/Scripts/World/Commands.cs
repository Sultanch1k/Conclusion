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
                job is SiteKind.Berries or SiteKind.Timber or SiteKind.Stone or SiteKind.Ore or SiteKind.Snare or SiteKind.Clay or SiteKind.Coal or SiteKind.Hive)
                return new GatherTarget(this,r,job);
            if(kind==Kind.Permanent && key==nameof(SiteKind.Supply)) return Pending(r.Lot).Count==0?null:new SupplyTarget(this,r);
            if(kind==Kind.Permanent && key==nameof(SiteKind.Hunt)) return new HuntTarget(this,r);
            if(kind==Kind.Permanent && System.Enum.TryParse(key,out SiteKind counter) && Keeps(counter)) return CounterOf(r.Lot,counter)?new KeepTarget(this,r,counter):null;
            if(kind==Kind.Permanent && key==nameof(SiteKind.Learn)) return r.Learns==null?null:new LearnTarget(this,r);
            if(kind==Kind.Forced)
            {
                bool sow=key.StartsWith("Sow");
                var fields=FieldsOf(r.Lot);
                return (sow || key.StartsWith("Reap")) && int.TryParse(key.Substring(sow?3:4),out int n) && (uint)n<(uint)fields.Length?new GatherTarget(this,r,SiteKind.Field,fields[n],sow):null;
            }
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

        // The true reason in the words of the one who refuses.
        string Why(Relative r,string key,Kind kind)
        {
            if(!r.Agent.isOnNavMesh) return "не може вибратися з цього місця";
            if(OrderFor(r,key,kind) is not {} t || t.Available(out var why) || string.IsNullOrEmpty(why)) return null;
            return why==GatherTarget.Nothing?"поруч немає чого взяти":char.ToLower(why[0])+why[1..];
        }
        string WhyNoSupply(Relative r)
        {
            if(Pending(r.Lot).Count==0) return "жодна споруда не чекає на матеріали";
            Chore(r,out var why);
            return why==null || why==GatherTarget.Nothing?"поруч немає чого взяти":why;
        }

        // A job that was impossible when it was asked for, for example after loading, is asked for again.
        void AskAgain(Relative r)
        {
            var q=r.Brain.Orders;
            if(q.Get(Kind.Permanent)==null && q.RequestGiveOrder(r.Household,"job-"+(++sequence),Kind.Permanent,r.job.ToString(),q.Revision,Seconds)) r.Problem=null;
        }

        // The player at this computer. A guest is only sure that his words have gone, the host answers when they cannot be done.
        public bool Command(string sender,Relative r,string key)
        {
            if(!Visiting) return Order(sender,r,key)==null;
            if(sender!=Owner || !r || !Ours(r.Lot) || Helpless || IsFallen(r.transform) || !Link.Current) return false;
            Link.Current.AskOrder(r.id,key);
            return true;
        }
        // Null when it is done, otherwise the reason.
        internal string Order(string sender,Relative r,string key)
        {
            const string No="зараз не вийде";
            if(!IsServer || !r || System.Array.IndexOf(family,r)<0 || r.Household!=sender || r.Brain==null || string.IsNullOrEmpty(key)) return No;
            if(r.Plight.Down) return "потребує допомоги";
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
                return null;
            }
            // Nobody hears a voice from afar. After loading the old orders come back without one.
            bool walks=key is "Follow" or "Guard" or "Retreat";
            if(LeaderOf(r)==null?walks:!Present(r,farm.commandRange)) return "задалеко, не чує";
            var kind=key.StartsWith("Sow") || key.StartsWith("Reap")?Kind.Forced:
                walks || key=="Sleep"?Kind.Situational:Kind.Permanent;
            bool woken=r.State.ActivityMode==NPCActivityMode.Sleeping && key!="Sleep" && Needs.NeedsSleep(r.State);
            if(!q.RequestGiveOrder(sender,"cmd-"+(++sequence),kind,key,q.Revision,Seconds)) return kind==Kind.Forced?"поле ще не готове або бракує насіння":key=="Sleep"?"немає вільного ліжка або ще не час спати":key==nameof(SiteKind.Supply)?WhyNoSupply(r):key==nameof(SiteKind.Hunt)?"потрібні лук і стріли в запасах":key==nameof(SiteKind.Learn)?r.Learns==null?"спершу потрібна книжка":"для науки потрібна вільна лава вдома":System.Enum.TryParse(key,out SiteKind shut) && Keeps(shut)?"до закладу зараз не дістатися":Why(r,key,kind) ?? No;
            if(kind!=Kind.Forced) Cancel(Kind.Forced);
            if(kind!=Kind.Situational) Cancel(Kind.Situational);
            if(woken) { Feel(r,-Kin.wakeUp,"woken"); Herald(r.Lot,r.Name+(r.feminine?" не виспалася":" не виспався")+" й ображається"); }
            if(kind==Kind.Permanent)
            {
                var job=System.Enum.Parse<SiteKind>(key);
                bool passing=r.job is SiteKind.Learn or SiteKind.Supply;
                if((job==SiteKind.Learn && r.job!=SiteKind.Supply || (job==SiteKind.Supply || Keeps(job) && !Keeps(r.job)) && !passing) && r.job!=job) r.Before=r.job;
                r.job=job;
            }
            r.Problem=null;
            return null;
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
            post=action==Act.Retreat ? (Lands.IsRoom(actor.Lot)?Lands.CellOf(actor.Lot)+new Vector3(actor.feminine?-.8f:.8f,0,-.6f):host.Hearth(actor.Lot).access.position+Vector3.right*2) : action==Act.Guard && actor.Post.HasValue ? actor.Post.Value : host.LeaderOf(actor)?.Place ?? actor.transform.position;
        }
        public bool Available(out string reason)
        {
            reason="Недоступний маршрут";
            return actor.Agent.isOnNavMesh && (Action!=Act.Escort || host.LeaderOf(actor)!=null);
        }
        public bool Reserve(out string reason)=>Available(out reason);
        public bool Begin(out string reason)=>Available(out reason);
        public Progress Approach(out string reason)=>Available(out reason)?Progress.Done:Progress.Failed;

        public Progress Poll(out string reason)
        {
            reason="Маршрут заблоковано";
            var agent=actor.Agent;
            var leader=Action==Act.Escort?host.LeaderOf(actor):null;
            if(!agent.isOnNavMesh || Action==Act.Escort && leader==null) return Progress.Failed;
            Vector3 goal=post;
            if(Action==Act.Escort)
            {
                goal=leader.Place;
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
                   !host.Head(agent,hit.position,path))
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
