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

// Eight things that are one in the world: the trail, the dig, the horse, what others see.
public class Relic57Tests : Wire48Base
{
    const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    protected GameHud hud;
    protected void Stand(Vector3 at,float turn=0) { var c=host.Hero.Body; c.enabled=false; c.transform.SetPositionAndRotation(at+Vector3.up*.05f,Quaternion.Euler(0,turn,0)); c.enabled=true; Physics.SyncTransforms(); }
    protected void Before(Neighbour n) => Stand(n.transform.position+n.transform.forward*1.4f,n.transform.eulerAngles.y+180);
    protected void Show(GameHud.Panel p)=>typeof(GameHud).GetMethod("Show",F,null,new[]{typeof(GameHud.Panel)},null).Invoke(hud,new object[]{p});
    string Words() { hud??=Object.FindAnyObjectByType<GameHud>(); var all=""; Object.FindAnyObjectByType<UIDocument>().rootVisualElement.Query<TextElement>().ForEach(t=>all+=t.text+"\n"); return all; }

    [UnityTest,Timeout(300000)] public IEnumerator EveryThingHasItsPeopleAndItsPlace()
    {
        yield return new WaitForSeconds(1); int bad=0;
        for(int i=0;i<HamletServer.relics.Length;i++)
        {
            var r=HamletServer.relics[i]; Assert.NotNull(host.NeighbourNamed(r.teller),r.teller); Assert.NotNull(host.NeighbourNamed(r.knower),r.knower); Assert.NotNull(Resources.Load<RelicThing>("Relics/Relic_"+r.id),r.id);
            if(r.horse!="") Assert.True(host.Horses.Of(r.horse).Legend,r.horse);
            var met=new System.Collections.Generic.HashSet<int>();
            for(int round=0;round<8;round++) { var d=new RelicData{id=r.id,round=round}; if(host.Hide(i,d)) met.Add(d.place); }
            foreach(var p in r.places.Where((_,k)=>!met.Contains(k))) Debug.Log($"RELIC {r.id} never at {p}");
            if(met.Count==0) bad++; yield return null;
        }
        Assert.AreEqual(0,bad,"a thing with nowhere to lie");
    }
    [UnityTest,Timeout(300000)] public IEnumerator TheTrailTheDigAndTheHorse()
    {
        yield return new WaitForSeconds(1); hud=Object.FindAnyObjectByType<GameHud>(); var f=host.Hero; int i=0; var r=HamletServer.relics[i]; const string me=HamletServer.Owner;
        Assert.False(host.Stabling(me,HorseAct.Relic,i,0),"nobody tells it from afar");
        var a=host.NeighbourNamed(r.teller); Before(a); yield return null; typeof(GameHud).GetMethod("OpenFolk",F).Invoke(hud,new object[]{a}); yield return new WaitForSeconds(.5f); StringAssert.Contains("Розпитати",Words());
        Assert.True(host.Stabling(me,HorseAct.Relic,i,0),host.Notice); Assert.AreEqual(1,host.Trail(f,i)); yield return new WaitForSeconds(.5f); StringAssert.Contains(r.tale,Words());
        var b=host.NeighbourNamed(r.knower); Before(b); yield return null; Assert.False(host.Stabling(me,HorseAct.Relic,i,0),"he asks for something"); host.Bag.Add(r.asks,r.n); Assert.True(host.Stabling(me,HorseAct.Relic,i,0),host.Notice); Assert.AreEqual(2,host.Trail(f,i)); Assert.AreEqual(0,host.Bag[r.asks]);
        Show(GameHud.Panel.Quests); yield return new WaitForSeconds(.5f); StringAssert.Contains("Легендарні речі",Words()); StringAssert.Contains(host.RelicWhere(i),Words()); Show(GameHud.Panel.None);
        var d=host.Relic(i); Assert.GreaterOrEqual(d.place,0); host.Bag.Add(Item.Pick,1); Stand(d.at+Vector3.right*.8f); yield return new WaitForSeconds(2.2f);
        var pack=host.Packs.Find(p=>HamletServer.RelicIn(p)==i); Assert.NotNull(pack,"blue fire"); int trail=f.Stable.trail[i]; f.Stable.trail[i]=0; StringAssert.Contains("Земля мовчить",host.Dig(pack,f)); f.Stable.trail[i]=trail;
        host.Dig(pack,f); for(float t=0;t<14 && pack.Buried;t+=Time.deltaTime) { f.Health=100; yield return null; }
        Assert.False(pack.Buried,"dug out"); Assert.True(host.Mine(d)); yield return new WaitForSeconds(1); Assert.AreEqual(1,Resources.FindObjectsOfTypeAll<RelicThing>().Count(x=>x.gameObject.scene.IsValid()),"worn");
        // The horse of its master comes for half.
        var l=host.Horses.Of(r.horse); var p0=host.NearestStation(f.Place); var k=host.NeighbourNamed(p0.keeper); Before(k); yield return null; host.Bag.Add(Item.Coin,l.price); int had=host.Bag[Item.Coin]; f.Stable.stalls=3;
        Assert.True(host.Stabling(me,HorseAct.Relic,i,2),host.Notice); Assert.AreEqual(had-host.RelicHorse(l),host.Bag[Item.Coin]); Assert.True(f.Stable.horses.Any(h=>h.line==l.id)); Assert.False(host.Stabling(me,HorseAct.Relic,i,2),"only one such horse");
        // Given back: the old knowledge is worth nothing.
        Assert.True(host.Stabling(me,HorseAct.Relic,i,1)); Assert.AreEqual("",d.who); Assert.AreEqual(0,host.Trail(f,i)); Assert.AreEqual(1,d.past.Length); yield return new WaitForSeconds(1);
        Assert.AreEqual(0,Resources.FindObjectsOfTypeAll<RelicThing>().Count(x=>x.gameObject.scene.IsValid()),"taken off");
    }
    // Version 60: one thing, one horse at a time. Repeats, a dealer, a reburial and a new master never make a second one, and no circle brings coins.
    [UnityTest,Timeout(300000)] public IEnumerator NoThingGivesTwoHorses()
    {
        yield return new WaitForSeconds(1); var f=host.Hero; const string me=HamletServer.Owner; f.Stable.stalls=3; int In(string line)=>f.Stable.horses.Count(h=>h.line==line);
        for(int i=0;i<HamletServer.relics.Length;i++)
        {
            var r=HamletServer.relics[i]; var d=host.Relic(i); d.who=me; d.name=f.Name; d.seen=host.Seconds;
            if(r.horse=="") { Assert.False(host.Stabling(me,HorseAct.Relic,i,2),r.id+" has no horse"); d.who=d.name=""; continue; }
            var l=host.Horses.Of(r.horse); Before(host.NeighbourNamed(host.NearestStation(f.Place).keeper)); yield return null;
            host.Bag.Take(Item.Coin,host.Bag[Item.Coin]); Assert.False(host.Stabling(me,HorseAct.Relic,i,2),"not for nothing"); Assert.AreEqual(0,In(l.id));
            host.Bag.Add(Item.Coin,l.price*2); int had=host.Bag[Item.Coin]; Assert.True(host.Stabling(me,HorseAct.Relic,i,2),r.id+": "+host.Notice); int paid=had-host.Bag[Item.Coin]; Assert.AreEqual(l.price/2,paid);
            for(int k=0;k<5;k++) Assert.False(host.Stabling(me,HorseAct.Relic,i,2)); Assert.AreEqual(1,In(l.id)); Assert.AreEqual(had-paid,host.Bag[Item.Coin],"a repeat costs nothing");
            // Buried again and found by the same hands: the horse is still here, so there is no second.
            Assert.True(host.Stabling(me,HorseAct.Relic,i,1)); Assert.False(host.Stabling(me,HorseAct.Relic,i,2)); d.who=me; d.name=f.Name; d.seen=host.Seconds; Assert.False(host.Stabling(me,HorseAct.Relic,i,2)); Assert.AreEqual(1,In(l.id));
            // The dealer and the thing again: always a loss.
            var h=f.Stable.horses.First(x=>x.line==l.id); int gives=host.DealerGives(h); Assert.Less(gives,paid); Debug.Log($"RELIC60 {r.id} horse {l.id} list {l.price} paid {paid} dealer {gives} lost {paid-gives}");
            f.Stable.horses=f.Stable.horses.Where(x=>x!=h).ToArray(); host.Bag.Take(Item.Horse,host.Bag[Item.Horse]); d.who=d.name="";
        }
    }
    // SIM58 feared many cheap horses through one thing. While the horse has any master, here or in a saved record, the next holder of the thing gets none.
    [UnityTest,Timeout(300000)] public IEnumerator ASoldHorseOpensNoSecondOne()
    {
        yield return new WaitForSeconds(1); Guest("anna"); yield return Until(()=>host.Visitors.Exists(v=>v.Name=="anna"),15); var a=host.Visitors.Find(v=>v.Name=="anna").Fighter; var f=host.Hero; const string me=HamletServer.Owner; f.Stable.stalls=a.Stable.stalls=3;
        int i=System.Array.FindIndex(HamletServer.relics,r=>r.horse!=""); var d=host.Relic(i); var l=host.Horses.Of(HamletServer.relics[i].horse); void Mine() { d.who=me; d.name=f.Name; d.seen=host.Seconds; } Mine(); Before(host.NeighbourNamed(host.NearestStation(f.Place).keeper)); yield return null; host.Bag.Add(Item.Coin,l.price*2);
        Assert.True(host.Stabling(me,HorseAct.Relic,i,2),host.Notice); var h=f.Stable.horses.First(x=>x.line==l.id); f.Stable.horses=f.Stable.horses.Where(x=>x!=h).ToArray(); a.Stable.horses=a.Stable.horses.Append(h).ToArray();
        Assert.False(host.Stabling(me,HorseAct.Relic,i,2),"anna has it"); Assert.True(host.Stabling(me,HorseAct.Relic,i,1)); Mine(); Assert.False(host.Stabling(me,HorseAct.Relic,i,2),"found again"); Debug.Log("RELIC61 while it lives with somebody: "+host.Notice);
        a.Stable.horses=new HorseData[0]; bool again=host.Stabling(me,HorseAct.Relic,i,2); Debug.Log($"RELIC61 when nobody has it: again {again} {host.Notice}");
    }
    [UnityTest,Timeout(300000)] public IEnumerator TheEarthTakesItBackAndGuestsLearnNoKeys()
    {
        yield return new WaitForSeconds(1); var d=host.Relic(3); d.who="far-away"; d.name="Остап"; d.seen=host.Seconds; d.at=Vector3.one;
        var sheet=(FirmsData)typeof(HamletServer).GetMethod("FirmsFor",F).Invoke(host,new object[]{"far-away"}); var mine=sheet.relics.First(x=>x.id==d.id); Assert.AreEqual("",mine.who); Assert.AreEqual(Vector3.zero,mine.at); Assert.AreNotEqual("Остап",mine.name);
        sheet=(FirmsData)typeof(HamletServer).GetMethod("FirmsFor",F).Invoke(host,new object[]{"other"}); Assert.AreEqual("Остап",sheet.relics.First(x=>x.id==d.id).name);
        yield return new WaitForSeconds(1.5f); Assert.AreEqual("Остап",d.name); d.seen=host.Seconds-15*86400*72d; yield return new WaitForSeconds(1.5f); Assert.AreEqual("",d.name); Assert.AreEqual("Остап",d.past[0]);
    }
}
[Explicit] public sealed class RelicLook57 : Relic57Tests
{
    [UnityTest,Timeout(300000)] public IEnumerator Pictures()
    {
        yield return new WaitForSeconds(2); hud=Object.FindAnyObjectByType<GameHud>(); var doc=Object.FindAnyObjectByType<UIDocument>(); var was=doc.panelSettings.targetTexture;
        var rt=new RenderTexture(1600,900,24); var cam=new GameObject("eye").AddComponent<Camera>(); cam.targetTexture=rt; cam.fieldOfView=32;
        IEnumerator Shot(string n) { for(int i=0;i<12;i++) yield return null; var t=new Texture2D(1600,900,TextureFormat.RGB24,false); RenderTexture.active=rt; t.ReadPixels(new Rect(0,0,1600,900),0,0); t.Apply(); RenderTexture.active=null; Directory.CreateDirectory("D:/CONCLUSION/Checks/Look57"); File.WriteAllBytes("D:/CONCLUSION/Checks/Look57/"+n+".jpg",t.EncodeToJPG(90)); Object.Destroy(t); }
        var at=host.Hero.Place; foreach(var set in new[]{new[]{0,1,4,7,6},new[]{2},new[]{3},new[]{5}})
        {
            for(int i=0;i<8;i++) { var d=host.Relic(i); d.who=set.Contains(i)?HamletServer.Owner:""; d.name=set.Contains(i)?host.Hero.Name:""; }
            yield return new WaitForSeconds(1.2f); var p=host.player.transform;
            foreach(var (n,a) in set.Length>1?new[]{("front",0f),("left",-75f),("right",70f),("back",180f)}:new[]{("front",15f)})
            {
                var look=p.position+Vector3.up*(set.Length>1?1.05f:1.35f); cam.transform.position=look+Quaternion.Euler(0,p.eulerAngles.y+a,0)*Vector3.forward*(set.Length>1?3.6f:1.7f)+Vector3.up*.15f; cam.transform.LookAt(look); yield return Shot($"{set[0]}_{n}");
            }
        }
        cam.targetTexture=null; Object.Destroy(cam.gameObject); doc.panelSettings.targetTexture=rt; var main=Camera.main; main.targetTexture=rt; host.player.GetComponent<PlayerView>().enabled=true;
        host.Hero.Stable.trail[1]=1; host.Relic(1).name=""; host.Relic(1).who=""; Show(GameHud.Panel.Quests); yield return new WaitForSeconds(1); yield return Shot("ui_list");
        var a0=host.NeighbourNamed(HamletServer.relics[1].knower); Show(GameHud.Panel.None); Before(a0); yield return new WaitForSeconds(1); typeof(GameHud).GetMethod("OpenFolk",F2).Invoke(hud,new object[]{a0}); yield return new WaitForSeconds(1); yield return Shot("ui_talk");
        main.targetTexture=null; doc.panelSettings.targetTexture=was;
    }
    const BindingFlags F2=BindingFlags.Instance|BindingFlags.NonPublic;
}
#endif
