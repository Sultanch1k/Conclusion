// Temporary views of hunting in a player build. CHECK COPY only: copy to Assets/TourTemp, build, run with -kin.
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Conclusion.World;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public class KinTemp : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod] static void Go() { if(System.Environment.GetCommandLineArgs().Contains("-kin")) new GameObject("kin").AddComponent<KinTemp>(); }
    const string Me=HamletServer.Owner;
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
    HamletServer host; PlayerView view;
    IEnumerator Shot(string n) { yield return null; yield return null; yield return null; yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/k-"+n+".png"); yield return null; yield return null; }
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
        foreach(var x in host.family) Debug.Log($"TOUR {x.id} {string.Join(",",x.Nature.Traits)} mood {x.Nature.Mood:0} goal {host.MoodGoal(x):0}");
        var r=host.family[0];
        var add=typeof(Stock).GetMethod("Add",F);
        add.Invoke(host.Bag,new object[]{Item.Hide,1}); add.Invoke(host.Bag,new object[]{Item.Food,2}); add.Invoke(host.Bag,new object[]{Item.Leather,2});
        Put(r.transform.position+new Vector3(1.4f,0,-1.2f),Flat(r.transform.position-(r.transform.position+new Vector3(1.4f,0,-1.2f)))); yield return new WaitForSeconds(.3f);
        view.hud.OpenMenu(r); yield return new WaitForSeconds(.5f);
        var H=typeof(GameHud); var ring=H.GetMethod("Ring",F); var presents=H.GetMethod("Presents",F);
        ring.Invoke(view.hud,new object[]{"Подарувати",presents.Invoke(view.hud,new object[]{r}),null}); yield return new WaitForSeconds(.6f); yield return Shot("1-gifts");
        view.hud.CloseMenu(false);
        Debug.Log("TOUR gift "+(host.Gift(Me,r,Item.Leather)??"ok")+" "+r.Nature.Opinion); yield return new WaitForSeconds(.3f); yield return Shot("2-given");
        typeof(HamletServer).GetMethod("Feel",F).Invoke(host,new object[]{r,10f,"wolf"});
        view.hud.Toggle(GameHud.Panel.Orders); yield return new WaitForSeconds(.4f); yield return Shot("3-orders");
        var nature=H.GetField("nature",F); var member=H.GetField("member",F);
        nature.SetValue(view.hud,true); yield return new WaitForSeconds(.4f); yield return Shot("4-nature");
        member.SetValue(view.hud,1); yield return new WaitForSeconds(.4f); yield return Shot("5-ostap");
        member.SetValue(view.hud,2); yield return new WaitForSeconds(.4f); yield return Shot("6-you");
        view.hud.Toggle(GameHud.Panel.Orders);
        for(float e=Time.time+45;Time.time<e;) yield return null;
        foreach(var x in host.family) Debug.Log($"TOUR {x.id} mood {x.Nature.Mood:0} collected {x.Collected} mining {host.PracticeOf(x,Skill.Mining):0.0} survival {host.PracticeOf(x,Skill.Survival):0.0} {x.Problem}");
        Debug.Log("TOUR done"); Application.Quit();
    }
}
