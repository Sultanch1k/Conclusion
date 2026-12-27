// Temporary pictures of the herds. CHECK COPY only: copy to Assets/Tests/PlayMode, run with check.sh PlayMode x HerdShots, remove.
using System.Collections;
using System.IO;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
public class HerdShots
{
    HamletServer host; Camera cam;
    IEnumerator Take(string n) { for(int i=0;i<2;i++) yield return null; var t=new RenderTexture(1280,720,24); cam.targetTexture=t; yield return null; yield return null; RenderTexture.active=t; var p=new Texture2D(1280,720,TextureFormat.RGB24,false); p.ReadPixels(new Rect(0,0,1280,720),0,0); File.WriteAllBytes("D:/CONCLUSION/Checks/Shots/h-"+n+".png",p.EncodeToPNG()); cam.targetTexture=null; RenderTexture.active=null; }
    void Look(Vector3 at,float turn,float far,float high,float aim=.7f) { cam.transform.position=at+Quaternion.Euler(0,turn,0)*Vector3.back*far+Vector3.up*high; cam.transform.LookAt(at+Vector3.up*aim); }
    void Stand(Vector3 p) { host.player.enabled=false; host.player.transform.position=host.land.Rest(p)+Vector3.up*.05f; host.player.enabled=true; Physics.SyncTransforms(); }
    [UnityTest] public IEnumerator Pictures()
    {
        yield return SceneManager.LoadSceneAsync("MainWorld"); yield return null;
        host=Object.FindAnyObjectByType<HamletServer>(); var view=host.player.GetComponent<PlayerView>(); cam=view.view; view.enabled=false; Object.FindAnyObjectByType<GameHud>().enabled=false; foreach(var d in Object.FindObjectsByType<UnityEngine.UIElements.UIDocument>()) d.enabled=false;
        Stand(new Vector3(0,0,0)); yield return new WaitForSeconds(6);
        var h=host.herds.First(x=>x.id==31); var heads=host.wild.Where(p=>p.herd==h.id).ToArray(); var buck=heads[0]; Vector3 Middle()=>heads.Aggregate(Vector3.zero,(a,p)=>a+p.transform.position)/heads.Length;
        Look(Middle(),30,8,2.4f); yield return Take("1-herd");
        for(int i=0;i<40 && !(buck.Pace<.1f);i++) yield return new WaitForSeconds(.2f);
        Look(buck.transform.position,buck.transform.eulerAngles.y+60,3.1f,1.3f); yield return Take("2-buck");
        var doe=heads[1]; for(int i=0;i<60;i++) { if(doe.Pace<.1f && Mathf.DeltaAngle(0,doe.GetComponent<PreyPose>().head.localEulerAngles.x)>70) break; yield return new WaitForSeconds(.2f); }
        Look(doe.transform.position,doe.transform.eulerAngles.y+95,3.1f,1.1f,.5f); yield return Take("3-graze");
        Stand(buck.transform.position+Vector3.right*9); Look(Middle(),200,9,2.6f); yield return new WaitForSeconds(.35f); yield return Take("4-alert");
        for(int i=0;i<60 && buck.Mood!=Mood.Flee;i++) yield return null; yield return new WaitForSeconds(1.1f);
        for(int i=0;i<4;i++) { Look(buck.transform.position,buck.transform.eulerAngles.y+80,5.5f,1.5f); yield return Take("5-run"+i); yield return new WaitForSeconds(.09f); }
        buck.Wound(1000,false); yield return new WaitForSeconds(1.2f); Look(buck.transform.position,buck.transform.eulerAngles.y+40,3.6f,1.8f,.2f); yield return Take("6-down");
        Debug.Log("ART pictures done");
    }
}
