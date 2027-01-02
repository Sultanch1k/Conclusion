using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.AI
{
    // One instance per server-side agent. The station owns capacity and inventory.
    public interface INeedStation
    {
        Transform AccessPoint { get; }
        bool CanReserve(string character, Act action, out string reason);
        bool TryReserve(string character, Act action, out string reason);
        bool Holds(string character, Act action);
        bool TryTakePortion(string character);
        void Release(string character, Act action);
    }

    public sealed class NavMeshNeedTarget : IOrderTarget
    {
        // The world may know a longer way, through a door into a room of its own.
        public static System.Func<NavMeshAgent, Vector3, NavMeshPath, bool> Way = Straight;
        public static bool Straight(NavMeshAgent a, Vector3 to, NavMeshPath path) =>
            a.CalculatePath(to, path) && path.status == NavMeshPathStatus.PathComplete && a.SetPath(path);
        readonly NavMeshAgent agent;
        readonly INeedStation station;
        readonly string character;
        readonly float reach;
        bool reserved, moving;
        public Act Action { get; }
        public bool Interruptible => true;
        public int MinimumAge => 6;
        public float Distance => Vector3.Distance(agent.transform.position, station.AccessPoint.position);

        public NavMeshNeedTarget(string character, NavMeshAgent agent, INeedStation station,
            Act action, float reach)
        {
            if (action != Act.Sleep && action != Act.Eat || reach <= 0)
                throw new System.ArgumentException();
            this.agent = agent;
            this.station = station;
            this.character = character;
            this.reach = reach;
            Action = action;
        }

        bool Valid => agent && agent.isActiveAndEnabled && agent.isOnNavMesh && station.AccessPoint;
        public bool Available(out string reason)
        {
            reason = "Missing agent, NavMesh or access point";
            return Valid && station.CanReserve(character, Action, out reason);
        }

        public bool Reserve(out string reason) =>
            reserved = station.TryReserve(character, Action, out reason);

        public Progress Approach(out string reason)
        {
            reason = "Station unavailable";
            if (!Valid || !reserved || !station.Holds(character, Action)) return Progress.Failed;
            reason = "No complete path to station";
            if (!moving)
            {
                var path = new NavMeshPath();
                if (agent.stoppingDistance > reach || !Way(agent, station.AccessPoint.position, path))
                    return Progress.Failed;
                agent.isStopped = false;
                moving = true;
            }
            if (agent.pathPending) return Progress.Running;
            if (agent.pathStatus != NavMeshPathStatus.PathComplete) return Progress.Failed;
            if (Distance <= reach && agent.remainingDistance <= reach) return Progress.Done;
            return agent.hasPath ? Progress.Running : Progress.Failed;
        }

        public bool Begin(out string reason)
        {
            reason = "Station out of reach";
            if (!Valid || Distance > reach || !station.Holds(character, Action)) return false;
            agent.ResetPath();
            moving = false;
            return true;
        }

        public Progress Poll(out string reason)
        {
            reason = "Station lost";
            if (!Valid || Distance > reach || !station.Holds(character, Action)) return Progress.Failed;
            if (Action == Act.Sleep) return Progress.Running;
            reason = "No food";
            return station.TryTakePortion(character) ? Progress.Done : Progress.Failed;
        }

        public void Complete() => Interrupt();
        public void Interrupt()
        {
            if (moving && agent && agent.isOnNavMesh) agent.ResetPath();
            moving = false;
            if (reserved) station.Release(character, Action);
            reserved = false;
        }
    }
}
