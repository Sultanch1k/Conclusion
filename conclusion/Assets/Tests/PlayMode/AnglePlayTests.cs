using System.Collections;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Block 40: a line in the water and the rhythm of the pick.
public class AnglePlayTests : WirePlay
{
    const string Owner=HamletServer.Owner;
    void Stand(Vector3 at,Vector3 look)
    {
        host.player.enabled=false;
        host.player.transform.position=host.land.Rest(at)+Vector3.up*.05f;
        look.y=host.player.transform.position.y; host.player.transform.LookAt(look);
        host.player.enabled=true;
        Physics.SyncTransforms();
    }
    // A dry place from which the water of the lake can be reached.
    IEnumerator Bank()
    {
        host.hunt=UnityEngine.Object.Instantiate(host.hunt); host.hunt.helpRange=0; host.hunt.raid.firstDay=9999;
        var mid=new Vector3(-104,0,112);
        bool found=false;
        for(int a=0;a<360 && !found;a+=20)
            for(float r=20;r<48 && !found;r+=1)
            {
                var at=mid+Quaternion.Euler(0,a,0)*Vector3.forward*r;
                if(host.Wet(at) || host.land.Height(at)<-.1f || !host.Shore(at,mid-at,out _)) continue;
                Stand(at,mid); found=true;
            }
        Assert.True(found,"There is a bank");
        yield return new WaitForSeconds(.3f);
    }

    [UnityTest] public IEnumerator AFishIsHookedReeledAndCooked()
    {
        yield return Bank();
        host.Bag.Add(Item.Rod,1);
        Assert.True(host.Equip(Owner,Item.Rod)); 
        yield return null;
        Assert.True(host.ByWater);
        var r=host.farm.angling; r.soonest=r.latest=1; host.Bag.Add(Item.Crumbs,20);
        host.Angle(Owner,true); host.Angle(Owner,false);
        Assert.NotNull(host.Line); Assert.AreEqual(Cast.Fly,host.Line.stage);
        yield return new WaitForSeconds(.4f);
        // Too early: the hook comes back empty.
        yield return Until(()=>host.Line.stage==Cast.Wait,3);
        yield return new WaitForSeconds(.5f);
        host.Angle(Owner,true); host.Angle(Owner,false);
        Assert.IsNull(host.Line);
        host.Angle(Owner,true); host.Angle(Owner,false);
        yield return Until(()=>host.Line!=null && host.Line.stage==Cast.Bite,8);
        Assert.AreEqual(Cast.Bite,host.Line.stage);
        host.Angle(Owner,true);
        Assert.AreEqual(Cast.Reel,host.Line.stage);
        // Pulls while the line is loose, lets it go when it is tight.
        for(float end=Time.time+40;host.Line!=null && host.Line.stage==Cast.Reel && Time.time<end;) { host.Angle(Owner,host.Line.tension<(r.low+r.high)/2); yield return null; }
        Assert.NotNull(host.Line,"The line has held"); Assert.AreEqual(Cast.Caught,host.Line.stage);
        int fish=host.Bag[Item.Fish];
        Assert.Greater(fish,0); Assert.AreEqual(1,host.Catches.Count); Assert.AreNotEqual("",host.BestCatch);
        yield return Until(()=>host.Line==null,4);
        // A line that is pulled without mercy breaks.
        host.Angle(Owner,true); host.Angle(Owner,false);
        yield return Until(()=>host.Line!=null && host.Line.stage==Cast.Bite,12);
        host.Angle(Owner,true);
        host.Line.power=1;
        yield return Until(()=>host.Line==null,12);
        Assert.IsNull(host.Line); Assert.AreEqual(fish,host.Bag[Item.Fish]);
        var data=host.Capture(); Assert.IsNull(data.Problem()); Assert.AreEqual(1,data.catches.Length);
        Assert.True(host.farm.recipes.Any(x=>x.product==Item.Rod)); 
    }

    [UnityTest] public IEnumerator CleanBlowsBreakTheStoneFaster()
    {
        host.hunt=UnityEngine.Object.Instantiate(host.hunt); host.hunt.helpRange=0; host.hunt.raid.firstDay=9999;
        var stone=host.sites.First(s=>s && s.kind==SiteKind.Stone && s.units>5);
        var from=stone.transform.position;
        Stand(from+(new Vector3(0,0,0)-from).normalized*1.6f,from);
        host.Bag.Add(Item.Pick,1); host.Equip(Owner,Item.Pick);
        yield return new WaitForSeconds(.3f);
        for(int i=0;i<12 && !host.Work;i++) { Stand(from+Quaternion.Euler(0,i*30,0)*Vector3.forward*1.5f,from); yield return null; host.Hew(Owner,true); yield return null; }
        Assert.True(host.Work,"He breaks it"); Assert.NotNull(host.Rhythm);
        Assert.AreEqual(1,HamletServer.Tempo(host.Hero),1e-6);
        int clean=0;
        for(float end=Time.time+20;Time.time<end && clean<4 && host.Rhythm!=null;)
        {
            host.Hew(Owner,true);
            var b=host.Rhythm; int way=Rhythm.Way(b.Age);
            if(way>0 && Mathf.Abs(Rhythm.Place(b.Age)-b.Middle(way))<b.Half*.6f && b.last<way) { Assert.True(host.Tap(Owner)); clean=b.Hits; }
            yield return null;
        }
        Assert.AreEqual(4,clean); Assert.Greater(HamletServer.Tempo(host.Hero),1.3);
        // A click past the golden part takes half of it away.
        for(float end=Time.time+6;Time.time<end;)
        {
            host.Hew(Owner,true);
            var b=host.Rhythm; int way=Rhythm.Way(b.Age);
            if(Mathf.Abs(Rhythm.Place(b.Age)-b.Middle(way))>b.Half*1.5f && b.last<way) { host.Tap(Owner); Assert.AreEqual(1,b.Misses); break; }
            yield return null;
        }
        Assert.Less(host.Rhythm.Streak,4);
    }
}
