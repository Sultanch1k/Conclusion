using System;
using UnityEngine;

namespace Conclusion.World
{
    // The stalls and the traders of the market day. On other days their places are empty. The host decides when, his guests see the same.
    public sealed class Fairground : MonoBehaviour
    {
        public HamletServer host;
        public GameObject[] things=Array.Empty<GameObject>();
        [Tooltip("Hours of the day")] public float from=5.5f, until=18.5f;
        [Tooltip("Nothing comes or goes while somebody is nearer than this, metres")] public float room=34;
        [Tooltip("But nobody waits longer than this, real seconds")] public float patience=150;
        float next, since=-1;
        bool met;

        public bool Open { get; private set; }
        bool Due=>host.Fair && host.Hour>=from && host.Hour<until;
        void Awake() { foreach(var g in things) if(g) g.SetActive(false); }
        void Update()
        {
            if(Time.time<next || !host || !host.Active) return;
            next=Time.time+.5f;
            if(host.Visiting) { if(host.FairOpen!=Open) Turn(); return; }
            if(Due==Open) { met=true; since=-1; return; }
            if(since<0) since=Time.time;
            // Whoever stands on the empty square itself is never built in.
            if(met && (host.Watched(transform.position,Time.time-since<patience?room:0) || Due && Crowded())) return;
            met=true;
            since=-1;
            Turn();
            host.FairOpen=Open;
        }
        void Turn()
        {
            Open=!Open;
            foreach(var g in things) if(g) g.SetActive(Open);
        }
        bool Crowded() { foreach(var g in things) if(g && host.Watched(g.transform.position,2.2f)) return true; return false; }
    }
}
