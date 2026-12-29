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
        const float Lowest=4;
        float field, lean, saddle;
        bool held;
        // The look before taking aim, and how much of the lift to the horizon is still to come.
        bool aimed;
        float before, lift, restAt;
        public Transform Near { get; private set; }

        // More pictures than the screen can show only heat the graphics card.
        void Awake() { if(!Application.isBatchMode) QualitySettings.vSyncCount=1; }

        void Update()
        {
            if(!host.Active) return;
            bool busy=hud && hud.Busy;
            var m=Mouse.current;
            if(m!=null && !busy)
            {
                if(m.rightButton.isPressed || host.Drawing)
                {
                    var d=m.delta.ReadValue()*lookSpeed;
                    yaw+=d.x;
                    pitch=Mathf.Clamp(pitch-d.y,host.Drawing?-aimUp:Mathf.Min(Lowest,pitch),68);
                    if(!host.Drawing) aimed=false;
                }
                // While a building is being placed the wheel turns it.
                if(!hud || !hud.Placing) distance=Mathf.Clamp(distance-m.scroll.ReadValue().y*.007f,2.4f,10f);
            }
            Hands(m,busy);
            Raise();
            var k=Keyboard.current;
            if(k==null) return;
            if(hud) hud.Keys(k);
            host.Pace(HamletServer.Owner,k.hKey.isPressed,k.tKey.wasPressedThisFrame);
            if(busy) return;
            var v=new Vector3((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),0,
                (k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0));
            if(k.leftArrowKey.isPressed) yaw-=120*Time.deltaTime;
            if(k.rightArrowKey.isPressed) yaw+=120*Time.deltaTime;
            host.MoveIntent(HamletServer.Owner,Quaternion.Euler(0,yaw,0)*v,k.shiftKey.isPressed);
            if(k.spaceKey.wasPressedThisFrame) host.JumpIntent(HamletServer.Owner);
            if(k.eKey.wasPressedThisFrame && !(hud && hud.Placing)) Use();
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
        void Hands(Mouse m,bool busy)
        {
            const string me=HamletServer.Owner;
            bool pressed=m!=null && m.leftButton.isPressed;
            if(m!=null && m.leftButton.wasPressedThisFrame && !busy && (!hud || hud.Free && !hud.Placing))
            {
                held=host.InHand is Item.Bow or Item.Musket;
                works=host.InHand is Item.Sabre or Item.Count || Gear.Heavy(host.InHand);
                if(Meals.Is(host.InHand)) host.Eat(me);
                else if(host.InHand==Item.Rod) { host.Angle(me,true); reels=true; }
                else host.Tap(me);
            }
            if(reels && (!pressed || busy)) { host.Angle(me,false); reels=false; }
            works&=pressed && !busy;
            bool fight=works && host.Threatened;
            if(!works || fight) host.Hew(me,false,fight);
            else if(!host.Hew(me,true) && !host.Work) host.Swing(me);
            if(fight) host.Swing(me);
            if(!pressed || busy)
            {
                if(held && host.Drawing) { if(busy) host.Draw(me,false); else host.Release(me); }
                held=false;
            }
            else if(held) host.Draw(me,true);
            if(m==null) return;
            var want=host.Drawing && held?CursorLockMode.Locked:CursorLockMode.None;
            if(Cursor.lockState!=want) Cursor.lockState=want;
            if(host.Drawing && held) host.Aim(me,AimWay());
        }

        // From the chest to the thing under the crosshair.
        public Vector3 AimWay()
        {
            var ray=new Ray(view.transform.position,view.transform.forward);
            float skip=Vector3.Distance(ray.origin,host.player.transform.position+Vector3.up*1.45f), far=host.AimRange;
            if(Physics.Raycast(ray.GetPoint(skip),ray.direction,out var hit,far,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) far=hit.distance;
            foreach(var p in host.wild)
            {
                if(!p.Alive || !p.gameObject.activeSelf) continue;
                float along=Vector3.Dot(p.Heart-ray.GetPoint(skip),ray.direction);
                if(along>0 && along<far && (ray.GetPoint(skip+along)-p.Heart).sqrMagnitude<1.2f) far=along;
            }
            return ray.GetPoint(skip+far)-(host.player.transform.position+Vector3.up*1.45f);
        }

        public void Use()
        {
            var t=host.Nearby();
            if(!t && hud && host.Offered>=0) { hud.OfferLand(); return; }
            if(!host.IsFallen(t) && hud && hud.Open(t)) return;
            if(host.Visiting) { if(t && Link.Current) { Link.Current.AskUse(host.Ticket(t)); host.SeeDig(t); } return; }
            host.Report(host.Interact(HamletServer.Owner,t));
        }

        void OnDisable() { Cursor.lockState=CursorLockMode.None; }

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

        void LateUpdate()
        {
            if(!host.Active) return;
            Near=host.Nearby();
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
            if(Blocked(center,ray,want,out float free)) radius=Mathf.Max(.32f,free-.12f);
            view.transform.SetPositionAndRotation(center+radius*ray,rotation);
        }
    }
}
