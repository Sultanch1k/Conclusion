using System.Collections;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

public class KinPlayTests
{
    HamletServer host;
    Relative r;
    const string Owner=HamletServer.Owner;
    [UnitySetUp] public IEnumerator Load()
    {
        yield return SceneManager.LoadSceneAsync("MainWorld");
        yield return null;
        host=Object.FindAnyObjectByType<HamletServer>();
        host.player.GetComponent<PlayerView>().enabled=false;
        r=host.family[0];
        Near();
    }
    void Set(string need,float value)=>typeof(NPCNeedsState).GetProperty(need).GetSetMethod(true).Invoke(r.State,new object[]{value});
    void Near()
    {
        host.player.enabled=false;
        host.player.transform.position=r.transform.position+new Vector3(1.2f,.05f,0);
        host.player.enabled=true;
        Physics.SyncTransforms();
    }

    [Test] public void TraitsAreTwoAndNeverOpposite()
    {
        for(int seed=0;seed<500;seed++)
        {
            var dice=new System.Random(seed);
            Assert.True(Character.Fits(Character.Roll(dice)));
            Assert.That(Character.Talent(dice,new KinRules()),Is.EqualTo(.5f).Or.EqualTo(1f).Or.EqualTo(1.5f));
        }
        Assert.False(Character.Fits(new[]{"Lazy","Hardworking"}));
        Assert.False(Character.Fits(new[]{"Lazy"}));
    }

    [UnityTest] public IEnumerator EveryRelativeHasACharacterThatReachesTheNeeds()
    {
        foreach(var x in host.family)
        {
            Assert.True(Character.Fits(x.Nature.Traits));
            CollectionAssert.AreEquivalent(x.Nature.Traits,x.Context.Traits);
        }
        yield return null;
    }

    [UnityTest] public IEnumerator PracticeDependsOnTalentAndFightingHasADailyLimit()
    {
        r.Nature.Traits=new[]{"Smart","Lazy"};
        r.Skills.talent[(int)Skill.Mining]=1.5f;
        double before=host.PracticeOf(r,Skill.Mining);
        host.Practice(r,Skill.Mining,10);
        Assert.AreEqual(before+18,host.PracticeOf(r,Skill.Mining),.001);
        Assert.AreEqual(1,host.LevelOf(r,Skill.Mining)+(host.PracticeOf(r,Skill.Mining)<20?1:0));
        for(int i=0;i<300;i++) host.Practice(null,Skill.Melee,4);
        Assert.LessOrEqual(host.PracticeOf(null,Skill.Melee),host.farm.kin.combatDaily+.001);
        Assert.Greater(host.PracticeOf(null,Skill.Melee),host.farm.kin.combatDaily*.9);
        yield return null;
    }

    [UnityTest] public IEnumerator AGiftFollowsTheFormulaAndLeavesTheBackpack()
    {
        r.Nature.Traits=new[]{"Smart","Lazy"};
        host.Bag.Add(Item.Hide,1);
        float value=host.GiftValue(Item.Hide), was=r.Nature.Opinion;
        Near();
        Assert.IsNotNull(host.Gift("other",r,Item.Hide));
        Assert.IsNull(host.Gift(Owner,r,Item.Hide));
        Assert.AreEqual(was+value*.1f,r.Nature.Opinion,.01f);
        Assert.AreEqual(0,host.Bag[Item.Hide]);
        Assert.IsNotNull(host.Gift(Owner,r,Item.Hide));
        // Food to a hungry person counts twice and is eaten.
        Set("Satiety",20);
        host.Bag.Add(Item.Food,1);
        was=r.Nature.Opinion;
        Assert.IsNull(host.Gift(Owner,r,Item.Food));
        Assert.AreEqual(was+host.GiftValue(Item.Food)*.2f,r.Nature.Opinion,.01f);
        Assert.Greater(r.State.Satiety,50);
        yield return null;
    }

    [UnityTest] public IEnumerator TalkCountsAFewTimesADay()
    {
        r.Nature.Traits=new[]{"Smart","Lazy"};
        for(int i=0;i<6;i++)
        {
            r.LastTalk=-10000;
            Assert.True(host.Talk(Owner,r));
        }
        Assert.AreEqual(host.farm.kin.talksPerDay*host.farm.kin.talk,r.Nature.Opinion,.01f);
        yield return null;
    }

    [UnityTest] public IEnumerator LowMoodSlowsAndThenStopsWork()
    {
        var site=host.sites.First(s=>s.kind==SiteKind.Stone);
        r.Nature.Mood=70;
        double full=host.Rate(site,r);
        r.Nature.Mood=15;
        Assert.AreEqual(full*.5,host.Rate(site,r),.001);
        r.Nature.Mood=5;
        Assert.True(host.Refuses(r));
        Assert.AreEqual(0,host.Rate(site,r));
        foreach(var n in new[]{"Satiety","Energy","Health","SocialNeed"}) Set(n,90);
        Assert.Greater(host.MoodGoal(r),70);
        foreach(var n in new[]{"Satiety","Energy","SocialNeed"}) Set(n,5);
        Assert.Less(host.MoodGoal(r),30);
        yield return null;
    }

    [UnityTest] public IEnumerator CharacterIsSaved()
    {
        host.Feel(r,12,"wolf");
        host.Practice(r,Skill.Farming,25);
        var d=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(host.Capture()));
        Assert.IsNull(d.Problem());
        var p=d.family.Single(x=>x.id==r.id);
        CollectionAssert.AreEqual(r.Nature.Traits,p.traits);
        CollectionAssert.AreEqual(r.Skills.talent,p.talents);
        Assert.AreEqual(r.Nature.Opinion,p.everyday+p.deep,.001f);
        Assert.AreEqual("wolf",p.memories.Single().what);
        var old=JsonUtility.FromJson<SaveData>("{\"saveVersion\":1,\"worldId\":\"w\",\"hero\":{\"health\":50},\"family\":[{\"id\":\"x\"}]}");
        Assert.IsNull(old.Problem());
        Assert.Less(old.family[0].mood,0);
        yield return null;
    }
}
