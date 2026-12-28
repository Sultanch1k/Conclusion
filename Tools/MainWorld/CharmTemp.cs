// Temporary views of the women of the settlement in a player build: faces, whole figures, the walk, a talk and the window with the family. CHECK COPY only: copy to Assets/TourTemp, build, run with -charm-tour.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Conclusion.World;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public class CharmTemp : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod] static void Begin() { if(System.Environment.GetCommandLineArgs().Contains("-charm-tour")) DontDestroyOnLoad(new GameObject("charm").AddComponent<CharmTemp>().gameObject); }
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
    // The eye of the camera before somebody, measured from the figure itself.
    IEnumerator Near(Transform t,float turn,float far,float up,float look,float wait)
    {
        view.enabled=false; Hud(false); var c=view.view.transform; var way=Quaternion.Euler(0,t.eulerAngles.y+turn,0)*Vector3.forward;
        c.position=t.position+way*far+Vector3.up*up; c.rotation=Quaternion.LookRotation(t.position+Vector3.up*look-c.position); yield return new WaitForSeconds(wait);
    }
    IEnumerator Start()
    {
        Application.runInBackground=true;
        yield return new WaitForSecondsRealtime(3);
        host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>();
        if(host.Choosing) { host.Begin(Me,Side.Host,0); yield return new WaitForSecondsRealtime(3); host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>(); }
        yield return Hour(10.5f);
        var women=FindObjectsByType<CharacterVisual>(FindObjectsInactive.Exclude).Where(v=>v.outfit && v.outfit.manner).ToArray();
        Debug.Log("TOUR women "+women.Length+": "+string.Join(", ",women.Select(w=>w.outfit.name)));
        int i=0;
        foreach(var w in women.GroupBy(w=>w.outfit.name).Select(g=>g.First()))
        {
            var t=w.transform; Put(t.position-t.forward*6+t.right*3,t.eulerAngles.y+180); yield return new WaitForSeconds(1.2f);
            var a=w.GetComponent<Animator>(); Debug.Log($"TOUR {w.outfit.name} {a.runtimeAnimatorController.name} {string.Join("+",a.GetCurrentAnimatorClipInfo(0).Select(c=>c.clip.name))} lods {w.lod.GetLODs()[0].renderers.Length}");
            yield return Near(t,18,1.25f,1.62f,1.48f,.3f); yield return Shot("w"+i+"-face");
            yield return Near(t,22,3.3f,1.55f,.92f,.3f); yield return Shot("w"+i+"-full");
            i++;
        }
        var kin=host.family.FirstOrDefault(r=>r.GetComponent<VillagerPose>().visual.outfit.manner);
        if(kin)
        {
            for(int k=0,n=0;k<60 && n<3;k++) { yield return new WaitForSeconds(.5f); if(kin.GetComponent<UnityEngine.AI.NavMeshAgent>().velocity.magnitude>1) { yield return Near(kin.transform,35,3.2f,1.5f,.95f,.05f); yield return Shot("walk"+n++); } }
        }
        Debug.Log("TOUR done"); Application.Quit();
    }
}
