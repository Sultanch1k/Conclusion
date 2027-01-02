#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// The file: an old world opened with the book, closing and opening again, a fall in the middle of a deal.
public class Save56Tests : Wire48Base
{
    string folder, usual; long nonce=900;
    [OneTimeSetUp] public void Before() { usual=SaveFiles.Folder; }
    [TearDown] public void Drop() { HamletServer.Market56Wanted=null; SaveFiles.Automatic=false; SaveFiles.Folder=usual; if(folder!=null && Directory.Exists(folder)) Directory.Delete(folder,true); folder=null; }
    void New() { SaveFiles.Folder=folder=Path.Combine(Path.GetTempPath(),"conclusion-56-"+Guid.NewGuid().ToString("N")); Directory.CreateDirectory(folder); SaveFiles.Automatic=true; }
    IEnumerator Close() { foreach(var g in guests) if(g.IsListening) g.Shutdown(); yield return Until(()=>!guests.Exists(g=>g.IsListening || g.ShutdownInProgress),5); foreach(var g in guests) UnityEngine.Object.Destroy(g.gameObject); guests.Clear(); Link.Close(); yield return Until(()=>!GameObject.Find("Link"),5); }
    void Write(SaveData d) { SaveFiles.Automatic=false; new SaveFiles(folder).Write(d); SaveFiles.Automatic=true; }
    Visitor Who(string n)=>host.Visitors.Find(v=>v.Name==n);
    IEnumerator Come(string n,Side side=Side.Host) { var g=Guest(n,side:side); yield return Until(()=>Who(n),15); Assert.NotNull(Who(n),n); yield return null; }
    Said Ask(Visitor v,EstateAct a,string id="",int x=0,int y=0) { host.Calm56(v.Key); return host.ServeEstate(v.Fighter,a,id,x,y,"",nonce++); }
    void At(Visitor v,Address a)=>Put(v,host.land.Rest(new Vector3(a.at.x,0,a.at.y)));

    const string Old="D:/CONCLUSION/Checks/Backup/56-save/MyWorld";
    [UnityTest] public IEnumerator AnOldWorldOpensWithTheBook()
    {
        if(!Directory.Exists(Old)) Assert.Ignore("no copy of the old world");
        New(); foreach(var f in Directory.GetFiles(Old,"*.json")) File.Copy(f,Path.Combine(folder,Path.GetFileName(f)));
        var was=JsonUtility.FromJson<SaveData>(File.ReadAllText(Path.Combine(folder,"world.json")));
        // First without the book: nothing of it may appear.
        HamletServer.Market56Wanted=false; yield return Close(); yield return Load(); Assert.True(host.Restored); Assert.False(host.Market56); var plain=host.CaptureForTest(); Assert.False(plain.realty.market); Assert.AreEqual(0,plain.realty.homes.Length);
        foreach(var f in Directory.GetFiles(Old,"*.json")) File.Copy(f,Path.Combine(folder,Path.GetFileName(f)),true);
        HamletServer.Market56Wanted=true; yield return Close(); foreach(var f in Directory.GetFiles(Old,"*.json")) File.Copy(f,Path.Combine(folder,Path.GetFileName(f)),true); yield return Load(); Assert.True(host.Market56);
        var now=host.CaptureForTest(); Assert.Null(now.Problem());
        Debug.Log($"SAVE56 old world: moved {string.Join("; ",now.realty.moved.Select(m=>$"{m.lot} {m.address} {m.title} {m.state} fields {m.fields.Length}"))}");
        Assert.AreEqual(was.home,now.home); Assert.AreEqual(Bag(was),Bag(now)); Assert.AreEqual(was.questsDone,now.questsDone); Assert.AreEqual(was.reputation,now.reputation);
        CollectionAssert.AreEquivalent(was.buildings.Select(b=>b.id+b.level),now.buildings.Where(b=>!b.id.StartsWith("Lan-")).Select(b=>b.id+b.level)); CollectionAssert.AreEqual(was.family.Select(p=>p.id),now.family.Select(p=>p.id));
        if(was.home>0) { var t=host.Registry.YardOf(host.Registry.ByKey(HamletServer.Owner)); Assert.NotNull(t); Assert.AreEqual(was.home-1,host.Registry.Of(t.address).lot); Assert.AreEqual(0,host.Registry.BillsOf(host.Registry.ByKey(HamletServer.Owner)).Length); }
        // The second time nothing is moved again.
        Write(now); yield return Close(); Write(now); yield return Load(); var again=host.CaptureForTest(); Assert.AreEqual(now.realty.moved.Length,again.realty.moved.Length); Assert.AreEqual(now.realty.titles.Length,again.realty.titles.Length); Assert.AreEqual(Bag(now),Bag(again));
        string Bag(SaveData d)=>string.Join(",",d.bag.Concat(d.store).Concat(d.estates.SelectMany(e=>e.store)).Select(a=>a.item+a.n).OrderBy(x=>x));
    }

