// Temporary views of the settlement in a player build. CHECK COPY only: copy to Assets/TourTemp, build, run with -folk.
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Conclusion.World;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public class FolkTemp : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod] static void Begin() { if(System.Environment.GetCommandLineArgs().Contains("-folk")) new GameObject("folk").AddComponent<FolkTemp>(); }
    const string Me=HamletServer.Owner;
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
    HamletServer host; PlayerView view;
    string only;
    IEnumerator Shot(string n) { yield return null; yield return null; yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/f-"+n+".png"); yield return null; yield return null; }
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
        var center=new Vector3(-20,0,70);
        Put(new Vector3(-13.5f,0,66),300);
        yield return Hour(10.4f);
        yield return Cam(new Vector3(-4,24,38),new Vector3(-20,0,71),1.2f); yield return Shot("1-overview");
        yield return Cam(new Vector3(-9,2.2f,63),new Vector3(-24,2,73)); yield return Shot("2-square");
        yield return Close("Гордій",25,3.1f,1.7f,"3-forge");
        var beat=Who("Гордій").GetComponent<VillagerPose>().animator;
        float Beat()=>Mathf.Repeat(beat.GetCurrentAnimatorStateInfo(0).normalizedTime,1);
        for(int k=0;k<3;k++)
        {
            float when=new[]{.05f,.34f,.52f}[k]; Time.timeScale=.15f;
            var st=Who("Гордій").transform; yield return Cam(st.position+Quaternion.Euler(0,st.eulerAngles.y-60,0)*Vector3.forward*2.5f+Vector3.up*1.6f,st.position+Vector3.up*1f+st.forward*.3f,.05f);
            for(int j=0;j<2000 && Mathf.Abs(Beat()-when)>.012f;j++) yield return null;
            Time.timeScale=0; yield return Shot("4-forge-side"+k); Time.timeScale=1;
        }
        yield return Cam(new Vector3(-24.5f,2.6f,66),new Vector3(-32,1.6f,69.3f)); yield return Shot("5-smithy");
        yield return Close("Ілько",150,2.6f,1.7f,"6-scrape");
        yield return Close("Лаврін",70,2.4f,1.5f,"7-scrape-side");
        yield return Cam(new Vector3(-24.5f,3f,55.5f),new Vector3(-30,.8f,50)); yield return Shot("8-furrier");
        yield return Cam(new Vector3(-19,2.6f,75),new Vector3(-26,1.4f,82)); yield return Shot("9-inn");
        yield return Cam(new Vector3(-6.4f,3.2f,59.6f),new Vector3(-.4f,.6f,56.4f)); yield return Shot("10-garden");
        yield return Cam(new Vector3(-18.6f,2.6f,61.5f),new Vector3(-14.2f,.7f,58.4f)); yield return Shot("11-miller");
        float t0=Time.realtimeSinceStartup; int f0=Time.frameCount;
        Put(new Vector3(-17,0,74),240); Hud(true); yield return Eye(240,16,1.5f); yield return Shot("12-hero");
        t0=Time.realtimeSinceStartup; f0=Time.frameCount; yield return new WaitForSecondsRealtime(3);
        Debug.Log($"TOUR mean ms {(Time.realtimeSinceStartup-t0)*1000/(Time.frameCount-f0):0.00}");
        Put(new Vector3(-30.7f,0,68.1f),290); yield return Eye(270,14,1.2f); yield return Shot("13-hint");
        Debug.Log("TOUR talk "+host.Interact(Me,Who("Гордій").transform)+" roof aside "+FindObjectsByType<Shelter>(FindObjectsSortMode.None).Count(s=>s.Aside));
        foreach(var (i,n) in new[]{(Item.Coin,40),(Item.Axe,1),(Item.Coal,3)}) typeof(Stock).GetMethod("Add",F).Invoke(host.Bag,new object[]{i,n});
        yield return Tap(Key.E); yield return new WaitForSeconds(1.2f); yield return Shot("14-panel");
        host.Speak(Me,Parley.Talk,Who("Гордій")); yield return new WaitForSeconds(.5f); host.Speak(Me,Parley.Serve,Who("Гордій"),0); yield return new WaitForSeconds(.8f); yield return Shot("14b-served");
        yield return Tap(Key.Escape);
        yield return new WaitForSeconds(.5f);
        yield return Hour(12.6f);
        var h=House.All.First(x=>x.name=="House Smith").transform;
        Put(h.TransformPoint(new Vector3(.4f,0,-1.2f)),270); yield return Eye(270,24,1.5f); yield return Shot("15-lunch");
        yield return Eye(150,24,1.2f); yield return Shot("16-lunch-back");
        yield return Hour(19.4f);
        Put(new Vector3(-22,0,76.5f),330); yield return Eye(315,16,1.5f); yield return Shot("17-evening");
        yield return Cam(new Vector3(-22.4f,2.2f,76.6f),new Vector3(-27.6f,.9f,81.4f)); yield return Shot("18-supper");
        yield return Close("Гордій",20,2.6f,1.5f,"19-dine",.9f);
        yield return Hour(23.2f);
        yield return Cam(new Vector3(-8,6f,58),new Vector3(-22,1,73),4); yield return Shot("20-night");
        h=House.All.First(x=>x.name=="House Healer").transform; Hud(true);
        Put(h.TransformPoint(new Vector3(.4f,0,-1.2f)),90); yield return Eye(90,30,2f); yield return Shot("21-asleep");
        yield return Hour(6.9f);
        yield return Cam(new Vector3(-9.5f,2.4f,72.4f),new Vector3(-4.8f,.8f,76)); yield return Shot("22-well");
        Debug.Log("TOUR done"); Application.Quit();
    }
}
