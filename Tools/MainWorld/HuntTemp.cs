// Temporary views of hunting in a player build. CHECK COPY only: copy to Assets/TourTemp, build, run with -hunt.
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Conclusion.World;
public class HuntTemp : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod] static void Go() { if(System.Environment.GetCommandLineArgs().Contains("-hunt")) new GameObject("hunt").AddComponent<HuntTemp>(); }
    const string Me=HamletServer.Owner;
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
    HamletServer host; PlayerView view;
    IEnumerator Shot(string n) { yield return null; yield return null; yield return null; yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/h-"+n+".png"); yield return null; yield return null; }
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
    IEnumerator Start()
    {
        Application.runInBackground=true;
        yield return new WaitForSecondsRealtime(2);
        host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>();
        host.Equip(Me,Item.Bow); yield return new WaitForSeconds(1); yield return Shot("01-bow");
        var boar=host.wild[0]; var wolf=host.wild[3];
        // The real mouse path: press on open ground, hold, release.
        void Press(bool down) { var st=new UnityEngine.InputSystem.LowLevel.MouseState{position=new Vector2(Screen.width*.5f,Screen.height*.75f)}; if(down) st=st.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left); UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Mouse.current,st); }
        Press(false); yield return null; yield return null;
        Debug.Log("TOUR free "+view.hud.Free);
        for(float e=Time.time+.9f;Time.time<e;) { Press(true); yield return null; }
        Debug.Log($"TOUR mouse drawing {host.Drawing} {host.DrawShare} cursor {Cursor.lockState}"); yield return Shot("04-mouse");
        Press(false); yield return null; yield return null; yield return null;
        Debug.Log($"TOUR mouse shots {host.Shots} arrows {host.Bag[Item.Arrow]} cursor {Cursor.lockState} menu {view.hud.MenuOpen}"); yield return new WaitForSeconds(2);
        foreach(var (p,n) in new[]{(boar,"boar"),(wolf,"wolf")})
        {
            var a=p.transform; yield return Look("02-"+n,p.Heart+a.right*2.6f+a.forward*1.5f+Vector3.up*.5f,p.Heart+a.forward*.1f);
        }
        var from=Spot(boar,9); Put(from,Flat(boar.transform.position-from));
        yield return Aim(boar,.9f);
        var w=Flat(boar.transform.position-from); var r=Vector3.Cross(Vector3.up,w);
        yield return Look("03-archer",from+r*2.3f+w*.9f+Vector3.up*1.6f,from+Vector3.up*1.25f);
        yield return Look("03-archer-front",from-r*1.4f+w*2.4f+Vector3.up*1.7f,from+Vector3.up*1.3f);
        view.enabled=true; Set("yaw",Quaternion.LookRotation(w).eulerAngles.y); Set("pitch",6f);
        yield return Aim(boar,.8f); yield return Shot("04-aim"); host.Aim(Me,boar.Heart-(host.player.transform.position+Vector3.up*1.45f));
        typeof(HamletServer).GetField("luck",F).SetValue(host,(System.Func<double>)(()=>.0)); host.Release(Me);
        yield return new WaitForSeconds(.12f); yield return Shot("05-flight"); yield return new WaitForSeconds(.5f);
        Debug.Log("TOUR boar "+boar.Health+" "+boar.Mood); yield return Shot("06-hit");
        view.enabled=false; for(int i=0;i<3;i++) { yield return Look("07-run"+i,boar.Heart+boar.transform.right*3+boar.transform.forward*1.2f+Vector3.up*.4f,boar.Heart); }
        typeof(Prey).GetMethod("Wound",F).Invoke(boar,new object[]{500f,true,null}); yield return new WaitForSeconds(.7f);
        from=Spot(boar,1.4f); Put(from,Flat(boar.transform.position-from)); view.enabled=true; Set("yaw",Quaternion.LookRotation(boar.transform.position-from).eulerAngles.y+30); Set("pitch",22f);
        yield return new WaitForSeconds(.4f); yield return Shot("08-loot");
        Debug.Log("TOUR loot "+host.Interact(Me,boar.transform)+" food "+host.Bag[Item.Food]);
        host.Equip(Me,Item.Axe); from=Spot(wolf,4.2f); Put(from,Flat(wolf.transform.position-from)); Set("yaw",Quaternion.LookRotation(wolf.transform.position-from).eulerAngles.y+25); Set("pitch",14f);
        for(float e=Time.time+9;Time.time<e && host.Harmed==0;) yield return null;
        yield return Shot("09-bite"); Debug.Log("TOUR wolf "+wolf.Mood+" health "+host.Health);
        Put(host.player.transform.position,Flat(wolf.transform.position-host.player.transform.position)); host.Swing(Me); yield return new WaitForSeconds(.62f);
        yield return Shot("10-swing"); var q=host.player.transform; yield return Look("10-swing-side",q.position+q.right*3+Vector3.up*1.5f,q.position+q.forward*.8f+Vector3.up*.8f);
        yield return new WaitForSeconds(.4f); Debug.Log("TOUR after axe "+wolf.Health);
        view.enabled=true; Health(5); for(float e=Time.time+8;Time.time<e && !host.Downed;) yield return null;
        yield return new WaitForSeconds(1.2f); yield return Shot("11-down"); yield return Look("11-down-side",host.player.transform.position+new Vector3(2.2f,1.8f,2.2f),host.player.transform.position); view.enabled=true;
        for(float e=Time.time+25;Time.time<e && host.Downed;) yield return null;
        Debug.Log("TOUR risen at "+host.player.transform.position+" health "+host.Health);
        var man=host.family.First(x=>x.id=="Остап"); Debug.Log("TOUR order "+host.Command(Me,man,"Hunt"));
        Vector3 last=Vector3.zero; for(float e=Time.time+60;Time.time<e && !man.Aiming;) yield return null;
        Debug.Log("TOUR aiming "+man.Aiming+" "+man.transform.position+" quarry "+man.Quarry); yield return new WaitForSeconds(.6f);
        if(man.Quarry) { var d=Flat(man.Quarry.transform.position-man.transform.position); var s=Vector3.Cross(Vector3.up,d); yield return Look("12-ostap",man.transform.position-d*2.6f+s*1.6f+Vector3.up*2,man.transform.position+d*3+Vector3.up*.9f); }
        int food=host.Store[Item.Food]; for(float e=Time.time+90;Time.time<e && host.Store[Item.Food]<=food+4;) yield return null;
        Debug.Log($"TOUR ostap shots {man.Shots} food {food} -> {host.Store[Item.Food]} arrows {host.Store[Item.Arrow]}");
        float t0=Time.realtimeSinceStartup; int f0=Time.frameCount; yield return new WaitForSecondsRealtime(4);
        Debug.Log($"TOUR mean ms {(Time.realtimeSinceStartup-t0)*1000/(Time.frameCount-f0):0.00}");
        Debug.Log("TOUR done"); Application.Quit();
    }
}
