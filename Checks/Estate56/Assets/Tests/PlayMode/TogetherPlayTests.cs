using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Conclusion.World;
using NUnit.Framework;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object=UnityEngine.Object;

public class TogetherPlayTests : WirePlay
{
    [Test] public void MissingPauseDoesNotHideTheNextStrike()
    {
        var look=new Look{flags=Look.Swings|Look.Armoured};
        for(int count=1;count<=17;count++)
        {
            look.StrikeNumber=count;
            using var stream=new MemoryStream();
            look.Write(new BinaryWriter(stream));
            Assert.AreEqual(28L,stream.Length);
            stream.Position=0;
            var received=Look.Read(new BinaryReader(stream));
            Assert.True(received.Has(Look.Armoured));
            Assert.AreEqual(count&7,received.StrikeNumber);
            Assert.True(received.StartsStrike(true,(count-1)&7));
            Assert.False(received.StartsStrike(true,count&7));
            Assert.True(received.StartsStrike(false,count&7));
        }
        look.flags=Look.Armoured;
        Assert.False(look.StartsStrike(true,1));
    }

    [UnityTest] public IEnumerator AGuestArrivesWalksAndLeaves()
    {
        int worlds=0, looks=0;
        var g=Guest("anna");
        g.CustomMessagingManager.RegisterNamedMessageHandler("world",(_,_)=>worlds++);
        g.CustomMessagingManager.RegisterNamedMessageHandler("look",(_,_)=>looks++);
        yield return Until(()=>host.Company.Count==1 && looks>5,10);
        Assert.AreEqual(1,worlds,"The whole world comes once");
        Assert.Greater(looks,5);
        var who=host.Company[0].who;
        Assert.AreEqual("anna",host.Company[0].name);
        yield return new WaitForSeconds(.3f);
        Vector3 from=who.position, hero=host.player.transform.position;
        float began=Time.time;
        // Far more than allowed: the length of a wish is cut to one step.
        for(uint n=1;Time.time-began<1;n++) { Walk(g,n,0,-500); yield return null; }
        float gone=Vector3.Distance(from,who.position);
        Assert.Greater(gone,1);
        Assert.Less(gone,host.walk*(Time.time-began)+.6f,"A guest cannot be faster than the host allows");
        Assert.Less(Vector3.Distance(hero,host.player.transform.position),.3f,"The hero is not the guest's");
        g.Shutdown();
        yield return Until(()=>host.Company.Count==0,10);
        Assert.AreEqual(0,host.Company.Count);
        yield return null;
        Assert.False(who);
    }

    [UnityTest] public IEnumerator OnlyNearAnimalsTravelOverTheWire()
    {
        int size=0, near=0, all=0, people=0;
        var g=Guest("maksym");
        g.CustomMessagingManager.RegisterNamedMessageHandler("look",(_,data)=>
        {
            size=data.Length-data.Position;
            var raw=new byte[size];
            data.ReadBytesSafe(ref raw,size);
            using var r=new BinaryReader(new MemoryStream(raw));
            r.ReadDouble(); r.ReadDouble(); r.ReadBytes(5); r.ReadUInt32(); r.ReadBytes(12);
            Assert.True(r.ReadBoolean(),"A few people fit into one letter");
            int seen=r.ReadByte();
            for(int k=0;k<seen;k++) { int i=r.ReadByte(); Beast.Read(r); if(host.wild[i] is Bandit) Look.Read(r); else Look.ReadPlace(r); }
            near=seen; all=host.wild.Length;
            for(int n=r.ReadUInt16();n>0;n--) { r.ReadUInt16(); Look.Read(r); }
            people=0;
            while(r.ReadUInt16()!=ushort.MaxValue) { Look.Read(r); people++; }
        });
        yield return Until(()=>host.Company.Count==1 && all>0,10);
        int Near(Vector3 eye)=>host.wild.Count(p=>p.gameObject.activeSelf && Vector3.Distance(p.transform.position,eye)<Link.Horizon);
        Assert.AreEqual(host.wild.Length,all);
        Assert.AreEqual(Near(host.Company[0].who.position),near,2);
        Assert.Less(near,host.wild.Length-8,"Far animals must stay out of the letter");
        Assert.Less(size,1200,"The letter must fit into one packet");
        Assert.AreEqual(host.family.Length,people,"The people of the yard are near");
        // Whoever walks to a far forest sees who lives there.
        var far=host.wild.Where(p=>p.herd>0).OrderByDescending(p=>p.transform.position.magnitude).First();
        var body=host.Company[0].who.GetComponent<CharacterController>();
        body.enabled=false; body.transform.position=host.land.Rest(far.transform.position)+Vector3.right*30; body.enabled=true;
        near=-1;
        yield return Until(()=>near>=0 && near==Near(body.transform.position),5);
        Assert.AreEqual(Near(body.transform.position),near,2);
        Assert.Greater(near,0);
        Assert.Less(size,1200);
    }

