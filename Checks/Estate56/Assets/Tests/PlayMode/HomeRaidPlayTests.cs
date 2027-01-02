using System;
using System.Collections;
using System.IO;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

// Robbers visit the homesteads of the players too.
public class HomeRaidPlayTests : WirePlay
{
    const byte Settle=12;
    Bandit[] robbers;
    readonly System.Collections.Generic.List<string> heard=new();

    void Listen(NetworkManager g,Action<string> hear) => g.CustomMessagingManager.RegisterNamedMessageHandler("note",(_,data)=>
    {
        var b=new byte[data.Length-data.Position];
        data.ReadBytesSafe(ref b,b.Length);
        hear(new BinaryReader(new MemoryStream(b)).ReadString());
    });
    Visitor Man(string id)=>host.Visitors.Find(v=>v.Id==id);
    Vector3 Middle(int lot)=>new(host.land.lots[lot].at.x,0,host.land.lots[lot].at.y);
    Relative[] Of(int lot)=>host.family.Where(r=>r.Lot==lot).ToArray();
    int Goods(int lot) => Enumerable.Range(0,(int)Item.Count).Sum(i=>host.StoreOf(lot)[(Item)i]);

    IEnumerator Home(NetworkManager g,string id,int lot)
    {
        // The rules are changed only for this test.
        if(robbers==null)
        {
            host.hunt=Object.Instantiate(host.hunt);
            robbers=host.wild.OfType<Bandit>().Where(b=>b is not Trooper).ToArray();
        }
        yield return Until(()=>Man(id) && g.IsConnectedClient,10);
        Put(Man(id),Middle(lot));
        yield return null;
        Tell(g,w=>{ w.Write(Settle); w.Write((ushort)lot); },"ask");
        yield return Until(()=>Of(lot).Length==2,3);
        Assert.AreEqual(2,Of(lot).Length);
    }
    [TearDown] public void Forget() { robbers=null; heard.Clear(); }

