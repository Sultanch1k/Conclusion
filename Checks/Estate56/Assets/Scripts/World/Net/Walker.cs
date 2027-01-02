using UnityEngine;

namespace Conclusion.World
{
    // A guest walks ahead of the answer, so the two places always differ a little. If they keep differing, something stands between them,
    // a fence for example: small steps will never bring him back and he has to be put where the host sees him.
    sealed class Drift
    {
        const float Patience=.9f;
        float since=-1;
        public bool Stuck(float miss,float spare,float now)
        {
            if(miss<=spare+.15f) { since=-1; return false; }
            if(since<0) since=now;
            if(now-since<Patience) return false;
            since=-1;
            return true;
        }
    }

    // Walking and jumping of a person who is led by a player. The host uses it for everybody, a guest for himself ahead of the answer.
    sealed class Walker
    {
        float fall, grounded;
        public bool Airborne { get; private set; }
        public int Jumps { get; private set; }

        public bool Jump(float height,float gravity)
        {
            if(Airborne || Time.time-grounded>.12f) return false;
            fall=Mathf.Sqrt(2*gravity*height);
            Airborne=true;
            Jumps++;
            return true;
        }

        // A long frame goes in short steps, otherwise a stutter in the middle of a jump throws a person onto the roof.
        public void Move(CharacterController body,Vector3 velocity,float gravity,float dt,float float59=float.NegativeInfinity)
        {
            // On the ground a step may be longer: a full server must not work twice as much when it is late.
            float longest=Airborne || velocity.sqrMagnitude>49?1/30f:Link.Current && Link.Current.Crowded?1/14f:1/19f;
            for(int i=0;i<16 && dt>longest;i++,dt-=longest) Step(body,velocity,gravity,longest,float59);
            Step(body,velocity,gravity,dt,float59);
        }
        void Step(CharacterController body,Vector3 velocity,float gravity,float dt,float water)
        {
            // Deep water carries: it lifts softly to the height where one swims.
            float under=water-body.transform.position.y;
            if(under>-.03f)
            {
                grounded=Time.time; Airborne=false; fall=-2;
                body.Move((velocity+Vector3.up*Mathf.Clamp(under*6,-1,2.5f))*dt); return;
            }
            if(body.isGrounded)
            {
                grounded=Time.time;
                if(fall<=0) { Airborne=false; fall=-2; }
            }
            else fall=Mathf.Max(-30,fall-gravity*dt);
            if((body.collisionFlags & CollisionFlags.Above)!=0 && fall>0) fall=0;
            body.Move((velocity+Vector3.up*fall)*dt);
        }
    }
}
