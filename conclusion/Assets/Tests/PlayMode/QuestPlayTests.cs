using System;
using System.Collections;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

public class QuestPlayTests
{
    HamletServer host;
    const string Owner=HamletServer.Owner;
    [UnitySetUp] public IEnumerator Load()
    {
        yield return SceneManager.LoadSceneAsync("MainWorld");
        yield return null;
        host=Object.FindAnyObjectByType<HamletServer>();
        host.player.GetComponent<PlayerView>().enabled=false;
        host.farm=Object.Instantiate(host.farm); // rules may be changed below
        host.farm.quests.repeatHours=0;
        host.farm.quests.far=false;
    }
    void Stand(Vector3 at)
    {
        host.player.enabled=false;
        host.player.transform.position=at+Vector3.up*.05f;
        host.player.enabled=true;
        Physics.SyncTransforms();
    }
    Quest Only(Item item)
    {
        host.farm.quests.goods=new[]{item};
        foreach(var q in host.Quests.ToArray()) host.DropQuest(Owner,q.id);
        for(int i=0;i<40;i++)
        {
            if(host.Direct() && host.Quests[0].target==item.ToString()) return host.Quests[0];
            foreach(var q in host.Quests.ToArray()) host.DropQuest(Owner,q.id);
            host.Advance(3600);
        }
        Assert.Fail("No request for "+item);
        return null;
    }

    [UnityTest] public IEnumerator AShortageBecomesATaskAndGoodsBecomeCoins()
    {
        var q=Only(Item.Stone);
        int short_=host.Market.Goods[Item.Stone];
        Assert.Greater(q.need,0);
        Assert.AreEqual(100*q.tier,q.reward);
        Stand(new Vector3(0,0,-6));
        yield return null;
        Assert.IsNotNull(host.TakeQuest(Owner,q.id),"Only at the counter");
        Stand(host.trader.access.position);
        yield return null;
        Assert.IsNotNull(host.TakeQuest("other",q.id));
        Assert.IsNull(host.TakeQuest(Owner,q.id));
        Assert.IsNotNull(host.TakeQuest(Owner,q.id),"Once only");
        host.Store.Take(Item.Stone,host.Store[Item.Stone]);
        Assert.IsNotNull(host.FinishQuest(Owner,q.id));
        // What lies in the pantry does not count, he has to bring it himself.
        host.Store.Add(Item.Stone,q.need+2);
        Assert.IsNotNull(host.FinishQuest(Owner,q.id));
        host.Bag.Add(Item.Stone,q.need+1);
        int coins=host.Bag[Item.Coin];
        float trust=host.Reputation;
        Assert.IsNull(host.FinishQuest(Owner,q.id));
        Assert.AreEqual(coins+q.reward,host.Bag[Item.Coin]);
        Assert.AreEqual(1,host.Bag[Item.Stone]);
        Assert.AreEqual(q.need+2,host.Store[Item.Stone]);
        Assert.AreEqual(short_+q.need,host.Market.Goods[Item.Stone]);
        Assert.Greater(host.Reputation,trust);
        Assert.IsNotNull(host.FinishQuest(Owner,q.id),"Paid once");
        Assert.AreEqual(coins+q.reward,host.Bag[Item.Coin]);
    }

    [UnityTest] public IEnumerator WolvesCountOnlyAfterTheTaskIsTaken()
    {
        host.farm.quests.goods=Array.Empty<Item>();
        foreach(var x in host.Quests.ToArray()) host.DropQuest(Owner,x.id);
        Assert.True(host.Direct());
        var q=host.Quests[0];
        Assert.AreEqual("Wolf",q.target);
        Assert.False(host.Direct(),"The same threat is not repeated");
        Stand(host.trader.access.position);
        yield return null;
        var wolves=host.wild.Where(p=>p.wolf).ToArray();
        Assert.IsNull(host.TakeQuest(Owner,q.id));
        host.wild.First(p=>!p.wolf).Wound(1000,true);
        Assert.AreEqual(0,q.have);
        foreach(var w in wolves) w.Wound(1000,false);
        Assert.AreEqual(q.need,q.have);
        Assert.IsNull(host.FinishQuest(Owner,q.id));
        Assert.AreEqual(1,host.QuestsDone);
    }

    [UnityTest] public IEnumerator ALateTaskCostsTrustAndAnIgnoredOneDoesNot()
    {
        var q=Only(Item.Stone);
        float trust=host.Reputation;
        host.farm.quests.open=0;
        host.Advance(host.farm.quests.offerHours*3600+60);
        Assert.False(host.Quests.Contains(q));
        Assert.AreEqual(trust,host.Reputation);
        host.farm.quests.open=2;
        q=Only(Item.Stone);
        trust=host.Reputation;
        Stand(host.trader.access.position);
        yield return null;
        Assert.IsNull(host.TakeQuest(Owner,q.id));
        host.farm.quests.open=0;
        host.Advance(host.DaysFor(q)*86400+60);
        Assert.False(host.Quests.Contains(q));
        Assert.AreEqual(trust-host.farm.quests.loss,host.Reputation,.01f);
    }

    [UnityTest] public IEnumerator TasksSurviveSavingAndOldFilesStillOpen()
    {
        var q=Only(Item.Stone);
        Stand(host.trader.access.position);
        yield return null;
        host.TakeQuest(Owner,q.id);
        var d=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(host.Capture()));
        Assert.IsNull(d.Problem());
        var back=d.quests.Single(x=>x.id==q.id);
        Assert.AreEqual((q.need,q.reward,q.until,true),(back.need,back.reward,back.until,back.taken));
        Assert.AreEqual(host.Reputation,d.reputation);
        var old=JsonUtility.FromJson<SaveData>("{\"saveVersion\":1,\"worldId\":\"w\",\"hero\":{\"health\":50}}");
        Assert.IsNull(old.Problem());
        Assert.Less(old.reputation,0);
        d.quests[0].need=0;
        Assert.IsNotNull(d.Problem());
    }
}
