[System.Serializable]
public sealed class NPCNeedModifier
{
    public string TraitId;
    public NPCNeedType NeedType;
    public NPCActivityMode ActivityMode;
    public bool AppliesToAllModes;
    public float Multiplier;

    public NPCNeedModifier(string id, NPCNeedType type, float multiplier, bool all = false)
    {
        TraitId = id;
        NeedType = type;
        Multiplier = multiplier;
        ActivityMode = NPCActivityMode.Working;
        AppliesToAllModes = all;
    }
}
