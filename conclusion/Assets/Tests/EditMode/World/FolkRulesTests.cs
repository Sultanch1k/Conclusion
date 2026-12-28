using System;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class FolkRulesTests
{
    static FarmConfig Farm=>AssetDatabase.LoadAssetAtPath<FarmConfig>("Assets/Configs/QuickFarm.asset");
    static FolkRules Rules=>Farm.folk;
    // The five families and the four doors of the camp.
    static Homefolk[] Homes=>Farm.folk.homes.Concat(Farm.camp.homes).ToArray();

    // What a family sells for coins it never buys back dearer, not even from its best friend.
    [Test] public void NobodyLivesOffOneDoorstep()
    {
        var rules=Rules;
        foreach(var h in Homes)
            foreach(var s in h.services.Where(s=>s.gives!=Item.Count && s.a==0 && s.b==0))
                foreach(var w in h.wants.Where(w=>w.item==s.gives))
                {
                    int friend=Mathf.CeilToInt(s.coins*(1-rules.cheapMost)-.001f);
                    Assert.GreaterOrEqual(friend,w.pay*s.n,$"{h.name}: {s.name}");
                }
    }

    [Test] public void EveryTradeIsComplete()
    {
        var rules=Rules;
        Assert.AreEqual(5,rules.homes.Length); Assert.AreEqual(4,Farm.camp.homes.Length);
        Assert.AreEqual(9,Homes.Select(h=>h.id).Distinct().Count());
        foreach(var h in Homes)
        {
            Assert.Less(h.opens,h.closes,h.name);
            Assert.IsNotEmpty(h.talk,h.name);
            Assert.AreEqual(h.services.Length,h.services.Select(s=>s.id).Distinct().Count(),h.name);
            foreach(var w in h.wants) { Assert.Greater(w.full,w.use,h.name); Assert.Greater(w.pay,0,h.name); }
            foreach(var s in h.services)
            {
                if(s.kind==Favour.Goods) Assert.AreNotEqual(Item.Count,s.gives,s.name);
                // Only healing and a writ are not paid for, and a writ has to be earned.
                Assert.IsTrue(s.coins>0 || s.a>0 || s.kind==Favour.Cure || s.kind==Favour.Writ && s.trust>Rules.start,s.name);
                Assert.LessOrEqual(s.trust,100,s.name);
                // Whatever they use up themselves they also ask for, or it would run out for good.
                if(s.uses!=Item.Count) Assert.IsTrue(h.wants.Any(w=>w.item==s.uses),$"{h.name}: {s.name}");
            }
        }
    }

    // LOGIC 10.3: a task is worth +3 to +10 of regard, a broken promise costs 1 to 5.
    [Test] public void LeadersAskWithinTheRules()
    {
        var camp=Farm.camp;
        Assert.IsTrue(camp.homes.All(h=>h.army)); Assert.IsFalse(Rules.homes.Any(h=>h.army));
        int tiers=Farm.quests.tiers.Length;
        Assert.GreaterOrEqual(camp.gain,3); Assert.LessOrEqual(camp.gain+camp.gainPerTier*(tiers-1),10);
        Assert.That(camp.loss,Is.InRange(1f,5f));
        Assert.That(camp.writ,Is.InRange(.1f,.9f));
        Assert.Less(camp.wake,camp.sleep); Assert.Less(camp.notice,camp.wake);
        // The scribe and the master of stores talk to everybody, or nobody would ever hear of a stranger.
        var leaders=camp.homes.Where(h=>h.office!=null && !string.IsNullOrEmpty(h.office.to)).ToArray();
        CollectionAssert.AreEquivalent(new[]{"Hetman","Scribe","Quarter"},leaders.Select(h=>h.id));
        foreach(var h in leaders)
        {
            Assert.IsTrue(h.office.goods.Length>0 || h.office.letters || h.office.beasts || h.office.bands,h.id);
            if(h.id=="Hetman") Assert.Greater(h.office.trust,Rules.start); else Assert.LessOrEqual(h.office.trust,Rules.start,h.id);
        }
    }
}