    [UnityTest] public IEnumerator AServerNeedsNoHero()
    {
        Link.Close();
        yield return Until(()=>!GameObject.Find("Link"),5);
        Assert.IsNull(Link.Serve(host,"Хутір","127.0.0.1",Port,2));
        Assert.False(host.Hosted);
        Assert.False(host.player.gameObject.activeSelf);
        Assert.AreEqual(0,Link.Current.People);
        // An empty world waits.
        host.Doze();
        double now=host.Seconds;
        for(int i=0;i<10;i++) yield return null;
        Assert.True(host.Asleep);
        Assert.AreEqual(now,host.Seconds,"Nothing happens while nobody is here");

        string place=null, note=null; int room=0, people=0, first=-1;
        var anna=Guest("anna");
        BinaryReader Read(FastBufferReader r) { var b=new byte[r.Length-r.Position]; r.ReadBytesSafe(ref b,b.Length); return new BinaryReader(new MemoryStream(b)); }
        anna.CustomMessagingManager.RegisterNamedMessageHandler("names",(_,data)=>{ var r=Read(data); place=r.ReadString(); room=r.ReadUInt16(); people=r.ReadUInt16(); first=r.ReadUInt16(); });
        anna.CustomMessagingManager.RegisterNamedMessageHandler("note",(_,data)=>note=Read(data).ReadString());
        yield return Until(()=>people==1,10);
        host.Doze();
        Assert.False(host.Asleep);
        Assert.AreEqual("Хутір",place);
        Assert.AreEqual(2,room);
        Assert.AreEqual(1,first,"There is no player number zero");
        yield return Until(()=>host.Seconds>now+60,5);
        Assert.Greater(host.Seconds,now+60,"The world goes on for a guest");

        var who=host.Company[0].who.GetComponent<Visitor>();
        Assert.Less(Vector3.Distance(who.transform.position,host.Pantry.access.position),6,"Newcomers meet in the yard");
        void Put(Vector3 at) { who.Body.enabled=false; who.transform.position=at+Vector3.up*.05f; who.Body.enabled=true; Physics.SyncTransforms(); }
        Put(host.Pantry.access.position);
        note=null;
        Tell(anna,w=>{ w.Write((byte)0); w.Write(host.Pantry.name); },"ask");
        yield return Until(()=>note!=null,3);
        Assert.AreEqual("Це належить громаді",note);
        note=null;
        Tell(anna,w=>{ w.Write((byte)3); w.Write((ushort)0); },"ask");
        yield return Until(()=>note!=null,3);
        Assert.AreEqual("Гравця немає поруч",note);

        // Defeated on a server: home, a few seconds, and on again.
        host.Harm(who,5000);
        Assert.True(who.Plight.Down);
        // The rules are an asset, other tests need them as they were.
        float alone=host.hunt.aloneSeconds;
        host.hunt.aloneSeconds=0;
        yield return Until(()=>who.Fighter.SickBed,20);
        host.hunt.aloneSeconds=alone;
        Assert.True(who.Fighter.SickBed);
        yield return Until(()=>!who.Fighter.Helpless,10);
        Assert.False(who.Fighter.Helpless);

        var ivan=Guest("ivan");
        yield return Until(()=>host.Company.Count==2,10);
        var third=Guest("petro");
        yield return Until(()=>!third.IsListening,10);
        Assert.AreEqual(2,host.Company.Count);
        Assert.AreEqual("Місць більше немає",third.DisconnectReason);

        anna.Shutdown();
        ivan.Shutdown();
        yield return Until(()=>host.Company.Count==0,10);
        host.Doze();
        Assert.True(host.Asleep);
        Assert.AreEqual(2,host.Capture().guests.Length,"Everybody is remembered");
        Assert.IsNull(host.Capture().Problem());
    }

