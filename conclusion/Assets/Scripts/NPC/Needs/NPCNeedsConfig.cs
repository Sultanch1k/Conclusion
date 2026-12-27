using UnityEngine;

[CreateAssetMenu(menuName = "Conclusion/NPC Needs")]
public sealed class NPCNeedsConfig : ScriptableObject
{
    public float MinValue = 0, MaxValue = 100;
    public float SatietyRestDecay = 3, SatietyWorkDecay = 5, SatietyFoodRecovery = 40;
    public float EnergyRestDecay = 1, EnergyWorkDecay = 3, EnergySleepRecovery = 10;
    public float SatietySleepDecay = 3, SatietyDownedDecay = 3, EnergyDownedDecay = 0;
    public float HealthRecovery = 2, StarvationDamage = 2;
    public float SocialDecay = 1, SocialSleepDecay = 1, SocialDownedDecay = 1, SocialRecovery = 20;
    public NPCNeedThresholds Thresholds = new NPCNeedThresholds();
    public NPCNeedModifier[] Modifiers = {
        new NPCNeedModifier("Hardworking", NPCNeedType.Energy, .9f),
        new NPCNeedModifier("Lazy", NPCNeedType.Energy, 1.1f),
        new NPCNeedModifier("Frugal", NPCNeedType.Satiety, .9f, true),
        new NPCNeedModifier("Glutton", NPCNeedType.Satiety, 1.1f, true)
    };
}
