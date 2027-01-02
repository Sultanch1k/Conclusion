using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

// Block 39: a tax on every purchase, the treasury and its keeper, and four stalls with goods of their own.
public class TaxPlayTests : WirePlay
{
    const string Owner=HamletServer.Owner;
    const BindingFlags Any=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    TaxRules Rules=>host.farm.taxes;
    void Stand(Vector3 at)
    {
        host.player.enabled=false;
        host.player.transform.position=host.land.Rest(at)+Vector3.up*.05f;
        host.player.enabled=true;
        Physics.SyncTransforms();
    }
    RankData Post(string id)=>((List<RankData>)typeof(HamletServer).GetField("ranks",Any).GetValue(host)).Find(d=>d.id==id);
    void Dawn() { int day=host.FolkDays; for(int i=0;i<400 && host.FolkDays==day;i++) host.Advance(300); host.Advance(300); }

    [UnityTest] public IEnumerator APurchaseCarriesTheTaxAndAPartOfItIsGone()
    {
        Stand(host.trader.access.position);
        yield return null;
        var s=host.State(host.WellState);
        Assert.AreEqual("Host",s.id); Assert.AreEqual(Rules.start,s.tax);
        host.Bag.Add(Item.Coin,2000);
        int hide=Enumerable.Range(0,host.marketConfig.goods.Length).OrderByDescending(i=>host.Market.Remaining(i,true)).First(i=>host.Market.Quote(i,true,2)>0), all=0;
        foreach(int tax in new[]{0,20,100})
        {
            s.tax=tax;
            int sum=host.Market.Quote(hide,true,2), coins=host.Bag[Item.Coin], cash=host.Market.Cash;
            Assert.Greater(sum,0);
            Assert.IsNull(host.Trade(Owner,hide,true,2,host.Market.Revision));
            int extra=HamletServer.TaxOn(sum,tax);
            Assert.AreEqual(coins-sum-extra,host.Bag[Item.Coin],tax+"%"); Assert.AreEqual(cash+sum,host.Market.Cash,"The merchant gets his price only");
            all+=extra;
            Assert.AreEqual(all,s.coins+s.gone,"No coin is lost in the count");
        }
        Assert.That(s.gone,Is.InRange((int)(all*Rules.wear)-1,(int)(all*Rules.wear)+1));
        // Whoever has the price but not the tax goes without. A sale is free of it.
        int need=host.Market.Quote(hide,true,1);
        host.Bag.Take(Item.Coin,host.Bag[Item.Coin]); host.Bag.Add(Item.Coin,need*2-1);
        Assert.IsNotNull(host.Trade(Owner,hide,true,1,host.Market.Revision)); Assert.AreEqual(need*2-1,host.Bag[Item.Coin]);
        int gain=host.Market.Quote(hide,false,1);
        Assert.IsNull(host.Trade(Owner,hide,false,1,host.Market.Revision)); Assert.AreEqual(need*2-1+gain,host.Bag[Item.Coin]);
    }

