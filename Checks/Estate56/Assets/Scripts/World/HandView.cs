using System;
using UnityEngine;

namespace Conclusion.World
{
    [Serializable]
    public struct HeldItem
    {
        public Item item;
        public Mesh mesh;
        public Material[] materials;
        [Tooltip("Bulky things rest between both hands")] public bool bulky;
        public float size;
        public Vector3 offset, turn;
        [Tooltip("Fixed in the fist and follows every swing. The place and turn are in the space of the hand bone")] public bool wielded;
        public Vector3 grip;
        public Quaternion lie;
    }

    // Shows the carried item. The axe is part of the character model and is handled by CharacterVisual.
    [DefaultExecutionOrder(50)]
    public sealed partial class HandView : MonoBehaviour
    {
        public HeldItem[] items;
        public VillagerPose pose;
        [Tooltip("From the wrist to the middle of the fist")] public float palm=.10f;
        public Item Shown { get; private set; }=Item.Count;
        public Renderer Model => model;
        [Header("Archery")] public Mesh arrow;
        public Material[] arrowMaterials;
        [Tooltip("The bow without its string and where the string is tied")] public Mesh bareBow;
        public Material[] bareMaterials;
        public Material cord;
        public Vector3 top, bottom;
        [Tooltip("The chest turns the left shoulder to the target")] public float turn=52;
        [Header("Musket, points along the barrel")] public Vector3 butt;
        public Vector3 trigger, fore, muzzle;
        public Quaternion level;
        public ParticleSystem smoke;
        Vector3 gunAt;
        Quaternion gunTurn;
        float recoil;
        int blasts;
        Transform left, right, leftArm, rightArm, leftShoulder, rightShoulder, chest, head;
        MeshRenderer nocked;
        LineRenderer thread;
        Relative relative;
        Bandit bandit;
        Puppet puppet;
        float aim, pull;
        Vector3 way=Vector3.forward;
        MeshFilter shape;
        MeshRenderer model;
        HeldItem current;

        void Awake()
        {
            var a=pose.animator;
            left=a.GetBoneTransform(HumanBodyBones.LeftHand); leftArm=a.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            right=a.GetBoneTransform(HumanBodyBones.RightHand); rightArm=a.GetBoneTransform(HumanBodyBones.RightLowerArm);
            leftShoulder=a.GetBoneTransform(HumanBodyBones.LeftUpperArm); rightShoulder=a.GetBoneTransform(HumanBodyBones.RightUpperArm);
            chest=a.GetBoneTransform(HumanBodyBones.Chest); head=a.GetBoneTransform(HumanBodyBones.Head);
            relative=GetComponent<Relative>();
            bandit=GetComponent<Bandit>();
            var n=new GameObject("Nocked arrow");
            n.transform.SetParent(transform,false);
            n.AddComponent<MeshFilter>().sharedMesh=arrow;
            nocked=n.AddComponent<MeshRenderer>();
            nocked.sharedMaterials=arrowMaterials;
            nocked.enabled=false;
            thread=new GameObject("Bowstring").AddComponent<LineRenderer>();
            thread.transform.SetParent(transform,false);
            thread.sharedMaterial=cord;
            thread.positionCount=3;
            thread.widthMultiplier=.009f;
            thread.enabled=false;
            var g=new GameObject("In hand");
            g.transform.SetParent(transform,false);
            shape=g.AddComponent<MeshFilter>();
            model=g.AddComponent<MeshRenderer>();
            model.enabled=false;
        }

        // Returns how the arms should hold it: 0 free, 1 one fist, 2 both hands.
        public int Show(Item item)
        {
            if(Shown!=item)
            {
                Shown=item;
                current=Array.Find(items,i=>i.item==item && i.mesh);
                model.enabled=current.mesh;
                thread.enabled=item==Item.Bow && bareBow && current.mesh;
                if(thread.enabled)
                {
                    current.mesh=bareBow;
                    current.materials=bareMaterials;
                }
                if(current.mesh)
                {
                    shape.sharedMesh=current.mesh;
                    model.sharedMaterials=current.materials;
                    model.transform.localScale=Vector3.one*current.size;
                }
            }
            return !current.mesh?0:current.bulky?2:1;
        }

