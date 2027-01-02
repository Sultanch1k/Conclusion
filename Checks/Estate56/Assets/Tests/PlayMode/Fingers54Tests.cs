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

// The game in the hands of somebody who has neither keys nor a mouse.
public class Fingers54Tests : Wire48Base
{
    const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static UnityEngine.Touch At(int id,Vector2 p)=>new(){fingerId=id,position=p,tapCount=1,pressure=1,maximumPossiblePressure=1};
    static void Down(VisualElement e,int id,Vector2 p) { using var v=PointerDownEvent.GetPooled(At(id,p)); v.target=e; e.SendEvent(v); }
    static void Move(VisualElement e,int id,Vector2 p) { using var v=PointerMoveEvent.GetPooled(At(id,p)); v.target=e; e.SendEvent(v); }
    static void Up(VisualElement e,int id,Vector2 p) { using var v=PointerUpEvent.GetPooled(At(id,p)); v.target=e; e.SendEvent(v); }
    [UnityTest,Timeout(300000)] public IEnumerator AHeroIsLedByTwoThumbs()
    {
        yield return new WaitForSeconds(2);
        Pointing.Touch=true; RenderTexture rt=null; var hud=Object.FindAnyObjectByType<GameHud>(); var doc=(UIDocument)typeof(GameHud).GetProperty("Document",F).GetValue(hud);
        try
        {
            typeof(GameHud).GetMethod("BuildFingers",F).Invoke(hud,null); Preferences.Size(doc.panelSettings); Tongue.Again(doc.rootVisualElement);
            rt=new RenderTexture(1600,900,24); doc.panelSettings.targetTexture=rt; var cam=Camera.main; cam.targetTexture=rt; var view=host.player.GetComponent<PlayerView>(); view.enabled=true;
            T Of<T>(string n)=>(T)typeof(GameHud).GetField(n,F).GetValue(hud);
            IEnumerator Shot(string n) { yield return new WaitForSeconds(.5f); yield return null; var i=new Texture2D(1600,900,TextureFormat.RGB24,false); RenderTexture.active=rt; i.ReadPixels(new Rect(0,0,1600,900),0,0); i.Apply(); RenderTexture.active=null; File.WriteAllBytes("D:/CONCLUSION/Checks/Look52/t_"+n+".jpg",i.EncodeToJPG(85)); Object.Destroy(i); }
            yield return Shot("play");
            var stick=Of<VisualElement>("stick"); var zone=Of<VisualElement>("zone"); var strike=Of<Button>("strike"); var mid=stick.worldBound.center;
            // The left thumb leads, the right one turns the head at the same time.
            var from=host.player.transform.position; float yaw=view.yaw; var side=zone.worldBound.center;
            Down(stick,0,mid); Move(stick,0,mid+new Vector2(0,-200)); Down(zone,1,side);
            for(int i=1;i<=20;i++) { Move(zone,1,side+new Vector2(i*10,0)); yield return null; }
            yield return new WaitForSeconds(1);
            Assert.Greater(Vector3.Distance(from,host.player.transform.position),1,"walks"); Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(yaw,view.yaw)),15,"turns");
            Up(zone,1,side); Up(stick,0,mid); yield return new WaitForSeconds(.5f); from=host.player.transform.position; yield return new WaitForSeconds(.5f); Assert.Less(Vector3.Distance(from,host.player.transform.position),.3f,"stands");
            // The bow is drawn while the big button is held.
            host.Bag.Add(Item.Bow,1); host.Bag.Add(Item.Arrow,5); typeof(GameHud).GetMethod("Quick",F).Invoke(hud,new object[]{1}); Assert.AreEqual(Item.Bow,host.InHand);
            Down(strike,2,strike.worldBound.center); yield return new WaitForSeconds(.4f); Assert.IsTrue(host.Drawing,"draws"); yield return Shot("bow"); Up(strike,2,strike.worldBound.center); yield return new WaitForSeconds(.4f); Assert.IsFalse(host.Drawing,"lets go");
            // A building is led by the finger and put down with the button.
            var show=typeof(GameHud).GetMethod("Show",F,null,new[]{typeof(GameHud.Panel)},null);
            show.Invoke(hud,new object[]{GameHud.Panel.Craft}); yield return Shot("craft"); Assert.AreEqual(DisplayStyle.None,Of<VisualElement>("fingers").resolvedStyle.display,"a window has the screen to itself");
            show.Invoke(hud,new object[]{GameHud.Panel.Settings}); yield return Shot("menu"); show.Invoke(hud,new object[]{GameHud.Panel.Map}); yield return Shot("map"); show.Invoke(hud,new object[]{GameHud.Panel.Market}); yield return Shot("market"); show.Invoke(hud,new object[]{GameHud.Panel.Begin}); yield return Shot("begin"); show.Invoke(hud,new object[]{GameHud.Panel.None});
            var plan=typeof(GameHud).GetMethods(F).First(m=>m.Name=="Begin" && m.GetParameters().Length==1);
            plan.Invoke(hud,new object[]{host.farm.build.list.First(r=>r.id=="shed" || !r.gift)}); yield return null; Assert.IsTrue(hud.Placing);
            Down(zone,3,side+new Vector2(0,60)); Move(zone,3,side+new Vector2(120,90)); yield return Shot("build"); Up(zone,3,side+new Vector2(120,90)); hud.EndPlan(); yield return null; Assert.IsFalse(hud.Placing);
            cam.targetTexture=null;
        }
        finally { Pointing.Touch=false; doc.rootVisualElement.RemoveFromClassList("touch"); Tongue.Again(doc.rootVisualElement); doc.panelSettings.targetTexture=null; }
    }
}
#endif
