// Temporary views of the office in a player build. CHECK COPY only: copy to Assets/TourTemp, build, run with -course.
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Conclusion.World;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public class CourseTemp : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod] static void Go() { if(System.Environment.GetCommandLineArgs().Contains("-course")) new GameObject("coursetour").AddComponent<CourseTemp>(); }
    const string Me=HamletServer.Owner;
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
    HamletServer host; PlayerView view;
    IEnumerator Shot(string n) { yield return null; yield return null; yield return null; yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/c-"+n+".png"); yield return null; yield return null; }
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
    void Cam(float yaw,float pitch,float d) { view.yaw=yaw; view.pitch=pitch; view.distance=d; }
    IEnumerator Start()
    {
        Application.runInBackground=true;
        yield return new WaitForSecondsRealtime(2);
        host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>();
        typeof(Stock).GetMethod("Add",F).Invoke(host.Bag,new object[]{Item.Coin,200});
        var c=host.office.access.position; var man=host.office.transform.position;
        yield return Look("1-office",c+new Vector3(4.5f,3,8),man+new Vector3(-1,1.1f,-1),50);
        yield return Look("2-clerk",man+host.office.transform.forward*2.3f+Vector3.up*1.6f,man+Vector3.up*1.3f,40);
        yield return Look("3-from-market",host.trader.access.position+new Vector3(0,2.2f,2),man+Vector3.up,60);
        view.enabled=true; Put(c,Flat(man-c)); Cam(180,10,4.5f); yield return new WaitForSeconds(.8f); yield return Shot("4-prompt");
        Debug.Log("TOUR near "+host.Nearby()+" at "+host.AtOffice);
        Debug.Log("TOUR open "+view.hud.Open(host.office.transform)); yield return new WaitForSeconds(.5f); yield return Shot("5-window");
        Debug.Log("TOUR enrol "+(host.Enrol(Me,Course.Trade)??"ok")+" coins "+host.Bag[Item.Coin]); yield return new WaitForSeconds(3); yield return Shot("6-learning");
        view.hud.Toggle(GameHud.Panel.Study); yield return new WaitForSeconds(.3f); yield return Shot("7-lesson");
        typeof(HamletServer).GetMethod("Advance",F).Invoke(host,new object[]{8.1*3600}); yield return null; view.hud.Open(host.office.transform); yield return new WaitForSeconds(.4f); yield return Shot("8-passed");
        Debug.Log("TOUR passed "+host.Passed(Course.Trade));
        Debug.Log("TOUR done"); Application.Quit();
    }
}
