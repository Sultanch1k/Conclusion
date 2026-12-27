// Temporary tour of a player build. CHECK COPY only: copy to Assets/TourTemp, build, run with -tour.
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Conclusion.World;
public class TourTemp : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod] static void Go() { if(System.Environment.GetCommandLineArgs().Contains("-tour")) new GameObject("tour").AddComponent<TourTemp>(); if(System.Environment.GetCommandLineArgs().Contains("-probe")) new GameObject("probe").AddComponent<ProbeTemp>(); }
    HamletServer host; PlayerView view; GameHud hud;
    IEnumerator Shot(string n) { yield return new WaitForSecondsRealtime(.45f); yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/t-"+n+".png"); yield return null; yield return null; }
    void Put(Vector3 p,float yaw) { host.player.enabled=false; host.player.transform.position=p; host.player.enabled=true; Physics.SyncTransforms(); view.yaw=yaw; }
    IEnumerator Start()
    {
        Application.runInBackground=true;
        yield return new WaitForSecondsRealtime(2);
        host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>(); hud=FindAnyObjectByType<GameHud>();
        yield return Shot("01-start");
        float t0=Time.realtimeSinceStartup; int f0=Time.frameCount; float worst=0;
        while(Time.realtimeSinceStartup-t0<6) { worst=Mathf.Max(worst,Time.unscaledDeltaTime); yield return null; }
        Debug.Log($"TOUR mean ms {(Time.realtimeSinceStartup-t0)*1000/(Time.frameCount-f0):0.00} worst {worst*1000:0.0}");
        hud.Toggle(GameHud.Panel.Settings); yield return Shot("02-menu");
        hud.Toggle(GameHud.Panel.Orders); yield return Shot("03-family"); hud.Toggle(GameHud.Panel.Orders);
        var o=host.family[0]; float until=Time.realtimeSinceStartup+40;
        while(!o.ActiveSite && Time.realtimeSinceStartup<until) yield return null;
        var side=o.transform.position-o.ActiveSite.transform.position; side.y=0; side=side.normalized;
        Put(o.transform.position+side*2.3f+Vector3.Cross(side,Vector3.up)*.6f,Quaternion.LookRotation(-side).eulerAngles.y+18); view.distance=4.2f; view.pitch=10;
        host.player.transform.forward=-side;
        yield return Shot("04-near"); hud.OpenMenu(o); yield return Shot("05-ring");
        Camera.main.fieldOfView=30; yield return Shot("06-oksana"); Camera.main.fieldOfView=55;
        hud.CloseMenu(); host.Talk("household-1",o); 
        Put(host.Pantry.access.position+Vector3.up*.03f,view.yaw); view.distance=5.8f; view.pitch=19; yield return null; yield return null;
        hud.Toggle(GameHud.Panel.Bag); yield return Shot("07-bag"); hud.Toggle(GameHud.Panel.Bag);
        var bench=host.sites.First(s=>s.kind==SiteKind.Bench); Put(bench.access.position+Vector3.up*.03f,0); yield return null; yield return null;
        hud.Open(bench.transform); yield return Shot("08-craft"); host.Craft("household-1",1); yield return Shot("09-crafting"); hud.Toggle(GameHud.Panel.Craft);
        Put(host.trader.access.position+Vector3.up*.03f,0); yield return null; yield return null; yield return Shot("10-stall");
        hud.Toggle(GameHud.Panel.Market); yield return Shot("11-market"); hud.Toggle(GameHud.Panel.Market);
        Put(host.trader.access.position+new Vector3(-5,.03f,-2),200); view.pitch=8; yield return new WaitForSecondsRealtime(.4f);
        host.JumpIntent("household-1"); yield return new WaitForSecondsRealtime(.22f); yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/t-12-jump.png"); yield return new WaitForSecondsRealtime(.6f);
        view.distance=3.4f; view.pitch=9; Put(host.trader.access.position+new Vector3(-5,.03f,-2),20); host.player.transform.forward=new Vector3(-.55f,0,-1);
        void Bag(string call,Item i) => host.Bag.GetType().GetMethod(call,System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(host.Bag,new object[]{i,1});
        for(int i=0;i<(int)Item.Count;i++) { Bag("Add",(Item)i); host.Equip("household-1",(Item)i); yield return Shot("h-"+(Item)i); Bag("Take",(Item)i); }
        Bag("Add",Item.Food);
        host.Equip("household-1",Item.Food); view.enabled=false; for(float t=0;t<.45f;t+=Time.deltaTime) { host.MoveIntent("household-1",new Vector3(-1,0,-.3f),true); yield return null; } ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/t-h-run.png"); yield return null; yield return null; view.enabled=true; host.Equip("household-1",Item.Axe); view.yaw=-60; view.pitch=14; yield return Shot("h-axe-back");
        view.distance=5; hud.Toggle(GameHud.Panel.Bag); yield return Shot("14-hold-bag"); hud.Toggle(GameHud.Panel.Bag); host.Equip("household-1",Item.Count);
        view.yaw=20; view.pitch=17; view.distance=8;
        foreach(var h in new[]{19.6,23,30}) { host.GetType().GetProperty("Seconds").SetValue(host,(h-8)*3600); host.GetType().GetField("nextTick",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(host,(h-8)*3600); yield return Shot("13-hour"+(int)h); }
        Debug.Log("TOUR done"); Application.Quit();
    }
}
public class ProbeTemp : MonoBehaviour
{
    // Quits as soon as the HUD answers, or reports that it never did.
    IEnumerator Start()
    {
        Application.runInBackground=true;
        for(float t=0;t<4;t+=Time.unscaledDeltaTime)
        {
            yield return null;
            var d=FindAnyObjectByType<UnityEngine.UIElements.UIDocument>();
            bool ok=false; try { ok=d && d.rootVisualElement!=null && d.rootVisualElement.Q(className:"hero")!=null; } catch {}
            if(ok) { Debug.Log("PROBE ok"); Application.Quit(); yield break; }
        }
        Debug.Log("PROBE no hud"); Application.Quit();
    }
}
