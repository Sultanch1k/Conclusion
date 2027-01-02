using UnityEngine;
using UnityEngine.InputSystem;

namespace Conclusion.World
{
    // The one place that decides whether the mouse turns the head or moves a cursor.
    public static class Sight
    {
        // The mouse belongs to the view: no cursor, any movement looks round.
        public static bool Held { get; private set; }
        // Robots walk in a visible window too, and must not take the mouse from whoever sits at the computer.
        public static bool Off;
        // A test has no window of its own: it says itself whether the game is in front.
        public static bool? Front;
        internal static bool InFront=>Front ?? Application.isFocused;
        static bool quiet;
        static int since;

        // Chosen in the settings, the window in front, nothing open that asks for a choice, no key that calls the cursor. Taking aim is always done with the whole mouse.
        public static bool Holds(bool chosen,bool front,bool layer,bool placing,bool key,bool aims)=>front && !layer && (aims || chosen && !placing && !key);

        // The press that closed a window or brought the game to the front is not a blow, and the first movement after it is not a turn.
        public static bool Quiet=>Held && quiet;
        internal static void Tick(bool hold)
        {
            if(Off || Pointing.Touch || Application.isBatchMode && Front==null) hold=false;
            if(hold!=Held) { Held=hold; since=Time.frameCount; quiet=hold; }
            if(quiet && Time.frameCount-since>2 && !(Mouse.current?.leftButton.isPressed ?? false)) quiet=false;
            var want=hold?CursorLockMode.Locked:CursorLockMode.None;
            if(Off || Application.isBatchMode) return;
            if(Cursor.lockState!=want) Cursor.lockState=want;
            if(Cursor.visible==hold) Cursor.visible=!hold;
        }
        internal static Vector2 Turn(Vector2 delta)=>Held && Time.frameCount-since<=2?Vector2.zero:Vector2.ClampMagnitude(delta,400);
    }
}
