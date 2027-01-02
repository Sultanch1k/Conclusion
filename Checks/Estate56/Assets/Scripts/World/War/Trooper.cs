using UnityEngine;

namespace Conclusion.World
{
    // A soldier of one of the two sides. He fights like a robber does, with the same blows, wounds and heart, but he keeps to his party.
    public class Trooper : Bandit
    {
        [Tooltip("Whose man he is")] public Side side;
        public string called="Вояк";
        [Tooltip("He belongs to the court and never leaves it")] public bool royal;
        public override string Breed=>"Trooper";
        public override string Victim=>"вояка";
        // A Rover has his own strength.
        public override float Whole=>Kind.health*(host.Armed(side)?host.farm.taxes.arms:1)*Edge;
        internal override float Force=>Blow;
        // Against players the guards bring their best men. The sergeant is the best of them.
        internal float Edge=1, Blow=1;
        internal bool Elder;
        // Where he has to be now, and where he looks from there.
        internal Vector3 Place, Facing;
        internal float Notice, Leash;
        internal bool Quick, Raised;
        // The one he is lifting.
        internal Transform Tends;
        // He belongs to the party that attacks.
        internal bool Attacks;
        float swoon;
        internal bool Stands=>Alive && gameObject.activeSelf && Doing!=Plan.Leave;

        protected override Species Nature()
        {
            var r=host.farm.war;
            return new Species{name=called,health=r.health,damage=18,interval=1.2f,reach=2,walk=r.walk,run=r.run,notice=r.notices,leash=r.leash,predator=true,loot=Item.Coin,amount=r.loot};
        }
        internal void Post(Vector3 at,Vector3 look,bool attacks,float edge=1,float blow=1,bool elder=false)
        {
            Hone(edge,blow,elder);
            if(Mounted>0) { Mounted=0; weapon=own; Agent.acceleration=quick; Agent.angularSpeed=turns; Agent.radius=wide; }
            if(!gameObject.activeSelf || !Alive) Appear(at,at,look,Plan.Lurk);
            Attacks=attacks;
            Raised=false;
            Tends=null;
            Station(at,look,false,attacks?0:host.farm.war.notices,host.farm.war.leash);
        }
        // A man who is already there keeps the wounds he has.
        internal void Hone(float edge,float blow,bool elder)
        {
            float share=Health/Whole;
            Edge=edge; Blow=blow; Elder=elder;
            if(Alive && gameObject.activeSelf) Health=Whole*share;
        }
        internal void Station(Vector3 at,Vector3 look,bool quick,float notice,float leash)
        {
            if((Place-at).sqrMagnitude>.5f) repath=0;
            Place=at; Facing=look; Quick=quick; Notice=notice; Leash=leash;
        }
        Item own; float quick, turns, wide;
        // Always with a sabre, on a horse of the steppe.
        internal void Saddle(float gallop)
        {
            if(Mounted<=0) { own=weapon; quick=Agent.acceleration; turns=Agent.angularSpeed; wide=Agent.radius; }
            Mounted=gallop; weapon=Item.Sabre; Agent.radius=.8f; Agent.acceleration=30; Agent.angularSpeed=400;
        }
        VillagerPose figure;
        public bool Horsed=>(figure || TryGetComponent(out figure)) && figure.Horse is {} h && h && h.Ridden;
        internal void Vanish() { Tends=null; target=null; gameObject.SetActive(false); }
        internal void Leave(Vector3 to) { if(!Stands) return; Tends=null; Part(to); }
        // A friend has given him a hand.
        internal void Raise(float share)
        {
            var at=transform.position;
            Appear(at,at,at+transform.forward,Plan.Lurk);
            Health=Whole*share;
            Raised=true;
            Spirit.Reset(55);
        }

        internal override void Tick(float dt)
        {
            if(!gameObject.activeSelf) return;
            if(Mood==Mood.Dead) { Rest(); return; }
            cooldown-=dt;
            Spirit.Tick(dt,config.morale);
            // Whoever has lost heart steps back for a while. His party does not lose him for good.
            if(Spirit.Flees && Doing!=Plan.Leave && swoon<=0) { swoon=7; target=null; }
            if(swoon>0) swoon-=dt;
            Land(dt);
            if(Striking) { if(target) { if(Mounted>0 && Flat(transform.position,target.position)>1.8f) Walk(target.position,dt); Face(target.position,dt); } return; }
            bool away=Doing==Plan.Leave;
            target=away || swoon>0?null:host.Foe(this);
            if(target) { Tends=null; TroubleUntil=-1; Fight(dt); return; }
            Aiming=false;
            var goal=away?exit:swoon>0?host.Rear(this):Tends?Tends.position:Place;
            float near=Tends && !away?1.3f:away?2:.9f;
            Mood=away || swoon>0?Mood.Flee:Mood.Calm;
            Agent.speed=(away || swoon>0 || Quick?Run:Kind.walk)*host.Stride;
            if(Flat(transform.position,goal)>near) { Walk(goal,dt); return; }
            if(away) { gameObject.SetActive(false); return; }
            if(Agent.hasPath) Agent.ResetPath();
            Face(Tends?Tends.position:Facing,dt);
        }
        protected override void Finish() => host.Fell(this);
    }
}
