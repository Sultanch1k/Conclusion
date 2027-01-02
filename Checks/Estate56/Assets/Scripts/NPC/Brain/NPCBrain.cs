using System;

namespace Conclusion.AI
{
    public sealed class NPCBrain : IDisposable
    {
        readonly INPCWorld world;
        readonly NPCDecisionContext ctx;
        readonly NPCBrainConfig cfg;
        readonly NPCNeedsService needs;
        readonly NPCActionSelector selector;
        IOrderTarget target;
        NPCOrder active;
        bool started, disposed;
        double since, holdUntil;
        public Mode CurrentMode { get; private set; }
        public NPCOrderQueue Orders { get; }
        public Act Current => target?.Action ?? Act.None;
        public bool Dirty { get; private set; } = true;
        public event Action<Act,string> Failed;
        public event Action<string,string,string> NotifyOwner;
        public event Action<Mode> ModeChanged;

        public NPCBrain(INPCWorld world, NPCDecisionContext ctx, NPCNeedsService needs,
            NPCBrainConfig config, int seed)
        {
            if (!world.IsServer) throw new InvalidOperationException("Server only");
            this.world = world;
            this.ctx = ctx;
            this.needs = needs;
            cfg = config;
            Orders = new NPCOrderQueue(world, ctx, cfg);
            selector = new NPCActionSelector(seed, cfg, ctx, world, needs, Orders);
            selector.Unavailable += (a, reason) => Failed?.Invoke(a, reason);
            needs.Events.NeedChanged += OnNeed;
            Orders.Changed += OnOrder;
        }

        void OnNeed(NPCNeedEventData data)
        {
            if (data.CharacterId == ctx.State.CharacterId) Dirty = true;
        }

        void OnOrder(NPCOrder o)
        {
            Dirty = true;
            if (o == active && o.Status is Status.Cancelled or Status.Expired or Status.Completed)
                Stop(false);
            if (o.Status == Status.Blocked)
                NotifyOwner?.Invoke(o.Owner, o.OrderId, o.BlockReason + ". Retry after conditions change.");
        }

        public void SetMode(Mode mode)
        {
            if (!world.IsServer || disposed || CurrentMode == mode) return;
            CurrentMode = mode;
            Stop(true);
            Dirty = true;
            ModeChanged?.Invoke(mode);
        }

        void Activity(NPCActivityMode mode)
        {
            if (ctx.State.ActivityMode != NPCActivityMode.Downed)
                needs.SetActivity(ctx.State, CurrentMode == Mode.Combat ? NPCActivityMode.Combat : mode);
        }

        void Stop(bool pause, bool complete = false)
        {
            var old = target;
            var order = active;
            target = null;
            active = null;
            started = false;
            if (complete) old?.Complete();
            else old?.Interrupt();
            if (pause && order != null) Orders.Set(order, Status.Paused);
            Activity(NPCActivityMode.Resting);
        }

        void Fail(double now, string reason)
        {
            var o = active;
            var action = Current;
            Stop(false);
            if (o != null) Orders.Fail(o, reason, now);
            else selector.Cool(action, now);
            Failed?.Invoke(action, reason);
        }

        public void Decide(double now)
        {
            if (disposed || !world.IsServer) return;
            Dirty = false;
            Orders.Expire(now);
            if (ctx.State.Health <= 0 || ctx.State.ActivityMode == NPCActivityMode.Downed)
            {
                Stop(true);
                return;
            }
            if (NPCActionSelector.Free(Current) && now - since >= cfg.MaxFreeSeconds)
            {
                selector.Cool(Current, now);
                Stop(false);
            }
            var (next, order) = selector.Choose(CurrentMode, now, target, active, now - since);
            if (target != null && target != next && Current == Act.Sleep &&
                ctx.State.Energy >= needs.Thresholds.EnergyTarget)
                Stop(false, true);
            if (next != target || order != active)
            {
                Stop(true);
                if (next == null) return;
                if (NPCActionSelector.Free(next.Action) && now < holdUntil) return;
                target = next;
                active = order;
                since = now;
                string error = "Age restriction";
                if (!ctx.Allows(target) || !target.Available(out error) || !target.Reserve(out error))
                {
                    Fail(now, error);
                    return;
                }
                if (order != null) Orders.Set(order, Status.Active);
            }
            if (target == null) return;
            if (!ctx.Allows(target)) { Fail(now, "Age restriction"); return; }
            if (!started)
            {
                var path = target.Approach(out var error);
                if (path == Progress.Running) return;
                if (path == Progress.Failed || !target.Begin(out error)) { Fail(now, error); return; }
                started = true;
                Activity(Current == Act.Sleep ? NPCActivityMode.Sleeping :
                    Current == Act.Work ? NPCActivityMode.Working : NPCActivityMode.Resting);
            }
            var result = target.Poll(out var reason);
            if (result == Progress.Failed) { Fail(now, reason); return; }
            if (result != Progress.Done) return;
            var action = Current;
            Stop(false, true);
            if (action == Act.Eat) needs.ConsumeFood(ctx.State);
            if (action == Act.Socialize) needs.ApplyConversation(ctx.State);
            if (NPCActionSelector.Free(action))
            {
                holdUntil = since + cfg.HoldSeconds;
                selector.Cool(action, now);
            }
            if (order != null)
            {
                order.RetryCount = 0;
                order.BlockReason = null;
                Orders.Set(order, order.Type == Kind.Forced ? Status.Completed : Status.Pending);
            }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            needs.Events.NeedChanged -= OnNeed;
            Orders.Changed -= OnOrder;
            Stop(true);
        }
    }
}
