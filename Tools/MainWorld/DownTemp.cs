// Temporary views of wounds, help and defeat in a player build. CHECK COPY only: copy to Assets/TourTemp, build, run with -down.
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Conclusion.World;
public class DownTemp : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod] static void Go() { if(System.Environment.GetCommandLineArgs().Contains("-down")) new GameObject("downtour").AddComponent<DownTemp>(); }
    const string Me=HamletServer.Owner;
    HamletServer host; PlayerView view;
    IEnumerator Shot(string n) { yield return null; yield return null; yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/d-"+n+".png"); yield return null; yield return null; }
    IEnumerator Look(string n,Vector3 eye,Vector3 at,float fov=45) { view.enabled=false; var c=Camera.main; c.transform.position=eye; c.transform.LookAt(at); c.fieldOfView=fov; yield return Shot(n); }
    void Put(Vector3 p,Vector3 face) { host.player.enabled=false; host.player.transform.position=p+Vector3.up*.05f; host.player.transform.forward=face; host.player.enabled=true; Physics.SyncTransforms(); }
    void Cam(float yaw,float pitch,float d) { view.enabled=true; view.yaw=yaw; view.pitch=pitch; view.distance=d; }
    void Strike(Relative r) => typeof(NPCNeedsService).GetMethod("ApplyDamage").Invoke(host.Needs,new object[]{r.State,1000f});
    IEnumerator Start()
    {
        Application.runInBackground=true;
        yield return new WaitForSecondsRealtime(2);
        host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>();
        Relative man=host.family.First(r=>r.id=="Остап"), woman=host.family.First(r=>r.id=="Оксана");
        var place=new Vector3(3,0,-5);
        // the hero lifts a relative
        man.Agent.Warp(place); Put(place+Vector3.right*1.3f,Vector3.left); woman.Agent.Warp(new Vector3(-12,0,6));
        yield return new WaitForSeconds(.4f);
        Strike(man);
        yield return new WaitForSeconds(.3f); yield return Look("1-falling",place+new Vector3(.6f,1.7f,-4),place+Vector3.up*.7f);
        yield return new WaitForSeconds(.5f); Cam(-60,20,4.5f); yield return new WaitForSeconds(.3f); yield return Shot("2-wounded-hud");
        Debug.Log("TOUR near "+host.Nearby()+" says "+host.Interact(Me,man.transform)); yield return new WaitForSeconds(1.5f);
        yield return Look("3-helping",place+new Vector3(.8f,1.9f,-3.6f),place+new Vector3(.6f,.6f,0)); Cam(-60,20,4.5f); yield return Shot("4-helping-hud");
        for(float e=Time.time+9;Time.time<e && man.Plight.Down;) yield return null;
        yield return new WaitForSeconds(.35f); yield return Look("5-rising",place+new Vector3(.8f,1.9f,-3.6f),place+new Vector3(.4f,.7f,0));
        Debug.Log($"TOUR lifted {!man.Plight.Down} hp {man.State.Health} {host.Notice}");
        // a relative runs to the hero
        host.Harm(1000,null); float t=Time.time;
        yield return new WaitForSeconds(.9f); Cam(-60,24,4.5f); yield return Shot("6-hero-down");
        for(float e=Time.time+30;Time.time<e && host.Rescue<=1.2f;) yield return null;
        var helper=host.family.FirstOrDefault(r=>r.Tending);
        Debug.Log($"TOUR helper {helper} after {Time.time-t:0.0}s state {view.hud.GetType().GetMethod("StateOf",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(view.hud,new object[]{helper?helper:man})}");
        var h=host.player.transform.position; yield return Look("7-relative-helps",h+new Vector3(-.6f,2,-3.8f),h+Vector3.up*.5f);
        for(float e=Time.time+12;Time.time<e && host.Downed;) yield return null;
        Debug.Log("TOUR hero up "+!host.Downed+" hp "+host.Health);
        // everybody falls
        yield return new WaitForSeconds(2);
        Put(place,Vector3.back); man.Agent.Warp(place+Vector3.right*1.8f); woman.Agent.Warp(place+Vector3.left*1.8f); host.Equip(Me,Item.Axe); double s=host.Seconds;
        Cam(-30,28,5.5f); Strike(man); Strike(woman); host.Harm(1000,null);
        yield return new WaitForSeconds(1.6f); yield return Shot("8-all-down");
        while(host.Veil<1) yield return null;
        yield return new WaitForSeconds(1.2f); yield return Shot("9-dark");
        float w=0; int f=0; while(host.Veil>=1) { w=Mathf.Max(w,Time.unscaledDeltaTime); f++; yield return null; }
        Debug.Log($"TOUR dark frames {f} worst {w*1000:0} ms");
        while(host.Veil>.25f) yield return null;
        yield return Shot("a-wake-hud");
        if(host.SickBed) { var b=host.SickBed; yield return Look("b-bed",b.position+new Vector3(b.position.x>0?-1.6f:1.6f,2.1f,-2.2f),b.position+Vector3.up*.6f,55); }
        view.enabled=true;
        while(host.Helpless) yield return null;
        yield return new WaitForSeconds(.3f); yield return Shot("c-up");
        Debug.Log($"TOUR defeats {host.Defeats} hours {(host.Seconds-s)/3600:0.0} hero {host.Health:0} family {string.Join(" ",host.family.Select(r=>r.id+" "+(int)r.State.Health+" "+r.Plight.State+" "+r.transform.position))} coins {host.Bag[Item.Coin]} packs {host.Packs.Count}");
        var p=host.Packs[0].transform.position; Put(p+new Vector3(.9f,0,.9f),new Vector3(-1,0,-1).normalized); Cam(215,18,3.6f); yield return new WaitForSeconds(.6f); yield return Shot("d-belongings");
        yield return Look("e-bundle",p+new Vector3(-1.1f,.9f,-1.5f),p+Vector3.up*.25f,40);
        Debug.Log("TOUR take "+host.Interact(Me,host.Nearby())+" coins "+host.Bag[Item.Coin]);
        Debug.Log("TOUR done"); Application.Quit();
    }
}
