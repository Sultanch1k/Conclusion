using UnityEngine;
using UnityEngine.InputSystem;

namespace Conclusion.World
{
    [DefaultExecutionOrder(-50)]
    public sealed class PlayerView : MonoBehaviour
    {
        public HamletServer host;
        public Camera view;
        public GameHud hud;
        public float yaw, pitch=19, distance=5.8f;
        public float lookSpeed=.16f;
        [Header("Aiming")] public float aimDistance=2.5f, aimSide=.62f, aimField=44;
        [Tooltip("How far up a bow or a musket can be pointed")] public float aimUp=42;
        const float Lowest=4, Upward=-16;
        float field, lean, saddle;
        bool held;
        // The look before taking aim, and how much of the lift to the horizon is still to come.
        bool aimed;
        float before, lift, restAt;
        public Transform Near { get; private set; }

        // More pictures than the screen can show only heat the graphics card.
        void Awake() { if(!Application.isBatchMode) { QualitySettings.vSyncCount=1; Preferences.Picture(); } }

        void Update()
        {
            Sight.Tick(host.Active && Sight.Holds(Preferences.FreeLook,Sight.InFront,hud && hud.Layered,hud && hud.Placing,Preferences.Held(Keyboard.current,KeyAct.Cursor) && !(hud && hud.Typing),host.Drawing && held));
            if(!host.Active) return;
            if(Sight.Held && hud) hud.TellOfLook();
            bool busy=hud && (hud.Busy || hud.Talking || hud.Telling), wrote=hud && (hud.Talking || hud.Typing);
            if(hud) hud.Feel();
            if(Pointing.Any && !busy)
            {
                if(hud && hud.Wheel) hud.Turn66(new Vector2(Pointing.Delta.x,Pointing.Delta.y));
                else if(Pointing.Turns || host.Drawing)
                {
                    var d=Pointing.Delta*(lookSpeed*Preferences.Look);
                    if(Preferences.Flip) d.y=-d.y;
                    yaw+=d.x; if(d.sqrMagnitude>.01f) turnedAt=Time.time;
                    pitch=Mathf.Clamp(pitch-d.y,host.Drawing?-aimUp:Mathf.Min(Sight.Held?Upward:Lowest,pitch),68);
                    if(!host.Drawing) aimed=false;
                }
                // While a building is being placed the wheel turns it.
                if(!hud || !hud.Placing) distance=Mathf.Clamp(distance-Pointing.Wheel*.007f,2.4f,10f);
            }
            Hands(busy);
            Raise();
            var k=Keyboard.current;
            if(k==null) return;
            if(hud) { bool asks=hud.Binding; hud.Keys(k); if(asks || wrote || hud.Talking) return; }
            host.Pace(HamletServer.Owner,Preferences.Held(k,KeyAct.Wait),Preferences.Down(k,KeyAct.Pace));
            if(busy) { Halt66(null); return; }
            var v=new Vector3((Preferences.Held(k,KeyAct.Right)?1:0)-(Preferences.Held(k,KeyAct.Left)?1:0),0,
                (Preferences.Held(k,KeyAct.Forward)?1:0)-(Preferences.Held(k,KeyAct.Back)?1:0));
            bool far=Pointing.Touch && Pointing.Stick.magnitude>.92f;
            if(Pointing.Touch) v+=new Vector3(Pointing.Stick.x,0,Pointing.Stick.y);
            if(k.leftArrowKey.isPressed) yaw-=120*Time.deltaTime;
            if(k.rightArrowKey.isPressed) yaw+=120*Time.deltaTime;
            if(hud && !hud.Typing && Preferences.Down(k,KeyAct.Auto)) { if(Auto) Halt66("Далі ведете самі"); else if(hud.MayGo66) Start66(k.shiftKey.isPressed); }
            if(Auto && v.sqrMagnitude>0) Halt66(null);
            // Taking aim from the saddle one looks where one likes, and the horse goes on.
            var go=host.Drawing && host.Hero.Rides?v.z>0 || v.x!=0?Quaternion.Euler(0,v.x*50,0)*host.player.transform.forward:Vector3.zero:Quaternion.Euler(0,yaw,0)*v;
            if(Auto && Go66(out var self)) host.MoveIntent(HamletServer.Owner,self,hurry || k.shiftKey.isPressed);
            else host.MoveIntent(HamletServer.Owner,go,far || (Preferences.Of(KeyAct.Run)==Key.LeftShift?k.shiftKey.isPressed:Preferences.Held(k,KeyAct.Run)));
            if(Preferences.Down(k,KeyAct.Jump)) host.JumpIntent(HamletServer.Owner);
            if(Preferences.Down(k,KeyAct.Use) && !(hud && hud.Placing)) Use();
        }

