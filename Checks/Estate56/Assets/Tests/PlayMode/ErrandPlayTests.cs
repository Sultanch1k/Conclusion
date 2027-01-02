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
using Object=UnityEngine.Object;

// One board for everybody: who may take a task, who is paid and whose hunt counts.
public class ErrandPlayTests : WirePlay
{
    const string Owner=HamletServer.Owner;
    const byte Errand=21, Take=0, Finish=1, Drop=2;
    readonly List<string> notes=new();
    BoardLetter board;

    [UnitySetUp] public IEnumerator Rules()
    {
        host.farm=Object.Instantiate(host.farm);
        var q=host.farm.quests;
        q.repeatHours=0; q.far=false; q.goods=new[]{Item.Stone}; q.everyHours=q.firstHour=10000;
        // Without wolves by the hamlet the only trouble is the one a test makes.
        foreach(var p in host.wild) if(p.wolf && p.herd==0) p.Wound(1000,true);
        notes.Clear();
        board=null;
        yield return null;
    }
    static BinaryReader Read(FastBufferReader r) { var b=new byte[r.Length-r.Position]; r.ReadBytesSafe(ref b,b.Length); return new BinaryReader(new MemoryStream(b)); }
    NetworkManager Neighbour(string name)
    {
        var g=Guest(name);
        g.CustomMessagingManager.RegisterNamedMessageHandler("note",(_,d)=>notes.Add(Read(d).ReadString()));
        g.CustomMessagingManager.RegisterNamedMessageHandler("board",(_,d)=>board=JsonUtility.FromJson<BoardLetter>(Link.Unpack(Read(d))));
        return g;
    }
    Visitor Who(string name)=>host.Visitors.Find(v=>v.Name==name);
    static void Put(Visitor v,Vector3 at) { v.Body.enabled=false; v.transform.position=at+Vector3.up*.05f; v.Body.enabled=true; Physics.SyncTransforms(); }
    void Beg(NetworkManager g,byte what,string id)=>Tell(g,w=>{ w.Write(Errand); w.Write(what); w.Write(id); },"ask");
    IEnumerator Heard(string text)
    {
        yield return Until(()=>notes.Contains(text),4);
        Assert.Contains(text,notes);
        notes.Clear();
        yield return new WaitForSeconds(.1f);
    }
    Quest Stones()
    {
        host.Market.Goods.Take(Item.Stone,host.Market.Goods[Item.Stone]);
        Assert.True(host.Direct());
        Assert.AreEqual(QuestKind.Goods,host.Quests.Last().kind);
        return host.Quests.Last();
    }

    [UnityTest] public IEnumerator WhoeverComesFirstTakesTheTaskAndIsPaid()
    {
        var anna=Neighbour("anna");
        yield return Until(()=>Who("anna") && board!=null,10);
        var v=Who("anna");
        var q=Stones();
        yield return Until(()=>board.quests.Length==1,4);
        Assert.AreEqual((q.id,q.need,q.reward,false),(board.quests[0].id,board.quests[0].need,board.quests[0].reward,board.quests[0].taken));
        Assert.False(host.DropQuest(Owner,q.id),"The board is not the host's alone");
        Put(v,new Vector3(0,0,-6));
        yield return null;
        Beg(anna,Take,q.id);
        yield return Heard("Підійдіть до Микити");
        Put(v,host.trader.access.position);
        yield return null;
        Beg(anna,Take,q.id);
        yield return Heard("Доручення прийнято");
        Assert.AreEqual(0,host.Quests.Count);
        Assert.AreEqual("anna",host.Promises.Single().name);
        Assert.IsNotNull(host.TakeQuest(Owner,q.id),"It is hers now");
        Assert.IsNotNull(host.FinishQuest(Owner,q.id));
        Beg(anna,Finish,q.id);
        yield return Heard("Ще не все готово");
        // A backpack is smaller than the need of a village, so the goods come in parts.
        int part=q.need/2;
        Assert.True(v.Bag.Add(Item.Stone,part));
        Beg(anna,Finish,q.id);
        yield return Heard($"Здано {part} із {q.need}. Решту можна принести потім");
        Assert.AreEqual((part,0,part),(q.have,v.Bag[Item.Stone],host.Market.Goods[Item.Stone]));
        v.Bag.Add(Item.Stone,q.need-part);
        int coins=v.Bag[Item.Coin], hers=host.Bag[Item.Coin];
        float trust=v.Errands.reputation, his=host.Reputation;
        Beg(anna,Finish,q.id);
        yield return Heard($"Дякуємо!  +{q.reward} монет");
        Assert.AreEqual(coins+q.reward,v.Bag[Item.Coin]);
        Assert.AreEqual(0,v.Bag[Item.Stone]);
        Assert.AreEqual(hers,host.Bag[Item.Coin]);
        Assert.AreEqual(q.need,host.Market.Goods[Item.Stone],"The goods are in the shop");
        Assert.Greater(v.Errands.reputation,trust);
        Assert.AreEqual(his,host.Reputation);
        yield return Until(()=>board.done==1,4);
        Assert.AreEqual((1,0),(board.done,board.quests.Length));
        Beg(anna,Finish,q.id);
        yield return Heard("Доручення вже недоступне");
        Assert.AreEqual(coins+q.reward,v.Bag[Item.Coin],"Paid once");
    }

