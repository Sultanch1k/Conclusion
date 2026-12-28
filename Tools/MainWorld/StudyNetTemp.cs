// Temporary check of guests who learn and their relatives who read on a dedicated server. CHECK COPY only: copy to Assets/TourTemp, build, run with -studyguest N -join 127.0.0.1.
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Conclusion.World;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public class StudyNetTemp : MonoBehaviour
{
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
    static string Arg(string k) { var a=System.Environment.GetCommandLineArgs(); int i=System.Array.IndexOf(a,k); return i<0?null:i+1<a.Length?a[i+1]:""; }
    const string Dir="D:/CONCLUSION/Checks/SaveRun-studynet/";
    // On the server: a chest full of materials and buildings that are ready at once, when a player asks.
    [RuntimeInitializeOnLoadMethod] static void Watch() { if(Arg("-studycheck")==null || Arg("-server")==null) return; var g=new GameObject("giver"); DontDestroyOnLoad(g); g.AddComponent<Giver>(); }
    sealed class Giver : MonoBehaviour
    {
        void Update()
        {
            if(Time.frameCount%20!=0) return; var h=FindAnyObjectByType<HamletServer>();
            if(System.IO.File.Exists(Dir+"give"))
            {
                System.IO.File.Delete(Dir+"give"); var e=h.Estates.Last(); var s=e.GetType().GetProperty("Store",F)?.GetValue(e) ?? e.GetType().GetField("Store",F).GetValue(e);
                foreach(var (i,n) in new[]{(Item.Wood,100),(Item.Stone,80),(Item.Board,60),(Item.Leather,4),(Item.Ingot,2),(Item.Hide,2)}) typeof(Stock).GetMethod("Add",F).Invoke(s,new object[]{i,n}); Debug.Log("TOUR given");
            }
            if(System.IO.File.Exists(Dir+"coins"))
            {
                System.IO.File.Delete(Dir+"coins"); object Of(object o,string k)=>o.GetType().GetProperty(k,F)?.GetValue(o) ?? o.GetType().GetField(k,F).GetValue(o); int all=0;
                foreach(var v in FindObjectsByType<Visitor>(FindObjectsSortMode.None)) { all++; typeof(Stock).GetMethod("Add",F).Invoke(Of(Of(v,"Fighter"),"Bag"),new object[]{Item.Coin,400}); } Debug.Log("TOUR coins to "+all);
            }
            if(System.IO.File.Exists(Dir+"deed"))
            {
                System.IO.File.Delete(Dir+"deed"); object Of(object o,string k)=>o.GetType().GetProperty(k,F)?.GetValue(o) ?? o.GetType().GetField(k,F).GetValue(o);
                var deed=typeof(HamletServer).GetMethod("Deed",F,null,new[]{typeof(Fighter),typeof(Course),typeof(int)},null);
                foreach(var v in FindObjectsByType<Visitor>(FindObjectsSortMode.None)) foreach(var c in new[]{Course.Supply,Course.Diplomacy}) deed.Invoke(h,new object[]{Of(v,"Fighter"),c,60}); Debug.Log("TOUR deeds");
            }
            if(System.IO.File.Exists(Dir+"hours")) { double t=double.Parse(System.IO.File.ReadAllText(Dir+"hours")); System.IO.File.Delete(Dir+"hours"); typeof(HamletServer).GetMethod("Advance",F).Invoke(h,new object[]{t*3600}); Debug.Log("TOUR hours "+t); }
        }
    }
    [RuntimeInitializeOnLoadMethod] static void Go() { if(Arg("-studyguest")==null) return; var g=new GameObject("studynet"); DontDestroyOnLoad(g); g.AddComponent<StudyNetTemp>(); }
    HamletServer host; PlayerView view; int n;
    IEnumerator Shot(string s) { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/sn-"+n+"-"+s+".png"); yield return null; yield return null; }
    IEnumerator Until(string what,System.Func<bool> f,float t) { for(float e=Time.realtimeSinceStartup+t;!f() && Time.realtimeSinceStartup<e;) yield return null; Debug.Log("TOUR "+(f()?"ok ":"TIMEOUT ")+what); }
    void Press(params Key[] k) => InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(k));
    IEnumerator Tap(Key k) { Press(k); yield return null; yield return null; Press(); yield return null; }
    IEnumerator Walk(Vector3 at,float near,float limit)
    {
        var path=new UnityEngine.AI.NavMeshPath(); UnityEngine.AI.NavMesh.SamplePosition(at,out var goal,3,-1); UnityEngine.AI.NavMesh.SamplePosition(host.player.transform.position,out var from,3,-1);
        UnityEngine.AI.NavMesh.CalculatePath(from.position,goal.position,-1,path); int k=0;
        for(float e=Time.time+limit;Time.time<e && k<path.corners.Length;)
        {
            var to=path.corners[k]-host.player.transform.position; to.y=0;
            if(to.magnitude<(k==path.corners.Length-1?near:.3f)) { k++; continue; }
            view.yaw=Mathf.Atan2(to.x,to.z)*Mathf.Rad2Deg; Press(Key.W); yield return null;
        }
        Press(); yield return new WaitForSeconds(.3f); Debug.Log("TOUR walked to "+host.player.transform.position+" wanted "+at+" path "+path.status);
    }
    Building Of(string id)=>host.Buildings.LastOrDefault(b=>b.Lot==0 && b.Rule.id==id);
    IEnumerator Make(string id,Vector3 at,float turn) { Debug.Log("TOUR make "+id+" "+(host.Build(HamletServer.Owner,id,at,turn)??"asked")); yield return Until("stands "+id,()=>Of(id),4); }
    IEnumerator Hours(double t) { System.IO.File.WriteAllText(Dir+"hours",t.ToString()); yield return new WaitForSeconds(2.5f); }
    IEnumerator Hear() { string last=null; for(;;) { if(host.Notice!=last) { last=host.Notice; Debug.Log("TOUR told "+last); } yield return null; } }
    IEnumerator Start()
    {
        n=int.Parse(Arg("-studyguest")); Application.runInBackground=true; InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        if(Keyboard.current==null) InputSystem.AddDevice<Keyboard>(); InputSystem.EnableDevice(Keyboard.current);
        yield return Until("on the server",()=>{ var h=FindAnyObjectByType<HamletServer>(); return h && h.Visiting && h.family[0].State!=null; },40);
        host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>(); yield return Until("both",()=>Link.Current.People==2,30); StartCoroutine(Hear());
        yield return new WaitForSeconds(1);
        Debug.Log("TOUR old beds "+host.sites.Count(s=>s && s.kind==SiteKind.Bed)+" houses "+House.All.Count);
        var mid=new Vector3(host.land.lots[0].at.x,0,host.land.lots[0].at.y); var course=n==1?Course.Supply:Course.Diplomacy;
        if(n==1) System.IO.File.WriteAllText(Dir+"coins",""); yield return Until("coins",()=>host.Bag[Item.Coin]>=400,8);
        yield return Walk(host.office.access.position+Vector3.right*(n==1?.4f:-.4f),.2f,90); yield return Until("near the clerk",()=>host.AtOffice,4); int coins=host.Bag[Item.Coin], room=host.Bag.Capacity;
        yield return Tap(Key.E); yield return new WaitForSeconds(1); Debug.Log("TOUR shown "+view.hud.Shown); yield return Shot("1-window");
        host.Attend(HamletServer.Owner,Lecture.Enrol,(int)course); yield return Until("enrolled",()=>host.Studying==course,5); host.Attend(HamletServer.Owner,Lecture.Heard); yield return Until("heard",()=>host.HeardLesson,5); Debug.Log($"TOUR paid {coins-host.Bag[Item.Coin]} learned {host.Learned:0.00}");
        System.IO.File.WriteAllText(Dir+"heard"+n,""); yield return Until("both heard",()=>System.IO.File.Exists(Dir+"heard1") && System.IO.File.Exists(Dir+"heard2"),60);
        if(n==1) System.IO.File.WriteAllText(Dir+"deed",""); yield return Until("ready",()=>host.ReadyForExam,8); yield return new WaitForSeconds(.5f); yield return Shot("2-ready");
        host.Attend(HamletServer.Owner,Lecture.Sit); yield return Until("exam",()=>host.Exam.number!=0,5); yield return new WaitForSeconds(.4f); yield return Shot("3-exam");
        if(n==2) { yield return Tap(Key.Escape); yield return new WaitForSeconds(.4f); if(view.hud.Busy) yield return Tap(Key.Escape); yield return Walk(host.office.access.position+Vector3.back*9+Vector3.left*2,.5f,12); yield return Until("the exam is broken off",()=>host.Exam.number==0,6); Debug.Log($"TOUR after leaving {host.Studying} known {host.Learned:0.00} heard {host.HeardLesson}"); }
        else
        {
            for(int i=0;i<5;i++) { var q=ExamPaper.Of(course,host.Exam.number,5)[i]; host.Attend(HamletServer.Owner,Lecture.Answer,ExamPaper.Reply(i,System.Array.IndexOf(q.order,0))); int want=i+1; yield return Until("answer "+want,()=>host.Exam.at==want || host.Exam.number==0,5); }
            yield return Until("certificate",()=>host.Passed(course),5); yield return new WaitForSeconds(.6f); yield return Shot("4-after"); Debug.Log($"TOUR bag {room} -> {host.Bag.Capacity} day {host.PassedOn(course)}");
            if(view.hud.Busy) yield return Tap(Key.Escape); yield return new WaitForSeconds(.4f);
            yield return Walk(mid,1,120); yield return Tap(Key.E); yield return new WaitForSeconds(.6f); yield return Tap(Key.E); yield return Until("settled",()=>host.Settled,6);
            System.IO.File.WriteAllText(Dir+"give",""); yield return Until("materials",()=>host.Store[Item.Wood]>=100,5);
            var r=host.Household[0]; Debug.Log("TOUR kin "+r.Name+" "+host.StateOf(r)+" at "+r.transform.position+" book "+(host.GiveBook(HamletServer.Owner,r,Skill.Farming)??"asked")); yield return new WaitForSeconds(1.5f); Debug.Log("TOUR without a bench coins "+host.Bag[Item.Coin]+" learns "+r.Learns);
            var rule=host.farm.build.list.First(b=>b.id=="House"); string no="none"; Vector3 at=default;
            for(int i=0;i<121 && no!=null;i++) { at=mid+new Vector3(i%11*1.5f-7.5f,0,i/11*1.5f-7.5f); no=host.CheckPlace(rule,at,0); }
            yield return Make("House",at,0); yield return Hours(5); yield return Hours(6); yield return Until("the house is ready",()=>Of("House") && Of("House").Ready && Of("House").House && House.All.Contains(Of("House").House),8);
            var home=Of("House").House; Vector3 At(float x,float z)=>home.transform.TransformPoint(new Vector3(x,0,z)); yield return Walk(At(0,-5),.4f,40); yield return Walk(At(0,-.6f),.3f,20);
            yield return Make("Table",At(-.2f,2),0); yield return Make("Seat",At(-.2f,1.2f),0); yield return Hours(1); yield return Until("bench ready",()=>Of("Seat") && Of("Seat").Ready,6);
            yield return Walk(r.transform.position,2,60); int had=host.Bag[Item.Coin]; Debug.Log("TOUR book "+(host.GiveBook(HamletServer.Owner,r,Skill.Farming)??"asked")); yield return Until("he has a book",()=>r.Learns==Skill.Farming,5); Debug.Log("TOUR price "+(had-host.Bag[Item.Coin]));
            var pose=r.GetComponent<VillagerPose>(); yield return Until("reads",()=>pose.Current==VillagerPose.Motion.Read,80); Debug.Log("TOUR state "+host.StateOf(r)+" share "+host.ReadShare(r)); System.IO.File.WriteAllText(Dir+"reads","");
            yield return Walk(At(.9f,-.6f),.3f,60); view.yaw=335; view.pitch=22; yield return new WaitForSeconds(2); yield return Shot("5-reads"); yield return Until("the other has seen",()=>System.IO.File.Exists(Dir+"seen"),100);
            for(int i=0;i<30 && r.Learns!=null;i++) { yield return Hours(.5); yield return new WaitForSeconds(4); } Debug.Log("TOUR book is read "+(r.Learns==null)); Debug.Log("TOUR level "+host.LevelOf(r,Skill.Farming)+" state "+host.StateOf(r)); yield return new WaitForSeconds(2);
        }
        if(n==2)
        {
            yield return Until("the other's kin reads",()=>System.IO.File.Exists(Dir+"reads"),330); yield return Walk(Of("House").House.transform.TransformPoint(new Vector3(-1.2f,0,-.8f)),.4f,120); view.yaw=20; view.pitch=22; yield return new WaitForSeconds(2); yield return Shot("5-sees");
            foreach(var p in FindObjectsByType<VillagerPose>(FindObjectsSortMode.None)) if(p.Current==VillagerPose.Motion.Read) Debug.Log("TOUR sees a reader "+p.name+" "+p.transform.position+" book "+p.GetComponentsInChildren<Transform>().Count(t=>t.name=="Pages")); System.IO.File.WriteAllText(Dir+"seen","");
        }
        Debug.Log("TOUR done"); Application.Quit();
    }
}
