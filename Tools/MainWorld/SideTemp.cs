// Temporary views of the town over the river in a player build. CHECK COPY only: copy to Assets/TourTemp, build, run with -side-tour.
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Conclusion.World;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public class SideTemp : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod] static void Begin() { if(System.Environment.GetCommandLineArgs().Contains("-side-tour")) DontDestroyOnLoad(new GameObject("side").AddComponent<SideTemp>().gameObject); }
    const string Me=HamletServer.Owner;
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
    HamletServer host; PlayerView view;
    IEnumerator Shot(string n) { yield return null; yield return null; yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/s-"+n+".png"); yield return null; yield return null; }
    void Put(Vector3 p,float turn) { host.player.enabled=false; host.player.transform.position=host.land.Rest(p)+Vector3.up*.05f; host.player.transform.rotation=Quaternion.Euler(0,turn,0); host.player.enabled=true; Physics.SyncTransforms(); }
    void Set(string f,object v) => typeof(PlayerView).GetField(f,F).SetValue(view,v);
    IEnumerator Eye(float yaw,float pitch,float wait=1) { view.enabled=true; Set("yaw",yaw); Set("pitch",pitch); yield return new WaitForSeconds(wait); }
    IEnumerator Cam(Vector3 from,Vector3 to,float wait=.5f) { view.enabled=false; Hud(false); var c=view.view.transform; from=host.land.Rest(from)+Vector3.up*from.y; to=host.land.Rest(to)+Vector3.up*to.y; c.position=from; c.rotation=Quaternion.LookRotation(to-from); yield return new WaitForSeconds(wait); }
    void Hud(bool on)=>view.hud.Document.rootVisualElement.visible=on;
    void Go(double s)=>typeof(HamletServer).GetMethod("Advance",F).Invoke(host,new object[]{s});
    void Settle() { foreach(var n in host.folk) if(n.isActiveAndEnabled) typeof(Neighbour).GetMethod("Arrive",F).Invoke(n,new object[]{n.Planned(host.Seconds)}); }
    float Clock=>(float)((host.Seconds/3600+8)%24);
    IEnumerator Hour(float h)
    {
        for(int i=0;i<3000 && Mathf.Abs(Mathf.DeltaAngle(Clock*15,h*15))>1.6f;i++) Go(300);
        yield return new WaitForSeconds(1.2f); Settle(); yield return new WaitForSeconds(.8f);
        Debug.Log($"TOUR day {host.Weekday} fair {host.Fair} hour {Clock:0.0} "+string.Join(", ",host.folk.Skip(17).Select(n=>n.called+" "+(!n.isActiveAndEnabled?"away":(n.At?n.At.name:"-")+" "+n.GetComponent<VillagerPose>().Current))));
    }
    IEnumerator Tap(Key k) { InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(k)); yield return null; yield return null; InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState()); yield return null; yield return null; }
    Neighbour Who(string n)=>host.folk.First(x=>x.called==n);
    Regard Regarded(string home)=>(Regard)typeof(HamletServer).GetMethod("RegardOf",F,null,new[]{typeof(Ties),typeof(string)},null).Invoke(host,new object[]{host.Ties,home});
    IEnumerator Down(float far) { var s=UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.ScrollView>(view.hud.Document.rootVisualElement,null,"folk-scroll"); if(s==null) Debug.Log("TOUR ERROR no scroll"); else s.scrollOffset=new Vector2(0,far); yield return new WaitForSeconds(.4f); }
    IEnumerator Open(string who,string shot,float side=90,float down=0)
    {
        var t=Who(who).transform;
        float yaw=0; Hud(true);
        foreach(float turn in new[]{side,0,35,-35,70,-70,110,-110,150,-150})
        {
            var at=t.position+Quaternion.Euler(0,t.eulerAngles.y+turn,0)*Vector3.forward*1.7f;
            if(!UnityEngine.AI.NavMesh.SamplePosition(at,out var foot,.5f,UnityEngine.AI.NavMesh.AllAreas)) continue;
            yaw=Quaternion.LookRotation(t.position-foot.position).eulerAngles.y;
            Put(foot.position,yaw); yield return new WaitForSeconds(.3f);
            if(host.Nearby()==t) break;
        }
        yield return Eye(yaw,20,1.2f);
        Debug.Log("TOUR talk "+who+" "+(host.Nearby()==t));
        yield return Tap(Key.E); yield return new WaitForSeconds(1.3f); if(down>0) yield return Down(down); yield return Shot(shot);
    }
    IEnumerator Shut() { if(view.hud.Busy) yield return Tap(Key.Escape); yield return new WaitForSeconds(.5f); }
    void Find() { host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>(); }
    void Pick(Side side,int lot) { var h=view.hud; h.GetType().GetField("beginSide",F).SetValue(h,side); h.GetType().GetField("beginLot",F).SetValue(h,lot); h.GetType().GetField("drawn",F).SetValue(h,0); }
    IEnumerator Close(string who,float yaw,float far,float high,string shot,float to=1.0f)
    {
        var t=Who(who).transform;
        view.enabled=false; Hud(false); var c=view.view.transform; c.position=t.position+Quaternion.Euler(0,t.eulerAngles.y+yaw,0)*Vector3.forward*far+Vector3.up*high; c.rotation=Quaternion.LookRotation(t.position+Vector3.up*to-c.position); yield return new WaitForSeconds(.5f);
        yield return Shot(shot);
    }
    IEnumerator Start()
    {
        Application.runInBackground=true;
        yield return new WaitForSecondsRealtime(3);
        Find();
        string only=System.Environment.GetCommandLineArgs().SkipWhile(a=>a!="-side-tour").Skip(1).FirstOrDefault();
        Debug.Log("TOUR choosing "+host.Choosing);
        yield return Shot("1-begin"); Pick(Side.Crown,5); yield return new WaitForSecondsRealtime(.6f); yield return Shot("2-crown");
        Debug.Log("TOUR begin "+host.Begin(Me,Side.Crown,5)); yield return new WaitForSecondsRealtime(3);
        Find();
        Debug.Log($"TOUR choosing {host.Choosing} home {host.HomeLot} abode {host.Abode} side {host.MySide} at {host.player.transform.position:F1} store {host.Store[Item.Food]} {host.Store[Item.Wood]}");
        if(only=="speed")
        {
            // How long a frame takes in the town on a market day, and the same elsewhere.
            QualitySettings.vSyncCount=0; Application.targetFrameRate=-1; Put(new Vector3(100,0,11),90); while(!host.Fair) Go(1800); yield return Hour(10.2f);
            foreach(var p in new[]{("yard",new Vector3(0,0,-2),0f),("village",new Vector3(-22,0,66),300f),("camp",new Vector3(4,0,-70),180f),("bridge",new Vector3(110,0,30),60f),("gate",new Vector3(129,0,43),90f),("square",new Vector3(150,0,27),0f),("castle",new Vector3(166,0,54),250f)})
            {
                Put(p.Item2,p.Item3); Hud(true); yield return Eye(p.Item3,14,4);
                var t=new System.Collections.Generic.List<float>(); for(float e=Time.realtimeSinceStartup+4;Time.realtimeSinceStartup<e;) { yield return null; t.Add(Time.unscaledDeltaTime*1000); }
                t.Sort(); Debug.Log($"TOUR speed {p.Item1} mean {t.Average():0.0} ms, slow {t[(int)(t.Count*.99f)]:0.0} ms");
            }
            Debug.Log("TOUR done"); Application.Quit(); yield break;
        }
        yield return Shot("3-home"); yield return Eye(view.yaw,32,1); yield return Shot("4-home-far");
        var l=host.land.lots[5];
        yield return Cam(new Vector3(l.gate.x-4,7,l.gate.y)-new Vector3(l.inward.x,0,l.inward.y)*8,new Vector3(l.at.x,0,l.at.y)); yield return Shot("5-lot");
        yield return Hour(9.8f);
        Put(new Vector3(118,0,40),90); yield return new WaitForSeconds(1.5f);
        yield return Cam(new Vector3(116,9,30),new Vector3(140,2,43),1); yield return Shot("6-from-bridge");
        Put(new Vector3(129,0,43),90); Hud(true); yield return Eye(90,14,1.5f); yield return Shot("7-west-gate");
        Put(new Vector3(135,0,43),90); yield return Eye(90,30,1.2f); yield return Shot("8-in-gate");
        Put(new Vector3(150,0,30),0); yield return Eye(0,18,1.5f); yield return Shot("9-square");
        Put(new Vector3(151,0,42.5f),0); yield return Eye(0,34,1.2f); yield return Shot("10-under-hall");
        yield return Cam(new Vector3(146,16,16),new Vector3(154,1,42),1); yield return Shot("11-above");
        yield return Cam(new Vector3(128,26,70),new Vector3(156,0,42),1); yield return Shot("12-above-nw");
        yield return Cam(new Vector3(156,3.5f,49),new Vector3(173,3,55),1); yield return Shot("13-castle");
        Put(new Vector3(166,0,54),90); Hud(true); yield return Eye(90,20,1.4f); yield return Shot("14-castle-yard");
        yield return Cam(new Vector3(193,12,30),new Vector3(172,2,52),1); yield return Shot("15-castle-east");
        yield return Cam(new Vector3(156,2.6f,36.5f),new Vector3(161,1,28.5f)); yield return Shot("16-smithy");
        yield return Close("Томаш",20,3.2f,1.7f,"17-tomash"); yield return Close("Зося",-20,3.2f,1.7f,"18-zosia"); yield return Close("Стефан",25,3.4f,1.7f,"19-haiduk"); yield return Close("Павло Загорський",25,2.8f,1.6f,"20-pavlo"); yield return Close("Сидір",30,2.6f,1.7f,"21-sydir");
        // Talk with the people of the town.
        yield return Open("Сидір","22-reeve",150); yield return Shut(); yield return Open("Томаш","23-trader",20); yield return Shut(); yield return Open("Мартин","24-gunner",100); yield return Shut();
        yield return Open("Павло Загорський","25-steward",40); yield return Down(300); yield return Shot("26-steward-low"); yield return Shut();
        yield return Tap(Key.M); yield return new WaitForSeconds(1); yield return Shot("27-map"); yield return Shut();
        yield return Tap(Key.J); yield return new WaitForSeconds(1); yield return Shot("28-journal"); yield return Shut();
        // A market day.
        Put(new Vector3(100,0,11),90); while(!host.Fair) Go(1800); yield return Hour(10.2f); yield return new WaitForSeconds(2); Settle();
        Put(new Vector3(150,0,27),0); yield return new WaitForSeconds(1.4f); Debug.Log("TOUR fair "+FindAnyObjectByType<Fairground>().Open);
        yield return Cam(new Vector3(150,3.2f,24.5f),new Vector3(150,1,36),1); yield return Shot("29-fair");
        yield return Cam(new Vector3(141.5f,8,22),new Vector3(151,0,33),1); yield return Shot("30-fair-above");
        yield return Close("Панас",15,3.2f,1.7f,"31-potter"); yield return Close("Гнат",-15,3.2f,1.7f,"32-carter");
        yield return Open("Дорош","33-beekeeper",20); yield return Shut();
        // Evening and night.
        yield return Hour(19.6f); yield return Cam(new Vector3(160,4,49),new Vector3(168,1.5f,57),1); yield return Shot("34-castle-evening");
        yield return Hour(23.2f); yield return Cam(new Vector3(150,4,24),new Vector3(152,2,44),1); yield return Shot("35-night");
        Debug.Log("TOUR done"); Application.Quit();
    }
}
