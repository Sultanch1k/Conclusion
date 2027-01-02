#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Conclusion.AI;
using Conclusion.World;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

// The two relatives of every player: they live on his land, work for his chest and listen only to him.
public class Kindred48Tests : Wire48Base
{
    const byte Settle=12, Ordering=17, Talking=18, Giving=19, Attending=20;
    string note, news;

    void Listen(NetworkManager g)
    {
        g.CustomMessagingManager.RegisterNamedMessageHandler("note",(_,data)=>
        {
            var b=new byte[data.Length-data.Position];
            data.ReadBytesSafe(ref b,b.Length);
            var word=new BinaryReader(new MemoryStream(b)).ReadString(); if(!word.StartsWith("Ваш перший кінь") && !word.StartsWith("Зроблено") && !word.StartsWith("Готово") && !word.StartsWith("Нове доручення")) note=word;
        });
        g.CustomMessagingManager.RegisterNamedMessageHandler("kin",(_,data)=>news="came");
    }
    IEnumerator Wish(NetworkManager g,Action<BinaryWriter> fill)
    {
        yield return new WaitForSecondsRealtime(.12f);
        note=null;
        Tell(g,fill,"ask");
        yield return Until(()=>note!=null,.6f);
    }
    IEnumerator Ask(NetworkManager g,Relative r,string key) => Wish(g,w=>{ w.Write(Ordering); w.Write(r.id); w.Write(key); });

    Visitor Man(string id)=>host.Visitors.Find(v=>v.Id==id);
    Vector3 Middle(int lot)=>host.land.Rest(new Vector3(host.land.lots[lot].at.x,0,host.land.lots[lot].at.y));
    Relative[] Of(int lot)=>host.family.Where(r=>r.Lot==lot).ToArray();
    Act? Now(Relative r)=>r.Brain.Orders.Get(Kind.Situational)?.Target.Action;

    // One player with a homestead on this lot.
    IEnumerator Home(NetworkManager g,string id,int lot)
    {
        yield return Until(()=>Man(id) && g.IsConnectedClient,10);
        Listen(g);
        Put(Man(id),Middle(lot));
        yield return null;
        yield return Wish(g,w=>{ w.Write(Settle); w.Write((ushort)lot); });
        Assert.AreEqual(2,Of(lot).Length,note);
        // Where they stand is not the matter of most tests.
        yield return null;
    }

    [UnityTest] public IEnumerator TwoRelativesComeWithEverySettler()
    {
        NetworkManager a=Guest("anna",side:Side.Crown), b=Guest("borys",side:host.land.lots[5].side);
        var before=host.Household;
        yield return Home(a,"anna",0);
        yield return Home(b,"borys",5);
        Assert.AreEqual(6,host.family.Length);
        Assert.AreEqual(6,host.family.Select(r=>r.Name).Distinct().Count(),"Everybody has a name of his own");
        Assert.AreEqual(6,host.family.Select(r=>r.id).Distinct().Count());
        foreach(int lot in new[]{0,5})
        {
            var kin=Of(lot);
            Assert.AreEqual(1,kin.Count(r=>r.feminine));
            foreach(var r in kin)
            {
                Assert.True(r.Agent.isOnNavMesh,r.Name);
                Assert.True(host.land.lots[lot].Holds(r.transform.position,-3),r.Name+" "+r.transform.position);
                Assert.IsNotNull(r.Brain);
                var game=host.Game(r);
                Assert.IsNotNull(game,"Something to hunt near the new home");
                Assert.Less(host.FromHome(r,game),host.hunt.herds.reach);
            }
            var beds=host.sites.Where(s=>s.kind==SiteKind.Bed && s.Lot==lot).ToArray();
            Assert.AreEqual(2,beds.Length,"A bed for each");
            var chest=host.Hearth(lot);
            Assert.AreEqual(lot,chest.Lot);
            var path=new UnityEngine.AI.NavMeshPath();
            foreach(var bed in beds)
            {
                Assert.True(host.land.lots[lot].Holds(bed.transform.position));
                Assert.True(kin[0].Agent.CalculatePath(bed.access.position,path) && path.status==UnityEngine.AI.NavMeshPathStatus.PathComplete,"A way to the bed");
                Assert.True(kin[0].Agent.CalculatePath(chest.access.position,path) && path.status==UnityEngine.AI.NavMeshPathStatus.PathComplete,"A way to the chest");
            }
        }
        // The people of the old yard stay the family of the host alone.
        Assert.AreEqual(2,host.Household.Length);
        Assert.AreSame(before,host.Household,"Newcomers elsewhere do not disturb the family in a talk");
        Assert.True(host.Household.All(r=>r.Lot<0));
        // Everybody is told who lives where, nobody is told how others feel or whose key it is.
        var seen=host.Survey();
        Assert.AreEqual(4,seen.kin.Length);
        Assert.That(JsonUtility.ToJson(seen),Does.Not.Contain("guest-"));
        Assert.IsEmpty(host.Postcard().family);
        yield return Until(()=>news!=null,2);
        Assert.IsNotNull(news,"The head of the family hears how they are");
        var mine=host.News(Man("anna"));
        CollectionAssert.AreEquivalent(Of(0).Select(r=>r.id),mine.list.Select(n=>n.who.id));
        Assert.IsNull(host.Capture().Problem());
    }

