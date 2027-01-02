#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

// The trees of the new map were once only a picture. In the steppe wood is far, but nowhere is there none.
public class Wood55Tests : Wire48Base
{
    [UnityTest,Timeout(300000)] public IEnumerator EveryYardHasAGrove()
    {
        yield return null; var forest=Object.FindAnyObjectByType<Forest>(); var ids=new List<int>(); var poor=new List<string>(); float range=host.farm.home.workRange;
        for(int i=0;i<host.land.lots.Length;i++)
        {
            var l=host.land.lots[i]; var home=host.land.Rest(new Vector3(l.at.x,0,l.at.y));
            ids.Clear(); forest.Collect(SiteKind.Timber,home,range,ids); int near=ids.Count; float first=-1;
            if(near<8) for(float r=range;r<=450 && first<0;r+=20) { ids.Clear(); forest.Collect(SiteKind.Timber,home,r,ids); if(ids.Count>=8) first=r; }
            int sites=host.sites.Count(s=>s && s.kind==SiteKind.Timber && Vector3.Distance(s.access.position,home)<range);
            if(near+sites<8) poor.Add($"{i} {l.name} {l.side} at {l.at} trees {near} sites {sites} eight within {first}");
        }
        foreach(var p in poor) Debug.Log("WOOD55 "+p); Debug.Log($"WOOD55 poor {poor.Count} of {host.land.lots.Length}");
        Assert.Less(poor.Count,140,"Most yards have wood near");
        Assert.IsEmpty(poor.Where(p=>p.EndsWith("within -1")).ToArray());
        foreach(var what in new[]{SiteKind.Berries,SiteKind.Stone,SiteKind.Oak}) { ids.Clear(); forest.Collect(what,Vector3.zero,2000,ids); Debug.Log($"WOOD55 {what} {ids.Count}"); Assert.Greater(ids.Count,100,what.ToString()); }
    }
}
#endif
