using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Conclusion.World
{
    // The stable of a yard. It stands there whoever lives in the yard, with as many places as the grade of the address allows.
    // The third place of a town house is always there, and its door is open only for the one who has the subscription.
    public sealed class StableYard : MonoBehaviour
    {
        public int lot=-1; public int places=2;
        [Tooltip("From the left. The horse looks along the forward of the place")] public Transform[] bays={};
        public GameObject shut;
        public static readonly List<StableYard> All=new();
        readonly Dictionary<int,Mount> stand=new();
        HamletServer host; float look; bool gone;
        void OnEnable() { All.Add(this); look=Time.time+Random.value*2; }
        void OnDisable() { All.Remove(this); Clear(); }
        void Clear() { foreach(var m in stand.Values) if(m) Destroy(m.gameObject); stand.Clear(); }
        bool Within(Vector3 p) { var q=transform.InverseTransformPoint(p); return Mathf.Abs(q.x)<places*.975f+.4f && Mathf.Abs(q.z)<2; }
        public int Standing=>stand.Count;
        void Update()
        {
            if(Time.time<look) return;
            look=Time.time+1;
            if(!host) host=FindAnyObjectByType<HamletServer>();
            if(!host || !host.land) return;
            // A yard of an older world may have a building on this very spot: the building was there first.
            if(!gone) foreach(var b in host.Buildings) if(b && b.Lot==lot && !b.Field && Within(b.transform.position)) { gone=true; gameObject.SetActive(false); return; }
            bool mine=host.Hero!=null && host.HomeLot==lot; var s=mine?host.Hero.Stable:null;
            if(shut) { bool closed=!(mine && s.plus); if(shut.activeSelf!=closed) shut.SetActive(closed); }
            if(Dedicated.Headless || SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            if(!mine || (host.player.transform.position-transform.position).sqrMagnitude>90*90) { if(stand.Count>0) Clear(); return; }
            var ride=host.Hero.Rides?host.HorseOf(host.Hero):null; var want=s.horses.Where(h=>h.Here && !h.lent && h!=ride).Take(bays.Length-(shut && shut.activeSelf?1:0)).ToArray();
            foreach(int i in stand.Keys.ToArray()) if(i>=want.Length) { Destroy(stand[i].gameObject); stand.Remove(i); }
            for(int i=0;i<want.Length;i++)
            {
                if(!stand.TryGetValue(i,out var m) || !m)
                {
                    if(Resources.Load<GameObject>("Horse") is not {} look58 || !look58) return;
                    m=stand[i]=Instantiate(look58,bays[i].position,bays[i].rotation,transform).GetComponent<Mount>(); m.shown=true; m.name="Stalled "+i;
                }
                m.Dress(host.StyleOf58(want[i]));
            }
        }
    }
    public sealed partial class HamletServer
    {
        internal uint StyleOf58(HorseData h)=>h.line==HorseRules.Bucephalus.id?Mount.Sun69:Mount.Style(System.Array.FindIndex(Horses.lines,l=>l.id==h.line),h);
    }
}