    [UnityTest,Repeat(3)] public IEnumerator TheyListenOnlyToTheirOwnHead()
    {
        NetworkManager a=Guest("anna",side:Side.Crown), b=Guest("borys",side:Side.Crown);
        yield return Home(a,"anna",1);
        yield return Home(b,"borys",2);
        var r=Of(1)[0];
        yield return Ask(b,r,"Follow");
        Assert.AreEqual("Це не ваша родина",note);
        Assert.AreNotEqual(Act.Escort,Now(r));
        yield return Ask(a,host.family[0],"Follow");
        Assert.AreEqual("Це не ваша родина",note);
        Assert.IsNull(Now(host.family[0]));
        Assert.False(host.Command(HamletServer.Owner,r,"Follow"),"The host is no master there either");
        Put(Man("anna"),r.transform.position+Vector3.right*3);
        yield return null;
        yield return Ask(a,r,"Follow");
        Assert.IsNull(note,note);
        Assert.AreEqual(Act.Escort,Now(r));
        // She really goes after him.
        var far=Middle(1)+Vector3.back*9;
        Put(Man("anna"),far);
        yield return Until(()=>Vector3.Distance(r.transform.position,far)<4.5f,20);
        Assert.Less(Vector3.Distance(r.transform.position,far),4.5f);
        // From another village nobody hears him.
        Put(Man("anna"),host.trader.access.position);
        yield return null;
        yield return Ask(a,r,nameof(SiteKind.Timber));
        Assert.That(note,Does.Contain("не чує"));
        Put(Man("anna"),r.transform.position+Vector3.right*2);
        yield return null;
        yield return Ask(a,r,nameof(SiteKind.Timber));
        Assert.IsNull(note,note);
        Assert.AreEqual(SiteKind.Timber,r.job);
        Assert.IsNull(Now(r));
        // Nonsense does no harm.
        foreach(var key in new[]{"","Reap","Sow99","Reap-1","Merchant","Order","2147483648"}) yield return Ask(a,r,key);
        yield return Wish(a,w=>{ w.Write(Ordering); w.Write("nobody"); w.Write("Follow"); });
        Assert.AreEqual(SiteKind.Timber,r.job);
        // When the player leaves, nobody waits for him in the field, but the work goes on.
        yield return Ask(a,r,"Guard");
        Assert.AreEqual(Act.Guard,Now(r));
        a.Shutdown();
        yield return Until(()=>host.Company.Count==1,10);
        Assert.IsNull(Now(r));
        Assert.IsNotNull(r.Brain.Orders.Get(Kind.Permanent));
    }

    float food, rest;
    bool changed;
    // How the next relatives arrive. The numbers live in an asset, so they are put back.
    void Arrive(float satiety,float energy)
    {
        var h=host.farm.home;
        if(!changed) { changed=true; food=h.food; rest=h.rest; }
        h.food=satiety;
        h.rest=energy;
    }

