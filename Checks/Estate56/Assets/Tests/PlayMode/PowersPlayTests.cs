using System;
using System.Collections;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// The whole way to a certificate in one call, for tests about what comes after it.
public static class Pupil
{
    public static void Master(HamletServer host,Fighter f,Course c)
    {
        var t=host.farm.courses.trials[(int)c];
        host.Deed(f,c,9999); host.Did(f,t.what,t.need);
        host.RegardOf(host.TiesOf(f.Key),t.vouchers[0]).opinion=60;
    }
}

// Block 43: five rulers with their own wishes, an embassy, a word in the council, and the ladder to a certificate and to an office.
public class PowersPlayTests : WirePlay
{
    const string Owner=HamletServer.Owner;
    FolkHouse Of(string id)=>host.Houses.First(h=>h.Rule.id==id);
    Neighbour Head(string home)=>host.folk.First(n=>n.home==home && n.isActiveAndEnabled);
    void Before(Neighbour n)
    {
        n.Agent.enabled=false;
        host.player.enabled=false;
        host.player.transform.position=n.transform.position+n.transform.forward*1.4f+Vector3.up*.05f;
        host.player.enabled=true;
        Physics.SyncTransforms();
    }
    IEnumerator Morning() { for(int i=0;i<300 && Math.Abs((host.Seconds/3600+8)%24-10)>.3;i++) host.Advance(300); yield return null; }

    [UnityTest] public IEnumerator RulersActByThemselvesAndTheWorldRemembersIt()
    {
        yield return null;
        host.hunt.raid.firstDay=9999;
        Assert.AreEqual(5,host.World.powers.Length); Assert.AreEqual(10,host.World.pairs.Length);
        Assert.AreEqual(Pact.War,host.PactOf(Side.Host,Side.Crown)); Assert.AreEqual(Pact.Alliance,host.PactOf(Side.Khan,Side.Host));
        for(int i=0;i<120;i++) host.Advance(3600);
        Assert.GreaterOrEqual(host.World.news.Length,8); Assert.LessOrEqual(host.World.news.Length,12);
        Assert.True(host.World.Fine());
        var d=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(host.Capture()));
        Assert.IsNull(d.Problem()); CollectionAssert.AreEqual(host.World.news,d.folk.powers.news);
        Assert.IsNull(JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(host.Capture()).Replace("\"powers\":","\"nothing\":")).Problem(),"Older worlds open");
    }

    [UnityTest] public IEnumerator AnEnvoyBringsAPact()
    {
        yield return Morning();
        host.World.next=double.MaxValue; host.Bag.Grow(100);
        var hetman=Head("Hetman"); var tsar=Head("Voivode");
        Before(hetman); yield return null;
        Assert.False(host.Speak(Owner,Parley.Envoy,hetman,(int)Side.Tsar),"Nobody gives a letter to a stranger");
        host.RegardOf(host.Ties,"Hetman").opinion=55;
        Assert.True(host.Speak(Owner,Parley.Envoy,hetman,(int)Side.Tsar)); var e=host.Embassy; Assert.NotNull(e); Assert.AreEqual(Side.Tsar,e.to);
        Assert.False(host.Speak(Owner,Parley.Envoy,hetman,(int)Side.Khan),"One at a time");
        Before(tsar); yield return null;
        Assert.False(host.Speak(Owner,Parley.Speech,tsar,0),"Without a gift nobody speaks"); host.Bag.Add(Item.BigFish,1);
        float toll=host.Toll(Of("Merchant"));
        Assert.True(host.Speak(Owner,Parley.Speech,tsar,0)); Assert.AreEqual(0,host.Bag[Item.BigFish]);
        for(int i=0;i<3;i++) Assert.True(host.Speak(Owner,Parley.Speech,tsar,(int)HamletServer.Wants(e)));
        Assert.True(e.answered); Assert.AreEqual(Pact.Trade,host.PactOf(Side.Host,Side.Tsar)); Assert.AreEqual(toll/2,host.Toll(Of("Merchant")),.001f,"A pact opens the gate");
        Before(hetman); yield return null;
        int coins=host.Bag[Item.Coin]; Assert.True(host.Speak(Owner,Parley.Envoy,hetman)); Assert.AreEqual(coins+250,host.Bag[Item.Coin]); Assert.IsNull(host.Embassy);
        // One word a day in the council.
        host.RegardOf(host.Ties,"Hetman").opinion=100;
        Assert.False(host.Speak(Owner,Parley.Counsel,hetman,(int)Side.Tsar,(int)Pact.Truce),"There is no war with him");
        host.Speak(Owner,Parley.Counsel,hetman,(int)Side.Crown,(int)Pact.Truce); Assert.AreEqual(host.FolkDays,host.Counselled.day);
        Assert.False(host.Speak(Owner,Parley.Counsel,hetman,(int)Side.Crown,(int)Pact.Truce),"Once a day");
        var hud=UnityEngine.Object.FindAnyObjectByType<GameHud>(); hud.Toggle(GameHud.Panel.Realm); yield return null; yield return null; hud.Toggle(GameHud.Panel.Realm);
    }

    [UnityTest] public IEnumerator CertificatesAndOfficesAreLadders()
    {
        yield return Morning();
        host.Bag.Grow(100); host.Bag.Add(Item.Coin,1500);
        host.player.enabled=false; host.player.transform.position=host.office.access.position+Vector3.up*.05f; host.player.enabled=true; Physics.SyncTransforms(); yield return null;
        Assert.True(host.Attend(Owner,Lecture.Enrol,(int)Course.Administration)); host.Advance(30*3600); Assert.AreEqual(0,host.Learned,"Waiting teaches nothing");
        Assert.True(host.Attend(Owner,Lecture.Heard)); host.Deed(host.Hero,Course.Administration,999); Assert.False(host.ReadyForExam);
        host.Did(host.Hero,Feat.Harvest,1,(int)Item.Beet); host.Did(host.Hero,Feat.Harvest,1,(int)Item.Beet); Assert.AreEqual(1,host.Feats,"The same crop counts once");
        host.Did(host.Hero,Feat.Harvest,1,(int)Item.Onion); host.Did(host.Hero,Feat.Harvest,1,(int)Item.Grain); Assert.False(host.ReadyForExam,"Nobody speaks for him");
        host.RegardOf(host.Ties,"Miller").opinion=40; host.Advance(30); Assert.True(host.ReadyForExam);
        var k=host.farm.ranks.list.First(x=>x.id=="Penman");
        Assert.AreEqual(5,host.StepsTo(k).Count); Assert.False(host.StepsTo(k)[0].done);
        host.StudyOf(host.Hero).passed=new[]{"Administration"}; host.StudyOf(host.Hero).days=new[]{0};
        var r=host.RegardOf(host.Ties,"Scribe"); r.opinion=80; r.done=3;
        Assert.IsNotNull(host.Unfit(k),"Two other houses have to vouch"); foreach(var id in new[]{"Hetman","Quarter"}) host.RegardOf(host.Ties,id).opinion=40;
        Assert.IsNull(host.Unfit(k),host.Unfit(k));
    }
}
