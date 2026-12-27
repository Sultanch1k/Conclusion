using System;
using System.Collections.Generic;

namespace Conclusion.AI
{
    public sealed class NPCOrderQueue
    {
        readonly NPCOrder[] slots = new NPCOrder[3];
        readonly HashSet<string> seen = new HashSet<string>();
        readonly INPCWorld world;
        readonly NPCDecisionContext ctx;
        readonly NPCBrainConfig cfg;
        public event Action<string,string,bool,string> Reply;
        public event Action<NPCOrder> Changed;
        public long Revision { get; private set; }

        internal NPCOrderQueue(INPCWorld world, NPCDecisionContext ctx, NPCBrainConfig cfg)
        {
            this.world = world;
            this.ctx = ctx;
            this.cfg = cfg;
        }

        // Invoke on the authoritative simulation thread. Sender and time come from the server.
        public bool RequestGiveOrder(string sender, string id, Kind kind, string targetId,
            long revision, double now)
        {
            if (!world.IsServer) return false;
            bool Reject(string reason)
            {
                Reply?.Invoke(sender, id, false, reason);
                return false;
            }
            if (sender != ctx.Owner || string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(targetId)
                || (uint)kind >= slots.Length) return Reject("Invalid request or owner");
            if (revision != Revision || seen.Contains(id)) return Reject("Duplicate or stale request");
            var t = world.Resolve(ctx.State.CharacterId, targetId, kind);
            if (!ctx.Allows(t) || !Valid(kind, t.Action)) return Reject("Invalid target or age");
            if (!world.CanOrder(sender, ctx.State.CharacterId, kind, t, out var reason)
                || !t.Available(out reason)) return Reject(reason);
            seen.Add(id);
            var old = slots[(int)kind];
            var order = new NPCOrder { OrderId = id, TargetId = targetId, Target = t, Type = kind, Owner = sender,
                CreationTime = now, ExpirationTime = kind == Kind.Forced ?
                    now + Math.Clamp(cfg.ForcedHours, 0, 4) * 3600 : double.PositiveInfinity };
            slots[(int)kind] = order;
            Revision++;
            if (old != null) Set(old, Status.Cancelled);
            Changed?.Invoke(order);
            Reply?.Invoke(sender, id, true, null);
            return true;
        }

        static bool Valid(Kind k, Act a) => k == Kind.Situational ?
            a is Act.Escort or Act.Guard or Act.Protect or Act.Fight or Act.Retreat or Act.Sleep : a == Act.Work;

        public NPCOrder Get(Kind type) => slots[(int)type];

        internal void Set(NPCOrder o, Status status)
        {
            if (o.Status == status) return;
            o.Status = status;
            if (status is Status.Completed or Status.Cancelled or Status.Expired && Get(o.Type) == o)
            {
                slots[(int)o.Type] = null;
                Revision++;
            }
            Changed?.Invoke(o);
        }

        public bool Cancel(string sender, Kind type, string id)
        {
            if (!world.IsServer || sender != ctx.Owner || (uint)type >= slots.Length ||
                Get(type) is not NPCOrder o || o.OrderId != id) return false;
            Set(o, Status.Cancelled);
            return true;
        }

        public void EndEvent(string id)
        {
            if (world.IsServer && Get(Kind.Situational) is NPCOrder o && o.OrderId == id)
                Set(o, Status.Completed);
        }

        internal void Expire(double now)
        {
            if (Get(Kind.Forced) is NPCOrder o && now >= o.ExpirationTime) Set(o, Status.Expired);
        }

        internal void Fail(NPCOrder o, string reason, double now)
        {
            o.BlockReason = reason;
            o.RetryAt = now + cfg.CooldownSeconds;
            Set(o, ++o.RetryCount >= Math.Clamp(cfg.Attempts, 2, 3) ? Status.Blocked : Status.Paused);
        }

        public void ConditionsChanged()
        {
            if (!world.IsServer) return;
            foreach (var o in slots)
                if (o?.Status == Status.Blocked && o.Target.Available(out _))
                {
                    o.RetryCount = 0;
                    o.RetryAt = 0;
                    o.BlockReason = null;
                    Set(o, Status.Pending);
                }
        }
    }
}
