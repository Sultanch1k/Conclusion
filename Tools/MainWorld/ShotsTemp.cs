// Temporary PlayMode render harness. Copy to Assets/Tests/PlayMode of a CHECK COPY only.
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using System.Collections;
public class ShotsTemp
{
    static void Save(string filename,Vector3 eye,Vector3 target,float fov)
    {
        var camera=Camera.main;
        camera.transform.position=eye;
        camera.transform.LookAt(target);
        camera.fieldOfView=fov;
        var rt=new RenderTexture(1600,900,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){antiAliasing=4};
        camera.targetTexture=rt;
        camera.Render(); camera.Render();
        RenderTexture.active=rt;
        var tex=new Texture2D(1600,900,TextureFormat.RGB24,false);
        tex.ReadPixels(new Rect(0,0,1600,900),0,0);
        tex.Apply();
        System.IO.File.WriteAllBytes("D:/CONCLUSION/Checks/Shots/"+filename+".png",tex.EncodeToPNG());
        camera.targetTexture=null;
        RenderTexture.active=null;
        Object.Destroy(tex); Object.Destroy(rt);
    }
    [UnityTest] public IEnumerator Render()
    {
        yield return SceneManager.LoadSceneAsync("MainWorld");
        yield return null; yield return null;
        var host=Object.FindAnyObjectByType<Conclusion.World.HamletServer>();
        var view=host.player.GetComponent<Conclusion.World.PlayerView>();
        yield return new WaitForSecondsRealtime(.6f);
        var e=view.view.transform.position; var f=view.view.transform.forward;
        view.enabled=false;
        Save("1-start",e,e+f,55);
        Vector3 p=host.player.transform.position, d=host.player.transform.forward;
        Save("2-hero",p+d*2.6f+new Vector3(.7f,1.6f,0),p+Vector3.up*1.15f,38);
        for(int i=0;i<2;i++)
        {
            var t=host.family[i].transform;
            Save("3-"+i,t.position+t.forward*2.6f+t.right*.8f+Vector3.up*1.6f,t.position+Vector3.up*1.1f,38);
        }
        var m=host.trader.access.position;
        Save("4-market",m+new Vector3(-2.5f,2.3f,-5.2f),m+new Vector3(.4f,1.3f,2),50);
        Save("5-trader",m+new Vector3(-.5f,1.7f,-1.0f),host.trader.transform.position+Vector3.up*1.35f,40);
        Save("6-hamlet",new Vector3(3,20,-26),new Vector3(0,0,1),55);
        float until=Time.realtimeSinceStartup+45;
        while((!host.family[0].ActiveSite || !host.family[1].ActiveSite) && Time.realtimeSinceStartup<until) yield return null;
        yield return new WaitForSecondsRealtime(.9f);
        for(int i=0;i<2;i++)
        {
            var t=host.family[i].GetComponent<Conclusion.World.VillagerPose>().figure;
            Save("7-work-"+i,t.position-t.forward*.4f+t.right*2.9f+Vector3.up*1.7f,t.position+Vector3.up*.95f,48);
        }
        host.Command("household-1",host.family[1],"Sleep");
        host.family[1].State.GetType();
        until=Time.realtimeSinceStartup+30;
        while(host.family[1].State.ActivityMode!=NPCActivityMode.Sleeping && Time.realtimeSinceStartup<until) yield return null;
        yield return null; yield return null;
        var b=host.family[1].GetComponent<Conclusion.World.VillagerPose>().figure.position;
        Save("8-sleep",b+new Vector3(-1.2f,1.5f,-2.6f),b+new Vector3(-.9f,0,0),50);
    }
}
