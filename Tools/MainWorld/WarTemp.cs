// Temporary views of block 35 in a player build: the posts, the party on its way, the fight, the window and the map. CHECK COPY only: copy to Assets/TourTemp, build, run with -war-tour.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Conclusion.World;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public class WarTemp : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod] static void Begin() { if(System.Environment.GetCommandLineArgs().Contains("-war-tour")) DontDestroyOnLoad(new GameObject("war").AddComponent<WarTemp>().gameObject); }
    const string Me=HamletServer.Owner;
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
    HamletServer host; PlayerView view;
    IEnumerator Shot(string n) { yield return null; yield return null; yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/x-"+n+".png"); yield return null; yield return null; }
    void Put(Vector3 p,float turn) { host.player.enabled=false; host.player.transform.position=host.land.Rest(p)+Vector3.up*.05f; host.player.transform.rotation=Quaternion.Euler(0,turn,0); host.player.enabled=true; Physics.SyncTransforms(); }
    void Set(string f,object v) => typeof(PlayerView).GetField(f,F).SetValue(view,v);
    void Hud(bool on)=>view.hud.Document.rootVisualElement.visible=on;
    IEnumerator Eye(float yaw,float pitch,float wait=1) { view.enabled=true; Hud(true); Set("yaw",yaw); Set("pitch",pitch); yield return new WaitForSeconds(wait); }
    IEnumerator Cam(Vector3 from,Vector3 to,float wait=.8f) { view.enabled=false; Hud(false); var c=view.view.transform; from=host.land.Rest(from)+Vector3.up*from.y; to=host.land.Rest(to)+Vector3.up*to.y; c.position=from; c.rotation=Quaternion.LookRotation(to-from); yield return new WaitForSeconds(wait); }
    void Go(double s)=>typeof(HamletServer).GetMethod("Advance",F).Invoke(host,new object[]{s});
    void Give(Item i,int n)=>typeof(Stock).GetMethod("Add",F).Invoke(host.Store,new object[]{i,n});
    void Hold(Item i,int n=1)=>typeof(Stock).GetMethod("Add",F).Invoke(host.Bag,new object[]{i,n});
    void Clear() { for(var i=(Item)0;i<Item.Count;i++) if(host.Store[i]>0) typeof(Stock).GetMethod("Take",F).Invoke(host.Store,new object[]{i,host.Store[i]}); }
    void Rested() { foreach(var r in host.family) if(r.State!=null) { typeof(NPCNeedsState).GetProperty("Energy",F).GetSetMethod(true).Invoke(r.State,new object[]{92f}); typeof(NPCNeedsState).GetProperty("Satiety",F).GetSetMethod(true).Invoke(r.State,new object[]{92f}); } }
    float Clock=>(float)((host.Seconds/3600+8)%24);
    IEnumerator Hour(float h) { for(int i=0;i<3000 && Mathf.Abs(Mathf.DeltaAngle(Clock*15,h*15))>1.6f;i++) Go(300); yield return new WaitForSeconds(1.2f); }
    IEnumerator Tap(Key k) { InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(k)); yield return null; yield return null; InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState()); yield return null; yield return null; }
    WarRules War=>host.farm.war;
    Trooper[] All=>host.wild.OfType<Trooper>().ToArray();
    Trooper[] Out(Side s)=>All.Where(t=>t.side==s && t.gameObject.activeSelf).ToArray();
    void Trust(float v) { foreach(var h in host.Houses.Where(HamletServer.Leads)) { var r=typeof(HamletServer).GetMethod("RegardOf",F,null,new[]{typeof(Ties),typeof(string)},null).Invoke(host,new object[]{host.Ties,h.Rule.id}); r.GetType().GetField("opinion",F).SetValue(r,v); } }
    IEnumerator Visit(string who,Key key)
    {
        var n=host.NeighbourNamed(who); var p=n.transform;
        Put(p.position+p.forward*1.9f,p.eulerAngles.y+180); yield return Eye(p.eulerAngles.y+180,12,1.5f);
        yield return Tap(key); yield return new WaitForSeconds(1.2f);
    }
    // Looks at the party from its side and a little above.
    IEnumerator Beside(Transform t,float right,float ahead,float up,float wait) { yield return Cam(t.position+t.right*right+t.forward*ahead+Vector3.up*up,t.position+Vector3.up*1.1f,wait); }
    IEnumerator Start()
    {
        Application.runInBackground=true;
        yield return new WaitForSecondsRealtime(3);
        host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>();
        if(host.Choosing) { host.Begin(Me,Side.Host,0); yield return new WaitForSecondsRealtime(3); host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>(); }
        host.hunt.helpRange=0;
        foreach(var p in War.posts)
        {
            var at=host.SpotOf(p); var q=Quaternion.Euler(0,p.turn,0); string n=p.id.ToLower();
            Put(at+q*new Vector3(7,0,15),p.turn+200); yield return new WaitForSeconds(1.6f);
            Debug.Log($"TOUR {p.id} men {All.Count(t=>t.gameObject.activeSelf)} of {host.HolderOf(p)}");
            yield return Cam(at+q*new Vector3(9,0,17)+Vector3.up*5.5f,at+Vector3.up*1.8f,1.4f); yield return Shot(n);
            yield return Cam(at+q*new Vector3(-10,0,-13)+Vector3.up*4.5f,at+Vector3.up*1.6f,1); yield return Shot(n+"-back");
        }
        var ford=War.posts[0]; var spot=host.SpotOf(ford); var turn=Quaternion.Euler(0,ford.turn,0);
        Put(spot+turn*new Vector3(0,0,12),ford.turn+180); yield return Eye(ford.turn+180,8,1.5f); yield return Shot("front");
        yield return Hour(10); Trust(66);
        yield return Visit("Богдан Хмельницький",Key.E); yield return Shot("window");
        var man=host.NeighbourNamed("Богдан Хмельницький");
        Debug.Log("TOUR lead "+host.Speak(Me,Parley.Lead,man,0)+" "+host.Campaign.stage); yield return new WaitForSeconds(1); yield return Shot("window2"); yield return Tap(Key.Escape);
        var muster=host.MusterOf(Side.Host);
        Put(muster+new Vector3(-4,0,3),110); yield return Eye(110,10,1); yield return Tap(Key.M); yield return new WaitForSeconds(1); yield return Shot("map"); yield return Tap(Key.M);
        for(int i=0;i<400 && Out(Side.Host).Length==0;i++) { Go(60); yield return null; }
        yield return new WaitForSeconds(1.5f); var first=Out(Side.Host)[0].transform;
        yield return Cam(muster+(muster-first.position).normalized*0+new Vector3(7,0,-6)+Vector3.up*2.6f,muster+Vector3.up,1); yield return Shot("muster");
        Put(muster+new Vector3(-3,0,2),100); yield return Eye(100,8,1); yield return Shot("muster-eye");
        for(int i=0;i<400 && host.Campaign.stage==March.Called;i++) { Go(60); yield return null; }
        float end=Time.realtimeSinceStartup+75; int n2=0;
        while(host.Campaign.stage==March.Way && Time.realtimeSinceStartup<end)
        {
            Time.timeScale=1; Put(first.position-first.forward*6+first.right*3,first.eulerAngles.y);
            if(n2==1) { yield return Beside(first,5,5,1.8f,.9f); yield return Shot("way"); }
            if(n2==2) { yield return Eye(first.eulerAngles.y,8,1.2f); yield return Shot("way-eye"); }
            Time.timeScale=2.5f; n2++; yield return new WaitForSeconds(7);
        }
        Time.timeScale=1; Debug.Log("TOUR fight "+host.Campaign.stage+" order "+host.Campaign.order);
        first=Out(Side.Host)[0].transform; Put(first.position-first.forward*3,first.eulerAngles.y); yield return Eye(first.eulerAngles.y,8,2); yield return Shot("line");
        Debug.Log("TOUR order "+host.Command(Me,WarOrder.Attack));
        host.Equip(Me,Item.Sabre);
        for(int i=0;i<6 && host.Campaign.stage==March.Fight;i++)
        {
            yield return new WaitForSeconds(i==0?5:3.5f); var near=Out(Side.Host).Where(t=>t.Alive && t.Fights).OrderBy(t=>(t.transform.position-spot).sqrMagnitude).FirstOrDefault();
            if(!near) continue; var w=near.transform; Put(w.position-w.forward*9+w.right*2,w.eulerAngles.y);
            if(i%2==0) { yield return Beside(w,4.5f,1,2,.3f); yield return Shot("fight"+i); } else { yield return Eye(w.eulerAngles.y,8,.6f); yield return Shot("fight"+i); }
        }
        Put(spot+turn*new Vector3(3,0,9),ford.turn+190); Time.timeScale=2; for(float e=Time.realtimeSinceStartup+90;host.Campaign.stage==March.Fight && Time.realtimeSinceStartup<e;) { var foe=Out(Side.Crown).FirstOrDefault(t=>t.Alive && !t.Fights); yield return new WaitForSeconds(1); if(host.Campaign.taken>.3f && host.Campaign.taken<.8f) { Time.timeScale=1; yield return Eye(ford.turn+190,-4,.2f); yield return Shot("flag"); Time.timeScale=2; } }
        Time.timeScale=1; Debug.Log($"TOUR end {host.Campaign.stage} holder {host.HolderOf(ford)} coins {host.Bag[Item.Coin]}");
        yield return Eye(ford.turn+190,4,.6f); yield return Shot("won"); yield return new WaitForSeconds(4);
        yield return Cam(spot+turn*new Vector3(9,0,17)+Vector3.up*5.5f,spot+Vector3.up*1.8f,1); yield return Shot("ford2");
        yield return Tap(Key.F1); view.enabled=true; Hud(true); yield return new WaitForSeconds(1); yield return Shot("help"); yield return Tap(Key.F1);
        Debug.Log("TOUR done"); Application.Quit();
    }
}
