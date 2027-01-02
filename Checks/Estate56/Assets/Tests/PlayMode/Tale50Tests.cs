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

// Block 50: the story that brings a newcomer through every side of the life here.
public class Tale50Tests : Wire48Base
{
    const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    object Call(string name,params object[] a)=>typeof(HamletServer).GetMethods(F).First(m=>m.Name==name && m.GetParameters() is var p && p.Length==a.Length && p.Zip(a,(x,y)=>x.ParameterType.IsInstanceOfType(y)).All(x=>x)).Invoke(host,a);
    Stock Bag(Fighter f)=>(Stock)typeof(Fighter).GetProperty("Bag",F).GetValue(f);
    void Stand(Fighter f,Vector3 at) { var c=f.Body; c.enabled=false; c.transform.position=at+Vector3.up*.05f; c.enabled=true; Physics.SyncTransforms(); }
    void Tick(Fighter f)=>Call("TaleTick",f);
    object Priv(string field)=>typeof(HamletServer).GetField(field,F).GetValue(host);
    int At(string key)=>System.Array.FindIndex(HamletServer.tale,s=>s.key==key);
    Neighbour Ruler(Side s)=>host.folk.First(n=>n && n.home==HamletServer.Ruler(s));

    [UnityTest] public IEnumerator TheStoryLeadsFromTheChestToTheRoadOfOnesOwn()
    {
        yield return Until(()=>host.Bag[Item.Horse]==1,5);
        var f=host.Hero; var t=host.MyTale; var bag=Bag(f); Assert.AreEqual(0,t.step); Assert.False(t.off);
        void Now(string key) => Assert.AreEqual(key,host.TaleNow?.key);
        foreach(var i in Meals()) bag.Take(i,bag[i]);
        Now("bread"); Tick(f); Now("bread"); bag.Add(Item.Food,1); Tick(f); Now("eat"); Tick(f); Now("eat");
        typeof(Fighter).GetProperty("Satiety",F).SetValue(f,f.Satiety-30); Tick(f); Assert.True(host.Consume(HamletServer.Owner,Item.Food)); Tick(f); Now("wood");
        Tick(f); for(int k=0;k<5;k++) { bag.Add(Item.Wood,1); Tick(f); } Now("sow");
        host.FieldsOf(host.Abode)[0].Plot.GetType().GetProperty("Stage",F)?.SetValue(host.FieldsOf(host.Abode)[0].Plot,Phase.Growing); Tick(f); Now("make");
        f.GetType().GetProperty("Making",F).SetValue(f,new Handwork()); Tick(f); f.GetType().GetProperty("Making",F).SetValue(f,null); int coins=bag[Item.Coin]; Tick(f); Now("ride");
        Assert.AreEqual(coins+4,bag[Item.Coin]); f.Stable.lesson=3; Tick(f); Now("letter"); f.Stable.lesson=5; Tick(f); Now("ruler");
        var ruler=Ruler(f.Side); Assert.NotNull(host.TaleSpot()); Call("RegardOf",Priv("ties"),ruler.home); Tick(f); Now("errand");
        var mine=(Errands)Priv("mine"); mine.done++; Tick(f); Now("inn");
        Stand(f,host.TaleSpot().Value); Tick(f); Now("fair"); Stand(f,host.trader.access.position); Tick(f); Now("sell"); Tick(f);
        bag.Take(Item.Wood,2); bag.Add(Item.Coin,3); Tick(f); Now("bandage"); bag.Add(Item.Bandage,1); Tick(f); Now("clerk");
        coins=bag[Item.Coin]; Stand(f,host.office.access.position); Tick(f); Now("study"); Assert.AreEqual(coins+100,bag[Item.Coin],"The money for the first science");
        ((StudyData)Priv("study")).heard=true; Tick(f); Now("hunt"); Call("TaleDeed",f,"band"); Tick(f); Now("hunt"); Call("TaleDeed",f,"hunt"); Tick(f); Now("band");
        Call("TaleDeed",f,"band"); Tick(f); Now("flag"); Assert.NotNull(host.TaleSpot()); host.MyPath.claims=1; Tick(f); Now("way");
        Assert.False(host.Stabling(HamletServer.Owner,HorseAct.Tale,-1,2),"Not in front of the ruler"); Stand(f,ruler.transform.position+ruler.transform.forward*1.5f);
        Assert.True(host.Stabling(HamletServer.Owner,HorseAct.Tale,-1,2)); Tick(f); Assert.Null(host.TaleNow); Assert.AreEqual(2,t.way);
        Assert.True(host.Stabling(HamletServer.Owner,HorseAct.Tale,-1,4)); Assert.AreEqual(4,t.way,"One may turn at any time");
        host.MyPath.claims=0; ((StudyData)Priv("study")).heard=false;
    }
    static Item[] Meals()=>new[]{Item.Food};

    [UnityTest] public IEnumerator EveryLandHasSomebodyToTellItAndItCanBePutAside()
    {
        yield return Until(()=>host.Bag[Item.Horse]==1,5);
        foreach(var s in new[]{Side.Host,Side.Crown,Side.Tsar,Side.Khan,Side.Free})
        {
            Assert.NotNull(Ruler(s)); for(int i=0;i<HamletServer.taleParts.Length;i++) { var p=host.TalePart(i,s); StringAssert.DoesNotContain("{",p.who+p.word); Assert.AreNotEqual("Правитель",p.who); }
        }
        var f=host.Hero; Assert.True(host.Stabling(HamletServer.Owner,HorseAct.Tale,-1,0)); Assert.Null(host.TaleNow); Bag(f).Add(Item.Food,1); Tick(f); Assert.AreEqual(0,host.MyTale.step);
        Assert.True(host.Stabling(HamletServer.Owner,HorseAct.Tale,-1,-1)); Tick(f); Assert.AreEqual(1,host.MyTale.step);
    }

