// Two launches of a player build around one save. CHECK COPY only: copy to Assets/TourTemp, run saves.sh.
using System.Collections;
using System.Linq;
using UnityEngine;
using Conclusion.World;
public class SaveTemp : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod] static void Go() { if(System.Environment.GetCommandLineArgs().Contains("-saveshots")) new GameObject("save").AddComponent<SaveTemp>(); }
    IEnumerator Shot(string n) { yield return new WaitForSecondsRealtime(.4f); yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/CONCLUSION/Checks/Shots/s-"+n+".png"); yield return null; yield return null; }
    IEnumerator Start()
    {
        Application.runInBackground=true;
        void Vol(string w)=>Debug.Log($"TOUR volume {w} {Loudness.Get(Mix.Effects)} {Loudness.Get(Mix.Nature)} {Loudness.Get(Mix.Interface)}");
        Vol("stored");
        yield return new WaitForSecondsRealtime(1.2f); Vol("before menu");
        var host=FindAnyObjectByType<HamletServer>(); var hud=FindAnyObjectByType<GameHud>(); const string me=HamletServer.Owner;
        Debug.Log($"TOUR restored {host.Restored} seconds {host.Seconds:0} pos {host.player.transform.position} hand {host.InHand} jobs {string.Join(",",host.family.Select(r=>r.job))} wood {host.Store[Item.Wood]} folder {SaveFiles.Folder}");
        if(!host.Restored)
        {
            host.Equip(me,Item.Axe); host.Command(me,host.family[1],"Stone"); host.SetPace(me,2);
            for(float e=Time.time+25;Time.time<e;) { host.MoveIntent(me,new Vector3(-1,0,-.6f),false); yield return null; if(Time.time>e-20) break; }
            yield return new WaitForSeconds(20);
            yield return Shot("1-before");
            Debug.Log($"TOUR leave seconds {host.Seconds:0} pos {host.player.transform.position} wood {host.Store[Item.Wood]} stone {host.Store[Item.Stone]}");
        }
        else
        {
            yield return Shot("2-after"); hud.Toggle(GameHud.Panel.Settings); yield return Shot("3-menu"); Vol("menu open");
            var t=System.Diagnostics.Stopwatch.StartNew(); bool ok=host.Save(me); Debug.Log($"TOUR save {ok} ms {t.Elapsed.TotalMilliseconds:0.0}"); yield return Shot("4-saved");
        }
        foreach(Mix m in System.Enum.GetValues(typeof(Mix))) Loudness.Set(m,0); // the check build was muted before
        Vol("end"); Debug.Log("TOUR done"); Application.Quit();
    }
}
