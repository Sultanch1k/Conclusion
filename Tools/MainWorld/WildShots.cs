// Temporary pictures of the living forest. CHECK COPY only: copy to Assets/Tests/PlayMode, run with check.sh PlayMode x WildShots, remove.
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
public class WildShots
{
    HamletServer host; Camera cam;
    IEnumerator Take(string n) { for(int i=0;i<3;i++) yield return null; var t=new RenderTexture(1280,720,24); cam.targetTexture=t; yield return null; yield return null; yield return null; RenderTexture.active=t; var p=new Texture2D(1280,720,TextureFormat.RGB24,false); p.ReadPixels(new Rect(0,0,1280,720),0,0); File.WriteAllBytes("D:/CONCLUSION/Checks/Shots/w-"+n+".png",p.EncodeToPNG()); cam.targetTexture=null; RenderTexture.active=null; }
    void Look(Vector3 at,float turn,float far,float high) { cam.transform.position=at+Quaternion.Euler(0,turn,0)*Vector3.back*far+Vector3.up*high; cam.transform.LookAt(at+Vector3.up*1.2f); }
    [UnityTest] public IEnumerator Pictures()
    {
        yield return SceneManager.LoadSceneAsync("MainWorld"); yield return null;
        host=Object.FindAnyObjectByType<HamletServer>(); var view=host.player.GetComponent<PlayerView>(); cam=view.view; view.enabled=false; foreach(var d in Object.FindObjectsByType<UnityEngine.UIElements.UIDocument>()) d.enabled=false;
        var woods=host.Woods; var ids=new List<int>();
        void Stand(Vector3 p) { host.player.enabled=false; host.player.transform.position=p+Vector3.up*.05f; host.player.enabled=true; Physics.SyncTransforms(); }
        // A glade beside the first homestead: trees cut at different times.
        var lot=host.land.lots[0]; var home=host.land.Rest(new Vector3(lot.at.x,0,lot.at.y)); woods.Collect(SiteKind.Timber,home,60,ids); ids=ids.OrderBy(i=>Vector3.Distance(woods.Place(i),home)).ToList();
        int first=ids[0]; var at=woods.Place(first); var around=ids.OrderBy(i=>Vector3.Distance(woods.Place(i),at)).Take(14).ToArray();
        var way=(home-at).normalized; Stand(at+way*1.4f); host.player.transform.rotation=Quaternion.LookRotation(-way); float turn=Quaternion.LookRotation(-way).eulerAngles.y;
        Look(at,turn+35,11,4); yield return new WaitForSeconds(.5f); yield return Take("1-whole");
        woods.Cut(first,host.Seconds+345600,host.Seconds,host.player.transform.position); yield return new WaitForSeconds(1.0f); yield return Take("2-falls"); yield return new WaitForSeconds(1.2f); yield return Take("3-lies"); yield return new WaitForSeconds(4); yield return Take("4-stump");
        for(int i=1;i<around.Length;i++) woods.Cut(around[i],host.Seconds+345600*(1-i/14f),host.Seconds); Look(at,turn+35,15,6); yield return Take("5-ages");
        ids.Clear(); woods.Collect(SiteKind.Berries,home,130,ids); int bush=ids.OrderBy(i=>Vector3.Distance(woods.Place(i),home)).First(); at=woods.Place(bush); Stand(at+Vector3.back*8); Look(at,20,4.2f,1.9f); yield return Take("6-bush"); woods.Cut(bush,host.Seconds+172800,host.Seconds); yield return Take("7-bare");
        ids.Clear(); woods.Collect(SiteKind.Stone,home,130,ids); int rock=ids.OrderBy(i=>Vector3.Distance(woods.Place(i),home)).First(); at=woods.Place(rock); Stand(at+Vector3.back*9); Look(at,20,6,2.6f); yield return Take("8-rock"); woods.Cut(rock,host.Seconds+172800,host.Seconds); yield return Take("9-broken");
        Debug.Log("ART pictures done drawn "+woods.Drawn);
    }
}
