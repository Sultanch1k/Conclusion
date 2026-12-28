using System.Collections;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Block 43: vegetables, manure, crops that change places, dishes, bait and the fish for a prince.
public class GardenPlayTests : WirePlay
{
    const string Owner=HamletServer.Owner;
    void Stand(Vector3 at)
    {
        host.player.enabled=false;
        host.player.transform.position=host.land.Rest(at)+Vector3.up*.05f;
        host.player.enabled=true;
        Physics.SyncTransforms();
    }
    IEnumerator Until(System.Func<bool> done,double hours) { for(double end=host.Seconds+hours*3600;!done() && host.Seconds<end;) { host.Advance(4); yield return null; } }

    [UnityTest] public IEnumerator ACabbageGrowsOnManuredGround()
    {
        yield return null;
        host.farm.helpersAdapt=false; host.hunt=Object.Instantiate(host.hunt); host.hunt.raid.firstDay=9999;
        var field=host.Fields[0]; var plot=field.Plot;
        host.Bag.Grow(200); host.Bag.Add(Item.Cabbage,3); host.Bag.Add(Item.Compost,2);
        Stand(field.access.position); yield return null;
        Assert.IsNotNull(host.Sow(Owner,field,Item.Beet),"There is no beet to plant");
        host.Sow(Owner,field,Item.Compost); Assert.True(plot.Fed); Assert.AreEqual(0,host.Bag[Item.Compost]);
        double plain=60*3600; Assert.AreEqual(Phase.Empty,plot.Stage);
        host.Sow(Owner,field,Item.Cabbage);
        Assert.AreEqual(Item.Cabbage,plot.Crop); Assert.AreEqual(0,host.Bag[Item.Cabbage]); Assert.AreEqual(field,host.Work);
        yield return Until(()=>plot.Stage==Phase.Growing,30);
        Assert.AreEqual(Phase.Growing,plot.Stage); Assert.Less(plot.Grows,plain);
        yield return null; Assert.AreEqual("Crop Cabbage",field.crop.GetComponent<MeshFilter>().sharedMesh.name);
        var data=host.Capture(); var kept=data.plots.First(p=>p.id==field.name); Assert.AreEqual((int)Item.Cabbage,kept.crop); Assert.True(kept.fed);
        for(int i=0;i<60 && plot.Stage!=Phase.Ready;i++) { host.Bag.Add(Item.Food,1); if(i%6==0) host.Consume(Owner,Item.Food); host.Advance(3600); }
        Assert.AreEqual(Phase.Ready,plot.Stage);
        Stand(field.access.position); yield return null; host.Interact(Owner,field.transform);
        yield return Until(()=>plot.Stage==Phase.Empty,30);
        Assert.GreaterOrEqual(host.Bag[Item.Cabbage],16,"Manure gives more"); Assert.AreEqual(Item.Cabbage,plot.Last); Assert.False(plot.Fed);
    }

    [UnityTest] public IEnumerator TheFamilyChangesTheCropAndTiredGroundGivesLess()
    {
        yield return null;
        var farm=host.farm; var stock=new Stock(500,200);
        double Harvest(Plot p,double now) { p.Begin(true,stock); for(int i=0;i<40 && p.Stage==Phase.Sowing;i++) p.Work(now,3600,stock,1); p.Tick(p.RipeAt); int had=stock[p.Crop]; p.Begin(false,stock); for(int i=0;i<40 && p.Stage==Phase.Harvesting;i++) p.Work(p.RipeAt,3600,stock,1); return stock[p.Crop]-had; }
        var plot=new Plot(farm,1); stock.Add(Item.Onion,3); plot.Plan=Item.Onion;
        double first=Harvest(plot,0), second=Harvest(plot,1e6); Assert.AreEqual(16,first); Assert.Less(second,first*.75);
        plot.Plan=Item.Beet; Assert.AreEqual(Item.Onion,plot.Pick(stock).item,"Nothing else to plant"); stock.Add(Item.Seeds,5); Assert.AreEqual(Item.Grain,plot.Pick(stock).item,"Better another crop");
    }

    [UnityTest] public IEnumerator DinnersCrumbsAndBandages()
    {
        yield return null;
        host.Bag.Grow(200);
        Recipe Of(Item i)=>host.farm.recipes.First(r=>r.product==i);
        Assert.AreEqual(Item.Food,Of(Item.Crumbs).first); Assert.AreEqual(SiteKind.Hands,Of(Item.Compost).station); Assert.AreEqual(2,host.farm.recipes.Count(r=>r.product==Item.FriedFish));
        foreach(var i in new[]{Item.Food,Item.FriedFish,Item.Borscht,Item.Bandage}) host.Bag.Add(i,3);
        host.Hero.Satiety=10; Assert.AreEqual(Item.Borscht,Meals.Best(host.Bag,10)); Assert.AreEqual(Item.Food,Meals.Best(host.Bag,80));
        Assert.True(host.Consume(Owner,Item.Borscht)); Assert.Greater(host.Hero.Satiety,70); Assert.Greater(host.Hero.Full,0,"A dinner gives strength");
        host.Equip(Owner,Item.FriedFish); host.Hero.Satiety=40; Assert.True(host.Eat(Owner)); Assert.AreEqual(2,host.Bag[Item.FriedFish]);
        host.Hero.Health=30; Assert.True(host.Consume(Owner,Item.Bandage)); Assert.AreEqual(75,host.Hero.Health,2); Assert.False(host.Consume(Owner,Item.Wood));
        for(var i=Item.Crumbs;i<Item.Count;i++) { Assert.IsNotEmpty(Labels.Name(i),i.ToString()); Assert.IsNotEmpty(Labels.Note(i),i.ToString()); Assert.True(host.marketConfig.goods.Any(g=>g.item==i) || i==Item.Crumbs,i+" has a price"); }
        // Everything that grows has somebody who wants it, and the big fish goes to the courts.
        foreach(var id in new[]{"Castle","Voivode","OrBey","Kosh","Hetman"}) Assert.True(host.Houses.First(h=>h.Rule.id==id).Rule.wants.Any(w=>w.item==Item.BigFish),id);
        foreach(var c in host.farm.garden.crops.Skip(1)) Assert.True(host.Houses.Any(h=>h.Rule.services.Any(s=>s.gives==c.item)),c.item+" can be got from somebody");
    }
}
