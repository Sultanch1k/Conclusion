using Conclusion.World;
using NUnit.Framework;

public class MoraleTests
{
    readonly MoraleRules rules=new();
    [Test] public void ThresholdsFollowLogic()
    {
        var m=new Morale();
        m.Reset(45);
        Assert.False(m.Wavers);
        m.Shake(6,rules);
        Assert.True(m.Wavers);
        Assert.False(m.Flees);
        m.Shake(20,rules);
        Assert.True(m.Flees);
        Assert.False(m.Routed);
        m.Shake(30,rules);
        Assert.True(m.Routed);
        Assert.AreEqual(0,m.Value);
    }
    [Test] public void EveryFifthOfHealthAndABlowFromBehindCostHeart()
    {
        var m=new Morale();
        m.Reset(100);
        m.Hurt(.1f,false,rules);
        Assert.AreEqual(100,m.Value);
        m.Hurt(.11f,false,rules);
        Assert.AreEqual(93,m.Value,.001f);
        m.Hurt(.05f,true,rules);
        Assert.AreEqual(81,m.Value,.001f);
    }
}
