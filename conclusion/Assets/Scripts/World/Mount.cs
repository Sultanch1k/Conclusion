using UnityEngine;

namespace Conclusion.World
{
    // A saddle horse on the screen. It carries whoever has it "in hand" and, when he has got down, waits where it was left.
    // The rules of riding are in HamletServer.Lead, everybody draws the horse for himself.
    [DefaultExecutionOrder(60)]
    public sealed class Mount : MonoBehaviour
    {
        public Transform model, body, head, tail;
        [Tooltip("Front left, front right, hind left, hind right")] public Transform[] thighs, shins;
        [Tooltip("In the space of the horse")] public Vector3 saddle=new(0,1.50f,.05f), stirrup=new(.30f,.80f,.13f), reins=new(.09f,1.60f,.42f);
        public float stride=2.3f, swing=27, fold=46;
        public AudioSource source;
        public AudioClip[] hoofs={};
        public AudioClip neigh;
        static Mount look;
        static readonly Color[] coats={new(.54f,.32f,.19f),new(.30f,.21f,.17f),new(.72f,.69f,.64f),new(.70f,.47f,.26f)};
        VillagerPose rider;
        Transform hips, leftUp, leftLow, leftFoot, rightUp, rightLow, rightFoot, leftArm, leftFore, leftHand, rightArm, rightFore, rightHand;
        float phase, pace, graze, left;
        int beat;
        Vector3 bodyRest;
        public bool Ridden { get; private set; }
        public float Pace=>pace;

        void Awake() { bodyRest=body.localPosition; }

