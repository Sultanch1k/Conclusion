using System;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using static Conclusion.World.Item;

// LOGIC P6 and 7.3: a merchant with finite money and goods who follows the demand and trades with the town.
public class CommerceTests
{
    MarketConfig rules;
    FarmConfig farm;
    LocalMarket market;
    Stock bag;
    int Index(Item i)=>Array.FindIndex(rules.goods,g=>g.item==i);
    static readonly Func<double> safe=()=>.99, robbed=()=>0;
    const double H=3600;

    [SetUp] public void Init()
    {
        rules=AssetDatabase.LoadAssetAtPath<MarketConfig>("Assets/Configs/Market.asset");
        farm=AssetDatabase.LoadAssetAtPath<FarmConfig>("Assets/Configs/Farm.asset");
        market=new LocalMarket(rules,farm);
        bag=new Stock(200,farm.stack);
        bag.Add(Coin,900);
        market.Pass(0,0,8,safe);
    }
    // The clock starts at eight in the morning of day zero.
    string At(int day,double hour,Func<double> dice=null)
    {
        market.NewDay(day);
        return market.Pass((day*24+hour-8)*H,day,hour,dice??safe);
    }
    void Buy(Item i,int n) => Assert.IsNull(market.Exchange(bag,bag,Index(i),true,n,market.Revision));

    [Test] public void TheOwnersNumbers()
    {
        Assert.AreEqual(1000,rules.cash);
        Assert.AreEqual(200,rules.slots);
        Assert.AreEqual(6,rules.trade.analysisHours);
        Assert.AreEqual(1000,market.Cash);
    }

    [Test] public void WhatPeopleBuyGetsDearerAndWhatNobodyWantsGetsCheaper()
    {
        int wood=Index(Wood), ore=Index(Ore), usual=rules.goods[wood].target, unwanted=rules.goods[ore].target;
        for(int day=0;day<2;day++) for(int quarter=0;quarter<4;quarter++)
        {
            if(market.Goods[Wood]>=3) Buy(Wood,3);
            market.Receive(Wood,3);
            At(day,8+quarter*6+6.1);
        }
        Assert.Greater(market.Target(wood),usual);
        Assert.LessOrEqual(market.Target(wood),Mathf.CeilToInt(usual*rules.trade.most));
        Assert.Less(market.Target(ore),unwanted);
        Assert.GreaterOrEqual(market.Target(ore),Mathf.FloorToInt(unwanted*rules.trade.least));
        var plain=rules.goods[wood];
        Assert.Greater(market.Quote(wood,true,5),LocalMarket.Price(plain,market.Goods[Wood],market.Skill,true,5),"The demand is in the price");
    }

    [Test] public void InstantResaleStillNeverPays()
    {
        for(int i=0;i<rules.goods.Length;i++)
        {
            int cost=market.Quote(i,true,1);
            if(cost==0) continue;
            if(bag[Coin]<cost) bag.Add(Coin,Math.Max(300,cost));
            int coins=bag[Coin];
            Buy(rules.goods[i].item,1);
            Assert.LessOrEqual(market.Quote(i,false,1),cost,rules.goods[i].item.ToString());
            Assert.AreEqual(coins-cost,bag[Coin]);
        }
    }

    [Test] public void TheCartFillsEmptyShelvesForRealMoney()
    {
        Buy(Food,8); Buy(Coal,6); Buy(Ingot,3);
        int cash=market.Cash, food=market.Goods[Food];
        Assert.IsNull(At(1,4.9));
        Assert.False(market.Away,"Not before the morning");
        At(1,5.1);
        Assert.True(market.Away);
        int paid=cash-market.Cash;
        Assert.Greater(paid,rules.trade.travelCost+rules.trade.livelihood,"Goods in the town are not free");
        Assert.AreEqual(food,market.Goods[Food],"They are still on the way");
        Assert.IsNull(At(1,14));
        Assert.That(At(1,15.2),Does.StartWith("Віз Микити повернувся"));
        Assert.False(market.Away);
        Assert.Greater(market.Goods[Food],food);
        Assert.LessOrEqual(market.Goods[Food],Mathf.CeilToInt(market.Target(Index(Food))*rules.trade.restock)+1);
        Assert.IsNull(At(1,20),"One cart a day");
        Assert.False(market.Away);
    }

