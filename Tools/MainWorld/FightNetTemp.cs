// Temporary check of a guest who fights in a running game. CHECK COPY only: copy to Assets/TourTemp, build, run with -fnhost and -fnguest.
using System.Collections;
using System.Linq;
using UnityEngine;
using Conclusion.World;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using System.Reflection;
public class FightNetTemp : MonoBehaviour
{
    static bool Has(string k)=>System.Environment.GetCommandLineArgs().Contains(k);
    [RuntimeInitializeOnLoadMethod] static void Go() { if(!Has("-fnhost") && !Has("-fnguest")) return; var g=new GameObject("fightnet"); DontDestroyOnLoad(g); g.AddComponent<FightNetTemp>(); }
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
    HamletServer host; PlayerView view; string me;
    void Find() { host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>(); }
    IEnumerator Shot(string n) { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/fn-"+me+"-"+n+".png"); yield return null; yield return null; }
    IEnumerator Until(string what,System.Func<bool> f,float t) { for(float e=Time.realtimeSinceStartup+t;!f() && Time.realtimeSinceStartup<e;) yield return null; Debug.Log("TOUR "+(f()?"ok ":"TIMEOUT ")+what); }
    void Button(bool on) => InputSystem.QueueStateEvent(Mouse.current,on?new MouseState{position=new Vector2(640,300)}.WithButton(MouseButton.Left):new MouseState{position=new Vector2(640,300)});
    static Vector3 Flat(Vector3 v) { v.y=0; return v; }
    void Look(Vector3 at) { var d=at-host.player.transform.position; view.yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg; view.pitch=12; }
    IEnumerator Start()
    {
        Application.runInBackground=true; InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        if(Keyboard.current==null) InputSystem.AddDevice<Keyboard>();
        if(Mouse.current==null) InputSystem.AddDevice<Mouse>();
        yield return new WaitForSecondsRealtime(2); Find();
        if(Has("-fnhost")) { me="host"; yield return Host(); } else { me="guest"; yield return Guest(); }
        Debug.Log("TOUR done"); Application.Quit();
    }
    T Get<T>(object o,string n)=>(T)(o.GetType().GetProperty(n,F)?.GetValue(o) ?? o.GetType().GetField(n,F).GetValue(o));
    IEnumerator Host()
    {
        Link.Open(host,"127.0.0.1");
        yield return Until("guest",()=>host.Company.Count==1,60); yield return new WaitForSeconds(1);
        var v=host.Company[0].who.GetComponent<Visitor>(); var bag=Get<Stock>(v,"Bag"); var f=v.Fighter;
        void Put(Vector3 p) { var b=v.GetComponent<CharacterController>(); b.enabled=false; v.transform.position=p+Vector3.up*.05f; b.enabled=true; Physics.SyncTransforms(); }
        foreach(var (i,n) in new[]{(Item.Bow,1),(Item.Arrow,12),(Item.Armour,1),(Item.Musket,1),(Item.Bullet,3),(Item.Powder,3)}) typeof(Stock).GetMethod("Add",F).Invoke(bag,new object[]{i,n});
        var boar=host.wild.First(p=>!p.wolf && !p.bear && p is not Bandit);
        Vector3 Spot(float far) { for(int i=0;i<24;i++) { var at=boar.transform.position+Quaternion.Euler(0,i*15,0)*Vector3.forward*far; if(!Physics.CheckSphere(at+Vector3.up,.6f) && !Physics.Linecast(at+Vector3.up*1.45f,boar.Heart,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) return at; } return boar.transform.position+Vector3.forward*far; }
        var place=Spot(9); Put(place);
        var side=place+Quaternion.Euler(0,60,0)*(boar.transform.position-place).normalized*4.5f;
        typeof(HamletServer).GetMethods(F).First(m=>m.Name=="Place" && m.GetParameters().Length==1).Invoke(host,new object[]{side});
        view.enabled=false; view.view.transform.position=place+(place-boar.transform.position).normalized*-3.2f+Vector3.up*1.7f+Vector3.Cross(Vector3.up,place-boar.transform.position).normalized*1.6f; view.view.transform.LookAt(place+Vector3.up*1.2f);
        yield return Until("guest draws",()=>f.Drawing && f.DrawShare>=1,30); yield return Shot("1-guest-draws");
        yield return Until("guest hits",()=>host.wild.Any(p=>p.Hits>0),40);
        yield return Until("guest fires the musket",()=>f.Blasts>0,40); yield return Shot("2-musket"); view.enabled=true;
        foreach(var p in host.wild) if(p.Alive && p is not Bandit) typeof(Prey).GetMethods(F).First(m=>m.Name=="Wound" && m.GetParameters()[1].ParameterType==typeof(bool)).Invoke(p,new object[]{1000f,false,null});
        yield return new WaitForSeconds(2); Put(boar.transform.position+Vector3.right); Debug.Log("TOUR carcass loot "+boar.Loot+" arrows");
        yield return Until("guest takes the loot",()=>v.Has(Item.Food)>0,20);
        yield return new WaitForSeconds(1);
        foreach(var r in host.family) r.Agent.enabled=false;
        typeof(HamletServer).GetMethods(F).First(m=>m.Name=="Place" && m.GetParameters().Length==1).Invoke(host,new object[]{new Vector3(15,0,8)});
        Put(host.Pantry.access.position); typeof(HamletServer).GetMethod("StartRaid",F).Invoke(host,new object[]{1,0});
        int was=f.Harmed; yield return Until("robber fights the guest",()=>f.Harmed>was,60);
        view.enabled=false; view.view.transform.position=v.transform.position+new Vector3(3.5f,2.2f,-3.5f); view.view.transform.LookAt(v.transform.position+Vector3.up); yield return Shot("3-robber"); view.enabled=true;
        yield return Until("guest is down or robber is",()=>v.Plight.Down || !host.Raiding || f.Harmed>was+6,60); Debug.Log("TOUR guest health "+f.Health+" armour "+f.ArmourLeft+" raid "+host.Raiding);
        host.hunt.aloneSeconds=2; if(!v.Plight.Down) typeof(HamletServer).GetMethods(F).First(m=>m.Name=="Harm" && m.GetParameters()[0].ParameterType==typeof(Visitor)).Invoke(host,new object[]{v,5000f});
        yield return Until("guest is carried home",()=>f.SickBed,15); yield return new WaitForSeconds(2.2f);
        view.enabled=false; var bed=f.SickBed?f.SickBed.position:v.transform.position; view.view.transform.position=v.transform.position+(v.transform.position-bed).normalized*2.5f+Vector3.up*2.2f; view.view.transform.LookAt(bed+Vector3.up*.6f); yield return Shot("4-guest-in-bed"); view.enabled=true;
        yield return new WaitForSeconds(8);
    }
    IEnumerator Guest()
    {
        yield return new WaitForSecondsRealtime(3); Link.Join(host,"127.0.0.1");
        yield return Until("visiting",()=>{ var h=FindAnyObjectByType<HamletServer>(); return h && h.Visiting && h.Company.Count>0; },30); Find();
        yield return Until("things",()=>host.Bag[Item.Musket]>0,10); yield return new WaitForSeconds(1);
        Debug.Log("TOUR wear "+host.Wear("household-1",true)); yield return Until("armoured",()=>host.Armoured,5);
        var boar=host.wild.First(p=>!p.wolf && !p.bear && p is not Bandit);
        host.Equip("household-1",Item.Bow); yield return new WaitForSeconds(.4f);
        for(int i=0;i<6 && boar.Hits==0;i++)
        {
            Look(boar.Heart); Button(true); yield return new WaitForSeconds(.2f);
            for(float e=Time.time+1.2f;Time.time<e;) { Look(boar.Heart); view.pitch=Mathf.Clamp(-Mathf.Asin((boar.Heart.y-1.9f)/Vector3.Distance(boar.Heart,view.view.transform.position))*Mathf.Rad2Deg,4,60); var d=boar.Heart-view.view.transform.position; view.yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg; view.pitch=Mathf.Clamp(-Mathf.Asin(d.normalized.y)*Mathf.Rad2Deg,4,60); yield return null; }
            if(i==0) { Debug.Log("TOUR sight "+host.Sight(out float c,out _)+" "+c+" share "+host.DrawShare); yield return Shot("1-aim"); }
            Button(false); yield return new WaitForSeconds(1.6f);
        }
        Debug.Log("TOUR shots "+host.Shots+" hits "+boar.Hits+" health "+boar.Health+" arrows "+host.Bag[Item.Arrow]+" notice "+host.Notice);
        yield return Shot("2-after-shot");
        host.Equip("household-1",Item.Musket); yield return new WaitForSeconds(.5f); Look(boar.Heart); Button(true); yield return new WaitForSeconds(1.4f); Button(false); yield return new WaitForSeconds(.3f);
        Debug.Log("TOUR load after the shot "+host.Load); yield return Shot("3-musket");
        yield return Until("near the carcass",()=>host.Nearby() && host.Nearby().GetComponent<Prey>(),30); yield return Shot("4-carcass");
        InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(Key.E)); yield return null; yield return null; InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());
        yield return Until("food",()=>host.Bag[Item.Food]>0,5); Debug.Log("TOUR food "+host.Bag[Item.Food]+" "+host.Notice);
        host.Equip("household-1",Item.Axe);
        yield return Until("robber near",()=>host.wild.Any(p=>p is Bandit && p.gameObject.activeSelf && p.Alive && Vector3.Distance(p.transform.position,host.player.transform.position)<2.2f),60);
        int harmed=host.Harmed; bool shown=false;
        for(float e=Time.time+25;Time.time<e && !host.Downed;)
        {
            var b=host.wild.FirstOrDefault(p=>p is Bandit && p.gameObject.activeSelf && p.Alive); if(!b) break;
            var to=Flat(b.transform.position-host.player.transform.position); Look(b.transform.position); if(host.Health<45 && host.Bag[Item.Food]>0) { host.Equip("household-1",Item.Food); yield return new WaitForSeconds(.2f); host.Eat("household-1"); yield return new WaitForSeconds(.3f); host.Equip("household-1",Item.Axe); yield return new WaitForSeconds(.1f); }
            if(to.magnitude>1.6f) host.MoveIntent("household-1",to.normalized,false); else { host.MoveIntent("household-1",to.normalized*.02f,false); Button(true); yield return null; yield return null; Button(false); }
            if(host.Striking && !shown) { shown=true; yield return new WaitForSeconds(.35f); yield return Shot("5-fight"); }
            yield return null;
        }
        Debug.Log("TOUR fight: harmed "+(host.Harmed-harmed)+" health "+host.Health+" armour "+host.Hero.ArmourLeft+" robber "+string.Join(",",host.wild.Where(p=>p is Bandit && p.Hits>0).Select(p=>p.Hits+"/"+p.Health)));
        yield return Until("down",()=>host.Downed,60); yield return new WaitForSeconds(.8f); yield return Shot("6-down");
        yield return Until("dark",()=>host.Veil>=1,20); float dark=Time.time; yield return Shot("7-dark");
        yield return Until("bed",()=>host.SickBed && host.Veil<.6f,10); yield return Shot("8-bed");
        yield return Until("up",()=>!host.Helpless,10); Debug.Log("TOUR dark to up "+(Time.time-dark)+" axe "+host.Bag[Item.Axe]+" armour "+host.Bag[Item.Armour]+" bundles "+host.Packs.Count(host.Mine)+" "+host.Notice); yield return new WaitForSeconds(1); yield return Shot("9-up");
    }
}
