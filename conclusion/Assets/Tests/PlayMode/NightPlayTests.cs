using System.Collections;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// 38.3: at night blue fires burn over old silver. It is dug out with a pick, others may come for it, at dawn what is left goes out.
public class NightPlayTests : WirePlay
{
    const string Owner=HamletServer.Owner;
    float Clock=>(float)((host.Seconds/3600+8)%24);
    Belongings[] Fires=>host.Packs.Where(b=>b.Hoard).ToArray();
    void Stand(Vector3 at)
    {
        host.player.enabled=false;
        host.player.transform.position=host.land.Rest(at)+Vector3.up*.05f;
        host.player.enabled=true;
        Physics.SyncTransforms();
    }
    void Until(float hour) { for(int i=0;i<900 && Mathf.Abs(Mathf.DeltaAngle(Clock*15,hour*15))>1.5f;i++) host.Advance(300); }

    [UnityTest] public IEnumerator OldSilverBurnsAtNightAndIsDugOut()
    {
        host.hunt=UnityEngine.Object.Instantiate(host.hunt); host.hunt.helpRange=0; host.hunt.raid.firstDay=9999; host.farm.nights.rivals=0;
        Until(20); yield return null;
        Assert.AreEqual(0,Fires.Length,"By day there is nothing to see");
        Until(21.3f); yield return null;
        Assert.AreEqual(host.farm.nights.hoards,Fires.Length);
        foreach(var b in Fires)
        {
            Assert.True(b.Buried); Assert.True(b.Free); Assert.Greater(b.Goods[Item.Coin],0);
            Assert.False(host.InYard(b.transform.position)); Assert.Less(host.land.LotAt(b.transform.position),0); Assert.GreaterOrEqual(host.land.Height(b.transform.position),-.05f,"Not in the river");
        }
        Assert.True(host.Survey().packs.Where(p=>p.id.StartsWith("Hoard")).All(p=>p.goods.Length==0),"A guest does not learn what lies there");

        var fire=Fires[0];
        Stand(fire.transform.position+Vector3.right*1.1f); yield return null;
        Assert.AreEqual(fire.transform,host.Nearby());
        StringAssert.Contains("кайло",host.Interact(Owner,fire.transform)); Assert.IsNull(host.Hero.Dig);
        host.Bag.Add(Item.Pick,1);
        host.Interact(Owner,fire.transform); Assert.AreEqual(fire,host.Hero.Dig);
        yield return new WaitForSeconds(.5f);
        Assert.AreEqual(fire,host.Hero.Dig,$"{host.Hero.Place} from {host.Hero.digFrom}, work {host.Hero.Work} seat {host.Hero.Seat} hand {host.Hero.InHand} dug {fire.Dug} left {fire.Deep}");
        Assert.AreEqual(VillagerPose.Motion.Chop,host.player.GetComponent<VillagerPose>().Current);
        // Whoever walks away stops, what is dug stays dug.
        Stand(fire.transform.position+Vector3.left*1.2f); yield return null; yield return null;
        Assert.IsNull(host.Hero.Dig); float dug=fire.Dug; Assert.Greater(dug,0);
        host.Interact(Owner,fire.transform);
        Time.timeScale=3;
        for(float end=Time.realtimeSinceStartup+15;fire.Buried && Time.realtimeSinceStartup<end;) yield return null;
        Time.timeScale=1;
        Assert.False(fire.Buried); Assert.IsNull(host.Hero.Dig);
        int coins=host.Bag[Item.Coin], inside=fire.Goods[Item.Coin];
        yield return null;
        host.Interact(Owner,fire.transform);
        Assert.AreEqual(coins+inside,host.Bag[Item.Coin]);
        yield return null;

        // Somebody else saw the next one.
        var next=Fires[0];
        Stand(next.transform.position+Vector3.right*1.1f); yield return null;
        Assert.True(host.Rivals(next)); Assert.True(host.Lurking);
        yield return null;
        Assert.GreaterOrEqual(host.wild.OfType<Bandit>().Count(b=>b is not Trooper && b.gameObject.activeSelf && b.Alive),host.farm.nights.band);
        Stand(host.sites.First(s=>s.kind==SiteKind.Pantry).access.position); yield return null; yield return null; yield return null;

        Until(5.5f); yield return null;
        Assert.AreEqual(0,Fires.Length,"At dawn the fires go out");
        Until(21.3f); yield return null;
        Assert.AreEqual(host.farm.nights.hoards,Fires.Length,"The next night has its own");
    }
}
