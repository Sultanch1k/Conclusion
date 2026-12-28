// Temporary views of block 36 in a player build: a community: its window, the families, the ruler, the banners and the fight by the gate. CHECK COPY only: copy to Assets/TourTemp, build, run with -realm-tour.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Conclusion.World;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public class RealmTemp : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod] static void Begin() { if(System.Environment.GetCommandLineArgs().Contains("-realm-tour")) DontDestroyOnLoad(new GameObject("realm").AddComponent<RealmTemp>().gameObject); }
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
    WarRules War=>host.farm.war;
    Trooper[] All=>host.wild.OfType<Trooper>().ToArray();
    Trooper[] Out(Side s)=>All.Where(t=>t.side==s && t.gameObject.activeSelf).ToArray();
    void Trust(float v) { foreach(var h in host.Houses.Where(HamletServer.Leads)) { var r=typeof(HamletServer).GetMethod("RegardOf",F,null,new[]{typeof(Ties),typeof(string)},null).Invoke(host,new object[]{host.Ties,h.Rule.id}); r.GetType().GetField("opinion",F).SetValue(r,v); } }
    IEnumerator Visit(string who,Key key)
    {
        var n=host.NeighbourNamed(who); var p=n.transform;
        Put(p.position+p.forward*1.9f,p.eulerAngles.y+180); yield return Eye(p.eulerAngles.y+180,12,1.5f);
        yield return Tap(key); yield return new WaitForSeconds(1.2f);
    }
    // Looks at the party from its side and a little above.
    IEnumerator Beside(Transform t,float right,float ahead,float up,float wait) { yield return Cam(t.position+t.right*right+t.forward*ahead+Vector3.up*up,t.position+Vector3.up*1.1f,wait); }
    RealmData Data=>(RealmData)typeof(HamletServer).GetMethod("RealmOf",F).Invoke(host,new object[]{Me});
    void Tab(int i) { typeof(GameHud).GetField("realmTab",F).SetValue(view.hud,i); typeof(GameHud).GetField("drawn",F).SetValue(view.hud,0); }
    IEnumerator Start()
    {
        Application.runInBackground=true; AudioListener.volume=0;
        yield return new WaitForSecondsRealtime(3);
        host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>();
        if(host.Choosing) { host.Begin(Me,Side.Host,0); yield return new WaitForSecondsRealtime(3); host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>(); }
        host.hunt.helpRange=0; host.hunt.raid.firstDay=9999;
        yield return Hour(10); Hold(Item.Coin,700);
        yield return Tap(Key.K); yield return new WaitForSeconds(1); yield return Shot("none");
        Debug.Log("TOUR found "+host.Govern(Me,RealmAct.Found,"Три Криниці",2)); yield return new WaitForSeconds(1);
        host.Govern(Me,RealmAct.Put,"",450); host.Govern(Me,RealmAct.Hire); host.Govern(Me,RealmAct.Hire);
        foreach(var h in host.Houses) { var r=typeof(HamletServer).GetMethod("RegardOf",F,null,new[]{typeof(Ties),typeof(string)},null).Invoke(host,new object[]{host.Ties,h.Rule.id}); r.GetType().GetField("opinion",F).SetValue(r,60f+h.Rule.id.Length*2); }
        Data.folds=new[]{new Fold{home="Miller"},new Fold{home="Keeper"}};
        host.Govern(Me,RealmAct.Levy,"",0); host.Govern(Me,RealmAct.Levy,"",1); host.Govern(Me,RealmAct.Appoint,"",0,1);
        for(int i=0;i<4;i++) { Tab(i); yield return new WaitForSeconds(1); yield return Shot("tab"+i); }
        yield return Tap(Key.K); yield return Tap(Key.M); yield return new WaitForSeconds(1); yield return Shot("map"); yield return Tap(Key.M);
        int lot=host.MyRealm.lot; var spot=host.BannerOf(lot); var turn=Quaternion.Euler(0,host.BannerTurn(lot),0);
        Put(spot+turn*new Vector3(4,0,12),host.BannerTurn(lot)+190); yield return new WaitForSeconds(2);
        yield return Cam(spot+turn*new Vector3(6,0,14)+Vector3.up*4,spot+Vector3.up*2.2f,1.4f); yield return Shot("seat");
        yield return Visit(host.folk.First(n=>n.home=="Smith").called,Key.E); yield return Shot("family"); yield return Tap(Key.Escape);
        yield return Visit("Богдан Хмельницький",Key.E); yield return Shot("ruler"); Debug.Log("TOUR treat "+host.Speak(Me,Parley.Treat,host.NeighbourNamed("Богдан Хмельницький"))+" "+host.MyRealm.price+" weight "+host.MyRealm.weight.Total); yield return new WaitForSeconds(1); yield return Shot("ruler2"); yield return Tap(Key.Escape);
        Data.folds=host.farm.realm.families.Select(f=>new Fold{home=f.home}).ToArray(); Data.guards=6; Data.stage=Bond.Liberty; Data.coins=900;
        Debug.Log("TOUR free "+host.Govern(Me,RealmAct.Proclaim)); yield return new WaitForSeconds(2);
        Put(new Vector3(2,0,64),330); yield return new WaitForSeconds(1); yield return Cam(new Vector3(4,3.2f,62),new Vector3(-8,2.4f,74),2); yield return Shot("village");
        view.enabled=true; Hud(true); yield return Tap(Key.K); Tab(2); yield return new WaitForSeconds(1); yield return Shot("free"); yield return Tap(Key.K);
        for(int i=0;i<2000 && host.Campaign.stage==March.Peace;i++) { Go(300); if(i%10==0) yield return null; }
        Debug.Log($"TOUR call {host.Campaign.stage} {host.Campaign.goal} {host.Campaign.side}");
        Put(spot+turn*new Vector3(3,0,4),host.BannerTurn(lot)); yield return new WaitForSeconds(2);
        for(int i=0;i<600 && host.Campaign.stage==March.Called;i++) { Go(60); if(i%5==0) yield return null; }
        yield return Eye(host.BannerTurn(lot),10,1); yield return Shot("wait");
        Time.timeScale=3; float end=Time.realtimeSinceStartup+90; while(host.Campaign.stage==March.Way && Time.realtimeSinceStartup<end) yield return null;
        Time.timeScale=1; Debug.Log("TOUR fight "+host.Campaign.stage+" free "+Out(Side.Free).Length+" host "+Out(Side.Host).Length); host.Equip(Me,Item.Sabre);
        for(int i=0;i<5 && host.Campaign.stage==March.Fight;i++)
        {
            yield return new WaitForSeconds(3.5f);
            if(i%2==0) { yield return Cam(spot+turn*new Vector3(9,0,13)+Vector3.up*4.2f,spot+turn*new Vector3(0,0,4)+Vector3.up,.3f); yield return Shot("fight"+i); } else { yield return Eye(host.BannerTurn(lot),8,.5f); yield return Shot("fight"+i); }
        }
        Time.timeScale=3; end=Time.realtimeSinceStartup+70; while(host.Campaign.stage==March.Fight && Time.realtimeSinceStartup<end) yield return null; Time.timeScale=1;
        Debug.Log($"TOUR end {host.Campaign.stage} realm {host.MyRealm.stage} repelled {host.MyRealm.repelled} coins {host.MyRealm.coins}");
        yield return Eye(host.BannerTurn(lot),6,1); yield return Shot("after");
        Debug.Log("TOUR done"); Application.Quit();
    }
}
