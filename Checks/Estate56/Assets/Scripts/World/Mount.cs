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
                old.Bones(who.animator);
            }
            old.Ridden=true;
            old.Play(old.neigh,.55f);
            return old;
        }
        // The class is seen from afar by the height, the line by the coat, the taste of the master by the cloth.
        static readonly HorseLine[] lines=new HorseRules().lines;
        static readonly Color[] cloths={new(.45f,.30f,.18f),new(.66f,.12f,.12f),new(.13f,.24f,.55f),new(.13f,.42f,.20f),new(.09f,.09f,.10f),new(.90f,.88f,.82f),new(.62f,.10f,.34f),new(.86f,.63f,.16f)};
        uint dressed=uint.MaxValue;
        // Everything that is seen on a horse from afar, in one number. The line comes first, counted from 1.
        internal static uint Style(int line,HorseData h=null)=>(uint)(line+1)&63 | (h==null?0:(uint)(h.trim&15)<<6 | (uint)(h.saddle&3)<<10 | (h.bags?1u<<12:0) | (uint)(h.armour&3)<<13 | (uint)(h.plume&3)<<15 |
            (uint)(h.crest&7)<<17 | (h.gilt?1u<<20:0) | (uint)(h.mane&3)<<21 | (h.bridle?1u<<23:0) | (h.stirrup?1u<<24:0) | (h.bells?Bells:0) | (h.cape?1u<<26:0));
        const uint Bells=1u<<25;
        // The one that has no line of his own.
        internal const uint Sun69=63; bool shies; float shy, fear; internal static AudioClip Hoof69=>look || (look=Resources.Load<GameObject>("Horse")?.GetComponent<Mount>())?look.hoofs.Length>0?look.hoofs[0]:null:null; internal void Cry()=>Play(neigh,.8f);
        internal HorseLine Line { get; private set; }
        bool bells;
        // It stands for sale and belongs to nobody.
        internal bool shown;
        // 0 both hands on the reins, 1 the right one strikes, 2 both shoot.
        internal int arms;
        // Metres a second in a race nobody rides in.
        internal float runs;
        static AudioClip jingle;
        static AudioClip Jingle()
        {
            if(jingle) return jingle;
            var d=new float[11025];
            for(int i=0;i<d.Length;i++) { float t=i/22050f; d[i]=.22f*Mathf.Exp(-t*11)*(Mathf.Sin(t*13800)+.7f*Mathf.Sin(t*20900)+.4f*Mathf.Sin(t*29700)); }
            jingle=AudioClip.Create("Bells",d.Length,1,22050,false); jingle.SetData(d,0); return jingle;
        }
        float hoof=1;
        internal void Dress(uint style)
        {
            if(style==dressed) return;
            dressed=style;
            int n=(int)(style&63)-1, trim=(int)(style>>6&15); bool wonder=style==Sun69, sun=wonder || trim==8;
            if(!wonder && (uint)n>=(uint)lines.Length) return;
            var line=Line=wonder?HorseRules.Bucephalus:lines[n]; shies=wonder; bells=(style&Bells)!=0;
            var build=BuildOf(line);
            transform.localScale=build.shape*line.size;
            hoof=1.9f-line.size*.9f;
            int Bits(int at,int mask)=>(int)(style>>at)&mask;
            int saddle=Bits(10,3), armour=Bits(13,3), plume=Bits(15,3), crest=Bits(17,7), mane=Bits(21,3); bool cape=Bits(26,1)==1, gilt=Bits(20,1)==1;
            if(sun) cape=false; if(wonder) saddle=2;
            mane=wonder?4:mane==0?build.mane:mane==1?0:mane;
            foreach(var g in gear)
            {
                var name=g.name; int k=name[^1]-'0';
                g.SetActive(name switch
                {
                    "Tack_Cloth"=>!cape && !sun, "Tack_Sun"=>sun, "Tack_Bull" or "Face_Star"=>wonder, "Tack_Girth"=>true, "Tack_Bags"=>Bits(12,1)==1, "Tack_Long"=>cape, "Tack_Crest"=>crest>0, "Tack_Gilt"=>gilt && !cape, "Tack_Face"=>armour==2,
                    "Fringe_Fore" or "Fringe_Hind"=>build.fringe, "Sock_Fore" or "Sock_Hind"=>build.sock,
                    _=>name.StartsWith("Tack_Saddle")?k==saddle:name.StartsWith("Tack_Stirrup")?k==(wonder?1:Bits(24,1)):name.StartsWith("Tack_Arms")?k==armour-1:name.StartsWith("Tack_Bridle")?k==(wonder?2:Bits(23,1)):
                        name.StartsWith("Tack_Plume")?k==plume-1:name.StartsWith("Mane_")?k==mane:name.StartsWith("Tail_") && k==build.tail
                });
            }
            // The legs, the mane and the tail go with the coat: a light horse has them pale, a dark one darker than itself.
            float light=line.coat.grayscale; var hair=light>.62f?Color.Lerp(line.coat,Color.white,.45f):line.coat*(light>.3f?.42f:.5f); var leg=light>.62f?line.coat*.86f:line.coat*.55f; hair.a=leg.a=1;
            if(wonder) { hair=new(.075f,.066f,.08f); leg=line.coat*.8f; leg.a=1; }
            if(sun) trim=0; bool plain=trim==0 && !line.Legend && !line.royal; var wool=trim==0?line.cloth:cloths[trim%cloths.Length]; var feather=trim==0?line.Legend || line.royal?line.cloth:cloths[1]:cloths[trim%cloths.Length];
            foreach(var r in GetComponentsInChildren<MeshRenderer>(true))
                for(int i=0;i<r.sharedMaterials.Length;i++)
                {
                    Color? c=r.sharedMaterials[i].name switch
                    {
                        "Horse"=>line.coat, "HorsePale" when wonder && r.name=="Horse_Head"=>line.coat, "HorseLeg"=>leg, "Mane"=>hair, "Plume" or "Ribbon"=>feather, "CrestField"=>fields[crest%fields.Length],
                        var n1=>cloth.Contains(n1) && !plain?wool:null
                    };
                    if(c is not {} tone) { r.SetPropertyBlock(null,i); continue; }
                    var tint=new MaterialPropertyBlock(); tint.SetColor("_BaseColor",tone); r.SetPropertyBlock(tint,i);
                }
        }
        [Tooltip("Everything that may be put on it or taken off, by the names of the meshes")] public GameObject[] gear={};
        static readonly Color[] fields={new(.18f,.37f,.66f),new(.15f,.33f,.65f),new(.70f,.12f,.15f),new(.60f,.10f,.14f),new(.16f,.38f,.22f),new(.12f,.45f,.62f)};
        // The shape of a line: a heavy draft horse, a dry horse of the steppe, a tall legend. Width, height, length.
        readonly struct Build { public readonly Vector3 shape; public readonly int mane,tail; public readonly bool fringe,sock; public Build(float w,float h,float l,int mane,int tail,bool fringe=false,bool sock=false) { shape=new(w,h,l); this.mane=mane; this.tail=tail; this.fringe=fringe; this.sock=sock; } }
        static Build BuildOf(HorseLine l)=>l.id switch
        {
            "Village"=>new(1.06f,.97f,1,0,0), "Draft"=>new(1.22f,1.04f,1.08f,0,0,true), "Steppe"=>new(1.04f,.96f,.97f,1,0), "Sich"=>new(1,1,1,1,2), "Cossack"=>new(1.03f,1,1.01f,0,1),
            "Reiter"=>new(1.10f,1.02f,1.03f,1,2), "Service"=>new(1.12f,1.01f,1.03f,0,0,true), "Nogai"=>new(.96f,1,1.02f,0,2), "Raider"=>new(1,1,1,1,2), "Gentry"=>new(.98f,1.02f,1.01f,2,1,false,true),
            "Tsar"=>new(1.14f,1.04f,1.05f,2,1,true), "Khan"=>new(.90f,1.04f,1.04f,1,1), _=>l.tier switch { <=2=>new(1,1,1,0,0), 6=>new(1,1.03f,1.02f,3,1,false,true), 7=>new(1.02f,1.05f,1.03f,2,1,false,l.coat.grayscale<.5f), 8=>new(1,1.05f,1.03f,3,1), _=>new(1,1,1,1,1) }
        };
        static readonly System.Collections.Generic.HashSet<string> cloth=new(){"Cloth","Blanket","ClothRed","Wool"};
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

        // Drops over the water: small balls of our own stuff, because a particle without a material is pink in a build.
        ParticleSystem drops; float drip;
        internal float Deep { get; private set; }
        void Splash(float dt)
        {
            Deep=Lands.Beyond(transform.position)?0:Mathf.Max(0,HamletServer.Level59-transform.position.y);
            if(Deep<.08f || pace<.8f) return;
            if(!drops)
            {
                Material stuff=null; foreach(var x in GetComponentsInChildren<MeshRenderer>(true)) foreach(var y in x.sharedMaterials) if(y && y.name=="HorsePale") stuff=y; if(!stuff) return;
                var g=new GameObject("Splash"); g.transform.SetParent(transform,false); g.SetActive(false); drops=g.AddComponent<ParticleSystem>();
                var m=drops.main; m.loop=true; m.playOnAwake=true; m.startLifetime=.55f; m.startSize=new ParticleSystem.MinMaxCurve(.02f,.055f); m.gravityModifier=1.1f; m.simulationSpace=ParticleSystemSimulationSpace.World; m.maxParticles=160;
                var e=drops.emission; e.enabled=false; var s=drops.shape; s.enabled=false; var r=g.GetComponent<ParticleSystemRenderer>(); r.renderMode=ParticleSystemRenderMode.Mesh; r.sharedMaterial=stuff; r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                var ball=GameObject.CreatePrimitive(PrimitiveType.Sphere); r.mesh=ball.GetComponent<MeshFilter>().sharedMesh; Destroy(ball);
                var tint=new MaterialPropertyBlock(); tint.SetColor("_BaseColor",new Color(1.25f,1.35f,1.4f)); r.SetPropertyBlock(tint); g.SetActive(true);
            }
            drip+=dt*Mathf.Clamp(pace*12,20,110);
            for(;drip>=1;drip--)
            {
                float side=Random.Range(-1f,1f); var at=transform.TransformPoint(new Vector3(side*.45f,0,Random.Range(-.7f,.9f))); at.y=HamletServer.Level59+.02f;
                drops.Emit(new ParticleSystem.EmitParams{position=at,velocity=transform.right*(side*1.6f)+transform.forward*(pace*.25f)+Vector3.up*Random.Range(1.1f,2.1f+pace*.12f)},1);
            }
        }

        void LateUpdate()
        {
            float dt=Time.deltaTime; Splash(dt); bool swims=Deep>HamletServer.Draft-.12f;
            if(!Ridden && !shown)
            {
                pace=Mathf.MoveTowards(pace,0,dt*16);
                // Left alone for long it goes home by itself. It comes to the whistle all the same.
                if(!rider || Time.time-left>300 || (rider.transform.position-transform.position).sqrMagnitude>90*90) { Destroy(gameObject); return; }
                Yield(dt);
            }
            if(shown) pace=Mathf.MoveTowards(pace,runs,dt*16);
            float run=Mathf.InverseLerp(6.5f,9.5f,pace), go=swims?.9f:Mathf.Clamp01(pace/1.2f);
            if(swims) { run=0; phase+=dt*.55f; }
            // The faster, the longer the leap, not the quicker the legs.
            phase+=pace*dt/(stride*Mathf.Lerp(.8f,1.75f,run)*Mathf.Lerp(1,1.7f,Mathf.InverseLerp(9.5f,19,pace)));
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
            body.localRotation=Quaternion.Euler(swims?-7+bob*2:bob*3.5f*run,0,0);
            bool eats=!Ridden && !swims && runs<=0 && Mathf.PerlinNoise(Time.time*.12f,transform.position.x)>.4f;
            graze=Mathf.MoveTowards(graze,eats?1:0,dt*.8f);
            head.localRotation=Quaternion.Euler(Mathf.SmoothStep(0,1,graze)*62+run*16+bob*4*go,(1-graze)*(1-go)*Mathf.Sin(Time.time*.6f+transform.position.z)*9,0);
            // His own shadow before his eyes: he rises on the hind legs and comes down again.
            if(shies && Ridden && rider)
            {
                bool sees=Mathf.Abs(Mathf.DeltaAngle(transform.eulerAngles.y,DayLight.Now))>=135 && pace<5; if(sees && Time.time>fear) { fear=Time.time+5; shy=1.5f; Play(neigh,.7f); } shy=Mathf.Max(0,shy-dt); float rear=Mathf.Sin(Mathf.Clamp01(shy/1.5f)*Mathf.PI);
                if(rear>0) { model.localRotation=Quaternion.Euler(-24*rear,0,0); model.localPosition=new Vector3(0,.16f*rear,-.10f*rear); rider.figure.position+=transform.TransformVector(Reared(saddle)-saddle); for(int i=0;i<2;i++) { thighs[i].localRotation*=Quaternion.Euler(-46*rear,0,0); shins[i].localRotation=Quaternion.Euler(78*rear,0,0); } } else if(model.localRotation!=Quaternion.identity) { model.localRotation=Quaternion.identity; model.localPosition=Vector3.zero; }
            }
            tail.localRotation=Quaternion.Euler(-run*42,Mathf.Sin(Time.time*(2+4*run))*(7+5*go),0);
            int now=Mathf.FloorToInt(phase*2);
            if(now!=beat) { beat=now; if(pace>1 && hoofs.Length>0) Play(hoofs[Random.Range(0,hoofs.Length)],Mathf.Lerp(.4f,.85f,pace/11)); if(bells && pace>1 && (now&1)==0) Play(Jingle(),.35f); }
            if(!Ridden || !rider) return;
            // Feet in the stirrups, hands on the reins.
            for(int s=-1;s<=1;s+=2)
            {
                var foot=transform.TransformPoint(Reared(new Vector3(stirrup.x*s,stirrup.y+body.localPosition.y-bodyRest.y,stirrup.z)));
                var knee=transform.forward*1.1f+transform.right*(s*.55f);
                if(s<0) HandView.Reach(leftUp,leftLow,leftFoot,foot,knee,1); else HandView.Reach(rightUp,rightLow,rightFoot,foot,knee,1);
                var fist=transform.TransformPoint(Reared(new Vector3(reins.x*s,reins.y+body.localPosition.y-bodyRest.y,reins.z)));
                if(arms==2 || arms==1 && s>0) continue;
                var elbow=-transform.up+transform.right*(s*.5f);
                if(s<0) HandView.Reach(leftArm,leftFore,leftHand,fist,elbow,1); else HandView.Reach(rightArm,rightFore,rightHand,fist,elbow,1);
            }
        }
        // A point of the standing horse, where it is while he stands on the hind legs.
        Vector3 Reared(Vector3 p)=>shies && shy>0?model.localRotation*p+model.localPosition:p;
        void Play(AudioClip clip,float volume)
        {
            if(!clip || !source) return;
            source.pitch=Random.Range(.94f,1.06f)*hoof;
            source.PlayOneShot(clip,volume*Loudness.Get(Mix.Effects));
        }
    }
}
