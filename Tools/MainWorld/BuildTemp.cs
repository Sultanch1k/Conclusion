// Temporary views of hunting in a player build. CHECK COPY only: copy to Assets/TourTemp, build, run with -build.
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Conclusion.World;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public class BuildTemp : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod] static void Go() { if(System.Environment.GetCommandLineArgs().Contains("-build")) new GameObject("buildtour").AddComponent<BuildTemp>(); }
    const string Me=HamletServer.Owner;
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
    HamletServer host; PlayerView view;
    IEnumerator Shot(string n) { yield return null; yield return null; yield return null; yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/b-"+n+".png"); yield return null; yield return null; }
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
    Vector3 Find(string id,float turn,Vector3 near)
    {
        var rule=System.Array.Find(host.farm.build.list,b=>b.id==id);
        for(int ring=0;ring<14;ring++) for(int a=0;a<360;a+=20)
        {
            var at=near+Quaternion.Euler(0,a,0)*Vector3.forward*ring;
            var stand=at+Quaternion.Euler(0,turn,0)*Vector3.back*(rule.size.z/2+2.2f);
            if(!UnityEngine.AI.NavMesh.SamplePosition(stand,out var g,.3f,-1)) continue;
            Put(g.position,Quaternion.Euler(0,turn,0)*Vector3.forward);
            Physics.SyncTransforms();
            if(host.CheckPlace(rule,at,turn)==null) return at;
        }
        Debug.Log("TOUR no place "+id); return near;
    }
    IEnumerator Start()
    {
        Application.runInBackground=true;
        yield return new WaitForSecondsRealtime(2);
        host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>();
        var add=typeof(Stock).GetMethod("Add",F);
        foreach(var (i,n) in new[]{(Item.Wood,120),(Item.Stone,45),(Item.Board,40)}) add.Invoke(host.Store,new object[]{i,n});
        var H=typeof(GameHud);
        view.hud.Toggle(GameHud.Panel.Build); yield return new WaitForSeconds(.4f); yield return Shot("1-menu");
        var at=Find("Storage",0,new Vector3(-4,0,-5));
        H.GetMethod("Begin",F).Invoke(view.hud,new object[]{host.farm.build.list[0]});
        view.pitch=30; view.distance=8; yield return null;
        InputSystem.QueueStateEvent(Mouse.current,new MouseState{position=view.view.WorldToScreenPoint(at)}); yield return null; yield return null; yield return new WaitForSeconds(.2f);
        yield return Shot("2-ghost");
        InputSystem.QueueStateEvent(Mouse.current,new MouseState{position=view.view.WorldToScreenPoint(host.player.transform.position)}); yield return null; yield return null;
        yield return Shot("3-red"); view.hud.EndPlan();
        Debug.Log("TOUR storage "+(host.Build(Me,"Storage",at,0)??"ok")+" at "+at);
        foreach(var part in host.Buildings) Debug.Log("TOUR parts "+part.Work.Count);
        for(int i=0;i<4;i++) { yield return new WaitForSeconds(3.2f); yield return Shot("4-rising"+i); }
        var oven=Find("Oven",0,new Vector3(4,0,-5)); Debug.Log("TOUR oven "+(host.Build(Me,"Oven",oven,0)??"ok")+" "+oven);
        var bed=Find("Bed",0,new Vector3(2,0,-6)); Debug.Log("TOUR bed "+(host.Build(Me,"Bed",bed,0)??"ok")+" "+bed);
        var bench=Find("Bench",0,new Vector3(0,0,-6)); Debug.Log("TOUR bench "+(host.Build(Me,"Bench",bench,0)??"ok")+" "+bench);
        var f=Find("Fence",90,new Vector3(-7,0,-4)); int put=0;
        for(int i=0;i<4;i++) if(host.Build(Me,"Fence",f+Quaternion.Euler(0,90,0)*Vector3.right*1.7f*i,90)==null) put++;
        Debug.Log("TOUR fences "+put+" "+f); yield return new WaitForSeconds(16);
        view.pitch=34; view.distance=10; yield return new WaitForSeconds(.3f); yield return Shot("5-fence");
        foreach(var b in host.Buildings) Debug.Log("TOUR "+b.name+" ready "+b.Ready);
        for(int i=0;i<4;i++)
        {
            var b=host.Buildings[i]; Put(b.transform.position+new Vector3(1.5f,0,-(b.Rule.size.z/2+2.2f)),Flat(b.transform.position-host.player.transform.position)); view.yaw=-15; view.pitch=20; view.distance=6; yield return new WaitForSeconds(.4f); yield return Shot("6-"+b.Rule.id);
        }
        var r=host.family[1]; host.sites[0]=host.sites[0]; Debug.Log("TOUR capacity "+host.Store.Capacity+" sites "+host.sites.Length);
        Debug.Log("TOUR demolish "+(host.Demolish(Me,host.Buildings[3])??"ok"));
        Debug.Log("TOUR done"); Application.Quit();
    }
}
