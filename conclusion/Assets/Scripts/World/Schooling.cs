using System;
using Conclusion.AI;
using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    // Ours: a relative learns from a book. He sits down on a bench at home and reads, and goes to eat and to sleep as with any other work.
    internal sealed class LearnTarget : IOrderTarget
    {
        readonly HamletServer host;
        readonly Relative actor;
        WorldSite seat;
        bool sent;
        double previous, giveUp;
        public Act Action=>Act.Work;
        public int MinimumAge=>6;
        public bool Interruptible=>true;
        public float Distance=>seat?Vector3.Distance(actor.transform.position,seat.access.position):float.PositiveInfinity;
        internal LearnTarget(HamletServer host,Relative actor) { this.host=host; this.actor=actor; }

        public bool Available(out string reason)
        {
            reason="Немає настрою вчитися";
            if(host.Refuses(actor)) return false;
            reason="Для науки потрібна вільна лава вдома";
            seat=host.Desk(actor);
            return seat && actor.Learns!=null;
        }
        public bool Reserve(out string reason)
        {
            reason="Лаву вже зайнято";
            if(!seat) return false;
            host.Clear(seat,actor);
            return seat.TryReserve(actor.id,Act.Idle,out _);
        }

        public Progress Approach(out string reason)
        {
            reason="Немає шляху";
            var agent=actor.Agent;
            if(!agent.isOnNavMesh || !seat || !seat.Holds(actor.id,Act.Idle)) return Progress.Failed;
            if(!sent)
            {
                var path=new NavMeshPath();
                if(!agent.CalculatePath(seat.access.position,path) || path.status!=NavMeshPathStatus.PathComplete || !agent.SetPath(path)) return Progress.Failed;
                agent.isStopped=false;
                sent=true;
                giveUp=host.Seconds+host.routeTimeout*Math.Max(1,host.Speed);
            }
            if(!agent.pathPending && Distance<=host.reach) return Progress.Done;
            return host.Seconds>giveUp?Progress.Failed:Progress.Running;
        }
        public bool Begin(out string reason)
        {
            reason="Лаву вже зайнято";
            if(!seat || !seat.Holds(actor.id,Act.Idle)) return false;
            actor.Agent.ResetPath();
            actor.Problem=null;
            actor.Seat=seat;
            actor.Reading=true;
            previous=host.Seconds;
            return true;
        }
        public Progress Poll(out string reason)
        {
            reason="Науку перервано";
            // The owner of the house has asked for the place.
            if(!seat || actor.Seat!=seat || !seat.Holds(actor.id,Act.Idle)) return Progress.Failed;
            double dt=host.Seconds-previous;
            previous=host.Seconds;
            return host.Read(actor,dt)?Progress.Done:Progress.Running;
        }
        public void Complete()=>Interrupt();
        public void Interrupt()
        {
            if(sent && actor.Agent && actor.Agent.isOnNavMesh) actor.Agent.ResetPath();
            sent=false;
            actor.Reading=false;
            if(seat) seat.Release(actor.id,Act.Idle);
            if(actor.Seat==seat) actor.Seat=null;
            seat=null;
        }
    }

    public sealed partial class HamletServer
    {
        // Relatives do not work at the bench, so there is no book about it for them.
        public static readonly Skill[] Books={Skill.Farming,Skill.Mining,Skill.Survival,Skill.Melee,Skill.Shooting};
        public int BookPrice(Relative r,Skill s)=>School.book*(LevelOf(r,s)+1);
        public float ReadShare(Relative r)=>r.Learns==null?0:Mathf.Clamp01(1-(float)(r.LearnLeft/(School.reading*3600)));
        // Null when the book can be given, otherwise the reason in plain words.
        public string NoBook(Relative r,Skill s)
        {
            if(!r || Array.IndexOf(Books,s)<0) return "Такої книжки немає";
            if(r.Learns!=null) return "Спершу дочитає цю";
            if(LevelOf(r,s)>=School.most) return "Далі вчить лише праця";
            if(LeaderOf(r) is not {} f || f.Bag[Item.Coin]<BookPrice(r,s)) return "Бракує монет";
            return null;
        }

        public string GiveBook(string sender,Relative r,Skill s)
        {
            if(!Active || !r || Helpless || (Visiting?sender!=Owner || !Ours(r.Lot) || !Link.Current:sender!=r.Household)) return "Зараз не вийде";
            var no=NoBook(r,s);
            if(no!=null) return no;
            if(Visiting) { Link.Current.AskBook(r.id,s); return null; }
            return Lend(r,s);
        }
        string Lend(Relative r,Skill s)
        {
            var no=NoBook(r,s);
            if(no!=null) return no;
            if(!Desk(r)) return "Для науки потрібна вільна лава вдома";
            if(r.Plight.Down) return "Зараз не до науки";
            if(!Present(r,farm.commandRange)) return "Задалеко, не чує";
            int price=BookPrice(r,s);
            r.Learns=s;
            r.LearnLeft=School.reading*3600;
            r.LearnTo=LevelOf(r,s)+1;
            if(Order(r.Household,r,nameof(SiteKind.Learn)) is {} trouble) { r.Learns=null; r.LearnLeft=0; return r.Name+":  "+trouble; }
            LeaderOf(r).Bag.Take(Item.Coin,price);
            SaveSoon();
            return null;
        }

        // The nearest bench at home where one can read. Whoever only has a rest gives up his place, a reader does not.
        internal WorldSite Desk(Relative r)
        {
            WorldSite best=null;
            float near=float.PositiveInfinity;
            foreach(var s in sites)
            {
                if(!s || s.kind!=SiteKind.Seat || s.Lot!=r.Lot || !s.CanReserve(r.id,Act.Idle,out _) && !Idler(s,r) && !(r.Seat==s && s.Holds(r.id,Act.Idle))) continue;
                float far=(s.access.position-r.transform.position).sqrMagnitude;
                if(far<near) { near=far; best=s; }
            }
            return best;
        }
        Relative Idler(WorldSite seat,Relative but)=>Array.Find(family,x=>x!=but && x.Seat==seat && !x.Reading);
        internal void Clear(WorldSite seat,Relative by)
        {
            if(Idler(seat,by) is not {} idle || !idle) return;
            idle.Seat=null;
            seat.Release(idle.id,Act.Idle);
        }
        internal string ServeBook(Visitor v,string id,byte skill)
        {
            var r=OwnKin(v,id);
            if(!r) return "Це не ваша родина";
            if(v.Fighter.Helpless) return "Ви поранені";
            return Lend(r,(Skill)skill) ?? r.Name+" береться за книжку";
        }

        // From a file or a letter.
        internal static void Reopen(Relative r,PersonData p)
        {
            r.Learns=Enum.TryParse(p.learns,out Skill s) && Array.IndexOf(Books,s)>=0 && p.learnLeft>0?s:null;
            r.LearnLeft=r.Learns==null?0:p.learnLeft;
            r.LearnTo=r.Learns==null?0:p.learnTo;
            r.Before=Enum.TryParse(p.before,out SiteKind job)?job:null;
        }

        // True when the last page has been turned.
        internal bool Read(Relative r,double elapsed)
        {
            if(r.Learns is not {} s) return true;
            r.LearnLeft-=elapsed*(r.Nature.Has("Smart")?Kin.smart:1)*MoodPace(r)*Schooled(r.Lot);
            if(r.LearnLeft>0) return false;
            // The book is worth the level that was paid for. Whoever has got there by work meanwhile finds a little more in it.
            int to=Mathf.Clamp(r.LearnTo,1,Mathf.Min(School.most,farm.levels.Length));
            if(LevelOf(r,s)<to) r.Skills.xp[(int)s]=farm.levels[to-1];
            else r.Skills.xp[(int)s]+=School.known;
            r.Learns=null;
            r.LearnLeft=0;
            Feel(r,Kin.praise);
            Herald(r.Lot,$"{r.Name} {(r.feminine?"прочитала":"прочитав")} книжку  •  {Labels.Name(s)}: рівень {LevelOf(r,s)}");
            SaveSoon();
            return true;
        }
        // With the book read everybody goes back to the work he had before.
        void BookTick()
        {
            foreach(var r in family)
            {
                if(r.job!=SiteKind.Learn || r.Learns!=null || r.Brain==null) continue;
                var q=r.Brain.Orders;
                if(q.Get(Kind.Permanent) is {} old) q.Cancel(r.Household,Kind.Permanent,old.OrderId);
                r.job=r.Before ?? (r.feminine?SiteKind.Berries:SiteKind.Timber);
                r.Before=null;
                AskAgain(r);
            }
        }
    }
}