    [UnityTest] public IEnumerator BrokenAndLateWishesDoNothing()
    {
        var g=Guest("anna");
        yield return Until(()=>host.Company.Count==1 && g.IsConnectedClient,10);
        var who=host.Company[0].who.GetComponent<Visitor>();
        Walk(g,50,0,0);
        yield return Until(()=>who.Heard==50,3);
        var at=who.transform.position;
        Walk(g,51,float.NaN,1);
        Walk(g,49,0,1);
        Tell(g,w=>w.Write((byte)7));
        Tell(g,w=>{ w.Write((byte)8); w.Write(float.NaN); w.Write(1f); w.Write(0f); },"ask");
        LogAssert.Expect(LogType.Warning,new System.Text.RegularExpressions.Regex("Dropped a message"));
        yield return new WaitForSeconds(.6f);
        Assert.AreEqual(50u,who.Heard);
        Assert.Less(Vector3.Distance(at,who.transform.position),.1f);
        Assert.AreEqual(1,host.Company.Count);
    }

    [UnityTest] public IEnumerator FriendsLiftEachOther()
    {
        var g=Guest("anna");
        yield return Until(()=>host.Company.Count==1 && g.IsConnectedClient,10);
        var anna=host.Visitors[0];
        host.hunt=Object.Instantiate(host.hunt);
        foreach(var r in host.family) r.Agent.enabled=false;
        var at=new Vector3(3,0,-5);
        host.Place(at);
        Put(anna,at+Vector3.right*1.4f);
        yield return null;
        // The guest lifts the host. Nobody loses while somebody still stands.
        host.Harm(1000,null);
        yield return new WaitForSeconds(host.hunt.defeat.hopeless+.5f);
        Assert.True(host.Downed);
        Assert.False(host.Fainting);
        Use(g,"Player 0");
        yield return Until(()=>!host.Downed,host.hunt.reviveSeconds+3);
        Assert.False(host.Helpless);
        Assert.AreEqual(0,host.Defeats);
        // The host lifts the guest.
        host.Harm(anna,1000);
        Assert.True(anna.Plight.Down);
        yield return new WaitForSeconds(.3f);
        var lay=anna.transform.position;
        for(uint n=1;n<20;n++) { Walk(g,n,1,0,true); yield return null; }
        Assert.Less(Vector3.Distance(lay,anna.transform.position),.1f,"The wounded do not walk");
        Assert.AreSame(anna.transform,host.Nearby());
        host.Interact(HamletServer.Owner,anna.transform);
        yield return Until(()=>!anna.Plight.Down,host.hunt.reviveSeconds+3);
        Assert.False(anna.Plight.Down);
        Assert.AreEqual(host.hunt.reviveHealth,anna.Health,1);
        // Both fall: both wake up, each with a bundle of their own.
        int mine=host.Bag[Item.Coin], hers=anna.Has(Item.Coin);
        host.Harm(anna,1000);
        host.hunt.graceSeconds=0;
        host.Harm(1000,null);
        yield return Until(()=>host.Defeats==1 && !host.Helpless,20);
        Assert.AreEqual(1,host.Defeats);
        Assert.False(anna.Plight.Down);
        Assert.AreEqual(2,host.Packs.Count);
        Assert.AreEqual(0,anna.Has(Item.Coin));
        var pack=host.Packs.Find(b=>b.Owner==anna.Key);
        Assert.AreEqual(hers,pack.Goods[Item.Coin]);
        Assert.AreEqual(mine,host.Packs.Find(b=>b.Owner==HamletServer.Owner).Goods[Item.Coin]);
        Assert.That(JsonUtility.ToJson(host.Survey()),Does.Not.Contain(anna.Key),"Nobody learns the keys of others");
        Put(anna,pack.transform.position+Vector3.right*.8f);
        yield return null;
        Use(g,host.Packs.Find(b=>b.Owner==HamletServer.Owner).name);
        yield return new WaitForSeconds(.3f);
        Assert.AreEqual(0,anna.Has(Item.Coin),"The host's things are the host's");
        Use(g,pack.name);
        yield return Until(()=>anna.Has(Item.Coin)==hers,3);
        Assert.AreEqual(hers,anna.Has(Item.Coin));
        Assert.AreEqual(1,host.Packs.Count);
    }

