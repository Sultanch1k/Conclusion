using System;
using System.Collections;
using System.IO;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;

// A homestead of every player: whose it is, what he may do there and what nobody else may.
public class EstatePlayTests : WirePlay
{
    const byte Settle=12, Move=13, Craft=14, Build=15, Demolish=16;
    string note;

    void Listen(NetworkManager g) => g.CustomMessagingManager.RegisterNamedMessageHandler("note",(_,data)=>
    {
        var b=new byte[data.Length-data.Position];
        data.ReadBytesSafe(ref b,b.Length);
        note=new BinaryReader(new MemoryStream(b)).ReadString();
    });
    // Sends one wish and waits for the word of the host, if there is one.
    IEnumerator Wish(NetworkManager g,Action<BinaryWriter> fill)
    {
        // Older words may still be on their way.
        yield return new WaitForSecondsRealtime(.12f);
        note=null;
        Tell(g,fill,"ask");
        yield return Until(()=>note!=null,.6f);
    }
    IEnumerator Take(NetworkManager g,int lot) => Wish(g,w=>{ w.Write(Settle); w.Write((ushort)lot); });
    IEnumerator Shift(NetworkManager g,Item i,bool deposit,int n) => Wish(g,w=>{ w.Write(Move); w.Write((byte)i); w.Write(deposit); w.Write(n); });
    IEnumerator Make(NetworkManager g,Item product) => Wish(g,w=>{ w.Write(Craft); w.Write((byte)Array.FindIndex(host.farm.recipes,r=>r.product==product)); w.Write((byte)1); });
    IEnumerator Put(NetworkManager g,string id,Vector3 at,float turn=0) => Wish(g,w=>{ w.Write(Build); w.Write(id); w.Write(at.x); w.Write(at.y); w.Write(at.z); w.Write(turn); });
    IEnumerator Raze(NetworkManager g,string name) => Wish(g,w=>{ w.Write(Demolish); w.Write(name); });

    Visitor Man(string id)=>host.Visitors.Find(v=>v.Id==id);
    Vector3 Middle(int lot)=>new(host.land.lots[lot].at.x,0,host.land.lots[lot].at.y);
    Building Of(int lot,string id)=>host.Buildings.LastOrDefault(b=>b.Lot==lot && b.Rule.id==id);
    void Finish(Building b) { if(b.Waits) Fill(b); for(int i=0;i<300 && !b.Ready;i++) host.Advance(600); Assert.True(b.Ready); }

    [UnityTest] public IEnumerator EveryLotHasOneMasterAndEveryMasterOneLot()
    {
        NetworkManager a=Guest("anna"), b=Guest("borys");
        yield return Until(()=>host.Company.Count==2 && a.IsConnectedClient && b.IsConnectedClient,10);
        Listen(a); Listen(b);
        Visitor anna=Man("anna"), borys=Man("borys");
        yield return Take(a,0);
        Assert.IsEmpty(host.Estates,"Not from afar");
        Put(anna,Middle(0));
        Put(borys,Middle(0)+Vector3.right*3);
        yield return null;
        yield return Take(a,256); // Must not wrap to lot zero.
        yield return Take(a,250);
        yield return Take(a,1);
        Assert.IsEmpty(host.Estates);
        yield return Take(a,0);
        Assert.AreEqual(1,host.Estates.Count);
        var home=host.EstateOf(anna);
        Assert.AreEqual(0,home.Lot);
        foreach(var g in host.farm.build.estate.gifts) Assert.AreEqual(g.n,home.Store[g.item],g.item.ToString());
        var chest=Of(0,"Chest");
        Assert.True(chest.Ready);
        Assert.True(host.land.lots[0].Holds(chest.transform.position));
        Assert.Greater(Vector3.Distance(chest.transform.position,anna.transform.position),1.2f);
        yield return Take(b,0);
        Assert.AreEqual("Тут уже живе anna",note);
        Put(anna,Middle(1));
        yield return null;
        yield return Take(a,1);
        Assert.AreEqual("Ще одну ділянку дає краща хата",note);
        Assert.AreEqual(1,host.Estates.Count);
        Put(borys,Middle(1)+Vector3.right*2);
        yield return null;
        yield return Take(b,1);
        Assert.AreEqual(2,host.Estates.Count);
        // What the others are told has names, never the secret of who is who.
        var seen=JsonUtility.ToJson(host.Survey());
        Assert.That(seen,Does.Contain("\"name\":\"anna\""));
        Assert.That(seen,Does.Not.Contain("\"owner\":\"anna\""));
        Assert.That(seen,Does.Not.Contain("\"owner\":\"borys\""));
        Assert.That(JsonUtility.ToJson(host.Postcard()),Does.Not.Contain("\"owner\":\"anna\""));
    }

