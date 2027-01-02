using System;
using UnityEngine;

[Serializable]
public sealed class NPCNeedsState
{
    [field: SerializeField] public string CharacterId { get; private set; }
    [field: SerializeField] public float Satiety { get; internal set; }
    [field: SerializeField] public float Energy { get; internal set; }
    [field: SerializeField] public float Health { get; internal set; }
    [field: SerializeField] public float SocialNeed { get; internal set; }
    [field: SerializeField] public NPCActivityMode ActivityMode { get; internal set; }
    [field: SerializeField] public double LastUpdateTime { get; internal set; }

    public NPCNeedsState(string id, float satiety, float energy, float health, float social,
        NPCActivityMode mode = NPCActivityMode.Resting, double time = 0)
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException(nameof(id));
        if (double.IsInfinity(time) || double.IsNaN(time) || time < 0) throw new ArgumentOutOfRangeException(nameof(time));
        CharacterId = id;
        Satiety = Limit(satiety);
        Energy = Limit(energy);
        Health = Limit(health);
        SocialNeed = Limit(social);
        ActivityMode = mode;
        LastUpdateTime = time;
    }

    private static float Limit(float value) => float.IsNaN(value)
        ? throw new ArgumentException(nameof(value)) : Math.Clamp(value, 0, 100);

    public float GetNeedValue(NPCNeedType type) => type switch
    {
        NPCNeedType.Satiety => Satiety,
        NPCNeedType.Energy => Energy,
        NPCNeedType.Health => Health,
        NPCNeedType.SocialNeed => SocialNeed,
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };
}
