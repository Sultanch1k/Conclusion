using UnityEngine;

[CreateAssetMenu(menuName="Conclusion/NPC Brain")]
public sealed class NPCBrainConfig : ScriptableObject
{
    public bool DefenseBeforeCritical;
    public int Wander = 40, Socialize = 30, Idle = 20, Inspect = 10;
    public int SocialBonus = 20;
    public float SocialThreshold = 30, SocialRadius = 10;
    public float ForcedHours = 4;
    [Range(2,3)] public int Attempts = 3;
    // All decision intervals use simulation seconds.
    public float ActiveSeconds = 1, ReducedSeconds = 10, AggregateSeconds = 60;
    public float HoldSeconds = 5, MaxFreeSeconds = 30, CooldownSeconds = 10;
    public int BatchSize = 32;
}