    [UnityTest] public IEnumerator TheChestOpensOnlyForItsMaster()
    {
        NetworkManager a=Guest("anna"), b=Guest("borys");
        yield return Until(()=>host.Company.Count==2 && a.IsConnectedClient && b.IsConnectedClient,10);
        Listen(a); Listen(b);
        Visitor anna=Man("anna"), borys=Man("borys");
        Put(anna,Middle(2));
        yield return null;
        yield return Take(a,2);
        var home=host.EstateOf(anna);
        var chest=Of(2,"Chest");
        int all=home.Store[Item.Food]+anna.Has(Item.Food);
        Put(anna,chest.Site.access.position+chest.transform.forward*-6);
        yield return null;
        yield return Shift(a,Item.Food,false,2);
        Assert.AreEqual("Підійдіть до своєї скрині",note);
        Put(anna,chest.Site.access.position);
        Put(borys,chest.Site.access.position+chest.transform.right*.9f);
        yield return null;
        int had=anna.Has(Item.Food);
        yield return Shift(a,Item.Food,false,2);
        Assert.AreEqual(had+2,anna.Has(Item.Food));
        Assert.AreEqual(all,home.Store[Item.Food]+anna.Has(Item.Food),"Nothing appears from nowhere");
        yield return Shift(a,Item.Food,false,-5);
        yield return Shift(a,Item.Food,false,9999);
        Assert.AreEqual(all,home.Store[Item.Food]+anna.Has(Item.Food));
        Assert.AreEqual(had+2,anna.Has(Item.Food));
        // The neighbour stands as close and gets nothing.
        int food=home.Store[Item.Food], his=borys.Has(Item.Food);
        yield return Shift(b,Item.Food,false,1);
        Assert.AreEqual(food,home.Store[Item.Food]);
        Assert.AreEqual(his,borys.Has(Item.Food));
        yield return Wish(b,w=>{ w.Write((byte)0); w.Write(chest.name); });
        Assert.AreEqual("Це садиба гравця anna",note);
        // The old pantry stays with the host, his own store with him.
        int store=host.Store[Item.Food];
        Put(anna,host.Pantry.access.position);
        yield return null;
        yield return Shift(a,Item.Food,false,1);
        Assert.AreEqual(store,host.Store[Item.Food]);
        // The whole catch at once: tools, weapons and money stay on the shoulder.
        Put(anna,chest.Site.access.position);
        yield return null;
        int coins=anna.Has(Item.Coin), axes=anna.Has(Item.Axe);
        yield return Shift(a,Item.Count,true,1);
        Assert.AreEqual(0,anna.Has(Item.Food));
        Assert.AreEqual(all,home.Store[Item.Food]);
        Assert.AreEqual(coins,anna.Has(Item.Coin));
        Assert.AreEqual(axes,anna.Has(Item.Axe));
    }

