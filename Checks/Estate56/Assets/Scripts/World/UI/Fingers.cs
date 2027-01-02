using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    // What points at the world: the mouse, or on a phone the fingers. The game asks here and never the device.
    public static class Pointing
    {
        static int fingers=-1;
        // On a phone by itself; on a computer with -touch, to try it out.
        public static bool Touch
        {
            get=>(fingers<0?fingers=SystemInfo.deviceType==DeviceType.Handheld || Array.IndexOf(Environment.GetCommandLineArgs(),"-touch")>=0?1:0:fingers)==1;
            set=>fingers=value?1:0;
        }
        // Filled by the finger controls.
        internal static Vector2 Spot, Drag, Stick;
        internal static float Pinch;
        internal static bool Strike;
        internal static int StruckAt=-1, TappedAt=-1;
        static Mouse M=>Mouse.current;

        public static bool Any=>Touch || M!=null;
        public static Vector2 At=>Touch?Spot:Sight.Held?new Vector2(Screen.width,Screen.height)*.5f:M.position.ReadValue();
        // The camera goes round: the mouse moves while there is no cursor, the right button is held, or a finger goes over the picture.
        public static bool Turns=>Touch?Drag!=Vector2.zero:Sight.Held || M.rightButton.isPressed;
        public static Vector2 Delta=>Touch?Drag:Sight.Turn(M.delta.ReadValue());
        public static float Wheel=>Touch?Pinch:M.scroll.ReadValue().y;
        // The hand works: the left button, or the big round one.
        public static bool Works=>Touch?Strike:M!=null && !Sight.Quiet && M.leftButton.isPressed;
        public static bool Struck=>Touch?StruckAt==Time.frameCount:M!=null && !Sight.Quiet && M.leftButton.wasPressedThisFrame;
        // Something in the world is pointed at: the same button, or a short touch of the picture.
        public static bool Picked=>Touch?TappedAt==Time.frameCount:M!=null && M.leftButton.wasPressedThisFrame;
        internal static void Forget() { Drag=Stick=Vector2.zero; Pinch=0; Strike=false; StruckAt=TappedAt=-1; }
    }

    // The controls of a phone: a stick for the left thumb, the picture itself for turning round, round buttons for the right thumb.
    public sealed partial class GameHud
    {
        VisualElement fingers, zone, stick, knob;
        Button strike, jump, use, hand, placeLeft, placeRight, placeDone, order, retreat, bait, speak;
        VisualElement strikeIcon, useIcon;
        Keyboard pad;
        int lookBy=-1, pinchBy=-1, stickBy=-1, strikeBy=-1;
        Vector2 lookAt, pinchAt, began, turnSum;
        float beganTime, pinchSum, spread;
        bool tap, wantTap, wantStrike;
        const float Reach=78;

        bool IsPicture(VisualElement e)=>e==null || e==zone;

        // A key of the keyboard that is not there: everything that listens to keys hears the buttons too.
        void Press(params Key[] keys)
        {
            pad??=InputSystem.AddDevice<Keyboard>("Fingers");
            InputSystem.QueueStateEvent(pad,new KeyboardState(keys)); fingers.schedule.Execute(()=>InputSystem.QueueStateEvent(pad,new KeyboardState())).StartingIn(60);
        }

        void BuildFingers()
        {
            root.EnableInClassList("touch",Pointing.Touch);
            if(!Pointing.Touch) return;
            pad??=InputSystem.AddDevice<Keyboard>("Fingers"); pad.MakeCurrent();
            zone=root.Box("layer"); zone.SendToBack();
            zone.RegisterCallback<PointerDownEvent>(e=>
            {
                if(lookBy<0) { lookBy=e.pointerId; lookAt=began=e.position; beganTime=Time.unscaledTime; tap=true; Aim(lookAt); }
                else if(pinchBy<0) { pinchBy=e.pointerId; pinchAt=e.position; spread=Vector2.Distance(lookAt,pinchAt); tap=false; }
                else return;
                zone.CapturePointer(e.pointerId); e.StopPropagation();
            });
            zone.RegisterCallback<PointerMoveEvent>(e=>
            {
                Vector2 at=e.position;
                if(e.pointerId==pinchBy) pinchAt=at;
                else if(e.pointerId==lookBy)
                {
                    if((at-began).magnitude>14) tap=false;
                    if(pinchBy<0) { if(Placing) Aim(at); else if(!tap) turnSum+=new Vector2(at.x-lookAt.x,lookAt.y-at.y); }
                    lookAt=at;
                }
                if(pinchBy>=0) { float now=Vector2.Distance(lookAt,pinchAt); pinchSum+=now-spread; spread=now; }
            });
            void Off(int id)
            {
                if(id==lookBy) { if(tap && Time.unscaledTime-beganTime<.4f) { Aim(lookAt); wantTap=true; } lookBy=pinchBy; lookAt=pinchAt; pinchBy=-1; tap=false; }
                else if(id==pinchBy) pinchBy=-1;
            }
            zone.RegisterCallback<PointerUpEvent>(e=>{ Off(e.pointerId); zone.ReleasePointer(e.pointerId); });
            zone.RegisterCallback<PointerCancelEvent>(e=>{ tap=false; Off(e.pointerId); });

            fingers=chrome.Box("layer",true); fingers.SendToBack();
            stick=fingers.Box("stick"); knob=stick.Box("stick-knob",true);
            void Lean(Vector2 at)
            {
                var off=Vector2.ClampMagnitude(at-stick.worldBound.center,Reach);
                knob.style.translate=new Translate(off.x,off.y);
                Pointing.Stick=new Vector2(off.x,-off.y)/Reach;
            }
            stick.RegisterCallback<PointerDownEvent>(e=>{ if(stickBy>=0) return; stickBy=e.pointerId; stick.CapturePointer(stickBy); Lean(e.position); e.StopPropagation(); });
            stick.RegisterCallback<PointerMoveEvent>(e=>{ if(e.pointerId==stickBy) Lean(e.position); });
            void Still(int id) { if(id!=stickBy) return; stickBy=-1; knob.style.translate=new Translate(0,0); Pointing.Stick=Vector2.zero; }
            stick.RegisterCallback<PointerUpEvent>(e=>{ int id=e.pointerId; Still(id); stick.ReleasePointer(id); });
            stick.RegisterCallback<PointerCancelEvent>(e=>Still(e.pointerId));
            stick.RegisterCallback<PointerCaptureOutEvent>(e=>Still(e.pointerId));

            Button Round(string classes,string icon,string name,Action act)
            {
                var b=Push(fingers,"round "+classes,act);
                if(icon!=null) b.Icon(kit.Of(icon)??kit.Of(Enum.TryParse<Item>(icon,out var i)?i:Item.Count),"round-icon");
                b.Text(name,icon==null?"round-word":"round-name");
                return b;
            }
            strike=Round("round-strike",null,"",()=>{}); strikeIcon=strike.Icon(null,"round-icon");
            // The thumb that strikes or draws the bow turns the head as well.
            Vector2 last=default;
            strike.RegisterCallback<PointerDownEvent>(e=>{ if(strikeBy>=0) return; strikeBy=e.pointerId; last=e.position; Pointing.Strike=true; wantStrike=true; },TrickleDown.TrickleDown);
            strike.RegisterCallback<PointerMoveEvent>(e=>{ if(e.pointerId!=strikeBy) return; turnSum+=new Vector2(e.position.x-last.x,last.y-e.position.y); last=e.position; },TrickleDown.TrickleDown);
            void Rest(int id) { if(id==strikeBy) { strikeBy=-1; Pointing.Strike=false; } }
            strike.RegisterCallback<PointerUpEvent>(e=>Rest(e.pointerId),TrickleDown.TrickleDown);
            strike.RegisterCallback<PointerCancelEvent>(e=>Rest(e.pointerId),TrickleDown.TrickleDown);
            strike.RegisterCallback<PointerCaptureOutEvent>(e=>Rest(e.pointerId));
            jump=Round("round-jump",null,"Стрибок",()=>host.JumpIntent(Me));
            use=Round("round-use",null,"Дія",()=>player.Use());
            hand=Round("round-hand",null,"Руки",SwapHand);
            placeLeft=Round("round-hand",null,"Ліворуч",()=>Turn(-(plan!=null && plan.strength>0?1:3)));
            placeRight=Round("round-use",null,"Праворуч",()=>Turn(plan!=null && plan.strength>0?1:3));
            placeDone=Round("round-jump",null,"Готово",()=>Press(Key.Escape));
            order=Round("round-order",null,"Наказ",()=>Press(Preferences.Of(KeyAct.Order)));
            retreat=Round("round-retreat",null,"Відхід",()=>Press(Key.LeftShift,Preferences.Of(KeyAct.Order)));
            bait=Round("round-order",null,"Принада",()=>host.Chum(Me));
            speak=Round("round-speak",null,"Розмова",OpenTalk);
        }
        void Aim(Vector2 panel) { float k=Screen.width/Mathf.Max(1,root.resolvedStyle.width); Pointing.Spot=new Vector2(panel.x*k,Screen.height-panel.y*k); }

        // Before the hero moves: what the fingers have done since the last frame.
        internal void Feel()
        {
            if(!Pointing.Touch || fingers==null) return;
            if(Keyboard.current==null) pad.MakeCurrent();
            Pointing.Drag=turnSum; Pointing.Pinch=pinchSum*3; turnSum=Vector2.zero; pinchSum=0;
            if(wantStrike) { wantStrike=false; if(Pointing.Strike || strikeBy<0) Pointing.StruckAt=Time.frameCount; }
            if(wantTap) { wantTap=false; if(!Placing) Pointing.TappedAt=Time.frameCount; }
            bool idle=Busy || Talking;
            if(idle) { Pointing.Strike=false; Pointing.Stick=Vector2.zero; Pointing.Drag=Vector2.zero; }
            fingers.Show(!idle);
            bool put=Placing;
            placeLeft.Show(put && plan!=null); placeRight.Show(put && plan!=null); placeDone.Show(put); jump.Show(!put); use.Show(!put && (player.Near || host.Offered>=0)); hand.Show(!put);
            bool leads=host.Campaign.leads, rod=host.InHand==Item.Rod;
            order.Show(!put && leads); retreat.Show(!put && leads); bait.Show(!put && rod && !leads); speak.Show(!put && InCompany);
            var held=put?kit.Of("a_Build"):host.Hero.Rides && host.SaddleArm!=Item.Count?kit.Of(host.SaddleArm):kit.Of(host.InHand)??kit.Of("a_Work");
            strikeIcon.style.backgroundImage=held;
        }
        void OnDisable() { Pointing.Forget(); if(pad!=null) { InputSystem.RemoveDevice(pad); pad=null; } }
    }
}
