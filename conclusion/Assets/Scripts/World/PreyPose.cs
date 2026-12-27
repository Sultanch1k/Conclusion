using UnityEngine;

namespace Conclusion.World
{
    // Moves the parts of an animal after its mood and ground speed. Reads the host, never writes to it.
    public sealed class PreyPose : MonoBehaviour
    {
        public Prey prey;
        public Transform model, body, head, tail;
        [Tooltip("Front left, front right, hind left, hind right")] public Transform[] thighs, shins;
        public float stride=1.5f, swing=30, fold=42;
        [Tooltip("How far the head goes down to the grass, degrees")] public float bow=34;
        [Tooltip("The root of a long neck sinks and slides forward with it, metres")] public float dip;
        [Tooltip("How high the body flies in a gallop")] public float leap=.05f;
        public AudioSource source;
        public SoundKit kit;
        float phase, pace, fall, graze, look, lunge;
        int hits, blows, howls;
        Mood last;
        Vector3 bodyRest, headRest;

        void Awake() { bodyRest=body.localPosition; headRest=head.localPosition; }
        void OnEnable() { fall=0; last=Mood.Calm; if(prey) { hits=prey.Hits; blows=prey.Blows; } }

        void Play(AudioClip clip,float volume=1)
        {
            source.pitch=Random.Range(.92f,1.08f);
            source.PlayOneShot(clip,volume*Loudness.Get(Mix.Effects));
        }

        void LateUpdate()
        {
            float dt=Time.deltaTime;
            if(!prey.Agent) return;
            if(prey.Hits!=hits) { hits=prey.Hits; Play(kit.hits[Random.Range(0,kit.hits.Length)]); Play(prey.bear?kit.bear:prey.wolf?kit.yelp:prey.deer?kit.bleat:kit.squeal,.8f); }
            if(prey.Blows!=blows) { blows=prey.Blows; lunge=1; Play(prey.bear?kit.roar:prey.wolf?kit.growl:kit.grunt); }
            if(prey.Mood!=last) { last=prey.Mood; if(last==Mood.Alert) Play(prey.bear?kit.bear:prey.wolf?kit.growl:prey.deer?kit.bark:kit.grunt,.7f); }
            if(prey.Howls!=howls) { howls=prey.Howls; if(kit.howl) Play(kit.howl); }
            bool dead=!prey.Alive;
            float speed=dead?0:prey.Pace;
            pace=Mathf.MoveTowards(pace,speed,dt*14);
            float run=Mathf.InverseLerp(2,4.5f,pace), go=Mathf.Clamp01(pace/.8f);
            phase=Mathf.Repeat(phase+pace*dt/(stride*Mathf.Lerp(.62f,1.35f,run)),1);
            lunge=Mathf.MoveTowards(lunge,0,dt*2.4f);
            float strike=Mathf.Sin(lunge*Mathf.PI);
            fall=Mathf.MoveTowards(fall,dead?1:0,dt*2.6f);
            float down=Mathf.SmoothStep(0,1,fall);

            for(int i=0;i<4;i++)
            {
                float trot=i is 0 or 3?0:.5f, gallop=i switch{0=>0,1=>.12f,2=>.52f,_=>.64f};
                float p=(phase+Mathf.Lerp(trot,gallop,run))*Mathf.PI*2;
                float reach=Mathf.Sin(p)*swing*(1+.35f*run)*go, lift=Mathf.Max(0,Mathf.Cos(p))*fold*(1+.5f*run)*go;
                if(prey.bear && i==blows%2) { reach+=strike*62; lift+=strike*34; }
                reach=Mathf.Lerp(reach,i<2?22:-24,down);
                // Front legs fold back at the wrist, hind legs fold forward at the hock.
                thighs[i].localRotation=Quaternion.Euler(-reach+(i<2?-lift*.25f:lift*.1f),0,0);
                shins[i].localRotation=Quaternion.Euler(Mathf.Lerp(lift,24,down),0,0);
            }
            float bob=Mathf.Sin(phase*Mathf.PI*2*(run>.5f?1:2));
            body.localPosition=bodyRest+Vector3.up*(bob*Mathf.Lerp(.012f,leap,run)*go);
            body.localRotation=Quaternion.Euler(bob*5*run-strike*7,0,0);
            bool eats=prey.Mood==Mood.Calm && pace<.2f && Mathf.PerlinNoise(Time.time*.16f,transform.position.x)>.42f;
            graze=Mathf.MoveTowards(graze,eats?1:0,dt*1.3f);
            look=Mathf.Lerp(look,prey.Mood==Mood.Calm && !eats?Mathf.Sin(Time.time*.7f+transform.position.z)*24:0,dt*3);
            float tilt=Mathf.SmoothStep(0,1,graze)*bow+run*8-(prey.Mood==Mood.Alert?14:0)+strike*(prey.wolf?-22:26);
            float sink=Mathf.SmoothStep(0,1,graze)*dip;
            head.localPosition=headRest+Vector3.forward*(strike*.16f+sink*.5f)+Vector3.up*(bob*.02f*go-sink);
            head.localRotation=Quaternion.Euler(Mathf.Lerp(tilt,12,down),look*(1-down),0);
            if(tail) tail.localRotation=Quaternion.Euler(-run*38-(prey.Mood is Mood.Alert or Mood.Attack?20:0),Mathf.Sin(Time.time*(3+4*run))*9*(1-down),0);
            model.localPosition=Vector3.up*(down*.16f+Mathf.Sin(down*Mathf.PI)*.06f);
            model.localRotation=Quaternion.Euler(0,0,down*84);
        }
    }
}
