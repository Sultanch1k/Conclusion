// Temporary tour of the big world. CHECK COPY only: copy to Assets/TourTemp, build with BuildTour.Build, run with -world.
using System.Collections;
using System.Linq;
using UnityEngine;
using Conclusion.World;
public class WorldTemp : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod] static void Go() { if(System.Environment.GetCommandLineArgs().Contains("-world")) new GameObject("world tour").AddComponent<WorldTemp>(); }
    HamletServer host; PlayerView view;
    static IEnumerator Shot(string n) { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/w18-"+n+".png"); yield return null; yield return null; }
    void Put(float x,float z,float yaw,float pitch=14,float far=6)
    {
        var p=host.land.Rest(new Vector3(x,0,z))+Vector3.up*.05f;
        host.player.enabled=false; host.player.transform.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0)); host.player.enabled=true; Physics.SyncTransforms();
        view.yaw=yaw; view.pitch=pitch; view.distance=far;
    }
    IEnumerator Start()
    {
        Application.runInBackground=true; QualitySettings.vSyncCount=0;
        yield return new WaitForSecondsRealtime(3);
        host=FindAnyObjectByType<HamletServer>(); view=host.player.GetComponent<PlayerView>();
        var forest=FindAnyObjectByType<Forest>(); var meadow=FindAnyObjectByType<Meadow>();
        foreach(var (n,x,z,yaw,pitch,far) in new (string,float,float,float,float,float)[]{
            ("01-yard",0,2,20,16,8),("02-west-gate",-20,3,-90,12,6),("03-west-road",-60,-5,-80,10,6),("04-lot",-58,34,20,12,7),("05-pines",-60,150,0,8,5),("06-lake",-64,106,-80,10,7),
            ("07-east-road",60,10,90,10,7),("08-bridge",80,12.4f,82,12,7),("09-on-bridge",94,12,150,14,6),("10-quarry",138,106,45,10,7),("11-ford",82,-79,95,12,7),("12-mill",50,38,205,6,8),
            ("13-oaks",-75,-120,200,8,5),("14-kurgan",60,-116,180,10,7),("15-cross",120,20,190,8,5),("16-well",-6,84,170,8,6),("17-edge",25,-186,180,8,6),("18-south",19,-60,10,10,6),("19-steppe",-140,-10,160,10,7),("20-berries",-26,-84,170,12,6)})
        {
            Put(x,z,yaw,pitch,far);
            yield return new WaitForSecondsRealtime(.5f);
            float t0=Time.realtimeSinceStartup; int f0=Time.frameCount; float worst=0;
            while(Time.realtimeSinceStartup-t0<1.2f) { worst=Mathf.Max(worst,Time.unscaledDeltaTime); yield return null; }
            Debug.Log($"TOUR {n} mean ms {(Time.realtimeSinceStartup-t0)*1000/(Time.frameCount-f0):0.0} worst {worst*1000:0} trees {forest.Drawn} grass {meadow.Drawn} at {host.player.transform.position}");
            yield return Shot(n);
        }
        // The map, then the evening and the night.
        var hud=FindAnyObjectByType<GameHud>();
        Put(-62,28,20); yield return new WaitForSecondsRealtime(.8f); yield return Shot("21-arrival");
        hud.Toggle(GameHud.Panel.Map); yield return new WaitForSecondsRealtime(.6f); yield return Shot("22-map"); hud.Toggle(GameHud.Panel.Map);
        void Clock(double hour) => typeof(HamletServer).GetProperty("Seconds").GetSetMethod(true).Invoke(host,new object[]{(hour-8)*3600});
        foreach(var (n,hour,x,z,yaw) in new (string,double,float,float,float)[]{("23-noon",12.5,-64,106,-80),("24-evening",19.7,80,12.4f,262),("25-dusk",20.6,-58,-6,-80),("26-night",23.5,-64,106,-80),("27-dawn",6,60,10,90)})
        { Clock(hour); Put(x,z,yaw,5,7); yield return new WaitForSecondsRealtime(.7f); yield return Shot(n); }
        Clock(12);
        // From a kite.
        var cam=view.view; view.enabled=false;
        foreach(var (n,at,turn) in new (string,Vector3,Vector3)[]{("30-above-yard",new Vector3(0,34,-60),new Vector3(28,0,0)),("31-above-river",new Vector3(60,40,-40),new Vector3(24,40,0)),("32-above-west",new Vector3(-40,38,40),new Vector3(22,-60,0))})
        { cam.transform.SetPositionAndRotation(at,Quaternion.Euler(turn)); yield return new WaitForSecondsRealtime(.4f); yield return Shot(n); }
        Debug.Log("TOUR done"); Application.Quit();
    }
}