    [UnityTest] public IEnumerator ATaskWaitsWhileItsOwnerIsAway()
    {
        var anna=Neighbour("anna");
        yield return Until(()=>Who("anna"),10);
        var q=Stones();
        Put(Who("anna"),host.trader.access.position);
        yield return null;
        Beg(anna,Take,q.id);
        yield return Heard("Доручення прийнято");
        double left=q.until-host.Seconds;
        anna.Shutdown();
        yield return Until(()=>host.Visitors.Count==0,10);
        Assert.AreEqual(0,host.Promises.Count);
        host.Advance(12*86400);
        var d=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(host.Capture()));
        Assert.IsNull(d.Problem());
        Assert.AreEqual(left,d.guests.Single(x=>x.name=="anna").quests.Single().until,600);
        d.guests[0].quests[0].need=0;
        Assert.IsNotNull(d.Problem(),"A broken task is seen before the world opens");
        yield return new WaitForSeconds(.3f);
        Neighbour("anna");
        yield return Until(()=>Who("anna"),10);
        var mine=Who("anna").Errands;
        Assert.AreEqual(q.id,mine.taken.Single().id);
        Assert.AreEqual(left,mine.taken[0].until-host.Seconds,900);
        Assert.AreEqual(host.farm.quests.reputation,mine.reputation);
        // While she is here the days count.
        host.Advance(left+3600);
        Assert.AreEqual(0,mine.taken.Count);
        Assert.AreEqual(host.farm.quests.reputation-host.farm.quests.loss,mine.reputation,.01f);
        // Older files know nothing about it.
        Assert.Less(JsonUtility.FromJson<GuestData>("{\"id\":\"a\"}").reputation,0);
    }

    [UnityTest] public IEnumerator AHuntCountsForThoseWhoHadAHandInIt()
    {
        Neighbour("anna");
        yield return Until(()=>Who("anna"),10);
        var v=Who("anna");
        var pack=host.wild.Where(p=>p.wolf && p.herd>0).GroupBy(p=>p.herd).First(g=>g.Count()>2).ToArray();
        var q=new Quest{id="far",kind=QuestKind.Hunt,target="Wolf",need=3,tier=2,herd=pack[0].herd,taken=true,until=host.Seconds+1e6};
        v.Errands.taken.Add(q);
        host.wild.First(p=>p.wolf && p.herd!=q.herd).Wound(1000,v.Fighter);
        Assert.AreEqual(0,q.have,"Another pack");
        pack[0].Wound(1000,host.Hero);
        Assert.AreEqual(0,q.have,"The host hunted alone");
        pack[1].Wound(5,v.Fighter);
        pack[1].Wound(1000,host.Hero);
        Assert.AreEqual(1,q.have,"Hunted together");
        pack[2].Wound(1000,v.Fighter);
        Assert.AreEqual(2,q.have);
    }

    [UnityTest] public IEnumerator HardTasksNeedTrustAndHandsAreNotEndless()
    {
        var anna=Neighbour("anna");
        yield return Until(()=>Who("anna"),10);
        var v=Who("anna");
        Put(v,host.trader.access.position);
        v.Errands.reputation=70;
        host.farm.quests.goods=Array.Empty<Item>();
        host.farm.quests.far=true;
        host.farm.quests.open=20;
        host.farm.quests.board=30;
        host.farm.quests.hold=1;
        // Every danger of the land, one after another. The one who is trusted more has more to choose from, so the host's own is raised too.
        host.DropQuest(Owner,"none");
        var c=host.Capture(); c.reputation=70;
        typeof(HamletServer).GetMethod("RestoreQuests",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(host,new object[]{c});
        for(int i=0;i<30 && host.Direct();i++) { }
        var far=host.Quests.Where(q=>q.Far).ToArray();
        Assert.GreaterOrEqual(far.Length,5,"Three packs of wolves and the bears");
        foreach(var q in far)
        {
            Assert.True(host.wild.Any(p=>p.herd==q.herd && p.Breed==q.target && Vector3.Distance(p.transform.position,q.at)<30),q.Key);
            Assert.AreEqual((q.kind==QuestKind.Hunt?host.farm.quests.huntPerTier:host.farm.quests.rewardPerTier)*q.tier+host.farm.quests.farPay,q.reward);
        }
        var bear=far.First(q=>q.target=="Bear");
        v.Errands.reputation=30;
        yield return null;
        Beg(anna,Take,bear.id);
        yield return Heard("Для цього потрібна репутація 40");
        v.Errands.reputation=45;
        Beg(anna,Take,bear.id);
        yield return Heard("Доручення прийнято");
        Beg(anna,Take,far.First(q=>q!=bear).id);
        yield return Heard("Спершу завершіть те, за що вже взялися");
        Beg(anna,Drop,bear.id);
        yield return Heard("Ви відмовилися  •  репутація −"+host.farm.quests.loss);
        Assert.AreEqual(40,v.Errands.reputation,.01f);
        Assert.AreEqual(0,v.Errands.taken.Count);
    }

    // Several players at one stall are the most usual thing on a server.
    [UnityTest] public IEnumerator PlayersAtTheStallDoNotHoldEachOther()
    {
        NetworkManager[] all={Neighbour("anna"),Neighbour("borys")};
        yield return Until(()=>Who("anna") && Who("borys"),10);
        var both=new[]{Who("anna"),Who("borys")};
        var stall=host.trader.access.position;
        Vector3[] ways={Vector3.back,Vector3.left,Vector3.right};
        uint n=0;
        foreach(var way in ways)
        {
            // Pressed together closer than two bodies can stand.
            Put(both[0],stall);
            Put(both[1],stall+Vector3.right*.1f);
            yield return null;
            var from=both.Select(v=>v.transform.position).ToArray();
            for(float e=Time.time+1.5f;Time.time<e;)
            {
                n++;
                Walk(all[0],n,way.x,way.z);
                Walk(all[1],n,-way.x+.2f,-1);
                yield return null;
            }
            for(int i=0;i<2;i++) Assert.Greater(Vector3.Distance(from[i],both[i].transform.position),1,both[i].Name+" walks away, way "+way);
        }
    }

    [UnityTest] public IEnumerator AServerHasABoardToo()
    {
        Link.Close();
        yield return Until(()=>!GameObject.Find("Link"),5);
        Assert.IsNull(Link.Serve(host,"Хутір","127.0.0.1",Port,3));
        Assert.False(host.Direct(),"Nobody to ask");
        var anna=Neighbour("anna");
        yield return Until(()=>Who("anna") && board!=null,10);
        Assert.AreEqual(host.farm.quests.reputation,board.reputation);
        // Two households and an empty board: the village does not think for six hours.
        host.farm.quests.everyHours=6;
        Neighbour("dmytro");
        yield return Until(()=>Who("dmytro"),10);
        host.Market.Goods.Take(Item.Stone,host.Market.Goods[Item.Stone]);
        host.Advance(host.farm.quests.emptyHours*3600+120);
        host.Advance(60);
        yield return Heard("Нове доручення в Микити  •  J");
        var q=host.Quests.Single();
        Put(Who("anna"),host.trader.access.position);
        yield return null;
        Beg(anna,Take,q.id);
        yield return Heard("Доручення прийнято");
        Neighbour("borys");
        yield return Until(()=>Who("borys") && board.others.Length==1,10);
        Assert.AreEqual("anna",board.others[0].name);
        Assert.AreEqual(q.id,board.others[0].quest.id);
    }
}
