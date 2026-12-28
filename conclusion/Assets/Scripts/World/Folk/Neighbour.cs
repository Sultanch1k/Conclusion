using System;
using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    // From this hour on he is at one of these places. Which one depends only on the day, so every computer picks the same.
    [Serializable] public struct Stint { public float from; public Standing[] spots; [Tooltip("He goes where the patrol is sent")] public bool duty; }
    // A thing in a fist: where it is and how it lies in the space of the hand bone.
    // What is always there he carries while he stands, walks and talks. What sits on the head stays there.
    [Serializable] public struct Grip { public GameObject thing; public VillagerPose.Motion when; public bool left; public Vector3 at; public Quaternion lie; public bool always, head; }

    // Somebody who lives in the settlement: neither a relative nor a worker, a household of his own.
    // Where he should be follows from the calendar alone. Every computer walks him there itself and nothing is sent.
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class Neighbour : MonoBehaviour
    {
        public HamletServer host;
        [Tooltip("The household in FarmConfig, folk")] public string home;
        public string called, craft;
        public bool feminine;
        [Tooltip("Comes only on market days. Nobody writes letters to him")] public bool passing;
        [Tooltip("In the order of the day")] public Stint[] day={};
        [Tooltip("His place in the patrol")] public int beat;
        [Tooltip("Things for the hands while he works")] public Grip[] tools={};

        const float Patience=1.2f, Slip=1.8f, Lost=60, Listens=.4f;
        public Standing Goal { get; private set; }
        // Where he has settled down. Null while he walks.
        public Standing At { get; private set; }
        public NavMeshAgent Agent { get; private set; }
        public bool Asleep=>Goal && Goal.act==Doing.Sleep && (At || !Seen);
        // Somebody is near enough to see him walk.
        public bool Seen { get; private set; }
        public float SpeakUntil { get; internal set; }
        public string Name=>called;
        // Whoever sits is spoken to where he sits, not where he steps up to the bench. The table before him is no wall.
        public Vector3 Within(Vector3 from)
        {
            var here=transform.position;
            if(!At || !At.rest || At.act is not (Doing.Sit or Doing.Dine or Doing.Read)) return here;
            var seat=At.rest.position+Vector3.up*.35f;
            return (seat-from).sqrMagnitude<(here-from).sqrMagnitude?seat:here;
        }

        Neighbour partner;
        float ask, left, jam, slipUntil, allowed=Lost;
        Transform listensTo;
        float listenUntil;
        public Transform Listener=>listensTo && Time.time<listenUntil?listensTo:null;

        void Awake()
        {
            Agent=GetComponent<NavMeshAgent>();
            Agent.enabled=false;
        }

        internal static int Mix(string who,int day,int n)
        {
            unchecked
            {
                uint h=2166136261;
                foreach(char c in who) h=(h^c)*16777619;
                h=(h^(uint)day)*16777619;
                h=(h^(uint)n)*16777619;
                h^=h>>15; h*=2246822519; h^=h>>13;
                return (int)(h&0x7fffffff);
            }
        }
        // Nobody is exact to the minute: up to a quarter of an hour sooner or later.
        float Begins(int day,int i)=>this.day[i].from+(Mix(called,day,i*2)%1000/1000f-.5f)*.5f;
        public Standing Planned(double seconds)=>host.CallOf(this,seconds) is {} call && call?call:Ordinary(seconds,out _);
        bool Owl(int day)
        {
            var before=this.day[^2].spots; var bed=this.day[^1].spots;
            if(passing || bed.Length==0 || bed[0].act!=Doing.Sleep) return false;
            return home=="Keeper" || before.Length>0 && Array.TrueForAll(before,s=>s.act==Doing.Dine) && Mix(called,day,7)%1000<host.farm.folk.owls*1000;
        }
        // Where he would be with nobody to visit.
        internal Standing Ordinary(double seconds,out bool duty)
        {
            duty=false;
            if(day.Length==0) return null;
            double hours=seconds/3600+8;
            int today=(int)Math.Floor(hours/24);
            float hour=(float)(hours-today*24.0);
            int at=day.Length-1, when=today-1;
            for(int i=0;i<day.Length && Begins(today,i)<=hour;i++) { at=i; when=today; }
            // Some of those who sup at the inn stay long after the others, and the hosts with them.
            if(at==day.Length-1 && at>0 && Owl(when) && hours<when*24.0+Begins(when,at)+host.farm.folk.late) at--;
            duty=day[at].duty;
            if(day[at].duty && host.Beat(beat) is {} post && post) return post;
            var spots=day[at].spots;
            return spots.Length==0?null:spots[Mix(called,when,at*2+1)%spots.Length];
        }

        // Whoever talks to him has his attention. The call is repeated while the talk goes on.
        internal void Attend(Transform who,float seconds=Listens)
        {
            listenUntil=Mathf.Max(Time.time+seconds,listensTo==who?listenUntil:0);
            listensTo=who;
        }
        // Only the one he talks to can end the talk.
        internal void Release(Transform who) { if(listensTo==who) listenUntil=0; }

        // A trader who has left has neither a name in the air nor ears.
        void OnDisable() { Seen=false; listenUntil=0; }

        void Update()
        {
            if(!host || !host.Active) return;
            if(Time.time>=ask || !Goal)
            {
                ask=Time.time+.3f;
                var next=Planned(host.Seconds);
                if(!next) return;
                float far=host.farm.folk.seen+(Seen?12:0);
                bool seen=host.Watched(transform.position,far) || host.Watched(next.transform.position,far);
                if(seen!=Seen) { Seen=seen; if(seen && (!Goal || At)) Arrive(next); }
                if(next!=Goal && !Listener) { Goal=next; At=null; left=Time.time; allowed=Lost+2*Vector3.Distance(transform.position,next.transform.position)/host.farm.folk.walk; }
                partner=At && At.act==Doing.Talk && At.rest?Array.Find(host.folk,n=>n && n.At && n.At.transform==At.rest):null;
            }
            if(!Goal) return;
            if(!Seen) { if(At!=Goal) Arrive(Goal); if(Agent.enabled) Agent.enabled=false; return; }
            if(Listener) { if(!At || At.act!=Doing.Sleep) { if(Agent.enabled && Agent.isOnNavMesh) Agent.ResetPath(); left=Time.time; return; } }
            if(At) { Settle(); return; }
            Walk();
        }

        void Walk()
        {
            var to=Goal.transform.position;
            if(!Agent.enabled) Agent.enabled=true;
            if(!Agent.isOnNavMesh && !Agent.Warp(transform.position) || Time.time-left>allowed) { Arrive(Goal); return; }
            float pace=Mathf.Max(1,Mathf.Sqrt(host.Speed/host.farm.normal));
            Agent.speed=host.farm.folk.walk*pace;
            Agent.acceleration=12*pace*pace;
            var way=to-transform.position;
            way.y=0;
            // Where he works may be too narrow for the paths, as behind an anvil. The last step he makes without them.
            bool ended=Agent.hasPath && !Agent.pathPending && Agent.remainingDistance<=Agent.stoppingDistance+.1f;
            if(way.sqrMagnitude<(ended?1.7f:.16f)) { At=Goal; Agent.ResetPath(); return; }
            if(!Agent.hasPath && !Agent.pathPending || (Agent.destination-to).sqrMagnitude>.25f) Agent.SetDestination(to);
            // Two who meet in a doorway: the one who cannot move slips past.
            jam=Agent.hasPath && Agent.velocity.sqrMagnitude<.03f?jam+Time.deltaTime:0;
            if(jam>Patience) { jam=0; slipUntil=Time.time+Slip; }
            Agent.obstacleAvoidanceType=Time.time<slipUntil?ObstacleAvoidanceType.NoObstacleAvoidance:ObstacleAvoidanceType.LowQualityObstacleAvoidance;
        }
        // The last step to the anvil or the bench is made slowly.
        void Settle()
        {
            if(Agent.enabled) Agent.enabled=false;
            var t=At.transform;
            transform.SetPositionAndRotation(Vector3.MoveTowards(transform.position,t.position,Time.deltaTime),Quaternion.RotateTowards(transform.rotation,t.rotation,Time.deltaTime*240));
        }
        void Arrive(Standing spot)
        {
            Goal=At=spot;
            if(Agent.enabled) Agent.enabled=false;
            transform.SetPositionAndRotation(spot.transform.position,spot.transform.rotation);
        }

        // ------------------------------------------------------------ what is in his hands
        [Tooltip("One metre in the space of a hand bone")] public float metre=1;
        GameObject[] held;
        float grip;
        internal void Show(Animator body,VillagerPose.Motion doing)
        {
            if(held==null)
            {
                held=new GameObject[tools.Length];
                for(int i=0;i<tools.Length;i++)
                {
                    var t=tools[i];
                    held[i]=Instantiate(t.thing,body.GetBoneTransform(t.head?HumanBodyBones.Head:t.left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand));
                    held[i].name=t.thing.name;
                    held[i].transform.SetLocalPositionAndRotation(t.at,t.lie);
                    held[i].transform.localScale=Vector3.one*metre;
                    held[i].SetActive(false);
                }
            }
            bool free=doing is VillagerPose.Motion.Move or VillagerPose.Motion.Talk, carries=false;
            for(int i=0;i<held.Length;i++)
            {
                var t=tools[i];
                bool on=t.head || (t.always?free:t.when==doing);
                carries|=on && t.always;
                if(held[i].activeSelf!=on) held[i].SetActive(on);
            }
            // The right arm holds it still, whatever the rest of the body does.
            if(!carries && grip<=0) return;
            grip=Mathf.MoveTowards(grip,carries?1:0,Time.deltaTime*6);
            body.SetLayerWeight(1,grip);
        }
        // In a talk of two they take turns. Whoever came first only waits. Rest is the place of the other one.
        internal bool Speaks=>partner && Mathf.FloorToInt(Time.time*.24f)%2==(string.CompareOrdinal(called,partner.called)<0?0:1);
    }
}
