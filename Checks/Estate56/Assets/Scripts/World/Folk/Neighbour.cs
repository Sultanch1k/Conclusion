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
        public Standing audience48,station48;
        [Tooltip("Behind the counter of a post station: somebody always serves there, by day and by night")] public Standing post58;
        public Standing[] patrol48={};
        public Side country48;
        public int guardIndex48;
        [Tooltip("Things for the hands while he works")] public Grip[] tools={};

        const float Lost=60, Listens=.4f;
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
        float ask, left, nextCheck, yieldUntil, allowed=Lost;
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
        public Standing Planned(double seconds)=>post58?post58:host.CallOf(this,seconds) is {} call && call?call:Ordinary(seconds,out bool duty) is var usual && Idle(usual,duty)?Busy(usual,seconds):usual;
        bool Owl(int day)
        {
            var before=this.day[^2].spots; var bed=this.day[^1].spots;
            if(passing || bed.Length==0 || bed[0].act!=Doing.Sleep) return false;
            return home=="Keeper" || before.Length>0 && Array.TrueForAll(before,s=>s.act==Doing.Dine) && Mix(called,day,7)%1000<host.farm.folk.owls*1000;
        }
        // ------------------------------------------------------------ small work
        [Header("Small work")] [Tooltip("Things near him that he sees to while the day asks nothing of him")] public Standing[] chores={};
        [Tooltip("Where he talks with the one who lives nearest")] public Standing chat; public Neighbour friend;
        const double Slot=.6*3600;
        bool Idle(Standing usual,bool duty)=>usual && !duty && usual.act==Doing.Stand && usual!=audience48 && (chores.Length>0 || chat) && host.Speed<=host.farm.normal*1.5f;
        // Nobody stands the whole day at his door. What he sees to next follows from the clock, so every computer sends him to the same place.
        Standing Busy(Standing usual,double seconds)
        {
            // Two friends count by one clock, or they would never meet.
            string pair=friend && string.CompareOrdinal(friend.called,called)<0?friend.called:called;
            double t=seconds+Mix(pair,0,11)%1000/1000.0*Slot; int k=(int)Math.Floor(t/Slot);
            if(chat && friend && k%3==0 && friend.isActiveAndEnabled && friend.Ordinary(seconds,out bool busy) is var his && friend.Idle(his,busy) && !host.CallOf(friend,seconds)) return chat;
            if(chores.Length==0) return usual;
            int n=(k+Mix(called,0,13))%(chores.Length+1);
            return n==chores.Length || !chores[n]?usual:chores[n];
        }
        // Where he would be with nobody to visit.
        internal Standing Ordinary(double seconds,out bool duty)
        {
            duty=false;
            if(post58) { duty=true; return post58; }
            if(day.Length==0) return null;
            double hours=seconds/3600+8;
            int today=(int)Math.Floor(hours/24);
            float hour=(float)(hours-today*24.0);
            if(audience48 && (hour>=9 && hour<12 || hour>=14 && hour<17))return audience48;
            if(station48 && patrol48.Length>0){
                float phase=(hour+guardIndex48*6)%12;
                if(phase<6){
                    duty=true;
                    if(host.Dispatch48(country48,guardIndex48/2) is {} order && order)return order;
                    if(phase>=1 && phase<5)return patrol48[((int)((phase-1)*patrol48.Length/4)+guardIndex48/2*4)%patrol48.Length];
                    return station48;
                }
            }
            int at=day.Length-1, when=today-1;
            for(int i=0;i<day.Length && Begins(today,i)<=hour;i++) { at=i; when=today; }
            // Some of those who sup at the inn stay long after the others, and the hosts with them.
            if(at==day.Length-1 && at>0 && Owl(when) && hours<when*24.0+Begins(when,at)+host.farm.folk.late) at--;
            duty=day[at].duty;
            if(day[at].duty && host.Beat(beat) is {} post && post) return post;
            var spots=day[at].spots;
            // On a shared server people arrive at any hour: a ruler receives them at night too.
            if(audience48 && host.Market56 && spots.Length>0 && spots[0].act==Doing.Sleep) return audience48;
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
        void OnDisable() { yieldUntil=nextCheck=0; routeGoal=null; Seen=false; listenUntil=0; }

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
                if(next!=Goal && !Listener) { Goal=next; yieldUntil=0; routeGoal=null; At=null; left=Time.time; allowed=Lost+2*Vector3.Distance(transform.position,next.transform.position)/host.farm.folk.walk; }
                partner=At && At.act==Doing.Talk && At.rest?Array.Find(host.folk,n=>n && n.At && n.At.transform==At.rest):null;
            }
            if(!Goal) return;
            if(!Seen) { if(At!=Goal) Arrive(Goal); if(Agent.enabled) Agent.enabled=false; return; }
            if(Listener) { if(!At || At.act!=Doing.Sleep) { if(Agent.enabled && Agent.isOnNavMesh) Agent.ResetPath(); left=Time.time; return; } }
            if(At) { Settle(); return; }
            Walk();
        }

        readonly System.Collections.Generic.List<Vector3> corners48=new();
        Standing routeGoal;
        int waypoint;
        public int StreetSteps {get;private set;}
        public int Yields48 {get;private set;}
        // One walker keeps right of way. The other steps back into a reachable verge.
        bool GiveWay48(){
            if(Time.time<yieldUntil)return true;
            if(Time.time<nextCheck || !Agent.hasPath)return false;
            nextCheck=Time.time+.17f;
            Vector3 ahead=Vector3.ProjectOnPlane(Agent.steeringTarget-transform.position,Vector3.up).normalized;
            foreach(var peer in host.folk){
                if(!peer || peer==this || !peer.Seen || !peer.Agent || !peer.Agent.enabled || !peer.Agent.isOnNavMesh || !peer.Agent.hasPath || peer.yieldUntil>Time.time)continue;
                var delta=peer.transform.position-transform.position;
                if(delta.sqrMagnitude>12 || Vector3.Dot(delta.normalized,ahead)<.7f)continue;
                var other=(peer.Agent.steeringTarget-peer.transform.position).normalized;
                if(Vector3.Dot(other,ahead)>-.6f || Array.IndexOf(host.folk,this)<Array.IndexOf(host.folk,peer))continue;
                var right=Vector3.Cross(Vector3.up,ahead);
                for(int i=0;i<5;i++){
                    var p=transform.position+right*(i==4?0:i%2==0?1.35f:-1.35f)-ahead*(i<2?.55f:2);
                    if(!NavMesh.SamplePosition(p,out var hit,.6f,Agent.areaMask)||Agent.Raycast(hit.position,out _)||!Agent.SetDestination(hit.position))continue;
                    yieldUntil=Time.time+1.4f;Yields48++;return true;
                }
            }
            return false;
        }
        void Walk()
        {
            var to=Goal.transform.position;
            if(!Agent.enabled){var origin=host.land?host.land.Rest(transform.position):transform.position; if(!NavMesh.SamplePosition(origin,out var entrance,12,Agent.areaMask))return; transform.position=entrance.position; Agent.enabled=true;}
            if(!Agent.isOnNavMesh && !Agent.Warp(transform.position) || Time.time-left>allowed) { Arrive(Goal); return; }
            if(routeGoal!=Goal){
                routeGoal=Goal;waypoint=0;corners48.Clear();
                if(host.TryGetComponent<Street48>(out var streets) && streets.Plan(transform.position,to,corners48)){
                    float distance=0;var prior=transform.position;
                    foreach(var corner in corners48){distance+=Vector3.Distance(prior,corner);prior=corner;}
                    allowed=Lost+2*(distance+Vector3.Distance(prior,to))/host.farm.folk.walk;
                }
            }
            float pace=Mathf.Max(1,Mathf.Sqrt(host.Speed/host.farm.normal));
            Agent.obstacleAvoidanceType=ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            Agent.avoidancePriority=10+Array.IndexOf(host.folk,this)%80;
            if(GiveWay48())return;
            Agent.speed=host.farm.folk.walk*pace;
            Agent.acceleration=12*pace*pace;
            while(waypoint<corners48.Count){
                var corner=corners48[waypoint];
                float near=Mathf.Max(.8f,Agent.stoppingDistance+.3f);
                if((transform.position-corner).sqrMagnitude<=near*near){waypoint++;StreetSteps++;continue;}
                if(!Agent.pathPending){
                    if(!Agent.hasPath || (Agent.destination-corner).sqrMagnitude>.25f){
                        if(!Agent.SetDestination(corner)){waypoint++;continue;}
                    }else if(Agent.pathStatus!=NavMeshPathStatus.PathComplete){waypoint++;continue;}
                }
                break;
            }
            if(waypoint<corners48.Count)to=corners48[waypoint];
            var way=to-transform.position;
            way.y=0;
            // Where he works may be too narrow for the paths, as behind an anvil. The last step he makes without them.
            bool ended=Agent.hasPath && !Agent.pathPending && Agent.remainingDistance<=Agent.stoppingDistance+.1f;
            if(waypoint>=corners48.Count && way.sqrMagnitude<(ended?1.7f:.16f)) { At=Goal; Agent.ResetPath(); return; }
            if(!Agent.hasPath && !Agent.pathPending || (Agent.destination-to).sqrMagnitude>.25f) Agent.SetDestination(to);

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

