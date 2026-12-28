// Temporary check of service in the army on a dedicated server. CHECK COPY only: copy to Assets/TourTemp, build, run with -rankguest N -join 127.0.0.1.
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Conclusion.World;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public class RankNetTemp : MonoBehaviour
{
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
    static string Arg(string k) { var a=System.Environment.GetCommandLineArgs(); int i=System.Array.IndexOf(a,k); return i<0?null:i+1<a.Length?a[i+1]:""; }
    const string Dir="D:/CONCLUSION/Checks/SaveRun-ranknet/";
    static string State(HamletServer h)=>((h.Seconds/3600+8)%24).ToString("0.00")+" "+string.Join(", ",h.folk.Select(n=>n.called+" "+(n.At?n.At.name:"-")+" "+n.transform.position.x.ToString("0.0")+"/"+n.transform.position.z.ToString("0.0")));
    [RuntimeInitializeOnLoadMethod] static void Watch() { if(Arg("-rankcheck")==null || Arg("-server")==null) return; var g=new GameObject("giver"); DontDestroyOnLoad(g); g.AddComponent<Giver>(); }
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
            // One wish in a line: paper h1 Diplomacy | regard h1 Scribe 74 9 | finish h2 | pass 3700
            foreach(var file in System.IO.Directory.GetFiles(Dir,"wish*"))
            {
                var w=System.IO.File.ReadAllText(file).Split(' '); System.IO.File.Delete(file);
                object Of(object o,string k)=>o.GetType().GetProperty(k,F)?.GetValue(o) ?? o.GetType().GetField(k,F).GetValue(o);
                Debug.Log("TOUR wish "+string.Join(" ",w));
                if(w[0]=="pass") { for(double left=double.Parse(w[1]);left>0;left-=300) typeof(HamletServer).GetMethod("Advance",F).Invoke(h,new object[]{System.Math.Min(300,left)}); continue; }
                foreach(var v in FindObjectsByType<Visitor>(FindObjectsSortMode.None)) if((string)Of(v,"Id")==w[1])
                {
                    if(w[0]=="paper") { var s=(StudyData)Of(v,"Study"); s.passed=new[]{w[2]}; s.days=new int[1]; typeof(HamletServer).GetProperty("StudyRevision").SetValue(h,h.StudyRevision+1); }
                    if(w[0]=="regard") { var r=(Regard)typeof(HamletServer).GetMethods(F).First(m=>m.Name=="RegardOf" && m.GetParameters()[0].ParameterType==typeof(Ties)).Invoke(h,new object[]{Of(v,"Ties"),w[2]}); r.opinion=float.Parse(w[3]); r.done=int.Parse(w[4]); }
                    if(w[0]=="finish") foreach(var q in (System.Collections.Generic.List<Quest>)Of(Of(v,"Errands"),"taken")) q.have=q.need;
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
    [RuntimeInitializeOnLoadMethod] static void Go() { if(Arg("-rankguest")==null) return; var g=new GameObject("ranknet"); DontDestroyOnLoad(g); g.AddComponent<RankNetTemp>(); }
    HamletServer host; PlayerView view; int n;
    IEnumerator Shot(string s) { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/rn-"+n+"-"+s+".png"); yield return null; yield return null; }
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
    int wishes; void Wish(string s) { var f=Dir+"note"+n+"-"+wishes; System.IO.File.WriteAllText(f,s); System.IO.File.Move(f,Dir+"wish"+n+"-"+wishes++); }
    IEnumerator Both(string s,float t) { Say(s); yield return Until("both "+s,()=>System.IO.File.Exists(Dir+s+1) && System.IO.File.Exists(Dir+s+2),t); }
    Neighbour Who(string c)=>host.folk.First(x=>x.called==c);
    Neighbour Who2(string c)=>host.folk.FirstOrDefault(x=>x.called==c);
    IEnumerator Start()
    {
        n=int.Parse(Arg("-rankguest")); Application.runInBackground=true; InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        if(Keyboard.current==null) InputSystem.AddDevice<Keyboard>(); InputSystem.EnableDevice(Keyboard.current);
        yield return Until("on the server",()=>{ var h=FindAnyObjectByType<HamletServer>(); return h && h.Visiting && h.family[0].State!=null; },40);
        host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>(); yield return Until("both here",()=>Link.Current.People==2,30); StartCoroutine(Hear());
        yield return new WaitForSeconds(1);
        const string Me=HamletServer.Owner; var man=Who("Іван Виговський"); var home=host.HomeOf(man); var k=host.RankOf(home); RankNews News()=>host.NewsOf(k);
        yield return Walk(man.transform.position+man.transform.forward*1.7f+man.transform.right*(n==1?-.5f:.6f),.25f,90);
        yield return Both("near",90); yield return Until("ranks are known",()=>host.Ranks.Length==3,5);
        Debug.Log("TOUR ranks "+string.Join(", ",host.Ranks.Select(r=>r.id+" "+r.name+" "+host.DecreeLine(System.Array.Find(host.farm.ranks.list,x=>x.id==r.id),r.pick))));
        if(n==1)
        {
            host.Speak(Me,Parley.Plead,man); yield return new WaitForSeconds(1.5f); Debug.Log("TOUR without a paper: "+host.Notice+" / "+host.Unfit(k)+" / asked "+(News().answer>=0));
            Wish("paper h1 Diplomacy"); Wish("regard h1 Scribe 74 9"); Wish("regard h1 Hetman 65 0"); yield return Until("fit",()=>host.Unfit(k)==null && host.MeritOf(k).ally>0,8); Debug.Log($"TOUR score {host.MeritOf(k).Total:0.0} against {News().rival:0.0}");
            host.Speak(Me,Parley.Plead,man); yield return Until("asked",()=>News().answer>0,5);
        }
        else yield return Until("somebody asks",()=>News().others==1,40);
        yield return Tap(Key.E); yield return new WaitForSeconds(1.2f); yield return Shot("1-panel"); Debug.Log("TOUR window "+view.hud.Busy); if(view.hud.Busy) yield return Tap(Key.Escape);
        yield return Both("asked",30); if(n==1) Wish("pass 3700");
        yield return Until("decided",()=>News().player,10); Debug.Log($"TOUR mine {News().mine} name {News().name} slot {News().slot} titles {string.Join(",",host.Company.Select(c=>c.name+"="+host.TitleOf(c.slot)))} words {(host.Ties.Regards.TryGetValue("Scribe",out var g)?g.verdict:"")}");
        yield return new WaitForSeconds(1.2f); var other=host.Company.First(c=>c.who).who; var to=other.position-host.player.transform.position; view.yaw=Mathf.Atan2(to.x,to.z)*Mathf.Rad2Deg; view.pitch=14; yield return new WaitForSeconds(1); yield return Shot("2-title"); Debug.Log("TOUR badge on the other "+host.WornBy(other)+" on me "+host.WornBy(host.player.transform));
        yield return Both("named",30);
        if(n==1) { host.Speak(Me,Parley.Decree,man,3); yield return Until("decreed",()=>News().chosen,5); } else yield return Until("heard the decree",()=>News().pick==host.Choices(k)[3],20);
        Debug.Log("TOUR decree "+host.DecreeLine(k,News().pick)+" / "+host.Notice); yield return Tap(Key.J); yield return new WaitForSeconds(1.2f); yield return Shot("3-journal"); yield return Tap(Key.Escape);
        yield return Both("decreed",30);
        if(n==1)
        {
            host.Speak(Me,Parley.Talk,man); yield return Until("an errand",()=>host.OfferOf(home)!=null,5); Debug.Log("TOUR errand "+host.OfferOf(home)?.target+" "+host.OfferOf(home)?.reward);
            yield return Tap(Key.E); yield return new WaitForSeconds(1.2f); yield return Shot("4-may-pass"); yield return Tap(Key.Escape);
            host.Speak(Me,Parley.PassOn,man); yield return Until("posted",()=>News().posted,5);
        }
        else yield return Until("heard of the errand",()=>News().posted,40);
        yield return Both("posted",60);
        if(n==2)
        {
            host.Speak(Me,Parley.Talk,man); yield return Until("it is offered",()=>host.OfferOf(home)?.Passed==true,5); Debug.Log("TOUR passed on "+host.OfferOf(home)?.target+" "+host.OfferOf(home)?.reward+" from "+host.OfferOf(home)?.from);
            yield return Tap(Key.E); yield return new WaitForSeconds(1.2f); yield return Shot("4-passed"); yield return Tap(Key.Escape);
            host.Speak(Me,Parley.Accept,man); yield return Until("taken",()=>host.ChargeOf(home)!=null,5); Wish("finish h2"); yield return Until("done",()=>host.ChargeOf(home)?.have>=host.ChargeOf(home)?.need,6);
            int had=host.Bag[Item.Coin]; host.Speak(Me,Parley.Account,man); yield return Until("paid",()=>host.Bag[Item.Coin]>had,5); Debug.Log("TOUR paid "+(host.Bag[Item.Coin]-had));
        }
        else { yield return Until("the day is served",()=>News().did,60); Debug.Log("TOUR told "+host.Notice); }
        yield return Both("served",60);
        if(n==1) { Wish("pass 86400"); yield return Until("wage",()=>host.Ties.Regards["Scribe"].owed>0,15); yield return Until("he is awake",()=>!man.Asleep,5); int had=host.Bag[Item.Coin]; yield return Walk(man.transform.position+man.transform.forward*1.7f,.25f,60); host.Speak(Me,Parley.Wage,man); yield return Until("wage in the purse",()=>host.Bag[Item.Coin]>had,6); Debug.Log($"TOUR wage {host.Bag[Item.Coin]-had} served {News().served} strikes {News().strikes} pick {News().pick}"); }
        yield return Both("end",90);
        Debug.Log("TOUR done"); Application.Quit();
    }
}
