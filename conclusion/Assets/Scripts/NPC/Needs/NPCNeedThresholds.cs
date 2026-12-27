[System.Serializable]
public sealed class NPCNeedThresholds
{
    public float SatietyUrgent = 30, SatietyCritical = 10, SatietyTarget = 70;
    public float EnergyUrgent = 25, EnergyCritical = 10, EnergyTarget = 90;
    public float HealthCritical = 10, HealthRecoverySatiety = 50, HealthRecoveryEnergy = 50;
    public float SocialLow = 20;
}
