// Temporary views of block 38 in a player build: orders of many pieces, a hungry hero, a band with its leader. CHECK COPY only: copy to Assets/TourTemp, build, run with -bread-tour.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Conclusion.World;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public class BreadTemp : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod] static void Begin() { if(System.Environment.GetCommandLineArgs().Contains("-bread-tour")) DontDestroyOnLoad(new GameObject("bread").AddComponent<BreadTemp>().gameObject); }
    const string Me=HamletServer.Owner;
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
    HamletServer host; PlayerView view;
    IEnumerator Shot(string n) { yield return null; yield return null; yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/y-"+n+".png"); yield return null; yield return null; }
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
        var home=host.Buildings.First(b=>host.Ours(b.Lot) && b.House);
        // A whole order at the bench.
        Pay("Bench"); var bench=Mark("Bench"); Fill(bench); Done(()=>bench.Ready); Give(Item.Wood,60); Put(bench.Site.access.position,0); yield return Eye(0,25,1);
        int board=System.Array.FindIndex(host.farm.recipes,r=>r.product==Item.Board && r.station==SiteKind.Bench);
        yield return Panel(Key.C,GameHud.Panel.Craft); view.hud.GetType().GetField("craftAt",F).SetValue(view.hud,SiteKind.Bench); view.hud.GetType().GetField("recipe",F).SetValue(view.hud,board); view.hud.GetType().GetField("drawn",F).SetValue(view.hud,0); yield return new WaitForSeconds(1); yield return Shot("0-order");
        Debug.Log("TOUR order "+host.Craft(Me,board,20)+" left "+bench.Site.Shop.Left); yield return new WaitForSeconds(3); yield return Shot("1-working"); yield return Tap(Key.Escape);
        // Hungry, and then fed.
        typeof(Fighter).GetProperty("Satiety",F).SetValue(host.Hero,22f); Put(new Vector3(host.land.lots[0].at.x,0,host.land.lots[0].at.y)+Vector3.back*6,0); yield return Eye(0,18,1.5f); yield return Shot("2-hungry");
        Hold(Item.Food,4); host.Equip(Me,Item.Food); Debug.Log("TOUR eat "+host.Eat(Me)+" "+host.Hero.Satiety); yield return new WaitForSeconds(1); yield return Shot("3-fed");
        // The band of the seventh visit.
        var e=host.GetType().GetMethod("EstateAt",F).Invoke(host,new object[]{0}); e.GetType().GetField("Raid",F).SetValue(e,new RaidData{seen=8,day=host.Days,last=host.Days});
        for(int k=0;k<12 && !host.Raiding;k++) typeof(HamletServer).GetMethod("StartRaid",F).Invoke(host,new object[]{5,k,0});
        var men=host.wild.OfType<Bandit>().Where(b=>b is not Trooper && b.gameObject.activeSelf).ToArray(); Debug.Log("TOUR band "+string.Join(" ",men.Select(b=>b.name+" "+b.Whole+" "+b.Loot))); yield return new WaitForSeconds(4);
        var chief=men.First(b=>b.chief).transform; var c=chief.position; yield return Cam(c+chief.forward*4.6f+Vector3.up*1.9f+chief.right*.8f,c+Vector3.up*1.05f+chief.forward*.8f,.1f); yield return Shot("4-band");
        c=chief.position; yield return Cam(c+chief.forward*3+Vector3.up*1.7f-chief.right*.4f,c+Vector3.up*1.2f+chief.forward*.6f,.1f); yield return Shot("5-chief");
        yield return new WaitForSeconds(8); Put(men[0].transform.position+men[0].transform.forward*3.2f,men[0].transform.eulerAngles.y+180); Hold(Item.Sabre,1); host.Equip(Me,Item.Sabre); yield return Eye(men[0].transform.eulerAngles.y+180,16,1.6f); yield return Shot("6-fight");
        Debug.Log("TOUR health "+host.Hero.Health); yield return new WaitForSeconds(6); Debug.Log("TOUR health "+host.Hero.Health+" down "+host.Hero.Helpless);
        Debug.Log("TOUR done"); Application.Quit();
    }
}
