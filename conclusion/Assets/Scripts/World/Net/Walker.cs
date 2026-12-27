using UnityEngine;

namespace Conclusion.World
{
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

        public void Move(CharacterController body,Vector3 velocity,float gravity,float dt)
        {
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