    [UnityTest] public IEnumerator TheyWorkEatAndSleepAtHome()
    {
        Arrive(20,60);
        var a=Guest("anna",side:host.land.lots[6].side);
        yield return Home(a,"anna",6);
        var home=host.EstateOf(Man("anna"));
        var man=Of(6).Single(r=>!r.feminine);
        // The people of the old yard would eat too, so that every portion taken there is a mistake.
        foreach(var r in host.Household) for(int i=0;i<3;i++) host.Needs.ConsumeFood(r.State);
        int hosts=host.Pantry.units;
        // Hungry after the journey: first to the chest of the family.
        yield return Until(()=>Of(6).All(r=>r.State.Satiety>55),100);
        foreach(var r in Of(6)) Assert.Greater(r.State.Satiety,55,r.Name+" "+r.Problem+" "+r.Brain.Current);
        // Since build 45 they cook for themselves, so the chest may even grow.
        Assert.GreaterOrEqual(host.Pantry.units,hosts,"Nobody eats from the pantry of the host");

        // The forest is farther than the yard of the host, and they still find it.
        yield return Until(()=>man.State.ActivityMode==NPCActivityMode.Working && man.ActiveSite && man.ActiveSite.kind==SiteKind.Timber,80);
        Assert.True(man.ActiveSite && man.ActiveSite.kind==SiteKind.Timber,man.Problem+" "+man.Brain.Current+" "+man.transform.position);
        int wood=home.Store[Item.Wood], before=host.Store[Item.Wood]-host.family[1].Collected;
        for(int i=0;i<60 && home.Store[Item.Wood]==wood;i++) { host.Advance(60); yield return null; }
        Assert.Greater(home.Store[Item.Wood],wood,"Into the chest of the family");
        Assert.AreEqual(before,host.Store[Item.Wood]-host.family[1].Collected,"Only his own Ostap cuts wood for the host");
        Assert.Greater(man.Collected,0);

        // Tired: to a bed of their own.
        Put(Man("anna"),man.transform.position+Vector3.right*2);
        yield return null;
        yield return Ask(a,man,"Sleep");
        Assert.IsNull(note,note);
        yield return Until(()=>man.State.ActivityMode==NPCActivityMode.Sleeping,80);
        Assert.AreEqual(NPCActivityMode.Sleeping,man.State.ActivityMode,man.Problem);
        Assert.AreEqual(6,man.ActiveSite?man.ActiveSite.Lot:host.sites.First(s=>s.Occupant==man.id).Lot);
        // The host's own people have not touched anything here.
        Assert.False(host.sites.Any(s=>s.Lot==6 && s.Occupant!=null && host.family.Any(r=>r.id==s.Occupant && r.Lot!=6)));
    }

    [UnityTest] public IEnumerator TheySowAndReapTheFieldOfTheHomestead()
    {
        var a=Guest("anna",side:Side.Crown);
        yield return Home(a,"anna",3);
        var home=host.EstateOf(Man("anna"));
        var r=Of(3)[1];
        yield return Ask(a,r,"Sow0");
        Assert.IsNotNull(note,"There is no field yet");
        float angle=host.land.lots[3].turn; var rot=Quaternion.Euler(0,angle,0); var where=host.land.Rest(Middle(3)+rot*new Vector3(7,0,-4));
        Put(Man("anna"),where+rot*Vector3.back*5.5f);
        Man("anna").Bag.Add(Item.Wood,20);
        yield return null;
        yield return Wish(a,w=>{ w.Write((byte)15); w.Write("Field"); w.Write(where.x); w.Write(where.y); w.Write(where.z); w.Write(angle); });
        Assert.That(note,Does.Contain("Усе на місці"));
        var field=host.Buildings.Last(b=>b.Lot==3 && b.Rule.id=="Field");
        for(int i=0;i<300 && !field.Ready;i++) host.Advance(600);
        Assert.AreEqual(1,host.FieldsOf(3).Length);
        // Building took game hours, so they may be hungry or asleep. This is about the field.
        for(int i=0;i<3;i++) host.Needs.ConsumeFood(r.State);
        int seeds=home.Store[Item.Seeds], grain=home.Store[Item.Grain];
        // Nobody walks while the hours are counted, so the earth is still bare.
        Assert.AreEqual(Phase.Empty,field.Site.Plot.Stage);
        yield return Ask(a,r,"Sow0");
        Assert.IsNull(note,note);
        yield return Until(()=>field.Site.Plot.Stage is Phase.Growing or Phase.Ready,60);
        Assert.AreEqual(seeds-host.farm.seedCost,home.Store[Item.Seeds],"Seeds of the family");
        Assert.That(field.Site.Plot.Stage,Is.EqualTo(Phase.Growing).Or.EqualTo(Phase.Ready),r.Problem+" "+r.Brain.Current);
        for(int i=0;i<1000 && field.Site.Plot.Stage!=Phase.Ready;i++) host.Advance(600);
        for(int i=0;i<3;i++) host.Needs.ConsumeFood(r.State);
        yield return Ask(a,r,"Reap0");
        Assert.IsNull(note,note);
        yield return Until(()=>home.Store[Item.Grain]>grain,60);
        Assert.Greater(home.Store[Item.Grain],grain,"Corn for the family: "+r.Problem+" "+r.Brain.Current);
        // The yard of the host lives its own life, but never from this field.
        Assert.False(host.sites.Any(s=>s.Lot==3 && s.Occupant!=null && host.family.Any(x=>x.id==s.Occupant && x.Lot!=3)));
    }