    [UnityTest] public IEnumerator TheKeeperSetsTheTaxOnceADayAndSpendsTheTreasury()
    {
        yield return null;
        var s=host.State("Host");
        Assert.False(host.Tax(Owner,"Host",false,40),"He has no post"); Assert.False(host.Tax("other","Host",false,40)); Assert.AreEqual(Rules.start,s.tax);
        var post=Post(host.KeeperOf("Host").id);
        post.holder=Owner;
        Assert.False(host.Tax(Owner,"Crown",false,40),"Another land");
        int prices=host.Market.Revision;
        Assert.False(host.Tax(Owner,"Host",false,101)); Assert.False(host.Tax(Owner,"Host",false,-5));
        Assert.True(host.Tax(Owner,"Host",false,100)); Assert.AreEqual(100,s.tax); Assert.AreNotEqual(prices,host.Market.Revision,"Nobody pays a new sum unseen");
        Assert.False(host.Tax(Owner,"Host",false,50),"Once a day");
        // Bread out of the treasury.
        var bread=Rules.list.First(o=>o.what==Outlay.Bread); int at=Array.IndexOf(Rules.list,bread);
        s.coins=bread.cost-1; Assert.False(host.Tax(Owner,"Host",true,at));
        s.coins=bread.cost+40; int gone=s.gone;
        Assert.True(host.Tax(Owner,"Host",true,at)); Assert.AreEqual(40,s.coins); Assert.AreEqual(gone+bread.cost,s.gone); Assert.True(host.Enjoys("Host",Outlay.Bread));
        s.coins=1000; Assert.False(host.Tax(Owner,"Host",true,at),"Paid already");
        // The men of the side stand longer, the hands of its people are quicker.
        double pace=host.Vigour(host.Hero);
        Assert.True(host.Tax(Owner,"Host",true,Array.FindIndex(Rules.list,o=>o.what==Outlay.Crafts))); Assert.Greater(host.Vigour(host.Hero),pace);
        Assert.False(host.Armed(Side.Host)); Assert.True(host.Tax(Owner,"Host",true,Array.FindIndex(Rules.list,o=>o.what==Outlay.Arms))); Assert.True(host.Armed(Side.Host)); Assert.False(host.Armed(Side.Crown));
        // The file knows all of it.
        var d=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(host.Capture()));
        Assert.IsNull(d.Problem()); var kept=d.states.First(x=>x.id=="Host"); Assert.AreEqual((s.tax,s.coins,s.gone,s.until[at]),(kept.tax,kept.coins,kept.gone,kept.until[at]));
        d.states[0].tax=900; Assert.IsNotNull(d.Problem());
        // What nobody spends melts, and after three mornings the bread is over.
        s.coins=1000; Dawn();
        Assert.AreEqual(1000-Mathf.CeilToInt((1000-Rules.calm)*Rules.melt),s.coins);
        Assert.AreEqual(100,s.tax,"A player decides himself"); Assert.True(host.Tax(Owner,"Host",false,0));
        for(int i=1;i<Rules.days;i++) Dawn();
        Assert.False(host.Enjoys("Host",Outlay.Bread));
    }

    [UnityTest] public IEnumerator TheManOfTheCampFollowsTheMoney()
    {
        yield return null;
        var s=host.State("Host");
        Assert.AreEqual("",Post(host.KeeperOf("Host").id).holder);
        host.Bag.Add(Item.Coin,3000);
        Dawn(); Assert.AreEqual(Rules.start+Rules.step,s.tax,"One step a day");
        Dawn(); Dawn(); Dawn(); Assert.AreEqual(Rules.start+Rules.step*3,s.tax);
        s.coins=2000; int gone=s.gone;
        Dawn(); Assert.True(Rules.list.Any(o=>host.Enjoys("Host",o.what)),"He spends it too"); Assert.Greater(s.gone,gone);
    }

    [UnityTest] public IEnumerator AGuestPaysTheTaxAndKeepsTheTreasury()
    {
        var a=Guest("anna");
        yield return Until(()=>host.Company.Count==1 && a.IsConnectedClient,10);
        var anna=host.Visitors.Single();
        var s=host.State("Host");
        void Ask(bool spend,int value)=>Tell(a,w=>{ w.Write((byte)35); w.Write("Host"); w.Write(spend); w.Write(value); },"ask");
        Ask(false,60); yield return new WaitForSecondsRealtime(.5f);
        Assert.AreEqual(Rules.start,s.tax,"Not hers to decide");
        Post(host.KeeperOf("Host").id).holder=anna.Fighter.Key;
        Ask(false,50); yield return Until(()=>s.tax==50,3); Assert.AreEqual(50,s.tax);
        Assert.AreEqual(50,host.LetterFor(anna).states.First(x=>x.id=="Host").tax);
        Put(anna,host.trader.access.position);
        yield return new WaitForSecondsRealtime(.5f);
        anna.Fighter.Bag.Add(Item.Coin,300);
        int food=Enumerable.Range(0,host.marketConfig.goods.Length).First(i=>host.Market.Quote(i,true,5)>0), sum=host.Market.Quote(food,true,5), coins=anna.Fighter.Bag[Item.Coin];
        Tell(a,w=>{ w.Write((byte)1); w.Write((byte)food); w.Write(true); w.Write(5); w.Write(host.Market.Revision); },"ask");
        yield return Until(()=>anna.Fighter.Bag[Item.Coin]<coins,3);
        Assert.AreEqual(coins-sum-HamletServer.TaxOn(sum,50),anna.Fighter.Bag[Item.Coin]);
        Assert.Greater(s.coins+s.gone,0);
    }

    [UnityTest] public IEnumerator EveryStallOfTheFairHasGoodsOfItsOwn()
    {
        yield return null;
        var men=host.folk.Where(n=>n.passing).ToArray();
        Assert.AreEqual(4,men.Length); Assert.AreEqual(4,men.Select(n=>n.home).Distinct().Count());
        var town=host.Houses.Where(h=>h.Rule.side==Side.Crown).ToArray();
        foreach(var n in men)
        {
            var h=host.HomeOf(n);
            Assert.IsNotNull(h,n.called); Assert.AreNotEqual("Stall",h.Rule.id);
            var goods=h.Rule.services.Where(x=>x.gives!=Item.Count).Select(x=>x.gives).ToArray();
            Assert.GreaterOrEqual(goods.Length,2,n.called);
            foreach(var other in men.Where(m=>m!=n)) CollectionAssert.IsEmpty(goods.Intersect(host.HomeOf(other).Rule.services.Select(x=>x.gives)),n.called+" and "+other.called);
        }
    }

    [UnityTest] public IEnumerator WhatLiesOnTheBenchIsNotLostWithIt()
    {
        yield return null;
        host.Bag.Take(Item.Wood,host.Bag[Item.Wood]);
        foreach(var x in new[]{Item.Board,Item.Wood,Item.Stone}) host.Store.Add(x,60);
        var rule=host.farm.build.list.First(b=>b.id=="Bench");
        for(int x=-16;x<=16 && host.Buildings.All(b=>b.Rule!=rule);x+=2) for(int z=-8;z<=2;z+=2)
        {
            var spot=new Vector3(x,0,z);
            Stand(spot+Vector3.back*Mathf.Min(6,rule.size.z/2+2));
            if(host.CheckPlace(rule,spot,0)==null && host.Build(Owner,rule.id,spot,0)==null) break;
        }
        var bench=host.Buildings.Last(b=>b.Rule==rule);
        Fill(bench);
        for(int i=0;i<200 && !bench.Ready;i++) host.Advance(600);
        int board=Array.FindIndex(host.farm.recipes,r=>r.product==Item.Board && r.station==SiteKind.Bench), each=host.farm.recipes[board].count;
        Stand(bench.Site.access.position);
        yield return null;
        host.Bag.Add(Item.Wood,20);
        Assert.True(host.Craft(Owner,board,3));
        // The bag is full: what is ready waits on the bench.
        host.Bag.Take(Item.Board,host.Bag[Item.Board]);
        while(host.Bag.Add(Item.Stone,1)) {}
        for(int i=0;i<100 && bench.Site.Shop.Busy;i++) host.Advance(600);
        Assert.AreEqual(3*each,bench.Site.Shop.Waiting);
        int waits=bench.Site.Shop.Waiting, stored=host.Store[Item.Board];
        foreach(var x in host.family) x.gameObject.SetActive(false);
        Assert.IsNull(host.Demolish(Owner,bench));
        Assert.GreaterOrEqual(host.Store[Item.Board],stored+waits,"It is carried into the pantry");
    }
}
