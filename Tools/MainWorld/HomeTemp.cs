// Temporary views of block 37 in a player build: a marked place, relatives that build, the house of four levels. CHECK COPY only: copy to Assets/TourTemp, build, run with -home-tour.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Conclusion.World;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public class HomeTemp : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod] static void Begin() { if(System.Environment.GetCommandLineArgs().Contains("-home-tour")) DontDestroyOnLoad(new GameObject("home").AddComponent<HomeTemp>().gameObject); }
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
        yield return new WaitForSeconds(1); Hud(true); yield return Shot("0-goal");
        // A place that waits for its materials.
        Hold(Item.Wood,8); var kiln=Mark("Kiln"); yield return null; Put(kiln.transform.position+new Vector3(.6f,0,-3.4f),0); yield return Eye(12,30,1.4f); yield return Shot("1-mark");
        yield return Panel(Key.B,GameHud.Panel.Build); Tab(false,false); yield return new WaitForSeconds(1.2f); yield return Shot("2-pending"); yield return Tap(Key.Escape);
        Give(Item.Stone,40); Give(Item.Clay,30);
        var chest=host.sites.First(s=>s.kind==SiteKind.Pantry && host.Ours(s.Lot)); Put(chest.access.position,0); yield return Eye(0,25,1);
        yield return Panel(Key.I,GameHud.Panel.Bag); yield return Shot("3-take"); yield return Tap(Key.Escape);
        // The relatives carry it.
        var r=host.Household[0]; Debug.Log("TOUR called "+host.CallToBuild(Me)+" "+string.Join(" | ",host.Household.Select(x=>x.Name+" "+x.job+" "+x.Problem)));
        for(float end=Time.time+25;Time.time<end && host.Household.All(x=>x.Carries==Item.Count);) yield return null;
        foreach(var x in host.Household) Debug.Log("TOUR "+x.Name+": "+host.StateOf(x)+" carries "+x.Carries); r=host.Household.FirstOrDefault(x=>x.Carries!=Item.Count) ?? r;
        yield return new WaitForSeconds(.5f); var p=r.transform.position; yield return Cam(p+r.transform.forward*3.6f+r.transform.right*1.6f+Vector3.up*1.9f,p+Vector3.up*1,.1f); yield return Shot("4-haul");
        for(float end=Time.time+60;Time.time<end && kiln.Waits;) yield return null; Debug.Log("TOUR kiln waits "+kiln.Waits+" owed "+HamletServer.Needed(kiln)+" job "+r.job);
        if(kiln.Waits) Fill(kiln); Put(kiln.transform.position+Vector3.back*4,0); Done(()=>kiln.Ready);
        foreach(var id in new[]{"Bench","Oven","Trestle","Forge","Storage","Brew"}) if(!host.Has(id) && id!="Brew") { Pay(id); var b=Mark(id); if(b) { Fill(b); Done(()=>b.Ready); } }
        yield return null; yield return null;
        var front=home.transform.position-home.transform.forward*5.4f;
        for(int level=2;level<=4;level++)
        {
            Put(front,home.transform.eulerAngles.y); yield return Panel(Key.B,GameHud.Panel.Build); Tab(false,false); yield return new WaitForSeconds(1); yield return Shot("5-card"+level); yield return Tap(Key.Escape);
            foreach(var id in home.Next.takes) if(!host.Has(id)) { Pay(id); var b=Mark(id); if(b) { Fill(b); Done(()=>b.Ready); } }
            foreach(var c in home.Next.cost) Give(c.item,c.n); Put(front,home.transform.eulerAngles.y); yield return null;
            Debug.Log("TOUR improve "+(host.Improve(Me,home)??"ok")); Fill(home);
            if(level==4) { for(int i=0;i<900 && home.UpTo>0 && (host.Seconds-home.UpFrom)/(home.UpTo-home.UpFrom)<.5;i++) Go(600); yield return Hour(10); yield return Cam(front-home.transform.forward*5+home.transform.right*6+Vector3.up*5,home.transform.position+Vector3.up*3); yield return Shot("6-work"); }
            Done(()=>home.Level==level-1); yield return Hour(10.5f);
            Debug.Log("TOUR level "+host.MyHouse+" yard "+string.Join(",",host.Buildings.Where(b=>host.Ours(b.Lot)).Select(b=>b.Rule.id))+" indoors "+string.Join(",",host.sites.Where(s=>s.Inner).Select(s=>s.kind)));
            yield return Cam(front-home.transform.forward*6+home.transform.right*(-7)+Vector3.up*5,home.transform.position+Vector3.up*2.6f,1.2f); yield return Shot("7-level"+level);
        }
        var h=home.transform;
        yield return Cam(h.position-h.forward*13+h.right*3+Vector3.up*2.2f,h.position+Vector3.up*3.4f); yield return Shot("8-front");
        yield return Cam(h.position+h.forward*12+h.right*9+Vector3.up*6,h.position+Vector3.up*3); yield return Shot("9-back");
        Put(h.position-h.forward*9,h.eulerAngles.y); yield return Eye(h.eulerAngles.y,14,1.4f); yield return Shot("10-player");
        Put(home.House.transform.position,h.eulerAngles.y); yield return Eye(h.eulerAngles.y,42,1.6f); yield return Shot("11-inside"); Debug.Log("TOUR indoors "+string.Join(",",host.Indoors().Select(s=>s.kind))+" within "+(House.Within!=null));
        yield return Tap(Key.C); yield return new WaitForSeconds(1.2f); yield return Shot("12-craft"); Debug.Log("TOUR panel "+view.hud.Shown); yield return Tap(Key.Escape);
        yield return Hour(21.5f); yield return Cam(h.position-h.forward*12-h.right*7+Vector3.up*4,h.position+Vector3.up*3,1.5f); yield return Shot("13-night");
        Debug.Log("TOUR done"); Application.Quit();
    }
}
