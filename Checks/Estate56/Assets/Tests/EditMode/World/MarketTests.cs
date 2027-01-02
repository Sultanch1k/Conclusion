using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using static Conclusion.World.Item;

public class MarketTests
{
    MarketConfig rules;
    FarmConfig farm;
    LocalMarket market;
    Stock bag;
    int Index(Item i)=>System.Array.FindIndex(rules.goods,g=>g.item==i);

    [SetUp] public void Init()
    {
        rules=AssetDatabase.LoadAssetAtPath<MarketConfig>("Assets/Configs/Market.asset");
        farm=AssetDatabase.LoadAssetAtPath<FarmConfig>("Assets/Configs/QuickFarm.asset");
        market=new LocalMarket(rules,farm);
        bag=new Stock(farm.bag,farm.stack);
        bag.Add(Coin,50);
    }

    [Test] public void PriceFollowsLogicFormula()
    {
        // M = sqrt((T+1)/(S+1)), buying uses stock before, selling uses stock after.
        var g=new Good(Wood,10,15,0,99);
        Assert.AreEqual(12,LocalMarket.Price(g,15,0,true,1));   // ceil(10*1*1.15)
        Assert.AreEqual(8,LocalMarket.Price(g,14,0,false,1));   // floor(10*1*.85)
        Assert.AreEqual(23,LocalMarket.Price(g,1,0,true,1));    // multiplier clamped at 2
        Assert.AreEqual(4,LocalMarket.Price(g,500,0,false,1));  // clamped at .5
        Assert.AreEqual(11,LocalMarket.Price(g,15,5,true,1));   // 1.15-.02*5
        Assert.AreEqual(0,LocalMarket.Price(g,0,0,true,1));
        Assert.AreEqual(0,LocalMarket.Price(g,5,0,true,-1));
        Assert.AreEqual(LocalMarket.Price(g,9,0,true,1)+LocalMarket.Price(g,8,0,true,1),LocalMarket.Price(g,9,0,true,2));
    }

    [Test] public void InstantResaleNeverPays()
    {
        foreach(var g in rules.goods)
            for(int skill=0;skill<=7;skill++) // five levels and a course of trade
                for(int stock=1;stock<=60;stock++)
                    for(int n=1;n<=Mathf.Min(stock,10);n++)
                    {
                        int cost=LocalMarket.Price(g,stock,skill,true,n), back=LocalMarket.Price(g,stock-n,skill,false,n);
                        Assert.LessOrEqual(back,cost,$"{g.item} stock {stock} x{n} skill {skill}");
                    }
    }

    [Test] public void ExchangeConservesCoinsAndGoods()
    {
        int wood=Index(Wood), cash=market.Cash, shelf=market.Goods[Wood], sum=market.Quote(wood,true,5);
        Assert.Greater(sum,0);
        Assert.IsNull(market.Exchange(bag,bag,wood,true,5,market.Revision));
        Assert.AreEqual(5,bag[Wood]);
        Assert.AreEqual(50-sum,bag[Coin]);
        Assert.AreEqual(cash+sum,market.Cash);
        Assert.AreEqual(shelf-5,market.Goods[Wood]);
        int back=market.Quote(wood,false,5);
        Assert.IsNull(market.Exchange(bag,bag,wood,false,5,market.Revision));
        Assert.AreEqual(50-sum+back,bag[Coin]);
        Assert.AreEqual(shelf,market.Goods[Wood]);
        Assert.AreEqual(cash+50,market.Cash+bag[Coin]);
    }

    [Test] public void RejectedExchangeChangesNothing()
    {
        int axe=Index(Axe), rev=market.Revision, cash=market.Cash, shelf=market.Goods[Axe];
        void Same(string error)
        {
            Assert.IsNotNull(error);
            Assert.AreEqual(50,bag[Coin]);
            Assert.AreEqual(cash,market.Cash);
            Assert.AreEqual(shelf,market.Goods[Axe]);
            Assert.AreEqual(rev,market.Revision);
        }
        Same(market.Exchange(bag,bag,axe,true,2,rev));          // too expensive
        Same(market.Exchange(bag,bag,axe,true,1,rev-1));        // stale price
        Same(market.Exchange(bag,bag,axe,false,1,rev));         // nothing to sell
        Same(market.Exchange(bag,bag,axe,true,shelf+1,rev));    // absent goods
        Same(market.Exchange(bag,bag,-1,true,1,rev));
        Same(market.Exchange(bag,bag,Index(Wood),true,0,rev));
        var full=new Stock(1,20);
        full.Add(Bow,1);
        Same(market.Exchange(bag,full,Index(Wood),true,1,rev)); // no room in the store
    }

    [Test] public void MerchantCashAndDailyLimit()
    {
        var store=new Stock(200,20);
        store.Add(Armour,2); store.Add(Wood,100);
        int armour=Index(Armour), wood=Index(Wood);
        while(market.Quote(armour,false,1)>0 && store[Armour]>0 && market.Exchange(bag,store,armour,false,1,market.Revision)==null) { }
        Assert.GreaterOrEqual(market.Cash,0);
        int limit=rules.goods[wood].daily, sold=0;
        while(market.Exchange(bag,store,wood,false,1,market.Revision)==null) sold++;
        Assert.LessOrEqual(sold,limit);
        Assert.GreaterOrEqual(market.Cash,0);
        market.NewDay(1);
        Assert.AreEqual(limit,market.Remaining(wood,false));
    }

    [Test] public void QuickTempoIsSeparateFromLogicBaseline()
    {
        var logic=AssetDatabase.LoadAssetAtPath<FarmConfig>("Assets/Configs/Farm.asset");
        Assert.AreEqual(72,logic.growHours);
        Assert.Less(farm.growHours,logic.growHours);
        Assert.AreEqual(logic.yieldPerPlot,farm.yieldPerPlot);
        Assert.AreEqual(logic.recipes.Length,farm.recipes.Length);
        Assert.AreEqual(rules.goods.Length,rules.goods.Select(g=>g.item).Distinct().Count());
    }
}
