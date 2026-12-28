using System.Collections;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class MarketPlayTests
{
    HamletServer host;
    const string Owner=HamletServer.Owner;
    [UnitySetUp] public IEnumerator Load()
    {
        yield return SceneManager.LoadSceneAsync("MainWorld");
        yield return null;
        host=Object.FindAnyObjectByType<HamletServer>();
        host.player.GetComponent<PlayerView>().enabled=false;
    }
    void Approach(WorldSite site)
    {
        host.player.enabled=false;
        host.player.transform.position=site.access.position+Vector3.up*.03f;
        host.player.enabled=true;
        Physics.SyncTransforms();
    }

    [UnityTest] public IEnumerator SellWoodAtTheStall()
    {
        int wood=System.Array.FindIndex(host.marketConfig.goods,g=>g.item==Item.Wood), rev=host.Market.Revision;
        Assert.IsNotNull(host.Trade(Owner,wood,false,5,rev),"Too far away");
        host.Bag.Add(Item.Wood,30);
        Approach(host.trader);
        Assert.True(host.AtMarket);
        Assert.IsNotNull(host.Trade("other",wood,false,5,rev));
        int sum=host.Market.Quote(wood,false,5), coins=host.Bag[Item.Coin];
        Assert.IsNull(host.Trade(Owner,wood,false,5,rev));
        Assert.AreEqual(25,host.Bag[Item.Wood]);
        Assert.AreEqual(coins+sum,host.Bag[Item.Coin]);
        Assert.True(host.HasTraded && host.HasSold);
        Assert.IsNotNull(host.Trade(Owner,wood,false,5,rev),"A repeated request with the old revision is refused");
        Assert.AreEqual(25,host.Bag[Item.Wood]);
        yield return null;
    }

    [UnityTest] public IEnumerator WalkToTheStallOnFoot()
    {
        var goal=host.trader.access.position;
        float until=Time.realtimeSinceStartup+8;
        while(!host.AtMarket)
        {
            Assert.Less(Time.realtimeSinceStartup,until,host.player.transform.position.ToString());
            host.MoveIntent(Owner,goal-host.player.transform.position,false);
            yield return null;
        }
        yield return null;
        yield return null;
        Assert.AreEqual(VillagerPose.Motion.Trade,host.trader.GetComponent<VillagerPose>().Current);
    }

    [UnityTest] public IEnumerator ToolsAndPosesFollowTheSimulation()
    {
        var pose=host.player.GetComponent<VillagerPose>();
        host.Bag.Add(Item.Pick,1); host.Bag.Add(Item.Seeds,host.farm.seedCost);
        yield return null;
        Assert.AreEqual(VillagerPose.Motion.Move,pose.Current);
        if(host.Bag[Item.Pick]==0) host.Bag.Add(Item.Pick,1); // without one he works with bare hands
        foreach(var (kind,motion,tool) in new[]{(SiteKind.Timber,VillagerPose.Motion.Chop,"Tool_Axe"),(SiteKind.Stone,VillagerPose.Motion.Chop,"Tool_Pick"),(SiteKind.Field,VillagerPose.Motion.Gather,null)})
        {
            Approach(host.sites.First(s=>s.kind==kind && s.Occupant==null));
            var near=host.Nearby();
            Assert.AreEqual(kind,near.GetComponent<WorldSite>().kind);
            host.Interact(Owner,near);
            yield return new WaitForSeconds(.3f);
            Assert.AreEqual(near.GetComponent<WorldSite>(),host.Work,kind.ToString());
            Assert.AreEqual(motion,pose.Current,kind.ToString());
            foreach(var p in pose.visual.wardrobe.Where(p=>p.slot==WearSlot.Tool)) Assert.AreEqual(p.name==tool,p.near.gameObject.activeSelf,p.name);
            Assert.True(pose.animator.GetCurrentAnimatorStateInfo(0).IsName(motion.ToString()) || pose.animator.GetNextAnimatorStateInfo(0).IsName(motion.ToString()));
            host.StopWork();
        }
        yield return new WaitForSeconds(.1f);
        Assert.AreEqual(VillagerPose.Motion.Move,pose.Current);
    }

    [UnityTest] public IEnumerator ExhaustedNodeGrowsBack()
    {
        var bush=host.sites.First(s=>s.kind==SiteKind.Berries && s.Occupant==null);
        int start=bush.units;
        Assert.Greater(start,0);
        bush.Renew(host.Seconds,1);
        bush.units=0;
        host.Advance(120);
        Assert.AreEqual(0,bush.units);
        host.Advance(host.marketConfig.renewalHours*3600+180);
        Assert.AreEqual(start,bush.units);
        yield return null;
    }
}
