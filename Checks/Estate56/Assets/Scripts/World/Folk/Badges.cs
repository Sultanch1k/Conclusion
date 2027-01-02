using System;
using System.Collections.Generic;
using UnityEngine;

namespace Conclusion.World
{
    // The sign of a rank, worn at the belt. Where it hangs is in the space of the hips.
    [Serializable] public struct Badge { public string rank; public GameObject thing; public Vector3 at; public Quaternion lie; }

    public sealed partial class HamletServer
    {
        [Tooltip("What the men in service wear")] public Badge[] badges=Array.Empty<Badge>();
        readonly Dictionary<Transform,(string rank,GameObject thing)> worn=new();
        readonly List<Transform> bare=new();
        float adorned;

        // Every computer dresses everybody itself, from the names of the holders.
        void Adorn()
        {
            if(Time.unscaledTime<adorned || SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            adorned=Time.unscaledTime+.5f; AdornRelics(); if(badges.Length==0) return;
            bare.Clear();
            bare.AddRange(worn.Keys);
            foreach(var d in Ranks)
            {
                if(d.mine) Wear(player.transform,d.id);
                else if(!d.player) { if(Named(d.id) is {} k && NeighbourNamed(k.man) is {} man) Wear(man.transform,d.id); }
                else foreach(var (who,_,slot) in Company) if(who && slot==d.slot) Wear(who,d.id);
            }
            foreach(var t in bare)
            {
                if(worn[t].thing) Destroy(worn[t].thing);
                worn.Remove(t);
            }
        }
        void Wear(Transform who,string rank)
        {
            bare.Remove(who);
            if(worn.TryGetValue(who,out var has))
            {
                if(has.rank==rank && has.thing) return;
                if(has.thing) Destroy(has.thing);
                worn.Remove(who);
            }
            int at=Array.FindIndex(badges,b=>b.rank==rank && b.thing);
            var hips=at<0?null:who.GetComponent<VillagerPose>()?.animator.GetBoneTransform(HumanBodyBones.Hips);
            if(!hips) return;
            var g=Instantiate(badges[at].thing,hips);
            g.name=badges[at].thing.name;
            g.transform.SetLocalPositionAndRotation(badges[at].at,badges[at].lie);
            g.transform.localScale=Vector3.one/hips.lossyScale.x;
            worn[who]=(rank,g);
        }
        public string WornBy(Transform who)=>worn.TryGetValue(who,out var w) && w.thing?w.rank:null;
    }
}
