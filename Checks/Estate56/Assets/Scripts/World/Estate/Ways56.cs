using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    // A room lies far beyond the map, so the search for a way never finds its door by itself. Whoever is outside goes to the porch first and from there on inside.
    static class Ways56
    {
        sealed class Trip { public Vector3 porch, goal; public float ends; }
        static readonly Dictionary<NavMeshAgent,Trip> trips=new();
        static readonly List<NavMeshAgent> done=new();
        static Vector3 First(HamletServer host,NavMeshAgent a,Vector3 to)
        {
            if(!host || !host.Market56 || !Lands.Beyond(to)) return to;
            int lot=Lands.RoomAt(to); return lot<0 || Lands.RoomAt(a.transform.position)==lot?to:host.Porch(lot);
        }
        // Only asks whether there is a way.
        internal static bool Leads(this HamletServer host,NavMeshAgent a,Vector3 to,NavMeshPath path)
        {
            var first=First(host,a,to);
            if(!a.CalculatePath(first,path) || path.status!=NavMeshPathStatus.PathComplete) return false;
            return first==to || host.Inward(Lands.RoomAt(to),to);
        }
        // Sets out at once.
        internal static bool Head(this HamletServer host,NavMeshAgent a,Vector3 to,NavMeshPath path)
        {
            trips.Remove(a); var first=First(host,a,to);
            if(!a.CalculatePath(first,path) || path.status!=NavMeshPathStatus.PathComplete || !a.SetPath(path)) return false;
            if(first!=to) trips[a]=new Trip{porch=a.destination,goal=to};
            return true;
        }
        internal static bool Turn(this HamletServer host,NavMeshAgent a,Vector3 to)
        {
            var first=First(host,a,to); if(first==to) { trips.Remove(a); return a.SetDestination(to); }
            if(trips.TryGetValue(a,out var t) && a.hasPath && (a.destination-t.porch).sqrMagnitude<.1f) { t.goal=to; return true; }
            return host.Head(a,to,new NavMeshPath());
        }
        internal static void Tick(HamletServer host)
        {
            if(trips.Count==0) return; done.Clear();
            foreach(var (a,t) in trips)
            {
                if(!a || !a.isOnNavMesh || !a.hasPath && !a.pathPending && (a.transform.position-t.porch).sqrMagnitude>2.5f || a.hasPath && (a.destination-t.porch).sqrMagnitude>.1f) { done.Add(a); continue; }
                if((a.transform.position-t.porch).sqrMagnitude>2.5f) continue;
                var path=new NavMeshPath(); if(a.CalculatePath(t.goal,path) && path.status==NavMeshPathStatus.PathComplete) a.SetPath(path);
                done.Add(a);
            }
            foreach(var a in done) trips.Remove(a);
        }
        internal static void Forget()=>trips.Clear();
    }
    public sealed partial class HamletServer
    {
        // The ground of a room is there only when its door is hung.
        internal bool Inward(int lot,Vector3 to)=>laid.ContainsKey(lot) && NavMesh.SamplePosition(to,out _,1,NavMesh.AllAreas);
    }
}
