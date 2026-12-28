using System.Collections;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// 38.2: a horse is bought, carries its owner almost twice as fast and never goes under a roof or to work.
public class RidePlayTests : WirePlay
{
    const string Owner=HamletServer.Owner;
    void Stand(Vector3 at)
    {
        host.player.enabled=false;
        host.player.transform.position=host.land.Rest(at)+Vector3.up*.05f;
        host.player.enabled=true;
        Physics.SyncTransforms();
    }
    // Metres in the same time over the same ground.
    IEnumerator Run(Vector3 from,Vector3 way,float seconds,float[] far)
    {
        Stand(from);
        yield return null;
        var at=host.player.transform.position;
        for(float end=Time.time+seconds;Time.time<end;) { host.MoveIntent(Owner,way,true); yield return null; }
        far[0]=Vector3.Distance(at,host.player.transform.position);
    }

    [UnityTest] public IEnumerator AHorseCarriesItsOwnerFasterAndWaitsOutside()
    {
        host.hunt=UnityEngine.Object.Instantiate(host.hunt); host.hunt.helpRange=0;
        var pose=host.player.GetComponent<VillagerPose>();
        Assert.False(host.Equip(Owner,Item.Horse),"Nobody has one at first");
        int good=System.Array.FindIndex(host.marketConfig.goods,g=>g.item==Item.Horse);
        Assert.GreaterOrEqual(good,0);
        Assert.Greater(host.Market.Goods[Item.Horse],0,"Mykyta has some to sell");
        Assert.True(host.Bag.Add(Item.Horse,1));

        var road=host.MusterOf(Side.Host); var way=Vector3.zero;
        for(int a=0;a<360 && way==Vector3.zero;a+=15)
        {
            var d=Quaternion.Euler(0,a,0)*Vector3.forward;
            if(!Physics.SphereCast(host.land.Rest(road)+Vector3.up*1.2f,.5f,d,out _,32,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) way=d;
        }
        Assert.AreNotEqual(Vector3.zero,way,"Free ground to ride over");
        var foot=new float[1]; var horse=new float[1];
        yield return Run(road,way,2,foot);
        Assert.True(host.Equip(Owner,Item.Horse));
        yield return Run(road,way,2,horse);
        Assert.Greater(horse[0],foot[0]*1.5f,$"On foot {foot[0]}, on horseback {horse[0]}");
        Assert.True(host.Hero.Rides);
        if(pose.Horse) Assert.True(pose.Horse.Ridden);

        // On foot again: the horse stays where it was left.
        Assert.True(host.Equip(Owner,Item.Count));
        yield return null; yield return null;
        Assert.False(host.Hero.Rides);
        // It makes one step aside, so that nobody stands inside it.
        yield return new WaitForSeconds(.8f);
        if(pose.Horse) { Assert.AreEqual(.95f,Vector3.Distance(host.player.transform.position,pose.Horse.transform.position),.35f); var left=pose.Horse.transform.position; yield return Run(host.player.transform.position,way,1,foot); Assert.False(pose.Horse.Ridden); Assert.Less(Vector3.Distance(left,pose.Horse.transform.position),.1f); }

        // Work and a roof put him on his feet.
        Assert.True(host.Equip(Owner,Item.Horse));
        var site=host.sites.First(s=>s.kind==SiteKind.Timber && s.Occupant==null);
        Stand(site.access.position);
        yield return null;
        host.Interact(Owner,site.transform);
        yield return new WaitForSeconds(.3f);
        Assert.False(host.Hero.Rides,"Nobody cuts wood from the saddle");
        host.StopWork();
        var home=Object.FindObjectsByType<House>().First(h=>h.Inside(h.transform.position));
        Assert.True(host.Equip(Owner,Item.Horse));
        Stand(home.transform.position);
        yield return null; yield return null;
        Assert.False(host.Hero.Rides,"The horse waits outside");
        Assert.False(host.Equip(Owner,Item.Horse));

        // It never lies in a bundle on the road.
        host.Leave(host.Bag,"me","me",host.player.transform.position);
        Assert.AreEqual(1,host.Bag[Item.Horse]);
    }
}
