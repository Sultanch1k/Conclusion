using System;

public sealed class NPCNeedsEvents
{
    public event Action<NPCNeedEventData> NeedChanged, CriticalNeedReached, NeedRecovered,
        HealthCritical, HealthRestored, HealthDepleted;

    internal void Publish(NPCNeedEventData data, bool wasCritical, bool critical)
    {
        NeedChanged?.Invoke(data);
        if (data.NeedType == NPCNeedType.Health)
        {
            if (!wasCritical && critical) HealthCritical?.Invoke(data);
            if (wasCritical && !critical) HealthRestored?.Invoke(data);
            if (data.NewValue == 0) HealthDepleted?.Invoke(data);
        }
        else if (wasCritical != critical)
        {
            if (critical) CriticalNeedReached?.Invoke(data);
            else NeedRecovered?.Invoke(data);
        }
    }
}
