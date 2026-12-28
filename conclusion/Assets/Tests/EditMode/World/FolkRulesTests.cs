using System;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class FolkRulesTests
{
    static FolkRules Rules=>AssetDatabase.LoadAssetAtPath<FarmConfig>("Assets/Configs/QuickFarm.asset").folk;

    // What a family sells for coins it never buys back dearer, not even from its best friend.
    [Test] public void NobodyLivesOffOneDoorstep()
    {
        var rules=Rules;
        foreach(var h in rules.homes)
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
        Assert.AreEqual(5,rules.homes.Select(h=>h.id).Distinct().Count());
        foreach(var h in rules.homes)
        {
            Assert.Less(h.opens,h.closes,h.name);
            Assert.IsNotEmpty(h.talk,h.name);
            Assert.AreEqual(h.services.Length,h.services.Select(s=>s.id).Distinct().Count(),h.name);
            foreach(var w in h.wants) { Assert.Greater(w.full,w.use,h.name); Assert.Greater(w.pay,0,h.name); }
            foreach(var s in h.services)
            {
                if(s.kind==Favour.Goods) Assert.AreNotEqual(Item.Count,s.gives,s.name);
                Assert.IsTrue(s.coins>0 || s.a>0 || s.kind==Favour.Cure,s.name);
                Assert.LessOrEqual(s.trust,100,s.name);
                // Whatever they use up themselves they also ask for, or it would run out for good.
                if(s.uses!=Item.Count) Assert.IsTrue(h.wants.Any(w=>w.item==s.uses),$"{h.name}: {s.name}");
            }
        }
    }
}