        // Usually the camera looks down on the hero. Whoever takes aim looks at the horizon, and can turn up to the sky from there.
        void Raise()
        {
            if(host.Drawing)
            {
                if(!aimed) { aimed=true; before=pitch; lift=Mathf.Max(0,pitch-2); }
                float step=Mathf.Min(lift,Mathf.Max(lift*9,12)*Time.deltaTime);
                pitch-=step;
                lift-=step;
                restAt=Time.time+1.4f;
                return;
            }
            if(!aimed || Time.time<restAt) return;
            pitch=Mathf.MoveTowards(pitch,before,Mathf.Max(20,Mathf.Abs(before-pitch)*5)*Time.deltaTime);
            aimed=Mathf.Abs(pitch-before)>.05f;
        }

        // The left button uses whatever is in the hand: hold and release for the bow, hold to go on striking or working.
        bool works, reels;
        void Hands(bool busy)
        {
            const string me=HamletServer.Owner;
            bool pressed=Pointing.Works;
            if(Pointing.Struck && !busy && (!hud || (Pointing.Touch || hud.Free) && !hud.Placing))
            {
                var arm=host.SaddleArm;
                if(host.Hero.Rides && arm==Item.Count) host.Report("Щоб битися з сідла, візьміть у наплічник шаблю або лук");
                held=host.InHand is Item.Bow or Item.Musket || arm==Item.Bow;
                works=arm==Item.Sabre || host.InHand is Item.Sabre or Item.Count || Gear.Heavy(host.InHand);
                if(Meals.Is(host.InHand)) host.Eat(me);
                else if(host.InHand==Item.Rod) { host.Angle(me,true); reels=true; }
                else host.Tap(me);
            }
            if(reels && (!pressed || busy)) { host.Angle(me,false); reels=false; }
            works&=pressed && !busy;
            bool fight=works && host.Threatened;
            if(!works || fight) host.Hew(me,false,fight);
            else if(!host.Hew(me,true) && !host.Work && !host.Bench) host.Swing(me);
            if(fight) host.Swing(me);
            if(!pressed || busy)
            {
                if(held && host.Drawing) { if(busy) host.Draw(me,false); else host.Release(me); }
                held=false;
            }
            else if(held) host.Draw(me,true);
            if(host.Drawing && held) host.Aim(me,AimWay());
        }

