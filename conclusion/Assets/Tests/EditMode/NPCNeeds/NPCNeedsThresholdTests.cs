using NUnit.Framework;
using UnityEngine;
using static NPCActivityMode;

public class NPCNeedsThresholdTests : NeedsFixture
{
    [Test] public void StrictThresholds()
    {
        s = new NPCNeedsState("a", 30, 25, 10, 20);
        Assert.IsFalse(service.NeedsFood(s) || service.NeedsSleep(s) || service.IsSocialLow(s));
        Assert.IsFalse(service.IsCritical(s, NPCNeedType.Health));
        service.AdvanceTime(s, 1);
        Assert.IsTrue(service.NeedsFood(s) && service.NeedsSleep(s) && service.IsSocialLow(s));
        s = new NPCNeedsState("a", 10, 10, 10, 0);
        Assert.IsFalse(service.HasCriticalNeeds(s));
        Assert.IsFalse(service.IsCritical(s, NPCNeedType.SocialNeed));
        service.AdvanceTime(s, 1);
        Assert.IsTrue(service.IsCritical(s, NPCNeedType.Energy));
        Assert.IsTrue(service.IsCritical(s, NPCNeedType.Satiety));
    }
}
