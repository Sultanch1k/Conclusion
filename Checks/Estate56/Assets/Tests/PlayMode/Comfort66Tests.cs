#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

// Block 66 with real presses: the ring of things, the way that is walked by itself, the next thing at hand.
public class Comfort66Tests : Wire48Base
{
    Mouse mouse; Keyboard keys; PlayerView eyes; GameHud hud; bool free; InputSettings.BackgroundBehavior focus; InputSettings.EditorInputBehaviorInPlayMode editor;
    [OneTimeSetUp] public void Before() { HamletServer.Market56Wanted=true; free=Preferences.FreeLook; }
    [OneTimeTearDown] public void After() { HamletServer.Market56Wanted=null; Preferences.FreeLook=free; }
    [TearDown] public void Leave() { Sight.Front=null; if(eyes) { InputSystem.settings.backgroundBehavior=focus; InputSystem.settings.editorInputBehaviorInPlayMode=editor; } if(mouse!=null) InputSystem.RemoveDevice(mouse); if(keys!=null) InputSystem.RemoveDevice(keys); mouse=null; keys=null; }
    void Mice(Vector2 delta) { InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(40,40),delta=delta}); }
    void Hold(params Key[] k) { InputSystem.QueueStateEvent(keys,new KeyboardState(k)); }
    IEnumerator Tap(Key k) { Hold(k); yield return null; yield return null; Hold(); yield return null; yield return null; }
    IEnumerator Ready()
    {
        yield return new WaitForSeconds(2); eyes=host.player.GetComponent<PlayerView>(); hud=Object.FindAnyObjectByType<GameHud>(); Preferences.FreeLook=true; mouse=InputSystem.AddDevice<Mouse>("Test mouse"); keys=InputSystem.AddDevice<Keyboard>("Test keys"); mouse.MakeCurrent(); keys.MakeCurrent();
        focus=InputSystem.settings.backgroundBehavior; editor=InputSystem.settings.editorInputBehaviorInPlayMode; InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus; InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; eyes.enabled=true; InputSystem.EnableDevice(mouse); InputSystem.EnableDevice(keys); Sight.Front=true; Mice(Vector2.zero); for(int i=0;i<8;i++) yield return null;
    }
    RenderTexture ui; UnityEngine.UIElements.UIDocument doc;
    // The world from the camera with the windows over it.
    IEnumerator Snap(string n)
    {
        if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null) yield break; Directory.CreateDirectory("D:/CONCLUSION/Checks/Look66"); doc=Object.FindAnyObjectByType<UnityEngine.UIElements.UIDocument>(); if(!ui) ui=new RenderTexture(1600,900,24); var cam=eyes.view; cam.targetTexture=ui; cam.Render(); cam.targetTexture=null; doc.panelSettings.targetTexture=ui; for(int j=0;j<2;j++) { yield return null; cam.targetTexture=ui; cam.Render(); cam.targetTexture=null; } yield return null;
        var image=new Texture2D(1600,900,TextureFormat.RGB24,false); RenderTexture.active=ui; image.ReadPixels(new Rect(0,0,1600,900),0,0); image.Apply(); RenderTexture.active=null; File.WriteAllBytes($"D:/CONCLUSION/Checks/Look66/{n}.png",image.EncodeToPNG()); doc.panelSettings.targetTexture=null; yield return null;
    }
    void Stand(Vector3 at) { var c=host.Hero.Body; c.enabled=false; c.transform.position=at+Vector3.up*.05f; c.enabled=true; Physics.SyncTransforms(); }
    static float Flat(Vector3 a,Vector3 b)=>new Vector2(a.x-b.x,a.z-b.z).magnitude;

    [UnityTest,Timeout(300000)] public IEnumerator TheRingPutsAThingIntoTheHand()
    {
        yield return Ready(); var q=Preferences.Of(KeyAct.Hand); host.Bag.Add(Item.Axe,1); host.Bag.Add(Item.Bow,1); yield return null; yield return Tap(Key.Digit1); Assert.AreNotEqual(Item.Count,host.InHand); yield return Tap(q); Assert.AreEqual(Item.Count,host.InHand,"a short press puts away"); Assert.False(hud.Wheel);
        Hold(q); yield return new WaitForSecondsRealtime(.5f); Assert.True(hud.Wheel); float yaw=eyes.yaw; for(int i=0;i<4;i++) { Mice(new Vector2(20,20)); yield return null; } Mice(Vector2.zero); yield return null; yield return null; Assert.AreEqual(yaw,eyes.yaw,.01f,"the head stands still"); Assert.AreEqual(1,hud.WheelOn);
        yield return Snap("wheel");
        Hold(); yield return null; yield return null; yield return null; Assert.False(hud.Wheel); Assert.AreEqual(Item.Bow,host.InHand);
        Hold(q); yield return new WaitForSecondsRealtime(.5f); Hold(); yield return null; yield return null; yield return null; Assert.False(hud.Wheel); Assert.AreEqual(Item.Bow,host.InHand,"nothing chosen, nothing changed");
    }
    [UnityTest,Timeout(300000)] public IEnumerator TheHeroWalksToTheMarkByHimself()
    {
        yield return Ready(); var x=Preferences.Of(KeyAct.Auto); var from=Town65.Root.Find("Arch_Host").position+Vector3.back*8; Stand(host.land.Rest(from)); yield return new WaitForSeconds(1); var gate=Addresses.Current.list.Where(a=>a.side==Side.Host).Select(a=>host.land.Rest(new Vector3(a.gate.x,0,a.gate.y))).Where(g=>Flat(g,from)>55).OrderBy(g=>Flat(g,from)).First(); var bell=gate; hud.GoTo(bell,"Дім"); yield return Until(()=>hud.WayKnown,20); float far=Flat(host.player.transform.position,bell); yield return Tap(x); Assert.True(eyes.Auto,host.Notice); yield return new WaitForSeconds(2);
        yield return Snap("auto");
        // His own step takes the way over at once.
        Hold(Key.S); yield return null; yield return null; yield return null; Assert.False(eyes.Auto); Hold(); yield return new WaitForSeconds(.3f); var still=host.player.transform.position; yield return new WaitForSeconds(.7f); Assert.Less(Flat(still,host.player.transform.position),.3f); Assert.Greater(Flat(from,still),3);
        yield return Tap(x); Assert.True(eyes.Auto,host.Notice); yield return Until(()=>!eyes.Auto,60); float left=Flat(host.player.transform.position,bell); Debug.Log($"COMFORT66 walked from {far:0.0} to {left:0.0}: {host.Notice}"); Assert.Less(left,9); Assert.False(eyes.Auto);
        // Without a mark it goes straight on, and a window stops it.
        yield return new WaitForSeconds(1); while(hud.Flagged) { hud.GoNowhere(); yield return null; yield return null; } Stand(host.land.Rest(from)); yield return null; yield return Tap(x); Assert.True(eyes.Auto); yield return new WaitForSeconds(.4f); yield return Tap(Preferences.Of(KeyAct.Map)); Assert.False(eyes.Auto); yield return Tap(Key.Escape);
    }
    [UnityTest,Timeout(300000)] public IEnumerator TheHorseGoesByItselfToo()
    {
        yield return Ready(); var from=host.land.Rest(Town65.Root.Find("Arch_Host").position+Vector3.back*8); Stand(from); host.Bag.Add(Item.Horse,1); yield return new WaitForSeconds(.5f); Assert.True(host.Equip(HamletServer.Owner,Item.Horse),host.Notice); yield return Until(()=>host.Hero.Rides,5);
        var goal=Addresses.Current.list.Where(a=>a.side==Side.Host).Select(a=>host.land.Rest(new Vector3(a.gate.x,0,a.gate.y))).Where(g=>Flat(g,from)>90).OrderBy(g=>Flat(g,from)).First(); hud.GoTo(goal,"Дім"); yield return Until(()=>hud.WayKnown && hud.Bound=="Дім",20); yield return Tap(Preferences.Of(KeyAct.Auto)); Assert.True(eyes.Auto,host.Notice); float since=Time.time; yield return Until(()=>!eyes.Auto,90); Debug.Log($"COMFORT66 rode to {Flat(host.player.transform.position,goal):0.0} in {Time.time-since:0} s: {host.Notice}"); Assert.Less(Flat(host.player.transform.position,goal),10);
    }
    [UnityTest,Explicit,Timeout(560000)] public IEnumerator DeadSpot()
    {
        yield return Ready(); host.Bag.Add(Item.Horse,1); yield return new WaitForSeconds(.5f); host.Equip(HamletServer.Owner,Item.Horse); yield return Until(()=>host.Hero.Rides,5); var at=host.land.Rest(new Vector3(372,0,64)); Stand(host.land.Rest(new Vector3(376,0,64))); var to=host.land.Rest(host.BeforeTailor(Side.Free)); hud.GoTo(to,"Далеко"); yield return Until(()=>hud.WayKnown && hud.Bound=="Далеко",40); Debug.Log("COMFORT66 route "+string.Join(" ",hud.Route.Take(8).Select(r=>r.ToString("0.0"))));
        foreach(var h in Physics.OverlapSphere(new Vector3(368.5f,1,64),4)) Debug.Log($"COMFORT66 near {h.name} < {h.transform.parent?.name} {h.GetType().Name} trig {h.isTrigger} {h.bounds.center:0.0} {h.bounds.size:0.0}"); var line=""; for(float x=360;x<=376;x+=1) line+=$" {x}:{host.land.Height(new Vector3(x,0,64)):0.00}/{(UnityEngine.AI.NavMesh.SamplePosition(new Vector3(x,host.land.Height(new Vector3(x,0,64)),64),out var n,1,-1)?n.position.y.ToString("0.00"):"-")}"; Debug.Log("COMFORT66 ground"+line);
        var c=host.Hero.Body; Debug.Log($"COMFORT66 body r {c.radius} h {c.height} slope {c.slopeLimit} step {c.stepOffset}"); yield return Tap(Preferences.Of(KeyAct.Auto)); for(int i=0;i<12;i++) { yield return new WaitForSeconds(.6f); Debug.Log($"COMFORT66 step {i} {host.player.transform.position:0.00} auto {eyes.Auto} flags {c.collisionFlags} steer {hud.Steer66(Vector3.forward,true)} route1 {(hud.Route.Count>1?hud.Route[1].ToString("0.0"):"-")} {host.Notice}"); }
    }
    [UnityTest,Explicit,Timeout(560000)] public IEnumerator LongRoads()
    {
        yield return Ready(); int come=0, all=0; host.Bag.Add(Item.Horse,1); yield return new WaitForSeconds(.5f); host.Equip(HamletServer.Owner,Item.Horse);
        foreach(var (a,b) in new[]{(Side.Host,Side.Crown),(Side.Free,Side.Host),(Side.Tsar,Side.Free),(Side.Khan,Side.Free)})
        {
            var from=host.land.Rest(host.BeforeTailor(a)); var to=host.land.Rest(host.BeforeTailor(b)); all++; while(host.Hero.Rides==false) { host.Equip(HamletServer.Owner,Item.Horse); yield return new WaitForSeconds(.3f); } Stand(from); yield return new WaitForSeconds(1); hud.GoTo(to,"Далеко"); yield return Until(()=>hud.WayKnown && hud.Bound=="Далеко",40); float way=hud.Distance, t=Time.time; Time.timeScale=3; yield return Tap(Preferences.Of(KeyAct.Auto)); float end=Time.realtimeSinceStartup+100; while(eyes.Auto && Time.realtimeSinceStartup<end) yield return null; Time.timeScale=1; float left=Flat(host.player.transform.position,to); if(left<12) come++;
            Debug.Log($"COMFORT66 long {a}-{b} way {way:0} left {left:0} in {Time.time-t:0} s at {host.player.transform.position}: {host.Notice}"); eyes.Halt66(null); hud.GoNowhere();
        }
        Assert.AreEqual(all,come);
    }
    [UnityTest,Explicit,Timeout(300000)] public IEnumerator Pictures()
    {
        yield return Ready(); Stand(host.BeforeTailor(Side.Host)); yield return new WaitForSeconds(1.5f); host.Report("Напис про подію стоїть під верхнім рядком кнопок і нічого не закриває"); yield return new WaitForSeconds(.4f); yield return Snap("toast");
        hud.Toggle(GameHud.Panel.Map); yield return new WaitForSeconds(.5f); host.Report("Ви на карті: напис унизу, назву вікна видно"); yield return new WaitForSeconds(.4f); yield return Snap("toast_map"); hud.Toggle(GameHud.Panel.Map);
        typeof(GameHud).GetField("settingsOn",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(hud,3); hud.Toggle(GameHud.Panel.Settings); yield return new WaitForSeconds(.7f); yield return Snap("keys");
    }
    [UnityTest,Timeout(300000)] public IEnumerator TheEyesChooseAndTheKeyOffersTheNext()
    {
        yield return Ready(); eyes.enabled=false; host.Gaze66=default; int found=0, turned=0; foreach(var s in host.sites.Where(s=>s && s.Lot<0 && s.access).OrderBy(s=>Flat(s.transform.position,host.player.transform.position)).Take(40))
        {
            Stand(s.access.position); yield return null; host.Gaze66=default; var now=host.Nearby(); if(!now || host.Other66(now) is not {} other) continue; found++; Assert.AreSame(now,host.Nearby(),"asking changes nothing"); Assert.True(host.Pass66()); var next=host.Nearby(); Assert.AreNotSame(now,next); Assert.NotNull(next); Stand(s.access.position+Vector3.right*3); host.Nearby(); Stand(s.access.position); host.Nearby();
            for(int i=0;i<8;i++) { host.Gaze66=Quaternion.Euler(0,i*45,0)*Vector3.forward; if(host.Nearby()!=now) { turned++; break; } } if(found>=8) break;
        }
        var sites=host.sites.Where(s=>s && s.Lot<0 && s.access).ToArray(); int pairs=0; for(int a=0;a<sites.Length && pairs<12;a++) for(int b=a+1;b<sites.Length && pairs<12;b++)
        {
            var p=sites[a].access.position; var q=sites[b].access.position; if(Flat(p,q) is <.5f or >2.2f) continue; Stand((p+q)/2); yield return null; host.Gaze66=default; host.Pass66(); Stand((p+q)/2+Vector3.right*5); host.Nearby(); Stand((p+q)/2); pairs++; var seen=new System.Collections.Generic.HashSet<Transform>(); for(int i=0;i<8;i++) { host.Gaze66=Quaternion.Euler(0,i*45,0)*Vector3.forward; if(host.Nearby() is {} t) seen.Add(t); } if(seen.Count>1) turned++;
        }
        Debug.Log($"COMFORT66 pairs {pairs} chosen by the look {turned}"); if(pairs>0) Assert.Greater(turned,0);
        Debug.Log($"COMFORT66 places with two things {found}, where the look chooses {turned}"); Assert.Greater(found,0);
    }
}
#endif
