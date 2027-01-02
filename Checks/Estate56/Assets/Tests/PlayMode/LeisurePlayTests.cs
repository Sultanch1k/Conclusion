using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Conclusion.AI;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class LeisurePlayTests
{
    HamletServer host;
    [UnitySetUp] public IEnumerator Load()
    {
        yield return SceneManager.LoadSceneAsync("MainWorld");
        yield return null;
        host=Object.FindAnyObjectByType<HamletServer>();
        host.player.GetComponent<PlayerView>().enabled=false;
    }
    [TearDown] public void Normal() => Time.timeScale=1;
    void Empty(params SiteKind[] kinds) { foreach(var s in host.sites) if(kinds.Contains(s.kind)) s.units=0; foreach(var k in host.Woods.kinds) if(kinds.Contains(k.gives)) k.units=0; }
    Relative Ostap=>host.family.First(r=>r.job==SiteKind.Timber);

    [UnityTest] public IEnumerator WithoutTreesAnotherJobIsFoundAndTheOrderIsKept()
    {
        Empty(SiteKind.Timber);
        var man=Ostap;
        Time.timeScale=4;
        for(float end=Time.time+60;!(man.ActiveSite && man.ActiveSite.kind!=SiteKind.Timber);) { Assert.Less(Time.time,end,man.Problem); yield return null; }
        Assert.AreEqual(SiteKind.Timber,man.job);
        Assert.AreEqual("Timber",man.Brain.Orders.Get(Kind.Permanent).TargetId);
        // The forest is back.
        foreach(var s in host.sites) if(s.kind==SiteKind.Timber) s.units=4;
        for(float end=Time.time+90;!(man.ActiveSite && man.ActiveSite.kind==SiteKind.Timber);) { Assert.Less(Time.time,end,man.Problem); yield return null; }
    }

    [UnityTest] public IEnumerator WithNothingToGatherTheyLiveAndDoNotFreeze()
    {
        host.Store.Take(Item.Seeds,host.Store[Item.Seeds]);
        Empty(SiteKind.Timber,SiteKind.Berries,SiteKind.Stone,SiteKind.Ore,SiteKind.Snare);
        var seen=new HashSet<Act>();
        var was=host.family.Select(r=>r.transform.position).ToArray();
        var walked=new float[was.Length];
        Time.timeScale=4;
        for(float end=Time.time+70;Time.time<end;)
        {
            yield return null;
            for(int i=0;i<was.Length;i++)
            {
                seen.Add(host.family[i].Brain.Current);
                walked[i]+=Vector3.Distance(was[i],host.family[i].transform.position);
                was[i]=host.family[i].transform.position;
            }
        }
        foreach(var w in walked) Assert.Greater(w,8,"Stood still");
        Assert.Greater(seen.Count(NPCActionLike),1,string.Join(",",seen));
        // A returned resource calls them back without a new order.
        foreach(var s in host.sites) if(s.kind==SiteKind.Timber) s.units=4;
        var man=Ostap;
        for(float end=Time.time+60;!(man.ActiveSite && man.ActiveSite.kind==SiteKind.Timber);) { Assert.Less(Time.time,end,man.Problem); yield return null; }
    }
    static bool NPCActionLike(Act a)=>a is Act.Wander or Act.Idle or Act.Inspect or Act.Socialize;

    [UnityTest] public IEnumerator RelativesGatherSlowerThanThePlayer()
    {
        var tree=host.sites.First(s=>s.kind==SiteKind.Timber && s.units>0);
        double mine=host.Rate(tree), his=host.Rate(tree,Ostap)*host.farm.helperPace;
        Assert.Less(his,mine*.5);
        // One piece of wood takes a relative at least four real seconds at the normal pace.
        Assert.Greater(3600/(his*host.farm.workPace)/host.gameSecondsPerSecond,4);
        yield return null;
    }
}