    [UnityTest] public IEnumerator TheyRobTheChestOfAHomesteadAndNotTheYard()
    {
        NetworkManager a=Guest("anna"), b=Guest("borys");
        yield return Home(a,"anna",2);
        yield return Home(b,"borys",4);
        host.hunt.helpRange=0;
        host.hunt.raid.stealSeconds=.3f;
        host.hunt.bandit.walk=6;
        var other=new System.Collections.Generic.List<string>();
        Listen(a,heard.Add); Listen(b,other.Add);
        Put(Man("anna"),host.trader.access.position);
        yield return null;
        int food=host.StoreOf(2)[Item.Food], all=Goods(2), old=host.Store[Item.Food], neighbours=Goods(4);
        Assert.False(host.StartRaid(2,-1,6),"Nobody lives there");
        Assert.True(host.StartRaid(2,-1,2));
        Assert.True(host.RaidOn(2));
        Assert.False(host.RaidOn(-1));
        foreach(var r in robbers.Where(r=>r.gameObject.activeSelf))
        {
            Assert.Greater(Vector3.Distance(r.transform.position,host.Hearth(2).access.position),25,"They come from outside");
            Assert.Less(host.land.LotAt(r.transform.position),0);
        }
        yield return Until(()=>robbers.Sum(r=>r.Carried)>3,40);
        Assert.Greater(robbers.Sum(r=>r.Carried),3,string.Join(" ",robbers.Select(r=>r.Doing+" "+r.transform.position)));
        Assert.Less(host.StoreOf(2)[Item.Food],food);
        Assert.GreaterOrEqual(Goods(4),neighbours,"The neighbours lose nothing, and their own people may bring something meanwhile");
        // A world saved in this very moment loses nothing.
        var d=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(host.Capture()));
        Assert.IsNull(d.Problem());
        Assert.AreEqual(host.StoreOf(2)[Item.Food]+host.Stolen(Item.Food,2),(int)d.estates.First(e=>e.lot==2).store.First(x=>x.item=="Food").n);
        Assert.AreEqual(host.Store[Item.Food],(int)d.store.FirstOrDefault(x=>x.item=="Food").n,"The old pantry has not been touched");
        yield return Until(()=>!host.Raiding,60);
        Assert.False(host.Raiding);
        Assert.Less(Goods(2),all);
        yield return new WaitForSecondsRealtime(.3f);
        Assert.That(heard,Has.Some.Contains("до вашої садиби"));
        Assert.That(heard,Has.Some.Contains("зі скрині"));
        Assert.That(other,Has.Some.Contains("гравця anna"));
        Assert.That(other,Has.None.Contains("зі скрині"),"What is taken is the matter of the household");
    }

    [UnityTest] public IEnumerator TheFamilyRunsHomeToDefendIt()
    {
        var a=Guest("anna");
        yield return Home(a,"anna",2);
        host.luck=()=>.3;
        // They are at work, far from the chest, and their master is at the market.
        var chest=host.Hearth(2).access.position;
        Assert.True(NavMesh.SamplePosition(host.land.Rest(chest+new Vector3(-30,0,30)),out var far,12,NavMesh.AllAreas));
        // Newcomers are told to go home first, and whoever is sent home does not fight.
        foreach(var r in Of(2)) { Assert.IsNull(host.Order(r.Household,r,"Resume")); r.Agent.Warp(far.position); r.Spirit.Reset(90); }
        Put(Man("anna"),host.trader.access.position);
        yield return null;
        Assert.Greater(Vector3.Distance(Of(2)[0].transform.position,chest),host.hunt.helpRange);
        Assert.True(host.StartRaid(1,-1,2));
        yield return Until(()=>Of(2).Any(r=>r.Defending),5);
        Assert.True(Of(2).Any(r=>r.Defending),"The alarm calls them from the forest");
        Assert.False(host.Household.Any(r=>r.Defending),"The old yard is too far to hear it");
        yield return Until(()=>robbers[0].Hits>0,45);
        Assert.Greater(robbers[0].Hits,0,$"{robbers[0].Doing} {robbers[0].transform.position} "+string.Join(" ",Of(2).Select(r=>r.Brain.Current+" "+r.transform.position)));
        yield return Until(()=>!host.Raiding,90);
        Assert.False(host.Raiding);
    }

    [UnityTest] public IEnumerator EveryLotCanBeReached()=>ReachLots(0,8);
    [UnityTest] public IEnumerator TheLastTwoLotsCanBeReached()=>ReachLots(8,2);
    IEnumerator ReachLots(int first,int count)
    {
        Link.Close();
        yield return Until(()=>!GameObject.Find("Link"),5);
        Assert.IsNull(Link.Serve(host,"Край","127.0.0.1",Port,8));
        var names=Enumerable.Range(first,count).Select(i=>"g"+i).ToArray();
        var all=names.Select((n,i)=>Guest(n,side:host.land.lots[first+i].side)).ToArray();
        for(int i=0;i<count;i++) yield return Home(all[i],names[i],first+i);
        host.hunt.helpRange=0;
        // The masters stand at home, so the band has to come from where they do not see it.
        for(int lot=first;lot<first+count;lot++)
        {
            Assert.True(host.StartRaid(3,-1,lot),"lot "+lot);
            var come=robbers.Where(r=>r.gameObject.activeSelf).ToArray();
            Assert.GreaterOrEqual(come.Length,2,"lot "+lot);
            var path=new NavMeshPath();
            foreach(var r in come)
            {
                Assert.True(host.Visitors.TrueForAll(v=>Vector3.Distance(v.transform.position,r.transform.position)>20),"lot "+lot);
                Assert.True(r.Agent.CalculatePath(host.Hearth(lot).access.position,path) && path.status==NavMeshPathStatus.PathComplete,"lot "+lot);
                r.Withdraw();
            }
            yield return Until(()=>!host.Raiding,5);
            Assert.False(host.Raiding,"lot "+lot);
        }
    }

    [UnityTest] public IEnumerator QuietDaysAndAnAbsentMasterKeepThemAway()
    {
        var a=Guest("anna");
        yield return Home(a,"anna",2);
        var rules=host.hunt.raid;
        host.hunt.helpRange=0;
        rules.chance=1;
        rules.hourFrom=rules.hourTo=12;
        // The old yard is left out, this is about the homestead.
        rules.firstDay=0;
        IEnumerator Noon(int day)
        {
            // Morning first, so that the day is chosen, then a little after twelve.
            host.Advance(Math.Max(0,(day*24-8+6)*3600d-host.Seconds));
            yield return null; yield return null;
            // The patrol is far away, or it would send them back.
            host.Order("Otaman",HamletServer.Road);
            host.Advance(Math.Max(0,(day*24-8+12)*3600d+60-host.Seconds));
            yield return null; yield return null;
        }
        IEnumerator Clear()
        {
            foreach(var r in robbers) r.Withdraw();
            foreach(var r in robbers) if(r.gameObject.activeSelf) r.Agent.Warp(r.transform.position);
            yield return Until(()=>!host.Raiding,30);
        }
        var seen=new System.Collections.Generic.List<int>();
        for(int day=1;day<=4;day++)
        {
            yield return Noon(day);
            for(int i=0;i<3 && host.Raiding;i++)
            {
                if(host.RaidLot==2) seen.Add(day);
                yield return Clear();
                yield return null; yield return null;
            }
        }
        CollectionAssert.AreEqual(new[]{4},seen,"Three quiet days for a new homestead, then they may come");
        // While the master is away his homestead is left in peace, however bad the days are.
        rules.rest=0;
        a.Shutdown();
        yield return Until(()=>host.Company.Count==0,10);
        for(int day=6;day<=7;day++)
        {
            yield return Noon(day);
            Assert.False(host.RaidOn(2),"day "+day);
            yield return Clear();
            yield return null; yield return null;
            Assert.False(host.RaidOn(2),"day "+day);
            yield return Clear();
        }
        // He comes in the afternoon: no band is waiting at the gate.
        host.Advance((8*24-8+15)*3600d-host.Seconds);
        yield return null;
        yield return Clear();
        var again=Guest("anna");
        yield return Until(()=>Man("anna") && again.IsConnectedClient,10);
        for(int i=0;i<10;i++) yield return null;
        Assert.False(host.RaidOn(2));
        Assert.IsNull(host.Capture().Problem());
    }
}
