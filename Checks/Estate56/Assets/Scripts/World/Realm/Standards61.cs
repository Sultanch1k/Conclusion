using System.Linq;
using UnityEngine;

namespace Conclusion.World
{
    // The map was built with one standard for everybody, a Cossack one with a cross. The khan and the king have their own [ПРОПОЗИЦІЯ].
    static class Standards61
    {
        // By the nearest shelf of finds: it stands in the middle of a capital. Farther away nobody is changed.
        const float reach=420;
        public static int Hang(HamletServer host)
        {
            int n=0; var looks=new[]{(Side.Khan,Resources.Load<GameObject>("Standards/Banner_Khan")),(Side.Crown,Resources.Load<GameObject>("Standards/Banner_Crown"))};
            var all=Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Where(r=>r.name=="Banner" && r.transform.parent && r.transform.parent.name=="Shell" && r.transform.parent.parent).Select(r=>r.transform.parent.parent).Distinct().ToArray();
            foreach(var old in all)
            {
                var near=new[]{Side.Host,Side.Crown,Side.Free,Side.Tsar,Side.Khan}.Where(s=>host.StandOf(s)).OrderBy(s=>(host.StandOf(s).transform.position-old.position).sqrMagnitude).First(); if((host.StandOf(near).transform.position-old.position).sqrMagnitude>reach*reach) continue;
                var look=looks.FirstOrDefault(l=>l.Item1==near).Item2; if(!look) continue; foreach(var r in old.GetComponentsInChildren<MeshRenderer>(true)) r.enabled=false;
                var g=Object.Instantiate(look,old.position,old.rotation,old.parent); g.name="Standard "+near; g.transform.localScale=old.localScale; foreach(var c in g.GetComponentsInChildren<Collider>()) Object.Destroy(c); n++;
            }
            return n;
        }
    }
}
