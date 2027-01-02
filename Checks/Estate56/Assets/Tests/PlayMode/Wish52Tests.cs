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

// Block 52: the board of orders between players.
public class Wish52Tests : Wire48Base
{
    const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static Stock Bag(Fighter f)=>(Stock)typeof(Fighter).GetProperty("Bag",F).GetValue(f);
    void Stand(Fighter f,Vector3 at) { var c=f.Body; c.enabled=false; c.transform.position=at+Vector3.up*.05f; c.enabled=true; Physics.SyncTransforms(); }
    bool Ask(Fighter f,WishAct what,int a,int n=0,int coins=0)
    {
        var args=new object[]{f,(byte)what,a,n,coins,false};
        var said=typeof(HamletServer).GetMethod("ServeWish",F).Invoke(host,args); Debug.Log($"WISH52 {what} {a} {n} {coins}: {args[5]} {said}"); return (bool)args[5];
    }

    [UnityTest] public IEnumerator AnOrderPaysTheMakerAndWaitsForItsOwner()
    {
        yield return Until(()=>host.Bag[Item.Horse]==1,5);
        Guest("maker"); yield return Until(()=>host.Visitors.Count==1,15);
        var v=host.Visitors.Single(); var maker=(Fighter)typeof(Visitor).GetProperty("Fighter",F).GetValue(v); var boss=host.Hero;
        var stall=host.trader.access.position; Bag(boss).Take(Item.Coin,Bag(boss)[Item.Coin]); Bag(maker).Take(Item.Axe,Bag(maker)[Item.Axe]);
        Assert.False(Ask(boss,WishAct.Post,(int)Item.Axe,2,40),"Far from the stall"); Stand(boss,stall); Stand(maker,stall+Vector3.right*.5f);
        Assert.False(Ask(boss,WishAct.Post,(int)Item.Axe,2,40),"No coins"); Bag(boss).Add(Item.Coin,300);
        Assert.False(Ask(boss,WishAct.Post,(int)Item.Axe,2,1),"Too cheap"); Assert.False(Ask(boss,WishAct.Post,(int)Item.Axe,-2,40)); Assert.False(Ask(boss,WishAct.Post,(int)Item.Coin,2,1)); Assert.False(Ask(boss,WishAct.Post,(int)Item.Axe,999999999,40));
        Assert.True(Ask(boss,WishAct.Post,(int)Item.Axe,2,40)); Assert.AreEqual(220,Bag(boss)[Item.Coin]);
        var w=host.Wishes.Single(x=>host.Mine(x)); int purse=Bag(maker)[Item.Coin];
        Assert.False(Ask(boss,WishAct.Fill,w.id,1),"His own"); Assert.False(Ask(maker,WishAct.Fill,w.id,1),"Nothing to give"); Assert.False(Ask(maker,WishAct.Cancel,w.id)); Assert.False(Ask(maker,WishAct.Collect,w.id));
        Bag(maker).Add(Item.Axe,1); Assert.True(Ask(maker,WishAct.Fill,w.id,5)); Assert.AreEqual(purse+40,Bag(maker)[Item.Coin]); Assert.AreEqual(0,Bag(maker)[Item.Axe]);
        // The file and the letter to a guest keep it, and the guest does not learn the key of its owner.
        var d=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(host.Capture())); Assert.IsNull(d.Problem()); Assert.True(d.folk.firms.wishes.Any(x=>x.who==w.who && x.have==1));
        var letter=(FirmsData)typeof(HamletServer).GetMethod("FirmsFor",F).Invoke(host,new object[]{"stranger"}); Assert.True(letter.wishes.All(x=>x.who=="")); Assert.AreEqual(boss.Name,letter.wishes.Single(x=>x.id==w.id).name);
        int axes=Bag(boss)[Item.Axe]; Assert.True(Ask(boss,WishAct.Collect,w.id)); Assert.AreEqual(axes+1,Bag(boss)[Item.Axe]); Assert.False(Ask(boss,WishAct.Collect,w.id));
        Assert.True(Ask(boss,WishAct.Cancel,w.id)); Assert.AreEqual(260,Bag(boss)[Item.Coin]); Assert.False(host.Wishes.Any(x=>x.id==w.id));
        // Nobody brought it in time: the coins come home.
        Assert.True(Ask(boss,WishAct.Post,(int)Item.Nails,10,2)); Assert.AreEqual(240,Bag(boss)[Item.Coin]);
        for(int i=0;i<5;i++) host.Advance(86400); int late=Bag(boss)[Item.Coin]; yield return new WaitForSeconds(2.5f); Debug.Log($"WISH52 coins {late} then {Bag(boss)[Item.Coin]}"); Assert.GreaterOrEqual(Bag(boss)[Item.Coin],late+18); Assert.False(host.Wishes.Any(x=>host.Mine(x)));
        var town=host.Wishes.Where(x=>x.who=="").ToArray(); foreach(var t in town) Debug.Log($"WISH52 town {t.item} x{t.need} for {t.coins}"); Assert.IsNotEmpty(town); Assert.LessOrEqual(town.Length,host.WishRule.townMost);
        System.Enum.TryParse<Item>(town[0].item,out var made); Bag(maker).Grow(400); Bag(maker).Add(made,town[0].need+1); purse=Bag(maker)[Item.Coin]; Stand(maker,stall);
        int pays=town[0].need*town[0].coins; Assert.True(Ask(maker,WishAct.Fill,town[0].id,town[0].need)); Assert.AreEqual(purse+pays,Bag(maker)[Item.Coin]); Assert.False(host.Wishes.Any(x=>x.id==town[0].id));
    }

    [UnityTest] public IEnumerator TheBoardIsSeenAtTheStall()
    {
        yield return Until(()=>host.Bag[Item.Horse]==1,5); yield return new WaitForSeconds(2);
        Stand(host.Hero,host.trader.access.position); host.Bag.Add(Item.Coin,500); host.Bag.Add(Item.Axe,1);
        Ask(host.Hero,WishAct.Post,(int)Item.Sabre,1,90); yield return new WaitForSeconds(1);
        var hud=Object.FindAnyObjectByType<GameHud>(); var doc=hud.GetComponent<UIDocument>() ?? Object.FindAnyObjectByType<UIDocument>(); var was=doc.panelSettings.targetTexture;
        var rt=new RenderTexture(1600,900,24); doc.panelSettings.targetTexture=rt; var cam=Camera.main; var old=cam.targetTexture;
        IEnumerator Shot(string name)
        {
            cam.targetTexture=rt; for(int i=0;i<25;i++) yield return null;
            var image=new Texture2D(1600,900,TextureFormat.RGB24,false); RenderTexture.active=rt; image.ReadPixels(new Rect(0,0,1600,900),0,0); image.Apply(); RenderTexture.active=null;
            File.WriteAllBytes("D:/CONCLUSION/Checks/W52"+name+".png",image.EncodeToPNG()); cam.targetTexture=old;
        }
        typeof(GameHud).GetField("wishesOn",F).SetValue(hud,true);
        typeof(GameHud).GetMethod("Show",F,null,new[]{typeof(GameHud.Panel)},null).Invoke(hud,new object[]{GameHud.Panel.Market}); yield return Shot("board");
        var root=doc.rootVisualElement; var words=root.Query<Label>().ToList().Select(l=>l.text).Concat(root.Query<Button>().ToList().Select(b=>b.text)).ToArray(); doc.panelSettings.targetTexture=was;
        Assert.True(words.Any(t=>t.Contains("Ваше замовлення"))); Assert.True(words.Any(t=>t=="Скасувати")); Assert.True(words.Any(t=>t.StartsWith("Замовити за")));
    }
}
#endif
