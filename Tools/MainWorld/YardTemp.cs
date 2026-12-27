// Temporary views of the homestead in a player build. CHECK COPY only: copy to Assets/TourTemp, build, run with -yard.
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Conclusion.World;
public class YardTemp : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod] static void Go() { if(System.Environment.GetCommandLineArgs().Contains("-yard")) new GameObject("yard").AddComponent<YardTemp>(); }
    HamletServer host;
    IEnumerator Shot(string n) { yield return new WaitForSecondsRealtime(.3f); yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/y-"+n+".png"); yield return null; yield return null; }
    IEnumerator Look(string n,Vector3 eye,Vector3 at,float fov=50) { var c=Camera.main; c.transform.position=eye; c.transform.LookAt(at); c.fieldOfView=fov; yield return Shot(n); }
    void Hour(float h) { const BindingFlags f=BindingFlags.NonPublic|BindingFlags.Instance; host.GetType().GetProperty("Seconds").SetValue(host,(double)(h-8)*3600); host.GetType().GetField("nextTick",f).SetValue(host,(double)(h-8)*3600); }
    IEnumerator Start()
    {
        Application.runInBackground=true;
        yield return new WaitForSecondsRealtime(2);
        host=FindAnyObjectByType<HamletServer>(); var view=host.player.GetComponent<PlayerView>();
        yield return Shot("01-start");
        float t0=Time.realtimeSinceStartup,worst=0; int f0=Time.frameCount;
        while(Time.realtimeSinceStartup-t0<5) { worst=Mathf.Max(worst,Time.unscaledDeltaTime); yield return null; }
        Debug.Log($"TOUR mean ms {(Time.realtimeSinceStartup-t0)*1000/(Time.frameCount-f0):0.00} worst {worst*1000:0.0}");
        view.enabled=false; foreach(var d in FindObjectsByType<UnityEngine.UIElements.UIDocument>()) d.rootVisualElement.visible=false;
        yield return Look("02-khata",new Vector3(-3.5f,2,1),new Vector3(.2f,1.8f,9));
        yield return Look("03-komora",new Vector3(-7,2,.6f),new Vector3(-11.5f,1.6f,8));
        yield return Look("04-kuznia",new Vector3(9,2,.8f),new Vector3(12.2f,1.6f,8));
        foreach(var s in host.sites.Where(s=>s.crop)) { s.crop.gameObject.SetActive(true); s.crop.localScale=new Vector3(1,s.transform.position.x<-10?1:.5f,1); if(s.transform.position.x<-10) s.crop.GetComponent<Renderer>().sharedMaterial=s.ripe; }
        yield return Look("05-field",new Vector3(-1.5f,2.4f,-9),new Vector3(-10,.4f,-4));
        yield return Look("06-woods",new Vector3(-9.5f,2,-9.6f),new Vector3(-13,1.9f,-17));
        yield return Look("07-berries",new Vector3(0,1.7f,-7.4f),new Vector3(-3.4f,.4f,-11));
        yield return Look("08-stone",new Vector3(6.6f,2.2f,-13.2f),new Vector3(11.5f,.4f,-18));
        yield return Look("09-pond",new Vector3(5.6f,2.4f,-7.5f),new Vector3(15,.2f,-4));
        yield return Look("10-above",new Vector3(3,17,-25),new Vector3(0,0,1),52);
        var cut=host.sites.First(s=>s.kind==SiteKind.Timber && s.transform.position.x<-12); foreach(Transform t in cut.transform) if(t.name=="Fir") t.gameObject.SetActive(false);
        yield return Look("12-stump",cut.transform.position+new Vector3(2.5f,1.7f,4),cut.transform.position+Vector3.up*.4f);
        yield return Look("13-logs",new Vector3(11.4f,1.7f,1),new Vector3(14,.4f,5));
        Hour(19.6f); yield return Look("11-dusk",new Vector3(2.2f,1.9f,-3),new Vector3(-1,1.8f,9));
        Debug.Log("TOUR done"); Application.Quit();
    }
}
