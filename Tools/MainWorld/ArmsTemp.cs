// Temporary views of hunting in a player build. CHECK COPY only: copy to Assets/TourTemp, build, run with -arms.
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Conclusion.World;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public class ArmsTemp : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod] static void Go() { if(System.Environment.GetCommandLineArgs().Contains("-arms")) new GameObject("armstour").AddComponent<ArmsTemp>(); }
    const string Me=HamletServer.Owner;
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
    HamletServer host; PlayerView view;
    IEnumerator Shot(string n) { yield return null; yield return null; yield return null; yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/w-"+n+".png"); yield return null; yield return null; }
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
        var add=typeof(Stock).GetMethod("Add",F);
        foreach(var (i,n) in new[]{(Item.Sabre,1),(Item.Musket,1),(Item.Bullet,10),(Item.Powder,10),(Item.Armour,1)}) add.Invoke(host.Bag,new object[]{i,n});
        Put(new Vector3(-2,0,-6.5f),Vector3.back);
        host.Equip(Me,Item.Sabre); Cam(150,8,2.9f); yield return new WaitForSeconds(1); yield return Shot("1-sabre");
        host.Wear(Me,true); host.Equip(Me,Item.Musket); yield return new WaitForSeconds(1); yield return Shot("2-musket");
        var bear=host.wild.First(p=>p.bear);
        Debug.Log("TOUR bear "+bear.transform.position+" "+bear.Mood);
        view.hud.Toggle(GameHud.Panel.Bag); yield return null;
        typeof(GameHud).GetField("chosen",F).SetValue(view.hud,Item.Armour); yield return new WaitForSeconds(.5f); yield return Shot("3-bag"); view.hud.Toggle(GameHud.Panel.Bag);
        view.hud.Toggle(GameHud.Panel.Craft); yield return new WaitForSeconds(.4f); yield return Shot("4-craft"); view.hud.Toggle(GameHud.Panel.Craft);
        foreach(var p in host.wild) if(p.wolf) p.gameObject.SetActive(false);
        var from=bear.transform.position+new Vector3(5,0,-5);
        for(int a=0;a<360;a+=15)
        {
            var q=bear.transform.position+Quaternion.Euler(0,a,0)*Vector3.forward*7.5f;
            var up=Vector3.up*1.4f; var side=Vector3.Cross(Vector3.up,bear.transform.position-q).normalized;
            if(!UnityEngine.AI.NavMesh.SamplePosition(q,out var g,.3f,-1) || Physics.CheckSphere(q+up,1.2f)) continue;
            if(Enumerable.Range(-1,3).Any(k=>Physics.Linecast(q+up+side*k,bear.Heart+side*k*.5f)) || Physics.CheckSphere(q+up+side*2.4f,.8f)) continue;
            from=g.position; Debug.Log("TOUR place "+a); break;
        }
        Put(from,Flat(bear.transform.position-from)); Cam(Quaternion.LookRotation(bear.transform.position-from).eulerAngles.y,6,4); yield return new WaitForSeconds(.8f); yield return Shot("5-bear");
        view.enabled=true;
        InputSystem.QueueStateEvent(Mouse.current,new MouseState{position=new Vector2(800,450)}.WithButton(MouseButton.Left));
        for(float t=0;t<1.6f;t+=Time.deltaTime) { var d=bear.Heart-(view.view.transform.position); var q=Quaternion.LookRotation(d).eulerAngles; view.yaw=q.y; view.pitch=Mathf.Max(4,q.x>180?q.x-360:q.x); yield return null; }
        Debug.Log("TOUR drawing "+host.Drawing+" "+host.DrawShare+" sight "+(host.Sight(out float c,out float cover)?c+" cover "+cover:"none"));
        yield return Shot("6-aim");
        // the same moment from the side, to judge the hold
        view.enabled=false;
        var cam=view.view.transform; var me=host.player.transform.position+Vector3.up*1.35f; var f=host.player.transform.forward; var r=host.player.transform.right;
        host.Aim(Me,bear.Heart-me); yield return null;
        cam.position=me+r*2.1f+f*.9f; cam.LookAt(me+f*.25f); yield return null; yield return Shot("7-hold");
        cam.position=me-r*1.5f+f*1.9f; cam.LookAt(me+f*.15f); yield return null; yield return Shot("8-front");
        cam.position=me+r*3f+f*.4f+Vector3.up*.3f; cam.LookAt(me+f*1.2f);
        Debug.Log("TOUR release "+host.Release(Me)); yield return new WaitForSeconds(.07f); yield return Shot("9-fire"); yield return new WaitForSeconds(.35f); yield return Shot("a-smoke");
        Debug.Log("TOUR bear "+bear.Health+" "+bear.Mood+" load "+host.Load);
        view.enabled=true; host.Equip(Me,Item.Sabre); Cam(view.yaw+60,14,5);
        for(float t=0;t<9 && bear.Mood!=Mood.Attack;t+=Time.deltaTime) yield return null;
        yield return new WaitForSeconds(.2f); yield return Shot("b-attack");
        float was=host.Health; yield return new WaitForSeconds(.5f); Debug.Log("TOUR hero "+was+" -> "+host.Health+" bear "+bear.Mood);
        for(int i=0;i<4;i++) { var d=Flat(bear.transform.position-host.player.transform.position); host.player.transform.rotation=Quaternion.LookRotation(d); host.Swing(Me); yield return new WaitForSeconds(.62f); if(i==0) { yield return Shot("c-swing"); } yield return new WaitForSeconds(.55f); }
        Debug.Log("TOUR sabre bear "+bear.Health+" hits "+bear.Hits+" hero "+host.Health);
        bear.GetType().GetMethod("Wound",F).Invoke(bear,new object[]{1000f,true,null}); yield return new WaitForSeconds(1.2f); yield return Shot("d-fallen");
        Debug.Log("TOUR loot "+typeof(HamletServer).GetMethod("TakeCarcass",F).Invoke(host,new object[]{bear}));
        Debug.Log("TOUR done"); Application.Quit();
    }
}
