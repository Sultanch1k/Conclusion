namespace Conclusion.AI
{
    public sealed class NPCOrder
    {
        public string OrderId { get; internal set; }
        public Kind Type { get; internal set; }
        public int Priority => (int)Type;
        public IOrderTarget Target { get; internal set; }
        public string TargetId { get; internal set; }
        public string Owner { get; internal set; }
        public Status Status { get; internal set; }
        public double CreationTime { get; internal set; }
        public double ExpirationTime { get; internal set; }
        public int RetryCount { get; internal set; }
        public string BlockReason { get; internal set; }
        public bool Interruptibility => Target.Interruptible;
        internal double RetryAt;
    }
}
