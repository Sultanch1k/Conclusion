#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// The common field: whose a strip is, and nobody is kept from it for nothing.
public class Strip59Tests : Wire48Base
{
    [OneTimeSetUp] public void Before()=>HamletServer.Market56Wanted=true;
    [OneTimeTearDown] public void After()=>HamletServer.Market56Wanted=null;

    [UnityTest,Timeout(300000)] public IEnumerator AStripIsKeptOnlyForTheOneWhoSows()
    {
        yield return new WaitForSeconds(2); var f=host.Hero; var s=host.sites.First(x=>x && HamletServer.IsShared(x.Lot)); var c=f.Body; c.enabled=false; c.transform.position=s.access.position+Vector3.up*.05f; c.enabled=true; Physics.SyncTransforms(); yield return new WaitForSeconds(1.2f);
        while(host.Bag[Item.Seeds]>0) host.Bag.Take(Item.Seeds,1); Debug.Log("STRIP59 "+host.Interact(HamletServer.Owner,s.transform)); Assert.AreEqual(HamletServer.StripKind.Free,host.StripOf(s),"no seed, no claim"); Assert.Null(host.Work);
        host.Bag.Add(Item.Seeds,10); Debug.Log("STRIP59 "+host.Interact(HamletServer.Owner,s.transform)); yield return new WaitForSeconds(.4f); Assert.AreEqual(HamletServer.StripKind.Mine,host.StripOf(s)); Assert.AreSame(s,host.Work); Assert.NotNull(host.Rhythm,"the hand has its time");
        yield return Until(()=>s.Plot.Stage==Phase.Growing,25); double kept=host.Registry.D.strips.Single(x=>x.id==s.name).until; host.Interact(HamletServer.Owner,s.transform); Assert.GreaterOrEqual(host.Registry.D.strips.Single(x=>x.id==s.name).until,kept,"a look does not shorten it");
        yield return new WaitForSeconds(1.5f); if(!Application.isBatchMode) Assert.NotNull(s.transform.Find("Flag"));
        // He walks away and is called back.
        c.enabled=false; c.transform.position=host.land.Rest(s.access.position+new Vector3(70,0,0)); c.enabled=true; typeof(Plot).GetProperty("RipeAt").SetValue(s.Plot,host.Seconds); yield return Until(()=>s.Plot.Stage==Phase.Ready,5); yield return new WaitForSeconds(1.5f); StringAssert.Contains("достигла",host.Notice); var hud=Object.FindAnyObjectByType<GameHud>(); Assert.Less(Vector3.Distance(hud.BoundFor,s.access.position),6);
    }
}
#endif
