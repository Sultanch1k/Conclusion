// Temporary views of block 33 in a player build: tools, forge, kiln, three houses, clay, the adit, old oaks. CHECK COPY only: copy to Assets/TourTemp, build, run with -craft-tour.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Conclusion.World;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public class CraftTemp : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod] static void Begin() { if(System.Environment.GetCommandLineArgs().Contains("-craft-tour")) DontDestroyOnLoad(new GameObject("craft").AddComponent<CraftTemp>().gameObject); }
    const string Me=HamletServer.Owner;
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
    HamletServer host; PlayerView view;
    IEnumerator Shot(string n) { yield return null; yield return null; yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/w-"+n+".png"); yield return null; yield return null; }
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
    Building Make(string id,Vector3 at,float turn)
    {
        Pay(id);
        Put(at+Quaternion.Euler(0,turn,0)*Vector3.back*3.6f,turn);
        var why=host.Build(Me,id,at,turn);
        Debug.Log("TOUR "+id+" "+(why??"ok")+" at "+at);
        return why==null?host.Buildings.Last():null;
    }
    void Done(Building b) { for(int i=0;i<400 && b && !b.Ready;i++) Go(600); }
    IEnumerator Start()
    {
        Application.runInBackground=true;
        yield return new WaitForSecondsRealtime(3);
        host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>();
        if(host.Choosing) { host.Begin(Me,Side.Host,-1); yield return new WaitForSecondsRealtime(3); host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>(); }
        Debug.Log($"TOUR home {host.HomeLot} side {host.MySide} stage {host.MyStage} "+string.Join(", ",host.Stages[1].rungs.Select(r=>r.key+" "+host.Reached(r))));
        if(System.Environment.GetCommandLineArgs().Contains("-again")) { yield return Again(); Debug.Log("TOUR done"); Application.Quit(); yield break; }
        // The old yard: the smithy has got its anvil.
        var anvil=host.sites.First(s=>s.kind==SiteKind.Forge && s.Lot<0);
        yield return Cam(new Vector3(4.6f,2.3f,1.2f),new Vector3(9.2f,1.2f,7)); yield return Shot("1-smithy");
        Give(Item.Ore,30); Give(Item.Coal,60); Give(Item.Lime,8); Give(Item.Board,60); Give(Item.Ingot,20);
        Put(anvil.access.position,anvil.access.eulerAngles.y); yield return Eye(anvil.access.eulerAngles.y,22,1.4f);
        Debug.Log("TOUR near the anvil "+(host.Nearby()==anvil.transform)+" "+(host.Nearby()?host.Nearby().name:"nothing")); yield return Shot("2-anvil");
        yield return Tap(Key.C); yield return new WaitForSeconds(1.2f); yield return Shot("3-craft-forge"); yield return Tap(Key.Escape);
        int n=System.Array.FindIndex(host.farm.recipes,r=>r.product==Item.Ingot); Debug.Log("TOUR iron "+host.Craft(Me,n)+" busy "+anvil.Shop.Busy);
        yield return Cam(new Vector3(5.2f,2.2f,2.2f),new Vector3(9.4f,1.4f,7),1.5f); yield return Shot("4-forge-burns");
        yield return Tap(Key.B); Hud(true); view.enabled=true; yield return null; if(view.hud.Shown!=GameHud.Panel.Build) yield return Tap(Key.B);
        Tab(false,true); yield return new WaitForSeconds(1.2f); yield return Shot("5-ladder"); Tab(false,false); yield return new WaitForSeconds(1.2f); yield return Shot("6-build"); yield return Tap(Key.Escape);
        // The buildings of the second step, west of the house.
        var spots=new List<(Vector3 at,float turn)>();
        Building forge=null,kiln=null,trestle=null,store=null;
        IEnumerator Raise(string id,System.Action<Building> got)
        {
            Pay(id); var rule=host.farm.build.list.First(b=>b.id==id);
            for(int x=-19;x<=19;x+=1) for(int z=-20;z<=20;z+=2)
            {
                var at=new Vector3(x,0,z); if(at.magnitude<4) continue;
                Put(at+Vector3.back*3.6f,0);
                if(host.CheckPlace(rule,at,0)!=null) continue;
                var why=host.Build(Me,id,at,0); if(why!=null) continue;
                var b=host.Buildings.Last(); Done(b); Debug.Log("TOUR "+id+" at "+at); got(b); yield return null; yield break;
            }
            Debug.Log("TOUR ERROR no room for "+id);
        }
        yield return Raise("Forge",b=>forge=b); yield return Raise("Kiln",b=>kiln=b); yield return Raise("Trestle",b=>trestle=b); yield return Raise("Storage",b=>store=b);
        foreach(var (b,name) in new[]{(forge,"7-forge"),(kiln,"8-kiln"),(trestle,"9-trestle"),(store,"10-store")})
        {
            if(!b) continue;
            var t=b.transform; var f=-t.forward; Put(t.position+f*9+t.right*6,0);
            yield return Cam(t.position+f*5.2f+t.right*2.6f+Vector3.up*2.4f,t.position+Vector3.up*1.1f,1); yield return Shot(name);
        }
        // Work in them.
        foreach(var p in new[]{Item.Clay,Item.Stone,Item.Wood,Item.Coal,Item.Oak}) Give(p,60);
        foreach(var (b,what,name) in new[]{(kiln,Item.Brick,"11-kiln-burns"),(trestle,Item.Board,"12-sawing"),(forge,Item.Pick,"13-forging")})
        {
            if(!b) continue;
            var s=b.Site; Put(s.access.position,s.access.eulerAngles.y); yield return null; yield return null;
            int r=System.Array.FindIndex(host.farm.recipes,c=>c.product==what && c.station==s.kind); Debug.Log("TOUR make "+what+" "+host.Craft(Me,r)+" near "+(host.Nearby()?host.Nearby().name:"nothing"));
            var t=b.transform; yield return Cam(t.position-t.forward*4.6f-t.right*2.8f+Vector3.up*2.2f,t.position+Vector3.up*1.1f,1.6f); yield return Shot(name);
        }
        if(kiln) { Put(kiln.Site.access.position,kiln.Site.access.eulerAngles.y); yield return Eye(kiln.Site.access.eulerAngles.y,20,1); yield return Tap(Key.C); yield return new WaitForSeconds(1); yield return Shot("14-craft-kiln"); yield return Tap(Key.Escape); }
        // A piece of the wall of stone beside the fence.
        for(int i=0;i<3;i++) { Pay("Wall"); }
        // The house in three steps.
        var home=host.Buildings.First(b=>b.Rule.id=="House"); var h=home.transform;
        Debug.Log("TOUR house "+home.Name+" at "+h.position+" turn "+h.eulerAngles.y);
        yield return Cam(h.position-h.forward*10.5f-h.right*6+Vector3.up*4.2f,h.position+Vector3.up*1.8f,1); yield return Shot("15-house1");
        Put(h.TransformPoint(new Vector3(0,0,-.6f)),h.eulerAngles.y); yield return Eye(h.eulerAngles.y,22,1.6f); yield return Shot("16-house1-inside");
        for(int level=1;level<=2;level++)
        {
            foreach(var p in home.Next.cost) Give(p.item,p.n);
            Put(h.TransformPoint(new Vector3(0,0,-5)),h.eulerAngles.y); yield return null;
            Debug.Log("TOUR improve "+(host.Improve(Me,home)??"ok"));
            if(level==1) { Go(1200); yield return Cam(h.position-h.forward*10.5f-h.right*6+Vector3.up*4.2f,h.position+Vector3.up*1.8f,1); yield return Shot("17-at-work"); Hud(true); view.enabled=true; yield return Tap(Key.B); yield return new WaitForSeconds(.8f); Tab(false,false); yield return new WaitForSeconds(1); yield return Shot("18-build-at-work"); yield return Tap(Key.Escape); }
            for(int i=0;i<300 && home.Level<level;i++) Go(600);
            yield return Hour(10);
            yield return Cam(h.position-h.forward*10.5f-h.right*6+Vector3.up*4.2f,h.position+Vector3.up*1.8f,1); yield return Shot(level==1?"19-house2":"21-house3");
            Put(h.TransformPoint(new Vector3(0,0,-.6f)),h.eulerAngles.y); yield return Eye(h.eulerAngles.y,22,1.8f); yield return Shot(level==1?"20-house2-inside":"22-house3-inside");
        }
        yield return Cam(h.position+h.forward*9+h.right*7+Vector3.up*4,h.position+Vector3.up*1.6f,1); yield return Shot("23-house3-back");
        if(store) { foreach(var p in store.Next.cost) Give(p.item,p.n); var t=store.transform; Put(t.position-t.forward*3.6f,0); yield return null; Debug.Log("TOUR store "+(host.Improve(Me,store)??"ok")); for(int i=0;i<300 && store.Level<1;i++) Go(600); yield return Hour(10); Put(t.position-t.forward*9+t.right*6,0); yield return Cam(t.position-t.forward*6-t.right*3+Vector3.up*2.8f,t.position+Vector3.up*1.1f,1); yield return Shot("24-store2"); }
        // Clay.
        var pit=host.sites.First(s=>s.kind==SiteKind.Clay); Hold(Item.Pick); host.Equip(Me,Item.Pick);
        Put(pit.access.position,pit.access.eulerAngles.y); yield return Eye(pit.access.eulerAngles.y,24,1.4f); yield return Shot("25-clay"); Debug.Log("TOUR clay "+host.Interact(Me,pit.transform)); yield return new WaitForSeconds(1.2f); yield return Eye(pit.access.eulerAngles.y+40,18,1); yield return Shot("26-clay-work"); host.StopWork();
        yield return Cam(pit.transform.position-pit.transform.forward*7+pit.transform.right*4+Vector3.up*3.6f,pit.transform.position,1); yield return Shot("27-clay-far");
        // The adit.
        var veins=host.sites.Where(s=>s.kind==SiteKind.Vein).ToArray(); var room=House.Around(veins[0].access.position).transform;
        Put(room.position-room.forward*13,room.eulerAngles.y); yield return Cam(room.position-room.forward*15-room.right*5+Vector3.up*3.4f,room.position+Vector3.up*1.6f,1.4f); yield return Shot("28-adit");
        Put(room.position-room.forward*8,room.eulerAngles.y); yield return Eye(room.eulerAngles.y,14,1.5f); yield return Shot("29-adit-door");
        Put(room.position-room.forward*2.5f,room.eulerAngles.y); yield return Eye(room.eulerAngles.y,18,2); yield return Shot("30-adit-inside");
        for(int i=0;i<2;i++) { var v=veins[i==0?0:3]; Put(v.access.position,v.access.eulerAngles.y); yield return Eye(v.access.eulerAngles.y,16,1.2f); Debug.Log("TOUR vein "+v.name+" "+host.Interact(Me,v.transform)); yield return new WaitForSeconds(1); yield return Shot("31-vein"+i); host.StopWork(); }
        yield return Cam(room.position+Vector3.up*40-room.forward*30,room.position,1.4f); yield return Shot("32-quarry-above");
        // An old oak.
        var near=new List<int>(); host.Woods.Collect(SiteKind.Oak,new Vector3(58,0,-42),90,near); Debug.Log("TOUR oaks "+near.Count);
        Hold(Item.SteelAxe); host.Equip(Me,Item.SteelAxe);
        foreach(int i in near)
        {
            var at=host.Woods.Place(i); Put(at+Vector3.back*(host.Woods.Girth(i)+.6f),0); yield return null; yield return null;
            if(host.Nearby() is not {} t || !t.TryGetComponent<WorldSite>(out var s) || s.Wild!=i) continue;
            yield return Eye(0,8,1.5f); yield return Shot("33-oak"); Debug.Log("TOUR oak "+host.Interact(Me,t)); yield return new WaitForSeconds(.8f); yield return Eye(50,14,1); yield return Shot("34-oak-work"); host.StopWork();
            yield return Cam(at+new Vector3(-9,2.2f,-12),at+Vector3.up*4.5f,1); yield return Shot("35-oak-far"); break;
        }
        // What the hand holds.
        foreach(var (i,k) in new[]{(Item.Pick,"pick"),(Item.SteelPick,"steelpick"),(Item.Saw,"saw"),(Item.Sickle,"sickle"),(Item.Brick,"brick"),(Item.Clay,"clay"),(Item.Oak,"oak"),(Item.Glass,"glass")})
        {
            if(host.Bag[i]==0) Hold(i); host.Equip(Me,i); Put(new Vector3(-6,0,-3),150); yield return null; view.enabled=false; Hud(false);
            var p=host.player.transform; var c=view.view.transform; yield return new WaitForSeconds(.9f); c.position=p.position+p.forward*2.1f+p.right*.9f+Vector3.up*1.5f; c.rotation=Quaternion.LookRotation(p.position+Vector3.up*1.05f-c.position); yield return null; yield return Shot("36-"+k);
        }
        // The bag, the merchant and the map.
        view.enabled=true; Hud(true); Put(new Vector3(0,0,-2),0); yield return Eye(0,16,1); yield return Tap(Key.I); yield return new WaitForSeconds(1); yield return Shot("37-bag"); yield return Tap(Key.Escape);
        yield return Tap(Key.N); yield return new WaitForSeconds(1.2f); yield return Shot("38-map"); yield return Tap(Key.Escape);
        yield return Tap(Key.B); yield return new WaitForSeconds(.5f); Tab(false,true); yield return new WaitForSeconds(1); yield return Shot("39-ladder-done"); yield return Tap(Key.Escape);
        // Evening light from the lanterns, in the village and at the kiln.
        yield return Hour(21); if(forge) { Give(Item.Ore,10); Give(Item.Coal,10); var s=forge.Site; Put(s.access.position,s.access.eulerAngles.y); yield return null; yield return null; Debug.Log("TOUR night iron "+host.Craft(Me,n)); var t=forge.transform; yield return Cam(t.position-t.forward*6+t.right*3+Vector3.up*2.4f,t.position+Vector3.up*1.1f,2); yield return Shot("40-forge-night"); }
        Put(new Vector3(0,0,2),0); yield return Cam(h.position-h.forward*11-h.right*6+Vector3.up*4.2f,h.position+Vector3.up*1.8f,1.5f); yield return Shot("41-house3-night");
        Debug.Log("TOUR done"); Application.Quit();
    }
    // Only what was put right after the first look: run with -again.
    IEnumerator Again()
    {
        var anvil=host.sites.First(s=>s.kind==SiteKind.Forge && s.Lot<0);
        Give(Item.Ore,30); Give(Item.Coal,60); Give(Item.Lime,8); Give(Item.Board,60); Give(Item.Ingot,20);
        Put(anvil.access.position,anvil.access.eulerAngles.y); yield return Eye(anvil.access.eulerAngles.y,22,1.4f);
        yield return Tap(Key.C); yield return new WaitForSeconds(1.2f); yield return Shot("3-craft-forge"); yield return Tap(Key.Escape);
        int n=System.Array.FindIndex(host.farm.recipes,r=>r.product==Item.Ingot); for(int i=0;i<4;i++) host.Craft(Me,n);
        yield return Cam(new Vector3(5.2f,2.2f,2.2f),new Vector3(9.4f,1.4f,7),6); yield return Shot("4-forge-burns");
        yield return Cam(new Vector3(3,3.4f,-3),new Vector3(12.4f,4.6f,9),1); yield return Shot("4-forge-smoke");
        yield return Tap(Key.B); Hud(true); view.enabled=true; yield return null; if(view.hud.Shown!=GameHud.Panel.Build) yield return Tap(Key.B);
        Tab(false,true); yield return new WaitForSeconds(1.2f); yield return Shot("5-ladder"); yield return Tap(Key.Escape);
        var home=host.Buildings.First(b=>b.Rule.id=="House"); var h=home.transform;
        for(int level=1;level<=2;level++)
        {
            foreach(var p in home.Next.cost) Give(p.item,p.n);
            Put(h.TransformPoint(new Vector3(0,0,-5)),h.eulerAngles.y); yield return null;
            Debug.Log("TOUR improve "+(host.Improve(Me,home)??"ok")); for(int i=0;i<300 && home.Level<level;i++) Go(600);
        }
        yield return Hour(10);
        Put(h.TransformPoint(new Vector3(0,0,-.6f)),h.eulerAngles.y); yield return Eye(h.eulerAngles.y,22,1.8f); yield return Shot("22-house3-inside");
        foreach(var i in new[]{Item.Pick,Item.SteelPick,Item.SteelAxe,Item.Saw,Item.Sickle}) Hold(i); foreach(var i in new[]{Item.Brick,Item.Clay,Item.Oak,Item.Glass}) Hold(i,3);
        Put(new Vector3(0,0,-2),0); yield return Eye(0,16,1); yield return Tap(Key.I); yield return new WaitForSeconds(1); yield return Shot("37-bag"); yield return Tap(Key.Escape);
        var pit=host.sites.First(s=>s.kind==SiteKind.Clay); host.Equip(Me,Item.Pick);
        Put(pit.access.position,pit.access.eulerAngles.y); yield return Eye(pit.access.eulerAngles.y,34,1.4f); yield return Shot("25-clay");
        var room=House.Around(host.sites.First(s=>s.kind==SiteKind.Vein).access.position).transform;
        Put(room.position-room.forward*13,room.eulerAngles.y); yield return Cam(room.position-room.forward*15-room.right*5+Vector3.up*3.4f,room.position+Vector3.up*1.6f,1.4f); yield return Shot("28-adit");
        yield return Cam(room.position+Vector3.up*40-room.forward*30,room.position,1.4f); yield return Shot("32-quarry-above");
        var near=new List<int>(); host.Woods.Collect(SiteKind.Oak,new Vector3(58,0,-42),90,near); host.Equip(Me,Item.SteelAxe);
        foreach(int i in near)
        {
            var at=host.Woods.Place(i); Put(at+Vector3.back*(host.Woods.Girth(i)+.6f),0); yield return null; yield return null;
            if(host.Nearby() is not {} t || !t.TryGetComponent<WorldSite>(out var s) || s.Wild!=i) continue;
            yield return Eye(0,8,1.5f); yield return Shot("33-oak"); Debug.Log("TOUR oak "+host.Interact(Me,t)); yield return new WaitForSeconds(.8f); yield return Eye(35,14,1); yield return Shot("34-oak-work");
            yield return Eye(90,20,1); yield return Shot("34-oak-side"); yield return Eye(180,20,1); yield return Shot("34-oak-behind"); host.StopWork();
            var from=at+new Vector3(-9,0,-14); yield return Cam(new Vector3(from.x,3,from.z),new Vector3(at.x,3.4f,at.z),1); yield return Shot("35-oak-far"); break;
        }
    }
}
