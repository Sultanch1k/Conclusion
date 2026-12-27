// Temporary views of a raid in a player build. CHECK COPY only: copy to Assets/TourTemp, build, run with -raid.
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Conclusion.World;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public class RaidTemp : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod] static void Go() { if(System.Environment.GetCommandLineArgs().Contains("-raid")) new GameObject("raidtour").AddComponent<RaidTemp>(); }
    const string Me=HamletServer.Owner;
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
    HamletServer host; PlayerView view;
    IEnumerator Shot(string n) { yield return null; yield return null; yield return null; yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/r-"+n+".png"); yield return null; yield return null; }
    IEnumerator Look(string n,Vector3 eye,Vector3 at,float fov=45) { view.enabled=false; var c=Camera.main; c.transform.position=eye; c.transform.LookAt(at); c.fieldOfView=fov; yield return Shot(n); }
    // A side with a clear view of the animal and room for the camera behind the hero.
    Vector3 Spot(Prey p,float far)
    {
        for(int i=0;i<24;i++)
        {
            var d=Quaternion.Euler(0,i*15,0)*Vector3.forward; var at=p.transform.position+d*far;
            if(Physics.CheckSphere(at+Vector3.up*1.2f,.9f) || Physics.SphereCast(at+Vector3.up*1.4f,.4f,-d,out _,far-1) || Physics.SphereCast(at+Vector3.up*1.7f,.5f,d+Vector3.up*.25f,out _,7)) continue;
            return at;
        }
        Debug.Log("TOUR no spot"); return p.transform.position+Vector3.back*far;
    }
    void Put(Vector3 p,Vector3 face) { host.player.enabled=false; host.player.transform.position=p+Vector3.up*.05f; host.player.transform.forward=face; host.player.enabled=true; Physics.SyncTransforms(); }
    void Set(string f,object v) => typeof(PlayerView).GetField(f,F).SetValue(view,v);
    void Health(float v) => typeof(HamletServer).GetProperty("Health").SetValue(host,v);
    static Vector3 Flat(Vector3 v) { v.y=0; return v.normalized; }
    IEnumerator Aim(Prey p,float t) { host.Draw(Me,true); for(float e=Time.time+t;Time.time<e;) { host.Aim(Me,p.Heart-(host.player.transform.position+Vector3.up*1.45f)); yield return null; } }
    IEnumerator Tap(Key k) { InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(k)); yield return null; yield return null; InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState()); yield return null; yield return null; }
    void Cam(float yaw,float pitch,float d) { view.yaw=yaw; view.pitch=pitch; view.distance=d; }
    // Four ordinary raids with an axe and a hero who only stands by the pantry and strikes. For balance, not for looks.
    IEnumerator Fights()
    {
        view.enabled=false; Time.timeScale=3;
        var men=host.wild.OfType<Bandit>().ToArray(); var p=host.Pantry.access.position;
        for(int k=0;k<8;k++)
        {
            Health(100); Put(p,Vector3.back); host.Equip(Me,Item.Axe);
            foreach(var r in host.family) host.Needs.RestoreHealth(r.State,100);
            float t0=Time.time; int swings=0;
            typeof(HamletServer).GetMethod("StartRaid",F).Invoke(host,new object[]{2,k%4});
            while(host.Raiding && Time.time-t0<150)
            {
                var near=men.Where(b=>b.Alive && b.gameObject.activeSelf).OrderBy(b=>Vector3.Distance(b.transform.position,host.player.transform.position)).FirstOrDefault();
                if(near && !host.Downed && Vector3.Distance(near.transform.position,host.player.transform.position)<2.6f) { host.player.transform.rotation=Quaternion.LookRotation(Flat(near.transform.position-host.player.transform.position)); host.Swing(Me); swings++; }
                if(Time.time-t0>25 && (int)(Time.time/4)!=(int)((Time.time-Time.deltaTime)/4))
                    foreach(var b in men) if(b.gameObject.activeSelf && b.Alive) Debug.Log($"TOUR trace {k} {Time.time-t0:0}s {b.name} {b.Doing} {b.Mood} fights {b.Fights} heart {b.Spirit.Value:0} hp {b.Health:0} at {b.transform.position} goal {b.Agent.destination} path {b.Agent.pathStatus} v {b.Agent.velocity.magnitude:0.0} left {typeof(Bandit).GetField("left",F).GetValue(b):0} hero {Vector3.Distance(b.transform.position,host.player.transform.position):0.0} family {string.Join(" ",host.family.Select(r=>r.Defending+" "+Vector3.Distance(r.transform.position,b.transform.position).ToString("0.0")))}");
                yield return null;
            }
            Debug.Log($"TOUR fight {k}: {Time.time-t0:0} s, hero {host.Health:0} down {host.Downed}, family {string.Join(" ",host.family.Select(r=>(int)r.State.Health+"/"+r.Wounds))}, robbers {string.Join(" ",men.Take(2).Select(b=>(int)b.Health+(b.Alive?" fled":" dead")+" shots "+b.Shots+" heart "+(int)b.Spirit.Value))}, {host.Notice}");
            yield return new WaitForSeconds(25);
        }
        Application.Quit();
    }
    IEnumerator Start()
    {
        Application.runInBackground=true;
        yield return new WaitForSecondsRealtime(2);
        host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>();
        if(System.Environment.GetCommandLineArgs().Contains("-fights")) { yield return Fights(); yield break; }
        var add=typeof(Stock).GetMethod("Add",F);
        foreach(var (i,n) in new[]{(Item.Sabre,1),(Item.Armour,1)}) add.Invoke(host.Bag,new object[]{i,n});
        host.Equip(Me,Item.Sabre); host.Wear(Me,true);
        var men=host.wild.OfType<Bandit>().ToArray();
        var pantry=host.Pantry.access.position;
        Put(pantry+new Vector3(14,0,-9),Vector3.back);
        typeof(HamletServer).GetMethod("StartRaid",F).Invoke(host,new object[]{3,0});
        yield return new WaitForSeconds(1.2f);
        // the three of them walking, from the front
        var lead=men[0].transform; var way=lead.forward;
        yield return Look("1-three",lead.position+way*4.6f+Vector3.up*1.7f,lead.position+Vector3.up*.95f,42);
        yield return new WaitForSeconds(.4f);
        yield return Look("2-close",men[2].transform.position+men[2].transform.forward*2.4f+Vector3.up*1.6f,men[2].transform.position+Vector3.up*1.2f,40);
        view.enabled=true;
        Put(lead.position+way*11,Flat(-way)); Cam(Quaternion.LookRotation(-way).eulerAngles.y,8,4);
        yield return new WaitForSeconds(.3f); yield return Shot("3-warning");
        Put(pantry+new Vector3(14,0,-9),Vector3.back);
        for(float e=Time.time+45;Time.time<e && !men.Any(b=>b.Robbing);) yield return null;
        yield return new WaitForSeconds(.6f);
        var thief=men.FirstOrDefault(b=>b.Robbing)??men[0];
        Debug.Log("TOUR robbing "+string.Join(" ",men.Select(b=>b.name+" "+b.Doing+" "+b.Mood+" "+typeof(Bandit).GetProperty("Carried",F).GetValue(b)+" heart "+(int)b.Spirit.Value+" hp "+(int)b.Health)));
        yield return Look("4-rob",thief.transform.position-thief.transform.forward*3+thief.transform.right*3+Vector3.up*2.2f,thief.transform.position+Vector3.up*.9f,50);
        // a wide look at the family coming out
        for(float e=Time.time+12;Time.time<e && !host.family.Any(r=>r.Striking || r.Aiming);) yield return null;
        var one=host.family.FirstOrDefault(r=>r.Striking || r.Aiming)??host.family.FirstOrDefault(r=>r.Defending)??host.family[1];
        Debug.Log("TOUR family "+string.Join(" ",host.family.Select(r=>r.id+" "+r.Defending+" "+(int)r.State.Health+" heart "+(int)r.Spirit.Value+" "+view.hud.GetType().GetMethod("StateOf",F).Invoke(view.hud,new object[]{r}))));
        yield return Look("5-family",one.transform.position+Vector3.up*4+one.transform.right*5-one.transform.forward*2,one.transform.position+Vector3.up+one.transform.forward*2,50);
        // the hero steps in
        var foe=men.Where(b=>b.Alive && b.gameObject.activeSelf).OrderBy(b=>b.weapon==Item.Sabre?0:1).FirstOrDefault();
        if(foe)
        {
            view.enabled=true;
            Put(foe.transform.position+foe.transform.forward*2.2f,Flat(-foe.transform.forward));
            for(int i=0;i<6 && foe.Alive && foe.gameObject.activeSelf;i++)
            {
                var d=Flat(foe.transform.position-host.player.transform.position); host.player.transform.rotation=Quaternion.LookRotation(d);
                Cam(Quaternion.LookRotation(d).eulerAngles.y+45,12,4.4f);
                host.Swing(Me); yield return new WaitForSeconds(.6f);
                if(i<2) yield return Shot("6-fight"+i);
                yield return new WaitForSeconds(.55f);
            }
            Debug.Log("TOUR duel hero "+(int)host.Health+" foe "+(int)foe.Health+" heart "+(int)foe.Spirit.Value+" "+foe.Doing);
        }
        var archer=men.First(b=>b.weapon==Item.Bow);
        Debug.Log("TOUR archer "+archer.Alive+" "+archer.gameObject.activeSelf+" shots "+archer.Shots+" "+archer.Doing);
        for(float e=Time.time+6;Time.time<e && archer.Alive && archer.gameObject.activeSelf && !archer.Aiming;) yield return null;
        if(archer.Aiming) { yield return new WaitForSeconds(.4f); yield return Look("7-archer",archer.transform.position+archer.transform.right*2.6f+archer.transform.forward*1.2f+Vector3.up*1.5f,archer.transform.position+Vector3.up*1.2f,45); }
        // shaken men run
        foreach(var b in men) if(b.Alive && b.gameObject.activeSelf) b.Spirit.Shake(60,host.hunt.morale);
        yield return new WaitForSeconds(1.4f);
        var runner=men.FirstOrDefault(b=>b.Alive && b.gameObject.activeSelf);
        if(runner) yield return Look("8-flee",runner.transform.position+runner.transform.forward*4+runner.transform.right*2+Vector3.up*1.6f,runner.transform.position+Vector3.up,45);
        foreach(var b in men) if(b.Alive && b.gameObject.activeSelf && b!=runner) typeof(Bandit).GetMethod("Wound",F).Invoke(b,new object[]{1000f,true,null});
        if(runner) typeof(Bandit).GetMethod("Wound",F).Invoke(runner,new object[]{1000f,true,null});
        yield return new WaitForSeconds(1.5f);
        var body=men.First(b=>!b.Alive);
        view.enabled=true; Put(body.transform.position+new Vector3(1.1f,0,1.1f),new Vector3(-1,0,-1).normalized); Cam(225,24,4);
        yield return new WaitForSeconds(.8f); yield return Shot("9-body");
        Debug.Log("TOUR near "+host.Nearby()+" raiding "+host.Raiding+" notice "+host.Notice);
        Debug.Log("TOUR loot "+typeof(HamletServer).GetMethod("TakeCarcass",F).Invoke(host,new object[]{body})+" coins "+host.Bag[Item.Coin]);
        typeof(GameHud).GetField("nature",F).SetValue(view.hud,true); view.hud.Toggle(GameHud.Panel.Orders);
        yield return new WaitForSeconds(.5f); yield return Shot("a-spirit");
        Debug.Log("TOUR done"); Application.Quit();
    }
}
