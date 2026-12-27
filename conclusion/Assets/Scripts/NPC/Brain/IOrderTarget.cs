namespace Conclusion.AI
{
    public enum Mode { Peace, Combat }
    public enum Act { None, Wander, Socialize, Idle, Inspect, Eat, Sleep, Work,
        Escort, Guard, Defend, Protect, Fight, Flee, Retreat }
    public enum Progress { Running, Done, Failed }
    public enum Kind { Permanent, Situational, Forced }
    public enum Status { Pending, Active, Paused, Blocked, Completed, Cancelled, Expired }

    // Server resolves a character-specific handle. No client-supplied target objects.
    public interface IOrderTarget
    {
        Act Action { get; }
        int MinimumAge { get; }
        float Distance { get; }
        bool Interruptible { get; }
        bool Available(out string reason);
        bool Reserve(out string reason);
        Progress Approach(out string reason);
        bool Begin(out string reason);
        Progress Poll(out string reason);
        void Complete();
        void Interrupt();
    }

    public interface INPCWorld
    {
        bool IsServer { get; }
        IOrderTarget Resolve(string character, string targetId, Kind kind);
        bool CanOrder(string sender, string character, Kind kind, IOrderTarget target, out string reason);
        IOrderTarget Find(NPCDecisionContext context, Act action);
    }

    public sealed class NPCDecisionContext
    {
        public readonly NPCNeedsState State;
        public readonly string Owner;
        public readonly System.Collections.Generic.ISet<string> Traits;
        public int Age { get; set; }
        public bool LifeThreat, Threat;
        // Somebody close lies wounded and this person has gone to help.
        public bool Help;
        public NPCDecisionContext(NPCNeedsState state, string owner, int age,
            System.Collections.Generic.ISet<string> traits = null)
        {
            if (string.IsNullOrWhiteSpace(owner) || age < 6) throw new System.ArgumentException();
            State = state;
            Owner = owner;
            Age = age;
            Traits = traits ?? new System.Collections.Generic.HashSet<string>();
        }

        public bool Allows(IOrderTarget t) => t != null && Age >= t.MinimumAge &&
            (Age >= 16 || t.Action is not (Act.Fight or Act.Defend or Act.Guard or Act.Protect));
    }
}