    [UnityTest] public IEnumerator ASettlerBuildsCraftsAndSowsForHimself()
    {
        NetworkManager a=Guest("anna"), b=Guest("borys");
        yield return Until(()=>host.Company.Count==2 && a.IsConnectedClient && b.IsConnectedClient,10);
        Listen(a); Listen(b);
        Visitor anna=Man("anna"), borys=Man("borys");
        var mid=Middle(3);
        Put(anna,mid);
        Put(borys,mid+Vector3.left*3);
        yield return null;
        int before=host.Buildings.Count;
        yield return Put(a,"Bench",mid+Vector3.back*4);
        Assert.AreEqual(before,host.Buildings.Count,"No land, no house");
        yield return Take(a,3);
        var home=host.EstateOf(anna);
        home.Store.Grow(60);
        foreach(var i in new[]{Item.Wood,Item.Stone,Item.Board}) home.Store.Add(i,200);
        int hosts=host.Store[Item.Board], boards=home.Store[Item.Board];
        yield return Put(b,"Bench",mid+Vector3.back*4);
        yield return Put(a,"Chest",mid+Vector3.back*4);
        yield return Put(a,"Bench",new Vector3(float.NaN,0,mid.z));
        yield return Put(a,"Bench",mid+Vector3.back*4,float.NaN);
        yield return Put(a,"Bench",mid+Vector3.back*15);
        // The chest and the two beds of the family.
        Assert.AreEqual(before+3,host.Buildings.Count,"Nothing more stands");
        Assert.AreEqual(boards,home.Store[Item.Board]);
        var cost=host.farm.build.list.First(x=>x.id=="Bench").Cost.ToArray();
        foreach(var p in cost) anna.Bag.Add(p.item,p.n);
        yield return Put(a,"Bench",mid+Vector3.back*4);
        Assert.That(note,Does.Contain("Усе на місці"));
        var bench=Of(3,"Bench");
        Assert.True(bench);
        foreach(var p in cost) Assert.AreEqual(0,anna.Bag[p.item],"It is built out of the backpack");
        Assert.False(bench.Waits);
        Assert.AreEqual(boards,home.Store[Item.Board]);
        Assert.AreEqual(hosts,host.Store[Item.Board],"The host pays nothing for others");
        // At the very edge the footprint would lie on the road.
        var l=host.land.lots[3];
        var edge=new Vector3(l.at.x+l.half.x-.5f,0,l.at.y);
        Put(anna,edge+Vector3.left*3);
        yield return null;
        yield return Put(a,"Storage",edge);
        Assert.AreEqual("Це вже не ваша земля",note);
        Finish(bench);
        Put(anna,bench.Site.access.position);
        Put(borys,bench.Site.access.position+bench.transform.right*.8f);
        yield return null;
        anna.Fighter.Bag.Add(Item.Wood,6); borys.Fighter.Bag.Add(Item.Wood,6);
        int wood=anna.Fighter.Bag[Item.Wood];
        yield return Make(b,Item.Board);
        Assert.False(bench.Site.Shop.Busy,"Not his workshop");
        yield return Make(a,Item.Board);
        Assert.True(bench.Site.Shop.Busy);
        Assert.Less(anna.Fighter.Bag[Item.Wood],wood);
        yield return Raze(a,bench.name);
        Assert.AreEqual("Споруда зайнята",note);
        boards=anna.Fighter.Bag[Item.Board];
        for(int i=0;i<100 && bench.Site.Shop.Busy;i++) host.Advance(600);
        Assert.Greater(anna.Fighter.Bag[Item.Board],boards,"The boards go to the one who made them");
        yield return Raze(b,bench.name);
        yield return Raze(a,Of(3,"Chest").name);
        Assert.AreEqual(before+4,host.Buildings.Count);
        yield return Raze(a,bench.name);
        Assert.AreEqual(before+3,host.Buildings.Count);

        // A field of his own.
        var where=mid+new Vector3(9,0,-5);
        Put(anna,where+Vector3.back*5.5f);
        yield return null;
        yield return Put(a,"Field",where);
        Assert.That(note,Does.Contain("ще треба"));
        var field=Of(3,"Field");
        Finish(field);
        Assert.AreEqual(Phase.Empty,field.Site.Plot.Stage);
        Put(anna,field.transform.position+field.transform.forward*2);
        yield return null;
        yield return Put(a,"Bed",field.transform.position);
        Assert.AreEqual("Тут поле",note);
        Put(anna,field.Site.access.position);
        Put(borys,field.Site.access.position+field.transform.right*.8f);
        yield return null;
        Use(b,field.name);
        yield return new WaitForSeconds(.3f);
        Assert.IsNull(borys.Work);
        anna.Fighter.Bag.Add(Item.Seeds,host.farm.seedCost);
        int seeds=anna.Fighter.Bag[Item.Seeds];
        Use(a,field.name);
        yield return Until(()=>anna.Work,3);
        Assert.AreSame(field.Site,anna.Work);
        Assert.AreEqual(seeds-host.farm.seedCost,anna.Fighter.Bag[Item.Seeds]);
        for(int i=0;i<200 && field.Site.Plot.Stage!=Phase.Growing;i++) host.Advance(60);
        Assert.AreEqual(Phase.Growing,field.Site.Plot.Stage);
        Assert.IsNull(anna.Work);
        yield return Raze(a,field.name);
        Assert.AreEqual("Спершу зберіть урожай",note);
        for(int i=0;i<1000 && field.Site.Plot.Stage!=Phase.Ready;i++) host.Advance(600);
        Assert.True(field.Site.crop.gameObject.activeSelf);
        int grain=anna.Fighter.Bag[Item.Grain], ours=host.Store[Item.Grain];
        // Any edge of the field will do, a place away from it will not.
        Put(anna,field.transform.position+field.transform.forward*8);
        yield return null;
        Use(a,field.name);
        yield return new WaitForSeconds(.3f);
        Assert.IsNull(anna.Work);
        Assert.AreEqual("Підійдіть ближче",note);
        var corner=field.transform.position+field.transform.forward*3+field.transform.right*2;
        Assert.Greater(Vector3.Distance(corner,field.Site.access.position),host.interactionRange+1);
        Put(anna,corner);
        yield return null;
        Use(a,field.name);
        yield return Until(()=>anna.Work,3);
        for(int i=0;i<200 && field.Site.Plot.Stage!=Phase.Empty;i++) host.Advance(60);
        Assert.Greater(anna.Fighter.Bag[Item.Grain],grain);
        Assert.AreEqual(ours,host.Store[Item.Grain]);
    }

