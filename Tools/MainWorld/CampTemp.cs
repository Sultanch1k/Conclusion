// Temporary views of the camp in a player build. CHECK COPY only: copy to Assets/TourTemp, build, run with -camp.
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Conclusion.World;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public class CampTemp : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod] static void Begin() { if(System.Environment.GetCommandLineArgs().Contains("-camp")) new GameObject("camp").AddComponent<CampTemp>(); }
    const string Me=HamletServer.Owner;
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
    HamletServer host; PlayerView view;
    string only;
    IEnumerator Shot(string n) { yield return null; yield return null; yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/k-"+n+".png"); yield return null; yield return null; }
    void Put(Vector3 p,float turn) { host.player.enabled=false; host.player.transform.position=host.land.Rest(p)+Vector3.up*.05f; host.player.transform.rotation=Quaternion.Euler(0,turn,0); host.player.enabled=true; Physics.SyncTransforms(); }
    void Set(string f,object v) => typeof(PlayerView).GetField(f,F).SetValue(view,v);
    IEnumerator Eye(float yaw,float pitch,float wait=1) { view.enabled=true; Set("yaw",yaw); Set("pitch",pitch); yield return new WaitForSeconds(wait); }
    IEnumerator Cam(Vector3 from,Vector3 to,float wait=.4f) { view.enabled=false; view.hud.Document.rootVisualElement.visible=false; var c=view.view.transform; c.position=from; c.rotation=Quaternion.LookRotation(to-from); yield return new WaitForSeconds(wait); }
    void Hud(bool on)=>view.hud.Document.rootVisualElement.visible=on;
    void Go(double s)=>typeof(HamletServer).GetMethod("Advance",F).Invoke(host,new object[]{s});
    IEnumerator Hour(float h)
    {
        for(int i=0;i<3000 && Mathf.Abs(Mathf.DeltaAngle((float)((host.Seconds/3600+8)%24)*15,h*15))>1.6f;i++) Go(300);
        foreach(var n in host.folk) typeof(Neighbour).GetMethod("Arrive",F).Invoke(n,new object[]{n.Planned(host.Seconds)});
        yield return new WaitForSeconds(.8f);
        Debug.Log("TOUR hour "+((host.Seconds/3600+8)%24).ToString("0.0")+" "+string.Join(", ",host.folk.Select(n=>n.called+" "+(n.At?n.At.name:"-")+" "+n.GetComponent<VillagerPose>().Current)));
    }
    IEnumerator Tap(Key k) { InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(k)); yield return null; yield return null; InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState()); yield return null; yield return null; }
    Regard Regarded(string home)=>(Regard)typeof(HamletServer).GetMethod("RegardOf",F,null,new[]{typeof(Ties),typeof(string)},null).Invoke(host,new object[]{host.Ties,home});
    Neighbour Who(string n)=>host.folk.First(x=>x.called==n);
    IEnumerator Close(string who,float yaw,float far,float high,string shot,float to=1.0f)
    {
        var t=Who(who).transform;
        yield return Cam(t.position+Quaternion.Euler(0,t.eulerAngles.y+yaw,0)*Vector3.forward*far+Vector3.up*high,t.position+Vector3.up*to,.5f);
        yield return Shot(shot);
    }
    IEnumerator Start()
    {
        Application.runInBackground=true;
        yield return new WaitForSecondsRealtime(2);
        host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>();
        // How the camp looks to somebody who comes by the road, and what its people do all day.
        Put(new Vector3(-13.5f,0,66),300);
        yield return Hour(9.6f);
        Put(new Vector3(3,0,-73),270);
        yield return new WaitForSeconds(1);
        yield return Cam(new Vector3(20,17,-94),new Vector3(-5,0,-72),1.2f); yield return Shot("1-overview");
        yield return Cam(new Vector3(17.5f,2.1f,-72.6f),new Vector3(-4,1.8f,-73)); yield return Shot("2-gate");
        yield return Close("Данило",35,2.9f,1.7f,"3-guard");
        yield return Close("Данило",120,2.9f,1.7f,"4-guard-side");
        yield return Cam(new Vector3(-6.4f,2.3f,-71.6f),new Vector3(-12.4f,1.1f,-72.3f)); yield return Shot("5-hall");
        yield return Close("Богдан Хмельницький",15,1.9f,1.55f,"6-hetman-table",1.05f);
        yield return Close("Іван Виговський",20,2.3f,1.6f,"7-scribe",1.0f);
        yield return Cam(new Vector3(2.2f,2.4f,-67.8f),new Vector3(-3.4f,1.1f,-62.2f)); yield return Shot("8-scribe-yard");
        yield return Close("Іван Чорнота",140,2.8f,1.7f,"9-stores");
        yield return Hour(6.9f);
        yield return Close("Богдан Хмельницький",20,2.7f,1.6f,"10-hetman",1.15f);
        yield return Close("Богдан Хмельницький",-50,1.3f,1.75f,"11-hetman-face",1.6f);
        yield return Cam(new Vector3(-2.6f,2f,-71.8f),new Vector3(-7.4f,1.7f,-69.6f)); yield return Shot("12-banner");
        yield return Hour(13.0f);
        yield return Cam(new Vector3(.8f,2.6f,-70.2f),new Vector3(-4.2f,.6f,-73.2f)); yield return Shot("13-dinner");
        yield return Hour(14.4f);
        yield return Close("Іван Виговський",25,2.0f,1.55f,"14-reads",1.0f);
        yield return Hour(10.8f);
        Put(new Vector3(-6.2f,0,-73.2f),270); Hud(true); yield return Eye(270,14,1.5f); yield return Shot("15-hero");
        float t0=Time.realtimeSinceStartup; int f0=Time.frameCount; yield return new WaitForSecondsRealtime(3);
        Debug.Log($"TOUR mean ms {(Time.realtimeSinceStartup-t0)*1000/(Time.frameCount-f0):0.00}");
        yield return Shot("16-hint");
        var chief=Who("Богдан Хмельницький");
        Put(chief.transform.position+Quaternion.Euler(0,90,0)*Vector3.forward*2.0f,270); yield return Eye(270,20,1.5f);
        Debug.Log("TOUR talk "+host.Interact(Me,chief.transform)+" cover aside "+FindObjectsByType<Shelter>(FindObjectsSortMode.None).Count(s=>s.Aside));
        yield return Shot("17-in-the-tent");
        yield return Tap(Key.E); yield return new WaitForSeconds(1.2f); yield return Shot("18-hetman-panel"); yield return Tap(Key.Escape); yield return new WaitForSeconds(.5f);
        var clerk=Who("Іван Виговський");
        Put(clerk.transform.position+clerk.transform.forward*2.2f,0); yield return Eye(0,20,1.5f);
        Debug.Log("TOUR talk "+host.Interact(Me,clerk.transform));
        yield return Tap(Key.E); yield return new WaitForSeconds(1.2f); yield return Shot("19-scribe-panel");
        host.Speak(Me,Parley.Accept,clerk,0); yield return new WaitForSeconds(.8f); yield return Shot("20-scribe-taken"); yield return Tap(Key.Escape); yield return new WaitForSeconds(.5f);
        var store=Who("Іван Чорнота");
        Put(store.transform.position-store.transform.forward*1.7f,store.transform.eulerAngles.y); yield return Eye(store.transform.eulerAngles.y,20,1.5f);
        Debug.Log("TOUR talk "+host.Interact(Me,store.transform));
        yield return Tap(Key.E); yield return new WaitForSeconds(1.2f); yield return Shot("21-quarter-panel"); yield return Tap(Key.Escape); yield return new WaitForSeconds(.5f);
        // The hetman trusts him now: a band by the road and the writ.
        foreach(var id in new[]{"Hetman","Scribe","Quarter"}) Regarded(id).opinion=72;
        Quest band=null; var tent=host.HomeOf(chief);
        Put(chief.transform.position+Quaternion.Euler(0,90,0)*Vector3.forward*2.0f,270); yield return Eye(270,20,1f);
        for(int i=0;i<60 && band==null;i++)
        {
            host.Speak(Me,Parley.Talk,chief); var q=host.OfferOf(tent);
            if(q!=null && q.Band && q.need>1) { band=q; break; }
            host.Speak(Me,Parley.Decline,chief); Regarded("Hetman").served=0; Regarded("Hetman").done++;
        }
        Debug.Log("TOUR band "+(band==null?"none":band.need+" at "+band.at));
        yield return Tap(Key.E); yield return new WaitForSeconds(1.2f); yield return Shot("29-hetman-band"); yield return Tap(Key.Escape); yield return new WaitForSeconds(.5f);
        if(band!=null)
        {
            host.Speak(Me,Parley.Accept,chief);
            var to=(host.land.Rest(Vector3.zero)-band.at).normalized;
            Put(band.at+to*34,0); yield return new WaitForSeconds(2.5f);
            Debug.Log("TOUR lurking "+host.Lurking);
            yield return Cam(band.at+to*6.5f+Vector3.up*2.4f,band.at+Vector3.up*.7f); yield return Shot("30-band");
            Put(band.at+to*17,Quaternion.LookRotation(-to).eulerAngles.y); Hud(true); yield return Eye(Quaternion.LookRotation(-to).eulerAngles.y,14,1.2f); yield return Shot("31-band-hero");
            Put(chief.transform.position+Quaternion.Euler(0,90,0)*Vector3.forward*2.0f,270); yield return Eye(270,20,1f);
        }
        yield return Tap(Key.J); yield return new WaitForSeconds(1); yield return Shot("22-journal"); yield return Tap(Key.Escape); yield return new WaitForSeconds(.4f);
        yield return Tap(Key.N); yield return new WaitForSeconds(1); yield return Shot("23-map"); yield return Tap(Key.Escape); yield return new WaitForSeconds(.4f);
        yield return Tap(Key.Escape); yield return new WaitForSeconds(1); yield return Shot("32-menu"); yield return Tap(Key.Escape); yield return new WaitForSeconds(.4f);
        yield return Hour(20.6f);
        yield return Cam(new Vector3(1.6f,2.4f,-69.2f),new Vector3(-4.6f,.8f,-73.4f)); yield return Shot("24-evening");
        yield return Hour(23.4f);
        yield return Cam(new Vector3(19,7,-84),new Vector3(-4,1,-72),2); yield return Shot("25-night");
        yield return Close("Яків",30,2.8f,1.7f,"26-night-guard");
        foreach(var t in new[]{"Данило","Іван Виговський"}) { var r=Who(t).At.rest; yield return Cam(Who(t).transform.position+Vector3.up*1.5f-Who(t).transform.forward*.5f,r.position+Vector3.up*(r.position.y<0?1:.6f)); yield return Shot("27-asleep-"+(t=="Данило"?1:2)); }
        yield return Cam(new Vector3(-8.8f,2.4f,-73.3f),new Vector3(-13.6f,.5f,-73)); yield return Shot("28-hetman-asleep");
        Debug.Log("TOUR done"); Application.Quit();
    }
}
