// Temporary check of two countries on a dedicated server. CHECK COPY only: copy to Assets/TourTemp, build, run with -sideguest N -join 127.0.0.1.
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Conclusion.World;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public class SideNetTemp : MonoBehaviour
{
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
    static string Arg(string k) { var a=System.Environment.GetCommandLineArgs(); int i=System.Array.IndexOf(a,k); return i<0?null:i+1<a.Length?a[i+1]:""; }
    const string Dir="D:/CONCLUSION/Checks/SaveRun-sidenet/";
    static string State(HamletServer h)=>((h.Seconds/3600+8)%24).ToString("0.00")+" "+string.Join(", ",h.folk.Select(n=>n.called+" "+(n.At?n.At.name:"-")+" "+n.transform.position.x.ToString("0.0")+"/"+n.transform.position.z.ToString("0.0")));
    [RuntimeInitializeOnLoadMethod] static void Watch() { if(Arg("-sidecheck")==null || Arg("-server")==null) return; var g=new GameObject("giver"); DontDestroyOnLoad(g); g.AddComponent<Giver>(); }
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
                    if(w[0]=="give") { var bag=Of(Of(v,"Fighter"),"Bag"); bag.GetType().GetMethod("Add",F).Invoke(bag,new object[]{System.Enum.Parse<Item>(w[2]),int.Parse(w[3])}); }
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
    [RuntimeInitializeOnLoadMethod] static void Go() { if(Arg("-sideguest")==null) return; var g=new GameObject("sidenet"); DontDestroyOnLoad(g); g.AddComponent<SideNetTemp>(); }
    HamletServer host; PlayerView view; int n;
    IEnumerator Shot(string s) { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/sn-"+n+"-"+s+".png"); yield return null; yield return null; }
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
    static float Clock(HamletServer h)=>(float)((h.Seconds/3600+8)%24);
    float Coins=>host.Bag[Item.Coin];
    IEnumerator Beside(string who,float side) { var m=Who(who).transform; yield return Walk(m.position+m.forward*1.75f+m.right*side,.25f,120); }
    IEnumerator Start()
    {
        n=int.Parse(Arg("-sideguest")); Application.runInBackground=true; InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        if(Keyboard.current==null) InputSystem.AddDevice<Keyboard>(); InputSystem.EnableDevice(Keyboard.current);
        yield return Until("on the server",()=>{ var h=FindAnyObjectByType<HamletServer>(); return h && h.Visiting && h.family[0].State!=null; },40);
        host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>(); yield return Until("both here",()=>Link.Current.People==2,30); StartCoroutine(Hear());
        yield return new WaitForSeconds(1);
        const string Me=HamletServer.Owner; var stall=host.Houses.First(h=>h.Rule.id=="Stall"); var reeve=host.Houses.First(h=>h.Rule.id=="Reeve"); var castle=host.Houses.First(h=>h.Rule.id=="Castle");
        var seat=host.RankOf(reeve); RankNews News()=>host.NewsOf(seat);
        Debug.Log($"TOUR side {host.MySide} at {host.player.transform.position:F1} toll {host.Toll(stall)} hour {Clock(host):0.0} choosing {host.Choosing}");
        yield return Shot("1-arrived");
        if(n==1)
        {
            // Her land is on this side of the river.
            var l=host.land.lots[5]; yield return Walk(new Vector3(l.at.x,0,l.at.y),.5f,120);
            Debug.Log("TOUR offered "+host.Offered+" "+host.Settle(Me)); yield return Until("settled",()=>host.MyLot==5,6); yield return Until("kin",()=>host.family.Count(r=>r.gameObject.activeSelf && r.Lot==5)==2,8);
            yield return new WaitForSeconds(1); yield return Shot("2-land"); Debug.Log("TOUR told "+host.Notice);
            yield return Beside("Сидір",0);
        }
        else
        {
            var l=host.land.lots[3]; yield return Walk(new Vector3(l.at.x,0,l.at.y),.5f,120); Debug.Log("TOUR offered "+host.Offered+" "+host.Settle(Me)); yield return Until("settled",()=>host.MyLot==3,6);
            yield return new WaitForSeconds(1); yield return Shot("2-land");
            yield return Walk(host.square.position,1,200);
            yield return Beside("Томаш",.2f);
        }
        Debug.Log($"TOUR in town {host.player.transform.position:F1}"); yield return Both("near",240);
        if(n==2) yield return Shot("3-stall");
        if(n==2)
        {
            // Two hides of leather and a basket: the gate has its part both times.
            Wish("give h2 Leather 2"); Wish("give h2 Coin 200"); yield return Until("given",()=>host.Bag[Item.Leather]==2 && Coins>=200,6);
            float had=Coins; int w=System.Array.FindIndex(stall.Rule.wants,x=>x.item==Item.Leather), s=System.Array.FindIndex(stall.Rule.services,x=>x.id=="Basket"); int want=host.EarnedFor(stall,stall.Rule.wants[w],2), price=host.PriceOf(stall,stall.Rule.services[s]);
            host.Speak(Me,Parley.Give,Who("Томаш"),w,2); yield return Until("sold",()=>Coins>had,5); Debug.Log($"TOUR earned {Coins-had} shown {want}"); had=Coins;
            host.Speak(Me,Parley.Serve,Who("Томаш"),s); yield return Until("bought",()=>Coins<had,5); Debug.Log($"TOUR paid {had-Coins} shown {price} without the toll {stall.Rule.services[s].coins}");
        }
        yield return Both("traded",60);
        if(n==1)
        {
            Wish("paper h1 Trade"); Wish("regard h1 Reeve 74 9"); Wish("regard h1 Castle 65 0"); yield return Until("fit",()=>host.Unfit(seat)==null,8);
            host.Speak(Me,Parley.Plead,Who("Сидір")); yield return Until("asked",()=>News().answer>0,5); Wish("pass 3700");
        }
        yield return Until("a new councillor",()=>News().player,30); Debug.Log("TOUR councillor "+News().name+" mine "+News().mine); yield return Both("named",30);
        if(n==1) { int free=host.Choices(seat).IndexOf(HamletServer.Free); Debug.Log("TOUR choices "+string.Join(",",host.Choices(seat))); host.Speak(Me,Parley.Decree,Who("Сидір"),free); }
        yield return Until("no toll today",()=>host.TollNow==0,12); Debug.Log($"TOUR toll {host.Toll(stall)} "+host.Notice); yield return Both("free",30);
        // The first day of the market.
        // Ten in the morning of the next Tuesday or Saturday.
        if(n==1) Wish("pass "+(((host.Seconds<86400+5400?1:5)*86400+7200)-host.Seconds).ToString("0",System.Globalization.CultureInfo.InvariantCulture));
        yield return Until("market day",()=>host.Fair,20); yield return Both("fair",20);
        yield return Until("the traders are here",()=>Who("Панас").isActiveAndEnabled && Who("Панас").At && FindAnyObjectByType<Fairground>().Open,170);
        yield return Walk(host.square.position+new Vector3(n==1?-1.2f:1.2f,0,-5),.4f,40); view.yaw=0; view.pitch=18; yield return new WaitForSeconds(2.5f); yield return Shot("4-fair");
        Debug.Log($"TOUR fair {host.Fair} hour {Clock(host):0.0} "+string.Join(", ",host.folk.Skip(17).Select(x=>x.called+" "+(!x.isActiveAndEnabled?"away":(x.At?x.At.name:"-")+" "+x.transform.position.x.ToString("0.0")+"/"+x.transform.position.z.ToString("0.0")))));
        yield return Both("market",60);
        if(n==2)
        {
            Wish("regard h2 Castle 70 0"); var pan=Who("Павло Загорський"); yield return Beside("Павло Загорський",0); yield return new WaitForSeconds(.5f);
            int oath=System.Array.FindIndex(castle.Rule.services,x=>x.id=="Oath"); yield return Until("trusted",()=>host.OpinionOf(castle)>=70,6);
            host.Speak(Me,Parley.Serve,pan,oath); yield return Until("sworn",()=>host.MySide==Side.Crown,6); Debug.Log($"TOUR side {host.MySide} lot {host.MyLot} told {host.Notice}"); yield return Shot("5-oath");
        }
        yield return Both("sworn",120);
        Debug.Log("TOUR titles "+string.Join(",",host.Company.Select(c=>c.name+"="+host.TitleOf(c.slot)))); yield return Tap(Key.N); yield return new WaitForSeconds(1); yield return Shot("6-map"); yield return Tap(Key.Escape);
        yield return Both("end",60);
        Debug.Log("TOUR done"); Application.Quit();
    }
}
