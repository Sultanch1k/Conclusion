using Conclusion.World;
using NUnit.Framework;
using UnityEditor;
using static Conclusion.World.Item;

public class FarmTests
{
    FarmConfig cfg;
    Stock stock;
    [SetUp] public void Init()
    {
        cfg=AssetDatabase.LoadAssetAtPath<FarmConfig>("Assets/Configs/Farm.asset");
        stock=new Stock(200,20);
    }

    [Test] public void StacksAndAtomicTransfer()
    {
        var bag=new Stock(1,20);
        Assert.True(stock.Add(Wood,21));
        Assert.AreEqual(2,stock.Used);
        Assert.False(stock.MoveTo(bag,Wood,21));
        Assert.False(stock.MoveTo(bag,Wood,-1));
        Assert.AreEqual(21,stock[Wood]);
        Assert.True(stock.MoveTo(bag,Wood,20));
        Assert.False(stock.MoveTo(bag,Wood,1));
        Assert.AreEqual(1,stock[Wood]);
        Assert.AreEqual(20,bag[Wood]);
        Assert.True(stock.Add(Axe,199));
        Assert.False(stock.Add(Axe,1));
    }

    [Test] public void TwoFieldsFromSeedToThirtyMeals()
    {
        stock.Add(Seeds,10);
        var plots=new[]{new Plot(cfg,10),new Plot(cfg,11)};
        foreach(var p in plots)
        {
            Assert.True(p.Begin(true,stock));
            Assert.False(p.Work(3600,3600,stock,1));
            Assert.True(p.Begin(true,stock));
            Assert.True(p.Work(7200,3600,stock,1));
            Assert.AreEqual(74*3600,p.RipeAt);
            p.Tick(p.RipeAt-1);
            Assert.False(p.Begin(false,stock));
        }
        Assert.AreEqual(0,stock[Seeds]);
        foreach(var p in plots)
        {
            p.Tick(p.RipeAt);
            Assert.True(p.Begin(false,stock));
            Assert.True(p.Work(76*3600,7200,stock,1));
            Assert.AreEqual(Phase.Empty,p.Stage);
            Assert.False(p.Work(80*3600,7200,stock,1));
        }
        Assert.AreEqual(60,stock[Grain]);
        Assert.That(stock[Seeds],Is.InRange(10,20));
        var oven=new Workshop();
        for(int i=0;i<30;i++)
        {
            Assert.True(oven.Start(stock,cfg.recipes[0],i*900));
            Assert.True(oven.Tick(stock,(i+1)*900));
        }
        Assert.AreEqual(30,stock[Food]);
        Assert.AreEqual(0,stock[Grain]);
        for(int meal=0;meal<10;meal++) for(int person=0;person<3;person++) Assert.True(stock.Take(Food,1));
        Assert.False(stock.Take(Food,1));
    }

    [Test] public void WornThingsLeaveTheSlotsFree()
    {
        var bag=new Stock(2,20,true);
        Assert.True(bag.Add(Coin,5000) && bag.Add(Axe,1) && bag.Add(Bow,1) && bag.Add(Arrow,20));
        Assert.AreEqual(0,bag.Used);
        Assert.True(bag.Add(Arrow,1) && bag.Add(Axe,1));
        Assert.AreEqual((2,1,1,0),(bag.Used,bag.Loose(Arrow),bag.Loose(Axe),bag.Loose(Coin)));
        Assert.False(bag.Add(Wood,1));
        Assert.True(bag.Add(Coin,1),"Money always has room");
        Assert.True(bag.Take(Axe,1));
        Assert.AreEqual(1,bag.Used);
        Assert.AreEqual(1,bag.Copy().Used);
        Assert.True(bag.Copy().Add(Wood,20));
        // Corn lies in sacks.
        var sack=new Stock(1,20);
        Assert.True(sack.Add(Item.Grain,100)); Assert.False(sack.Add(Item.Grain,1)); Assert.AreEqual(1,sack.Used);
        // In a store all the coins share one slot.
        var chest=new Stock(1,20);
        Assert.True(chest.Add(Coin,3000));
        Assert.AreEqual(1,chest.Used);
        Assert.False(chest.Add(Axe,1));
    }

    [Test] public void HarvestFullStockNoPartialGrant()
    {
        var box=new Stock(1,20);
        box.Add(Seeds,5);
        var p=new Plot(cfg,0);
        Assert.True(p.Begin(true,box));
        p.Work(7200,7200,box,1);
        p.Tick(p.RipeAt);
        Assert.True(p.Begin(false,box));
        Assert.False(p.Work(p.RipeAt+7200,7200,box,1));
        Assert.AreEqual(0,box.Used);
        Assert.AreEqual(Phase.Harvesting,p.Stage);
    }

    [TestCase(0,Item.Food,1,900)]
    [TestCase(1,Item.Board,1,1800)]
    [TestCase(2,Item.Ingot,1,3600)]
    [TestCase(3,Item.Axe,1,10800)]
    [TestCase(4,Item.Bow,1,10800)]
    [TestCase(5,Item.Arrow,5,900)]
    [TestCase(6,Item.Bullet,10,1800)]
    [TestCase(7,Item.Powder,5,3600)]
    [TestCase(8,Item.Leather,1,1800)]
    [TestCase(9,Item.Armour,1,21600)]
    public void Recipes(int index,Item output,int count,int duration)
    {
        var recipe=cfg.recipes[index];
        var shop=new Workshop();
        stock.Add(recipe.first,recipe.a);
        if(recipe.b>0)
        {
            Assert.False(shop.Start(stock,recipe,0));
            Assert.AreEqual(recipe.a,stock[recipe.first]);
            stock.Add(recipe.second,recipe.b);
        }
        if(output==Powder)
        {
            Assert.False(shop.Start(stock,recipe,0));
            stock.Add(Sulfur,1);
        }
        Assert.True(shop.Start(stock,recipe,0));
        Assert.AreEqual(0,stock.Used);
        Assert.False(shop.Start(stock,recipe,0));
        Assert.False(shop.Tick(stock,duration-1));
        Assert.True(shop.Tick(stock,duration));
        Assert.False(shop.Tick(stock,duration));
        Assert.AreEqual(count,stock[output]);
    }

    [Test] public void WorkModifiers()
    {
        var needs=new NPCNeedsState("relative",30,90,90,90);
        Assert.AreEqual(1.16*.7*.8*.8,cfg.Modifier(14,2,needs,cfg.basic),.0001);
        Assert.AreEqual(1.4,cfg.Modifier(20,cfg.Level(600),null,cfg.quality),.0001);
    }
}
