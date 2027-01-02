using System;
using System.Collections.Generic;
using static NPCNeedType;
using static NPCActivityMode;

// Owned by the server simulation. Clients receive snapshots only.
public sealed class NPCNeedsService
{
    private readonly NPCNeedsConfig config;
    public NPCNeedsEvents Events { get; } = new NPCNeedsEvents();
    public NPCNeedThresholds Thresholds => config.Thresholds;

    public NPCNeedsService(NPCNeedsConfig config)
    {
        this.config = config ?? throw new ArgumentNullException(nameof(config));
    }

    public bool NeedsFood(NPCNeedsState s) => s.Satiety < Thresholds.SatietyUrgent;
    public bool NeedsSleep(NPCNeedsState s) => s.Energy < Thresholds.EnergyUrgent;
    public bool IsSocialLow(NPCNeedsState s) => s.SocialNeed < Thresholds.SocialLow;
    public bool HasCriticalNeeds(NPCNeedsState s) => IsCritical(s, Satiety) || IsCritical(s, Energy);
    public bool IsCritical(NPCNeedsState s, NPCNeedType type) => Critical(type, s.GetNeedValue(type));

    private bool Critical(NPCNeedType type, float value) => type switch
    {
        Satiety => value < Thresholds.SatietyCritical,
        Energy => value < Thresholds.EnergyCritical,
        Health => value < Thresholds.HealthCritical,
        _ => false
    };

    public bool CanRegenerateHealth(NPCNeedsState s) =>
        s.ActivityMode != Combat && s.ActivityMode != Downed && s.Health > 0 &&
        s.Satiety > Thresholds.HealthRecoverySatiety && s.Energy > Thresholds.HealthRecoveryEnergy;

    public void SetActivity(NPCNeedsState s, NPCActivityMode mode) => s.ActivityMode = mode;
    public void ConsumeFood(NPCNeedsState s) => Change(s, Satiety, config.SatietyFoodRecovery);
    public void ApplyConversation(NPCNeedsState s) => Change(s, SocialNeed, config.SocialRecovery);
    public void ApplyDamage(NPCNeedsState s, float amount) => Change(s, Health, -Positive(amount));
    public void RestoreHealth(NPCNeedsState s, float amount) => Change(s, Health, Positive(amount));

    private static float Positive(float amount) => amount >= 0 && !float.IsInfinity(amount)
        ? amount : throw new ArgumentOutOfRangeException(nameof(amount));

    // Split intervals at activity or trait changes before calling this method.
    public void AdvanceTime(NPCNeedsState s, double hours, ISet<string> traits = null)
    {
        if (hours < 0 || double.IsNaN(hours) || hours > int.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(hours));

        while (hours > 0)
        {
            double step = Math.Min(1, hours);
            hours -= step;
            s.LastUpdateTime += step;
            Tick(s, (float)step, traits);
        }
    }

    private void Tick(NPCNeedsState s, float hours, ISet<string> traits)
    {
        var mode = s.ActivityMode;
        if (mode == Combat) return;

        // Health reflects conditions at the beginning of each simulated hour.
        float health = s.Satiety == 0 ? -config.StarvationDamage :
            CanRegenerateHealth(s) ? config.HealthRecovery : 0;
        float food = mode switch
        {
            Working => config.SatietyWorkDecay,
            Sleeping => config.SatietySleepDecay,
            Downed => config.SatietyDownedDecay,
            _ => config.SatietyRestDecay
        };
        float energy = mode switch
        {
            Working => config.EnergyWorkDecay,
            Sleeping => -config.EnergySleepRecovery,
            Downed => config.EnergyDownedDecay,
            _ => config.EnergyRestDecay
        };
        float social = mode == Sleeping ? config.SocialSleepDecay :
            mode == Downed ? config.SocialDownedDecay : config.SocialDecay;

        Change(s, Satiety, -Cost(food, Satiety, mode, traits) * hours);
        Change(s, Energy, -Cost(energy, Energy, mode, traits) * hours);
        Change(s, SocialNeed, -Cost(social, SocialNeed, mode, traits) * hours);
        Change(s, Health, -Cost(-health, Health, mode, traits) * hours);
    }

    private float Cost(float rate, NPCNeedType type, NPCActivityMode mode, ISet<string> traits)
    {
        if (rate <= 0 || traits == null) return rate;
        foreach (var m in config.Modifiers)
            if (m.NeedType == type && (m.AppliesToAllModes || m.ActivityMode == mode)
                && traits.Contains(m.TraitId))
                rate *= Positive(m.Multiplier);
        return rate;
    }

    private void Change(NPCNeedsState s, NPCNeedType type, float delta)
    {
        float old = s.GetNeedValue(type);
        float value = Math.Clamp(old + delta, Math.Max(0, config.MinValue), Math.Min(100, config.MaxValue));
        if (old == value) return;
        switch (type)
        {
            case Satiety: s.Satiety = value; break;
            case Energy: s.Energy = value; break;
            case Health: s.Health = value; break;
            case SocialNeed: s.SocialNeed = value; break;
        }
        Events.Publish(new NPCNeedEventData(s, type, old), Critical(type, old), Critical(type, value));
    }
}
