using System;
using System.Collections.Generic;

namespace Conclusion.World
{
    // Server main thread only. No player, host, quest or save can select a release.
    // Define the second symbol ONLY for the developer's official server release.
    public sealed class LegendWorld
    {
        public static bool Released
        {
            get
            {
#if UNITY_SERVER && CONCLUSION_BUCEPHALUS_RELEASE
                return true;
#else
                return false;
#endif
            }
        }

        [Serializable]
        public sealed class Record
        {
            public string firstRider, champion;
            public long tournament;
            public string[] qualified;
        }

        private readonly HashSet<string> qualified = new HashSet<string>(StringComparer.Ordinal);
        private string firstRider, champion, rider;
        private long tournament;
        private bool yardOnly;
        public string Rider => rider;
        public string Champion => Released ? champion : null;
        public bool AtStable => Released && rider == null;

        // Load only from server-owned storage. A ride never survives a restart.
        public LegendWorld(Record saved = null)
        {
            if (saved == null) return;
            foreach (var id in saved.qualified ?? Array.Empty<string>())
                if (!string.IsNullOrWhiteSpace(id)) qualified.Add(id);
            if (qualified.Contains(saved.firstRider)) firstRider = saved.firstRider;
            if (saved.tournament > 0 && qualified.Contains(saved.champion))
            {
                tournament = saved.tournament;
                champion = saved.champion;
            }
        }

        public Record Snapshot() => new Record {
            firstRider = firstRider, champion = champion, tournament = tournament,
            qualified = new List<string>(qualified).ToArray()
        };

        public bool CanOrderHarness(string id) => Released && qualified.Contains(id);

        // The server supplies the authenticated identity, distance check and actual transforms.
        // Practice remains in the yard. Only the title holder may take the horse outside.
        public bool TryMount(string id, bool atYard, bool practice)
        {
            if (!AtStable || !atYard || string.IsNullOrWhiteSpace(id)) return false;
            if (!practice && id != champion) return false;
            rider = id;
            yardOnly = practice;
            return true;
        }

        public bool CanLeaveYard(string id) => Released && !yardOnly && rider != null && id == rider && id == champion;

        // [TEST] Horizontal headings in degrees. Require motion from shadow to light.
        private bool sawShadow;
        public bool Observe(string id, double heading, double sun)
        {
            if (!Released || rider == null || rider != id) return false;
            double delta = Math.Abs((heading - sun) % 360);
            if (delta > 180) delta = 360 - delta;
            if (delta >= 135) sawShadow = true;
            if (!sawShadow || !(delta <= 15) || !qualified.Add(id)) return false;
            if (firstRider == null) firstRider = id;
            return true;
        }

        public bool Return(string id)
        {
            if (rider == null || rider != id) return false;
            rider = null;
            sawShadow = false;
            return true;
        }

        // Called by tournament settlement, never by a player message.
        public bool Settle(long round, string winner)
        {
            if (!Released || round <= tournament || !qualified.Contains(winner)) return false;
            Return(rider);
            tournament = round;
            champion = winner;
            return true;
        }
    }
}
