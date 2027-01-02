#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

// The real mouse path: a mouse and a keyboard that only the test has, the real camera and the real windows.
public class Sight60PlayTests : Wire48Base
{
    Mouse mouse; Keyboard keys; PlayerView eyes; GameHud hud; bool free; InputSettings.BackgroundBehavior focus; InputSettings.EditorInputBehaviorInPlayMode editor;
    [OneTimeSetUp] public void Before() { HamletServer.Market56Wanted=true; free=Preferences.FreeLook; }
    [OneTimeTearDown] public void After() { HamletServer.Market56Wanted=null; Preferences.FreeLook=free; }
    [TearDown] public void Leave() { Sight.Front=null; if(eyes) { InputSystem.settings.backgroundBehavior=focus; InputSystem.settings.editorInputBehaviorInPlayMode=editor; } if(mouse!=null) InputSystem.RemoveDevice(mouse); if(keys!=null) InputSystem.RemoveDevice(keys); mouse=null; keys=null; }
    void Mice(Vector2 delta,bool left=false,bool right=false)
    {
        var s=new MouseState{position=new Vector2(40,40),delta=delta}; if(left) s=s.WithButton(MouseButton.Left); if(right) s=s.WithButton(MouseButton.Right); InputSystem.QueueStateEvent(mouse,s);
    }
    IEnumerator Turn(System.Action<float> got,bool right=false) { yield return Rest(); float was=eyes.yaw; for(int i=0;i<5;i++) { Mice(new Vector2(60,0),right:right); yield return null; if(i==3) Debug.Log($"SIGHT60 held {Sight.Held} quiet {Sight.Quiet} current {Mouse.current?.name} delta {mouse.delta.ReadValue()} busy {hud.Busy} {hud.Talking} {hud.Telling} active {host.Active} yaw {eyes.yaw} enabled {eyes.isActiveAndEnabled} {mouse.enabled}"); } Mice(Vector2.zero); yield return null; yield return null; got(Mathf.DeltaAngle(was,eyes.yaw)); }
    IEnumerator Rest() { Mice(Vector2.zero); for(int i=0;i<5;i++) yield return null; }
    IEnumerator Tap(Key k) { InputSystem.QueueStateEvent(keys,new KeyboardState(k)); yield return null; yield return null; InputSystem.QueueStateEvent(keys,new KeyboardState()); yield return null; yield return null; }

    [UnityTest,Timeout(240000)] public IEnumerator TheMouseLooksRoundAndWindowsGetTheCursor()
    {
        yield return new WaitForSeconds(2); eyes=host.player.GetComponent<PlayerView>(); hud=Object.FindAnyObjectByType<GameHud>(); Preferences.FreeLook=true;
        mouse=InputSystem.AddDevice<Mouse>("Test mouse"); keys=InputSystem.AddDevice<Keyboard>("Test keys"); mouse.MakeCurrent(); keys.MakeCurrent(); float by=0;
        // Without a window in front the events would be dropped.
        focus=InputSystem.settings.backgroundBehavior; editor=InputSystem.settings.editorInputBehaviorInPlayMode; InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus; InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; eyes.enabled=true; InputSystem.EnableDevice(mouse); InputSystem.EnableDevice(keys);
        Sight.Front=false; yield return Turn(x=>by=x); Assert.AreEqual(0,by,.01f,"another program is in front"); Assert.False(Sight.Held);
        Sight.Front=true; yield return Rest(); Assert.True(Sight.Held,$"layered {hud.Layered} placing {hud.Placing}"); yield return Turn(x=>by=x); Debug.Log($"SIGHT60 300 px turn {by}"); Assert.Greater(Mathf.Abs(by),20);
        // Whole circle without a button.
        float all=0; float last=eyes.yaw; for(int i=0;i<90 && Mathf.Abs(all)<360;i++) { Mice(new Vector2(120,0)); yield return null; all+=Mathf.DeltaAngle(last,eyes.yaw); last=eyes.yaw; } Assert.GreaterOrEqual(Mathf.Abs(all),360);
        foreach(var (key,panel) in new[]{(KeyAct.Map,GameHud.Panel.Map),(KeyAct.Bag,GameHud.Panel.Bag),(KeyAct.Estate,GameHud.Panel.Estate)})
        {
            yield return Rest(); yield return Tap(Preferences.Of(key)); Assert.AreEqual(panel,hud.Shown); Assert.False(Sight.Held,panel+""); yield return Turn(x=>by=x); Assert.AreEqual(0,by,.01f,panel+" stands still");
            // The press that closes the window is not a blow.
            Mice(Vector2.zero,true); yield return null; yield return Tap(Key.Escape); Assert.AreEqual(GameHud.Panel.None,hud.Shown); Assert.True(Sight.Held); Assert.True(Sight.Quiet); Assert.False(Pointing.Works); yield return Rest(); Assert.False(Sight.Quiet);
        }
        // The cursor for the icons, while a key is held.
        InputSystem.QueueStateEvent(keys,new KeyboardState(Preferences.Of(KeyAct.Cursor))); yield return null; yield return null; Assert.False(Sight.Held); InputSystem.QueueStateEvent(keys,new KeyboardState()); yield return Rest(); Assert.True(Sight.Held);
        // Somebody of the family is asked: the ring needs the cursor, a second Esc does not open the settings.
        yield return Tap(Key.F1); Assert.True(hud.MenuOpen); Assert.False(Sight.Held); yield return Tap(Key.Escape); Assert.False(hud.MenuOpen); Assert.AreEqual(GameHud.Panel.None,hud.Shown); Assert.True(Sight.Held);
        // The hand works in the middle of the picture, wherever the cursor was left.
        yield return Rest(); Assert.True(hud.Free); Mice(Vector2.zero,true); yield return null; yield return null; Assert.True(Pointing.Works); yield return Rest();
        // The old way.
        Preferences.FreeLook=false; yield return Rest(); Assert.False(Sight.Held); yield return Turn(x=>by=x); Assert.AreEqual(0,by,.01f); yield return Turn(x=>by=x,true); Assert.Greater(Mathf.Abs(by),20);
        // A hundred openings and closings leave the mouse where it belongs.
        Preferences.FreeLook=true; for(int i=0;i<100;i++) { yield return Tap(Preferences.Of(i%2==0?KeyAct.Map:KeyAct.Bag)); Assert.False(Sight.Held); yield return Tap(Key.Escape); } yield return Rest(); Assert.True(Sight.Held);
        yield return null;
    }
}
#endif
