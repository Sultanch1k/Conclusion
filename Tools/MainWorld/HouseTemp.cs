// Temporary views of the own house in a player build. CHECK COPY only: copy to Assets/TourTemp, build, run with -house.
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Conclusion.World;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public class HouseTemp : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod] static void Begin() { if(System.Environment.GetCommandLineArgs().Contains("-house")) new GameObject("house").AddComponent<HouseTemp>(); }
    const string Me=HamletServer.Owner;
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
    HamletServer host; PlayerView view;
    IEnumerator Shot(string n) { yield return null; yield return null; yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/h-"+n+".png"); yield return null; yield return null; }
    void Put(Vector3 p,float turn) { host.player.enabled=false; host.player.transform.position=p+Vector3.up*.05f; host.player.transform.rotation=Quaternion.Euler(0,turn,0); host.player.enabled=true; Physics.SyncTransforms(); }
    void Set(string f,object v) => typeof(PlayerView).GetField(f,F).SetValue(view,v);
    IEnumerator Tap(Key k) { InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(k)); yield return null; yield return null; InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState()); yield return null; yield return null; }
    IEnumerator Eye(float yaw,float pitch,float wait=1) { Set("yaw",yaw); Set("pitch",pitch); yield return new WaitForSeconds(wait); }
    void Go(double s)=>typeof(HamletServer).GetMethod("Advance",F).Invoke(host,new object[]{s});
    WorldSite Seat(SiteKind k,int i=0)=>host.sites.Where(s=>s && s.kind==k && House.Around(s.transform.position)).ElementAt(i);
    IEnumerator Start()
    {
        Application.runInBackground=true;
        yield return new WaitForSecondsRealtime(2);
        host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>();
        foreach(var i in new[]{Item.Board,Item.Stone,Item.Wood,Item.Ingot,Item.Leather,Item.Hide}) typeof(Stock).GetMethod("Add",F).Invoke(host.Store,new object[]{i,60});
        var c=new Vector3(0,0,10.5f);
        Put(new Vector3(-1.5f,0,2.5f),0); yield return Eye(12,16,1.5f); yield return Shot("1-yard");
        Put(new Vector3(0,0,6.6f),0); yield return Eye(0,14,1.2f); yield return Shot("2-door");
        Put(c+new Vector3(0,0,-1.6f),0); yield return Eye(0,20,1.6f); yield return Shot("3-first");
        Debug.Log("TOUR comfort "+host.Comfort(-1)+" beds "+host.sites.Count(s=>s && s.kind==SiteKind.Bed)+" within "+House.Within);
        void Make(string id,float x,float z,float turn)
        {
            var rule=host.farm.build.list.First(b=>b.id==id);
            var why=host.Build(Me,id,c+new Vector3(x,0,z),turn);
            Debug.Log("TOUR "+id+" "+(why??"ok")+" size "+rule.size);
        }
        Make("Hearth",-2.8f,1.75f,0); Make("Rug",.1f,-.55f,0); Make("Cupboard",-3.6f,.1f,-90); Make("Trunk",3.5f,-.7f,90); Make("Candle",1.08f,-2.3f,180); Make("Corner",3.6f,.75f,90); Make("Vase",1.0f,2.3f,0); Make("Pelt",-2.1f,.0f,0);
        Go(3600*4);
        yield return new WaitForSeconds(.5f);
        Debug.Log("TOUR comfort "+host.Comfort(-1));
        yield return Eye(0,20,1); yield return Shot("4-full");
        yield return Eye(90,20,1); yield return Shot("5-right");
        yield return Eye(205,20,1); yield return Shot("6-front");
        var bench=Seat(SiteKind.Seat); Put(bench.access.position,0); yield return null;
        Debug.Log("TOUR sit "+host.Interact(Me,bench.transform)); yield return Eye(140,16,2); Debug.Log("TOUR figure "+host.player.GetComponent<VillagerPose>().figure.position+" "+host.player.GetComponent<VillagerPose>().Current); yield return Shot("7-dine"); yield return Eye(330,16,1); yield return Shot("7-dine-back");
        yield return new WaitForSeconds(7); Debug.Log($"TOUR fresh {host.Hero.Fresh} full {host.Hero.Full}"); yield return Shot("8-fed");
        var bed=Seat(SiteKind.Bed,1); host.Interact(Me,bench.transform); Put(bed.access.position,0); yield return null;
        Debug.Log("TOUR bed "+host.Interact(Me,bed.transform)); yield return Eye(20,24,1.5f); yield return Shot("9-bed");
        host.Interact(Me,bed.transform); yield return null;
        // Something is moved with the pointer.
        var hud=view.hud; typeof(GameHud).GetMethod("Lift",F).Invoke(hud,new object[]{host.Buildings.First(b=>b.Rule.id=="Vase")}); yield return Eye(0,20,1); yield return Shot("9b-move"); hud.EndPlan(); yield return null;
        yield return Tap(Key.B); yield return new WaitForSeconds(.6f); yield return Shot("10-panel"); yield return Tap(Key.Escape);
        // The evening with the fire and the candle.
        for(int i=0;i<60 && (host.Seconds/3600+8)%24<21;i++) Go(1200);
        Put(c+new Vector3(0,0,-1),0); yield return Eye(0,20,2); yield return Shot("11-night");
        Put(new Vector3(-1.5f,0,2.5f),0); yield return Eye(12,16,1.5f); yield return Shot("12-night-yard");
        yield return new WaitForSeconds(6); Put(c+new Vector3(-1,0,-1),0); yield return Eye(0,24,1.5f); yield return Shot("13-family-asleep");
        float t0=Time.realtimeSinceStartup; int f0=Time.frameCount; yield return new WaitForSecondsRealtime(3);
        Debug.Log($"TOUR mean ms {(Time.realtimeSinceStartup-t0)*1000/(Time.frameCount-f0):0.00}"); Debug.Log("TOUR done"); Application.Quit();
    }
}