    [UnityTest] public IEnumerator TheBandsGrowWithWhatHeHasTaken()
    {
        yield return Until(()=>host.Bag[Item.Horse]==1,5);
        var f=host.Hero; var l=host.Wilds.places.First(x=>x.id=="Bor"); Stand(f,host.SpotOf(l)+Vector3.forward*20);
        int Men() { Call("Rouse",l); int n=host.MenAt(l); Call("Disband"); return n; }
        for(int won=0;won<5;won++) { host.MyPath.claims=won; Assert.AreEqual(won<host.Wilds.bands.Length?Mathf.Min(l.men,host.Wilds.bands[won]):l.men,Men()); } host.MyPath.claims=0;
        // Two places can be fought for at the same time, and nobody stands in two bands.
        host.MyPath.claims=0; var two=host.Wilds.places.First(x=>!x.throne && x!=l); Call("Rouse",l); Stand(f,host.SpotOf(two)+Vector3.forward*20); Call("Rouse",two);
        Assert.AreEqual(2,host.MenAt(l)); Assert.AreEqual(2,host.MenAt(two));
        yield return null;
    }

    [UnityTest] public IEnumerator EveryBridgeIsWalkedOverWithoutAJump()
    {
        yield return Until(()=>host.Bag[Item.Horse]==1,5);
        var f=host.Hero; int n=0;
        foreach(var b in Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None).Where(c=>c.name.StartsWith("Proxy bridge")).ToArray())
        {
            var t=b.transform; var half=Vector3.Scale(b.size,t.lossyScale)*.5f; var c=t.TransformPoint(b.center); bool lx=half.x>half.z; var ax=lx?t.right:t.forward; float l=lx?half.x:half.z;
            // Whoever has fallen into the river beside it walks out by himself.
            var side=lx?t.forward:t.right; var ground=Terrain.activeTerrain; float w=lx?half.z:half.x;
            foreach(int e in new[]{-1,1}) if(c.y>.2f)
            {
                var bed=c+side*(w+5); bed.y=ground.SampleHeight(bed)+ground.transform.position.y; host.Equip(HamletServer.Owner,Item.Count); Stand(f,bed); yield return null;
                for(float end=Time.time+20;Time.time<end && f.Place.y<.1f;) { host.MoveIntent(HamletServer.Owner,ax*e,false); yield return null; }
                host.MoveIntent(HamletServer.Owner,Vector3.zero,false); Assert.GreaterOrEqual(f.Place.y,.1f,$"{c} the bank {e} is too steep at {f.Place}");
            }
            foreach(int e in new[]{-1,1}) foreach(bool ride in new[]{false,true})
            {
                host.Equip(HamletServer.Owner,Item.Count); Stand(f,host.land.Rest(c+ax*e*(l+4))); yield return new WaitForSeconds(.3f);
                if(ride) host.Equip(HamletServer.Owner,Item.Horse);
                for(float end=Time.time+5;Time.time<end && Vector3.Dot(f.Place-c,ax*e)>l-4;) { host.MoveIntent(HamletServer.Owner,-ax*e,false); yield return null; }
                host.MoveIntent(HamletServer.Owner,Vector3.zero,false);
                Assert.Less(Vector3.Dot(f.Place-c,ax*e),l-3,$"{c} end {e} horse {ride} at {f.Place}"); Assert.Greater(f.Place.y,c.y+half.y-.1f,$"{c} end {e} horse {ride}"); n++;
            }
        }
        Assert.AreEqual(20,n);
    }

    [UnityTest] public IEnumerator PicturesOfTheStory()
    {
        yield return Until(()=>host.Bag[Item.Horse]==1,5);
        var hud=Object.FindAnyObjectByType<GameHud>(); var doc=hud.GetComponent<UIDocument>() ?? Object.FindAnyObjectByType<UIDocument>(); var was=doc.panelSettings.targetTexture;
        var rt=new RenderTexture(1600,900,24); doc.panelSettings.targetTexture=rt; var cam=Camera.main; var old=cam.targetTexture;
        IEnumerator Shot(string name)
        {
            cam.targetTexture=rt; for(int i=0;i<25;i++) yield return null;
            var image=new Texture2D(1600,900,TextureFormat.RGB24,false); RenderTexture.active=rt; image.ReadPixels(new Rect(0,0,1600,900),0,0); image.Apply(); RenderTexture.active=null;
            File.WriteAllBytes("D:/CONCLUSION/Checks/T50"+name+".png",image.EncodeToPNG()); cam.targetTexture=old;
        }
        var show=typeof(GameHud).GetMethod("Show",F,null,new[]{typeof(GameHud.Panel)},null);
        yield return new WaitForSeconds(1.5f); yield return Shot("card");
        show.Invoke(hud,new object[]{GameHud.Panel.Quests}); yield return Shot("page");
        host.MyTale.step=HamletServer.tale.Length-1; host.MyTale.have=0; yield return Shot("ways");
        doc.panelSettings.targetTexture=was;
    }
}
#endif