    // The same world again, from the file on the disk.
    IEnumerator Reopen()
    {
        Link.Close();
        yield return Until(()=>!GameObject.Find("Link"),5);
        yield return Load();
    }
    string folder, usual;
    [TearDown] public void Drop()
    {
        if(folder==null) return;
        SaveFiles.Automatic=false;
        SaveFiles.Folder=usual;
        if(Directory.Exists(folder)) Directory.Delete(folder,true);
        folder=null;
    }

    [UnityTest] public IEnumerator AHomesteadIsKeptAndItsMasterWakesThere()
    {
        usual=SaveFiles.Folder;
        SaveFiles.Folder=folder=Path.Combine(Path.GetTempPath(),"conclusion-play-"+Guid.NewGuid().ToString("N"));
        SaveFiles.Automatic=true;
        yield return Reopen();
        var a=Guest("anna");
        yield return Until(()=>host.Company.Count==1 && a.IsConnectedClient,10);
        Listen(a);
        var anna=Man("anna");
        var mid=Middle(4);
        Put(anna,mid);
        yield return null;
        yield return Take(a,4);
        var home=host.EstateOf(anna);
        home.Store.Add(Item.Board,20);
        home.Store.Add(Item.Wood,40);
        yield return Put(a,"Bed",mid+Vector3.back*3);
        var bed=Of(4,"Bed");
        Assert.True(bed,note);
        Finish(bed);
        Put(anna,mid);
        yield return null;
        yield return Put(a,"Storage",mid+Vector3.right*6);
        Assert.That(note,Does.Contain("ще треба"));
        Finish(Of(4,"Storage"));
        int room=home.Store.Capacity;
        Assert.AreEqual(host.farm.build.estate.chest+200,room);
        int old=host.Store.Capacity;
        // The relatives of the host leave the bed of a stranger alone, its master wakes in it.
        foreach(var r in host.family) Assert.True(r.Lot==4 || r.ActiveSite!=bed.Site);
        float alone=host.hunt.aloneSeconds;
        host.hunt.aloneSeconds=0;
        host.Harm(anna,5000);
        yield return Until(()=>anna.Fighter.SickBed,20);
        host.hunt.aloneSeconds=alone;
        Assert.True(host.Buildings.Any(b=>b.Lot==4 && b.Rule.id=="Bed" && b.transform==anna.Fighter.SickBed),"A bed of his own house");
        Assert.True(host.land.lots[4].Holds(anna.transform.position));
        yield return Until(()=>!anna.Fighter.Helpless,10);

        int food=home.Store[Item.Food], boards=home.Store[Item.Board];
        Assert.IsNull(host.Capture().Problem());
        a.Shutdown();
        yield return Until(()=>host.Company.Count==0,10);
        Assert.True(host.Save(HamletServer.Owner));
        yield return Reopen();
        Assert.True(host.Restored);
        Assert.AreEqual(1,host.Estates.Count);
        Assert.AreEqual(5,host.Buildings.Count(b=>b.Lot==4));
        Assert.AreEqual(old,host.Store.Capacity,"The stores of others add no room at home");
        var again=Guest("anna");
        yield return Until(()=>host.Company.Count==1 && again.IsConnectedClient,10);
        home=host.EstateOf(Man("anna"));
        Assert.AreEqual(4,home.Lot);
        Assert.AreEqual(room,home.Store.Capacity);
        Assert.AreEqual(food,home.Store[Item.Food]);
        Assert.AreEqual(boards,home.Store[Item.Board]);
        // A file from before the homesteads has none.
        var older=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(host.Capture()).Replace("\"estates\"","\"unknown\""));
        Assert.IsNull(older.Problem());
        Assert.IsEmpty(older.estates);
    }
}
