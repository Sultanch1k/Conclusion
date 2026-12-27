// Temporary views of the remarks after the first game: chop, strike, aim up, turn a building, throw away. CHECK COPY only, run with -hands.
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.AI;
using Conclusion.World;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public class HandsTemp : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod] static void Go() { if(System.Environment.GetCommandLineArgs().Contains("-hands")) new GameObject("handstour").AddComponent<HandsTemp>(); }
    const string Me=HamletServer.Owner;
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
    HamletServer host; PlayerView view; GameHud hud; MouseState mouse=new(){position=new Vector2(800,450)};
    IEnumerator Shot(string n) { yield return null; yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/h-"+n+".png"); yield return null; yield return null; }
    void Put(Vector3 p,Vector3 face) { face.y=0; host.player.enabled=false; host.player.transform.position=p+Vector3.up*.05f; host.player.transform.forward=face; host.player.enabled=true; Physics.SyncTransforms(); }
    void Cam(float yaw,float pitch,float d) { view.yaw=yaw; view.pitch=pitch; view.distance=d; }
    void Press(bool on) { mouse=mouse.WithButton(MouseButton.Left,on); mouse.delta=default; mouse.scroll=default; InputSystem.QueueStateEvent(Mouse.current,mouse); }
    void Slide(Vector2 d) { mouse.delta=d; mouse.scroll=default; InputSystem.QueueStateEvent(Mouse.current,mouse); }
    IEnumerator Roll(float n) { mouse.delta=default; mouse.scroll=new Vector2(0,n); InputSystem.QueueStateEvent(Mouse.current,mouse); yield return null; mouse.scroll=default; InputSystem.QueueStateEvent(Mouse.current,mouse); yield return new WaitForSecondsRealtime(.08f); }
    IEnumerator Tap(Key k) { InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(k)); yield return null; yield return null; InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState()); yield return null; yield return null; }
    object Get(string f)=>typeof(GameHud).GetField(f,F).GetValue(hud);
    void Side(Vector3 off,float up,float fov=40) { var c=Camera.main; var t=host.player.transform; c.transform.position=t.position+Vector3.up*1.3f+t.right*off.x+t.forward*off.z+Vector3.up*off.y; c.transform.LookAt(t.position+Vector3.up*up); c.fieldOfView=fov; }
    IEnumerator Start()
    {
        Application.runInBackground=true;
        yield return new WaitForSecondsRealtime(2.5f);
        host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>(); hud=view.hud;
        var add=typeof(Stock).GetMethod("Add",F);
        foreach(var (i,n) in new[]{(Item.Sabre,1),(Item.Stone,14),(Item.Hide,3),(Item.Food,6),(Item.Coin,230)}) add.Invoke(host.Bag,new object[]{i,n});
        foreach(var p in host.wild) if(p.Breed!="Boar") p.gameObject.SetActive(false);
        // ---- a tree of the forest and the held button
        var found=new System.Collections.Generic.List<int>();
        host.Woods.Collect(SiteKind.Timber,host.player.transform.position,60,found);
        int id=found.OrderBy(i=>Vector3.Distance(host.Woods.Place(i),host.player.transform.position)).First(i=>host.sites.All(s=>Vector3.Distance(s.access.position,host.Woods.Place(i))>5));
        var tree=host.Woods.Place(id);
        var at=tree+Vector3.back*(host.Woods.Girth(id)+.8f);
        if(NavMesh.SamplePosition(at,out var g,1.5f,NavMesh.AllAreas)) at=g.position;
        Put(at,tree-at); host.Equip(Me,Item.Axe); Cam(Quaternion.LookRotation(tree-at).eulerAngles.y+35,14,5.5f);
        yield return new WaitForSeconds(1); yield return Shot("1-prompt");
        int wood=host.Bag[Item.Wood];
        Press(true); yield return new WaitForSeconds(.5f);
        Debug.Log("TOUR holds: work "+(host.Work?host.Work.kind+" "+host.Work.units:"none")+" hewing "+host.Hewing);
        for(float t=0;t<11;t+=Time.deltaTime) yield return null;
        yield return Shot("2-chop");
        Debug.Log("TOUR wood in 11.5 s: "+(host.Bag[Item.Wood]-wood));
        if(host.Work) host.Work.units=1;
        for(float t=0;t<9 && !host.Woods.Gone(id);t+=Time.deltaTime) yield return null;
        Press(false);
        Debug.Log("TOUR gone "+host.Woods.Gone(id)); yield return new WaitForSeconds(.9f); yield return Shot("3-fall");
        yield return new WaitForSeconds(9); yield return Shot("4-stump");
        // ---- blows, seen slowly
        view.enabled=false; hud.gameObject.SetActive(true);
        var open=new Vector3(-2,0,-6.5f); if(NavMesh.SamplePosition(open,out g,3,NavMesh.AllAreas)) open=g.position;
        Put(open,Vector3.back); yield return new WaitForSeconds(.3f);
        foreach(var (item,name,blows) in new[]{(Item.Axe,"axe",1),(Item.Sabre,"sabre",2)})
        {
            host.Equip(Me,item); yield return new WaitForSeconds(1.2f);
            for(int b=0;b<blows;b++)
            {
                bool hit=host.Swing(Me); Time.timeScale=.08f; float s=Time.time; int k=0;
                foreach(float when in new[]{.12f,.23f,.33f}) { while(Time.time-s<when) { Side(new Vector3(-1.5f,.25f,2.7f),1); yield return null; } Side(new Vector3(-1.5f,.25f,2.7f),1); yield return Shot("5-"+name+b+(k++)); }
                Time.timeScale=1; Debug.Log("TOUR swing "+name+" "+hit); yield return new WaitForSeconds(1);
            }
        }
        // ---- the bow, with a real mouse
        view.enabled=true; host.Equip(Me,Item.Bow); Cam(180,19,5); yield return new WaitForSeconds(1);
        Press(true); for(float t=0;t<.8f;t+=Time.deltaTime) yield return null;
        Debug.Log("TOUR aim pitch after drawing "+view.pitch); yield return Shot("6-aim0");
        for(int i=0;i<30;i++) { Slide(new Vector2(0,10)); yield return null; }
        Debug.Log("TOUR aim pitch up "+view.pitch+" way "+host.AimWay); yield return new WaitForSeconds(.3f); yield return Shot("6-aim1");
        view.enabled=false; Side(new Vector3(2.6f,.1f,.6f),1.3f); yield return null; Side(new Vector3(2.6f,.1f,.6f),1.3f); yield return Shot("6-aim2"); view.enabled=true;
        Press(false); yield return new WaitForSeconds(.35f); yield return Shot("6-aim3"); yield return new WaitForSeconds(2.5f); Debug.Log("TOUR pitch back "+view.pitch);
        // ---- a building turned both ways
        Cam(180,30,9);
        typeof(GameHud).GetMethod("Begin",F).Invoke(hud,new object[]{host.farm.build.list.First(b=>b.id=="Storage")}); yield return null;
        float start=(float)Get("turned");
        yield return Tap(Key.E); float e=(float)Get("turned"); yield return Tap(Key.Q); float q1=(float)Get("turned"); yield return Tap(Key.Q); float q2=(float)Get("turned"); yield return Roll(1); float w1=(float)Get("turned"); yield return Roll(-1); yield return Roll(-1); float w2=(float)Get("turned");
        Debug.Log($"TOUR turned {start} E {e} Q {q1} Q {q2} wheel {w1} {w2} distance {view.distance} in hand {host.InHand}"); yield return Shot("7-build"); hud.EndPlan();
        // ---- panels
        hud.Toggle(GameHud.Panel.Bag); yield return null; typeof(GameHud).GetField("chosen",F).SetValue(hud,Item.Stone); typeof(GameHud).GetField("chosenInBag",F).SetValue(hud,true); typeof(GameHud).GetMethod("Redraw",F)?.Invoke(hud,null); yield return new WaitForSeconds(.6f); yield return Shot("8-bag"); hud.Toggle(GameHud.Panel.Bag);
        Put(host.trader.transform.position+host.trader.transform.forward*2,-host.trader.transform.forward); yield return new WaitForSeconds(.5f);
        hud.Toggle(GameHud.Panel.Market); yield return new WaitForSeconds(.6f); yield return Shot("9-market"); hud.Toggle(GameHud.Panel.Market);
        Put(open,Vector3.back); Cam(200,24,5); yield return new WaitForSeconds(.5f);
        typeof(GameHud).GetMethod("Throw",F).Invoke(hud,new object[]{Item.Stone,5}); typeof(GameHud).GetMethod("Throw",F).Invoke(hud,new object[]{Item.Food,2}); add.Invoke(host.Bag,new object[]{Item.Coin,40});
        yield return new WaitForSeconds(.5f); yield return Shot("a-heap"); Debug.Log("TOUR heaps "+host.Packs.Count);
        yield return Tap(Key.E); yield return new WaitForSeconds(.4f); Debug.Log("TOUR heaps after E "+host.Packs.Count+" stone "+host.Bag[Item.Stone]);
        // ---- an old tree of the yard
        var yard=host.sites.First(s=>s.kind==SiteKind.Timber && s.Wild<0 && s.Occupant==null && s.transform.Cast<Transform>().Any(c=>c.name=="Fir"));
        Put(yard.access.position,yard.transform.position-yard.access.position); host.Equip(Me,Item.Axe); yard.units=1; Cam(Quaternion.LookRotation(yard.transform.position-yard.access.position).eulerAngles.y+30,10,7); yield return new WaitForSeconds(.6f);
        Press(true); for(float t=0;t<8 && yard.units>0;t+=Time.deltaTime) yield return null; Press(false); yield return new WaitForSeconds(1f); yield return Shot("b-yard"); Debug.Log("TOUR yard "+yard.units); yield return new WaitForSeconds(9); yield return Shot("c-yard");
        Debug.Log("TOUR done"); Application.Quit();
    }
}
