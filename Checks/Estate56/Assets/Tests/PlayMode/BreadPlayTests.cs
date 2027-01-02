using System;
using System.Collections;
using System.IO;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Block 38: many pieces in one order, a hero who eats, and robbers who learn.
public class BreadPlayTests : WirePlay
{
    const string Owner=HamletServer.Owner;
    const byte Settle=12, Craft=14;
    HungerRules Rules=>host.farm.comfort.hunger;
    int Recipe(Item what,SiteKind where)=>Array.FindIndex(host.farm.recipes,r=>r.product==what && r.station==where);
    void Stand(Vector3 at)
    {
        host.player.enabled=false;
        host.player.transform.position=host.land.Rest(at)+Vector3.up*.05f;
        host.player.enabled=true;
        Physics.SyncTransforms();
    }
    static readonly System.Reflection.BindingFlags Any=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic;
    static void Set(Fighter f,string what,object to)=>typeof(Fighter).GetProperty(what,Any).SetValue(f,to);
    WorldSite AtBench()
    {
        var s=host.sites.First(x=>x.kind==SiteKind.Bench && x.Lot<0);
        Stand(s.access.position);
        return s;
    }

    [UnityTest] public IEnumerator AWorkshopTakesAWholeOrder()
    {
        var bench=AtBench();
        yield return null;
        int board=Recipe(Item.Board,SiteKind.Bench);
        var r=host.farm.recipes[board];
        host.Bag.Take(Item.Wood,host.Bag[Item.Wood]);
        host.Store.Add(Item.Wood,40);
        Assert.AreEqual(0,host.Portions(r),"The chest is only for keeping"); Assert.False(host.Craft(Owner,board));
        host.Bag.Add(Item.Wood,r.a*7);
        int have=host.Bag[Item.Board], stored=host.Store[Item.Wood];
        Assert.AreEqual(7,host.Portions(r));
        Assert.True(host.Craft(Owner,board,5));
        Assert.AreEqual(5,bench.Shop.Left); Assert.AreEqual(r.a*2,host.Bag[Item.Wood],"The whole order is paid for at once"); Assert.AreEqual(stored,host.Store[Item.Wood]);
        Assert.False(host.Craft(Owner,board),"One order at a time");
        double span=bench.Shop.Finish-bench.Shop.Started;
        host.Advance(span*2.5);
        Assert.AreEqual(have+2*r.count,host.Bag[Item.Board]); Assert.AreEqual(3,bench.Shop.Left);
        // He goes away, and what is ready still comes to him.
        Stand(new Vector3(-40,0,-10));
        host.Advance(span);
        Assert.AreEqual(have+3*r.count,host.Bag[Item.Board]); Assert.AreEqual(0,bench.Shop.Waiting);
        // With a full backpack it waits on the bench, and the file knows about it.
        int wood=host.Bag[Item.Wood], boards=host.Bag[Item.Board];
        host.Bag.Take(Item.Board,boards);
        int stones=host.Bag[Item.Stone]; while(host.Bag.Add(Item.Stone,1)) { }
        host.Advance(span);
        Assert.AreEqual(r.count,bench.Shop.Tray(Item.Board));
        var d=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(host.Capture()));
        Assert.IsNull(d.Problem()); var c=d.crafts.First(x=>x.place==bench.name); Assert.AreEqual(1,c.left); Assert.True(c.paid); Assert.AreEqual(r.count,c.tray.Single().n);
        host.Advance(span*30);
        Assert.False(bench.Shop.Busy); Assert.AreEqual(2*r.count,bench.Shop.Waiting);
        d=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(host.Capture())); Assert.IsNull(d.Problem()); Assert.AreEqual(2*r.count,d.crafts.First(x=>x.place==bench.name).tray.Single().n);
        host.Bag.Take(Item.Stone,host.Bag[Item.Stone]-stones);
        host.Advance(1);
        Assert.AreEqual(2*r.count,host.Bag[Item.Board],"As soon as there is room"); host.Bag.Add(Item.Board,boards); Assert.AreEqual(wood,host.Bag[Item.Wood]);
        AtBench();
        Assert.AreEqual(have+5*r.count,host.Bag[Item.Board],"Everything while nobody looked"); Assert.AreEqual(0,bench.Shop.Waiting);
        // More than there is wood for, and a stop: the wood of the pieces that were not begun comes back.
        Assert.True(host.Craft(Owner,board,HamletServer.MostAtOnce)); Assert.AreEqual(2,bench.Shop.Left);
        host.Advance(span*30);
        Assert.AreEqual(have+7*r.count,host.Bag[Item.Board]); Assert.AreEqual(0,host.Bag[Item.Wood]); Assert.False(bench.Shop.Busy);
        host.Bag.Add(Item.Wood,r.a*5);
        Assert.True(host.Craft(Owner,board,5));
        host.QuitCraft(Owner,SiteKind.Bench);
        host.Advance(span*30);
        Assert.AreEqual(have+8*r.count,host.Bag[Item.Board],"Only the one in work"); Assert.AreEqual(r.a*4,host.Bag[Item.Wood]); Assert.AreEqual(stored,host.Store[Item.Wood]);
    }

    [UnityTest] public IEnumerator TheHeroGetsHungryAndEats()
    {
        var f=host.Hero;
        Assert.AreEqual(Rules.start,f.Satiety,1);
        host.Advance(3600*30);
        Assert.AreEqual(Rules.start,f.Satiety,1,"The calendar makes nobody hungry");
        float before=f.Satiety;
        yield return new WaitForSeconds(2);
        Assert.Less(f.Satiety,before); Assert.Greater(f.Satiety,before-1);
        double fed=host.Vigour(f);
        Set(f,"Satiety",Rules.hungry+.02f);
        yield return Until(()=>host.Hungry,4);
        Assert.True(host.Hungry); Assert.AreEqual(fed*Rules.slow,host.Vigour(f),.001);
        // Bread in the hand.
        host.Bag.Add(Item.Food,3);
        Assert.True(host.Equip(Owner,Item.Food));
        float was=f.Satiety;
        Assert.True(host.Eat(Owner),"A healthy man eats too");
        Assert.AreEqual(was+Rules.bread,f.Satiety,.5f); Assert.AreEqual(2,host.Bag[Item.Food]); Assert.False(host.Hungry);
        var d=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(host.Capture()));
        Assert.IsNull(d.Problem()); Assert.AreEqual(f.Satiety,d.hero.satiety,.5f);
        // Nothing at all: weak and hurt, but alive.
        Set(f,"Satiety",0f); Set(f,"Health",Rules.floor+.2f);
        yield return new WaitForSeconds(2);
        Assert.AreEqual(Rules.floor,f.Health,.01f); Assert.False(f.Helpless); Assert.AreEqual(fed*Rules.faint,host.Vigour(f),.001);
        Set(f,"Satiety",100f);
    }

    [UnityTest] public IEnumerator TheBandGrowsAndBringsItsLeader()
    {
        var men=host.wild.OfType<Bandit>().Where(b=>b is not Trooper).ToArray();
        Assert.AreEqual(6,men.Length); Assert.AreEqual(1,men.Count(b=>b.chief));
        Assert.True(host.StartRaid(2,0));
        var first=men.Where(b=>b.gameObject.activeSelf).ToArray();
        Assert.AreEqual(2,first.Length); Assert.True(first.All(b=>!b.chief && b.Grade==0));
        float whole=first[0].Whole; int coins=first[0].Loot;
        foreach(var b in first) b.Suffer(1000,b.transform.position+b.transform.forward);
        yield return Until(()=>!host.Raiding,5);
        host.GetType().GetField("raid",Any).SetValue(host,new RaidData{seen=6,day=host.Days,last=host.Days});
        Assert.AreEqual(3,host.GradeOf(-1));
        host.Advance(3600*3);
        yield return null;
        Assert.True(host.StartRaid(4,0));
        var band=men.Where(b=>b.gameObject.activeSelf && b.Alive).ToArray();
        Assert.AreEqual(5,band.Length,"Four and their leader");
        var chief=band.Single(b=>b.chief); var man=band.First(b=>!b.chief);
        Assert.Greater(man.Whole,whole*1.4f); Assert.Greater(chief.Whole,man.Whole*1.5f); Assert.Greater(chief.Loot,man.Loot); Assert.Greater(man.Loot,coins); Assert.Greater(chief.Skill,man.Skill);
        float heart=man.Spirit.Value;
        chief.Suffer(5000,chief.transform.position+chief.transform.forward);
        Assert.False(chief.Alive); Assert.Less(man.Spirit.Value,heart-host.hunt.morale.friendFell*1.5f,"They lose heart without him");
        Assert.IsNull(JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(host.Capture())).Problem());
    }

    [UnityTest] public IEnumerator AGuestOrdersManyAndHungersToo()
    {
        var a=Guest("anna");
        yield return Until(()=>host.Company.Count==1 && a.IsConnectedClient,10);
        var anna=host.Visitors.Find(v=>v.Id=="anna");
        var middle=new Vector3(host.land.lots[3].at.x,0,host.land.lots[3].at.y);
        IEnumerator Wish(Action<BinaryWriter> fill) { yield return new WaitForSecondsRealtime(.12f); Tell(a,fill,"ask"); yield return new WaitForSecondsRealtime(.35f); }
        Put(anna,host.land.Rest(middle));
        yield return null;
        yield return Wish(w=>{ w.Write(Settle); w.Write((ushort)3); });
        Building Raise(Buildable rule,string name,Vector3 at)
        {
            var b=(Building)host.GetType().GetMethod("Put",Any,null,new[]{typeof(Buildable),typeof(string),typeof(Vector3),typeof(float),typeof(double),typeof(double),typeof(int),typeof(int),typeof(bool)},null)
            .Invoke(host,new object[]{rule,name,at,0f,host.Seconds,host.Seconds,3,0,false});
            host.GetType().GetMethod("Open",Any).Invoke(host,new object[]{b});
            return b;
        }
        var bench=Raise(host.farm.build.list.First(b=>b.id=="Bench"),"Bench-test",middle+new Vector3(6,0,0));
        yield return null;
        var store=anna.Fighter.Bag;
        store.Add(Item.Wood,40);
        int have=store[Item.Board], board=Recipe(Item.Board,SiteKind.Bench);
        Put(anna,bench.Site.access.position);
        yield return null;
        yield return Wish(w=>{ w.Write(Craft); w.Write((byte)board); w.Write((byte)4); });
        Assert.True(bench.Site.Shop.Busy); Assert.AreEqual(4,bench.Site.Shop.Left);
        yield return Wish(w=>{ w.Write(Craft); w.Write((byte)board); w.Write((byte)0); });
        Assert.LessOrEqual(bench.Site.Shop.Left,1);
        host.Advance(3600*20);
        Assert.Greater(store[Item.Board],have); Assert.False(bench.Site.Shop.Busy);
        // A community of one's own is for the wealthy: the coins alone are not enough.
        var realm=host.farm.realm;
        anna.Bag.Add(Item.Coin,realm.price);
        int coins=anna.Bag[Item.Coin];
        IEnumerator Found() => Wish(w=>{ w.Write((byte)33); w.Write((byte)RealmAct.Found); w.Write("Три Криниці"); w.Write(1); w.Write(0); });
        yield return Found();
        Assert.AreEqual(0,host.Realms.Length,"Nobody follows a hut"); Assert.AreEqual(coins,anna.Bag[Item.Coin]);
        var house=Raise(host.farm.build.list.First(b=>b.id=="House"),"House-test",middle+new Vector3(-8,0,4));
        typeof(Building).GetProperty("Level").SetValue(house,realm.house-1);
        yield return Found();
        Assert.AreEqual(1,host.Realms.Length); Assert.AreEqual(coins-realm.price,anna.Bag[Item.Coin]);
        float before=anna.Fighter.Satiety;
        yield return new WaitForSeconds(2);
        Assert.Less(anna.Fighter.Satiety,before);
        Assert.AreEqual(anna.Fighter.Satiety,host.Describe(anna).own.satiety,2.1f);
    }
}
