// Temporary check of a guest's own house on a dedicated server. CHECK COPY only: copy to Assets/TourTemp, build, run with -houseguest N -join 127.0.0.1.
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Conclusion.World;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public class HouseNetTemp : MonoBehaviour
{
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
    static string Arg(string k) { var a=System.Environment.GetCommandLineArgs(); int i=System.Array.IndexOf(a,k); return i<0?null:i+1<a.Length?a[i+1]:""; }
    const string Dir="D:/CONCLUSION/Checks/SaveRun-housenet/";
    // On the server: a chest full of materials and buildings that are ready at once, when a player asks.
    [RuntimeInitializeOnLoadMethod] static void Watch() { if(Arg("-housecheck")==null || Arg("-server")==null) return; var g=new GameObject("giver"); DontDestroyOnLoad(g); g.AddComponent<Giver>(); }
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
            if(System.IO.File.Exists(Dir+"hours")) { double t=double.Parse(System.IO.File.ReadAllText(Dir+"hours")); System.IO.File.Delete(Dir+"hours"); typeof(HamletServer).GetMethod("Advance",F).Invoke(h,new object[]{t*3600}); Debug.Log("TOUR hours "+t); }
        }
    }
    [RuntimeInitializeOnLoadMethod] static void Go() { if(Arg("-houseguest")==null) return; var g=new GameObject("housenet"); DontDestroyOnLoad(g); g.AddComponent<HouseNetTemp>(); }
    HamletServer host; PlayerView view; int n;
    IEnumerator Shot(string s) { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/hn-"+n+"-"+s+".png"); yield return null; yield return null; }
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
        n=int.Parse(Arg("-houseguest")); Application.runInBackground=true; InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        if(Keyboard.current==null) InputSystem.AddDevice<Keyboard>(); InputSystem.EnableDevice(Keyboard.current);
        yield return Until("on the server",()=>{ var h=FindAnyObjectByType<HamletServer>(); return h && h.Visiting && h.family[0].State!=null; },40);
        host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>(); yield return Until("both",()=>Link.Current.People==2,30); StartCoroutine(Hear());
        yield return new WaitForSeconds(1);
        Debug.Log("TOUR old beds "+host.sites.Count(s=>s && s.kind==SiteKind.Bed)+" houses "+House.All.Count);
        var mid=new Vector3(host.land.lots[0].at.x,0,host.land.lots[0].at.y);
        if(n==1)
        {
            yield return Walk(mid,1,90); yield return Tap(Key.E); yield return new WaitForSeconds(.6f); yield return Tap(Key.E); yield return Until("settled",()=>host.Settled,6);
            System.IO.File.WriteAllText(Dir+"give",""); yield return Until("materials",()=>host.Store[Item.Wood]>=100,5);
            var rule=host.farm.build.list.First(b=>b.id=="House"); string no="none"; Vector3 at=default;
            for(int i=0;i<121 && no!=null;i++) { at=mid+new Vector3(i%11*1.5f-7.5f,0,i/11*1.5f-7.5f); no=host.CheckPlace(rule,at,0); }
            Debug.Log("TOUR place "+at+" "+no); yield return Make("House",at,0); view.pitch=20; view.distance=9; view.yaw=0; yield return Hours(5); yield return Shot("1-half"); yield return Hours(6);
            yield return Until("the house is ready",()=>Of("House") && Of("House").Ready && Of("House").House && House.All.Contains(Of("House").House),8);
            var home=Of("House").House; Vector3 At(float x,float z)=>home.transform.TransformPoint(new Vector3(x,0,z));
            yield return Walk(At(0,-5),.4f,40); view.yaw=0; view.pitch=16; yield return new WaitForSeconds(1); yield return Shot("2-door"); yield return Walk(At(0,-.6f),.3f,20); Debug.Log("TOUR within "+(House.Within==home));
            yield return Make("Table",At(-.2f,2),0); yield return Make("Seat",At(-.2f,1.2f),0); yield return Make("Bed",At(2.6f,1.9f),0); yield return Make("Rug",At(0,-.6f),0); yield return Make("Candle",At(1.2f,-2.2f),180); yield return Hours(1);
            yield return Until("furniture ready",()=>Of("Candle") && Of("Candle").Ready && Of("Rug").Ready,6); Debug.Log("TOUR comfort "+host.Comfort(host.MyLot));
            var chair=Of("Seat"); yield return Walk(chair.Site.access.position,.3f,15); yield return Until("near the bench",()=>host.Nearby()==chair.transform,3); yield return Tap(Key.E); yield return Until("sits",()=>host.Hero.Seat==chair.Site,4); view.yaw=145; view.pitch=20; yield return new WaitForSeconds(3); yield return Shot("3-sits");
            System.IO.File.WriteAllText(Dir+"seated",""); yield return new WaitForSeconds(7); Debug.Log($"TOUR fresh {host.Hero.Fresh:0} gain {host.Hero.FreshGain:0.00} full {host.Hero.Full:0}"); yield return Until("the other has come",()=>System.IO.File.Exists(Dir+"seen"),40);
            Press(Key.S); yield return new WaitForSeconds(.4f); Press(); yield return new WaitForSeconds(.8f); Debug.Log("TOUR stood up "+!host.Hero.Seat);
            Debug.Log("TOUR shift "+(host.Shift(HamletServer.Owner,Of("Bed"),At(-2.6f,-1.9f),180)??"asked")); yield return Until("the bed has moved",()=>Vector3.Distance(Of("Bed").transform.position,At(-2.6f,-1.9f))<.5f,4); view.yaw=0; view.pitch=20; yield return Walk(At(0,0),.3f,10); view.yaw=0; yield return new WaitForSeconds(1); yield return Shot("4-moved");
            System.IO.File.WriteAllText(Dir+"moved","");
            yield return Walk(Of("Bed").Site.access.position,.3f,10); yield return Tap(Key.E); yield return Until("lies",()=>host.Hero.Seat && host.Hero.Seat.kind==SiteKind.Bed,4); yield return new WaitForSeconds(2); yield return Shot("5-lies"); yield return new WaitForSeconds(5);
        }
        else
        {
            yield return Until("the first one sits",()=>System.IO.File.Exists(Dir+"seated"),200);
            var home=Of("House").House; yield return Walk(home.transform.TransformPoint(new Vector3(.8f,0,-.2f)),.4f,90); view.yaw=330; view.pitch=20; yield return new WaitForSeconds(1.5f); yield return Shot("1-sees");
            foreach(var c in host.Company) Debug.Log("TOUR company "+c.name+" "+c.who.GetComponent<VillagerPose>().Current+" figure "+c.who.GetComponent<VillagerPose>().figure.position);
            System.IO.File.WriteAllText(Dir+"seen",""); yield return Until("moved",()=>System.IO.File.Exists(Dir+"moved"),40); yield return new WaitForSeconds(5); view.yaw=210; yield return new WaitForSeconds(1); yield return Shot("2-sees-bed");
            foreach(var c in host.Company) Debug.Log("TOUR company "+c.name+" "+c.who.GetComponent<VillagerPose>().Current);
        }
        Debug.Log("TOUR done"); Application.Quit();
    }
}
