using System;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;

// Block 36: the numbers of a community fit each other, a spoiled file is refused, every family and both rulers have something to say.
public class RealmRulesTests
{
    static RealmData Fresh(string id="r1",string who="player")=>new(){id=id,name="Три Криниці",mates=new[]{new Mate{who=who,name="Остап"}}};

    [Test] public void ALandOfOnesOwnCanBeReachedButNotOnTheFirstDay()
    {
        var c=new RealmRules();
        Assert.AreEqual(7,c.families.Length); Assert.AreEqual(7,c.families.Select(f=>f.home).Distinct().Count());
        var homes=new FolkRules().homes.Concat(new SideRules().homes).Select(h=>h.id).ToArray();
        foreach(var f in c.families) Assert.Contains(f.home,homes);
        Assert.AreEqual(4,c.tax.Length); Assert.AreEqual(c.tax.Length,c.mood.Length); Assert.AreEqual(3,c.guards.Length);
        // A stranger with a granted wish is not enough, a good friend with one is.
        Assert.Less(20*c.regard+c.plea+c.mood[0],c.joins); Assert.GreaterOrEqual(60*c.regard+c.plea+c.mood[1],c.joins);
        Assert.Greater(c.joins,c.leaves+10);
        // Three families, two guards and fifty points of regard are near the liberties, and far from the land.
        float early=3*c.perFamily+2*c.perMan+50*c.leaders+c.perLot+2;
        Assert.Less(early,c.needFree-c.close-c.chance); Assert.Greater(early,c.needLiberty-c.close);
        // Even the proudest ruler can be persuaded without any campaign.
        float most=7*c.perFamily+c.perLot+c.tradeMost+c.coinsMost+c.guards[1]*c.perMan+80*c.leaders+c.orderMost;
        Assert.Greater(most+c.tempers.Min(t=>t.free)-c.chance,c.needFree);
        // The usual contribution keeps two guards even with few families.
        Assert.GreaterOrEqual(2*c.tax[2],2*c.wage);
    }

    [Test] public void ASpoiledCommunityIsRefused()
    {
        Assert.True(Fresh().Good());
        var bad=Fresh(); bad.mates=Array.Empty<Mate>(); Assert.False(bad.Good());
        bad=Fresh(); bad.guards=-1; Assert.False(bad.Good());
        bad=Fresh(); bad.side=Side.Free; Assert.False(bad.Good(),"The land always belonged to one of the two");
        bad=Fresh(); bad.staff=new[]{"",null,""}; Assert.False(bad.Good());
        Assert.True(HamletServer.Fine(new[]{Fresh(),Fresh("r2","guest-a")}));
        Assert.False(HamletServer.Fine(new[]{Fresh(),Fresh("r2")}),"Nobody is in two of them");
        var a=Fresh(); var b=Fresh("r2","guest-a");
        a.folds=b.folds=new[]{new Fold{home="Smith"}};
        Assert.False(HamletServer.Fine(new[]{a,b}),"No family either");
    }

    [Test] public void EverybodyHasWords()
    {
        foreach(var f in new RealmRules().families)
            foreach(RealmTalk.Word w in Enum.GetValues(typeof(RealmTalk.Word)))
                for(int i=0;i<4;i++) Assert.IsNotEmpty(RealmTalk.Of(f.home,w,i));
        foreach(var side in new[]{Side.Host,Side.Crown})
            foreach(RealmTalk.Answer a in Enum.GetValues(typeof(RealmTalk.Answer))) Assert.IsNotEmpty(RealmTalk.Of(side,a,-5));
        foreach(var side in new[]{Side.Host,Side.Crown,Side.Free})
        {
            Assert.False(WarTalk.Call(side,"Брід","10:00",3).Contains("{"));
            foreach(WarTalk.Event e in Enum.GetValues(typeof(WarTalk.Event))) Assert.False(WarTalk.News(side,"Брід",e).Contains("{"));
        }
        Assert.True(RealmTalk.Names.All(n=>n.Length<=new RealmRules().name && n.Length>=3));
    }
}
