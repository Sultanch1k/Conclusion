using System;
using System.Collections.Generic;

namespace Conclusion.AI
{
    internal sealed class NPCActionSelector
    {
        readonly Random random;
        readonly NPCBrainConfig cfg;
        readonly NPCDecisionContext ctx;
        readonly INPCWorld world;
        readonly NPCNeedsService needs;
        readonly NPCOrderQueue orders;
        readonly Dictionary<Act,double> cooldown = new Dictionary<Act,double>();
        readonly IOrderTarget[] options = new IOrderTarget[4];
        readonly int[] weights = new int[4];
        public event Action<Act,string> Unavailable;
        bool eating, sleeping, criticalMeal, criticalSleep;
        double now;
        IOrderTarget current;

        public NPCActionSelector(int seed, NPCBrainConfig cfg, NPCDecisionContext ctx,
            INPCWorld world, NPCNeedsService needs, NPCOrderQueue orders)
        {
            random = new Random(seed);
            this.cfg = cfg;
            this.ctx = ctx;
            this.world = world;
            this.needs = needs;
            this.orders = orders;
        }

        public void Cool(Act a, double time) => cooldown[a] = time + cfg.CooldownSeconds;

        IOrderTarget Find(Act a)
        {
            if (current?.Action == a) return current;
            if (cooldown.TryGetValue(a, out var until) && now < until) return null;
            var t = world.Find(ctx, a);
            string reason = "No eligible target";
            if (ctx.Allows(t) && t.Action == a && t.Available(out reason) &&
                (a != Act.Socialize || t.Distance <= cfg.SocialRadius)) return t;
            if (a == Act.Eat || a == Act.Sleep)
            {
                Cool(a, now);
                Unavailable?.Invoke(a, reason);
            }
            return null;
        }

        NPCOrder Ready(Kind k)
        {
            var o = orders.Get(k);
            return o != null && o.Status != Status.Blocked && now >= o.RetryAt ? o : null;
        }

        public (IOrderTarget target, NPCOrder order) Choose(Mode mode, double time,
            IOrderTarget running, NPCOrder active, double elapsed)
        {
            now = time;
            current = active == null ? running : null;
            var s = ctx.State;
            var situational = Ready(Kind.Situational);
            var defense = ctx.Age < 12 ? Act.Flee : ctx.Age < 16 ? Act.Retreat : Act.Defend;
            bool danger = ctx.LifeThreat || ctx.Threat;
            if (mode == Mode.Combat)
            {
                if (danger || ctx.Age < 16) return (Find(defense), null);
                if (situational?.Target.Action is Act.Protect or Act.Fight or Act.Retreat)
                    return (situational.Target, situational);
                return (Find(Act.Fight), null);
            }

            eating = needs.NeedsFood(s) || eating && s.Satiety < needs.Thresholds.SatietyTarget;
            sleeping = needs.NeedsSleep(s) || sleeping && s.Energy < needs.Thresholds.EnergyTarget;
            criticalMeal = eating && (criticalMeal || needs.IsCritical(s, NPCNeedType.Satiety));
            criticalSleep = sleeping && (criticalSleep || needs.IsCritical(s, NPCNeedType.Energy));
            if (ctx.LifeThreat || ctx.Threat && cfg.DefenseBeforeCritical) return (Find(defense), null);
            // The danger comes first: nobody kneels down under blows.
            if (ctx.Help && !ctx.Threat && Find(Act.Protect) is IOrderTarget rescue) return (rescue, null);
            if (needs.HasCriticalNeeds(s))
            {
                var food = needs.IsCritical(s, NPCNeedType.Satiety) ? Find(Act.Eat) : null;
                if (food != null) return (food, null);
                if (ctx.Threat) return (Find(defense), null);
                return (needs.IsCritical(s, NPCNeedType.Energy) ? Find(Act.Sleep) : null, null);
            }
            if (ctx.Threat) return (Find(defense), null);
            if (criticalMeal && Find(Act.Eat) is IOrderTarget portion) return (portion, null);
            if (criticalSleep && Find(Act.Sleep) is IOrderTarget rest) return (rest, null);
            var forced = Ready(Kind.Forced);
            if (forced != null) return (forced.Target, forced);
            if (active != null && !active.Interruptibility) return (running, active);
            if (eating && Find(Act.Eat) is IOrderTarget meal) return (meal, null);
            if (sleeping && Find(Act.Sleep) is IOrderTarget bed) return (bed, null);
            if (situational?.Target.Action is Act.Escort or Act.Guard or Act.Retreat or Act.Sleep)
                return (situational.Target, situational);
            var job = Ready(Kind.Permanent);
            if (job != null) return (job.Target, job);
            if (current != null && Free(current.Action) && elapsed < cfg.MaxFreeSeconds)
                return (current, null);

            int sum = 0;
            void Add(int i, Act a, int weight)
            {
                options[i] = weight > 0 ? Find(a) : null;
                weights[i] = options[i] == null ? 0 : weight;
                sum += weights[i];
            }
            Add(0, Act.Wander, cfg.Wander);
            Add(1, Act.Socialize, cfg.Socialize + (s.SocialNeed < cfg.SocialThreshold ? cfg.SocialBonus : 0));
            Add(2, Act.Idle, cfg.Idle);
            Add(3, Act.Inspect, cfg.Inspect);
            if (sum == 0) return default;
            int roll = random.Next(sum);
            for (int i = 0; i < 4; i++)
                if ((roll -= weights[i]) < 0) return (options[i], null);
            return default;
        }

        public static bool Free(Act a) => a is Act.Wander or Act.Idle or Act.Inspect or Act.Socialize;
    }
}
