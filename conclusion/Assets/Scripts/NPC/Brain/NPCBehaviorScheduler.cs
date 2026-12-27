using System;
using System.Collections.Generic;

namespace Conclusion.AI
{
    public enum Detail { Active, Reduced, Aggregate, Inactive }

    public sealed class NPCBehaviorScheduler
    {
        sealed class Entry
        {
            public NPCBrain Brain;
            public Detail Detail;
            public double Due;
        }

        readonly NPCBrainConfig cfg;
        readonly List<Entry> entries = new List<Entry>();
        int cursor;
        public NPCBehaviorScheduler(NPCBrainConfig config) => cfg = config;

        public void Register(NPCBrain brain, Detail detail = Detail.Active)
        {
            var entry = entries.Find(e => e.Brain == brain);
            if (entry == null) entries.Add(new Entry { Brain = brain, Detail = detail });
            else { entry.Detail = detail; entry.Due = 0; }
        }

        public void Remove(NPCBrain brain) => entries.RemoveAll(e => e.Brain == brain);

        // Call from the central game clock. Headless runs can drain batches at the same timestamp.
        public int Pump(double gameSeconds)
        {
            int count = 0;
            for (int i = 0; i < entries.Count && count < Math.Max(1, cfg.BatchSize); i++)
            {
                if (cursor >= entries.Count) cursor = 0;
                var e = entries[cursor++];
                if (e.Detail == Detail.Inactive || gameSeconds < e.Due) continue;
                float interval = e.Detail switch
                {
                    Detail.Active => cfg.ActiveSeconds,
                    Detail.Reduced => cfg.ReducedSeconds,
                    _ => cfg.AggregateSeconds
                };
                e.Due = gameSeconds + Math.Max(.001, interval);
                e.Brain.Decide(gameSeconds);
                count++;
            }
            return count;
        }

        public void HeadlessSimMode(double start, double end)
        {
            for (double t = start; t <= end; t += Math.Max(.001, cfg.ActiveSeconds))
                while (Pump(t) > 0) { }
        }
    }
}