    static void Order(NetworkManager who,byte what,bool? on=null) => Tell(who,w=>{ w.Write(what); if(on.HasValue) w.Write(on.Value); },"ask");
    static void Hold(NetworkManager who,Item i) => Tell(who,w=>{ w.Write((byte)2); w.Write((byte)i); },"ask");
    static void Loose(NetworkManager who,Vector3 way) => Tell(who,w=>{ w.Write((byte)8); w.Write(way.x); w.Write(way.y); w.Write(way.z); },"ask");
    static Vector3 Clear(Prey p,float far)
    {
        for(int i=0;i<24;i++)
        {
            var at=p.transform.position+Quaternion.Euler(0,i*15,0)*Vector3.forward*far;
            if(!Physics.CheckSphere(at+Vector3.up,.6f) && HamletServer.Sees(at+Vector3.up*1.45f,p)) return at;
        }
        Assert.Fail("No clear spot");
        return default;
    }

    [UnityTest] public IEnumerator AGuestHuntsWithBowAndAxe()
    {
        var g=Guest("anna");
        int arrows=0;
        yield return Until(()=>host.Company.Count==1 && g.IsConnectedClient,10);
        g.CustomMessagingManager.RegisterNamedMessageHandler("arrow",(_,_)=>arrows++);
        var anna=host.Visitors[0];
        host.hunt=Object.Instantiate(host.hunt);
        host.luck=()=>0;
        foreach(var r in host.family) r.Agent.enabled=false;
        var boar=Array.Find(host.wild,p=>!p.wolf && !p.bear && p is not Bandit);
        Put(anna,Clear(boar,7));
        Order(g,7,true);
        yield return new WaitForSeconds(.3f);
        Assert.False(anna.Fighter.Drawing,"No bow, no shot");
        anna.Bag.Add(Item.Bow,1);
        anna.Bag.Add(Item.Arrow,5);
        Hold(g,Item.Bow);
        Order(g,7,true);
        yield return Until(()=>anna.Fighter.Drawing,3);
        Loose(g,boar.Heart-anna.Fighter.Place-Vector3.up*1.45f);
        yield return new WaitForSeconds(.2f);
        Assert.AreEqual(0,anna.Fighter.Shots,"Released too early");
        Order(g,7,true);
        yield return new WaitForSeconds(host.hunt.draw+.2f);
        boar.Agent.isStopped=true;
        Loose(g,boar.Heart-anna.Fighter.Place-Vector3.up*1.45f);
        yield return Until(()=>boar.Hits>0,3);
        Assert.AreEqual(1,anna.Fighter.Shots);
        Assert.AreEqual(4,anna.Has(Item.Arrow));
        Assert.AreEqual(76,boar.Health,.01f);
        Assert.AreEqual(1,arrows,"Everybody sees the arrow");
        Assert.Greater(anna.Skills.xp[(int)Skill.Shooting],0,"The skill is the guest's");
        Assert.AreEqual(0,host.PracticeOf(null,Skill.Shooting));
        // With the axe, at arm's length.
        Hold(g,Item.Axe);
        float health=boar.Health;
        for(int i=0;i<4 && boar.Health==health;i++)
        {
            anna.Fighter.graceUntil=Time.time+5;
            Put(anna,boar.transform.position+boar.transform.forward*1.2f);
            anna.transform.forward=-boar.transform.forward;
            Order(g,9);
            for(float end=Time.time+1.4f;Time.time<end && boar.Health==health;)
            {
                anna.transform.forward=HamletServer.Flatten(boar.transform.position-anna.transform.position);
                if(Vector3.Distance(anna.transform.position,boar.transform.position)>2) Put(anna,boar.transform.position-boar.transform.forward*1.2f);
                yield return null;
            }
        }
        Assert.Less(boar.Health,health);
        // The spoils belong to whoever takes them.
        boar.Wound(1000,anna.Fighter);
        int food=anna.Has(Item.Food);
        yield return null;
        Put(anna,boar.transform.position+Vector3.right*.8f);
        yield return null;
        Use(g,"wild "+Array.IndexOf(host.wild,boar));
        yield return Until(()=>anna.Has(Item.Food)>food,3);
        Assert.AreEqual(food+boar.Kind.amount,anna.Has(Item.Food));
        // Food in the hand heals, armour saves.
        host.Harm(anna,30);
        Hold(g,Item.Food);
        Order(g,10);
        yield return Until(()=>anna.Has(Item.Food)<food+boar.Kind.amount,3);
        Assert.AreEqual(90,anna.Health,1);
        anna.Bag.Add(Item.Armour,1);
        Order(g,11,true);
        yield return Until(()=>anna.Fighter.Armoured,3);
        host.Harm(anna,50);
        Assert.AreEqual(50,anna.Health,1);
        // All of it waits in the file of the host.
        g.Shutdown();
        yield return Until(()=>host.Visitors.Count==0,5);
        g=Guest("anna");
        yield return Until(()=>host.Visitors.Count==1,10);
        Assert.True(host.Visitors[0].Fighter.Armoured);
        Assert.Less(host.Visitors[0].Fighter.ArmourLeft,1);
    }

