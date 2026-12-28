// Temporary check of the settlement on a dedicated server. CHECK COPY only: copy to Assets/TourTemp, build, run with -folkguest N -join 127.0.0.1.
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Conclusion.World;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public class FolkNetTemp : MonoBehaviour
{
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
    static string Arg(string k) { var a=System.Environment.GetCommandLineArgs(); int i=System.Array.IndexOf(a,k); return i<0?null:i+1<a.Length?a[i+1]:""; }
    const string Dir="D:/CONCLUSION/Checks/SaveRun-folknet/";
    static string State(HamletServer h)=>((h.Seconds/3600+8)%24).ToString("0.00")+" "+string.Join(", ",h.folk.Select(n=>n.called+" "+(n.At?n.At.name:"-")+" "+n.transform.position.x.ToString("0.0")+"/"+n.transform.position.z.ToString("0.0")));
    [RuntimeInitializeOnLoadMethod] static void Watch() { if(Arg("-folkcheck")==null || Arg("-server")==null) return; var g=new GameObject("giver"); DontDestroyOnLoad(g); g.AddComponent<Giver>(); }
    sealed class Giver : MonoBehaviour
    {
        float next;
        void Update()
        {
            if(Time.frameCount%20!=0) return; var h=FindAnyObjectByType<HamletServer>(); if(!h) return;
            if(System.IO.File.Exists(Dir+"give"))
            {
                System.IO.File.Delete(Dir+"give");
                int all=0; foreach(var v in FindObjectsByType<Visitor>(FindObjectsSortMode.None)) { all++; object Of(object o,string k)=>o.GetType().GetProperty(k,F)?.GetValue(o) ?? o.GetType().GetField(k,F).GetValue(o); var bag=Of(Of(v,"Fighter"),"Bag"); foreach(var (i,n) in new[]{(Item.Axe,1),(Item.Coin,60),(Item.Coal,8)}) typeof(Stock).GetMethod("Add",F).Invoke(bag,new object[]{i,n}); }
                Debug.Log("TOUR given to "+all);
            }
            if(System.IO.File.Exists(Dir+"hour"))
            {
                float to=float.Parse(System.IO.File.ReadAllText(Dir+"hour"),System.Globalization.CultureInfo.InvariantCulture); System.IO.File.Delete(Dir+"hour");
                for(int i=0;i<3000 && Mathf.Abs(Mathf.DeltaAngle((float)((h.Seconds/3600+8)%24)*15,to*15))>1.6f;i++) typeof(HamletServer).GetMethod("Advance",F).Invoke(h,new object[]{300d});
                Debug.Log("TOUR hour "+to);
            }
            if(Time.time>next) { next=Time.time+5; Debug.Log("TOUR server "+State(h)); }
        }
    }
    [RuntimeInitializeOnLoadMethod] static void Go() { if(Arg("-folkguest")==null) return; var g=new GameObject("folknet"); DontDestroyOnLoad(g); g.AddComponent<FolkNetTemp>(); }
    HamletServer host; PlayerView view; int n;
    IEnumerator Shot(string s) { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/fn-"+n+"-"+s+".png"); yield return null; yield return null; }
    IEnumerator Until(string what,System.Func<bool> f,float t) { for(float e=Time.realtimeSinceStartup+t;!f() && Time.realtimeSinceStartup<e;) yield return null; Debug.Log("TOUR "+(f()?"ok ":"TIMEOUT ")+what); }
    void Press(params Key[] k) => InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(k));
    IEnumerator Tap(Key k) { Press(k); yield return null; yield return null; Press(); yield return null; }
    IEnumerator Walk(Vector3 at,float near,float limit)
    {
        var path=new UnityEngine.AI.NavMeshPath(); UnityEngine.AI.NavMesh.SamplePosition(at,out var goal,3,-1); UnityEngine.AI.NavMesh.SamplePosition(host.player.transform.position,out var from,3,-1);
        UnityEngine.AI.NavMesh.CalculatePath(from.position,goal.position,-1,path); int k=0; float look=Time.time+3; var was=host.player.transform.position; int stuck=0;
        Debug.Log("TOUR way "+string.Join(" ",path.corners.Take(12).Select(c=>c.ToString("0.0"))));
        for(float e=Time.time+limit;Time.time<e && k<path.corners.Length;)
        {
            var to=path.corners[k]-host.player.transform.position; to.y=0;
            if(to.magnitude<(k==path.corners.Length-1?near:.3f)) { k++; continue; }
            view.yaw=Mathf.Atan2(to.x,to.z)*Mathf.Rad2Deg; Press(Key.W,Key.LeftShift); if(Time.time>look) { look=Time.time+3; var p=host.player.transform.position; if((p-was).magnitude<1 && stuck++<2) { Debug.Log("TOUR stuck at "+p+" corner "+k+" "+path.corners[k]+" near "+string.Join(", ",Physics.OverlapSphere(p+Vector3.up*.7f,.75f).Select(c=>c.name+(c.transform.parent?"<"+c.transform.parent.name:"")+" "+c.bounds.center+" "+c.bounds.size))); yield return Shot("stuck"+stuck); } was=p; } yield return null;
        }
        Press(); yield return new WaitForSeconds(.3f); Debug.Log("TOUR walked to "+host.player.transform.position+" wanted "+at+" path "+path.status);
    }
    IEnumerator Hear() { string last=null; int spoken=0; for(;;) { if(host.Notice!=last) { last=host.Notice; Debug.Log("TOUR told "+last); } if(host.Ties.Spoken!=spoken) { spoken=host.Ties.Spoken; Debug.Log("TOUR words "+host.Ties.Speaker+": "+host.Ties.Words); } yield return null; } }
    void Say(string s) { System.IO.File.WriteAllText(Dir+s+n,""); }
    IEnumerator Both(string s,float t) { Say(s); yield return Until("both "+s,()=>System.IO.File.Exists(Dir+s+1) && System.IO.File.Exists(Dir+s+2),t); }
    Neighbour Who(string c)=>host.folk.First(x=>x.called==c);
    IEnumerator Start()
    {
        n=int.Parse(Arg("-folkguest")); Application.runInBackground=true; InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        if(Keyboard.current==null) InputSystem.AddDevice<Keyboard>(); InputSystem.EnableDevice(Keyboard.current);
        yield return Until("on the server",()=>{ var h=FindAnyObjectByType<HamletServer>(); return h && h.Visiting && h.family[0].State!=null; },40);
        host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>(); yield return Until("both here",()=>Link.Current.People==2,30); StartCoroutine(Hear());
        yield return new WaitForSeconds(1);
        if(n==1) { System.IO.File.WriteAllText(Dir+"give",""); }
        yield return Until("things",()=>host.Bag[Item.Coal]>=8,6);
        var smith=Who("Гордій"); var home=host.HomeOf(smith);
        yield return Walk(smith.transform.position+smith.transform.right*(n==1?.75f:-.75f)+smith.transform.forward*1.45f,.2f,60);
        yield return Both("near",60); yield return new WaitForSeconds(1); Debug.Log("TOUR sees "+State(host)); view.yaw=n==1?250:300; view.pitch=16; yield return new WaitForSeconds(1); yield return Shot("1-smith");
        yield return Tap(Key.E); yield return new WaitForSeconds(1.2f); yield return Shot("2-panel"); Debug.Log("TOUR window "+view.hud.Busy); if(view.hud.Busy) yield return Tap(Key.Escape);
        int coins=host.Bag[Item.Coin]; float before=host.OpinionOf(home); host.Speak(HamletServer.Owner,Parley.Talk,smith); yield return Until("opinion grows",()=>host.OpinionOf(home)>before,4);
        if(n==1)
        {
            host.Speak(HamletServer.Owner,Parley.Serve,smith,0); yield return Until("the axe is sharp",()=>host.Hero.Keen>0,4); Debug.Log("TOUR paid "+(coins-host.Bag[Item.Coin])+" keen "+host.Hero.Keen);
            host.Speak(HamletServer.Owner,Parley.Serve,smith,0); yield return new WaitForSeconds(1);
        }
        else
        {
            int had=home.Has(Item.Coal); host.Speak(HamletServer.Owner,Parley.Give,smith,0,4); yield return Until("the coal is his",()=>home.Has(Item.Coal)>had,4); Debug.Log("TOUR earned "+(host.Bag[Item.Coin]-coins)+" coal left "+host.Bag[Item.Coal]);
        }
        yield return Both("dealt",30); yield return new WaitForSeconds(1.5f); Debug.Log($"TOUR opinion {host.OpinionOf(home):0.0} coal in the house {home.Has(Item.Coal)}");
        if(n==1) System.IO.File.WriteAllText(Dir+"hour","19.2"); yield return Until("evening",()=>(host.Seconds/3600+8)%24>19,10);
        var seats=host.sites.Where(s=>s && s.kind==SiteKind.Seat && s.Lot==-3).OrderBy(s=>Vector3.Distance(s.transform.position,Who("Секлета").transform.position)).ToArray();
        yield return Walk(seats[n-1].access.position,.3f,60); yield return Until("near a seat",()=>host.Nearby()==seats[n-1].transform,3); yield return Tap(Key.E); yield return Until("sits",()=>host.Hero.Seat,4);
        view.yaw=n==1?200:60; view.pitch=18; yield return new WaitForSeconds(3); yield return Shot("3-inn"); Debug.Log("TOUR sees "+State(host));
        foreach(var c in host.Company) Debug.Log("TOUR company "+c.name+" "+c.who.GetComponent<VillagerPose>().Current);
        var inn=Who("Секлета"); yield return Both("sat",60);
        host.Speak(HamletServer.Owner,Parley.News,inn); yield return new WaitForSeconds(1); if(n==1) { host.Speak(HamletServer.Owner,Parley.Serve,inn,0); yield return Until("fed",()=>host.Hero.Full>0,4); }
        yield return Both("fed",30); Press(Key.S); yield return new WaitForSeconds(.5f); Press();
        if(n==1) System.IO.File.WriteAllText(Dir+"hour","23.3"); yield return Until("night",()=>(host.Seconds/3600+8)%24>23,10); yield return new WaitForSeconds(3); Debug.Log("TOUR sees "+State(host)+" asleep "+host.folk.Count(x=>x.Asleep));
        view.yaw=320; view.pitch=22; yield return new WaitForSeconds(1); yield return Shot("4-night"); yield return Both("end",30);
        Debug.Log("TOUR done"); Application.Quit();
    }
}