        // From the chest to the thing under the crosshair.
        public Vector3 AimWay()
        {
            var ray=new Ray(view.transform.position,view.transform.forward);
            float skip=Vector3.Distance(ray.origin,host.player.transform.position+Vector3.up*(host.Hero.Rides?2.3f:1.45f)), far=host.AimRange;
            if(Physics.Raycast(ray.GetPoint(skip),ray.direction,out var hit,far,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) far=hit.distance;
            foreach(var p in host.wild)
            {
                if(!p.Alive || !p.gameObject.activeSelf) continue;
                float along=Vector3.Dot(p.Heart-ray.GetPoint(skip),ray.direction);
                if(along>0 && along<far && (ray.GetPoint(skip+along)-p.Heart).sqrMagnitude<1.2f) far=along;
            }
            return ray.GetPoint(skip+far)-(host.player.transform.position+Vector3.up*(host.Hero.Rides?2.3f:1.45f));
        }

        public void Use()
        {
            var t=host.Nearby();
            if(!t && hud && host.Offered>=0) { hud.OfferLand(); return; }
            if(!t && hud && hud.OfferAddress()) return;
            if(!host.IsFallen(t) && hud && hud.Open(t)) return;
            if(host.Visiting) { if(t && Link.Current) { Link.Current.AskUse(host.Ticket(t)); host.SeeDig(t); } return; }
            host.Report(host.Interact(HamletServer.Owner,t));
        }

        // ------------------------------------------------------------ block 66: going by itself
        public bool Auto { get; private set; }
        bool hurry; string led66; float turnedAt, movedAt; Vector3 movedFrom;
        internal void Start66(bool run)
        {
            Auto=true; hurry=run; led66=hud.Flagged?hud.Bound:null; movedAt=Time.time; movedFrom=host.player.transform.position; turnedAt=-9;
            host.Report(hud.Flagged?$"{(host.Hero.Rides?"Кінь іде":"Ви йдете")} до мітки:  {hud.Bound}  •  ‹X› спинитися":"Ідете прямо  •  мишею повертаєте, ‹X› спинитися");
        }
        internal void Halt66(string why) { if(!Auto) return; Auto=false; host.MoveIntent(HamletServer.Owner,Vector3.zero,false); if(why!=null) host.Report(why); }
        bool Go66(out Vector3 way)
        {
            way=default; if(!hud || !hud.MayGo66) { Halt66(host.Threatened && !host.Hero.Rides?"Поруч ворог!":null); return false; }
            // The mark he went to is gone: he has come, and the next one is a matter of its own.
            if(led66!=null && (!hud.Flagged || hud.Bound!=led66)) { Halt66("Ви на місці:  "+led66); return false; }
            var eye=Quaternion.Euler(0,yaw,0)*Vector3.forward; if(hud.Steer66(eye,led66!=null) is not {} to) { Halt66("Ви на місці:  "+hud.Bound); return false; } way=to;
            var at=host.player.transform.position; if((at-movedFrom).sqrMagnitude>1 || way==default) { movedFrom=at; movedAt=Time.time; } float still=Time.time-movedAt; if(still>1) way=Quaternion.Euler(0,still<2.5f?75:still<5?-75:180,0)*way; if(still>6) { Halt66("Щось заступило дорогу, обійдіть"); return false; }
            // The eyes follow the road, unless the player looks round himself.
            if(led66!=null && way!=default && Time.time-turnedAt>1.5f) yaw=Mathf.LerpAngle(yaw,Quaternion.LookRotation(way).eulerAngles.y,1-Mathf.Exp(-2.2f*Time.deltaTime)); return true;
        }

        void OnDisable() { Sight.Tick(false); }

        // Under a roof the camera looks from above over the walls that have sunk.
        [Header("Inside a house")] public float roomPitch=38, roomDistance=6.4f;
        float indoors;
        House home;
        static readonly RaycastHit[] hits=new RaycastHit[24];
        // What the camera would run into. The house around the hero and everything in it do not count.
        bool Blocked(Vector3 from,Vector3 way,float far,out float free)
        {
            free=far;
            int n=Physics.SphereCastNonAlloc(from,.23f,way,hits,far,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<n;i++)
            {
                var h=hits[i];
                if(h.distance>=free || h.distance<=0 && h.point==Vector3.zero || h.collider is CapsuleCollider && h.transform.name==Forest.Trunks) continue;
                if(home && (h.transform.IsChildOf(home.transform) || h.collider.GetComponentInParent<Building>() is {} b && (b.House==home || home.Inside(b.transform.position)) || home.Inside(h.point,.1f))) continue;
                free=h.distance;
            }
            return free<far;
        }

        // A story is told with the hero in sight: with a wall right behind him the eye turns to the nearest side that has room.
        internal string Sees67() { var heart=host.player.transform.position+Vector3.up*1.48f; string s="home "+(home?home.name:"none")+" on "+isActiveAndEnabled+" active "+host.Active; foreach(var h in Physics.RaycastAll(heart,(view.transform.position-heart).normalized,8)) s+=$" {h.distance:0.0} {h.collider.name}"; return s; }
        internal void Roomy67()
        {
            var feet=host.player.transform.position; if(House.Around(feet)) return; home=null; var heart=feet+Vector3.up*(host.Hero.Rides?2.33f:1.48f);
            float Room(float turn) { Blocked(heart,Quaternion.Euler(pitch,turn,0)*Vector3.back,distance,out float back); return Outside67(heart,Quaternion.Euler(pitch,turn,0)*Vector3.back,back); }
            if(Room(yaw)>distance-.1f) return; float best=-1, to=yaw;
            for(int i=0;i<16;i++) { float turn=yaw+(i%2==0?1:-1)*((i+1)/2)*22.5f; Blocked(heart,Quaternion.Euler(0,turn,0)*Vector3.forward,9,out float ahead); float good=Mathf.Min(Room(turn),distance)*2+ahead*.35f-Mathf.Abs(turn-yaw)*.01f; if(Physics.CheckSphere(heart+Quaternion.Euler(pitch,turn,0)*Vector3.back*Mathf.Min(Room(turn),distance),1.1f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) good-=6; if(good>best) { best=good; to=turn; } }
            yaw=Mathf.Repeat(to,360);
        }

        // Through an open door the eye would slip into a strange house and see only the back of its wall.
        static float Outside67(Vector3 from,Vector3 way,float far)
        {
            if(House.Around(from+way*far,.45f) is not {} strange) return far;
            while(far>.4f && strange.Inside(from+way*far,.45f)) far-=.25f; return Mathf.Max(.32f,far);
        }

        void LateUpdate()
        {
            if(!host.Active) return;
            host.Gaze66=view.transform.forward; Near=host.Nearby();
            var feet=host.player.transform.position;
            // One step more to leave than to enter, so that the roof does not blink on the threshold.
            if(home && home.Inside(feet,.35f)) { } else home=House.Around(feet);
            saddle=Mathf.MoveTowards(saddle,host.Hero.Rides?.85f:0,Time.deltaTime*3);
            var center=host.player.transform.position+Vector3.up*(1.48f+saddle);
            indoors=Mathf.MoveTowards(indoors,home && !host.Drawing?1:0,Time.deltaTime*2.6f);
            float inside=Mathf.SmoothStep(0,1,indoors);
            var rotation=Quaternion.Euler(Mathf.Lerp(pitch,Mathf.Max(pitch,roomPitch),inside),yaw,0);
            var ray=rotation*Vector3.back;
            House.Feet=feet;
            House.Look(host.Drawing?null:home,rotation*Vector3.forward,Time.deltaTime);
            if(field==0) field=view.fieldOfView;
            lean=Mathf.MoveTowards(lean,host.Drawing?1:0,Time.deltaTime*4);
            float zoom=Mathf.SmoothStep(0,1,lean);
            if(lean>0 || view.fieldOfView!=field) view.fieldOfView=Mathf.Lerp(field,aimField,zoom);
            float want=Mathf.Lerp(Mathf.Lerp(distance,Mathf.Max(distance,roomDistance),inside),Mathf.Min(distance,aimDistance),zoom);
            if(zoom>0)
            {
                float side=aimSide*zoom;
                if(Physics.SphereCast(center,.2f,rotation*Vector3.right,out var wall,side,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) side=wall.distance;
                center+=rotation*Vector3.right*side;
            }
            float radius=want;
            if(Blocked(center,ray,want,out float free)) radius=Mathf.Max(.32f,free-.38f); // logs and frames stand out of the wall they belong to
            if(!home) radius=Outside67(center,ray,radius);
            view.transform.SetPositionAndRotation(center+radius*ray,rotation);
        }
    }
}
