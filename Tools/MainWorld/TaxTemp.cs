// Temporary views of block 39 in a player build: the backpack at the bench, taxes in the market, the treasury, four stalls of the fair. CHECK COPY only: copy to Assets/TourTemp, build, run with -tax-tour.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Conclusion.World;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public class TaxTemp : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod] static void Begin() { if(System.Environment.GetCommandLineArgs().Contains("-tax-tour")) DontDestroyOnLoad(new GameObject("tax").AddComponent<TaxTemp>().gameObject); }
    const string Me=HamletServer.Owner;
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
    HamletServer host; PlayerView view;
    IEnumerator Shot(string n) { yield return null; yield return null; yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/x-"+n+".png"); yield return null; yield return null; }
    void Put(Vector3 p,float turn) { host.player.enabled=false; host.player.transform.position=host.land.Rest(p)+Vector3.up*.05f; host.player.transform.rotation=Quaternion.Euler(0,turn,0); host.player.enabled=true; Physics.SyncTransforms(); }
    void Set(string f,object v) => typeof(PlayerView).GetField(f,F).SetValue(view,v);
    IEnumerator Eye(float yaw,float pitch,float wait=1) { view.enabled=true; Hud(true); Set("yaw",yaw); Set("pitch",pitch); yield return new WaitForSeconds(wait); }
    IEnumerator Cam(Vector3 from,Vector3 to,float wait=.7f) { view.enabled=false; Hud(false); var c=view.view.transform; from=host.land.Rest(from)+Vector3.up*from.y; to=host.land.Rest(to)+Vector3.up*to.y; c.position=from; c.rotation=Quaternion.LookRotation(to-from); yield return new WaitForSeconds(wait); }
    void Hud(bool on)=>view.hud.Document.rootVisualElement.visible=on;
    void Go(double s)=>typeof(HamletServer).GetMethod("Advance",F).Invoke(host,new object[]{s});
    void Give(Item i,int n)=>typeof(Stock).GetMethod("Add",F).Invoke(host.Store,new object[]{i,n});
    void Hold(Item i,int n=1)=>typeof(Stock).GetMethod("Add",F).Invoke(host.Bag,new object[]{i,n});
    float Clock=>(float)((host.Seconds/3600+8)%24);
    IEnumerator Hour(float h) { for(int i=0;i<3000 && Mathf.Abs(Mathf.DeltaAngle(Clock*15,h*15))>1.6f;i++) Go(300); yield return new WaitForSeconds(1.5f); }
    IEnumerator Tap(Key k) { InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(k)); yield return null; yield return null; InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState()); yield return null; yield return null; }
    void Tab(bool room,bool steps) { var h=view.hud; h.GetType().GetField("indoors",F).SetValue(h,room); h.GetType().GetField("ladder",F).SetValue(h,steps); h.GetType().GetField("asked",F).SetValue(h,true); h.GetType().GetField("drawn",F).SetValue(h,0); }
    void Pay(string id) { foreach(var p in host.farm.build.list.First(b=>b.id==id).Cost) Give(p.item,p.n); }
    Building Last=>host.Buildings.Last();
    void Done(System.Func<bool> ok) { for(int i=0;i<900 && !ok();i++) Go(600); }
    void Fill(Building b)=>typeof(HamletServer).GetMethod("Stack",F).Invoke(host,new object[]{b,host.Store,1.0,int.MaxValue,null,null});
    Building Mark(string id,float back=1.8f)
    {
        var c=host.land.lots[host.HomeLot].at; var rule=host.farm.build.list.First(b=>b.id==id);
        for(int z=-6;z<=14;z+=2) for(int x=-14;x<=14;x+=2)
        {
            var at=new Vector3(c.x+x,0,c.y+z); Put(at+Vector3.back*(rule.size.z/2+back),0);
            if(host.CheckPlace(rule,at,0)!=null || host.Build(Me,id,at,0)!=null) continue;
            Debug.Log("TOUR mark "+id+" "+at); return Last;
        }
        Debug.Log("TOUR no room "+id); return null;
    }
    void Field(string f,object v)=>view.hud.GetType().GetField(f,F).SetValue(view.hud,v);
    IEnumerator Panel(Key k,GameHud.Panel p) { Hud(true); view.enabled=true; yield return null; if(view.hud.Shown!=p) yield return Tap(k); yield return new WaitForSeconds(1.1f); }
    IEnumerator Start()
    {
        Application.runInBackground=true; AudioListener.volume=0;
        yield return new WaitForSecondsRealtime(3);
        host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>();
        host.Begin(Me,Side.Host,0); yield return new WaitForSecondsRealtime(3); host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>();
        Debug.Log($"TOUR home {host.HomeLot} house {host.MyHouse} bag {host.Bag.Capacity} have "+string.Join(",",host.Buildings.Select(b=>b.Rule.id)));
        yield return Hour(9.5f);
        typeof(Stock).GetMethod("Grow",F).Invoke(host.Store,new object[]{3000});
        // The bench asks for what is in the backpack, the chest only shows what it has.
        Pay("Bench"); var bench=Mark("Bench"); Fill(bench); Done(()=>bench.Ready); Give(Item.Wood,60); Hold(Item.Wood,2); Put(bench.Site.access.position,0); yield return Eye(0,25,1);
        int board=System.Array.FindIndex(host.farm.recipes,r=>r.product==Item.Board && r.station==SiteKind.Bench);
        yield return Panel(Key.C,GameHud.Panel.Craft); Field("craftAt",SiteKind.Bench); Field("recipe",board); Field("drawn",0); yield return new WaitForSeconds(1); yield return Shot("0-pack");
        Hold(Item.Wood,20); Debug.Log("TOUR order "+host.Craft(Me,board,8)+" left "+bench.Site.Shop.Left); yield return new WaitForSeconds(3); yield return Shot("1-working"); yield return Tap(Key.Escape);
        // The market with the tax in its prices, first as everybody sees it, then as the keeper of the taxes.
        Hold(Item.Coin,900); Put(host.trader.access.position,host.trader.access.eulerAngles.y); yield return Eye(host.trader.access.eulerAngles.y,20,1.5f); yield return Panel(Key.N,GameHud.Panel.Market); yield return Shot("2-market");
        for(int i=0;i<4;i++) Debug.Log("TOUR buys "+(host.Trade(Me,0,true,5,host.Market.Revision)??"yes")+" treasury "+host.CoinsOf("Host")+" gone "+host.State("Host").gone);
        yield return Tap(Key.Escape); Field("taxes",true); yield return Panel(Key.K,GameHud.Panel.Realm); yield return Shot("3-taxes");
        var ranks=(List<RankData>)typeof(HamletServer).GetField("ranks",F).GetValue(host); ranks.Find(d=>d.id==host.KeeperOf("Host").id).holder=Me; host.State("Host").coins=640; Go(60); yield return new WaitForSeconds(1.5f);
        ((Dictionary<string,int>)view.hud.GetType().GetField("wished",F).GetValue(view.hud))["Host"]=35; Field("drawn",0); yield return new WaitForSeconds(1); Debug.Log("TOUR keeps "+host.Keeps("Host")); yield return Shot("4-keeper");
        Debug.Log("TOUR tax "+host.Tax(Me,"Host",false,35)+" bread "+host.Tax(Me,"Host",true,1)); yield return new WaitForSeconds(1); yield return Shot("5-decided"); yield return Tap(Key.Escape);
        // The market day of the town: four men, four trades.
        Put(new Vector3(100,0,11),90); while(!host.Fair) Go(1800); yield return Hour(10.2f); Put(new Vector3(150,0,27),0); yield return new WaitForSeconds(2.5f);
        foreach(var (who,shot) in new[]{("Панас","6-potter"),("Дорош","7-beekeeper"),("Настя","8-weaver"),("Гнат","9-carter")})
        {
            var n=host.NeighbourNamed(who); var t=n.transform; float yaw=0; Hud(true);
            foreach(float turn in new[]{20f,0,35,-35,70,-70,110,-110,150,-150})
            {
                var at=t.position+Quaternion.Euler(0,t.eulerAngles.y+turn,0)*Vector3.forward*1.7f;
                if(!UnityEngine.AI.NavMesh.SamplePosition(at,out var foot,.5f,UnityEngine.AI.NavMesh.AllAreas)) continue;
                yaw=Quaternion.LookRotation(t.position-foot.position).eulerAngles.y; Put(foot.position,yaw); break;
            }
            yield return Eye(yaw,18,1.2f); view.hud.Open(t); yield return new WaitForSeconds(1.3f); Debug.Log("TOUR "+who+" "+view.hud.Shown+" "+string.Join(", ",host.HomeOf(n).Rule.services.Select(x=>x.name))); yield return Shot(shot); yield return Tap(Key.Escape); yield return new WaitForSeconds(.4f);
        }
        Debug.Log("TOUR done"); Application.Quit();
    }
}