    [UnityTest] public IEnumerator DangerComesToAnyPlayer()
    {
        var g=Guest("anna");
        yield return Until(()=>host.Company.Count==1 && g.IsConnectedClient,10);
        var anna=host.Visitors[0];
        host.hunt=Object.Instantiate(host.hunt);
        foreach(var r in host.family) r.Agent.enabled=false;
        // The hero is safe in the yard, the guest is not.
        var wolf=Array.Find(host.wild,p=>p.wolf);
        anna.Fighter.graceUntil=0;
        Put(anna,Clear(wolf,3));
        yield return Until(()=>anna.Fighter.Harmed>0,12);
        Assert.Greater(anna.Fighter.Harmed,0,wolf.Mood.ToString());
        Assert.AreEqual(0,host.Harmed);
        foreach(var p in host.wild) if(p is not Bandit) p.Wound(1000,false);
        // A robber fights the guest who stands in his way.
        anna.Fighter.Health=100;
        host.Place(new Vector3(18,0,-8));
        host.luck=()=>.3;
        Put(anna,host.Pantry.access.position);
        Assert.True(host.StartRaid(1,0));
        int before=anna.Fighter.Harmed;
        yield return Until(()=>anna.Fighter.Harmed>before,40);
        Assert.Greater(anna.Fighter.Harmed,before);
        // Alone and fallen: a few seconds, then home, without the things.
        host.hunt.aloneSeconds=2;
        host.Harm(anna,1000);
        Assert.True(anna.Plight.Down);
        yield return Until(()=>anna.Fighter.Veil>=1,8);
        yield return null;
        Assert.False(anna.Plight.Down);
        Assert.False(host.Fainting,"The hero still stands");
        Assert.NotNull(anna.Fighter.SickBed);
        Assert.AreEqual(1,host.Packs.Count);
        Assert.AreEqual(0,anna.Has(Item.Axe));
        yield return Until(()=>!anna.Fighter.Helpless,8);
        Assert.False(anna.Fighter.Helpless);
        Assert.IsNull(anna.Fighter.SickBed);
    }

    [UnityTest] public IEnumerator AGuestWorksForHisOwnBackpack()
    {
        NetworkManager a=Guest("anna"), b=Guest("borys");
        yield return Until(()=>host.Company.Count==2 && a.IsConnectedClient && b.IsConnectedClient,10);
        var anna=host.Visitors.Find(v=>v.Id=="anna");
        var borys=host.Visitors.Find(v=>v.Id=="borys");
        Assert.AreEqual(host.farm.coins,anna.Has(Item.Coin));
        var tree=Tree();
        Use(a,tree.name);
        yield return new WaitForSeconds(.3f);
        Assert.IsNull(anna.Work,"Too far away");
        Use(a,host.Pantry.name);
        Put(anna,host.Pantry.access.position);
        yield return null;
        Use(a,host.Pantry.name);
        yield return new WaitForSeconds(.3f);
        Assert.IsNull(anna.Work,"The pantry is the host's");
        foreach(var r in host.family) Assert.AreNotSame(tree,r.ActiveSite);
        Put(anna,tree.access.position);
        Put(borys,tree.access.position+Vector3.forward*.7f);
        yield return null;
        Use(a,tree.name);
        yield return Until(()=>anna.Work,3);
        Assert.AreSame(tree,anna.Work);
        Use(b,tree.name);
        yield return new WaitForSeconds(.3f);
        Assert.IsNull(borys.Work,"One tree, one axe");
        int units=tree.units, mine=host.Bag[Item.Wood];
        host.Advance(.6*3600/(host.farm.workPace*host.farm.handPace));
        int cut=anna.Has(Item.Wood);
        Assert.Greater(cut,0);
        Assert.AreEqual(units-cut,tree.units,"Nothing appears from nowhere");
        Assert.AreEqual(mine,host.Bag[Item.Wood]);
        Put(anna,tree.access.position+Vector3.right*6);
        host.Advance(120);
        Assert.IsNull(anna.Work,"Walking away ends the work");
        Assert.IsNull(tree.Occupant);
    }

