using System;
using System.Collections;
using System.Linq;
using Conclusion.AI;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Block 45: the family feeds itself, vegetables grow in the pace of the game.
public class HearthPlayTests : WirePlay
{
    const string Owner=HamletServer.Owner;
    Relative Kin=>host.Household[0];
    IEnumerator Own()
    {
        Link.Close();
        yield return Until(()=>!Link.Current && !GameObject.Find("Link"),5);
        HamletServer.Chosen=new Beginning{side=host.land.lots[0].side,lot=0};
        yield return Load();
        Assert.AreEqual(0,host.HomeLot);
    }
    void Clear(params (Item item,int n)[] left)
    {
        for(var i=(Item)0;i<Item.Count;i++) if(i!=Item.Coin) host.Store.Take(i,host.Store[i]);
        foreach(var (item,n) in left) host.Store.Add(item,n);
    }
    void Starve(Relative r) { host.Needs.ConsumeFood(r.State); typeof(NPCNeedsState).GetProperty("Satiety").SetValue(r.State,3f); r.Brain.Orders.ConditionsChanged(); }
    IEnumerator Fed(string what)
    {
        Starve(Kin);
        Time.timeScale=6;
        yield return Until(()=>Kin.State.Satiety>30,60);
        Time.timeScale=1;
        Assert.Greater(Kin.State.Satiety,30,what+": "+host.StateOf(Kin)+" "+Kin.Problem);
    }

    [UnityTest] public IEnumerator NobodyStarvesAtHome()
    {
        yield return Own();
        Clear((Item.Borscht,6));
        yield return Fed("a dish from the chest");
        Assert.Less(host.Store[Item.Borscht],6);
        Clear((Item.Beet,8),(Item.Cabbage,4));
        yield return Fed("cooked from what is raw");
        Assert.Less(host.Store[Item.Beet],8);
        Assert.Greater(host.Store[Item.Borscht],0,"The rest is in the chest");
        Clear();
        yield return Fed("found outside");
        // Also somebody who is too sad to work does not sit and die.
        Clear();
        Kin.Nature.Mood=5;
        yield return Fed("sad and hungry");
    }

    [UnityTest] public IEnumerator VegetablesGrowInThePaceOfTheGame()
    {
        float rye=host.farm.growHours;
        foreach(var c in host.farm.garden.crops)
        {
            var p=new Plot(host.farm,1) { Plan=c.item };
            var s=new Stock(500,99);
            s.Add(c.seed,c.sown);
            Assert.True(p.Begin(true,s),c.name);
            Assert.True(p.Work(0,p.Duration,s,1),c.name);
            Assert.AreEqual(Phase.Growing,p.Stage);
            Assert.LessOrEqual(p.RipeAt/3600,rye*3,c.name);
            Assert.GreaterOrEqual(p.RipeAt/3600,rye*.99,c.name);
        }
        // What was sown in an older version does not wait for its old hour.
        var old=new Plot(host.farm,2);
        old.Restore(new PlotData{stage=(int)Phase.Growing,crop=(int)Item.Hops,ripeAt=90*3600});
        old.Tick(0);
        Assert.Less(old.RipeAt,rye*3*3600);
        yield return null;
    }
}
