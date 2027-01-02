using NUnit.Framework;
using UnityEngine;
using static NPCActivityMode;

public class NPCNeedsSerializationTests : NeedsFixture
{
    [Test] public void RoundTripIndependentOfConfig()
    {
        service.SetActivity(s, Working);
        service.AdvanceTime(s, 1.5);
        var json = JsonUtility.ToJson(s);
        config.SatietyWorkDecay = 15;
        var loaded = JsonUtility.FromJson<NPCNeedsState>(json);
        Assert.AreEqual("a", loaded.CharacterId);
        Assert.AreEqual(92.5, loaded.Satiety);
        Assert.AreEqual(Working, loaded.ActivityMode);
        Assert.AreEqual(1.5, loaded.LastUpdateTime);
        Assert.AreEqual(json, JsonUtility.ToJson(loaded));
    }

    [Test] public void UnityAssetLoads()
    {
        var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<NPCNeedsConfig>("Assets/Configs/NPC/NPCNeedsConfig.asset");
        Assert.AreEqual(4, asset.Modifiers.Length);
        Assert.AreEqual(90, asset.Thresholds.EnergyTarget);
    }
}
