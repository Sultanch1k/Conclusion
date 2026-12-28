// Temporary check of the camp on a dedicated server. CHECK COPY only: copy to Assets/TourTemp, build, run with -campguest N -join 127.0.0.1.
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Conclusion.World;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public class CampNetTemp : MonoBehaviour
{
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
    static string Arg(string k) { var a=System.Environment.GetCommandLineArgs(); int i=System.Array.IndexOf(a,k); return i<0?null:i+1<a.Length?a[i+1]:""; }
    const string Dir="D:/CONCLUSION/Checks/SaveRun-campnet/";
    static string State(HamletServer h)=>((h.Seconds/3600+8)%24).ToString("0.00")+" "+string.Join(", ",h.folk.Select(n=>n.called+" "+(n.At?n.At.name:"-")+" "+n.transform.position.x.ToString("0.0")+"/"+n.transform.position.z.ToString("0.0")));
    [RuntimeInitializeOnLoadMethod] static void Watch() { if(Arg("-campcheck")==null || Arg("-server")==null) return; var g=new GameObject("giver"); DontDestroyOnLoad(g); g.AddComponent<Giver>(); }
    sealed class Giver : MonoBehaviour
    {
        float next;
        void Update()
        {
            if(Time.frameCount%20!=0) return; var h=FindAnyObjectByType<HamletServer>(); if(!h) return;
            if(System.IO.File.Exists(Dir+"give"))
            {
                // Who, what and how much.
                var want=System.IO.File.ReadAllText(Dir+"give").Split(' '); System.IO.File.Delete(Dir+"give");
                object Of(object o,string k)=>o.GetType().GetProperty(k,F)?.GetValue(o) ?? o.GetType().GetField(k,F).GetValue(o);
                foreach(var v in FindObjectsByType<Visitor>(FindObjectsSortMode.None)) if((string)Of(v,"Id")==want[0])
                {
                    var bag=Of(Of(v,"Fighter"),"Bag"); bag.GetType().GetMethod("Add",F).Invoke(bag,new object[]{System.Enum.Parse<Item>(want[1]),int.Parse(want[2])}); Debug.Log("TOUR given "+string.Join(" ",want));
                }
            }
            if(System.IO.File.Exists(Dir+"again"))
            {
                // Another day for him, so that a wanted kind of errand comes.
                var who=System.IO.File.ReadAllText(Dir+"again"); System.IO.File.Delete(Dir+"again");
                foreach(var v in FindObjectsByType<Visitor>(FindObjectsSortMode.None)) if((string)typeof(Visitor).GetProperty("Id",F)?.GetValue(v)==who || (string)typeof(Visitor).GetField("Id",F)?.GetValue(v)==who)
                    foreach(var home in new[]{"Scribe","Quarter"})
                    {
                        var ties=typeof(Visitor).GetField("Ties",F)?.GetValue(v) ?? typeof(Visitor).GetProperty("Ties",F).GetValue(v);
                        var r=(Regard)typeof(HamletServer).GetMethod("RegardOf",F,null,new[]{typeof(Ties),typeof(string)},null).Invoke(h,new object[]{ties,home}); r.served=0; r.done++;
                    }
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
    [RuntimeInitializeOnLoadMethod] static void Go() { if(Arg("-campguest")==null) return; var g=new GameObject("campnet"); DontDestroyOnLoad(g); g.AddComponent<CampNetTemp>(); }
    HamletServer host; PlayerView view; int n;
    IEnumerator Shot(string s) { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/cn-"+n+"-"+s+".png"); yield return null; yield return null; }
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
    Neighbour Who2(string c)=>host.folk.FirstOrDefault(x=>x.called==c);
    IEnumerator Start()
    {
        n=int.Parse(Arg("-campguest")); Application.runInBackground=true; InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        if(Keyboard.current==null) InputSystem.AddDevice<Keyboard>(); InputSystem.EnableDevice(Keyboard.current);
        yield return Until("on the server",()=>{ var h=FindAnyObjectByType<HamletServer>(); return h && h.Visiting && h.family[0].State!=null; },40);
        host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>(); yield return Until("both here",()=>Link.Current.People==2,30); StartCoroutine(Hear());
        yield return new WaitForSeconds(1);
        // One goes to the scribe for a letter, the other to the master of stores.
        var man=Who(n==1?"Іван Виговський":"Іван Чорнота"); var home=host.HomeOf(man); var office=home.Rule.id;
        yield return Walk(man.transform.position+(n==1?man.transform.forward*1.7f:man.transform.right*1.5f-man.transform.forward*.3f),.25f,90);
        yield return Both("near",90); yield return new WaitForSeconds(1); Debug.Log("TOUR sees "+State(host)); view.yaw=n==1?20:200; view.pitch=16; yield return new WaitForSeconds(1); yield return Shot("1-leader");
        for(int i=0;i<20;i++)
        {
            host.Speak(HamletServer.Owner,Parley.Talk,man); yield return Until("an errand",()=>host.OfferOf(home)!=null,5); var o=host.OfferOf(home); if(o==null) break;
            Debug.Log($"TOUR asked {o.kind} {o.target} {o.need} for {o.reward} until {o.until-host.Seconds:0}");
            if(n==2?o.kind==QuestKind.Goods:o.target is "Микита" or "Лука" || i==2) break;
            host.Speak(HamletServer.Owner,Parley.Decline,man); yield return Until("refused",()=>host.OfferOf(home)==null,4); System.IO.File.WriteAllText(Dir+"again","h"+n); yield return new WaitForSeconds(.7f);
        }
        yield return Tap(Key.E); yield return new WaitForSeconds(1.2f); yield return Shot("2-panel"); Debug.Log("TOUR window "+view.hud.Busy); if(view.hud.Busy) yield return Tap(Key.Escape);
        host.Speak(HamletServer.Owner,Parley.Accept,man); yield return Until("taken",()=>host.ChargeOf(home)!=null,5); var q=host.ChargeOf(home); int coins=host.Bag[Item.Coin]; float before=host.OpinionOf(home);
        yield return Tap(Key.J); yield return new WaitForSeconds(1.2f); yield return Shot("3-journal"); yield return Tap(Key.Escape);
        if(n==2)
        {
            System.IO.File.WriteAllText(Dir+"give","h2 "+q.target+" "+(q.need-1)); yield return Until("things",()=>host.Bag[System.Enum.Parse<Item>(q.target)]>=q.need-1,6);
            host.Speak(HamletServer.Owner,Parley.Account,man); yield return Until("a part is here",()=>host.ChargeOf(home)?.have==q.need-1,5); Debug.Log("TOUR told "+host.Notice);
            System.IO.File.WriteAllText(Dir+"give","h2 "+q.target+" 2"); yield return Until("the rest",()=>host.Bag[System.Enum.Parse<Item>(q.target)]>=2,6);
        }
        else
        {
            var to=Who2(q.target); var goal=to?to.transform.position+to.transform.right*1.3f:q.at; Debug.Log("TOUR letter for "+q.target+" at "+goal);
            yield return Walk(goal,.4f,120); yield return Until("handed over",()=>host.ChargeOf(home)?.have==1,8); view.pitch=16; yield return new WaitForSeconds(.5f); yield return Shot("4-letter");
            man=Who("Іван Виговський"); yield return Walk(man.transform.position+man.transform.forward*1.7f,.25f,120);
        }
        host.Speak(HamletServer.Owner,Parley.Account,man); yield return Until("thanked",()=>host.ChargeOf(home)==null && host.Bag[Item.Coin]>coins,6);
        Debug.Log($"TOUR paid {host.Bag[Item.Coin]-coins} of {q.reward} opinion {before:0.0} to {host.OpinionOf(home):0.0} army {host.ArmyTrust:0.0}"); yield return Shot("5-thanks");
        yield return Both("dealt",240);
        if(n==1) System.IO.File.WriteAllText(Dir+"hour","20.2"); yield return Until("evening",()=>(host.Seconds/3600+8)%24>20,10);
        var seats=host.sites.Where(s=>s && s.kind==SiteKind.Seat && s.Lot==-3).OrderBy(s=>Vector3.Distance(s.transform.position,new Vector3(-4,0,-73))).ToArray();
        yield return Walk(seats[n-1].access.position,.3f,60); yield return Until("near a seat",()=>host.Nearby()==seats[n-1].transform,3); yield return Tap(Key.E); yield return Until("sits",()=>host.Hero.Seat,4);
        view.yaw=n==1?215:320; view.pitch=20; yield return new WaitForSeconds(3); yield return Shot("6-fire"); Debug.Log("TOUR sees "+State(host));
        yield return Both("sat",60); yield return Both("end",30);
        Debug.Log("TOUR done"); Application.Quit();
    }
}
