#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

// The settings: text grows, a key can be changed and then does its work, two actions never share one.
public class Settings53Tests : Wire48Base
{
    const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    [UnityTest,Timeout(300000)] public IEnumerator KeysAndTextFollowTheChoice()
    {
        int text=Preferences.Text; Preferences.StandardKeys();
        var hud=Object.FindAnyObjectByType<GameHud>(); yield return new WaitForSeconds(2);
        var doc=(UIDocument)typeof(GameHud).GetProperty("Document",F).GetValue(hud);
        var show=typeof(GameHud).GetMethod("Show",F,null,new[]{typeof(GameHud.Panel)},null);
        var rt=new RenderTexture(1280,720,24); doc.panelSettings.targetTexture=rt; var cam=Camera.main; cam.targetTexture=rt;
        IEnumerator Shot(string name)
        {
            for(int i=0;i<25;i++) yield return null;
            var image=new Texture2D(1280,720,TextureFormat.RGB24,false); RenderTexture.active=rt; image.ReadPixels(new Rect(0,0,1280,720),0,0); image.Apply(); RenderTexture.active=null;
            Directory.CreateDirectory("D:/CONCLUSION/Checks/Look53"); File.WriteAllBytes("D:/CONCLUSION/Checks/Look53/"+name+".jpg",image.EncodeToJPG(88)); Object.Destroy(image);
        }
        var board=Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
        InputSystem.EnableDevice(board); host.player.GetComponent<PlayerView>().enabled=true;
        // Without a window in front the keys would be dropped.
        var focus=InputSystem.settings.backgroundBehavior; InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        var editor=InputSystem.settings.editorInputBehaviorInPlayMode; InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        IEnumerator Press(Key k)
        {
            InputSystem.QueueStateEvent(board,new KeyboardState(k)); yield return null; yield return null;
            InputSystem.QueueStateEvent(board,new KeyboardState()); yield return null; yield return null;
        }
        try
        {
            show.Invoke(hud,new object[]{GameHud.Panel.Settings});
            for(int i=0;i<4;i++) { typeof(GameHud).GetField("settingsOn",F).SetValue(hud,i); typeof(GameHud).GetField("drawn",F).SetValue(hud,0); yield return Shot("set"+i); }
            typeof(GameHud).GetField("binding",F).SetValue(hud,(KeyAct?)KeyAct.Bag);
            yield return Press(Key.M);
            Assert.AreEqual(Key.M,Preferences.Of(KeyAct.Bag)); Assert.AreEqual(Key.I,Preferences.Of(KeyAct.Map),"the map takes the key the bag had"); Assert.AreEqual("візьміть M, карта I, Esc",Tongue.Say("візьміть ‹I›, карта ‹M›, Esc"));
            Assert.AreEqual(GameHud.Panel.Settings,hud.Shown,"the pressed key does nothing else");
            typeof(GameHud).GetField("binding",F).SetValue(hud,(KeyAct?)KeyAct.Bag);
            yield return Press(Key.Escape);
            Assert.AreEqual(Key.M,Preferences.Of(KeyAct.Bag)); Assert.AreEqual(GameHud.Panel.Settings,hud.Shown,"Esc only gives up the choice");
            Assert.IsFalse(Preferences.Bind(KeyAct.Bag,Key.Digit1)); Assert.IsFalse(Preferences.Bind(KeyAct.Bag,Key.Tab));
            show.Invoke(hud,new object[]{GameHud.Panel.None});
            yield return Press(Key.M); Assert.AreEqual(GameHud.Panel.Bag,hud.Shown,"the new key opens the bag");
            for(int i=0;i<Preferences.texts.Length;i++)
            {
                Preferences.Text=i; Preferences.Size(doc.panelSettings);
                foreach(var p in new[]{GameHud.Panel.None,GameHud.Panel.Quests,GameHud.Panel.Map,GameHud.Panel.Market,GameHud.Panel.Craft,GameHud.Panel.Settings})
                {
                    show.Invoke(hud,new object[]{p}); yield return Shot($"t{i}_{p}");
                    if(p==GameHud.Panel.None) continue;
                    var w=doc.rootVisualElement.Q(className:"window").worldBound; var all=doc.rootVisualElement.worldBound;
                    Assert.IsTrue(w.yMin>=all.yMin-1 && w.yMax<=all.yMax+1 && w.xMin>=all.xMin-1 && w.xMax<=all.xMax+1,$"{p} fits at size {i}: {w} in {all}");
                }
            }
        }
        finally { InputSystem.settings.backgroundBehavior=focus; InputSystem.settings.editorInputBehaviorInPlayMode=editor; Preferences.Text=text; Preferences.StandardKeys(); cam.targetTexture=null; doc.panelSettings.targetTexture=null; }
    }
}
#endif