        internal static Mount Under(VillagerPose who,Mount old)
        {
            if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null) return null;
            if(!old)
            {
                if(!look) look=Resources.Load<GameObject>("Horse")?.GetComponent<Mount>();
                if(!look) return null;
                old=Instantiate(look,who.transform.position,who.figure.rotation);
                old.name="Horse of "+who.name;
                old.rider=who;
                old.Colour(Mathf.Abs(Animator.StringToHash(who.name))%coats.Length);
                old.Bones(who.animator);
            }
            old.Ridden=true;
            old.Play(old.neigh,.55f);
            return old;
        }
        void Colour(int n)
        {
            if(n==0) return;
            var tint=new MaterialPropertyBlock();
            tint.SetColor("_BaseColor",coats[n]);
            foreach(var r in GetComponentsInChildren<MeshRenderer>())
                for(int i=0;i<r.sharedMaterials.Length;i++) if(r.sharedMaterials[i].name=="Horse") r.SetPropertyBlock(tint,i);
        }
        void Bones(Animator a)
        {
            Transform B(HumanBodyBones b)=>a.GetBoneTransform(b);
            hips=B(HumanBodyBones.Hips);
            leftUp=B(HumanBodyBones.LeftUpperLeg); leftLow=B(HumanBodyBones.LeftLowerLeg); leftFoot=B(HumanBodyBones.LeftFoot);
            rightUp=B(HumanBodyBones.RightUpperLeg); rightLow=B(HumanBodyBones.RightLowerLeg); rightFoot=B(HumanBodyBones.RightFoot);
            leftArm=B(HumanBodyBones.LeftUpperArm); leftFore=B(HumanBodyBones.LeftLowerArm); leftHand=B(HumanBodyBones.LeftHand);
            rightArm=B(HumanBodyBones.RightUpperArm); rightFore=B(HumanBodyBones.RightLowerArm); rightHand=B(HumanBodyBones.RightHand);
        }
        // The rider is where the host says, the horse is under him.
        internal void Carry(float speed,float hop)
        {
            transform.SetPositionAndRotation(rider.transform.position+Vector3.up*hop,rider.figure.rotation);
            pace=Mathf.MoveTowards(pace,speed,Time.deltaTime*16);
            rider.figure.position=transform.TransformPoint(saddle+Vector3.up*(body.localPosition.y-bodyRest.y))-(hips.position-rider.figure.position);
        }
        internal void Rest() { Ridden=false; left=Time.time; spot=transform.position; aside=0; }
        // He gets down on the left, the horse makes a step to its right.
        Vector3 spot;
        float aside;
        void Yield(float dt)
        {
            if(aside>=1) return;
            aside=Mathf.Min(1,aside+dt*2.2f);
            var at=spot+transform.right*(.95f*Mathf.SmoothStep(0,1,aside));
            if(Physics.Raycast(at+Vector3.up*1.6f,Vector3.down,out var ground,3.2f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && Mathf.Abs(ground.point.y-spot.y)<.8f) at.y=ground.point.y;
            transform.position=at;
        }

        void LateUpdate()
        {
            float dt=Time.deltaTime;
            if(!Ridden)
            {
                pace=Mathf.MoveTowards(pace,0,dt*16);
                // Left alone for long it goes home by itself. It comes to the whistle all the same.
                if(!rider || Time.time-left>300 || (rider.transform.position-transform.position).sqrMagnitude>90*90) { Destroy(gameObject); return; }
                Yield(dt);
            }
            float run=Mathf.InverseLerp(6.5f,9.5f,pace), go=Mathf.Clamp01(pace/1.2f);
            phase+=pace*dt/(stride*Mathf.Lerp(.8f,1.75f,run));
            for(int i=0;i<4;i++)
            {
                float trot=i is 0 or 3?0:.5f, gallop=i switch{0=>0,1=>.12f,2=>.52f,_=>.64f};
                float p=(phase+Mathf.Lerp(trot,gallop,run))*Mathf.PI*2;
                float reach=Mathf.Sin(p)*swing*(1+.55f*run)*go, lift=Mathf.Max(0,Mathf.Cos(p))*fold*(1+.5f*run)*go;
                thighs[i].localRotation=Quaternion.Euler(-reach+(i<2?-lift*.35f:lift*.08f),0,0);
                shins[i].localRotation=Quaternion.Euler(lift,0,0);
            }
            float bob=Mathf.Sin(phase*Mathf.PI*2*(run>.5f?1:2));
            body.localPosition=bodyRest+Vector3.up*(bob*Mathf.Lerp(.022f,.075f,run)*go);
            body.localRotation=Quaternion.Euler(bob*3.5f*run,0,0);
            bool eats=!Ridden && Mathf.PerlinNoise(Time.time*.12f,transform.position.x)>.4f;
            graze=Mathf.MoveTowards(graze,eats?1:0,dt*.8f);
            head.localRotation=Quaternion.Euler(Mathf.SmoothStep(0,1,graze)*62+run*16+bob*4*go,(1-graze)*(1-go)*Mathf.Sin(Time.time*.6f+transform.position.z)*9,0);
            tail.localRotation=Quaternion.Euler(-run*42,Mathf.Sin(Time.time*(2+4*run))*(7+5*go),0);
            int now=Mathf.FloorToInt(phase*2);
            if(now!=beat) { beat=now; if(pace>1 && hoofs.Length>0) Play(hoofs[Random.Range(0,hoofs.Length)],Mathf.Lerp(.4f,.85f,pace/11)); }
            if(!Ridden || !rider) return;
            // Feet in the stirrups, hands on the reins.
            for(int s=-1;s<=1;s+=2)
            {
                var foot=transform.TransformPoint(new Vector3(stirrup.x*s,stirrup.y+body.localPosition.y-bodyRest.y,stirrup.z));
                var knee=transform.forward*1.1f+transform.right*(s*.55f);
                if(s<0) HandView.Reach(leftUp,leftLow,leftFoot,foot,knee,1); else HandView.Reach(rightUp,rightLow,rightFoot,foot,knee,1);
                var fist=transform.TransformPoint(new Vector3(reins.x*s,reins.y+body.localPosition.y-bodyRest.y,reins.z));
                var elbow=-transform.up+transform.right*(s*.5f);
                if(s<0) HandView.Reach(leftArm,leftFore,leftHand,fist,elbow,1); else HandView.Reach(rightArm,rightFore,rightHand,fist,elbow,1);
            }
        }
        void Play(AudioClip clip,float volume)
        {
            if(!clip || !source) return;
            source.pitch=Random.Range(.94f,1.06f);
            source.PlayOneShot(clip,volume*Loudness.Get(Mix.Effects));
        }
    }
}
