using Conclusion.World;
using NUnit.Framework;
using UnityEngine;

public class HuntTests
{
    HuntConfig c;
    [SetUp] public void Make() => c=ScriptableObject.CreateInstance<HuntConfig>();
    [TearDown] public void Drop() => Object.DestroyImmediate(c);

    [Test] public void NumbersFollowLogic()
    {
        Assert.AreEqual((100f,18f,2f,8),(c.boar.health,c.boar.damage,c.boar.interval,c.boar.amount));
        Assert.AreEqual((60f,10f,1.5f,1),(c.wolf.health,c.wolf.damage,c.wolf.interval,c.wolf.amount));
        Assert.AreEqual((16f,2f),(c.bowDamage,c.bowInterval));
        Assert.AreEqual((200f,25f,2f,3,12),(c.bear.health,c.bear.damage,c.bear.interval,c.bear.amount,c.bear.more));
        Assert.AreEqual((16f,.8f,3f,.6f,45f,12f,.2f),(c.sabreDamage,c.sabreInterval,c.fistDamage,c.fistInterval,c.musketDamage,c.musketLoad,c.leatherArmour));
        Assert.AreEqual(24f,c.Damage(16,0,.2,true),.001f);
    }

    [TestCase(0,.05,24f)]
    [TestCase(0,.2,11.2f)]
    [TestCase(0,.9,16f)]
    [TestCase(4,.9,19.2f)]
    public void DamageBySkillAndPlace(int skill,double place,float expected)
        => Assert.AreEqual(expected,c.Damage(c.bowDamage,skill,place),.001f);

    [Test] public void ChanceFallsWithDistanceAndMovement()
    {
        Assert.Greater(c.Chance(0,8,false),c.Chance(0,20,false));
        Assert.Greater(c.Chance(0,8,false),c.Chance(0,8,true));
        Assert.AreEqual(.05f,c.Chance(1,20,false)-c.Chance(0,20,false),.0001f);
        Assert.AreEqual(.95f,c.Chance(20,1,false),.0001f);
        Assert.AreEqual(.10f,c.Chance(0,500,true),.0001f);
    }
}
