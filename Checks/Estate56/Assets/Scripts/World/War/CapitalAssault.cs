namespace Conclusion.World
{
    // One instance per live capital battle, owned by the host. Never hydrate from a client.
    public sealed class CapitalAssault
    {
        public enum Phase { Banner, Court, Duel, Counterattack, Captured, Repelled }
        public Phase Stage { get; private set; }
        public int Campaign { get; }
        public string Captain { get; }
        public bool GateOpen => Stage != Phase.Banner && Stage != Phase.Repelled;
        public bool Finished => Stage == Phase.Captured || Stage == Phase.Repelled;
        bool contact, consumed;

        public CapitalAssault(int campaign, string captain)
        {
            Campaign = campaign;
            Captain = captain;
        }

        public bool TakeBanner(int campaign)
        {
            if (campaign != Campaign || Stage != Phase.Banner) return false;
            Stage = Phase.Court;
            return true;
        }

        // Host checks membership, proximity, and incapacitation before challenging.
        public bool Challenge(int campaign, string fighter)
        {
            if (campaign != Campaign || Stage != Phase.Court ||
                string.IsNullOrEmpty(Captain) || fighter != Captain) return false;
            Stage = Phase.Duel;
            return true;
        }

        // Called on refusal, timeout, lost duel, or departure of the duellist.
        public bool Counterattack(int campaign)
        {
            if (campaign != Campaign || (Stage != Phase.Court && Stage != Phase.Duel)) return false;
            contact = false;
            Stage = Phase.Counterattack;
            return true;
        }

        // Host supplies identities from the authoritative actors. Null keys denote NPCs.
        // This only filters third-party damage. Normal faction and range checks still apply.
        public bool AllowsPair(int campaign, string attacker, bool attackerKing,
            string victim, bool victimKing)
        {
            if (campaign != Campaign || Finished || (attackerKing && victimKing)) return false;
            if (Stage != Phase.Duel)
                return (!attackerKing && !victimKing) || Stage == Phase.Counterattack;
            if (attackerKing) return victim == Captain;
            if (victimKing) return attacker == Captain;
            return attacker != Captain && victim != Captain;
        }

        public bool MayFightKing(int campaign, string fighter)
        {
            return campaign == Campaign && !string.IsNullOrEmpty(fighter) &&
                (Stage == Phase.Counterattack || (Stage == Phase.Duel && fighter == Captain));
        }

        public bool RecordHit(int campaign, string fighter)
        {
            if (!MayFightKing(campaign, fighter)) return false;
            contact = true;
            return true;
        }

        // Combat result only. Disappearance or a path failure never calls this.
        public bool KingYields(int campaign)
        {
            if (campaign != Campaign || Finished || !contact) return false;
            Stage = Phase.Captured;
            return true;
        }

        public bool Repel(int campaign)
        {
            if (campaign != Campaign || Finished) return false;
            Stage = Phase.Repelled;
            return true;
        }

        // Only the existing End path pays participants. No reward during phase changes.
        public bool TryFinish(int campaign, out bool won)
        {
            won = false;
            if (campaign != Campaign || consumed || !Finished) return false;
            consumed = true;
            won = Stage == Phase.Captured;
            return true;
        }
    }
}
