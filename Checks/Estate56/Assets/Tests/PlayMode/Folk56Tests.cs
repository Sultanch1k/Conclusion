#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

// Nobody stands idle the whole day, and the story is told where it cannot be missed.
public class Folk56Tests : Wire48Base
{
    const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    RenderTexture rt;
    IEnumerator Shot(string name)
    {
        for(int i=0;i<25;i++) yield return null;
        var image=new Texture2D(1280,720,TextureFormat.RGB24,false); RenderTexture.active=rt; image.ReadPixels(new Rect(0,0,1280,720),0,0); image.Apply(); RenderTexture.active=null;
        Directory.CreateDirectory("D:/CONCLUSION/Checks/Look56"); File.WriteAllBytes("D:/CONCLUSION/Checks/Look56/"+name+".jpg",image.EncodeToJPG(85)); Object.Destroy(image);
    }
    [UnityTest] public IEnumerator PeopleAreBusyByDay()
    {
        yield return null; int all=0, idle=0, twos=0; var lazy=new System.Collections.Generic.List<string>();
        foreach(var n in host.folk.Where(x=>x && x.day.Length>0))
        {
            int mine=0, stands=0, places=0; Standing was=null;
            for(double t=3600;t<9*3600;t+=300) { var s=n.Planned(t); all++; mine++; if(s.act==Doing.Stand) { idle++; stands++; } if(s.act==Doing.Talk && n.chat==s) { twos++; Assert.AreEqual(n.friend.chat,n.friend.Planned(t),n.called+" talks alone"); } if(s!=was) places++; was=s; }
            if(stands>mine*.75f && !n.station48) lazy.Add($"{n.called} {n.home} {stands}/{mine} places {places}");
        }
        foreach(var l in lazy) Debug.Log("BUSY56 idle "+l); Debug.Log($"BUSY56 standing {100*idle/all}% talking in twos {100*twos/all}% idle people {lazy.Count}"); Assert.Less(idle/(float)all,.45f);
    }
    [UnityTest,Timeout(400000)] public IEnumerator Pictures()
    {
        typeof(HamletServer).GetMethod("Arrive",F).Invoke(host,new object[]{new Beginning{side=Side.Host,lot=126}});
        yield return new WaitForSeconds(2); GameHud.Stories=true;
        var hud=Object.FindAnyObjectByType<GameHud>(); var doc=Object.FindAnyObjectByType<UIDocument>(); var was=doc.panelSettings.targetTexture; rt=new RenderTexture(1280,720,24); doc.panelSettings.targetTexture=rt; var cam=Camera.main; cam.targetTexture=rt;
        yield return Shot("story1"); Assert.True(hud.Telling);
        var turn=typeof(GameHud).GetMethod("NextPage",F); turn.Invoke(hud,null); yield return Shot("story2"); for(int i=0;i<2;i++) turn.Invoke(hud,null); yield return Shot("story5"); turn.Invoke(hud,null); Assert.False(hud.Telling);
        yield return new WaitForSeconds(1); Debug.Log("GUIDE56 "+hud.Bound+" "+hud.Leading); yield return Shot("task");
        var c=host.player.GetComponent<CharacterController>(); var view=host.player.GetComponent<PlayerView>(); view.enabled=true; yield return new WaitForSeconds(1); yield return Shot("task"); var hetman=host.folk.First(n=>n && n.home=="Hetman");
        void Go(Vector3 p,Vector3 look) { c.enabled=false; c.transform.position=host.land.Rest(p)+Vector3.up*.3f; c.enabled=true; Physics.SyncTransforms(); var d=look-p; typeof(PlayerView).GetField("yaw",F).SetValue(view,Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg); }
        var court=hetman.audience48.transform; host.Advance(3600*2.2);
        Go(court.position+court.forward*7+court.right*2,court.position); yield return new WaitForSeconds(3); yield return Shot("court0");
        for(int i=1;i<5;i++) { yield return new WaitForSeconds(14); yield return Shot("court"+i); }
        Go(new Vector3(206,0,30),new Vector3(195,0,28)); yield return new WaitForSeconds(3); yield return Shot("fair0"); yield return new WaitForSeconds(16); yield return Shot("fair1");
        foreach(var n in host.folk.Where(n=>n && n.home=="Hetman")) Debug.Log($"BUSY56 {n.called} {n.Goal?.name} at {n.At?.name}");
        cam.targetTexture=null; doc.panelSettings.targetTexture=was; GameHud.Stories=false;
    }
}
#endif
