using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    // A newcomer who knows nothing but the screen: he goes where the mark of the compass leads, presses keys and the buttons with words on them,
    // and keeps a picture of every step. Started by -firstwalk <folder> on a client with a window.
    public sealed class FirstWalk59 : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Before() { if(Link.Told("-firstwalk")!=null) { Sight.Off=true; HamletServer.Asks=true; SaveFiles.Automatic=true; } }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin()
        {
            if(Link.Told("-firstwalk")==null) return;
            Application.runInBackground=true; Application.SetStackTraceLogType(LogType.Log,StackTraceLogType.None);
            DontDestroyOnLoad(new GameObject("First walk",typeof(FirstWalk59)));
        }
        HamletServer host; GameHud hud; PlayerView eyes; Keyboard keys; string folder; int shot; float began, rush; bool arrived; double went;
        readonly HashSet<Key> held=new();
        StableData S=>host.Hero.Stable;
        Vector3 Here=>host.player.transform.position;
        void Tell(string t)=>Debug.Log($"WALK m{(Time.time-began)/60:0.0} c{(host?host.Bag[Item.Coin]:0)} | {t}");
        static float Flat(Vector3 a,Vector3 b) { a.y=b.y=0; return Vector3.Distance(a,b); }

        IEnumerator Start()
        {
            folder=Link.Told("-firstwalk"); System.IO.Directory.CreateDirectory(folder); rush=float.TryParse(Link.Told("-rush"),out var v)?v:1;
            while(!(FindAnyObjectByType<HamletServer>() is {} h && (h.Visiting || Link.Told("-join")==null) && h.Ready | h.Visiting)) yield return null;
            yield return new WaitForSecondsRealtime(4);
            host=FindAnyObjectByType<HamletServer>(); hud=FindAnyObjectByType<GameHud>(); eyes=host.player.GetComponent<PlayerView>(); began=Time.time; Time.timeScale=rush;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus; keys=InputSystem.AddDevice<Keyboard>("Walk"); keys.MakeCurrent();
            Tell($"wakes at {Here} in {host.MySide}, room {Lands.RoomAt(Here)}, bag {string.Join(" ",Enumerable.Range(0,(int)Item.Count).Where(i=>host.Bag[(Item)i]>0).Select(i=>(Item)i+":"+host.Bag[(Item)i]))}");
            yield return Shot("wakes");
            yield return Link.Told("-mace")!=null?Lifts():Link.Told("-look")!=null?Look():Link.Told("-dress")!=null?Dress():Link.Told("-dyes")!=null?Dyes():Link.Told("-cases")!=null?Cases(int.Parse(Link.Told("-cases"))):Play(); foreach(var k in held.ToArray()) Hold(k,false); yield return Shot("end"); Tell($"OVER own {S.own} letters {S.runs} step {host.TaleNow?.key} went {went:0} m");
            yield return new WaitForSecondsRealtime(2); Time.timeScale=1; Application.Quit();
        }
        // ------------------------------------------------------------ hands
        void Hold(Key k,bool on) { if(on?held.Add(k):held.Remove(k)) InputSystem.QueueStateEvent(keys,new KeyboardState(held.ToArray())); }
        IEnumerator Press(Key k) { Hold(k,true); yield return null; yield return null; yield return null; Hold(k,false); yield return new WaitForSecondsRealtime(.35f); }
        IEnumerator Shot(string name) { yield return null; yield return new WaitForSecondsRealtime(.25f); if(shot<2 && eyes) Tell($"EYE at {eyes.view.transform.position} yaw {eyes.yaw:0} pitch {eyes.pitch:0} far {eyes.distance:0.0} hero {Here} {eyes.Sees67()}"); ScreenCapture.CaptureScreenshot($"{folder}/{shot++:00}_{name}.png"); yield return new WaitForSecondsRealtime(.3f); }
        // Words that are on the screen now. True when the button was there.
        bool Click(string words,string within=null)
        {
            var root=within==null?hud.Document.rootVisualElement:hud.Document.rootVisualElement.Q(within) ?? hud.Document.rootVisualElement; words=Tongue.Say(words);
            bool Seen(VisualElement e) { for(;e!=null;e=e.parent) if(e.resolvedStyle.display==DisplayStyle.None) return false; return true; }
            string Word(VisualElement e)=>(e is TextElement t?t.text:"")+string.Concat(e.Query<Label>().ToList().Select(l=>l.text));
            var b=root.Query<Button>().ToList().FirstOrDefault(x=>x.enabledInHierarchy && Seen(x) && Word(x).Contains(words,StringComparison.OrdinalIgnoreCase));
            if(b==null) { Tell($"NO BUTTON «{words}»"); return false; }
            using(var e=NavigationSubmitEvent.GetPooled()) { e.target=b; b.SendEvent(e); } Tell($"clicks «{words}»"); return true;
        }
        IEnumerator Close() { bool Box()=>hud.Document.rootVisualElement.Q("case60") is {} c && c.resolvedStyle.display!=DisplayStyle.None && c.childCount>0; if(Box()) yield return Press(Key.Escape); for(int i=0;i<3 && (hud.Busy || hud.MenuOpen);i++) yield return Press(Key.Escape); }
        // ------------------------------------------------------------ legs: the view turns to the goal, W is held, Shift to run
        Wayfinder far59; Vector3 aimed59=Vector3.one*9999; readonly List<Vector3> road59=new(); bool found59;
        IEnumerator To(Func<Vector3?> mark,float stop,Func<bool> enough=null)
        {
            arrived=false; var path=new NavMeshPath(); float look=0, limit=Time.time+240, moved=Time.time; var was=Here; Vector3[] way=null; int n=1; var last=Here; var crumbs=new List<Vector3>{Here}; float best=float.MaxValue, better=Time.time; int back=-1;
            while(Time.time<limit)
            {
                if(enough!=null && enough()) { arrived=true; break; }
                if(hud.Telling) { Hold(Key.W,false); yield return Cards(); continue; }
                if(mark() is not {} to) break; if(!Lands.Beyond(Here)) to=host.Outer(to); if(!Lands.Beyond(to)) { float ground=host.land.Height(to); if(Mathf.Abs(to.y-ground)>3) to.y=ground; }
                float left=Flat(Here,to); if(left<stop) { arrived=true; break; }
                went+=Flat(Here,last); last=Here;
                // Nothing gained for a quarter of a minute: he has run into a corner and goes back the way he came.
                if(left<best-4) { best=left; better=Time.time; }
                if(back<0 && Flat(Here,crumbs[^1])>2) crumbs.Add(Here);
                if(back<0 && Time.time-better>15) { back=Mathf.Max(0,crumbs.Count-2); Tell($"turns back at {Here}"); }
                if(back>=0)
                {
                    if(Flat(Here,crumbs[back])<1.4f || Time.time-better>32) back--;
                    if(back<0 || crumbs.Count-back>9) { back=-1; crumbs.Clear(); crumbs.Add(Here); best=float.MaxValue; better=Time.time; look=0; }
                    else { var h=crumbs[back]-Here; h.y=0; eyes.yaw=Mathf.LerpAngle(eyes.yaw,Quaternion.LookRotation(h.sqrMagnitude<.01f?Vector3.forward:h).eulerAngles.y,1-Mathf.Exp(-10*Time.deltaTime)); Hold(Key.W,true); Hold(Key.LeftShift,false); yield return null; continue; }
                }
                // A long road is found as the golden line of the map finds it, the next forty metres of it by the ground itself.
                bool away=left>45 && !Lands.Beyond(Here) && !Lands.Beyond(to);
                if(away) { far59??=new Wayfinder(host.land.half); if((aimed59-to).sqrMagnitude>9) { aimed59=to; far59.Aim(to); } found59=far59.Reach(Here,host.land,road59,out _) && road59.Count>1; }
                if(Time.time>look && (!away || found59))
                {
                    look=Time.time+1.5f; way=null; n=1; var mid=to; if(away) { float sum=0; mid=road59[^1]; for(int i=1;i<road59.Count;i++) { sum+=Flat(road59[i-1],road59[i]); if(sum>40) { mid=road59[i]; break; } } }
                    if(!Lands.Beyond(Here) && NavMesh.SamplePosition(Here,out var a,4,NavMesh.AllAreas) && NavMesh.SamplePosition(mid,out var b,5,NavMesh.AllAreas) && NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path) && path.corners.Length>1 && path.status==NavMeshPathStatus.PathComplete) way=path.corners; else if(away) way=road59.ToArray();
                }
                while(way!=null && n<way.Length-1 && (Flat(Here,way[n])<1 || host.Hero.Rides && Flat(Here,way[n])<3 && NavMesh.SamplePosition(Here,out var foot,1.5f,NavMesh.AllAreas) && !NavMesh.Raycast(foot.position,way[n+1],out _,NavMesh.AllAreas))) n++;
                var d=(way==null?to:way[n])-Here; d.y=0; float yaw=Quaternion.LookRotation(d.sqrMagnitude<.01f?Vector3.forward:d).eulerAngles.y;
                if(Time.time-moved>40) { Tell($"STANDS at {Here} on the way to {to}"); yield return Shot("stands"); moved=Time.time; } if(Time.time-moved>2) { yaw+=Time.time%4<2?70:-70; }
                if((Here-was).sqrMagnitude>1) { was=Here; moved=Time.time; }
                eyes.yaw=Mathf.LerpAngle(eyes.yaw,yaw,1-Mathf.Exp(-10*Time.deltaTime)); Hold(Key.W,Mathf.Abs(Mathf.DeltaAngle(eyes.yaw,yaw))<60); Hold(Key.LeftShift,left>6);
                yield return null;
            }
            Hold(Key.W,false); Hold(Key.LeftShift,false); yield return new WaitForSeconds(.5f);
            if(!arrived) Tell($"DID NOT COME, {(mark() is {} x?host.Gap(Here,x):-1):0} m left at {Here}");
        }
        Vector3? Mark() => hud.Mark59(out var at,out _)?at:null;
        bool Keeper()=>host.Nearby() is {} t && t && t.TryGetComponent<Neighbour>(out var n) && host.LessonMark59() is {} l && Flat(n.transform.position,l)<2;
        string MarkName() => hud.Mark59(out _,out var s)?s:"nothing";
        IEnumerator Cards() { if(!hud.Telling) yield break; yield return Shot("card"); for(int i=0;i<14 && hud.Telling;i++) { yield return new WaitForSecondsRealtime(.5f); yield return Press(Key.Space); } }
        IEnumerator Use(string expected)
        {
            var t=host.Nearby(); Tell($"E at {MarkName()}: hand on {(t?t.name:"nothing")}, mark {(Mark() is {} m?host.Gap(m,Here):-1):0.0} m away"); if(!t) yield return Shot("nothing_"+expected);
            yield return Press(Key.E); yield return new WaitForSecondsRealtime(.6f);
        }
        // Out of the room: a person looks for the door.
        IEnumerator Out()
        {
            if(Lands.RoomAt(Here)<0) yield break;
            var door=host.Doors56.FirstOrDefault(d=>d && d.Out && Flat(d.transform.position,Here)<12); if(!door) { Tell("NO DOOR"); yield break; }
            yield return To(()=>door.transform.position,1.1f,()=>host.Nearby()==door.transform); yield return Shot("door"); yield return Use("door"); yield return new WaitForSeconds(1.5f);
            Tell($"outside at {Here}, door behind {host.Doors56.Where(d=>d && !d.Out).Min(d=>Flat(d.transform.position,Here)):0.0} m"); yield return Shot("outside");
            yield return new WaitForSeconds(3); if(Lands.RoomAt(Here)>=0) Tell("BACK IN THE ROOM");
        }
        // Into the room where the thing is: the door of the inn, E.
        IEnumerator In()
        {
            if(Lands.RoomAt(Here)>=0 || Mark() is not {} m) yield break;
            var door=host.Doors56.Where(d=>d && !d.Out).OrderBy(d=>Flat(d.transform.position,m)).FirstOrDefault(); if(!door || Flat(door.transform.position,m)>1.5f) yield break;
            yield return To(()=>m,.7f,()=>host.Nearby()==door.transform); yield return Shot("inn_door"); yield return Use("inn door"); yield return new WaitForSeconds(1.5f);
            Tell($"room {Lands.RoomAt(Here)} at {Here}"); yield return Shot("room");
        }
        IEnumerator Letter()
        {
            if(!host.Hero.Rides) yield return Press(Key.Digit7);
            yield return To(()=>host.LessonMark59(),1,Keeper); yield return Shot("keeper"); yield return Use("keeper"); yield return Shot("station");
            Click("Робота"); yield return new WaitForSecondsRealtime(.5f); yield return Shot("work"); Click("Повезти"); yield return new WaitForSeconds(1); yield return Close();
            if(S.letter==0) { Tell("NO LETTER: "+host.Notice); yield break; }
            if(!host.Hero.Rides) yield return Press(Key.Digit7); yield return Shot("letter"); float t=Time.time; int pay=S.letterPay, runs=S.runs; double far=went;
            yield return To(Mark,3,()=>S.letter==0); yield return new WaitForSeconds(1); if(S.runs>runs) Tell($"LETTER paid {pay} in {(Time.time-t)/60:0.00} min, {went-far:0} m, {(went-far)/(Time.time-t)*3.6f:0.0} km/h"); yield return Shot("paid");
        }
        // The thing of three owners, on foot and with empty hands: the words of the witnesses, the riddle, the place, the last word. He knows the answers, a person has to find them.
        // Looking round with the mouse alone: no button is ever pressed, and a window gives the cursor back.
        // Block 69: to the mace of Illia Muromets, and all the six steps of it over the wire.
        IEnumerator Lifts()
        {
            host.Stabling(HamletServer.Owner,HorseAct.Tale,-1,0); yield return Cards(); yield return Close(); yield return Out(); yield return Cards(); if(!host.Mace) { Tell("NO MACE"); yield break; }
            yield return To(()=>host.Mace.Before,1.2f); yield return Shot("anvil"); yield return Press(Key.E); yield return Shot("sheet"); Click("Взяти булаву","mace69"); yield return new WaitForSecondsRealtime(1); Tell($"DID take {host.Hero.Mace!=null}"); int shots=0;
            for(float end=Time.realtimeSinceStartup+90;Time.realtimeSinceStartup<end && host.Hero.Stable.mace<MaceRun.Rings;)
            {
                var m=host.Hero.Mace; if(m==null) { Tell("LOST it"); break; } int had=m.taps, at=m.step; if(shots<=at && m.Age>.25f) { shots=at+1; yield return Shot("step"+at); continue; }
                if(m.Age>0 && m.Way>m.last && Mathf.Abs(m.Place-m.Middle(m.Way))<m.Half*.45f) { host.Tap(HamletServer.Owner); Tell($"DID tap {at} -> {m.step} score {m.score}"); if(at==MaceRun.Blow) { yield return Shot("blow"); yield return new WaitForSecondsRealtime(1.2f); } } yield return null;
            }
            yield return new WaitForSecondsRealtime(1.5f); var s=host.Hero.Stable; Tell($"DID mace {s.mace} blows {s.blows} belt {Attire63.Has(s.attire.worn,Attire63.BeltStrong)} board {string.Join(",",host.MaceBoard.Select(x=>x.who+"|"+x.name+" "+x.score))} wonder {host.Wonder.here}"); if(host.Hero.Mace!=null) yield return Press(Key.E); yield return new WaitForSecondsRealtime(1); Tell($"DID put down {host.Hero.Mace==null}"); yield return Shot("belt"); yield return Press(Key.E); yield return Shot("board"); yield return Close();
        }
        IEnumerator Look()
        {
            yield return Cards(); yield return Close(); yield return Out(); yield return Cards(); yield return Close(); Sight.Off=false; yield return new WaitForSecondsRealtime(.5f); var mouse=Mouse.current ?? InputSystem.AddDevice<Mouse>();
            void Say(string when)=>Tell($"LOOK {when}: held {Sight.Held} cursor {(UnityEngine.Cursor.visible?"seen":"hidden")} {UnityEngine.Cursor.lockState} front {Application.isFocused} turn {eyes.yaw:0} up {eyes.pitch:0}");
            IEnumerator Move(Vector2 by,int steps) { for(int i=0;i<steps;i++) { InputSystem.QueueDeltaStateEvent(mouse.delta,by); yield return null; if(i%12==11) { ScreenCapture.CaptureScreenshot($"{folder}/look{shot++:000}.png"); yield return null; } } }
            Say("start"); yield return Move(new Vector2(14,0),120); Say("right"); yield return Move(new Vector2(0,-6),36); Say("down"); yield return Move(new Vector2(0,6),36); Hold(Key.W,true); yield return Move(new Vector2(-10,0),96); Hold(Key.W,false); Say("walking and turning");
            foreach(var (key,name) in new[]{(Key.M,"map"),(Key.I,"bag"),(Key.Escape,"menu")}) { yield return Press(key); yield return new WaitForSecondsRealtime(.6f); Say(name+" open"); float yaw=eyes.yaw; yield return Move(new Vector2(14,0),24); Tell($"LOOK {name} turned {Mathf.DeltaAngle(yaw,eyes.yaw):0.0} under the window"); yield return Press(Key.Escape); yield return new WaitForSecondsRealtime(.6f); Say(name+" closed"); }
            Hold(Key.LeftAlt,true); yield return new WaitForSecondsRealtime(.3f); Say("Alt"); Hold(Key.LeftAlt,false); yield return new WaitForSecondsRealtime(.3f); Say("end"); Sight.Off=true; UnityEngine.Cursor.lockState=CursorLockMode.None; UnityEngine.Cursor.visible=true;
        }
        // A visit to the tailor: try on, choose a colour, pay, come out dressed, and look at the others.
        IEnumerator Dress()
        {
            host.Stabling(HamletServer.Owner,HorseAct.Tale,-1,0); yield return Cards(); yield return Close(); yield return Out(); yield return Cards(); var side=host.MySide; var t=host.TailorOf(side).transform; VisualElement Box()=>hud.Document.rootVisualElement.Q("attire63"); IEnumerator Tap(string id) { var b=Box()?.Q<Button>(id); if(b==null) Tell("NO BUTTON "+id); else { using var x=NavigationSubmitEvent.GetPooled(); x.target=b; b.SendEvent(x); } yield return new WaitForSecondsRealtime(.5f); }
            yield return To(()=>host.BeforeTailor(side),.9f,()=>host.Nearby()==t); yield return Shot("tailor"); yield return Use("tailor"); yield return new WaitForSecondsRealtime(1); if(Box()==null) { Tell("NO TAILOR: "+host.Notice); yield return Shot("notailor"); yield break; } yield return Shot("open");
            int coat=Array.FindIndex(Attire63.things,x=>x.group==0 && x.SoldIn(side)), hat=Array.FindIndex(Attire63.things,x=>x.group==1 && x.SoldIn(side)), had=host.Bag[Item.Coin]; foreach(int i in new[]{coat,hat,Attire63.Belt,Attire63.Boots}) yield return Tap("wear"+i); yield return Tap("tone0_2"); yield return Tap("tone3_2"); yield return Shot("try"); yield return Tap("puton"); yield return new WaitForSecondsRealtime(1.5f); yield return Shot("bought");
            Tell($"DRESSED {Attire63.Has(host.Attire.worn,coat) && Attire63.Has(host.Attire.worn,hat)} paid {had-host.Bag[Item.Coin]} worn {host.Attire.worn:X}"); yield return Press(Key.Escape); yield return new WaitForSecondsRealtime(.6f); Tell(Box()==null?"closed":"NOT CLOSED"); for(int i=0;i<6;i++) { eyes.yaw+=60; yield return new WaitForSecondsRealtime(1.5f); Tell($"SEEN {host.Company.Count} frame {Time.smoothDeltaTime*1000:0.0} ms"); yield return Shot("round"+i); }
        }
        // The first sign of a dyer: a wrong mixture, the right one, three stirs on the green, a mark, the brush and two orders of the city.
        IEnumerator Dyes()
        {
            DyeData D()=>host.Hero.Stable.dyes; VisualElement Box()=>hud.Document.rootVisualElement.Q("dyes61"); IEnumerator Jar(int j) { var b=Box()?.Q<Button>(className:"jar"+j); if(b!=null) { using var x=NavigationSubmitEvent.GetPooled(); x.target=b; b.SendEvent(x); } yield return new WaitForSecondsRealtime(.35f); }
            yield return Cards(); yield return Close(); yield return Out(); yield return Cards(); var side=host.MySide; var table=host.TableOf(side).transform; float since=Time.time; double from=went; bool Hand()=>host.Nearby()==table;
            yield return Press(Key.J); yield return new WaitForSecondsRealtime(.5f); yield return Shot("list"); yield return Close(); yield return To(()=>host.BeforeTable(side),.9f,Hand); yield return Shot("table"); since=Time.time; yield return Use("table"); yield return new WaitForSecondsRealtime(.6f); if(D().step!=1 || Box()==null) { Tell("NO DYES: "+host.Notice); yield return Shot("nodyes"); yield break; } yield return Shot("jars");
            int want=HamletServer.Want61(D()); for(int j=0;j<8;j++) { yield return Jar(j); yield return new WaitForSecondsRealtime(.3f); } yield return Shot("looked"); foreach(int j in new[]{want,want,4}) yield return Jar(j); yield return Shot("wrong"); Click("Прибрати все","dyes61"); yield return new WaitForSecondsRealtime(.3f);
            foreach(int j in DyeBook61.Recipe(want)) yield return Jar(j); yield return Shot("right"); Click("Варити","dyes61"); yield return new WaitForSecondsRealtime(.6f); if(D().brew!=want) { Tell("NOT BREWED: "+host.Notice); yield return Shot("nobrew"); yield break; }
            for(int i=0;i<3;i++) { for(float end=Time.time+9;Time.time<end;) { var g=Box()?.Q<KettleGauge>(); if(g!=null && Mathf.Abs(g.needle-g.green)<.05f) break; yield return null; } if(i==0) yield return Shot("kettle"); for(float end=Time.time+9;Time.time<end;) { var g=Box()?.Q<KettleGauge>(); if(g!=null && Mathf.Abs(g.needle-g.green)<.05f) break; yield return null; } yield return Press(Key.Space); }
            for(float end=Time.time+20;D().brew>=0 && Time.time<end;) yield return null; yield return new WaitForSecondsRealtime(.6f); if(D().step!=2) { Tell("NOT POURED: "+host.Notice); yield return Shot("nopour"); yield break; } Tell("poured, grade "+D().pots[0].grade);
            Click("Інший обвід","dyes61"); Click("Інший знак","dyes61"); yield return new WaitForSecondsRealtime(.4f); yield return Shot("mark"); Click("Це моє клеймо","dyes61"); yield return new WaitForSecondsRealtime(.8f); yield return Shot("before"); Click("Пофарбувати вивіску","dyes61"); yield return new WaitForSecondsRealtime(1.5f); if(D().step!=4) { Tell("NOT PAINTED: "+host.Notice); yield return Shot("nopaint"); yield break; }
            yield return Shot("sign"); Tell($"DYES painted {want} in {(Time.time-since)/60:0.0} min at the table, {went-from:0} m"); yield return Use("table"); yield return new WaitForSecondsRealtime(.5f); Click("Замовлення","dyes61"); yield return new WaitForSecondsRealtime(.5f); yield return Shot("orders"); int c=host.Bag[Item.Coin]; for(int i=0;i<2;i++) { for(int k=0;k<3;k++) { var ask=HamletServer.City61(side,host.Day61,D())[k]; if(D().Has(ask.kind)) { Click(DyeBook61.names[ask.kind]+":","dyes61"); break; } } yield return new WaitForSecondsRealtime(.6f); } Tell($"city paid {host.Bag[Item.Coin]-c}, starts {D().starts}"); Click("Моя полиця","dyes61"); yield return new WaitForSecondsRealtime(.5f); yield return Shot("shelf"); yield return Press(Key.Escape); yield return new WaitForSecondsRealtime(.4f); Tell(Box()==null?"closed":"NOT CLOSED");
        }
        IEnumerator Cases(int count)
        {
            CaseData D()=>host.Hero.Stable.cases; host.Stabling(HamletServer.Owner,HorseAct.Tale,-1,0); yield return Cards(); yield return Close(); yield return Out(); yield return Cards(); var side=host.MySide;
            for(int c=0;c<count;c++)
            {
                float since=Time.time; double from=went; int no=HamletServer.NextCase(D(),side); if(no<0) yield break; var r=CaseBook60.all[no]; var shelf=host.StandOf(side).transform;
                bool Hand(Func<CaseMark,bool> ours)=>host.Nearby() is {} t && t && t.TryGetComponent<CaseMark>(out var m) && ours(m);
                yield return Press(Key.J); yield return new WaitForSecondsRealtime(.5f); yield return Shot("list"); yield return Close();
                yield return To(()=>host.land.Rest(shelf.TransformPoint(new Vector3(1.5f,0,.9f))),.9f,()=>Hand(m=>m.thing) && Flat(Here,shelf.TransformPoint(new Vector3(1.5f,0,.9f)))<1.8f); yield return Shot("shelf"); yield return Use("thing"); if(D().active!=no) { Tell("NO CASE: "+host.Notice); yield return Shot("nocase"); yield break; } yield return Shot("start");
                for(int i=0;i<3;i++)
                {
                    yield return Close(); string who=""; yield return To(()=>host.CaseSpot(out who),1.6f,()=>host.CaseSpot(out who)!=null && host.Nearby() is {} t && t && t.TryGetComponent<Neighbour>(out var n) && n.called==who); int had=D().heard;
                    if(host.Nearby() is {} seen && seen && seen.TryGetComponent<Neighbour>(out var man) && man.called==who) { yield return Use(who); yield return new WaitForSecondsRealtime(.5f); Click("Розпитати"); } else { yield return Press(Key.J); yield return new WaitForSecondsRealtime(.5f); Click("Відкрити записник"); yield return new WaitForSecondsRealtime(.5f); Click("Розпитати","case60"); }
                    yield return new WaitForSecondsRealtime(1); yield return Shot("witness"); if(D().heard==had) { Tell($"NO WORD from {who}: {host.Notice}"); if(Time.time-since>1200) yield break; i--; } else Tell($"heard {who}, {(Time.time-since)/60:0.0} min");
                }
                yield return Close(); yield return Press(Key.J); yield return new WaitForSecondsRealtime(.5f); Click("Відкрити записник"); yield return new WaitForSecondsRealtime(.6f); yield return Shot("riddle"); int seed=D().seed;
                var box=hud.Document.rootVisualElement.Q("case60"); void Hit(VisualElement e) { using var x=NavigationSubmitEvent.GetPooled(); x.target=e; e.SendEvent(x); }
                if(r.kind==0) Hit(box.Q<Button>(className:"seal"+HamletServer.SealsOf(seed).right));
                if(r.kind==1) { var order=HamletServer.TracesOf(seed); for(int i=0;i<3;i++) { box=hud.Document.rootVisualElement.Q("case60"); Hit(box.Query<Button>(className:"small").ToList()[i*3+order[i]]); yield return new WaitForSecondsRealtime(.3f); } yield return Shot("matched"); Click("Зіставити","case60"); }
                if(r.kind==2) { var torn=HamletServer.TornOf(seed); for(int i=0;i<9;i++) for(int k=torn[i];k<4;k++) { using(var e=PointerDownEvent.GetPooled()) { var t=hud.Document.rootVisualElement.Q("torn"+i); if(t==null) break; e.target=t; t.SendEvent(e); } yield return new WaitForSecondsRealtime(.12f); if(i==8 && k==3) break; } }
                yield return new WaitForSecondsRealtime(1); if(D().step!=3) { Tell("NOT SOLVED: "+host.Notice); yield return Shot("unsolved"); yield break; } yield return Shot("place"); Tell($"solved, {(Time.time-since)/60:0.0} min"); yield return Close(); yield return Close();
                int aim=HamletServer.AimOf(r,seed); while(r.kind==1 && D().marks.Length<4) { int had=D().marks.Length; yield return To(()=>D().marks[had-1],2,()=>D().marks.Length>had); yield return new WaitForSeconds(1.2f); yield return Shot("rag"); if(D().marks.Length==had) { Tell("NO NEXT RAG"); yield break; } }
                int right=Array.IndexOf(D().kinds,aim); yield return To(()=>D().marks[right],1.9f,()=>Hand(m=>m.mark==right) && Flat(Here,D().marks[right])<2.5f); yield return Shot("mark"); yield return Use("mark"); if(D().step!=4) { Tell("NOT DUG: "+host.Notice); yield return Shot("nodig"); yield break; }
                yield return Shot("earth"); yield return new WaitForSecondsRealtime(2); Click("Протерти","case60"); yield return new WaitForSecondsRealtime(1.5f); if(D().step!=5) { Tell("NOT CLEAN: "+host.Notice); yield break; } yield return Shot("choice"); yield return Close(); yield return Close();
                // In their turn: the shelf, the heir, his own table.
                int end=c%3; if(end==0) { yield return To(()=>host.Before60(side),.8f,()=>Hand(m=>m.mark<0 && !m.thing)); yield return Use("shelf"); } else { if(end==1) yield return To(()=>host.HeirSpot(r),1.8f); yield return Press(Key.J); yield return new WaitForSecondsRealtime(.5f); Click("Відкрити записник"); } yield return new WaitForSecondsRealtime(.5f);
                for(int i=0;i<2;i++) { var all=hud.Document.rootVisualElement.Q("case60")?.Query<Button>(className:"strong").ToList(); if(all==null || all.Count<=end) { Tell("NO CHOICE"); break; } Hit(all[end]); yield return new WaitForSecondsRealtime(.5f); }
                yield return new WaitForSecondsRealtime(.8f); yield return Shot("closed"); Tell(D().Done(no)==null?"NOT ENDED: "+host.Notice:$"CASE {r.title} ends {end} in {(Time.time-since)/60:0.0} min, {went-from:0} m"); yield return Close(); yield return Close();
            }
        }
        IEnumerator Play()
        {
            string seen=""; int tries=0; float since=Time.time;
            while(S.own<HamletServer.Owned59 && Time.time-began<3600)
            {
                yield return Cards(); yield return Close();
                string key=S.own>0?"own"+S.own:S.runs>0?"earn":host.TaleNow?.key ?? "none";
                if(key!=seen) { if(seen!="") Tell($"STEP {seen} done in {(Time.time-since)/60:0.00} min, tries {tries}"); seen=key; since=Time.time; tries=0; yield return Shot("step_"+key); } if(++tries>10 && key!="earn") { Tell("STUCK at "+key); yield break; }
                switch(key)
                {
                    case "bread": yield return In(); yield return To(Mark,1.5f,()=>host.Nearby() && host.Nearby().TryGetComponent<WorldSite>(out var c) && c.kind==SiteKind.Pantry); yield return Use("chest"); hud.Pick59(Item.Food); yield return new WaitForSecondsRealtime(.6f); yield return Shot("chest"); Click("До наплічника"); yield return new WaitForSeconds(1); break;
                    case "eat": yield return Press(Key.Digit3); yield return Shot("bread_in_hand"); host.Eat(HamletServer.Owner); yield return new WaitForSeconds(2); break;
                    case "nag": yield return Out(); yield return To(Mark,1.2f); yield return Use("rail"); yield return new WaitForSeconds(1.5f); yield return Shot("nag"); break;
                    case "ride": yield return Out(); if(S.horses.Length==0) break; if(!host.Hero.Rides) { yield return Press(Key.Digit7); yield return new WaitForSeconds(1); }
                        if(S.lesson==0) yield return new WaitForSeconds(2); yield return To(()=>S.lesson<2?host.LessonMark59():Mark(),3.2f,()=>S.lesson>2); yield return Shot("station_outside"); break;
                    case "letter": case "earn": yield return Letter(); break;
                    case "own1": yield return To(Mark,1,Keeper); yield return Use("keeper"); Click("Купити"); yield return new WaitForSecondsRealtime(.6f); yield return Shot("catalogue"); Click("Робота"); yield return new WaitForSecondsRealtime(.5f); yield return Shot("buy"); Click("Купити, "); yield return new WaitForSeconds(2); yield return Shot("bought"); break;
                    case "own2": if(!hud.Busy) { yield return To(Mark,1,Keeper); yield return Use("keeper"); } Click("Робота"); yield return new WaitForSecondsRealtime(.5f); Click("Поставити тавро"); yield return new WaitForSeconds(2); yield return Shot("brand"); break;
                    case "own3": yield return To(Mark,1,Keeper); yield return Use("keeper"); Click("Робота"); yield return new WaitForSecondsRealtime(.5f); Click("Нагодувати"); yield return new WaitForSeconds(1.5f); Click("Мої коні"); yield return new WaitForSecondsRealtime(.5f); yield return Shot("my_horses"); break;
                    case "own4": if(!host.Hero.Rides) yield return Press(Key.Digit7); yield return To(Mark,1.4f); yield return Use("desk"); yield return Shot("desk"); Click("Сплатити все"); yield return new WaitForSeconds(2); break;
                    default: yield return To(Mark,2); yield return Shot("odd_"+key); break;
                }
            }
        }
    }
    public sealed partial class HamletServer { internal Vector3? LessonMark59()=>LessonStation() is {} p?StationSpot(p):null; }
}
