using System.Collections;
using System.Linq;
using Conclusion.AI;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

public class RaidPlayTests
{
    HamletServer host;
    const string Owner=HamletServer.Owner;
    Bandit[] robbers;
    [UnitySetUp] public IEnumerator Load()
    {
        yield return SceneManager.LoadSceneAsync("MainWorld");
        yield return null;
        host=Object.FindAnyObjectByType<HamletServer>();
        host.player.GetComponent<PlayerView>().enabled=false;
        host.hunt=Object.Instantiate(host.hunt);
        robbers=host.wild.OfType<Bandit>().Where(b=>b is not Trooper).ToArray();
        // A short way, so that the test does not wait for a walk.
        var p=host.Pantry.access.position;
        Assert.True(NavMesh.SamplePosition(p+Vector3.forward*-6,out var road,3,NavMesh.AllAreas));
        host.hunt.raid.roads=new[]{new Vector2(road.position.x,road.position.z)};
    }
    void Stand(Vector3 at)
    {
        host.player.enabled=false;
        host.player.transform.position=at+Vector3.up*.05f;
        host.player.enabled=true;
        Physics.SyncTransforms();
    }
    int Goods => Enumerable.Range(0,(int)Item.Count).Sum(i=>host.Store[(Item)i]);

    [UnityTest] public IEnumerator RobbersStealAndLeaveWhenNobodyIsHome()
    {
        host.hunt.helpRange=0;
        host.hunt.raid.stealSeconds=.4f;
        Stand(new Vector3(20,0,-20));
        Assert.True(robbers.All(b=>!b.gameObject.activeSelf));
        int before=host.Store[Item.Food];
        Assert.True(host.StartRaid(2,0));
        Assert.False(host.StartRaid(2,0));
        Assert.AreEqual(1,host.Alarms);
        Assert.AreEqual(2,robbers.Count(b=>b.gameObject.activeSelf));
        for(float end=Time.time+15;robbers.Sum(b=>b.Carried)<4;) { Assert.Less(Time.time,end); yield return null; }
        // What they hold is not lost when the game is saved in the middle of a raid.
        var d=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(host.Capture()));
        Assert.IsNull(d.Problem());
        Assert.AreEqual(host.Store[Item.Food]+host.Stolen(Item.Food),(int)d.store.First(a=>a.item=="Food").n);
        Assert.Less(host.Store[Item.Food],before);
        for(float end=Time.time+40;host.Raiding;) { Assert.Less(Time.time,end,string.Join(" ",robbers.Select(b=>b.Doing+" "+b.Carried+" "+b.transform.position))); yield return null; }
        Assert.True(robbers.All(b=>!b.gameObject.activeSelf));
        Assert.AreEqual(100,host.Health);
    }

    [UnityTest] public IEnumerator TheFallenRobberReturnsTheGoodsAndTheOthersLoseHeart()
    {
        host.hunt.helpRange=0;
        host.hunt.raid.stealSeconds=.3f;
        Stand(new Vector3(20,0,-20));
        int goods=Goods;
        host.StartRaid(2,0);
        for(float end=Time.time+15;robbers[0].Carried==0;) { Assert.Less(Time.time,end); yield return null; }
        float heart=robbers[1].Spirit.Value;
        robbers[1].Startle(Vector3.zero);
        Assert.AreEqual(heart-10,robbers[1].Spirit.Value,.01f);
        robbers[0].Wound(1000,true);
        Assert.False(robbers[0].Alive);
        Assert.AreEqual(heart-28,robbers[1].Spirit.Value,.01f);
        for(int i=0;i<4;i++) robbers[1].Startle(Vector3.zero);
        yield return null;
        Assert.AreEqual(Bandit.Plan.Leave,robbers[1].Doing);
        Assert.AreEqual(0,robbers[1].Carried);
        // Relatives still bring things in and eat, so the sum may only drift a little.
        Assert.That(Goods,Is.InRange(goods-4,goods+10));
        for(float end=Time.time+30;host.Raiding;) { Assert.Less(Time.time,end); yield return null; }
    }

    [UnityTest] public IEnumerator TheFamilyDefendsTheYardWithoutTheHero()
    {
        Stand(new Vector3(20,0,-20));
        var rng=new System.Random(5);
        host.luck=rng.NextDouble;
        var r=host.family[1];
        r.Agent.Warp(host.Pantry.access.position+Vector3.right*2);
        yield return null;
        host.StartRaid(1,0);
        for(float end=Time.time+20;robbers[0].Hits==0;) { Assert.Less(Time.time,end,$"{r.Defending} {r.Brain.Current} {robbers[0].Doing}"); yield return null; }
        Assert.True(host.family.Any(x=>x.Defending));
        // A wounded relative keeps away.
        host.Needs.ApplyDamage(r.State,r.State.Health-20);
        r.Agent.Warp(robbers[0].transform.position+Vector3.right*2.5f);
        yield return new WaitForSeconds(2.5f);
        if(!r.Plight.Down && robbers[0].Alive && robbers[0].Doing!=Bandit.Plan.Leave) Assert.Greater(Vector3.Distance(r.transform.position,robbers[0].transform.position),3);
    }

    [UnityTest] public IEnumerator BlowsCanMissAndTheFallenHeroIsLeftAlone()
    {
        host.hunt.helpRange=0;
        Assert.True(Enumerable.Range(0,1).All(_=>{ host.luck=()=>.69; return host.HitsHome(1,1); }));
        host.luck=()=>.71;
        Assert.False(host.HitsHome(1,1));
        Assert.True(host.HitsHome(2,1));
        host.luck=()=>.6;
        host.hunt.graceSeconds=0;
        var p=host.Pantry.access.position;
        Stand(p+Vector3.right*2);
        host.StartRaid(1,0);
        for(float end=Time.time+20;host.Health>=100;) { Assert.Less(Time.time,end,robbers[0].Mood+" "+robbers[0].transform.position); yield return null; }
        host.Harm(500,robbers[0]);
        Assert.True(host.Downed);
        yield return new WaitForSeconds(1.5f);
        Assert.False(robbers[0].Fights);
    }

    [UnityTest] public IEnumerator EveryRoadLeadsAway()
    {
        host.hunt.helpRange=0;
        host.hunt.raid.roads=new RaidRules().roads;
        Stand(new Vector3(20,0,-20));
        Time.timeScale=3;
        try
        {
            for(int k=0;k<4;k++)
            {
                Assert.True(host.StartRaid(3,k));
                yield return new WaitForSeconds(1);
                foreach(var b in robbers.Where(b=>b.gameObject.activeSelf)) { Assert.Greater(b.Agent.velocity.magnitude,.5f,"road "+k); b.Spirit.Shake(80,host.hunt.morale); }
                for(float end=Time.time+12;host.Raiding;) { Assert.Less(Time.time,end,"road "+k); yield return null; }
            }
        }
        finally { Time.timeScale=1; }
    }

    [UnityTest] public IEnumerator TheArcherShootsFromAfar()
    {
        host.hunt.helpRange=0;
        host.luck=()=>.3;
        host.hunt.graceSeconds=0;
        var archer=robbers.First(b=>b.weapon==Item.Bow);
        host.StartRaid(2,0);
        Stand(archer.transform.position+Vector3.forward*-5);
        for(float end=Time.time+10;archer.Shots==0;) { Assert.Less(Time.time,end,$"{archer.Mood} {archer.Aiming} cover {host.CoverOf(archer,host.player.transform)} {archer.transform.position} {host.player.transform.position}"); yield return null; }
        for(float end=Time.time+6;host.Health>=100;) { Assert.Less(Time.time,end); yield return null; }
    }

    [UnityTest] public IEnumerator TheDayDecidesWhenTheyCome()
    {
        host.hunt.raid.chance=1;
        host.hunt.raid.hourFrom=host.hunt.raid.hourTo=8;
        yield return null;
        Assert.False(host.Raiding,"The first days are quiet");
        host.hunt.raid.firstDay=0;
        host.Advance(86400);
        yield return null;
        yield return null;
        Assert.True(host.Raiding);
        Assert.AreEqual(1,host.RaidsSeen);
        Assert.AreEqual(host.farm.normal,host.Speed);
    }
}
