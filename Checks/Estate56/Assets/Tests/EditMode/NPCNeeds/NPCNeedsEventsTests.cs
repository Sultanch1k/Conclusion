using NUnit.Framework;
using UnityEngine;
using static NPCActivityMode;

public class NPCNeedsEventsTests : NeedsFixture
{
    [Test] public void CrossingsAreUnique()
    {
        int critical = 0, recovered = 0, low = 0, restored = 0, depleted = 0;
        service.Events.CriticalNeedReached += e => {
            critical++;
            Assert.AreEqual("a", e.CharacterId);
            Assert.AreEqual(31, e.GameTime);
            Assert.AreEqual(10, e.OldValue);
            Assert.AreEqual(7, e.NewValue);
        };
        service.Events.NeedRecovered += e => recovered++;
        service.Events.HealthCritical += e => low++;
        service.Events.HealthRestored += e => restored++;
        service.Events.HealthDepleted += e => depleted++;
        service.AdvanceTime(s, 33);
        service.ConsumeFood(s);
        service.ApplyDamage(s, 100);
        service.ApplyDamage(s, 100);
        service.RestoreHealth(s, 10);
        CollectionAssert.AreEqual(new[]{1,1,1,1,1}, new[]{critical,recovered,low,restored,depleted});
    }
}
