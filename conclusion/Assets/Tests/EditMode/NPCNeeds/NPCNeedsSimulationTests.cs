using NUnit.Framework;
using UnityEngine;
using static NPCActivityMode;

public class NPCNeedsSimulationTests : NeedsFixture
{
    [Test] public void SkippedHoursMatchIndividualTicks()
    {
        var other = new NPCNeedsState("a", 100, 50, 50, 50);
        service.AdvanceTime(s, 48);
        for (int i = 0; i < 48; i++) service.AdvanceTime(other, 1);
        Assert.AreEqual(JsonUtility.ToJson(other), JsonUtility.ToJson(s));
    }

    [Test] public void ThirtyDaysWithFoodAndSleep()
    {
        bool sleeping = false;
        for (int i = 0; i < 720; i++)
        {
            if (service.NeedsFood(s))
                while (s.Satiety < service.Thresholds.SatietyTarget) service.ConsumeFood(s);
            sleeping = service.NeedsSleep(s) || sleeping && s.Energy < service.Thresholds.EnergyTarget;
            service.SetActivity(s, sleeping ? Sleeping : Working);
            service.AdvanceTime(s, 1);
            Assert.Greater(s.Satiety, 0);
            Assert.Greater(s.Energy, 0);
            Assert.GreaterOrEqual(s.Health, 50);
        }
        Assert.AreEqual(720, s.LastUpdateTime);
    }
}
