using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;

// One merchant for the whole country: his money, his shelves and his cart are the same for everybody.
public class CommercePlayTests : WirePlay
{
    int Index(Item i)=>Array.FindIndex(host.marketConfig.goods,g=>g.item==i);
    void To(int day,double hour) => host.Advance((day*24+hour-8)*3600-host.Seconds);

    [UnityTest] public IEnumerator TheCartGoesAndEverybodyHearsOfItsReturn()
    {
        var g=Guest("anna");
        yield return Until(()=>host.Visitors.Count==1 && g.IsConnectedClient,10);
        var heard=new List<string>();
        g.CustomMessagingManager.RegisterNamedMessageHandler("note",(_,data)=>
        {
            var b=new byte[data.Length-data.Position];
            data.ReadBytesSafe(ref b,b.Length);
            heard.Add(new BinaryReader(new MemoryStream(b)).ReadString());
        });
        host.hunt=UnityEngine.Object.Instantiate(host.hunt);
        host.hunt.raid.chance=host.hunt.raid.growth=0;
        host.marketConfig=UnityEngine.Object.Instantiate(host.marketConfig);
        host.Market.Goods.Take(Item.Food,host.Market.Goods[Item.Food]);
        host.Market.Goods.Take(Item.Coal,host.Market.Goods[Item.Coal]);
        var cart=UnityEngine.Object.FindAnyObjectByType<Cart>();
        yield return Until(()=>cart.Here,2);
        Assert.True(cart.Here);
        // The cart stands on the grass and is in nobody's way.
        yield return new WaitForSeconds(.5f);
        var path=new UnityEngine.AI.NavMeshPath();
        foreach(var s in host.sites.Where(s=>s.isActiveAndEnabled && s.Lot<0 && s.access && Vector3.Distance(s.access.position,cart.transform.position)<14))
            Assert.True(UnityEngine.AI.NavMesh.CalculatePath(host.Pantry.access.position,s.access.position,UnityEngine.AI.NavMesh.AllAreas,path) && path.status==UnityEngine.AI.NavMeshPathStatus.PathComplete,s.name);
        To(1,4.5);
        yield return null; yield return null;
        Assert.False(host.Market.Away);
        int cash=host.Market.Cash;
        To(1,5.2);
        yield return null; yield return null;
        Assert.True(host.Market.Away);
        Assert.Less(host.Market.Cash,cash);
        yield return Until(()=>!cart.Here,2);
        Assert.False(cart.Here,"It has left the yard");
        // The guest sees the same money and the same cart, and the world can be saved while it is on the road.
        var purse=host.Describe(host.Visitors[0]).market;
        Assert.AreEqual((host.Market.Cash,host.Market.Trip.back),(purse.cash,purse.trip.back));
        var d=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(host.Capture()));
        Assert.IsNull(d.Problem());
        Assert.AreEqual(host.Market.Trip.goods.Sum(a=>a.n),d.market.trip.goods.Sum(a=>a.n));
        To(1,15.4);
        yield return null; yield return null;
        Assert.False(host.Market.Away);
        yield return Until(()=>heard.Any(t=>t.Contains("Віз Микити")),3);
        Assert.That(heard,Has.Some.Contains("Віз Микити"));
        Assert.Greater(host.Market.Goods[Item.Food]+host.Market.Goods[Item.Coal],0);
        yield return Until(()=>cart.Here,10);
        Assert.True(cart.Here);
    }

    [UnityTest] public IEnumerator ASettlerWidensTheDailyLimit()
    {
        var g=Guest("anna");
        yield return Until(()=>host.Visitors.Count==1 && g.IsConnectedClient,10);
        yield return null; yield return null;
        int wood=Index(Item.Wood), before=host.Market.Remaining(wood,false);
        Assert.AreEqual(host.marketConfig.goods[wood].daily,before);
        Put(host.Visitors[0],new Vector3(host.land.lots[2].at.x,0,host.land.lots[2].at.y));
        yield return null;
        Tell(g,w=>{ w.Write((byte)12); w.Write((byte)2); },"ask");
        yield return Until(()=>host.Estates.Count==1,3);
        Assert.AreEqual(1,host.Estates.Count);
        yield return null; yield return null;
        Assert.AreEqual(Mathf.FloorToInt(before*1.5f),host.Market.Remaining(wood,false));
    }
}