    [UnityTest] public IEnumerator RoomsAndRightsSurviveARestart()
    {
        New(); HamletServer.Market56Wanted=true; yield return Close(); yield return Load();
        yield return Come("anna"); yield return Come("bohdan"); var a=Who("anna"); var b=Who("bohdan"); var R=host.Registry; string ka=a.Key, kb=b.Key; int ra=R.Seat(R.ByKey(ka));
        a.Bag.Add(Item.Coin,9000); b.Bag.Add(Item.Coin,9000); var flats=R.All.First(x=>x.deed==Deed56.Flats && x.side==Side.Host); At(b,flats); Assert.True(Ask(b,EstateAct.Rent,flats.id,1,R.Due(flats)).ok);
        Assert.True(Ask(a,EstateAct.Invite,R.ByKey(kb).id,(int)Leave56.Enter).ok); host.EstateAt(ra).Store.Add(Item.Wood,7);
        var door=host.Doors56.First(d=>!d.Out && d.home.id==R.ByKey(ka).inn); Put(b,door.transform.position); Assert.True(Ask(b,EstateAct.Enter,door.home.id,ra).ok); Put(a,door.transform.position); Assert.True(Ask(a,EstateAct.Enter,door.home.id,ra).ok);
        yield return new WaitForSeconds(.5f); var d=host.CaptureForTest(); Assert.Null(d.Problem()); int beds=host.CountOfKind(SiteKind.Bed,ra), wood=host.EstateAt(ra).Store[Item.Wood];
        Write(d); yield return Close(); Write(d); yield return Load(); R=host.Registry;
        Assert.AreEqual(ra,R.Seat(R.ByKey(ka))); Assert.AreEqual(beds,host.CountOfKind(SiteKind.Bed,ra)); Assert.AreEqual(wood,host.EstateAt(ra).Store[Item.Wood]); Assert.AreEqual(2,host.family.Count(r=>r.Lot==ra)); Assert.NotNull(R.FlatOf(R.ByKey(kb)));
        // While he was away his leave was taken back: he wakes up outside.
        Assert.True(R.Invite(R.ByKey(ka),R.ByKey(kb).id,0,0,0).ok); yield return Come("anna"); yield return Come("bohdan");
        Assert.AreEqual(ra,Lands.RoomAt(Who("anna").transform.position)); Assert.AreEqual(-1,Lands.RoomAt(Who("bohdan").transform.position)); Assert.Less(Mathf.Abs(Who("bohdan").transform.position.x),1100);
        Assert.AreEqual(2,host.family.Count(r=>r.Lot==ra)); Assert.AreEqual(wood,host.EstateAt(ra).Store[Item.Wood],"the gifts of the start come once");
    }

    [UnityTest,Timeout(600000)] public IEnumerator AFallInTheMiddleOfADealIsFinishedOnce()
    {
        New(); HamletServer.Market56Wanted=true; yield return Close(); yield return Load();
        for(int step=1;step<=6;step++)
        {
            string n="p"+step, m="q"+step; yield return Come(n); yield return Come(m); var a=Who(n); var b=Who(m); string ka=a.Key, kb=b.Key; var R=host.Registry; a.Bag.Add(Item.Coin,6000); b.Bag.Add(Item.Coin,6000);
            var yard=R.All.Where(x=>x.deed==Deed56.Yard && x.side==Side.Host && !host.Taken(x.lot) && R.TitleAt(x.id)==null && ((IEstateWorld)host).House(x)).OrderBy(x=>R.Price(x)).First(); At(a,yard); var bought=Ask(a,EstateAct.Buy,yard.id,R.Price(yard)); Assert.True(bought.ok,$"step {step} {yard.id} price {R.Price(yard)}: {bought.text}"); var t=R.YardOf(R.ByKey(ka)); var put=Ask(a,EstateAct.Sell,t.id,t.version,2000); Assert.True(put.ok,$"step {step} sell: {put.text}");
            long all=All(); At(b,yard); host.stop56=step; bool fell=false; try { Ask(b,EstateAct.Buy,yard.id,2000); } catch(InvalidOperationException) { fell=true; } host.stop56=0;
            var d=host.CaptureForTest(); Assert.Null(d.Problem()); Write(d); yield return Close(); Write(d); yield return Load(); R=host.Registry;
            Assert.AreEqual(0,R.D.works.Length); var owner=R.TitleAt(yard.id); int mine=R.D.titles.Count(x=>x.address==yard.id); Assert.AreEqual(1,mine); var who=R.Home(owner.who).key; Assert.True(who==kb || who==ka); yield return Come(n); yield return Come(m);
            Debug.Log($"SAVE56 step {step} fell {fell} owner {(who==kb?"buyer":"seller")} coins {all}->{All()}"); Assert.AreEqual(all,All());
            var winner=who==ka?Who(n):Who(m); var loser=who==ka?Who(m):Who(n); Assert.AreEqual(yard.lot,host.EstateOfKey(winner.Key).Lot); Assert.True(Lands.IsRoom(host.EstateOfKey(loser.Key).Lot)); Assert.AreEqual(1,host.Buildings.Count(x=>x.Lot==yard.lot && x.House));
            if(!fell) break;
            long All()=>host.Visitors.Where(v=>v.Name==n || v.Name==m).Sum(v=>(long)v.Bag[Item.Coin])+host.Registry.Balance()+host.Registry.D.toStates;
            yield return Close(); yield return Load();
        }
    }
}
#endif