    [Test] public void SurplusLeavesForTheTownAndBringsMoney()
    {
        market.Receive(Hide,30);
        At(1,5.1);
        Assert.True(market.Away);
        int left=market.Goods[Hide], cash=market.Cash, due=market.Trip.cash;
        Assert.Less(left,10);
        Assert.Greater(due,200);
        At(1,15.2);
        Assert.AreEqual(cash+due,market.Cash);
    }

    [Test] public void ARobbedCartLosesHalf()
    {
        market.Receive(Hide,30);
        At(1,5.1,robbed);
        int cash=market.Cash, due=market.Trip.cash;
        Assert.That(At(1,15.2,robbed),Does.Contain("пограбували"));
        Assert.AreEqual(cash+due/2,market.Cash);
    }

    [Test] public void HeStaysAtHomeWhenTheWayDoesNotPay()
    {
        // Shelves are full enough and nothing is left over.
        for(int i=0;i<rules.goods.Length;i++)
        {
            int want=Mathf.CeilToInt(rules.goods[i].target*.65f), have=market.Goods[rules.goods[i].item];
            if(have<want) market.Receive(rules.goods[i].item,want-have); else if(have>want) market.Goods.Take(rules.goods[i].item,have-want);
        }
        int cash=market.Cash;
        At(1,5.1);
        Assert.False(market.Away);
        Assert.AreEqual(cash-rules.trade.livelihood,market.Cash);
    }

    [Test] public void HeNeverSpendsWhatHeKeepsForPeople()
    {
        var poor=ScriptableObject.CreateInstance<MarketConfig>();
        poor.goods=rules.goods; poor.slots=rules.slots; poor.trade=rules.trade; poor.cash=rules.trade.reserve+40;
        market=new LocalMarket(poor,farm);
        market.Pass(0,0,8,safe);
        foreach(var g in poor.goods) if(market.Goods[g.item]>0) market.Goods.Take(g.item,market.Goods[g.item]);
        At(1,5.1);
        Assert.GreaterOrEqual(market.Cash,rules.trade.reserve-rules.trade.livelihood);
    }

    [Test] public void AMonthWithoutPeopleRuinsNobody()
    {
        int trips=0;
        for(int day=1;day<=30;day++) for(int hour=0;hour<24;hour++) { bool was=market.Away; At(day,hour+.1); if(market.Away && !was) trips++; Assert.GreaterOrEqual(market.Cash,0); }
        Assert.LessOrEqual(trips,30);
        // More kinds of goods lie in his store since the gardens, but what he keeps for people is still there.
        Assert.Greater(market.Cash,rules.trade.reserve);
        Assert.LessOrEqual(market.Goods.Used,market.Goods.Capacity);
    }

    [Test] public void EverythingIsSavedAndOldFilesOpen()
    {
        Buy(Food,8); Buy(Coal,6);
        market.Settle(3);
        At(1,5.1);
        Assert.True(market.Away);
        var copy=new LocalMarket(rules,farm);
        copy.Restore(JsonUtility.FromJson<MarketData>(JsonUtility.ToJson(market.Capture())));
        Assert.AreEqual((market.Cash,market.Trip.back,market.Trip.cash,market.Trip.goods.Length,3),(copy.Cash,copy.Trip.back,copy.Trip.cash,copy.Trip.goods.Length,copy.Homes));
        for(int i=0;i<rules.goods.Length;i++) Assert.AreEqual((market.Target(i),market.Quote(i,true,1),market.Remaining(i,true)),(copy.Target(i),copy.Quote(i,true,1),copy.Remaining(i,true)));
        // A file from before: 300 coins at the start, no demand and no cart.
        copy.Restore(JsonUtility.FromJson<MarketData>("{\"cash\":120,\"experience\":7,\"day\":2}"));
        Assert.AreEqual(820,copy.Cash,"His capital grows by the same amount for everybody");
        Assert.False(copy.Away);
        Assert.AreEqual(rules.goods[0].target,copy.Target(0));
    }

    [Test] public void MoreHomesteadsWidenTheDailyLimits()
    {
        int wood=Index(Wood), alone=market.Remaining(wood,false), shelf=market.Target(wood), cash=market.Cash, food=market.Goods[Food];
        market.Settle(8);
        Assert.AreEqual(alone*5,market.Remaining(wood,false));
        Assert.AreEqual(shelf*3,market.Target(wood),"Eight families do not sell to a shelf for one"); Assert.Greater(market.Cash,cash); Assert.Greater(market.Goods[Food],food);
    }
}
