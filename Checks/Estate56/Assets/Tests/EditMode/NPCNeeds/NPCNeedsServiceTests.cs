using NUnit.Framework;
using UnityEngine;
using static NPCActivityMode;

public abstract class NeedsFixture
{
    protected NPCNeedsService service;
    protected NPCNeedsConfig config;
    protected NPCNeedsState s;

    [SetUp] public void Setup()
    {
        config = ScriptableObject.CreateInstance<NPCNeedsConfig>();
        service = new NPCNeedsService(config);
        s = new NPCNeedsState("a", 100, 50, 50, 50);
    }

    [TearDown] public void Cleanup() => Object.DestroyImmediate(config);
}

public class NPCNeedsServiceTests : NeedsFixture
{
    [TestCase(Resting, 97, 49)]
    [TestCase(Working, 95, 47)]
    [TestCase(Sleeping, 97, 60)]
    public void HourlyRates(NPCActivityMode mode, float food, float energy)
    {
        service.SetActivity(s, mode);
        service.AdvanceTime(s, 1);
        Assert.AreEqual(food, s.Satiety);
        Assert.AreEqual(energy, s.Energy);
        Assert.AreEqual(49, s.SocialNeed);
        service.ApplyConversation(s);
        Assert.AreEqual(69, s.SocialNeed);
    }

    [TestCase(Downed, 80, 80, 50)]
    [TestCase(Resting, 51, 51, 52)]
    [TestCase(Resting, 50, 80, 50)]
    [TestCase(Resting, 80, 50, 50)]
    [TestCase(Resting, 0, 80, 48)]
    public void HealthRules(NPCActivityMode mode, float food, float energy, float expected)
    {
        s = new NPCNeedsState("a", food, energy, 50, 50, mode);
        service.AdvanceTime(s, 1);
        Assert.AreEqual(expected, s.Health);
    }

    [Test] public void CombatFreezesDecayButAllowsDamage()
    {
        s = new NPCNeedsState("a", 80, 80, 70, 5, Combat);
        service.AdvanceTime(s, 720);
        Assert.AreEqual(80, s.Satiety);
        Assert.AreEqual(80, s.Energy);
        Assert.AreEqual(5, s.SocialNeed);
        Assert.AreEqual(70, s.Health);
        service.ApplyDamage(s, 10);
        Assert.AreEqual(60, s.Health);
    }

    [Test] public void BoundsAndIsolation()
    {
        var other = new NPCNeedsState("b", 100, 100, 100, 100);
        service.AdvanceTime(s, 200);
        Assert.AreEqual(0, s.Health + s.Satiety + s.Energy + s.SocialNeed);
        for (int i = 0; i < 4; i++) service.ConsumeFood(s);
        Assert.AreEqual(100, s.Satiety);
        Assert.AreEqual(100, other.Health);
    }
}
