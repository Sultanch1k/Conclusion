using NUnit.Framework;
using UnityEngine;
using static NPCActivityMode;

public class NPCNeedsModifierTests : NeedsFixture
{
    [TestCase("Hardworking", 95, 47.3f)]
    [TestCase("Lazy", 95, 46.7f)]
    [TestCase("Frugal", 95.5f, 47)]
    [TestCase("Glutton", 94.5f, 47)]
    public void WorkTraits(string trait, float food, float energy)
    {
        service.SetActivity(s, Working);
        service.AdvanceTime(s, 1, new System.Collections.Generic.HashSet<string> { trait });
        Assert.AreEqual(food, s.Satiety, .001);
        Assert.AreEqual(energy, s.Energy, .001);
    }
}
