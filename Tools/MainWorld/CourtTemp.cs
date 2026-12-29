// Temporary views of blocks 40 and 41 in a player build: the royal court, the king, the duel, fishing, the rhythm of the pick; with -wide-tour the new lands. CHECK COPY only: copy to Assets/TourTemp, build, run with -court-tour or -wide-tour
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.AI;
using Conclusion.World;
using Object=UnityEngine.Object;
using UnityEngine.UIElements;
public class CourtTemp : MonoBehaviour
{
    static bool Asked(string s)=>Environment.GetCommandLineArgs().Contains(s);
    [RuntimeInitializeOnLoadMethod] static void Begin() { if(Asked("-biz-tour") || Asked("-cap-tour") || Asked("-hold-tour") || Asked("-power-tour") || Asked("-land-tour") || Asked("-court-tour") || Asked("-wide-tour") || Asked("-tap-tour")) DontDestroyOnLoad(new GameObject("court").AddComponent<CourtTemp>().gameObject); }
    const string Me=HamletServer.Owner;
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance|BindingFlags.Static;
    HamletServer host; PlayerView view;
    string pre="k";
    IEnumerator Shot(string n) { yield return null; yield return null; yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/"+pre+"-"+n+".png"); yield return null; yield return null; }
    void Put(Vector3 p,float turn) { host.player.enabled=false; host.player.transform.position=host.land.Rest(p)+Vector3.up*.05f; host.player.transform.rotation=Quaternion.Euler(0,turn,0); host.player.enabled=true; Physics.SyncTransforms(); }
    void Face(Vector3 p,Vector3 to) { var d=to-p; Put(p,Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg); }
    void Set(string f,object v) => typeof(PlayerView).GetField(f,F).SetValue(view,v);
    IEnumerator Eye(float yaw,float pitch,float wait=1) { view.enabled=true; Hud(true); Set("yaw",yaw); Set("pitch",pitch); yield return new WaitForSeconds(wait); }
    IEnumerator Cam(Vector3 from,Vector3 to,float wait=.7f) { view.enabled=false; Hud(false); var c=view.view.transform; from=host.land.Rest(from)+Vector3.up*from.y; to=host.land.Rest(to)+Vector3.up*to.y; c.position=from; c.rotation=Quaternion.LookRotation(to-from); yield return new WaitForSeconds(wait); }
    void Hud(bool on)=>view.hud.Document.rootVisualElement.visible=on;
    object Call(string name,params object[] a)
    {
        var m=typeof(HamletServer).GetMethods(F).First(x=>x.Name==name && x.GetParameters().Length>=a.Length && a.Zip(x.GetParameters(),(v,p)=>v==null || p.ParameterType.IsInstanceOfType(v)).All(q=>q));
        return m.Invoke(m.IsStatic?null:host,m.GetParameters().Select((p,i)=>i<a.Length?a[i]:p.DefaultValue).ToArray());
    }
    void Go(double s)=>Call("Advance",s);
    void Hold(Item i,int n=1)=>typeof(Stock).GetMethod("Add",F).Invoke(host.Bag,new object[]{i,n});
    float Clock=>(float)((host.Seconds/3600+8)%24);
    IEnumerator Hour(float h) { for(int i=0;i<3000 && Mathf.Abs(Mathf.DeltaAngle(Clock*15,h*15))>1.6f;i++) Go(300); yield return new WaitForSeconds(1.5f); }
    Vector3 In(float x,float z)=>host.Within(x,z);
    Trooper[] Crowns=>host.wild.OfType<Trooper>().Where(t=>t.side==Side.Crown && t.gameObject.activeSelf && t.Alive).ToArray();
    static void Hurt(Prey p,float n)=>typeof(Prey).GetMethods(F).First(m=>m.Name=="Wound" && m.GetParameters()[1].ParameterType==typeof(Fighter)).Invoke(p,new object[]{n,null,null});

    IEnumerator Start()
    {
        Application.runInBackground=true; AudioListener.volume=0;
        yield return new WaitForSecondsRealtime(4);
        host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>();
        host.hunt.raid.firstDay=9999;
        yield return Hour(10);
        if(Asked("-biz-tour")) yield return Business(); else if(Asked("-cap-tour")) yield return Capitals(); else if(Asked("-hold-tour")) yield return Holds(); else if(Asked("-power-tour")) yield return Powers(); else if(Asked("-tap-tour")) yield return Rock(); else if(Asked("-land-tour")) yield return Land(); else if(Asked("-wide-tour")) yield return Wide(); else yield return Royal();
        Debug.Log("TOUR done"); Application.Quit();
    }
    IEnumerator Royal()
    {
        yield return Cam(new Vector3(-108,16,-70),new Vector3(-152,2,-93),2); yield return Shot("0-court");
        var gate=In(0,-14); yield return Cam(gate+Vector3.up*2.2f,In(0,20)+Vector3.up*3); yield return Shot("1-gate");
        var war=typeof(HamletServer).GetField("war",F).GetValue(host);
        foreach(var p in (Array)war.GetType().GetField("posts",F).GetValue(war)) if((string)p.GetType().GetField("id",F).GetValue(p)!=HamletServer.Court) p.GetType().GetField("side",F).SetValue(p,Side.Host);
        var man=host.NeighbourNamed("Богдан Хмельницький"); Put(man.transform.position+man.transform.right*1.5f,0); yield return new WaitForSeconds(2.5f);
        foreach(var h in host.Houses.Where(HamletServer.Leads)) { var r=Call("RegardOf",host.Ties,h.Rule.id); r.GetType().GetField("opinion",F).SetValue(r,95f); }
        host.farm.war.leads=20;
        Debug.Log("TOUR lead "+host.Speak(Me,Parley.Lead,man,Array.FindIndex(host.farm.war.posts,p=>p.id==HamletServer.Court))+" "+man.Seen);
        Put(host.MusterOf(Side.Host)+Vector3.forward*3,0);
        for(int i=0;i<400 && host.Campaign.stage==March.Called;i++) { Go(120); if(i%5==0) yield return null; }
        Debug.Log("TOUR stage "+host.Campaign.stage+" "+host.Campaign.goal);
        Time.timeScale=4; float look=0;
        for(float end=Time.realtimeSinceStartup+130;host.Campaign.stage==March.Way && Time.realtimeSinceStartup<end;)
        {
            if(Time.time>look && host.wild.OfType<Trooper>().FirstOrDefault(t=>t.side==Side.Host && t.gameObject.activeSelf && t.Alive) is {} t) { look=Time.time+2; Put(t.transform.position-t.transform.forward*5,0); }
            yield return null;
        }
        Time.timeScale=1; Debug.Log("TOUR stage "+host.Campaign.stage+" court "+host.Campaign.court);
        yield return new WaitForSeconds(2); var flag=host.SpotOf(host.farm.war.posts.First(p=>p.id==HamletServer.Court));
        Face(flag-Vector3.left*7,In(0,10)); host.Hero.GetType().GetProperty("Health",F).SetValue(host.Hero,100f); yield return Eye(270,8,1); yield return Shot("2-battle");
        for(float end=Time.realtimeSinceStartup+90;host.Campaign.court==1 && Time.realtimeSinceStartup<end;) { host.Hero.GetType().GetProperty("Health",F).SetValue(host.Hero,100f); Face(flag+Vector3.right,In(0,10)); foreach(var t in Crowns.Where(t=>!t.royal)) Hurt(t,1000); yield return null; }
        yield return Cam(In(0,-9)+Vector3.up*2.4f,In(0,14)+Vector3.up*2,2); yield return Shot("3-open");
        var king=host.Crowned.transform; yield return new WaitForSeconds(2);
        yield return Cam(king.position-Vector3.up*king.position.y+king.forward*2.3f+Vector3.up*1.75f+king.right*.6f,king.position-Vector3.up*king.position.y+Vector3.up*1.25f); yield return Shot("4-king");
        Face(king.position+king.forward*1.6f,king.position); yield return Eye(king.eulerAngles.y+180,8,1.2f); yield return Shot("5-word");
        host.Interact(Me,king); yield return new WaitForSeconds(2.5f); Face(king.position+king.forward*2.6f,king.position); yield return Eye(host.player.transform.eulerAngles.y,12,.3f); yield return Shot("6-duel");
        for(float end=Time.time+14;Time.time<end && !host.Campaign.sweep;) { host.Hero.GetType().GetProperty("Health",F).SetValue(host.Hero,100f); Face(king.position+king.forward*3f,king.position); yield return null; }
        yield return Eye(host.player.transform.eulerAngles.y,14,.35f); yield return Shot("7-sweep");
        Debug.Log("TOUR court "+host.Campaign.court+" king "+host.Crowned.Health);
        // Fishing.
        Hold(Item.Rod); var mid=new Vector3(-104,0,112); bool found=false;
        for(int a=0;a<72 && !found;a++) for(float d=24;d<46 && !found;d+=.5f)
        {
            var at=host.land.Rest(mid+Quaternion.Euler(0,a*5+90,0)*Vector3.forward*d);
            if((bool)Call("Wet",at) || host.land.Height(at)<-.1f || !NavMesh.SamplePosition(at,out _,.5f,NavMesh.AllAreas)) continue;
            Face(at,mid); found=true;
        }
        yield return new WaitForSeconds(1); Debug.Log("TOUR rod "+host.Equip(Me,Item.Rod)+" water "+host.ByWater);
        host.farm.angling.soonest=host.farm.angling.latest=1.5f; host.Angle(Me,true); host.Angle(Me,false); yield return Eye(host.player.transform.eulerAngles.y,14,2.2f); yield return Shot("8-cast");
        for(float end=Time.time+12;host.Line!=null && host.Line.stage!=Cast.Bite && Time.time<end;) yield return null;
        host.Angle(Me,true); for(float end=Time.time+1.5f;Time.time<end && host.Line!=null;) { host.Angle(Me,host.Line.tension<.5f); yield return null; } yield return Shot("9-reel");
        for(float end=Time.time+30;host.Line!=null && host.Line.stage==Cast.Reel && Time.time<end;) { host.Angle(Me,host.Line.tension<(host.farm.angling.low+host.farm.angling.high)/2); yield return null; }
        yield return new WaitForSeconds(.4f); yield return Shot("10-caught"); yield return new WaitForSeconds(3);
        yield return Rock();
    }
    IEnumerator Rock()
    {
        // The rhythm of the pick.
        var stone=host.sites.First(s=>s && s.kind==SiteKind.Stone && s.units>5); Hold(Item.Pick); host.Equip(Me,Item.Pick);
        for(int i=0;i<12 && !host.Work;i++) { Face(stone.transform.position+Quaternion.Euler(0,i*30,0)*Vector3.forward*1.5f,stone.transform.position); yield return null; host.Hew(Me,true); yield return null; }
        view.enabled=true; Hud(true); Set("yaw",host.player.transform.eulerAngles.y); Set("pitch",18f);
        for(float end=Time.time+9;Time.time<end && (host.Rhythm==null || host.Rhythm.Hits<3);) { host.Hew(Me,true); var b=host.Rhythm; if(b!=null) { int way=Rhythm.Way(b.Age); if(way>0 && Mathf.Abs(Rhythm.Place(b.Age)-b.Middle(way))<b.Half*.5f) host.Tap(Me); } yield return null; }
        host.Hew(Me,true); Debug.Log("TOUR rhythm "+(host.Rhythm!=null)); yield return Shot("11-rhythm");
    }
    // Block 43: the crops, the ring of the field, dishes, the powers and an embassy.
    IEnumerator Powers()
    {
        pre="p"; Debug.Log("TOUR begin "+host.Begin(Me,Side.Host,-1)); view.hud.GetType().GetMethod("Show",F,null,new[]{typeof(GameHud.Panel)},null).Invoke(view.hud,new object[]{GameHud.Panel.None}); yield return new WaitForSeconds(1);
        // The hetman at the Sich.
        Put(new Vector3(-318,0,12),270); yield return new WaitForSeconds(2.5f);
        yield return Cam(new Vector3(-318.6f,2.6f,13.4f),new Vector3(-327.4f,1.5f,16.2f),1); yield return Shot("sich-1");
        yield return Cam(new Vector3(-323.6f,1.8f,14.9f),new Vector3(-327.6f,1.25f,16.4f),1); yield return Shot("sich-2");
        typeof(Stock).GetMethod("Grow",F).Invoke(host.Bag,new object[]{300});
        foreach(var i in new[]{Item.Crumbs,Item.BigFish,Item.FriedFish,Item.Soup,Item.Borscht,Item.Onion,Item.Cabbage,Item.Beet,Item.Hops,Item.Hemp,Item.Bandage,Item.Compost,Item.Mead}) Hold(i,8);
        Hold(Item.Coin,900);
        var crops=new[]{Item.Onion,Item.Cabbage,Item.Beet,Item.Hops,Item.Hemp,Item.Grain}; int n=0;
        var f=host.Fields.Where(x=>x.Lot==host.HomeLot).ToArray(); Debug.Log("TOUR fields "+f.Length);
        foreach(var round in new[]{0,1})
        {
            foreach(var s in f) typeof(Plot).GetMethod("Restore",F).Invoke(s.Plot,new object[]{new PlotData{id=s.name,stage=(int)Phase.Ready,crop=(int)crops[n++%6],last=(int)Item.Beet}});
            var c=f[0].transform.position; if(f.Length>1) c=(c+f[1].transform.position)/2; Put(c+new Vector3(4,0,-5),0); yield return new WaitForSeconds(1.5f);
            yield return Cam(c+new Vector3(3.4f,2.6f,-4.6f),c+Vector3.up*.3f,1); yield return Shot("crops-"+round);
        }
        typeof(Plot).GetMethod("Restore",F).Invoke(f[0].Plot,new object[]{new PlotData{id=f[0].name,stage=0,last=(int)Item.Beet}});
        Face(f[0].access.position,f[0].transform.position+Vector3.forward*.01f); yield return Eye(0,30,1); view.hud.GetType().GetMethod("OpenField",F).Invoke(view.hud,new object[]{f[0]}); yield return new WaitForSeconds(1); yield return Shot("ring"); view.hud.CloseMenu();
        view.hud.Toggle(GameHud.Panel.Bag); yield return new WaitForSeconds(1); yield return Shot("bag"); view.hud.Toggle(GameHud.Panel.Bag);
        for(int i=0;i<60;i++) Go(3600);
        yield return Hour(10); view.hud.Toggle(GameHud.Panel.Realm); view.hud.GetType().GetField("powers",F).SetValue(view.hud,true); view.hud.GetType().GetField("drawn",F).SetValue(view.hud,0); yield return new WaitForSeconds(1); yield return Shot("powers");
        foreach(var v in view.hud.Document.rootVisualElement.Query<ScrollView>().ToList()) v.scrollOffset=new Vector2(0,9999);
        yield return new WaitForSeconds(.5f); yield return Shot("news"); view.hud.Toggle(GameHud.Panel.Realm);
        IEnumerator Talk(string home,string shot)
        {
            var man=host.folk.First(x=>x.home==home); Face(man.transform.position+man.transform.forward*1.6f,man.transform.position); yield return Eye(man.transform.eulerAngles.y+180,8,2);
            view.hud.GetType().GetMethod("OpenFolk",F).Invoke(view.hud,new object[]{man}); yield return new WaitForSeconds(1);
            foreach(var v in view.hud.Document.rootVisualElement.Query<ScrollView>().ToList()) v.scrollOffset=new Vector2(0,shot=="council"?760:0);
            yield return new WaitForSeconds(.6f); yield return Shot(shot);
        }
        ((Regard)Call("RegardOf",typeof(HamletServer).GetField("ties",F).GetValue(host),"Hetman")).opinion=70; yield return Talk("Hetman","council");
        var hetman=host.folk.First(x=>x.home=="Hetman"); Debug.Log("TOUR envoy "+host.Speak(Me,Parley.Envoy,hetman,(int)Side.Tsar)); view.hud.CloseMenu();
        var tsar=host.folk.First(x=>x.home=="Voivode"); Face(tsar.transform.position+tsar.transform.forward*1.6f,tsar.transform.position); yield return new WaitForSeconds(2); Debug.Log("TOUR gift "+host.Speak(Me,Parley.Speech,tsar,0)); yield return Talk("Voivode","embassy");
        view.hud.GetType().GetMethod("Show",F,null,new[]{typeof(GameHud.Panel)},null).Invoke(view.hud,new object[]{GameHud.Panel.Study}); yield return new WaitForSeconds(1); yield return Shot("study"); view.hud.CloseMenu();
        Put(host.office.access.position,0); yield return new WaitForSeconds(1); Debug.Log("TOUR enrol "+host.Attend(Me,Lecture.Enrol,(int)Course.Administration)); view.hud.GetType().GetMethod("Show",F,null,new[]{typeof(GameHud.Panel)},null).Invoke(view.hud,new object[]{GameHud.Panel.Study}); yield return new WaitForSeconds(1); yield return Shot("pupil");
    }
    IEnumerator Land()
    {
        pre="l";
        int Lot(string name)=>Array.FindIndex(host.land.lots,l=>l.name==name);
        Vector3 At(int i,float back)=>new(host.land.lots[i].gate.x-host.land.lots[i].inward.x*back,0,host.land.lots[i].gate.y-host.land.lots[i].inward.y*back);
        float Yaw(int i)=>Mathf.Atan2(host.land.lots[i].inward.x,host.land.lots[i].inward.y)*Mathf.Rad2Deg;
        foreach(var (n,name) in new[]{("tsar","Дворики"),("khan","Ковилова"),("sich","Вільна"),("host","Тополина"),("crown","Лугова")}) { int i=Lot(name); Put(At(i,9),Yaw(i)); yield return Eye(Yaw(i),12,1.6f); yield return Shot("lot-"+n); }
        var h=host.Houses.First(x=>x.Rule.id=="Voivode"); var tsar=host.NeighbourNamed("Олексій");
        Face(tsar.transform.position+tsar.transform.forward*1.6f,tsar.transform.position); yield return Eye(tsar.transform.eulerAngles.y+180,8,2); host.Interact(Me,tsar.transform); yield return new WaitForSeconds(1.5f); yield return Shot("talk");
        foreach(var s in Object.FindFirstObjectByType<UIDocument>().rootVisualElement.Query<ScrollView>().ToList()) s.scrollOffset=new Vector2(0,9999);
        yield return new WaitForSeconds(.6f); yield return Shot("talk-end"); view.hud.CloseMenu();
        var ties=typeof(HamletServer).GetField("ties",F).GetValue(host);
        Debug.Log("TOUR "+typeof(HamletServer).GetMethod("Relocate",F).Invoke(host,new object[]{host.Hero,ties,Side.Tsar})); yield return new WaitForSeconds(2);
        int now=host.HomeLot; Put(At(now,8),Yaw(now)); yield return Eye(Yaw(now),14,2.5f); yield return Shot("home");
        var c=host.land.lots[now].at; yield return Cam(new Vector3(c.x-20,16,c.y-24),new Vector3(c.x,0,c.y),1.5f); yield return Shot("home-above");
        view.hud.Toggle(GameHud.Panel.Map); yield return new WaitForSeconds(1.5f); yield return Shot("map");
    }

    // Block 45: the capitals, the khan, the palace with its upper room, the shelves of the merchant.
    static System.Collections.Generic.List<WorldSite> Rooms(Building b)=>(System.Collections.Generic.List<WorldSite>)(typeof(Building).GetField("Rooms",F)?.GetValue(b) ?? typeof(Building).GetProperty("Rooms",F).GetValue(b));
    void High(Vector3 p,float turn) { host.player.enabled=false; host.player.transform.SetPositionAndRotation(p,Quaternion.Euler(0,turn,0)); host.player.enabled=true; Physics.SyncTransforms(); }
    // Block 46: the river, the new places of the court and the Sich, residences, places of business and what their keepers say.
    IEnumerator Business()
    {
        host.Begin(Me,Side.Host,-1); var hud=view.hud; void Window(GameHud.Panel p)=>hud.GetType().GetMethod("Show",F,null,new[]{typeof(GameHud.Panel)},null).Invoke(hud,new object[]{p}); Window(GameHud.Panel.None); host.hunt.raid.firstDay=9999; yield return Hour(10);
        typeof(Stock).GetMethod("Grow",F).Invoke(host.Bag,new object[]{300}); typeof(Stock).GetMethod("Add",F).Invoke(host.Bag,new object[]{Item.Coin,9000}); typeof(Stock).GetMethod("Add",F).Invoke(host.Bag,new object[]{Item.Wood,30});
        foreach(var n in host.GetComponentsInChildren<Neighbour>(true).Concat(FindObjectsByType<Neighbour>(FindObjectsInactive.Include,FindObjectsSortMode.None)).Distinct()) if(host.HomeOf(n)==null) Debug.Log("TOUR nobody's "+n.called+" "+n.home);
        foreach(var (n,from,to) in new[]{("river-n",new Vector3(122,16,330),new Vector3(134,0,240)),("river-m",new Vector3(76,14,-20),new Vector3(100,0,60)),("river-s",new Vector3(128,14,-176),new Vector3(104,0,-260)),
            ("court",new Vector3(-262,22,-20),new Vector3(-324,3,6)),("sich",new Vector3(122,20,-196),new Vector3(172,2,-222)),("sich2",new Vector3(152,6,-222),new Vector3(186,3,-228)),
            ("man-tsar",new Vector3(12,8,318),new Vector3(0,4,342)),("man-khan",new Vector3(10,8,-318),new Vector3(22,4,-342)),("man-sich",new Vector3(164,8,-242),new Vector3(184,4,-232))})
        { Put(new Vector3(from.x,0,from.z),0); yield return new WaitForSeconds(2.5f); yield return Cam(from,to,.6f); yield return Shot("b-"+n); }
        foreach(var p in host.Firms.places)
        {
            var c=host.land.Rest(new Vector3(p.at.x,0,p.at.y)); var q=Quaternion.Euler(0,p.turn,0); Face(c+q*new Vector3(3,0,-6),c); yield return new WaitForSeconds(1.6f);
            yield return Cam(c+q*new Vector3(5.5f,5,-13),c+Vector3.up*1.4f,.5f); yield return Shot("f-"+p.id);
        }
        view.enabled=true; Hud(true);
        foreach(var who in new[]{"Тугай-бей","Мурад","Параска","Рустем"})
        {
            var n=host.NeighbourNamed(who); Face(n.transform.position+n.transform.forward*1.6f,n.transform.position); yield return new WaitForSeconds(1);
            hud.GetType().GetMethod("OpenFolk",F).Invoke(hud,new object[]{n}); yield return new WaitForSeconds(1.2f); yield return Shot("t-"+n.home);
            if(who=="Параска") { var p=host.FirmOf(n); Debug.Log("TOUR buy "+host.Business(Me,FirmAct.Buy,p,host.PriceOf(p))+" supply "+host.Business(Me,FirmAct.Supply,p)); Call("Workday",p,host.StateOf(p)); yield return new WaitForSeconds(1); yield return Shot("t-own"); }
            Window(GameHud.Panel.None);
        }
        hud.Toggle(GameHud.Panel.Map); hud.GetType().GetField("mapZoom",F).SetValue(hud,1f); hud.GetType().GetField("drawn",F).SetValue(hud,0); yield return new WaitForSeconds(1); yield return Shot("b-map");
        Debug.Log("TOUR done"); Application.Quit();
    }

    IEnumerator Capitals()
    {
        host.Begin(Me,host.land.lots[0].side,0); yield return new WaitForSecondsRealtime(6); host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>(); host.hunt.raid.firstDay=9999; view.hud.GetType().GetMethod("Show",F,null,new[]{typeof(GameHud.Panel)},null).Invoke(view.hud,new object[]{GameHud.Panel.None}); yield return Hour(10);
        foreach(var (n,at,to,from) in new[]{("tsar",new Vector3(0,0,302),new Vector3(0,2.2f,326),new Vector3(6,6.5f,300)),("tsar2",new Vector3(9,0,318),new Vector3(-9,1.4f,326),new Vector3(9,4,315)),("khan",new Vector3(22,0,-304),new Vector3(22,2,-326),new Vector3(27.5f,6,-301)),("khan2",new Vector3(28,0,-315),new Vector3(14,1.2f,-326),new Vector3(31,4,-314)),("khan3",new Vector3(30,0,-322),new Vector3(35,1,-317),new Vector3(26.5f,3.2f,-322.5f)),("camels",new Vector3(1,0,-334),new Vector3(-6.6f,.9f,-328.5f),new Vector3(-1,2.4f,-333)),("sich",new Vector3(-304,0,6),new Vector3(-324,1.8f,10),new Vector3(-300.5f,6,0)),("sich2",new Vector3(-316,0,-6),new Vector3(-307,1,-7.5f),new Vector3(-316,4.2f,1)),("crown",In(3,-15),In(0,3)+Vector3.up*3,In(3,-23)+Vector3.up*5),("crown2",In(0,8),In(3,20)+Vector3.up*1.6f,In(-4,6)+Vector3.up*3.4f)})
        { Face(at,new Vector3(to.x,0,to.z)); yield return new WaitForSeconds(3); yield return Cam(host.land.Rest(new Vector3(from.x,0,from.z))+Vector3.up*from.y,to,.6f); yield return Shot("c-"+n); }
        var khan=host.NeighbourNamed("Іслам Ґерай").transform; Face(khan.position+khan.forward*4,khan.position); yield return new WaitForSeconds(2);
        yield return Cam(khan.position+khan.forward*1.9f+khan.right*.7f+Vector3.up*1.5f,khan.position+Vector3.up*1.05f,.5f); yield return Shot("c-khan-face"); yield return Cam(khan.position+khan.forward*2.6f-khan.right*1.8f+Vector3.up*1.5f,khan.position+Vector3.up*.85f,.5f); yield return Shot("c-khan-side");
        var home=host.Buildings.First(b=>b.Lot==0 && b.Rule.id=="House"); while(home.Next!=null) Call("Finish",home); yield return new WaitForSeconds(1);
        Debug.Log("TOUR rooms left "+((System.Collections.Generic.List<WorldSite>)Rooms(home)).Count+" "+string.Join(", ",host.Buildings.Where(b=>b.name.StartsWith(home.name+" ")).Select(b=>b.Rule.id+" "+home.House.transform.InverseTransformPoint(b.transform.position)+" "+(b.transform.eulerAngles.y-home.transform.eulerAngles.y))));
        var t=home.House.transform; float yaw=t.eulerAngles.y; view.enabled=true;
        foreach(var left in Rooms(home))
        {
            var rule=host.farm.build.list.First(b=>b.id=="Room"+left.name.Split(' ')[^1]); typeof(HamletServer).GetField("fitting",F).SetValue(host,true); var why=new System.Collections.Generic.Dictionary<string,int>();
            foreach(float up in new[]{0f,2.9f}) for(float x=-3.6f;x<3.7f;x+=.3f) for(float z=-2.4f;z<2.5f;z+=.3f) foreach(int turn in new[]{0,90,180,270}) { var at=t.TransformPoint(new Vector3(x,up,z)); string w=up+" "+(host.CheckPlace(rule,at,yaw+turn)??"OK"); why[w]=why.TryGetValue(w,out int k)?k+1:1; }
            Debug.Log("TOUR no room for "+left.name+" "+rule.size+": "+string.Join("; ",why.Select(w=>w.Key+"="+w.Value))); typeof(HamletServer).GetField("fitting",F).SetValue(host,false);
        }
        Put(t.TransformPoint(new Vector3(.6f,0,-.4f)),yaw); yield return Eye(yaw,14,1.2f); yield return Shot("h-below"); yield return Eye(yaw+130,14,1.2f); yield return Shot("h-below2"); yield return Eye(yaw,48,1.2f); yield return Shot("h-below3");
        High(t.TransformPoint(new Vector3(1.6f,2.95f,-.6f)),yaw); yield return Eye(yaw,14,1.2f); yield return Shot("h-up"); yield return Eye(yaw+160,14,1.2f); yield return Shot("h-up2"); yield return Eye(yaw,45,1.2f); yield return Shot("h-up3"); Debug.Log("TOUR up "+t.InverseTransformPoint(host.player.transform.position));
        High(t.TransformPoint(new Vector3(-1,1.5f,2.05f)),yaw); yield return Eye(yaw+20,14,1.2f); yield return Shot("h-stairs"); Put(t.TransformPoint(new Vector3(0,0,-9)),yaw); yield return Eye(yaw,8,1); yield return Shot("h-out");
        foreach(var i in new[]{Item.Grain,Item.Fish}) typeof(Stock).GetMethod("Add",F).Invoke(host.Bag,new object[]{i,5}); view.hud.Toggle(GameHud.Panel.Market); yield return new WaitForSeconds(1); yield return Shot("m-all");
        foreach(int k in new[]{1,5}) { view.hud.GetType().GetField("stall",F).SetValue(view.hud,k); yield return new WaitForSeconds(.8f); yield return Shot("m-"+k); }
        Debug.Log("TOUR done"); Application.Quit();
    }

    // Block 44: the holdings, a band, the wagon, the new windows and the map.
    IEnumerator Holds()
    {
        host.Begin(Me,Side.Host,-1); view.hud.GetType().GetMethod("Show",F,null,new[]{typeof(GameHud.Panel)},null).Invoke(view.hud,new object[]{GameHud.Panel.None}); yield return Hour(10);
        typeof(Stock).GetMethod("Grow",F).Invoke(host.Bag,new object[]{300});
        foreach(var id in new[]{"Bor","Steppe","Salt","Forest","Mine","Grave","Hills","Ruins"})
        {
            var l=host.Wilds.places.First(x=>x.id==id); var p=host.SpotOf(l); var way=Quaternion.Euler(0,l.turn,0)*Vector3.forward;
            Face(p+way*22,p); for(float end=Time.time+2.6f;Time.time<end;) { typeof(Fighter).GetProperty("Health",F).SetValue(host.Hero,100f); yield return null; }
            yield return Cam(p+way*13+Vector3.right*3+Vector3.up*3.4f,p+Vector3.up*1.2f,.5f); yield return Shot("h-"+id);
            Debug.Log($"TOUR {id} men {host.wild.OfType<Rover>().Count(r=>r is not Carter && r.gameObject.activeSelf && r.Alive)}");
            if(id is "Bor" or "Salt" or "Mine") typeof(HamletServer).GetMethod("Claim",F,null,new[]{typeof(Fighter),typeof(Lair),typeof(System.Collections.Generic.List<Fighter>)},null).Invoke(host,new object[]{host.Hero,l,new System.Collections.Generic.List<Fighter>{host.Hero}});
        }
        var c=host.Wagon; Debug.Log("TOUR wagon "+c.gameObject.activeSelf+" "+c.transform.position);
        Go(5400); Face(c.transform.position+new Vector3(5,0,0),c.transform.position); yield return new WaitForSeconds(9); Face(c.transform.position+c.transform.right*6,c.transform.position); yield return new WaitForSeconds(1);
        yield return Cam(c.transform.position+c.transform.right*8+c.transform.forward*4+Vector3.up*2.6f,c.transform.position-c.transform.forward*2+Vector3.up*1.2f,.1f); yield return Shot("h-wagon");
        yield return Cam(new Vector3(128,7,-284),new Vector3(108,0,-302),.6f); yield return Shot("h-ford-south"); yield return Cam(new Vector3(156,7,284),new Vector3(136,0,299),.6f); yield return Shot("h-ford-north");
        Put(new Vector3(0,0,-26),0); view.enabled=true; Hud(true); yield return new WaitForSeconds(1); yield return Shot("h-hud");
        view.hud.Toggle(GameHud.Panel.Realm); view.hud.GetType().GetField("holds",F).SetValue(view.hud,true); view.hud.GetType().GetField("drawn",F).SetValue(view.hud,0); yield return new WaitForSeconds(1); yield return Shot("h-holds");
        view.hud.Toggle(GameHud.Panel.Map); view.hud.GetType().GetField("mapZoom",F).SetValue(view.hud,1f); view.hud.GetType().GetField("drawn",F).SetValue(view.hud,0); yield return new WaitForSeconds(1); yield return Shot("h-map");
        Debug.Log("TOUR done"); Application.Quit();
    }
    IEnumerator Wide()
    {
        pre="w";
        void Tell(string s)=>Debug.Log("TOUR "+s+" fps "+(1/Time.smoothDeltaTime).ToString("0"));
        foreach(var (n,x,z,dx,dz) in new[]{("putyvl",0f,322f,34f,-52f),("orkapy",22f,-322f,-34f,52f),("kish",-322f,6f,44f,-26f),("cloister",322f,24f,-42f,-24f),("ruins",290f,-288f,-30f,30f)})
        {
            Put(new Vector3(x+dx*.6f,0,z+dz*.6f),0); yield return new WaitForSeconds(2);
            yield return Cam(new Vector3(x+dx,24,z+dz),new Vector3(x,0,z),1.5f); Tell(n); yield return Shot(n+"-0");
            var gate=new Vector3(x,0,z+Mathf.Sign(dz)*20); if(n is "kish") gate=new Vector3(-291,0,6); if(n=="cloister") gate=new Vector3(293,0,24);
            yield return Cam(gate+Vector3.up*2.3f,new Vector3(x,2,z)); yield return Shot(n+"-1");
        }
        foreach(var n in host.folk.Where(n=>host.HomeOf(n) is {} h && h.Rule.side>Side.Crown).GroupBy(n=>host.HomeOf(n).Rule.id).Select(g=>g.First()))
        {
            var t=n.transform; Put(t.position+t.forward*3,0); yield return new WaitForSeconds(1.6f);
            var p=t.position; p.y=0; yield return Cam(p+t.forward*1.9f+t.right*.5f+Vector3.up*1.65f,p+Vector3.up*1.2f,.5f); yield return Shot("man-"+host.HomeOf(n).Rule.id);
        }
        foreach(var (n,x,z,yaw) in new[]{("tsar",0f,330.4f,0f),("khan",22f,-330.4f,180f),("sich",-327.4f,16f,270f)})
        {
            var q=Quaternion.Euler(0,yaw,0); var m=new Vector3(x,0,z); Put(m+q*new Vector3(4.5f,0,-4),0); yield return new WaitForSeconds(2);
            yield return Cam(m+q*new Vector3(1.5f,0,-15)+Vector3.up*3.2f,m+q*new Vector3(0,0,8)+Vector3.up*4.4f); yield return Shot("court-"+n);
            yield return Cam(m+q*new Vector3(.9f,0,-3.4f)+Vector3.up*1.7f,m+q*new Vector3(0,0,1)+Vector3.up*1.2f); yield return Shot("throne-"+n);
        }
        var chief=host.NeighbourNamed("Іслам Ґерай"); if(chief) { Face(chief.transform.position+chief.transform.forward*1.6f,chief.transform.position); yield return Eye(chief.transform.eulerAngles.y+180,8,2); host.Interact(Me,chief.transform); yield return new WaitForSeconds(1.5f); yield return Shot("talk"); view.hud.CloseMenu(); }
        Put(new Vector3(22,0,-318),0); yield return Eye(0,8,1.5f); yield return Shot("square"); view.hud.Toggle(GameHud.Panel.Map); yield return new WaitForSeconds(1.5f); yield return Shot("map");
        var hud=view.hud.GetType(); hud.GetField("mapZoom",F)?.SetValue(view.hud,1f); hud.GetField("drawn",F).SetValue(view.hud,0); yield return new WaitForSeconds(1); yield return Shot("map-all"); view.hud.Toggle(GameHud.Panel.Map);
        foreach(var (n,x,z,yaw) in new[]{("forest",-290f,290f,40f),("steppe",-150f,-300f,200f),("mine",254f,284f,0f),("road",3f,244f,0f)}) { Put(new Vector3(x,0,z),yaw); yield return Eye(yaw,6,2); Tell(n); yield return Shot(n); }
    }
}
