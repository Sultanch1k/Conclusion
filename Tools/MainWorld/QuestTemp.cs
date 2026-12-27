// Temporary views of hunting in a player build. CHECK COPY only: copy to Assets/TourTemp, build, run with -quest.
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Conclusion.World;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public class QuestTemp : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod] static void Go() { if(System.Environment.GetCommandLineArgs().Contains("-quest")) new GameObject("quest").AddComponent<QuestTemp>(); }
    const string Me=HamletServer.Owner;
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
    HamletServer host; PlayerView view;
    IEnumerator Shot(string n) { yield return null; yield return null; yield return null; yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/q-"+n+".png"); yield return null; yield return null; }
    IEnumerator Look(string n,Vector3 eye,Vector3 at,float fov=45) { view.enabled=false; var c=Camera.main; c.transform.position=eye; c.transform.LookAt(at); c.fieldOfView=fov; yield return Shot(n); }
    // A side with a clear view of the animal and room for the camera behind the hero.
    Vector3 Spot(Prey p,float far)
    {
        for(int i=0;i<24;i++)
        {
            var d=Quaternion.Euler(0,i*15,0)*Vector3.forward; var at=p.transform.position+d*far;
            if(Physics.CheckSphere(at+Vector3.up*1.2f,.9f) || Physics.SphereCast(at+Vector3.up*1.4f,.4f,-d,out _,far-1) || Physics.SphereCast(at+Vector3.up*1.7f,.5f,d+Vector3.up*.25f,out _,7)) continue;
            return at;
        }
        Debug.Log("TOUR no spot"); return p.transform.position+Vector3.back*far;
    }
    void Put(Vector3 p,Vector3 face) { host.player.enabled=false; host.player.transform.position=p+Vector3.up*.05f; host.player.transform.forward=face; host.player.enabled=true; Physics.SyncTransforms(); }
    void Set(string f,object v) => typeof(PlayerView).GetField(f,F).SetValue(view,v);
    void Health(float v) => typeof(HamletServer).GetProperty("Health").SetValue(host,v);
    static Vector3 Flat(Vector3 v) { v.y=0; return v.normalized; }
    IEnumerator Aim(Prey p,float t) { host.Draw(Me,true); for(float e=Time.time+t;Time.time<e;) { host.Aim(Me,p.Heart-(host.player.transform.position+Vector3.up*1.45f)); yield return null; } }
    IEnumerator Tap(Key k) { InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(k)); yield return null; yield return null; InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState()); yield return null; yield return null; }
    IEnumerator Start()
    {
        Application.runInBackground=true;
        yield return new WaitForSecondsRealtime(2);
        host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>();
        for(float e=Time.time+80;Time.time<e && host.Quests.Count==0;) yield return null;
        var q=host.Quests[0]; Debug.Log($"TOUR first {q.Key} x{q.need} tier {q.tier} reward {q.reward} at {host.Seconds/3600+8:0.0}h"); yield return Shot("1-news");
        yield return Tap(Key.J); yield return new WaitForSeconds(.4f); yield return Shot("2-far"); yield return Tap(Key.Escape);
        Put(host.trader.access.position,Flat(host.trader.transform.position-host.trader.access.position)); yield return new WaitForSeconds(.3f);
        typeof(HamletServer).GetMethod("Direct",F).Invoke(host,null);
        foreach(var x in host.Quests) Debug.Log("TOUR list "+x.Key+" x"+x.need);
        Debug.Log("TOUR take "+(host.TakeQuest(Me,q.id)??"ok")); view.hud.Toggle(GameHud.Panel.Market); yield return new WaitForSeconds(.4f); yield return Shot("3-market");
        view.hud.Toggle(GameHud.Panel.Quests); yield return new WaitForSeconds(.4f); yield return Shot("4-taken");
        view.hud.Toggle(GameHud.Panel.Quests); yield return new WaitForSeconds(.4f); yield return Shot("5-goal");
        if(q.kind==QuestKind.Goods) { System.Enum.TryParse<Item>(q.target,out var it); typeof(Stock).GetMethod("Add",F).Invoke(host.Store,new object[]{it,q.need}); }
        else foreach(var w in host.wild) typeof(Prey).GetMethod("Wound",F).Invoke(w,new object[]{500f,true,null});
        view.hud.Toggle(GameHud.Panel.Quests); yield return new WaitForSeconds(.4f); yield return Shot("6-ready");
        Debug.Log("TOUR finish "+(host.FinishQuest(Me,q.id)??"ok")+" coins "+host.Bag[Item.Coin]+" trust "+host.Reputation); yield return new WaitForSeconds(.4f); yield return Shot("7-paid");
        Debug.Log("TOUR done"); Application.Quit();
    }
}