    [UnityTest] public IEnumerator WordsAndGiftsReachThem()
    {
        NetworkManager a=Guest("anna",side:Side.Crown), b=Guest("borys",side:Side.Crown);
        yield return Home(a,"anna",3);
        yield return Home(b,"borys",4);
        var r=Of(3)[1];
        Visitor anna=Man("anna"), borys=Man("borys");
        yield return Ask(a,r,"Guard");
        Put(anna,r.transform.position+Vector3.right*2);
        Put(borys,r.transform.position+Vector3.left*2);
        yield return null;
        yield return Wish(b,w=>{ w.Write(Attending); w.Write(r.id); w.Write(true); });
        Assert.False(r.Listening);
        yield return Wish(a,w=>{ w.Write(Attending); w.Write(r.id); w.Write(true); });
        Assert.True(r.Listening);
        double before=r.LastTalk;
        float social=r.State.SocialNeed;
        yield return Wish(b,w=>{ w.Write(Talking); w.Write(r.id); w.Write((byte)Topic.Praise); });
        Assert.AreEqual(before,r.LastTalk,"A stranger's praise is only noise");
        yield return Wish(a,w=>{ w.Write(Talking); w.Write(r.id); w.Write((byte)250); });
        Assert.AreEqual(before,r.LastTalk);
        yield return Wish(a,w=>{ w.Write(Talking); w.Write(r.id); w.Write((byte)Topic.Praise); });
        Assert.Greater(r.LastTalk,before);
        Assert.Greater(r.State.SocialNeed,social-.1f);

        anna.Bag.Add(Item.Food,2);
        borys.Bag.Add(Item.Food,2);
        int hers=anna.Has(Item.Food), his=borys.Has(Item.Food), mine=host.Bag[Item.Food];
        yield return Wish(b,w=>{ w.Write(Giving); w.Write(r.id); w.Write((byte)Item.Food); });
        Assert.IsNotNull(note);
        Assert.AreEqual(his,borys.Has(Item.Food));
        yield return Wish(a,w=>{ w.Write(Giving); w.Write(r.id); w.Write((byte)200); });
        yield return Wish(a,w=>{ w.Write(Giving); w.Write(r.id); w.Write((byte)Item.Food); });
        Assert.AreEqual(hers-1,anna.Has(Item.Food),note);
        Assert.AreEqual(mine,host.Bag[Item.Food],"The host pays for nobody");
        // Whoever walks away is not waited for.
        Put(anna,Middle(3)+Vector3.forward*11);
        yield return Until(()=>!r.Listening,3);
        Assert.False(r.Listening);
    }

    // A full server, eight players and their families: the picture of the world still fits in one packet.
    [UnityTest] public IEnumerator ManyFamiliesFitInOneLetter()
    {
        Link.Close();
        yield return Until(()=>!GameObject.Find("Link"),5);
        Assert.IsNull(Link.Serve(host,"Край","127.0.0.1",Port,8));
        var names=new[]{"g0","g1","g2","g3","g4","g5","g6","g7"};
        var all=names.Select((n,i)=>Guest(n,side:host.land.lots[i].side)).ToArray();
        for(int i=0;i<all.Length;i++) yield return Home(all[i],names[i],i);
        Assert.AreEqual(18,host.family.Length);
        Assert.AreEqual(18,host.family.Select(r=>r.Name).Distinct().Count());
        foreach(bool woman in new[]{true,false})
            Assert.AreEqual(8,host.family.Where(r=>r.Lot>=0 && r.feminine==woman).Select(r=>r.GetComponent<VillagerPose>().visual.outfit).Distinct().Count(),"No two families look the same");
        // Everybody in one place is the worst case.
        for(int i=0;i<names.Length;i++) Put(Man(names[i]),host.trader.access.position+Vector3.right*(i-3.5f));
        foreach(var r in host.family) r.Agent.Warp(host.trader.access.position+Vector3.forward*2);
        yield return null;
        foreach(var n in names)
        {
            var letter=Link.Current.Picture(Man(n));
            Assert.Less(letter.Length,1250,"One packet");
            Assert.AreEqual(ushort.MaxValue,letter[^1]*256+letter[^2]);
        }
    }