        Vector3 Fist(Transform hand,Transform arm)=>hand.position+(hand.position-arm.position).normalized*palm;

        // Upper and lower arm reach for a point, the elbow leans towards the hint.
        internal static void Reach(Transform upper,Transform lower,Transform hand,Vector3 goal,Vector3 hint,float weight)
        {
            float a=Vector3.Distance(upper.position,lower.position), b=Vector3.Distance(lower.position,hand.position);
            var line=goal-upper.position;
            float c=Mathf.Clamp(line.magnitude,Mathf.Abs(a-b)+.01f,a+b-.005f);
            line.Normalize();
            float cos=Mathf.Clamp((a*a+c*c-b*b)/(2*a*c),-1,1);
            var bend=Vector3.ProjectOnPlane(hint,line).normalized;
            var elbow=upper.position+line*(a*cos)+bend*(a*Mathf.Sqrt(1-cos*cos));
            var end=upper.position+line*c;
            var grip=hand.rotation;
            upper.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(lower.position-upper.position,elbow-upper.position),weight)*upper.rotation;
            lower.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(hand.position-lower.position,end-lower.position),weight)*lower.rotation;
            hand.rotation=Quaternion.Slerp(hand.rotation,Quaternion.FromToRotation(grip*Vector3.up,lower.rotation*Vector3.up)*grip,weight*.5f);
        }

        Vector3 Pinch => Fist(right,rightArm)-(right.position-rightArm.position).normalized*.03f;

        void Archer()
        {
            if(!puppet) TryGetComponent(out puppet);
            var f=pose.Fighter;
            bool on=puppet?puppet.Now.Has(Look.Aims):bandit?bandit.Aiming:f!=null?f.Drawing:relative && relative.Aiming && relative.Quarry;
            aim=Mathf.MoveTowards(aim,on && Shown==Item.Bow?1:0,Time.deltaTime*(on?7:4));
            nocked.enabled=on && aim>.6f;
            if((f!=null || puppet) && smoke) Gunner();
            if(aim<=0) return;
            if(on)
            {
                way=puppet?puppet.Now.Way:bandit?(bandit.AimAt-leftShoulder.position).normalized:f!=null?f.AimWay:(relative.Quarry.Heart-leftShoulder.position).normalized;
                pull=puppet?puppet.Now.pull:f!=null?f.DrawShare:1;
            }
            else pull=Mathf.MoveTowards(pull,0,Time.deltaTime*8);
            float w=Mathf.SmoothStep(0,1,aim);
            var face=head.rotation;
            // In the saddle he turns to the side he shoots at.
            float off=pose.Horse && pose.Horse.Ridden?Mathf.Clamp(Vector3.SignedAngle(Vector3.Scale(pose.figure.forward,new Vector3(1,0,1)),Vector3.Scale(way,new Vector3(1,0,1)),Vector3.up),-115,115):0;
            chest.rotation=Quaternion.AngleAxis((turn+off)*w,Vector3.up)*chest.rotation;
            face=Quaternion.AngleAxis(off*w,Vector3.up)*face;
            head.rotation=Quaternion.Slerp(head.rotation,face,w);
            var side=Vector3.Cross(Vector3.up,way).normalized;
            Lean(side,w);
            float arm=Vector3.Distance(leftShoulder.position,leftArm.position)+Vector3.Distance(leftArm.position,left.position);
            var bow=leftShoulder.position+way*(arm*.98f);
            Reach(leftShoulder,leftArm,left,bow,-Vector3.up-side,w);
            var cheek=head.position+way*.06f+side*.09f+Vector3.up*.01f;
            Reach(rightShoulder,rightArm,right,Vector3.Lerp(bow-way*.22f,cheek,pull),side-way*.4f+Vector3.up*.35f,w);
            var fist=Fist(left,leftArm);
            var line=fist+Vector3.up*.03f-Pinch;
            nocked.transform.SetPositionAndRotation(Pinch+line.normalized*.37f,Quaternion.LookRotation(line));
        }

        // Whoever shoots up leans back and looks there.
        void Lean(Vector3 side,float w)
        {
            float rise=Mathf.Asin(Mathf.Clamp(way.normalized.y,-1,1))*Mathf.Rad2Deg*w;
            chest.rotation=Quaternion.AngleAxis(-rise*.35f,side)*chest.rotation;
            head.rotation=Quaternion.AngleAxis(-rise*.4f,side)*head.rotation;
        }

        // The butt goes to the shoulder, the right hand to the lock, the left one under the barrel.
        void Gunner()
        {
            var f=pose.Fighter;
            bool draws=puppet?puppet.Now.Has(Look.Aims):f.Drawing;
            int fired=puppet?puppet.Now.shots:f.Blasts;
            if(fired!=blasts)
            {
                // The first picture of another player is not a shot.
                bool shot=!puppet || met && Shown==Item.Musket;
                blasts=fired;
                if(shot) { recoil=1; puff=true; }
            }
            met|=puppet && puppet.Waiting>0;
            recoil=Mathf.MoveTowards(recoil,0,Time.deltaTime*2.2f);
            bool on=Shown==Item.Musket && (draws || recoil>0);
            level01=Mathf.MoveTowards(level01,on?1:0,Time.deltaTime*(on?6:3.5f));
            if(level01<=0 || Shown!=Item.Musket) return;
            if(draws || recoil>.9f && !puppet) way=puppet?puppet.Now.Way:f.AimWay;
            float w=Mathf.SmoothStep(0,1,level01), kick=recoil*recoil;
            var face=head.rotation;
            chest.rotation=Quaternion.AngleAxis(turn*.5f*w,Vector3.up)*chest.rotation;
            head.rotation=Quaternion.Slerp(head.rotation,face,w);
            var side=Vector3.Cross(Vector3.up,way).normalized;
            Lean(side,w);
            gunTurn=Quaternion.LookRotation(way)*Quaternion.Euler(-9*kick,0,0);
            gunAt=rightShoulder.position+way*(.07f-.07f*kick)-side*.01f+Vector3.up*.005f-gunTurn*butt;
            Reach(rightShoulder,rightArm,right,gunAt+gunTurn*trigger-way*.07f-Vector3.up*.035f,side-Vector3.up*.7f,w);
            Reach(leftShoulder,leftArm,left,gunAt+gunTurn*fore-way*.05f-Vector3.up*.06f,-Vector3.up-side*.3f,w);
            if(!puff || level01<.95f && recoil>.5f && recoil<.9f) return;
            puff=false;
            Instantiate(smoke,gunAt+gunTurn*muzzle,Quaternion.LookRotation(way));
        }
        bool puff, met;
        float level01;

        void LateUpdate()
        {
            Archer();
            if(Shown==Item.Rod && model.enabled && bob) { Rod(); return; }
            HideRod();
            if(!model.enabled) return;
            if(current.wielded)
            {
                model.transform.SetPositionAndRotation(right.TransformPoint(current.grip),right.rotation*current.lie);
                return;
            }
            var body=pose.figure.rotation;
            var at=Fist(right,rightArm);
            if(current.bulky) at=(at+Fist(left,leftArm))*.5f;
            if(aim>0 && current.item==Item.Bow)
            {
                at=Vector3.Lerp(at,Fist(left,leftArm),Mathf.Clamp01(aim*1.6f));
                body=Quaternion.Slerp(body,Quaternion.LookRotation(way),aim);
            }
            Vector3 place=at+body*current.offset;
            var rest=body*Quaternion.Euler(current.turn);
            if(current.item==Item.Musket && level01>0)
            {
                float w=Mathf.SmoothStep(0,1,level01);
                place=Vector3.Lerp(place,gunAt,w);
                rest=Quaternion.Slerp(rest,gunTurn*level,w);
            }
            model.transform.SetPositionAndRotation(place,rest);
            if(!thread.enabled) return;
            Vector3 a=model.transform.TransformPoint(top), b=model.transform.TransformPoint(bottom);
            thread.SetPosition(0,a);
            thread.SetPosition(1,Vector3.Lerp((a+b)*.5f,Pinch,nocked.enabled?1:0));
            thread.SetPosition(2,b);
        }
    }
}
