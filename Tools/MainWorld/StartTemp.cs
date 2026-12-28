// Temporary views of the first day: boards by hand, the first bench, the navigator. CHECK COPY only: copy to Assets/TourTemp, build, run with -start-tour.
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Conclusion.World;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;
public class StartTemp : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod] static void Begin() { if(System.Environment.GetCommandLineArgs().Contains("-start-tour")) DontDestroyOnLoad(new GameObject("start").AddComponent<StartTemp>().gameObject); }
    const string Me=HamletServer.Owner;
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
    HamletServer host; PlayerView view;
    GameHud Hud=>view.hud;
    IEnumerator Shot(string n) { yield return null; yield return null; yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/h-"+n+".png"); yield return null; yield return null; }
    void Put(Vector3 p,float turn) { host.player.enabled=false; host.player.transform.position=host.land.Rest(p)+Vector3.up*.05f; host.player.transform.rotation=Quaternion.Euler(0,turn,0); host.player.enabled=true; Physics.SyncTransforms(); }
    IEnumerator Eye(float yaw,float pitch,float wait=1) { typeof(PlayerView).GetField("yaw",F).SetValue(view,yaw); typeof(PlayerView).GetField("pitch",F).SetValue(view,pitch); yield return new WaitForSeconds(wait); }
    IEnumerator Tap(Key k) { InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(k)); yield return null; yield return null; InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState()); yield return null; yield return null; yield return new WaitForSeconds(1.2f); }
    static float Yaw(Vector3 d)=>Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;
    IEnumerator Start()
    {
        Application.runInBackground=true;
        yield return new WaitForSecondsRealtime(3);
        host=FindAnyObjectByType<HamletServer>();
        Debug.Log($"TOUR choosing {host.Choosing} link {Link.Current} begin {host.Begin(Me,Side.Host,0)}"); yield return new WaitForSecondsRealtime(4); host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>();
        Debug.Log($"TOUR home {host.HomeLot}, chest: "+string.Join(", ",Enumerable.Range(0,(int)Item.Count).Where(i=>host.Store[(Item)i]>0).Select(i=>(Item)i+" "+host.Store[(Item)i])));
        yield return Shot("1-morning");
        yield return Tap(Key.C); Debug.Log("TOUR craft "+Hud.Shown); yield return Shot("2-by-hand");
        int n=System.Array.FindIndex(host.farm.recipes,r=>r.station==SiteKind.Hands && r.product==Item.Board);
        int had=host.Store[Item.Board]; Debug.Log("TOUR boards "+(host.MakeByHand(Me,n,2)??"ok")+" enough "+host.Enough(host.farm.recipes[n]));
        yield return new WaitForSeconds(2); yield return Shot("3-working"); yield return Tap(Key.Escape);
        float t0=Time.time; while(host.Making!=null && Time.time-t0<120) yield return null;
        Debug.Log($"TOUR boards {had} -> {host.Store[Item.Board]} in {Time.time-t0:0} s");
        // The first bench from what the settler has got.
        string Said()=>(string)Hud.GetType().GetMethod("Goal",F).Invoke(Hud,null);
        var plan=host.farm.build.list.First(b=>b.id=="Bench"); Debug.Log("TOUR goal "+Said()+"; bench asks "+string.Join(", ",plan.Cost.Select(c=>c.item+" "+c.n))+"; has "+string.Join(", ",plan.Cost.Select(c=>host.Store[c.item])));
        while(host.HomeLot>=0 && !host.Store.Has(plan.Cost) && host.Enough(host.farm.recipes[n])>0) { host.MakeByHand(Me,n,1); while(host.Making!=null) yield return null; }
        var lot=host.HomeLot>=0?host.land.lots[host.HomeLot].at:Vector2.zero; string why="no room";
        for(int x=-14;x<=14 && why!=null;x+=2) for(int z=-12;z<=12 && why!=null;z+=2) { var at=new Vector3(lot.x+x,0,lot.y+z); Put(at+Vector3.back*3.6f,0); if(host.CheckPlace(plan,at,0)==null) why=host.Build(Me,"Bench",at,0); }
        Debug.Log($"TOUR bench {why??"ok"} at {host.Seconds/3600+8:0.0} o'clock; goal {Said()}");
        yield return Tap(Key.M); Debug.Log("TOUR map "+Hud.Shown); yield return Shot("4-map");
        var town=host.land.places.First(p=>p.name.StartsWith("Мостищ")); Hud.GoTo(new Vector3(town.at.x,0,town.at.y),town.name);
        float t1=Time.time; while(!Hud.WayKnown && Time.time-t1<20) yield return null;
        Debug.Log($"TOUR way known {Hud.WayKnown} after {Time.time-t1:0.00} s, {Hud.Distance:0} m, corners {Hud.Route.Count}, lead {Hud.Leading}");
        yield return new WaitForSeconds(1); yield return Shot("5-map-way"); yield return Tap(Key.Escape);
        yield return Eye(Yaw(Hud.Route[1]-host.player.transform.position),18); yield return Shot("6-trail");
        yield return Eye(Yaw(Hud.Route[1]-host.player.transform.position)+100,18); yield return Shot("7-turned");
        // Along the way in steps, as a walker would go.
        float worst=0; int stops=0;
        for(int i=0;i<400 && Hud.Leading==GameHud.Guide.Chosen;i++)
        {
            var man=host.player.transform.position; if(!Hud.WayKnown || Hud.Route.Count<2) { stops++; yield return null; continue; }
            var to=Hud.Route[1]; var d=to-man; d.y=0; if(d.magnitude<.7f && Hud.Route.Count>2) { to=Hud.Route[2]; d=to-man; d.y=0; }
            var p=man+Vector3.ClampMagnitude(d,3); Put(p,Yaw(d));
            float was=Hud.Distance; yield return new WaitForSeconds(.3f); worst=Mathf.Max(worst,Hud.Distance-was);
            if(i==40) { yield return Eye(Yaw(d),16); yield return Shot("8-road"); }
            if(Mathf.Abs(host.player.transform.position.x-105)<12 && !File) { File=true; yield return Eye(Yaw(d),16); yield return Shot("9-bridge"); }
        }
        Debug.Log($"TOUR arrived lead {Hud.Leading} at {host.player.transform.position}, longest step back {worst:0.0} m, waits {stops}, notice {host.Notice}");
        yield return Eye(90,14); yield return Shot("10-there");
        foreach(var p in host.land.places) { Hud.GoTo(new Vector3(p.at.x,0,p.at.y),p.name); t1=Time.time; yield return null; yield return null; while(!Hud.WayKnown && Hud.Leading==GameHud.Guide.Chosen && Time.time-t1<8) yield return null; Debug.Log($"TOUR place {p.name} known {Hud.WayKnown} {Hud.Distance:0} m, {Time.time-t1:0.0} s"); }
        Hud.GoNowhere(); Debug.Log("TOUR done"); Application.Quit();
    }
    bool File;
}