    [UnityTest] public IEnumerator OneSaleIsOneSaleAndThingsWaitForTheirOwner()
    {
        var g=Guest("anna");
        yield return Until(()=>host.Company.Count==1 && g.IsConnectedClient,10);
        var v=host.Visitors[0];
        v.Bag.Add(Item.Wood,6);
        int wood=Array.FindIndex(host.marketConfig.goods,x=>x.item==Item.Wood), before=host.Market.Goods[Item.Wood], cash=host.Market.Cash, own=host.Bag[Item.Coin], practice=host.Market.Experience;
        Sell(g,wood,2,host.Market.Revision);
        yield return new WaitForSeconds(.3f);
        Assert.AreEqual(6,v.Has(Item.Wood),"Not at the stall");
        Put(v,host.trader.access.position);
        yield return null;
        int sum=host.Market.Quote(wood,false,2,v.Trade), revision=host.Market.Revision;
        // The same letter three times.
        for(int i=0;i<3;i++) Sell(g,wood,2,revision);
        yield return Until(()=>v.Has(Item.Wood)<6,3);
        yield return new WaitForSeconds(.3f);
        Assert.AreEqual(4,v.Has(Item.Wood));
        Assert.AreEqual(host.farm.coins+sum,v.Has(Item.Coin));
        Assert.AreEqual(before+2,host.Market.Goods[Item.Wood]);
        Assert.AreEqual(cash-sum,host.Market.Cash);
        Assert.AreEqual(own,host.Bag[Item.Coin]);
        Assert.AreEqual(practice,host.Market.Experience,"The guest learns, not the host");
        Sell(g,250,1,host.Market.Revision);
        Sell(g,wood,-5,host.Market.Revision);
        Sell(g,wood,5,host.Market.Revision);
        yield return new WaitForSeconds(.3f);
        Assert.AreEqual(4,v.Has(Item.Wood));

        var card=host.Postcard();
        Assert.IsNull(card.Problem());
        Assert.IsEmpty(card.guests);
        Assert.IsEmpty(card.store);
        Assert.IsEmpty(card.bag);
        g.Shutdown();
        yield return Until(()=>host.Company.Count==0,10);
        var kept=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(host.Capture()));
        Assert.IsNull(kept.Problem());
        Assert.AreEqual(1,kept.guests.Length);
        Assert.AreEqual(4,Array.Find(kept.guests[0].bag,x=>x.item=="Wood").n);
        Guest("anna");
        yield return Until(()=>host.Company.Count==1,10);
        v=host.Visitors[0];
        Assert.AreEqual(4,v.Has(Item.Wood));
        Assert.AreEqual(host.farm.coins+sum,v.Has(Item.Coin));
        Assert.AreEqual(1,host.Capture().guests.Length,"Never twice");
    }

    static void Ask(NetworkManager who,byte what,params int[] more) => Tell(who,w=>
    {
        w.Write(what);
        if(what==3) w.Write((ushort)more[0]);
        if(what==4) w.Write((byte)more[0]);
        if(what==4) w.Write(more[1]);
        if(what==5) w.Write(more[0]);
    },"ask");

    [UnityTest] public IEnumerator WorkComesBeforeAnExchangeWithANeighbour()
    {
        Guest("anna");
        yield return Until(()=>host.Company.Count==1,10);
        var v=host.Visitors[0];
        var tree=host.sites.First(s=>s.kind==SiteKind.Timber && s.units>0);
        var body=host.player;
        body.enabled=false; body.transform.position=tree.access.position; body.enabled=true;
        foreach(var way in new[]{Vector3.right,Vector3.left,Vector3.forward,Vector3.back})
        {
            Put(v,tree.access.position+way*.8f);
            Physics.SyncTransforms();
            Assert.AreEqual(tree.transform,host.Nearby(),"The tree, not the neighbour");
        }
        // Far from any work the neighbour is the one who is meant.
        var open=host.player.transform.position;
        foreach(var lot in host.land.lots)
        {
            open=host.land.Rest(new Vector3(lot.at.x,0,lot.at.y));
            if(host.sites.All(s=>Vector3.Distance(s.access.position,open)>6)) break;
        }
        body.enabled=false; body.transform.position=open; body.enabled=true;
        Put(v,open+Vector3.right*2);
        Physics.SyncTransforms();
        Assert.AreEqual(v.transform,host.Nearby(),"Two steps away in the open");
    }

    [UnityTest] public IEnumerator PlayersExchangeAllOrNothing()
    {
        const string me=HamletServer.Owner;
        var g=Guest("anna");
        yield return Until(()=>host.Company.Count==1 && g.IsConnectedClient,10);
        var v=host.Visitors[0];
        var wait=new WaitForSeconds(.25f);
        int hers=v.Has(Item.Coin), mine=host.Bag[Item.Coin];
        host.Bag.Add(Item.Wood,5);
        int wood=host.Bag[Item.Wood];
        Put(v,host.player.transform.position+Vector3.right*1.2f);
        yield return null;
        Assert.IsNull(host.DealWith(me,v.transform));
        Assert.AreEqual("anna",host.Dealing.with);
        var hud=host.player.GetComponent<PlayerView>().hud;
        hud.Toggle(GameHud.Panel.Deal);
        yield return null; yield return null;
        Assert.AreEqual(GameHud.Panel.Deal,hud.Shown);
        Assert.Greater(hud.Document.rootVisualElement.Q(className:"page").childCount,0);
        Assert.IsNull(host.DealOffer(me,Item.Wood,3));
        Ask(g,4,(int)Item.Coin,8);
        yield return wait;
        int first=host.Dealing.revision;
        Ask(g,5,first);
        yield return wait;
        Assert.False(host.Dealing.theirs,"She has not looked at it yet");
        Ask(g,3,0);
        Ask(g,5,first);
        yield return wait;
        Assert.True(host.Dealing.theirs);
        // A changed offer needs a new agreement, an old one is worth nothing.
        Assert.IsNull(host.DealOffer(me,Item.Wood,1));
        Assert.False(host.Dealing.theirs);
        Ask(g,5,first);
        yield return wait;
        Assert.False(host.Dealing.theirs);
        Assert.IsNotNull(host.DealAgree(me,first));
        Assert.IsNull(host.DealAgree(me,host.Dealing.revision));
        Assert.AreEqual(wood,host.Bag[Item.Wood],"Not before both agree");
        int now=host.Dealing.revision;
        Ask(g,5,now);
        Ask(g,5,now);
        yield return wait;
        Assert.AreEqual(0,host.Dealing.revision,"Done");
        Assert.False(hud.Busy,"The window closes with the exchange");
        Assert.AreEqual((wood-1,mine+8),(host.Bag[Item.Wood],host.Bag[Item.Coin]));
        Assert.AreEqual((1,hers-8),(v.Has(Item.Wood),v.Has(Item.Coin)));

        // What was spent in the meantime cannot be given.
        Assert.IsNull(host.DealWith(me,v.transform));
        Ask(g,3,0);
        Ask(g,4,(int)Item.Coin,9999);
        yield return wait;
        Assert.AreEqual(hers-8,(int)host.Dealing.get[0].n,"No more than she has");
        now=host.Dealing.revision;
        Ask(g,5,now);
        yield return wait;
        v.Bag.Take(Item.Coin,5);
        host.DealAgree(me,now);
        Assert.AreEqual(mine+8,host.Bag[Item.Coin]);
        Assert.AreEqual(hers-13,v.Has(Item.Coin));
        Assert.False(host.Dealing.mine);
        Put(v,host.player.transform.position+Vector3.right*8);
        yield return wait;
        Assert.AreEqual(0,host.Dealing.revision,"Walked away");
        Assert.IsNotNull(host.DealWith(me,v.transform));
    }

    [UnityTest] public IEnumerator EightPlayersAtMostAndEachOnlyOnce()
    {
        foreach(var id in new[]{"anna","borys","vira","hryts","dana","omelko","zoya"}) Guest(id);
        yield return Until(()=>host.Company.Count==7,30);
        Assert.AreEqual(7,host.Company.Count);
        for(int i=0;i<7;i++) for(int j=i+1;j<7;j++) Assert.Greater(Vector3.Distance(host.Company[i].who.position,host.Company[j].who.position),1.4f,"Room to walk between them");
        string full=null;
        var fifth=Guest("danylo");
        fifth.OnClientDisconnectCallback+=_=>full=fifth.DisconnectReason;
        yield return Until(()=>full!=null,10);
        StringAssert.Contains("Місць більше немає",full);
        guests[0].Shutdown();
        yield return Until(()=>host.Company.Count==6,10);
        string twice=null, old=null;
        var copy=Guest("borys");
        copy.OnClientDisconnectCallback+=_=>twice=copy.DisconnectReason;
        yield return Until(()=>twice!=null,10);
        StringAssert.Contains("Цей гравець уже тут",twice);
        var last=Guest("danylo",Link.Protocol+1);
        last.OnClientDisconnectCallback+=_=>old=last.DisconnectReason;
        yield return Until(()=>old!=null,10);
        StringAssert.Contains("різні версії",old);
        Assert.AreEqual(6,host.Company.Count);
    }

    [UnityTest] public IEnumerator WhoeverComesBackStandsWhereHeLeft()
    {
        var g=Guest("anna");
        yield return Until(()=>host.Company.Count==1 && g.IsConnectedClient,10);
        float began=Time.time;
        for(uint n=1;Time.time-began<1.2f;n++) { Walk(g,n,0,-1); yield return null; }
        yield return new WaitForSeconds(.7f);
        var left=host.Company[0].who.position;
        int look=host.Company[0].who.GetComponent<Visitor>().Look;
        g.Shutdown();
        yield return Until(()=>host.Company.Count==0,10);
        // Somebody else takes the seat meanwhile.
        Guest("ivan");
        yield return Until(()=>host.Company.Count==1,10);
        Assert.AreNotEqual(look,host.Company[0].who.GetComponent<Visitor>().Look,"Two people do not look the same");
        Guest("anna");
        yield return Until(()=>host.Company.Count==2,10);
        Assert.AreEqual(2,host.Company.Count,"One figure of each");
        var again=host.Company.Find(c=>c.name=="anna").who;
        Assert.Less(Vector3.Distance(left,again.position),.5f);
        Assert.AreEqual(look,again.GetComponent<Visitor>().Look,"The same person as before");
    }

    [Test] public void ALookSurvivesTheWire()
    {
        var l=new Look{at=new Vector3(1.5f,.2f,-30),turn=271,speed=4.2f,hop=.5f,pull=1,Way=new Vector3(1,.3f,-2).normalized,motion=(byte)VillagerPose.Motion.Chop,tool=1,item=(byte)Item.Bow,flags=Look.Aims,shots=9,hurts=2};
        var s=new MemoryStream();
        l.Write(new BinaryWriter(s));
        s.Position=0;
        var r=Look.Read(new BinaryReader(s));
        Assert.AreEqual(l.at,r.at);
        Assert.AreEqual(271,r.turn,.1f);
        Assert.AreEqual(4.2f,r.speed,.05f);
        Assert.Less(Vector3.Angle(l.Way,r.Way),1.5f);
        Assert.AreEqual((l.motion,l.tool,l.item,l.flags,l.shots,l.hurts),(r.motion,r.tool,r.item,r.flags,r.shots,r.hurts));
        var bad=s.ToArray();
        bad[^7]=200; // The tool: two bytes of the horse came before the item in protocol 59.
        Assert.Throws<InvalidDataException>(()=>Look.Read(new BinaryReader(new MemoryStream(bad))));
    }
}
