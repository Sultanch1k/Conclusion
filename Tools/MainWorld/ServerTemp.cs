// Temporary check of players on a dedicated server. CHECK COPY only: copy to Assets/TourTemp, build, run with -srvguest N -join 127.0.0.1.
using System.Collections;
using System.Linq;
using UnityEngine;
using Conclusion.World;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public class ServerTemp : MonoBehaviour
{
    static string Arg(string k) { var a=System.Environment.GetCommandLineArgs(); int i=System.Array.IndexOf(a,k); return i<0?null:i+1<a.Length?a[i+1]:""; }
    [RuntimeInitializeOnLoadMethod] static void Go() { if(Arg("-srvguest")==null) return; var g=new GameObject("srvtour"); DontDestroyOnLoad(g); g.AddComponent<ServerTemp>(); }
    HamletServer host; PlayerView view; string me;
    IEnumerator Shot(string n) { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/s-"+me+"-"+n+".png"); yield return null; yield return null; }
    IEnumerator Until(string what,System.Func<bool> f,float t) { for(float e=Time.realtimeSinceStartup+t;!f() && Time.realtimeSinceStartup<e;) yield return null; Debug.Log("TOUR "+(f()?"ok ":"TIMEOUT ")+what); }
    void State(string when)=>Debug.Log("TOUR state "+when+": window "+view.hud.Shown+" focus "+Application.isFocused+" W "+Keyboard.current.wKey.isPressed+" keyboards "+InputSystem.devices.Count(d=>d is Keyboard)+" down "+host.Helpless+" near "+(host.Nearby()?host.Nearby().name:"-")+" at "+host.player.transform.position);
    void Press(params Key[] k) => InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(k));
    IEnumerator Go(Vector3 at,float near,float limit)
    {
        var path=new UnityEngine.AI.NavMeshPath(); UnityEngine.AI.NavMesh.SamplePosition(at,out var goal,3,UnityEngine.AI.NavMesh.AllAreas); UnityEngine.AI.NavMesh.SamplePosition(host.player.transform.position,out var from,3,UnityEngine.AI.NavMesh.AllAreas);
        UnityEngine.AI.NavMesh.CalculatePath(from.position,goal.position,UnityEngine.AI.NavMesh.AllAreas,path); int k=0;
        for(float e=Time.time+limit;Time.time<e && k<path.corners.Length;)
        {
            var to=path.corners[k]-host.player.transform.position; to.y=0;
            if(to.magnitude<(k==path.corners.Length-1?near:.45f)) { k++; continue; }
            view.yaw=Mathf.Atan2(to.x,to.z)*Mathf.Rad2Deg; Press(Key.W,Key.LeftShift); yield return null;
        }
        Press(); yield return null;
    }
    IEnumerator Start()
    {
        int n=int.Parse(Arg("-srvguest")); me="p"+n;
        Application.runInBackground=true; InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        if(Keyboard.current==null) InputSystem.AddDevice<Keyboard>();
        InputSystem.EnableDevice(Keyboard.current); // a window that opens behind the others starts with it off
        yield return Until("on the server",()=>{ var h=FindAnyObjectByType<HamletServer>(); return h && h.Visiting && h.family[0].State!=null; },40);
        host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>();
        yield return new WaitForSeconds(1);
        int all=int.Parse(Arg("-all") ?? "4");
        Debug.Log("TOUR where "+Link.Current.Whereabouts+" food "+host.Bag[Item.Food]+" wood "+host.Bag[Item.Wood]+" coins "+host.Bag[Item.Coin]+" at "+host.player.transform.position+" clock "+host.Seconds.ToString("0"));
        if(Arg("-back")!=null) { yield return new WaitForSeconds(3); yield return Shot("5-back"); Debug.Log("TOUR done"); Application.Quit(); yield break; }
        yield return Until("everybody",()=>Link.Current.People==all,30);
        yield return new WaitForSeconds(1); view.pitch=18; view.distance=7; yield return Shot("1-arrived");
        view.hud.Toggle(GameHud.Panel.Together); yield return new WaitForSeconds(.4f); yield return Shot("2-window"); view.hud.Toggle(GameHud.Panel.Together);
        // Everybody goes to a tree of his own and works.
        var trees=host.sites.Where(s=>s.kind==SiteKind.Timber && s.units>2).OrderBy(s=>s.access.position.sqrMagnitude).ToArray(); var tree=trees[n%trees.Length];
        var began=host.player.transform.position; State("before");
        StartCoroutine(Later()); IEnumerator Later() { yield return new WaitForSeconds(2); if(!Keyboard.current.wKey.isPressed) Debug.LogError("TOUR INVALID keys do not reach this window, this run says nothing about walking"); State("walks "+Vector3.Distance(began,host.player.transform.position).ToString("0.0")); }
        yield return Go(tree.access.position,.5f,25);
        State("at the tree");
        yield return Until("near the tree",()=>host.Nearby()==tree.transform,3);
        Press(Key.E); yield return null; yield return null; Press();
        State("pressed E");
        yield return Until("works",()=>host.Work,5); yield return new WaitForSeconds(2); yield return Shot("3-work");
        yield return Until("wood",()=>host.Bag[Item.Wood]>0,40);
        yield return Go(host.trader.access.position+Vector3.right*(n-2)*.8f,.6f,25); yield return new WaitForSeconds(1); yield return Shot("4-market");
        // Everybody walks to a piece of land of his own, far from the others.
        var lot=host.land.lots[(n-1)%host.land.lots.Length]; yield return Go(host.land.Rest(new Vector3(lot.at.x,0,lot.at.y)),1.5f,75);
        Debug.Log("TOUR lot "+lot.name+" from it "+Vector2.Distance(lot.at,new Vector2(host.player.transform.position.x,host.player.transform.position.z)).ToString("0.0")+" animals here "+host.wild.Count(w=>w.gameObject.activeSelf)+" of "+host.wild.Length);
        view.pitch=12; view.distance=7; yield return new WaitForSeconds(12); yield return Shot("6-lot");
        view.hud.Toggle(GameHud.Panel.Map); yield return new WaitForSeconds(.5f); yield return Shot("7-map"); view.hud.Toggle(GameHud.Panel.Map);
        float dt=0, worst=0; int frames=0; for(float e=Time.time+5;Time.time<e;) { frames++; dt+=Time.unscaledDeltaTime; worst=Mathf.Max(worst,Time.unscaledDeltaTime); yield return null; }
        Debug.Log("TOUR fps "+(frames/dt).ToString("0")+" worst ms "+(worst*1000).ToString("0")+" wood "+host.Bag[Item.Wood]+" sees "+string.Join(",",host.Company.Select(c=>c.name))+" at "+host.player.transform.position+" clock "+host.Seconds.ToString("0"));
        Debug.Log("TOUR done"); Application.Quit();
    }
}
