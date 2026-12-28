using UnityEngine;

namespace Conclusion.World
{
    // The king himself. He fights like his soldiers do, but he does not run, and now and then he lifts his sabre for a blow that is felt all around him.
    // Nobody kills him: when his strength is gone he yields.
    public sealed class King : Trooper
    {
        public override string Breed=>"King";
        public override string Victim=>"короля";
        public override float Whole=>host.farm.war.kingHealth*Edge;
        internal override float Force=>base.Force*(host.Dueling?host.farm.war.duelBlow:1);
        float next, lifted;
        // The sabre is up. Whoever stands near has a moment to jump away.
        internal bool Winding=>lifted>0;
        internal void Rise()
        {
            next=host.farm.war.sweepEvery*.6f;
            lifted=0;
            Health=Whole;
        }
        internal override void Tick(float dt)
        {
            if(!gameObject.activeSelf || !Alive) return;
            Spirit.Reset(100);
            var rules=host.farm.war;
            if(lifted>0)
            {
                lifted-=dt;
                if(Agent.isOnNavMesh && Agent.hasPath) Agent.ResetPath();
                Mood=Mood.Attack;
                if(target) Face(target.position,dt*.35f);
                if(lifted<=0) { Blows++; host.Sweep(this); }
                return;
            }
            base.Tick(dt);
            if(!host.KingFights || !target) return;
            next-=dt;
            if(next>0 || Striking || Flat(transform.position,target.position)>rules.sweepReach) return;
            // The weaker he is, the angrier.
            next=rules.sweepEvery*(Health<Whole*.5f?.6f:1);
            lifted=rules.sweepWarn;
            host.Lifted();
        }
        internal override void Suffer(float amount,Vector3 by,Fighter hunter=null,Relative helper=null)
        {
            if(!host.KingFights) return;
            // Soldiers only hold him, it is for the players to break him.
            if(hunter==null) amount*=.3f; else host.Touch(hunter);
            if(amount<Health-1) { base.Suffer(amount,by,hunter,helper); return; }
            Health=1;
            if(hunter!=null) host.Yield();
        }
    }
}
