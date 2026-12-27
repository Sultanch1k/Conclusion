// Temporary views of hunting in a player build. CHECK COPY only: copy to Assets/TourTemp, build, run with -aid.
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Conclusion.World;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public class AidTemp : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod] static void Go() { if(System.Environment.GetCommandLineArgs().Contains("-aid")) new GameObject("aid").AddComponent<AidTemp>(); }
    const string Me=HamletServer.Owner;
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
    HamletServer host; PlayerView view;
    IEnumerator Shot(string n) { yield return null; yield return null; yield return null; yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/a-"+n+".png"); yield return null; yield return null; }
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
    IEnumerator Fight(string n,Relative man,Prey boar,float far)
    {
        view.enabled=true; Health(100); var from=Spot(boar,4); Put(from,Flat(boar.transform.position-from));
        man.Agent.Warp(Spot(boar,far)); typeof(Prey).GetMethod("Wound",F).Invoke(boar,new object[]{10f,true,null});
        typeof(Prey).GetMethod("Enter",F).Invoke(boar,new object[]{Mood.Chase});
        bool hit=false, stand=false;
        for(float e=Time.time+16;Time.time<e && boar.Alive;)
        {
            Health(100);
            if(!stand && man.Defending) { stand=true; Debug.Log($"TOUR {n} defending melee {man.Melee}"); }
            if(!hit && (man.Striking || man.Aiming))
            {
                hit=true; yield return new WaitForSeconds(.55f);
                var d=Flat(boar.transform.position-man.transform.position); var r=Vector3.Cross(Vector3.up,d); var mid=(boar.transform.position+man.transform.position)/2;
                yield return Look(n+"-side",mid+r*4.2f-d*.6f+Vector3.up*1.9f,mid+Vector3.up*.7f); view.enabled=true; yield return Shot(n+"-hud");
            }
            yield return null;
        }
        Debug.Log($"TOUR {n} boar {boar.Health} alive {boar.Alive} loot {boar.Loot} shots {man.Shots} mood {boar.Mood}");
    }
    IEnumerator Start()
    {
        Application.runInBackground=true;
        yield return new WaitForSecondsRealtime(2);
        host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>(); var man=host.family.First(r=>r.id=="Остап");
        yield return Tap(Key.Digit1); Debug.Log("TOUR key1 "+host.InHand); yield return new WaitForSeconds(.4f); yield return Shot("1-axe");
        yield return Tap(Key.Digit2); Debug.Log("TOUR key2 "+host.InHand); yield return new WaitForSeconds(.4f); yield return Shot("2-bow");
        yield return Tap(Key.Digit3); Debug.Log("TOUR key3 "+host.InHand); yield return Tap(Key.Digit3); Debug.Log("TOUR key3 again "+host.InHand);
        yield return Tap(Key.F2); yield return new WaitForSeconds(.4f); Debug.Log("TOUR F2 menu "+view.hud.MenuOpen); yield return Tap(Key.Escape);
        yield return Tap(Key.Digit1);
        yield return Fight("3-bow",man,host.wild[0],9);
        typeof(Stock).GetMethod("Take",F).Invoke(host.Store,new object[]{Item.Bow,host.Store[Item.Bow]});
        yield return Fight("4-axe",man,host.wild[1],5);
        yield return Shot("5-kill");
        // An ordinary walk to the forest at normal pace: how long until the wolves appear.
        view.enabled=true; Health(100); Put(new Vector3(-11,0,-15.5f),Vector3.back); float t=Time.time; int harm=host.Harmed;
        for(;Time.time<t+130 && host.Harmed==harm;) yield return null;
        var w=host.wild.Where(p=>p.wolf).OrderBy(p=>(p.transform.position-host.player.transform.position).sqrMagnitude).First();
        Debug.Log($"TOUR wolves after {Time.time-t:0} s howls {w.Howls} mood {w.Mood} harmed {host.Harmed-harm} at {w.transform.position}");
        Set("yaw",Quaternion.LookRotation(w.transform.position-host.player.transform.position).eulerAngles.y); yield return Shot("6-wolf");
        float t0=Time.realtimeSinceStartup; int f0=Time.frameCount; yield return new WaitForSecondsRealtime(3);
        Debug.Log($"TOUR mean ms {(Time.realtimeSinceStartup-t0)*1000/(Time.frameCount-f0):0.00}"); Debug.Log("TOUR done"); Application.Quit();
    }
}