    IEnumerator Reopen()
    {
        Link.Close();
        yield return Until(()=>!GameObject.Find("Link"),5);
        yield return Load();
    }
    string folder, usual;
    [TearDown] public void Drop()
    {
        if(changed) { host.farm.home.food=food; host.farm.home.rest=rest; changed=false; }
        note=news=null;
        if(folder==null) return;
        SaveFiles.Automatic=false;
        SaveFiles.Folder=usual;
        if(Directory.Exists(folder)) Directory.Delete(folder,true);
        folder=null;
    }

    [UnityTest] public IEnumerator TheFamilyIsKeptWithTheWorld()
    {
        usual=SaveFiles.Folder;
        SaveFiles.Folder=folder=Path.Combine(Path.GetTempPath(),"conclusion-play-"+Guid.NewGuid().ToString("N"));
        SaveFiles.Automatic=true;
        yield return Reopen();
        var a=Guest("anna",side:host.land.lots[7].side);
        yield return Home(a,"anna",7);
        var r=Of(7)[1];
        Put(Man("anna"),r.transform.position+Vector3.right*2);
        yield return null;
        yield return Ask(a,r,nameof(SiteKind.Stone));
        Assert.AreEqual(SiteKind.Stone,r.job,note);
        host.Needs.ApplyDamage(r.State,30);
        yield return Ask(a,r,"Follow");
        Assert.AreEqual(Act.Escort,Now(r));
        var were=Of(7).Select(x=>(x.id,x.Name,x.feminine,x.GetComponent<VillagerPose>().visual.outfit.name)).ToArray();
        int beds=host.sites.Count(s=>s.kind==SiteKind.Bed && s.Lot==7);
        float health=r.State.Health;
        var data=host.Capture();
        Assert.IsNull(data.Problem());
        Assert.AreEqual(4,data.family.Length);
        Assert.True(host.Save(HamletServer.Owner));
        yield return Reopen();
        Assert.True(host.Restored);
        CollectionAssert.AreEqual(were,Of(7).Select(x=>(x.id,x.Name,x.feminine,x.GetComponent<VillagerPose>().visual.outfit.name)).ToArray());
        Assert.AreEqual(4,host.family.Length,"Nobody comes twice");
        Assert.AreEqual(beds,host.sites.Count(s=>s.kind==SiteKind.Bed && s.Lot==7));
        r=Of(7)[1];
        Assert.AreEqual(SiteKind.Stone,r.job);
        Assert.AreEqual(health,r.State.Health,3);
        Assert.IsNull(Now(r),"The head is away, so nobody goes after him");
        Assert.AreEqual(HamletServer.KeyOf("anna"),r.Household);
        // The same player finds his own people again.
        var again=Guest("anna",side:Side.Crown);
        yield return Until(()=>Man("anna") && again.IsConnectedClient,10);
        Listen(again);
        Put(Man("anna"),r.transform.position+Vector3.right*2);
        yield return null;
        yield return Ask(again,r,"Follow");
        Assert.IsNull(note,note);
        Assert.AreEqual(Act.Escort,Now(r));

        // A homestead from a world before the families gets its two people when it is opened.
        data=host.Capture();
        data.family=data.family.Where(p=>p.estate==0).ToArray();
        data.buildings=data.buildings.Where(x=>x.kind!="Bed").ToArray();
        Assert.IsNull(data.Problem());
        again.Shutdown();
        yield return Until(()=>host.Company.Count==0,10);
        Link.Close();
        yield return Until(()=>!GameObject.Find("Link"),5);
        SaveFiles.Automatic=false;
        new SaveFiles(folder).Write(data);
        SaveFiles.Automatic=true;
        yield return Load();
        Assert.True(host.Restored);
        Assert.AreEqual(2,Of(7).Length);
        Assert.AreEqual(2,host.sites.Count(s=>s.kind==SiteKind.Bed && s.Lot==7));
    }
}

#endif


