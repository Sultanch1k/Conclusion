using System.Collections.Generic;
using UnityEngine;

namespace Conclusion.World
{
    // Block 66: of the things at hand E means the one the player looks at, and the key beside it offers the next one.
    public sealed partial class HamletServer
    {
        // Where the eyes of whoever plays here look. Zero for robots and tests: then only the distance counts.
        public Vector3 Gaze66 { get; set; }
        readonly HashSet<Transform> passed66=new(); Vector3 passedAt66;
        // Metres by which a thing seems nearer because it is looked at.
        float Seen66(Transform t)
        {
            if(Gaze66==default || !t) return 0; var to=t.position-player.transform.position; to.y=0; var eye=Gaze66; eye.y=0;
            return to.magnitude<.4f || eye.sqrMagnitude<.01f?.5f:.9f*Mathf.Max(0,Vector3.Dot(to.normalized,eye.normalized));
        }
        Transform Choose66()
        {
            if(passed66.Count>0 && Flat56(player.transform.position,passedAt66)>1.3f) passed66.Clear();
            var t=AtHand(); if(t || passed66.Count==0) return t; passed66.Clear(); return AtHand();
        }
        // What the next press of the key would offer, or null when there is one thing only.
        public Transform Other66(Transform now)
        {
            if(!now || IsFallen(now)) return null; bool had=passed66.Contains(now); passed66.Add(now); var t=AtHand(); if(!t && passed66.Count>1) { var all=new List<Transform>(passed66); passed66.Clear(); passed66.Add(now); t=AtHand(); passed66.UnionWith(all); } if(!had) passed66.Remove(now); return t==now?null:t;
        }
        public bool Pass66()
        {
            var now=Nearby(); if(!now || !Other66(now)) return false; passed66.Add(now); passedAt66=player.transform.position; hand59=null; if(!AtHand()) { passed66.Clear(); passed66.Add(now); } return true;
        }
    }
}
