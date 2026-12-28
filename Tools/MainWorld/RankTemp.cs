// Temporary views of service in the army in a player build. CHECK COPY only: copy to Assets/TourTemp, build, run with -rank.
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Conclusion.World;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public class RankTemp : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod] static void Begin() { if(System.Environment.GetCommandLineArgs().Contains("-rank")) new GameObject("rank").AddComponent<RankTemp>(); }
    const string Me=HamletServer.Owner;
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
    HamletServer host; PlayerView view;
    string only;
    IEnumerator Shot(string n) { yield return null; yield return null; yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/r-"+n+".png"); yield return null; yield return null; }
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
    void Order(string id,string pick)=>typeof(HamletServer).GetMethod("Order",F,null,new[]{typeof(string),typeof(string),typeof(bool)},null).Invoke(host,new object[]{id,pick,false});
    StudyData Study=>(StudyData)typeof(HamletServer).GetMethods(F).First(m=>m.Name=="StudyOf" && m.GetParameters()[0].ParameterType==typeof(string)).Invoke(host,new object[]{Me});
    IEnumerator Down(float far) { var s=UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.ScrollView>(view.hud.Document.rootVisualElement,null,"folk-scroll"); if(s==null) Debug.Log("TOUR ERROR no scroll"); else s.scrollOffset=new Vector2(0,far); yield return new WaitForSeconds(.4f); }
    IEnumerator By(string who,float side=90)
    {
        var t=Who(who).transform;
        var at=t.position+Quaternion.Euler(0,t.eulerAngles.y+side,0)*Vector3.forward*1.8f;
        float yaw=Quaternion.LookRotation(t.position-at).eulerAngles.y;
        Put(at,yaw); Hud(true); yield return Eye(yaw,20,1.4f);
        Debug.Log("TOUR talk "+host.Interact(Me,t));
    }
    IEnumerator Open(string who,string shot,float down=0,float side=90) { yield return By(who,side); yield return Tap(Key.E); yield return new WaitForSeconds(1.3f); if(down>0) yield return Down(down); yield return Shot(shot); }
    IEnumerator Shut() { yield return Tap(Key.Escape); yield return new WaitForSeconds(.5f); }
    // Everybody is where he should be at this hour, so that nobody walks away from the camera.
    void Settle() { foreach(var n in host.folk) typeof(Neighbour).GetMethod("Arrive",F).Invoke(n,new object[]{n.Planned(host.Seconds)}); }
    void Say(string s) { foreach(var n in host.Ranks) s+=$"  {n.id}={n.name}/{n.pick}/{(n.mine?"mine":n.player?"player":"camp")}"; Debug.Log("TOUR "+s); }
    IEnumerator Start()
    {
        Application.runInBackground=true;
        yield return new WaitForSecondsRealtime(2);
        host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>();
        const string Scribe="Іван Виговський", Store="Іван Чорнота", Chief="Богдан Хмельницький";
        Order("Otaman","road"); Say("start");
        yield return Hour(10.2f);
        // The patrol at the bridge, at the yard and at a lot, and the signs at the belts of the men who serve.
        Put(new Vector3(70,0,12),90); yield return new WaitForSeconds(1);
        yield return Cam(new Vector3(77,3.4f,9.5f),new Vector3(88,1,12.5f)); yield return Shot("1-bridge");
        yield return Close("Данило",-40,2.5f,1.5f,"2-otaman",.95f); yield return Close("Данило",-75,1.4f,1.2f,"3-pirnach",.95f);
        Order("Otaman","yard"); yield return Hour(10.4f); Put(new Vector3(10,0,-8),160); yield return new WaitForSeconds(1);
        yield return Cam(new Vector3(17,3.4f,-25),new Vector3(17,1,-14)); yield return Shot("4-yard");
        Order("Otaman","lot3"); yield return Hour(10.6f); Put(new Vector3(58,0,-66),0); yield return new WaitForSeconds(1);
        yield return Cam(new Vector3(58,3f,-67),new Vector3(58,1,-57)); yield return Shot("5-lot");
        Put(new Vector3(3,0,-73),270); yield return new WaitForSeconds(1);
        yield return Close("Семен",45,2.4f,1.5f,"6-penman",.95f); yield return Close("Семен",48,1.2f,1.15f,"7-case",.95f);
        yield return Hour(15f); Put(new Vector3(3,0,-73),270); yield return new WaitForSeconds(1);
        yield return Close("Яків",45,2.4f,1.5f,"8-steward",.95f); yield return Close("Яків",48,1.2f,1.15f,"9-keys",.95f);
        yield return Hour(10.8f);
        // How a player comes into service.
        yield return Open(Scribe,"10-stranger",0,180); yield return Down(230); yield return Shot("11-score"); yield return Shut();
        Study.passed=new[]{"Diplomacy","Supply","Tactics"}; Study.days=new int[3];
        Regarded("Scribe").opinion=46; Regarded("Scribe").done=3;
        yield return Open(Scribe,"12-may-ask",230,180);
        Debug.Log("TOUR plead "+host.Speak(Me,Parley.Plead,Who(Scribe))); yield return new WaitForSeconds(.8f); yield return Down(230); yield return Shot("13-waits");
        Go(3700); yield return new WaitForSeconds(.8f); yield return Down(230); yield return Shot("14-refused"); Say("refused"); yield return Shut();
        Regarded("Scribe").opinion=74; Regarded("Scribe").done=9; Regarded("Hetman").opinion=66; Regarded("Quarter").opinion=60;
        yield return Hour(9.5f);
        yield return By(Scribe,180); Debug.Log("TOUR plead "+host.Speak(Me,Parley.Plead,Who(Scribe))); Go(3700); yield return new WaitForSeconds(1); Say("appointed");
        yield return Shot("15-news"); Settle(); yield return new WaitForSeconds(.5f);
        yield return Open(Scribe,"16-service",0,180); yield return Down(260); yield return Shot("17-service-low");
        Debug.Log("TOUR decree "+host.Speak(Me,Parley.Decree,Who(Scribe),3)); Regarded("Scribe").owed=135; yield return new WaitForSeconds(.8f); yield return Down(260); yield return Shot("18-decreed"); yield return Shut();
        yield return Tap(Key.J); yield return new WaitForSeconds(1); yield return Shot("19-journal"); yield return Shut();
        var me=host.player.transform; Put(new Vector3(2,0,-72),250); yield return new WaitForSeconds(1.2f);
        yield return Cam(me.position+Quaternion.Euler(0,250+45,0)*Vector3.forward*2.3f+Vector3.up*1.4f,me.position+Vector3.up*.95f,.6f); yield return Shot("20-me");
        Debug.Log("TOUR resign "+host.Speak(Me,Parley.Resign,Who(Scribe)));
        yield return Hour(10.8f); yield return By(Scribe,180); Debug.Log("TOUR resign "+host.Speak(Me,Parley.Resign,Who(Scribe)));
        // The highest one.
        Regarded("Hetman").opinion=88; Regarded("Hetman").done=10;
        yield return By(Chief); Debug.Log("TOUR plead "+host.Speak(Me,Parley.Plead,Who(Chief))); Go(3700); yield return new WaitForSeconds(1); Say("otaman");
        yield return Hour(10.8f);
        yield return Open(Chief,"21-otaman",250); yield return Shut();
        Put(new Vector3(2,0,-72),250); yield return new WaitForSeconds(1.2f);
        yield return Cam(me.position+Quaternion.Euler(0,250-45,0)*Vector3.forward*2.3f+Vector3.up*1.4f,me.position+Vector3.up*.95f,.6f); yield return Shot("22-me-otaman");
        yield return Cam(me.position+Quaternion.Euler(0,250-60,0)*Vector3.forward*1.3f+Vector3.up*1.2f,me.position+Vector3.up*.95f,.3f); yield return Shot("23-me-close");
        // The army buys dearer.
        Order("Steward","Food"); yield return Open(Store,"24-dearer",620,180); yield return Shut();
        Debug.Log("TOUR done"); Application.Quit();
    }
}
