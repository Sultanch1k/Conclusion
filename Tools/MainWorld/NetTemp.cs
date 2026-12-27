// Temporary check of several games at once. CHECK COPY only: copy to Assets/TourTemp, build, run with -nethost or -netguest N.
using System.Collections;
using System.Globalization;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Conclusion.World;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public class NetTemp : MonoBehaviour
{
    static string Arg(string k) { var a=System.Environment.GetCommandLineArgs(); int i=System.Array.IndexOf(a,k); return i<0?null:i+1<a.Length?a[i+1]:""; }
    [RuntimeInitializeOnLoadMethod] static void Go()
    {
        if(Arg("-nethost")==null && Arg("-netguest")==null) return;
        var g=new GameObject("nettour"); DontDestroyOnLoad(g); g.AddComponent<NetTemp>();
    }
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
    HamletServer host; PlayerView view; string me; float track, worst; Vector3[] last; int tick;
    void Find() { host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>(); last=null; }
    IEnumerator Shot(string n) { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/n-"+me+"-"+n+".png"); yield return null; yield return null; }
    void Press(params Key[] k) => InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(k));
    IEnumerator Walk(float t,params Key[] k) { for(float e=Time.time+t;Time.time<e;) { Press(k); yield return null; } Press(); yield return null; }
    static string N(float f)=>f.ToString("0.00",CultureInfo.InvariantCulture);
    // Everybody writes the same places down, the script compares them by the clock of the world.
    void LateUpdate()
    {
        if(!host || !host.Active || host.family[0].State==null) return;
        var all=host.family.Select(r=>r.transform).Concat(host.wild.Where(p=>p.gameObject.activeSelf).Select(p=>p.transform)).ToArray();
        if(host.Visiting && last!=null && last.Length==all.Length && Time.deltaTime<.05f)
            for(int i=0;i<all.Length;i++) worst=Mathf.Max(worst,(all[i].position-last[i]).magnitude/Time.deltaTime);
        last=all.Select(t=>t.position).ToArray();
        if(Time.unscaledTime<track) return;
        track=Time.unscaledTime+.2f;
        Debug.Log("POS "+host.Seconds.ToString("0.0",CultureInfo.InvariantCulture)+" "+string.Join(" ",host.family.Select((r,i)=>"r"+i+":"+N(r.transform.position.x)+":"+N(r.transform.position.z)).Concat(host.wild.Where(p=>p.gameObject.activeSelf).Select(p=>"w"+System.Array.IndexOf(host.wild,p)+":"+N(p.transform.position.x)+":"+N(p.transform.position.z)))
            .Append("me:"+N(host.player.transform.position.x)+":"+N(host.player.transform.position.z)).Concat(host.Company.Where(c=>c.who).Select(c=>c.name+":"+N(c.who.position.x)+":"+N(c.who.position.z)))));
    }
    IEnumerator Until(System.Func<bool> f,float t) { for(float e=Time.realtimeSinceStartup+t;!f() && Time.realtimeSinceStartup<e;) yield return null; if(!f()) Debug.Log("TOUR timeout"); }
    IEnumerator Start()
    {
        Application.runInBackground=true;
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        if(Keyboard.current==null) InputSystem.AddDevice<Keyboard>();
        yield return new WaitForSecondsRealtime(2);
        Find();
        if(Arg("-nethost")!=null) { me="host"; yield return Host(); } else { me="guest"+Arg("-netguest"); yield return Guest(int.Parse(Arg("-netguest"))); }
        Debug.Log("TOUR done"); Application.Quit();
    }
    IEnumerator Host()
    {
        view.hud.Toggle(GameHud.Panel.Together); yield return new WaitForSeconds(.5f); yield return Shot("0-window");
        Debug.Log("TOUR open "+(Link.Open(host,"127.0.0.1")??"ok"));
        yield return new WaitForSeconds(.4f); yield return Shot("1-open");
        yield return Until(()=>host.Company.Count==3,90);
        yield return new WaitForSeconds(.5f); yield return Shot("2-full"); view.hud.Toggle(GameHud.Panel.Together);
        Debug.Log("TOUR people "+Link.Current.People+" picture bytes "+((byte[])typeof(Link).GetMethod("Picture",F).Invoke(Link.Current,null)).Length);
        view.pitch=16; view.distance=8;
        yield return new WaitForSeconds(3); yield return Shot("3-together");
        yield return new WaitForSeconds(4); yield return Walk(1.5f,Key.W);
        Visitor[] All()=>((IEnumerable)typeof(HamletServer).GetField("Visitors",F).GetValue(host)).Cast<Visitor>().ToArray();
        Visitor Who(string n)=>All().First(v=>(string)typeof(Visitor).GetField("Name",F).GetValue(v)==n);
        void Put(Visitor v,Vector3 at) { var b=v.GetComponent<CharacterController>(); b.enabled=false; v.transform.position=at+Vector3.up*.05f; b.enabled=true; Physics.SyncTransforms(); }
        var tree=host.sites.First(s=>s.kind==SiteKind.Timber && s.units>2 && s.Occupant==null);
        var petro=Who("Петро"); typeof(Stock).GetMethod("Add",F).Invoke(typeof(Visitor).GetField("Bag",F).GetValue(petro),new object[]{Item.Wood,5});
        Put(Who("Іван"),tree.access.position); Put(petro,host.trader.access.position);
        yield return new WaitForSeconds(5);
        view.enabled=false; var c=view.view; var at=tree.access.position; c.transform.position=at+(at-tree.transform.position).normalized*2.5f+Vector3.right*2.5f+Vector3.up*2; c.transform.LookAt(at+Vector3.up); yield return Shot("6-guest-chops"); view.enabled=true;
        yield return new WaitForSeconds(9);
        // The host trades with the first guest.
        yield return Until(()=>All().Length==3,60); yield return new WaitForSeconds(2); var anna=Who("Марічка"); Put(anna,host.player.transform.position+host.player.transform.right*1.3f); yield return new WaitForSeconds(1);
        Debug.Log("TOUR near "+host.Nearby()); yield return Shot("7-prompt"); yield return Walk(.1f,Key.E); yield return new WaitForSeconds(.5f);
        host.DealOffer(HamletServer.Owner,Item.Arrow,10);
        yield return Until(()=>host.Dealing.theirs,20); yield return new WaitForSeconds(.4f); yield return Shot("8-deal");
        Debug.Log("TOUR agree "+(host.DealAgree(HamletServer.Owner,host.Dealing.revision)??"ok")); yield return new WaitForSeconds(.5f); yield return Shot("9-dealt");
        Debug.Log("TOUR guests have "+string.Join(" ",All().Select(v=>v.Has(Item.Wood)+"w "+v.Has(Item.Coin)+"c,"))+" market wood "+host.Market.Goods[Item.Wood]+" tree "+tree.units);
        typeof(HamletServer).GetMethod("StartRaid",F).Invoke(host,new object[]{3,0}); Debug.Log("TOUR raid");
        for(int i=0;i<4;i++) { yield return new WaitForSeconds(5); yield return Shot("4-raid"+i); }
        yield return new WaitForSeconds(12);
        Debug.Log("TOUR company before closing "+host.Company.Count);
        Link.Close(); yield return new WaitForSeconds(1); Debug.Log("TOUR after closing "+host.Company.Count+" "+Link.State);
        yield return Shot("5-alone");
    }
    IEnumerator Guest(int n)
    {
        string home=JsonUtility.ToJson(host.player.transform.position);
        yield return new WaitForSecondsRealtime(4+n*2);
        yield return Join();
        yield return new WaitForSeconds(1); yield return Shot("1-arrived");
        yield return new WaitForSeconds(6-n*1f);
        yield return Walk(1.2f,n==1?Key.A:n==2?Key.D:Key.S); yield return Walk(.1f,Key.Space); yield return Walk(1,Key.W,Key.LeftShift);
        yield return new WaitForSeconds(1.5f); yield return Shot("2-walked");
        if(n==1)
        {
            var was=host.player.transform.position;
            Link.Close(); yield return new WaitForSeconds(3); Find();
            Debug.Log("TOUR home "+host.Visiting+" server "+host.IsServer+" restored "+host.Restored); yield return Shot("3-home");
            yield return Join(); Debug.Log("TOUR back, away from the old place "+N(Vector3.Distance(was,host.player.transform.position)));
        }
        if(n==1)
        {
            yield return Until(()=>host.IsPlayer(host.Nearby()) && host.Dealing.revision>0,60);
            yield return Walk(.1f,Key.E); yield return new WaitForSeconds(.8f); host.DealOffer(HamletServer.Owner,Item.Coin,12); yield return new WaitForSeconds(1);
            Debug.Log("TOUR deal with "+host.Dealing.with+" get "+host.Dealing.get.Length+" "+(host.DealAgree(HamletServer.Owner,host.Dealing.revision)??"asked")); yield return new WaitForSeconds(.4f); yield return Shot("7-deal");
            yield return Until(()=>host.Bag[Item.Arrow]>0,20); Debug.Log("TOUR arrows "+host.Bag[Item.Arrow]+" coins "+host.Bag[Item.Coin]+" window "+view.hud.Shown);
        }
        if(n==2)
        {
            yield return Until(()=>host.Nearby() && host.Nearby().TryGetComponent<WorldSite>(out var s) && s.kind==SiteKind.Timber,60);
            yield return new WaitForSeconds(.5f); yield return Shot("7-tree"); yield return Walk(.1f,Key.E);
            yield return new WaitForSeconds(2.5f); Debug.Log("TOUR working "+host.Work+" wood "+host.Bag[Item.Wood]); yield return Shot("8-work");
            yield return Until(()=>host.Bag[Item.Wood]>0,30); Debug.Log("TOUR wood "+host.Bag[Item.Wood]+" coins "+host.Bag[Item.Coin]);
            yield return Walk(.1f,Key.I); yield return new WaitForSeconds(.5f); yield return Shot("9-bag"); yield return Walk(.1f,Key.I);
        }
        if(n==3)
        {
            yield return Until(()=>host.AtMarket && host.Bag[Item.Wood]>0,60);
            yield return Walk(.1f,Key.E); yield return new WaitForSeconds(.6f); yield return Shot("7-market");
            int w=System.Array.FindIndex(host.marketConfig.goods,g=>g.item==Item.Wood);
            Debug.Log("TOUR before sale "+host.Bag[Item.Wood]+" "+host.Bag[Item.Coin]+" "+(host.Trade(HamletServer.Owner,w,false,5,false,host.Market.Revision)??"asked"));
            yield return new WaitForSeconds(1); Debug.Log("TOUR after sale "+host.Bag[Item.Wood]+" "+host.Bag[Item.Coin]); yield return Shot("8-sold"); yield return Walk(.1f,Key.M);
        }
        for(int i=0;i<4;i++) { yield return new WaitForSeconds(3); yield return Shot("4-raid"+i); }
        view.hud.Toggle(GameHud.Panel.Together); yield return new WaitForSeconds(.4f); yield return Shot("5-window"); view.hud.Toggle(GameHud.Panel.Together);
        Debug.Log("TOUR fastest thing m/s "+N(worst)+" fields "+host.Fields.Length+" save "+host.CanSave);
        yield return Until(()=>!Link.Current,60); yield return new WaitForSeconds(3); Find();
        Debug.Log("TOUR host gone, visiting "+host.Visiting+" server "+host.IsServer+" restored "+host.Restored); yield return Shot("6-home");
    }
    IEnumerator Join()
    {
        Debug.Log("TOUR join "+(Link.Join(host,"127.0.0.1")??"ok"));
        yield return Until(()=>{ var h=FindAnyObjectByType<HamletServer>(); return h && h.Visiting && h.Company.Count>0; },30);
        Find(); Debug.Log("TOUR visiting "+host.Visiting+" company "+string.Join(",",host.Company.Select(c=>c.name)));
    }
}
