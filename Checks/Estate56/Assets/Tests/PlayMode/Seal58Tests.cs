#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

// The wax of the story: what the player sees when a seal is his.
public class Seal58Tests : Wire48Base
{
    [OneTimeSetUp] public void Before() { HamletServer.Market56Wanted=true; }
    [OneTimeTearDown] public void After() { HamletServer.Market56Wanted=null; }
    [UnityTest,Timeout(300000)] public IEnumerator ANewSealIsPressedAndStaysOnTheList()
    {
        yield return new WaitForSeconds(2); var hud=Object.FindAnyObjectByType<GameHud>(); var doc=Object.FindAnyObjectByType<UIDocument>(); var was=doc.panelSettings.targetTexture;
        var rt=new RenderTexture(1600,900,24); doc.panelSettings.targetTexture=rt; var main=Camera.main; main.targetTexture=rt; host.player.GetComponent<PlayerView>().enabled=true;
        IEnumerator Shot(string n) { yield return null; var t=new Texture2D(1600,900,TextureFormat.RGB24,false); RenderTexture.active=rt; t.ReadPixels(new Rect(0,0,1600,900),0,0); t.Apply(); RenderTexture.active=null; Directory.CreateDirectory("D:/CONCLUSION/Checks/Look58"); File.WriteAllBytes("D:/CONCLUSION/Checks/Look58/"+n+".jpg",t.EncodeToJPG(90)); Object.Destroy(t); }
        for(int i=0;i<6;i++) Assert.NotNull(Resources.Load<Texture2D>("Seals/Seal_"+i));
        var s=host.Hero.Stable.tale; s.begun=true; s.off=false; int First(int part)=>System.Array.FindIndex(host.Steps,x=>x.part==part); s.step=First(1); yield return new WaitForSeconds(4.5f); Assert.False(hud.Stamping); yield return Shot("seal_card");
        s.step=First(2); yield return null; yield return null; Assert.True(hud.Stamping); yield return new WaitForSeconds(1.5f); yield return Shot("seal_stamp"); yield return new WaitForSeconds(2.5f); Assert.False(hud.Stamping);
        s.step=First(3); yield return new WaitForSeconds(4.5f); typeof(GameHud).GetMethod("Show",(System.Reflection.BindingFlags)60,null,new[]{typeof(GameHud.Panel)},null).Invoke(hud,new object[]{GameHud.Panel.Quests}); yield return new WaitForSeconds(1); yield return Shot("seal_list");
        main.targetTexture=null; doc.panelSettings.targetTexture=was;
    }
}
#endif
