// Temporary check of wounds between two running games. CHECK COPY only: copy to Assets/TourTemp, build, run with -dnhost and -dnguest.
using System.Collections;
using System.Linq;
using UnityEngine;
using Conclusion.World;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using System.Reflection;
public class DownNetTemp : MonoBehaviour
{
    static bool Has(string k)=>System.Environment.GetCommandLineArgs().Contains(k);
    [RuntimeInitializeOnLoadMethod] static void Go() { if(!Has("-dnhost") && !Has("-dnguest")) return; var g=new GameObject("downnet"); DontDestroyOnLoad(g); g.AddComponent<DownNetTemp>(); }
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
    HamletServer host; PlayerView view; string me;
    void Find() { host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>(); }
    IEnumerator Shot(string n) { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/dn-"+me+"-"+n+".png"); yield return null; yield return null; }
    IEnumerator Press(Key k) { for(float e=Time.time+.1f;Time.time<e;) { InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(k)); yield return null; } InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState()); yield return null; }
    IEnumerator Until(string what,System.Func<bool> f,float t) { for(float e=Time.realtimeSinceStartup+t;!f() && Time.realtimeSinceStartup<e;) yield return null; Debug.Log("TOUR "+(f()?"ok ":"TIMEOUT ")+what); }
    IEnumerator Start()
    {
        Application.runInBackground=true; InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        if(Keyboard.current==null) InputSystem.AddDevice<Keyboard>();
        yield return new WaitForSecondsRealtime(2); Find();
        if(Has("-dnhost")) { me="host"; yield return Host(); } else { me="guest"; yield return Guest(); }
        Debug.Log("TOUR done"); Application.Quit();
    }
    IEnumerator Host()
    {
        Link.Open(host,"127.0.0.1");
        yield return Until("guest",()=>host.Company.Count==1,60); yield return new WaitForSeconds(4);
        var v=host.Company[0].who.GetComponent<Visitor>(); var at=new Vector3(3,0,-5);
        void Put(Vector3 p) { var b=v.GetComponent<CharacterController>(); b.enabled=false; v.transform.position=p+Vector3.up*.05f; b.enabled=true; Physics.SyncTransforms(); }
        void Hurt()=>typeof(HamletServer).GetMethods(F).First(m=>m.Name=="Harm" && m.GetParameters()[0].ParameterType==typeof(Visitor)).Invoke(host,new object[]{v,1000f});
        foreach(var r in host.family) r.Agent.enabled=false;
        typeof(HamletServer).GetMethod("Place",F).Invoke(host,new object[]{at}); Put(at+Vector3.right*1.4f); view.yaw=-40; view.pitch=20;
        yield return new WaitForSeconds(1); host.Harm(1000,null);
        yield return new WaitForSeconds(3.5f); yield return Shot("1-lifted-by-guest");
        yield return Until("guest lifted the host",()=>!host.Downed,20);
        yield return new WaitForSeconds(2); Hurt(); yield return new WaitForSeconds(3); yield return Press(Key.E); yield return new WaitForSeconds(1.5f); yield return Shot("2-lifts-guest");
        yield return Until("host lifted the guest",()=>!v.Plight.Down,20);
        yield return new WaitForSeconds(2); host.hunt.defeat.kinWaits=3; Hurt();
        yield return Until("guest carried home",()=>host.Packs.Count==1,20); yield return new WaitForSeconds(4); yield return Shot("3-bundle");
        Put(host.Packs[0].transform.position+Vector3.right); yield return Until("bundle taken",()=>host.Packs.Count==0,20);
        yield return new WaitForSeconds(4);
    }
    IEnumerator Guest()
    {
        yield return new WaitForSecondsRealtime(3); Link.Join(host,"127.0.0.1");
        yield return Until("visiting",()=>{ var h=FindAnyObjectByType<HamletServer>(); return h && h.Visiting && h.Company.Count>0; },30); Find(); view.yaw=-40; view.pitch=20;
        yield return Until("sees the host fall",()=>host.IsFallen(host.Company[0].who) && host.Nearby()==host.Company[0].who,40); yield return new WaitForSeconds(1); yield return Shot("1-host-down");
        yield return Press(Key.E); yield return Until("lifting",()=>host.Lifting!=null,3); yield return new WaitForSeconds(1); Debug.Log("TOUR lifting "+host.Lifting); yield return Shot("2-lifting");
        yield return Until("host stands",()=>!host.IsFallen(host.Company[0].who),15); Debug.Log("TOUR lifting after "+(host.Lifting==null));
        yield return Until("is down",()=>host.Downed,20); yield return new WaitForSeconds(1.2f); yield return Shot("3-down"); Debug.Log("TOUR health "+host.Health);
        yield return Until("up again",()=>!host.Downed,20); Debug.Log("TOUR health "+host.Health+" coins "+host.Bag[Item.Coin]);
        yield return Until("own bundle",()=>host.Packs.Exists(host.Mine),30); yield return new WaitForSeconds(1); Debug.Log("TOUR coins "+host.Bag[Item.Coin]+" goods seen "+host.Packs[0].Goods.Used); yield return Shot("4-home");
        yield return Until("near bundle",()=>host.Nearby() && host.Nearby().GetComponent<Belongings>(),20); yield return new WaitForSeconds(.5f); yield return Shot("5-bundle"); yield return Press(Key.E);
        yield return Until("things are back",()=>host.Bag[Item.Coin]>0,5); Debug.Log("TOUR coins "+host.Bag[Item.Coin]); yield return new WaitForSeconds(2.3f); Debug.Log("TOUR bundles left "+host.Packs.Count);
    }
}
