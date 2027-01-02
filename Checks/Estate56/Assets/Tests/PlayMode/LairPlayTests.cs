using System;
using System.Collections;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Block 44: holdings, thrones, the wagon and the road that joins them.
public class LairPlayTests : WirePlay
{
    const string Owner=HamletServer.Owner;
    Lair Of(string id)=>host.Wilds.places.First(l=>l.id==id);
    Rover[] Out=>host.wild.OfType<Rover>().Where(r=>r is not Carter && r.gameObject.activeSelf && r.Stands).ToArray();
    void Stand(Vector3 at) { host.player.enabled=false; host.player.transform.position=at+Vector3.up*.05f; host.player.enabled=true; Physics.SyncTransforms(); }
    void Take(string id) { host.Claim(host.Hero,Of(id),new(){host.Hero}); }
    IEnumerator Until(Func<bool> done,float real) { for(float end=Time.realtimeSinceStartup+real;!done() && Time.realtimeSinceStartup<end;) yield return null; }
    IEnumerator Beat()
    {
        // The blows themselves are tested elsewhere, here every man gets one that is enough.
        foreach(var r in Out) for(int i=0;i<30 && r.Alive;i++) r.Suffer(200,host.Hero.Place,host.Hero);
        yield return null;
    }

    [UnityTest] public IEnumerator ABandIsBeatenAndThePlacePays()
    {
        yield return null;
        host.hunt.raid.firstDay=9999; host.Bag.Grow(400);
        var l=Of("Forest");
        Assert.IsNull(host.HolderOf(l)); Assert.AreEqual("claim",host.NextStep.key); Assert.NotNull(host.StepSpot());
        Stand(host.SpotOf(l)+new Vector3(0,0,30)); yield return Until(()=>Out.Length>0,6);
        Assert.AreEqual(Mathf.Min(l.men,host.Wilds.bands[0]),Out.Length,"A small band for the one who holds nothing yet"); Assert.True(Out.All(r=>r.lawless)); Assert.AreEqual(1,Out.Count(r=>r.first));
        Assert.False(Out.Any(r=>host.Ally(r)));
        Stand(host.SpotOf(l)+new Vector3(0,0,16)); yield return Until(()=>Out.Any(r=>r.Fights),12); Assert.True(Out.Any(r=>r.Fights),"They come for the stranger");
        yield return Beat(); Assert.IsEmpty(Out);
        int coins=host.Bag[Item.Coin];
        Stand(host.SpotOf(l)+new Vector3(2,0,0)); yield return Until(()=>host.HolderOf(l)!=null,12);
        Assert.True(host.Mine(l)); Assert.Greater(host.Bag[Item.Coin],coins); Assert.AreEqual(1,host.Holdings);
        yield return Until(()=>host.MyPath.step==1,3); Assert.AreEqual(1,host.MyPath.step);
        Stand(new Vector3(2,0,-26)); host.Advance(86400);
        Assert.AreEqual(l.perDay,host.Pile(l),1);
        int oak=host.Bag[Item.Oak];
        Stand(host.SpotOf(l)+new Vector3(2,0,0)); yield return Until(()=>host.Bag[Item.Oak]>oak,4);
        Assert.AreEqual(l.perDay,host.Bag[Item.Oak]-oak,1); Assert.AreEqual(0,host.Pile(l));
        // A guard costs coins and keeps the robbers away for longer.
        host.Bag.Add(Item.Coin,500); double until=host.HolderOf(l).until; coins=host.Bag[Item.Coin];
        Assert.True(host.Holding(Owner,0,l)); Assert.Greater(host.HolderOf(l).until,until); Assert.AreEqual(coins-host.GuardPrice,host.Bag[Item.Coin]);
        var d=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(host.Capture())); Assert.IsNull(d.Problem()); Assert.True(d.folk.lairs.lairs.Any(x=>x.id=="Forest" && x.who==Owner));
        Assert.IsNull(JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(host.Capture()).Replace("\"lairs\":","\"nothing\":")).Problem(),"Older worlds open");
        Stand(new Vector3(2,0,-26)); for(int i=0;i<7;i++) host.Advance(86400);
        yield return Until(()=>host.HolderOf(l)==null,3); Assert.IsNull(host.HolderOf(l),"The robbers come back");
    }

    [UnityTest] public IEnumerator AThroneIsTheEndOfALongRoad()
    {
        yield return null;
        host.hunt.raid.firstDay=9999; host.World.next=double.MaxValue; host.Bag.Grow(400);
        var l=Of("ThroneTsar"); Stand(host.SpotOf(l)+new Vector3(0,0,-4));
        Assert.NotNull(host.Refuses(l)); Assert.False(host.Holding(Owner,1,l),"There is no war");
        host.Between(Side.Host,Side.Tsar).pact=Pact.War;
        Take("Mine"); Take("Hills"); Assert.False(host.Holding(Owner,1,l),"Two holdings are not enough"); Take("Salt");
        Assert.IsNull(host.Refuses(l)); Assert.True(host.Holding(Owner,1,l)); yield return null;
        Assert.AreEqual(l.men,Out.Length); Assert.True(Out.All(r=>r.side==Side.Tsar && !r.lawless));
        float gold=host.PowerOf(Side.Tsar).gold; int coins=host.Bag[Item.Coin];
        yield return Beat(); Stand(host.SpotOf(l)); yield return Until(()=>host.Mine(l),12);
        Assert.True(host.Mine(l)); Assert.GreaterOrEqual(host.Bag[Item.Coin],coins+host.Wilds.prize); Assert.Less(host.PowerOf(Side.Tsar).gold,gold);
        Assert.AreEqual(Pact.Truce,host.PactOf(Side.Host,Side.Tsar)); Assert.True(host.Trophy(Side.Tsar)); Assert.False(host.Trophy(Side.Khan));
        host.Advance(86400); Assert.AreEqual(Mathf.RoundToInt(Of("Mine").perDay*host.Wilds.income),host.Pile(Of("Mine")),1,"The gift of this throne");
        Stand(new Vector3(2,0,-26)); for(int i=0;i<4;i++) host.Advance(86400);
        yield return Until(()=>host.HolderOf(l)==null,3); Assert.IsNull(host.HolderOf(l),"The ruler returns"); Assert.True(host.Trophy(Side.Tsar),"The gift stays");
        Assert.NotNull(host.Refuses(Of("ThroneFree")),"An ally is not attacked");
    }

    [UnityTest] public IEnumerator TheWagonGoesRoundAndPaysItsCompanion()
    {
        yield return null;
        host.hunt.raid.firstDay=9999; host.Bag.Grow(100); host.Wilds.stay=0; host.Wilds.least=8;
        var c=host.Wagon; Assert.NotNull(c); yield return Until(()=>c.gameObject.activeSelf,3);
        var from=c.transform.position; int coins=host.Bag[Item.Coin]; bool fought=false;
        float end=Time.realtimeSinceStartup+100;
        while(Time.realtimeSinceStartup<end && Vector3.Distance(from,c.transform.position)<70)
        {
            Stand(c.transform.position-c.transform.forward*7); host.Hero.GetType().GetProperty("Health").SetValue(host.Hero,100f);
            if(Out.Length>0) { fought=true; yield return Beat(); }
            yield return new WaitForSeconds(.4f);
        }
        Assert.Greater(Vector3.Distance(from,c.transform.position),60); Assert.True(fought,"Robbers wait on the road");
        // The last bends are walked by the agent as well, but a test need not wait for them.
        var bends=LairRules.route[0]; typeof(HamletServer).GetField("bend",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(host,bends.Length-1);
        c.Agent.Warp(host.land.Rest(new Vector3(-280,0,7))); Stand(c.transform.position+Vector3.back*3);
        yield return Until(()=>host.MyPath.wagons>0,20); Assert.AreEqual(1,host.MyPath.wagons); Assert.Greater(host.Bag[Item.Coin],coins+30);
    }
}
