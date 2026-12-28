// Temporary views of block 34 in a player build: shops, taverns and schools with their people. CHECK COPY only: copy to Assets/TourTemp, build, run with -venue-tour.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Conclusion.World;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public class VenueTemp : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod] static void Begin() { if(System.Environment.GetCommandLineArgs().Contains("-venue-tour")) DontDestroyOnLoad(new GameObject("venue").AddComponent<VenueTemp>().gameObject); }
    const string Me=HamletServer.Owner;
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
    HamletServer host; PlayerView view;
    IEnumerator Shot(string n) { yield return null; yield return null; yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/x-"+n+".png"); yield return null; yield return null; }
    void Put(Vector3 p,float turn) { host.player.enabled=false; host.player.transform.position=host.land.Rest(p)+Vector3.up*.05f; host.player.transform.rotation=Quaternion.Euler(0,turn,0); host.player.enabled=true; Physics.SyncTransforms(); }
    void Set(string f,object v) => typeof(PlayerView).GetField(f,F).SetValue(view,v);
    void Hud(bool on)=>view.hud.Document.rootVisualElement.visible=on;
    IEnumerator Eye(float yaw,float pitch,float wait=1) { view.enabled=true; Hud(true); Set("yaw",yaw); Set("pitch",pitch); yield return new WaitForSeconds(wait); }
    IEnumerator Cam(Vector3 from,Vector3 to,float wait=.8f) { view.enabled=false; Hud(false); var c=view.view.transform; from=host.land.Rest(from)+Vector3.up*from.y; to=host.land.Rest(to)+Vector3.up*to.y; c.position=from; c.rotation=Quaternion.LookRotation(to-from); yield return new WaitForSeconds(wait); }
    void Go(double s)=>typeof(HamletServer).GetMethod("Advance",F).Invoke(host,new object[]{s});
    void Give(Item i,int n)=>typeof(Stock).GetMethod("Add",F).Invoke(host.Store,new object[]{i,n});
    void Hold(Item i,int n=1)=>typeof(Stock).GetMethod("Add",F).Invoke(host.Bag,new object[]{i,n});
    void Clear() { for(var i=(Item)0;i<Item.Count;i++) if(host.Store[i]>0) typeof(Stock).GetMethod("Take",F).Invoke(host.Store,new object[]{i,host.Store[i]}); }
    void Rested() { foreach(var r in host.family) if(r.State!=null) { typeof(NPCNeedsState).GetProperty("Energy",F).GetSetMethod(true).Invoke(r.State,new object[]{92f}); typeof(NPCNeedsState).GetProperty("Satiety",F).GetSetMethod(true).Invoke(r.State,new object[]{92f}); } }
    float Clock=>(float)((host.Seconds/3600+8)%24);
    IEnumerator Hour(float h) { for(int i=0;i<3000 && Mathf.Abs(Mathf.DeltaAngle(Clock*15,h*15))>1.6f;i++) Go(300); yield return new WaitForSeconds(1.2f); }
    IEnumerator Tap(Key k) { InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(k)); yield return null; yield return null; InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState()); yield return null; yield return null; }
    IEnumerator Raise(string id,System.Action<Building> got)
    {
        var rule=host.farm.build.list.First(b=>b.id==id);
        Clear(); foreach(var p in rule.Cost) Give(p.item,p.n);
        foreach(float turn in new[]{180f,0f,90f,270f})
        for(int x=-16;x<=16;x++) for(int z=-14;z<=14;z++)
        {
            var home=host.land.lots[host.HomeLot].at; var at=new Vector3(home.x+x,0,home.y+z);
            Put(at+Quaternion.Euler(0,turn,0)*Vector3.back*(rule.size.z*.5f+1.6f),turn);
            if(host.CheckPlace(rule,at,turn)!=null || host.Build(Me,id,at,turn)!=null) continue;
            var b=host.Buildings.Last();
            for(int i=0;i<400 && !b.Ready;i++) Go(600);
            Debug.Log($"TOUR {id} at {at} turn {turn}"); got(b); yield return new WaitForSeconds(.5f); yield break;
        }
        Debug.Log("TOUR ERROR no room for "+id);
    }
    // People who are on their way anyway: the visit is written down as the world does it, they walk the last steps themselves.
    void Call(Venue v,int n)
    {
        var who=host.folk.Where(f=>f && !f.passing && f.home!="Hetman").OrderBy(f=>(f.transform.position-v.At.transform.position).sqrMagnitude).Take(n).ToArray();
        v.Data.visits=who.Select((f,i)=>new Visit{who=f.called,from=host.Seconds-10,at=host.Seconds+600,until=host.Seconds+3*3600,next=host.Seconds+600+i*300,spot=i,rounds=v.Kind==SiteKind.Tavern?3:1}).ToArray();
    }
    IEnumerator Three(string id,float hour,int[] guests,Item[] goods)
    {
        Building b=null;
        yield return Raise(id,x=>b=x);
        if(!b) yield break;
        var t=b.transform; var v=host.VenueAt(b); string key=id.ToLower();
        foreach(var i in goods) Give(i,40);
        if(id=="Shop") foreach(var i in goods.Take(4)) { Put(b.Premises.desk.position,t.eulerAngles.y); Debug.Log("TOUR shelf "+i+" "+(host.Counter(Me,v,Ledger.Put,i,5,host.Expected(v,i))??"ok")); }
        for(int level=0;level<3;level++)
        {
            if(level>0)
            {
                Clear(); foreach(var p in b.Next.cost) Give(p.item,p.n);
                Put(b.Premises.desk.position,t.eulerAngles.y); yield return null;
                Debug.Log("TOUR improve "+(host.Improve(Me,b)??"ok"));
                for(int i=0;i<400 && b.Level<level;i++) Go(600);
                foreach(var i in goods) Give(i,40);
                yield return null;
                if(id=="Shop") foreach(var i in goods) if(v.Of(i)==null) { Put(b.Premises.desk.position,t.eulerAngles.y); host.Counter(Me,v,Ledger.Put,i,5,host.Expected(v,i)); }
            }
            yield return Hour(hour); Rested(); yield return new WaitForSeconds(1);
            var kin=host.family.First(r=>r.Lot==b.Lot);
            Put(b.Premises.desk.position,t.eulerAngles.y);
            Debug.Log("TOUR keeper "+host.Command(Me,kin,id));
            for(float w=0;w<14 && !kin.Keeps;w+=.5f) yield return new WaitForSeconds(.5f);
            Debug.Log($"TOUR {v.Name} keeper {v.Data.keeper} keeps {kin.Keeps} mode {kin.State?.ActivityMode} far {Vector3.Distance(kin.transform.position,b.Premises.keeper.transform.position):0.0}");
            if(v.Kind==SiteKind.School) { v.Data.pupils=host.SeatsOf(v); v.Data.fame=45; }
            else { Put(new Vector3(-190,0,-190),0); yield return null; Call(v,guests[level]); yield return new WaitForSeconds(1.2f); }
            var f=-t.forward; Put(t.position+f*13+t.right*9,0);
            yield return Cam(t.position+f*11.5f+t.right*6.5f+Vector3.up*4.6f,t.position+Vector3.up*(level==2?2.8f:1.6f),2.2f); yield return Shot($"{key}{level+1}");
            if(level==2 && v.Kind==SiteKind.Tavern) { yield return Hour(20.5f); yield return Cam(t.position+f*11.5f+t.right*6.5f+Vector3.up*4.6f,t.position+Vector3.up*2.8f,1.5f); yield return Shot("tavern3-night"); }
            Put(b.Premises.desk.position-t.forward*(v.Kind==SiteKind.School?0:.6f),t.eulerAngles.y+(v.Kind==SiteKind.School?180:0));
            yield return Eye(t.eulerAngles.y+(v.Kind==SiteKind.School?180:0),18,1.8f); yield return Shot($"{key}{level+1}-in");
            Debug.Log("TOUR near "+(host.Nearby()?host.Nearby().name:"nothing")+$" pupils {b.Premises.pupils.Count(p=>p.activeSelf)} wares {b.Premises.wares.Count(p=>p.activeSelf)} guests {host.folk.Count(n=>n && n.At && b.Premises.guests.Contains(n.At))}");
            if(level!=1)
            {
                Go(1500); yield return null; Put(b.Premises.desk.position,t.eulerAngles.y); yield return Eye(t.eulerAngles.y,18,.6f);
                yield return Tap(Key.E); yield return new WaitForSeconds(1.2f); yield return Shot($"{key}{level+1}-window"); yield return Tap(Key.Escape);
            }
        }
        yield return Cam(t.position+t.forward*11+t.right*8+Vector3.up*5,t.position+Vector3.up*2,1); yield return Shot(key+"3-back");
        Put(b.Premises.desk.position,t.eulerAngles.y); yield return null;
        host.Counter(Me,v,Ledger.Take,Item.Count,0,0);
        Debug.Log("TOUR gone "+(host.Demolish(Me,b)??"ok")); yield return new WaitForSeconds(.4f); Go(60);
    }
    IEnumerator Start()
    {
        Application.runInBackground=true;
        yield return new WaitForSecondsRealtime(3);
        host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>();
        if(host.Choosing) { host.Begin(Me,Side.Host,0); yield return new WaitForSecondsRealtime(3); host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>(); }
        yield return Tap(Key.B); yield return new WaitForSeconds(1.2f); yield return Shot("0-build"); yield return Tap(Key.Escape);
        var arg=System.Environment.GetCommandLineArgs();
        if(!arg.Contains("-only") || arg.Contains("shop")) yield return Three("Shop",10,new[]{2,3,4},new[]{Item.Food,Item.Nails,Item.Candle,Item.Board,Item.Beer,Item.Mead,Item.Comb,Item.Leather,Item.Brick,Item.Lime,Item.Coal,Item.Seeds});
        if(!arg.Contains("-only") || arg.Contains("tavern")) yield return Three("Tavern",18,new[]{4,8,11},new[]{Item.Beer,Item.Mead,Item.Food});
        if(!arg.Contains("-only") || arg.Contains("school")) yield return Three("School",10,null,new[]{Item.Candle});
        // Hives, the brewery and the new things in the hands.
        yield return Hour(11);
        foreach(var id in new[]{"Hive","Brew"})
        {
            Building b=null; yield return Raise(id,x=>b=x); if(!b) continue;
            var t=b.transform; var f=-t.forward; Put(t.position+f*7+t.right*4,0);
            if(id=="Brew") { Clear(); Give(Item.Grain,20); Give(Item.Wood,20); Give(Item.Comb,10); Put(b.Site.access.position,t.eulerAngles.y); yield return null; yield return null; Debug.Log("TOUR brew "+host.Craft(Me,System.Array.FindIndex(host.farm.recipes,r=>r.product==Item.Beer))); }
            yield return Cam(t.position+f*4.6f+t.right*2.2f+Vector3.up*2.1f,t.position+Vector3.up*.8f,1.6f); yield return Shot(id.ToLower());
            if(id=="Brew") { Put(b.Site.access.position,t.eulerAngles.y); yield return Eye(t.eulerAngles.y,18,1); yield return Tap(Key.C); yield return new WaitForSeconds(1); yield return Shot("brew-window"); yield return Tap(Key.Escape); }
        }
        foreach(var i in new[]{Item.Comb,Item.Mead,Item.Beer,Item.Candle})
        {
            if(host.Bag[i]==0) Hold(i); host.Equip(Me,i); Put(new Vector3(-6,0,-3),150); yield return null; view.enabled=false; Hud(false);
            var p=host.player.transform; var c=view.view.transform; yield return new WaitForSeconds(.9f); c.position=p.position+p.forward*2.1f+p.right*.9f+Vector3.up*1.5f; c.rotation=Quaternion.LookRotation(p.position+Vector3.up*1.05f-c.position); yield return new WaitForSeconds(.3f); yield return Shot("hand-"+i.ToString().ToLower());
        }
        Debug.Log("TOUR done"); Application.Quit();
    }
}
