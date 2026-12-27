using System;
using UnityEngine;

namespace Conclusion.World
{
    // The merchant's cart stands beside his stall and is gone while he trades in the town.
    public sealed class Cart : MonoBehaviour
    {
        public HamletServer host;
        public GameObject body;
        [Tooltip("It does not come back onto somebody's feet, metres")] public float room=3.4f;
        float next;
        bool met;

        public bool Here=>body.activeSelf;
        void Update()
        {
            if(Time.time<next || !host || host.Market==null) return;
            next=Time.time+.5f;
            bool here=!host.Market.Away;
            if(here==Here || here && met && !Free()) return;
            body.SetActive(here);
            met=true;
        }
        bool Free()
        {
            bool Far(Vector3 p)=>Vector3.Distance(p,transform.position)>room;
            return Far(host.player.transform.position) && Array.TrueForAll(host.family,r=>!r || Far(r.transform.position)) &&
                host.Visitors.TrueForAll(v=>!v || Far(v.transform.position)) && host.Company.TrueForAll(c=>!c.Item1 || Far(c.Item1.position));
        }
    }
}
