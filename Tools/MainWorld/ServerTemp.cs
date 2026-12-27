// Temporary check of players on a dedicated server. CHECK COPY only: copy to Assets/TourTemp, build, run with -srvguest N -join 127.0.0.1.
using System.Collections;
using System.Linq;
using UnityEngine;
using Conclusion.World;
using Conclusion.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public class ServerTemp : MonoBehaviour
{
    static string Arg(string k) { var a=System.Environment.GetCommandLineArgs(); int i=System.Array.IndexOf(a,k); return i<0?null:i+1<a.Length?a[i+1]:""; }
    const string Bell="D:/CONCLUSION/Checks/SaveRun-server/raid", Push="D:/CONCLUSION/Checks/SaveRun-server/push", Clock="D:/CONCLUSION/Checks/SaveRun-server/clock";
    // On the server: a raid on the homestead whose number a player has written down. Days of waiting are not for a check.
    [RuntimeInitializeOnLoadMethod] static void Watch() { if(Arg("-server")==null) return; var g=new GameObject("srvraid"); DontDestroyOnLoad(g); g.AddComponent<Ringer>(); }
    sealed class Ringer : MonoBehaviour
    {
        void Update()
        {
            if(Time.frameCount%30!=0) return;
            // Puts one guest on the other side of a fence, as if the two computers did not agree about a step.
            if(System.IO.File.Exists(Push)) { var t=System.IO.File.ReadAllText(Push).Split(' '); System.IO.File.Delete(Push); var id=typeof(Visitor).GetField("Id",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic); var v=FindObjectsByType<Visitor>().First(x=>(string)id.GetValue(x)==t[0]); var b=v.GetComponent<CharacterController>(); b.enabled=false; v.transform.position=new Vector3(float.Parse(t[1],System.Globalization.CultureInfo.InvariantCulture),v.transform.position.y,float.Parse(t[2],System.Globalization.CultureInfo.InvariantCulture)); b.enabled=true; Debug.Log("TOUR server push "+v.transform.position); }
            // Moves the clock of the world to an hour of the next day or of this one.
            if(System.IO.File.Exists(Clock)) { double hour=double.Parse(System.IO.File.ReadAllText(Clock),System.Globalization.CultureInfo.InvariantCulture); System.IO.File.Delete(Clock); var h=FindAnyObjectByType<HamletServer>(); double wait=(hour-(h.Seconds/3600+8)%24+24)%24*3600; typeof(HamletServer).GetMethod("Advance",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public).Invoke(h,new object[]{wait}); Debug.Log("TOUR server clock "+hour+" cash "+h.Market.Cash+" away "+h.Market.Away); }
            if(!System.IO.File.Exists(Bell)) return; int lot=int.Parse(System.IO.File.ReadAllText(Bell)); System.IO.File.Delete(Bell);
            Debug.Log("TOUR server raid "+lot+" "+typeof(HamletServer).GetMethod("StartRaid",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(FindAnyObjectByType<HamletServer>(),new object[]{2,-1,lot}));
        }
    }
    [RuntimeInitializeOnLoadMethod] static void Go() { if(Arg("-srvguest")==null) return; var g=new GameObject("srvtour"); DontDestroyOnLoad(g); g.AddComponent<ServerTemp>(); }
    HamletServer host; PlayerView view; string me;
    IEnumerator Shot(string n) { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/s-"+me+"-"+n+".png"); yield return null; yield return null; }
    IEnumerator Until(string what,System.Func<bool> f,float t) { for(float e=Time.realtimeSinceStartup+t;!f() && Time.realtimeSinceStartup<e;) yield return null; Debug.Log("TOUR "+(f()?"ok ":"TIMEOUT ")+what); }
    void State(string when)=>Debug.Log("TOUR state "+when+": window "+view.hud.Shown+" focus "+Application.isFocused+" W "+Keyboard.current.wKey.isPressed+" keyboards "+InputSystem.devices.Count(d=>d is Keyboard)+" down "+host.Helpless+" near "+(host.Nearby()?host.Nearby().name:"-")+" at "+host.player.transform.position);
    void Press(params Key[] k) => InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(k));
    IEnumerator Go(Vector3 at,float near,float limit)
    {
        var path=new UnityEngine.AI.NavMeshPath(); UnityEngine.AI.NavMesh.SamplePosition(at,out var goal,3,UnityEngine.AI.NavMesh.AllAreas); UnityEngine.AI.NavMesh.SamplePosition(host.player.transform.position,out var from,3,UnityEngine.AI.NavMesh.AllAreas);
        UnityEngine.AI.NavMesh.CalculatePath(from.position,goal.position,UnityEngine.AI.NavMesh.AllAreas,path); int k=0; var stood=host.player.transform.position; float moved=Time.time;
        for(float e=Time.time+limit;Time.time<e && k<path.corners.Length;)
        {
            // A person who does not get further looks for another way.
            if(Vector3.Distance(stood,host.player.transform.position)>.6f) { stood=host.player.transform.position; moved=Time.time; }
            if(Time.time-moved>1.5f) { moved=Time.time; UnityEngine.AI.NavMesh.SamplePosition(stood,out from,3,UnityEngine.AI.NavMesh.AllAreas); UnityEngine.AI.NavMesh.CalculatePath(from.position,goal.position,UnityEngine.AI.NavMesh.AllAreas,path); k=0; Debug.Log("TOUR stood at "+stood); if(path.corners.Length==0) break; }
            var to=path.corners[k]-host.player.transform.position; to.y=0;
            if(to.magnitude<(k==path.corners.Length-1?near:.45f)) { k++; continue; }
            view.yaw=Mathf.Atan2(to.x,to.z)*Mathf.Rad2Deg; Press(Key.W,Key.LeftShift); yield return null;
        }
        Press(); yield return null;
    }
    IEnumerator Tap(Key k) { Press(k); yield return null; yield return null; Press(); yield return null; }
    void Home(string when)=>Debug.Log("TOUR home "+when+": lot "+host.MyLot+" "+(host.MyLot<0?"-":host.land.lots[host.MyLot].name)+" room "+host.Store.Capacity+" wood "+host.Store[Item.Wood]+" boards "+host.Store[Item.Board]+" seeds "+host.Store[Item.Seeds]+" food "+host.Store[Item.Food]+" buildings "+string.Join(",",host.Buildings.Where(b=>b.Lot==host.MyLot).Select(b=>b.Rule.id+(b.Ready?"":"*")+(b.Site && b.Site.Plot!=null?":"+b.Site.Plot.Stage:"")))+" estates "+string.Join(",",host.Estates.Select(e=>e.Lot+":"+e.Name)));
    void Kin(string when)=>Debug.Log("TOUR kin "+when+": all "+host.family.Length+" mine "+string.Join("; ",host.Household.Select(r=>r.Name+" "+r.GetComponent<VillagerPose>().visual.outfit.name+(r.gameObject.activeSelf?"":" unseen")+" food "+r.State.Satiety.ToString("0")+" rest "+r.State.Energy.ToString("0")+" health "+r.State.Health.ToString("0")+" mood "+r.Nature.Mood.ToString("0")+" ["+host.StateOf(r)+"] "+r.Does+" got "+r.Collected+" from home "+Vector3.Distance(r.transform.position,host.Hearth(r.Lot).access.position).ToString("0")))+" neighbours near "+host.family.Count(r=>r.gameObject.activeSelf && !host.Ours(r.Lot)));
    // Everything the player is told, once.
    IEnumerator Hear() { string last=null; for(;;) { if(host.Notice!=last) { last=host.Notice; Debug.Log("TOUR told "+last); } yield return null; } }
    // Finds room near the player and builds there.
    IEnumerator Raise(string id,bool wait)
    {
        var rule=host.farm.build.list.First(b=>b.id==id); string no="no place"; var man=host.player.transform.position;
        for(int i=0;i<200 && no!=null;i++) { var at=man+Quaternion.Euler(0,i*30,0)*Vector3.forward*(2+i/12*.35f); no=host.CheckPlace(rule,at,0); if(no==null) no=host.Build(HamletServer.Owner,id,at,0); }
        Debug.Log("TOUR build "+id+" "+(no??"asked")); if(no!=null) yield break;
        yield return Until("stands "+id,()=>host.Buildings.Any(b=>b.Lot==host.MyLot && b.Rule.id==id),5);
    }
    // The nearest tree, bush or boulder of the forest, from the first stroke to the stump.
    IEnumerator Fell(SiteKind what,string shot)
    {
        var woods=host.Woods; var at=host.player.transform.position; var ids=new System.Collections.Generic.List<int>(); woods.Collect(what,at,130,ids); if(ids.Count==0) { Debug.Log("TOUR TIMEOUT no "+what); yield break; }
        ids=ids.OrderBy(i=>Vector3.Distance(woods.Place(i),at)).ToList(); int id=ids[what==SiteKind.Timber?System.Math.Min(6,ids.Count-1):0]; var away=(at-woods.Place(id)).normalized; Debug.Log("TOUR "+what+" "+ids.Count+" around, the nearest "+Vector3.Distance(woods.Place(id),at).ToString("0")+" m, felled "+woods.Felled);
        yield return Go(woods.Place(id)+away*(woods.Girth(id)+.8f),.4f,45); WorldSite site=null;
        yield return Until("near a wild "+what,()=>{ var t=host.Nearby(); return t && t.TryGetComponent(out site) && site.Wild>=0; },3); if(!site || site.Wild<0) { State("no wild place"); yield break; }
        id=site.Wild; var kind=site.kind; var item=site.Product; int had=host.Bag[item]; var to=woods.Place(id)-host.player.transform.position; view.yaw=Mathf.Atan2(to.x,to.z)*Mathf.Rad2Deg+38; view.pitch=14; view.distance=9; yield return null;
        // A tree with the axe in the hand and the button held, the rest with E.
        bool axe=kind==SiteKind.Timber;
        if(axe) { if(host.InHand!=Item.Axe) yield return Tap(Key.Digit1); yield return Until("axe in the hand",()=>host.InHand==Item.Axe,3); Hold(true); } else yield return Tap(Key.E);
        yield return Until("works at a wild "+kind,()=>host.Work && host.Work.Wild==id,5); yield return new WaitForSeconds(1.5f); yield return Shot(shot+"-work");
        float began=Time.time; for(float e=Time.time+60;!woods.Gone(id) && Time.time<e;) yield return null;
        if(axe) { Hold(false); Debug.Log("TOUR held the button for "+(Time.time-began).ToString("0.0")+" s"); }
        yield return new WaitForSeconds(1.05f); yield return Shot(shot+"-falls"); yield return new WaitForSeconds(4); yield return Shot(shot+"-stump");
        Debug.Log("TOUR "+(woods.Gone(id)?"ok ":"TIMEOUT ")+"cut "+kind+" "+id+": "+item+" "+had+" now "+host.Bag[item]+" felled "+woods.Felled);
        if(!axe) yield break;
        // Two logs go to the ground and come back.
        int logs=host.Bag[Item.Wood], heaps=host.Packs.Count; Debug.Log("TOUR throws "+host.Drop(HamletServer.Owner,Item.Wood,2)); yield return Until("a heap lies there",()=>host.Packs.Any(b=>b.Free && b.Goods[Item.Wood]==2) && host.Bag[Item.Wood]==logs-2,4); yield return Shot(shot+"-heap");
        if(host.Work) yield return Tap(Key.E); var heap=host.Packs.OrderBy(b=>Vector3.Distance(b.transform.position,host.player.transform.position)).FirstOrDefault();
        if(heap) { yield return Until("offers the heap",()=>host.Nearby()==heap.transform,2); yield return Tap(Key.E); yield return Until("the logs are back",()=>host.Bag[Item.Wood]==logs,4); }
    }
    void Hold(bool on) => InputSystem.QueueStateEvent(Mouse.current,new MouseState{position=new Vector2(Screen.width/2,Screen.height/2)}.WithButton(MouseButton.Left,on));
    void Herds(string when)
    {
        var me=host.player.transform.position; var seen=host.wild.Where(p=>p.gameObject.activeSelf && p.Alive && !(p is Bandit)).OrderBy(p=>Vector3.Distance(p.transform.position,me)).ToArray();
        Debug.Log("TOUR herds "+when+": sees "+seen.Length+" of "+host.wild.Length+" deer "+seen.Count(p=>p.deer)+" boar "+seen.Count(p=>p.Breed=="Boar")+" predators "+seen.Count(p=>p.wolf || p.bear)+(seen.Any(p=>p.deer)?" nearest deer "+Vector3.Distance(seen.First(p=>p.deer).transform.position,me).ToString("0")+" m":""));
    }
    // Walks at a herd until it runs away together.
    IEnumerator Stalk()
    {
        Herds("near home"); var me=host.player.transform; var deer=host.wild.Where(p=>p.deer && p.Alive && p.gameObject.activeSelf).OrderBy(p=>Vector3.Distance(p.transform.position,me.position)).FirstOrDefault(); if(!deer) { Debug.Log("TOUR TIMEOUT no deer in sight"); yield break; }
        yield return Go(deer.transform.position+(me.position-deer.transform.position).normalized*20,2,45); view.pitch=12; view.distance=7; yield return Shot("8-deer-calm");
        bool ran=false; for(float e=Time.time+25;!ran && Time.time<e;) { yield return Go(deer.transform.position,3,.6f); ran=host.wild.Any(p=>p.deer && p.Mood==Mood.Flee && Vector3.Distance(p.transform.position,me.position)<40); }
        yield return new WaitForSeconds(.5f); yield return Shot("8-deer-runs"); int together=host.wild.Count(p=>p.deer && p.herd==deer.herd && p.Alive && p.Mood==Mood.Flee); Debug.Log("TOUR "+(ran?"ok ":"TIMEOUT ")+"the herd runs, together "+together+" pace "+deer.Pace.ToString("0.0")+" harmed "+host.Harmed);
    }
    void Tasks(string when)=>Debug.Log("TOUR tasks "+when+": reputation "+host.Reputation.ToString("0")+" done "+host.QuestsDone+" mine "+string.Join(", ",host.Quests.Where(q=>q.taken).Select(q=>q.Key+" "+host.QuestCount(q)+"/"+q.need+" left h "+((q.until-host.Seconds)/3600).ToString("0")))+" board "+string.Join(", ",host.Quests.Where(q=>!q.taken).Select(q=>q.Key+" t"+q.tier))+" others "+string.Join(", ",host.Promises.Select(p=>p.name+" "+p.quest.Key)));
    // Takes a task from the board by the stall, as a player does.
    IEnumerator Promise()
    {
        int seat=int.Parse(Arg("-srvguest")); yield return Go(host.trader.access.position+new Vector3((seat-6)*.7f,0,seat%2*-.7f),.4f,40); yield return Until("at the stall",()=>host.AtMarket,5);
        yield return Until("a task on the board",()=>host.Quests.Any(q=>!q.taken && q.tier<=host.MostTier),100);
        yield return Tap(Key.J); yield return new WaitForSeconds(.6f); yield return Shot("e1-board"); Tasks("seen");
        for(int go=0;go<4 && !host.Quests.Any(q=>q.taken);go++)
        {
            var q=host.Quests.Where(x=>!x.taken && x.tier<=host.MostTier).OrderByDescending(x=>x.Far).FirstOrDefault(); if(q==null) { yield return new WaitForSeconds(12); continue; }
            Debug.Log("TOUR takes "+q.Key+" "+(host.TakeQuest(HamletServer.Owner,q.id)??"asked")); yield return new WaitForSeconds(1);
        }
        yield return Until("has a task",()=>host.Quests.Any(q=>q.taken),1); yield return Shot("e2-taken"); yield return Tap(Key.J); Tasks("taken");
        yield return Tap(Key.N); yield return new WaitForSeconds(.5f); yield return Shot("e3-map"); yield return Tap(Key.N);
        // The shortest way on the walking map leads over a crate, a player walks round it.
        yield return Go(new Vector3(0,0,-6),1,20);
    }
    void Woods(string when)
    {
        var ids=new System.Collections.Generic.List<int>(); foreach(var k in new[]{SiteKind.Timber,SiteKind.Berries,SiteKind.Stone}) host.Woods.Collect(k,Vector3.zero,400,ids);
        long sum=0; foreach(int i in ids) sum+=(long)i*i; Debug.Log("TOUR woods "+when+": standing "+ids.Count+" felled "+host.Woods.Felled+" sum "+sum);
    }
    IEnumerator Start()
    {
        int n=int.Parse(Arg("-srvguest")); me="p"+n;
        Application.runInBackground=true; InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        if(Keyboard.current==null) InputSystem.AddDevice<Keyboard>();
        InputSystem.EnableDevice(Keyboard.current); // a window that opens behind the others starts with it off
        yield return Until("on the server",()=>{ var h=FindAnyObjectByType<HamletServer>(); return h && h.Visiting && h.family[0].State!=null; },40);
        host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>();
        yield return new WaitForSeconds(1);
        int all=int.Parse(Arg("-all") ?? "4");
        Debug.Log("TOUR where "+Link.Current.Whereabouts+" food "+host.Bag[Item.Food]+" wood "+host.Bag[Item.Wood]+" coins "+host.Bag[Item.Coin]+" at "+host.player.transform.position+" clock "+host.Seconds.ToString("0"));
        if(Arg("-back")!=null) { yield return new WaitForSeconds(3); Tasks("back"); Woods("back"); Herds("back"); Home("back"); yield return Until("family at home",()=>host.Household.Length==2 && host.Household.All(r=>host.StateOf(r)!=""),6); Kin("back"); view.hud.Toggle(GameHud.Panel.Orders); yield return new WaitForSeconds(.5f); yield return Shot("5-orders"); view.hud.Toggle(GameHud.Panel.Orders); view.hud.Toggle(GameHud.Panel.Bag); yield return new WaitForSeconds(.5f); yield return Shot("5-bag"); view.hud.Toggle(GameHud.Panel.Bag); yield return new WaitForSeconds(3); yield return Shot("5-back"); Debug.Log("TOUR done"); Application.Quit(); yield break; }
        yield return Until("everybody",()=>Link.Current.People==all,30); StartCoroutine(Hear());
        yield return new WaitForSeconds(1); view.pitch=18; view.distance=7; yield return Shot("1-arrived");
        view.hud.Toggle(GameHud.Panel.Together); yield return new WaitForSeconds(.4f); yield return Shot("2-window"); view.hud.Toggle(GameHud.Panel.Together);
        if(n==3)
        {
            yield return Go(new Vector3(-10.97f,0,-10.2f),.3f,25); yield return new WaitForSeconds(1); var here=host.player.transform.position;
            System.IO.File.WriteAllText(Push,Arg("-player")+" "+here.x.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture)+" "+(here.z+2.2f).ToString("0.00",System.Globalization.CultureInfo.InvariantCulture)); yield return new WaitForSeconds(.5f); Debug.Log("TOUR half a second later "+host.player.transform.position); yield return new WaitForSeconds(2.5f);
            Debug.Log("TOUR pushed from "+here+" now "+host.player.transform.position); yield return Go(host.trader.access.position,1.5f,25); Debug.Log("TOUR walks away "+Vector3.Distance(host.player.transform.position,host.trader.access.position).ToString("0.0"));
        }
        // Everybody goes to a tree of his own and works.
        var trees=host.sites.Where(s=>s.kind==SiteKind.Timber && s.units>2).OrderBy(s=>s.access.position.sqrMagnitude).ToArray(); var tree=trees[n%trees.Length];
        var began=host.player.transform.position; State("before");
        StartCoroutine(Later()); IEnumerator Later() { yield return new WaitForSeconds(2); if(!Keyboard.current.wKey.isPressed) Debug.LogError("TOUR INVALID keys do not reach this window, this run says nothing about walking"); State("walks "+Vector3.Distance(began,host.player.transform.position).ToString("0.0")); }
        yield return Go(tree.access.position,.5f,25);
        State("at the tree");
        yield return Until("near the tree",()=>host.Nearby()==tree.transform,3);
        Press(Key.E); yield return null; yield return null; Press();
        State("pressed E");
        yield return Until("works",()=>host.Work,5); yield return new WaitForSeconds(2); yield return Shot("3-work");
        yield return Until("wood",()=>host.Bag[Item.Wood]>0,40);
        if(n>=4) yield return Promise();
        // Everybody walks to a piece of land of his own, far from the others.
        var lot=host.land.lots[(n-1)%host.land.lots.Length]; yield return Go(host.land.Rest(new Vector3(lot.at.x,0,lot.at.y)),1.5f,75);
        Debug.Log("TOUR lot "+lot.name+" from it "+Vector2.Distance(lot.at,new Vector2(host.player.transform.position.x,host.player.transform.position.z)).ToString("0.0")+" animals here "+host.wild.Count(w=>w.gameObject.activeSelf)+" of "+host.wild.Length);
        view.pitch=16; view.distance=8; yield return new WaitForSeconds(1); yield return Shot("4-free");
        // Settles with the same key a player uses, then builds, moves things, crafts and sows.
        yield return Tap(Key.E); yield return new WaitForSeconds(.6f); yield return Shot("4-ask"); yield return Tap(Key.E);
        yield return Until("settled",()=>host.Settled && host.Buildings.Any(b=>b.Lot==host.MyLot && b.Ready),6); Home("settled");
        var chest=host.Buildings.FirstOrDefault(b=>b.Lot==host.MyLot && b.Rule.gift); if(!chest) { Debug.LogError("TOUR no chest"); Application.Quit(); yield break; }
        yield return new WaitForSeconds(1); yield return Shot("5-settled");
        // The family: a word, an order, and work.
        yield return Until("the family has come",()=>host.Household.Length==2 && host.Household.All(r=>r.gameObject.activeSelf && host.StateOf(r)!=""),6); Kin("came");
        if(host.Household.Length==2)
        {
            var one=host.Household[0]; var two=host.Household[1];
            Debug.Log("TOUR follow "+host.Command(HamletServer.Owner,one,"Follow")); yield return Until("follows",()=>one.Does==Act.Escort,5);
            yield return Until("comes close",()=>Vector3.Distance(one.transform.position,host.player.transform.position)<5,25);
            var to=one.transform.position-host.player.transform.position; view.yaw=Mathf.Atan2(to.x,to.z)*Mathf.Rad2Deg; view.pitch=12; view.distance=5; yield return new WaitForSeconds(.4f); yield return Shot("5-follows");
            yield return Tap(Key.F1); yield return new WaitForSeconds(.8f); yield return Shot("5-talk"); yield return Until("listens",()=>one.Listening,1); yield return Tap(Key.Escape); yield return null;
            view.pitch=16; view.distance=8; int gifts=host.Bag[Item.Food]; if(gifts>0) { var no=host.Gift(HamletServer.Owner,one,Item.Food); Debug.Log("TOUR gift "+(no??"given")); yield return Until("the gift is taken",()=>host.Bag[Item.Food]==gifts-1,3); }
            Debug.Log("TOUR work "+host.Command(HamletServer.Owner,one,nameof(SiteKind.Timber))); yield return Until("goes to work",()=>one.Does!=Act.Escort,5);
            var theirs=host.family.FirstOrDefault(r=>!host.Ours(r.Lot)); if(theirs) Debug.Log("TOUR a stranger obeys "+host.Command(HamletServer.Owner,theirs,"Follow"));
        }
        yield return Go(chest.Site.access.position,.4f,20); yield return new WaitForSeconds(.4f); State("at the chest"); yield return Shot("5-chest");
        yield return Tap(Key.E); yield return new WaitForSeconds(.6f); int had=host.Store[Item.Wood], mine=host.Bag[Item.Wood];
        Debug.Log("TOUR move "+host.Transfer(HamletServer.Owner,Item.Count,true,1)); yield return Until("moved",()=>host.Store[Item.Wood]==had+mine && host.Bag[Item.Wood]==0,3); yield return Shot("5-stores"); view.hud.Toggle(view.hud.Shown); yield return null;
        yield return Raise("Field",false); yield return Raise("Bench",false);
        view.hud.Toggle(GameHud.Panel.Build); yield return new WaitForSeconds(.5f); yield return Shot("6-build"); view.hud.Toggle(GameHud.Panel.Build);
        yield return new WaitForSeconds(1); Home("built"); yield return Shot("6-lot");
        var field=host.Buildings.FirstOrDefault(b=>b.Lot==host.MyLot && b.Field);
        if(field)
        {
            yield return Until("the field is ready",()=>field.Ready,60);
            if(field.Ready)
            {
                yield return Go(field.Site.access.position,.4f,20); if(host.Nearby()!=field.transform) { Debug.Log("TOUR steps into the field, before it was "+host.Nearby()); yield return Go(field.transform.position,.8f,10); } yield return Until("near the field",()=>host.Nearby()==field.transform,3); int seeds=host.Store[Item.Seeds];
                yield return Tap(Key.E); yield return Until("sows",()=>host.Work==field.Site,5); yield return new WaitForSeconds(3); yield return Shot("6-sows"); Debug.Log("TOUR seeds "+seeds+" now "+host.Store[Item.Seeds]);
            }
        }
        if(n>2) yield return Fell(SiteKind.Timber,"8-tree"); if(n>2 && n%2==0) yield return Fell(SiteKind.Berries,"8-bush"); else if(n>2) yield return Fell(SiteKind.Stone,"8-rock");
        if(n>=5) yield return Stalk();
        view.hud.Toggle(GameHud.Panel.Map); yield return new WaitForSeconds(.5f); yield return Shot("7-map"); view.hud.Toggle(GameHud.Panel.Map); Kin("later");
        view.hud.Toggle(GameHud.Panel.Orders); yield return new WaitForSeconds(.5f); yield return Shot("7-orders"); view.hud.Toggle(GameHud.Panel.Orders);
        if(n==1 && field)
        {
            // The first one stays for the whole work: boards from his own bench, corn from his own field.
            yield return Until("sown",()=>field.Site.Plot.Stage==Phase.Growing,60);
            var bench=host.Buildings.First(b=>b.Lot==host.MyLot && b.Rule.id=="Bench"); yield return Until("the bench is ready",()=>bench.Ready,60); yield return Go(bench.Site.access.position,.4f,20); yield return new WaitForSeconds(.5f);
            int planks=host.Store[Item.Board]; view.hud.Toggle(GameHud.Panel.Craft); yield return new WaitForSeconds(.5f); Debug.Log("TOUR craft "+host.Craft(HamletServer.Owner,System.Array.FindIndex(host.farm.recipes,r=>r.product==Item.Board))); yield return new WaitForSeconds(1.5f); yield return Shot("8-craft"); view.hud.Toggle(GameHud.Panel.Craft);
            yield return Until("boards",()=>host.Store[Item.Board]>planks,60);
            yield return Go(chest.Site.access.position,.4f,20); foreach(var k in host.Household) Debug.Log("TOUR guard "+k.Name+" "+host.Command(HamletServer.Owner,k,"Guard"));
            yield return Until("the family is here",()=>host.Household.All(k=>k.Does==Act.Guard && Vector3.Distance(k.transform.position,host.player.transform.position)<9),40); Home("before the raid"); Kin("before the raid"); System.IO.File.WriteAllText(Bell,host.MyLot.ToString());
            yield return Until("the bell",()=>host.RaidOn(host.MyLot),10); yield return new WaitForSeconds(.6f); yield return Shot("r1-bell");
            view.hud.Toggle(GameHud.Panel.Map); yield return new WaitForSeconds(.5f); yield return Shot("r2-map"); view.hud.Toggle(GameHud.Panel.Map);
            System.Func<Bandit> thief=()=>host.wild.OfType<Bandit>().Where(b=>b.gameObject.activeSelf && b.Alive).OrderBy(b=>Vector3.Distance(b.transform.position,host.player.transform.position)).FirstOrDefault();
            yield return Until("robbers in sight",()=>thief() && Vector3.Distance(thief().transform.position,host.player.transform.position)<16,60); if(host.InHand!=Item.Axe) yield return Tap(Key.Digit1);
            if(thief()) { var way=thief().transform.position-host.player.transform.position; view.yaw=Mathf.Atan2(way.x,way.z)*Mathf.Rad2Deg; view.pitch=14; view.distance=7; } yield return new WaitForSeconds(.3f); yield return Shot("r3-come"); Kin("raid");
            int blows=0; bool shot=false;
            for(float e=Time.time+80;host.RaidOn(host.MyLot) && Time.time<e;)
            {
                var b=thief(); if(!b || host.Helpless) { Press(); yield return null; continue; }
                var way=b.transform.position-host.player.transform.position; way.y=0; view.yaw=Mathf.Atan2(way.x,way.z)*Mathf.Rad2Deg;
                if(way.magnitude>1.8f) { Press(Key.W); yield return null; continue; }
                Press(); yield return null; host.Aim(HamletServer.Owner,way); if(host.Swing(HamletServer.Owner)) blows++; if(blows==2 && !shot) { shot=true; yield return Shot("r4-fight"); } yield return new WaitForSeconds(.4f);
            }
            Press(); yield return Until("the raid is over",()=>!host.Raiding,40); Debug.Log("TOUR blows "+blows+" health "+host.Health.ToString("0")); yield return new WaitForSeconds(.5f); yield return Shot("r5-over"); Home("after the raid"); Kin("after the raid");
            yield return Go(field.Site.access.position,.4f,20); yield return Until("ripe",()=>field.Site.Plot.Stage==Phase.Ready,280); view.yaw+=25; view.pitch=20; yield return new WaitForSeconds(1); yield return Shot("8-ripe");
            yield return Tap(Key.E); yield return Until("reaps",()=>host.Work==field.Site,5); yield return new WaitForSeconds(2); yield return Shot("8-reaps"); yield return Until("grain in the chest",()=>host.Store[Item.Grain]>0,90); Home("harvest"); Kin("harvest"); var busy=host.Household.FirstOrDefault(r=>r.gameObject.activeSelf); if(busy) { yield return Go(busy.transform.position,3,60); var t=busy.transform.position-host.player.transform.position; view.yaw=Mathf.Atan2(t.x,t.z)*Mathf.Rad2Deg; yield return new WaitForSeconds(.5f); yield return Shot("9-kin"); Kin("work"); }
        }
        if(n==2) { yield return Until("hears of the raid",()=>host.Raiding && !host.RaidOn(host.MyLot),200); yield return new WaitForSeconds(.6f); yield return Shot("r1-neighbour"); view.hud.Toggle(GameHud.Panel.Map); yield return new WaitForSeconds(.5f); yield return Shot("r2-neighbour"); view.hud.Toggle(GameHud.Panel.Map); yield return Fell(SiteKind.Timber,"8-tree"); yield return Fell(SiteKind.Berries,"8-bush"); }
        if(n==1)
        {
            void Shop(string when)=>Debug.Log("TOUR market "+when+": cash "+host.Market.Cash+" food "+host.Market.Goods[Item.Food]+" coal "+host.Market.Goods[Item.Coal]+" away "+host.Market.Away+" cart "+FindAnyObjectByType<Cart>().Here+" coins "+host.Bag[Item.Coin]);
            void Buy(Item item,int q)=>Debug.Log("TOUR buys "+item+" "+(host.Trade(HamletServer.Owner,System.Array.FindIndex(host.marketConfig.goods,g=>g.item==item),true,q,false,host.Market.Revision)??"asked"));
            yield return Go(host.trader.access.position,.4f,60); yield return Until("at the market",()=>host.AtMarket,5); Shop("before"); yield return Shot("m0-cart");
            Buy(Item.Food,5); yield return new WaitForSeconds(1); Buy(Item.Coal,3); yield return new WaitForSeconds(1); Shop("after buying"); view.hud.Toggle(GameHud.Panel.Market); yield return new WaitForSeconds(.6f); yield return Shot("m1-market"); view.hud.Toggle(GameHud.Panel.Market);
            System.IO.File.WriteAllText(Clock,"5.1"); yield return Until("the cart leaves",()=>host.Market.Away,10); yield return new WaitForSeconds(1.5f); Shop("morning"); yield return Shot("m2-gone"); view.hud.Toggle(GameHud.Panel.Market); yield return new WaitForSeconds(.6f); yield return Shot("m3-away"); view.hud.Toggle(GameHud.Panel.Market);
            System.IO.File.WriteAllText(Clock,"15.2"); yield return Until("the cart is back",()=>!host.Market.Away,10); yield return new WaitForSeconds(1.5f); Shop("afternoon"); yield return Shot("m4-back");
        }
        if(n==1) yield return Fell(SiteKind.Timber,"8-tree");
        float dt=0, worst=0; int frames=0; for(float e=Time.time+5;Time.time<e;) { frames++; dt+=Time.unscaledDeltaTime; worst=Mathf.Max(worst,Time.unscaledDeltaTime); yield return null; }
        Debug.Log("TOUR fps "+(frames/dt).ToString("0")+" worst ms "+(worst*1000).ToString("0")+" wood "+host.Bag[Item.Wood]+" sees "+string.Join(",",host.Company.Select(c=>c.name))+" at "+host.player.transform.position+" clock "+host.Seconds.ToString("0"));
        Tasks("last"); Debug.Log("TOUR done"); Application.Quit();
    }
}
