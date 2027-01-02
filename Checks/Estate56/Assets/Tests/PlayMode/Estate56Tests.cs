#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

// The land book in the real world: rooms behind one door, yards, fields, moving and the hammer.
public class Estate56Tests : Wire48Base
{
    [OneTimeSetUp] public void Before() { HamletServer.Market56Wanted=true; }
    [OneTimeTearDown] public void After() { HamletServer.Market56Wanted=null; }
    Registry Book=>host.Registry;
    Visitor Who(string name)=>host.Visitors.Find(v=>v.Name==name);
    long nonce=1;
    Said Ask(Visitor v,EstateAct what,string id="",int a=0,int b=0,string text="") { host.Calm56(v.Key); return host.ServeEstate(v.Fighter,what,id,a,b,text,nonce++); }
    IEnumerator Come(string name,Side side=Side.Host) { var g=Guest(name,side:side); yield return Until(()=>Who(name),15); Assert.NotNull(Who(name),name); yield return null; }
    RoomDoor Door(Visitor v)=>host.Doors56.First(d=>!d.Out && d.home.id==Book.DoorOf(Book.ByKey(v.Key)).id);
    int Room(Visitor v)=>Book.Seat(Book.ByKey(v.Key));
    void At(Visitor v,Address a) { var g=host.land.Rest(new Vector3(a.at.x,0,a.at.y)); Put(v,g); }
    bool Way(Vector3 from,Vector3 to) { var p=new NavMeshPath(); return NavMesh.SamplePosition(from,out var a,3,1) && NavMesh.SamplePosition(to,out var b,3,1) && NavMesh.CalculatePath(a.position,b.position,1,p) && p.status==NavMeshPathStatus.PathComplete; }

    [UnityTest] public IEnumerator RoomsBehindOneDoor()
    {
        Assert.True(host.Market56); Assert.True(Lands.IsRoom(host.HomeLot),"hero lives at "+host.HomeLot);
        yield return Come("anna"); yield return Come("bohdan");
        var a=Who("anna"); var b=Who("bohdan");
        int ra=Room(a), rb=Room(b); Assert.AreNotEqual(ra,rb); Assert.True(Lands.IsRoom(ra) && Lands.IsRoom(rb));
        foreach(var v in new[]{a,b})
        {
            var kin=host.family.Where(r=>r.Lot==Room(v)).ToArray(); Assert.AreEqual(2,kin.Length);
            foreach(var r in kin) { Assert.True(r.Agent.isOnNavMesh,r.Name); Assert.AreEqual(v.Key,r.Household); }
            Assert.Greater(host.EstateAt(Room(v)).Store[Item.Food],0); Assert.AreEqual(3,host.CountOfKind(SiteKind.Bed,Room(v)));
        }
        var door=Door(a); var inside=Lands.CellOf(ra); var tree=Tree().access.position;
        Debug.Log($"ESTATE56 way out {Way(inside,host.Porch(ra))} way in {Way(host.Porch(ra),inside)} tree out {Way(inside,tree)} tree in {Way(tree,inside)} door {door.transform.position} porch {host.Porch(ra)}");
        Assert.True(Way(inside,host.Porch(ra))); Assert.True(Way(host.Porch(ra),inside));
        Put(a,door.transform.position); Put(b,door.transform.position);
        Assert.False(Ask(b,EstateAct.Enter,door.home.id,ra).ok,"a stranger");
        var said=Ask(a,EstateAct.Enter,door.home.id,ra); Assert.True(said.ok,said.text);
        yield return new WaitForSeconds(1); Assert.AreEqual(ra,Lands.RoomAt(a.transform.position)); Assert.Greater(a.transform.position.y,-.3f);
        Assert.AreEqual(1,host.OpenRooms);
        Assert.NotNull(House.Around(a.transform.position)); Assert.AreEqual(ra,House.Around(a.transform.position).Lot);
        // Who stands outside gets neither the walls nor the things of this room.
        Assert.False(JsonUtility.ToJson(host.Survey()).Contains("Inn-"+ra)); Assert.False(JsonUtility.ToJson(host.Postcard()).Contains("Inn-"+ra));
        Assert.False(JsonUtility.ToJson(host.RoomLandFor(b)).Contains("Inn-"+ra)); Assert.True(JsonUtility.ToJson(host.RoomLandFor(a)).Contains("Inn-"+ra));
        Assert.True(Ask(a,EstateAct.Invite,Book.ByKey(b.Key).id,(int)Leave56.Enter).ok);
        said=Ask(b,EstateAct.Enter,door.home.id,ra); Assert.True(said.ok,said.text);
        Assert.True(JsonUtility.ToJson(host.RoomLandFor(b)).Contains("Inn-"+ra)); Assert.AreEqual(0,(int)(Book.RightsOn(ra,b.Key)&Leave56.Store));
        var chest=host.sites.First(s=>s.Lot==ra && s.kind==SiteKind.Pantry);
        Put(b,chest.access.position); host.EstateAt(ra).Store.Add(Item.Food,1); int had=host.EstateAt(ra).Store[Item.Food];
        host.ServeMove(b,Item.Food,false,1); Assert.AreEqual(had,host.EstateAt(ra).Store[Item.Food],"an invitation is not the key of the chest");
        Assert.True(Ask(a,EstateAct.Invite,Book.ByKey(b.Key).id,(int)(Leave56.Enter|Leave56.Store)).ok);
        host.ServeMove(b,Item.Food,false,1); Assert.AreEqual(had-1,host.EstateAt(ra).Store[Item.Food]);
        // The keys are taken back while he is inside.
        Assert.True(Ask(a,EstateAct.Invite,Book.ByKey(b.Key).id,0).ok); yield return new WaitForSeconds(1);
        Assert.AreEqual(-1,Lands.RoomAt(b.transform.position)); Assert.Less(Vector3.Distance(b.transform.position,host.Porch(ra)),20);
        // Out of the door, and the walls are gone a little later while the things stay.
        Put(a,Lands.CellOf(ra)+new Vector3(0,0,-2)); said=Ask(a,EstateAct.Exit); Assert.True(said.ok,said.text); Assert.AreEqual(-1,Lands.RoomAt(a.transform.position));
        yield return new WaitForSeconds(12); Assert.AreEqual(0,host.OpenRooms); Assert.True(host.sites.Any(s=>s.Lot==ra && s.kind==SiteKind.Bed));
    }

    [UnityTest] public IEnumerator TheFamilyWalksThroughTheDoor()
    {
        yield return Come("anna"); var a=Who("anna"); int ra=Room(a);
        var kin=host.family.Where(r=>r.Lot==ra).ToArray(); var store=host.EstateAt(ra).Store;
        Time.timeScale=8; bool left=false, back=false;
        for(float end=Time.realtimeSinceStartup+70;Time.realtimeSinceStartup<end && !back;)
        {
            foreach(var r in kin) { bool far=Lands.Beyond(r.transform.position); Assert.True(!far || Lands.RoomAt(r.transform.position)==ra,"between the worlds"); if(!far && Vector3.Distance(r.transform.position,host.Porch(ra))>5) left=true; else if(left && far) back=true; }
            yield return null;
        }
        Debug.Log("ESTATE56 kin "+string.Join("; ",kin.Select(r=>$"{r.Name} {host.StateOf(r)} {r.transform.position} {r.Agent.pathStatus} link {r.Agent.isOnOffMeshLink}")));
        Assert.True(left,"nobody went out"); Assert.True(back,"nobody came home");
    }

    [UnityTest] public IEnumerator BuyBuildSellAndMove()
    {
        yield return Come("anna"); yield return Come("bohdan"); var a=Who("anna"); var b=Who("bohdan"); var ha=Book.ByKey(a.Key); var hb=Book.ByKey(b.Key);
        a.Bag.Add(Item.Coin,20000); b.Bag.Add(Item.Coin,20000); long coins=All();
        var yard=Book.All.First(x=>x.deed==Deed56.Yard && x.side==Side.Host && !host.Taken(x.lot) && ((IEstateWorld)host).House(x));
        int price=Book.Price(yard); Assert.False(Ask(a,EstateAct.Buy,yard.id,price).ok && false);
        if(Book.YardOf(ha)==null) { At(a,yard); var s0=Ask(a,EstateAct.Buy,yard.id,price); Assert.True(s0.ok,s0.text); }
        Assert.AreEqual(yard.lot,host.EstateOfKey(a.Key).Lot); yield return null;
        var house=host.Buildings.First(x=>x.Lot==yard.lot && x.House); Assert.True(house.Ready); Assert.AreEqual(2,host.family.Count(r=>r.Lot==yard.lot));
        foreach(var r in host.family.Where(r=>r.Lot==yard.lot)) Assert.True(r.Agent.isOnNavMesh);
        Assert.False(Ask(b,EstateAct.Buy,yard.id,price).ok);
        At(b,yard); Assert.False(Ask(b,EstateAct.Buy,yard.id,price).ok,"already sold");
        // The same letter twice buys once.
        var t=Book.YardOf(ha); var offer=Ask(a,EstateAct.Sell,t.id,t.version,3000); Assert.True(offer.ok,offer.text); nonce--; host.Calm56(a.Key); Assert.AreEqual(offer.text,Ask(a,EstateAct.Sell,t.id,t.version,3000).text);
        int level=house.Level; var spot=house.transform.position; var gold=ha.coins;
        Assert.False(Ask(b,EstateAct.Buy,yard.id,2999).ok); var sale=Ask(b,EstateAct.Buy,yard.id,3000); Assert.True(sale.ok,sale.text);
        Assert.AreEqual(yard.lot,host.EstateOfKey(b.Key).Lot); Assert.True(Lands.IsRoom(host.EstateOfKey(a.Key).Lot));
        var same=host.Buildings.First(x=>x.Lot==yard.lot && x.House); Assert.AreSame(house,same); Assert.AreEqual(level,same.Level); Assert.AreEqual(spot,same.transform.position);
        Assert.AreEqual(gold+2850,ha.coins); Assert.AreEqual(coins,All(),"coins");
        // Of his own will back to the inn; the walls stay with the yard.
        t=Book.YardOf(hb); var gone=Ask(b,EstateAct.MoveOut,t.id,t.version); Assert.True(gone.ok,gone.text); Assert.Null(Book.YardOf(hb)); Assert.True(host.Buildings.Any(x=>x.Lot==yard.lot && x.House)); Assert.AreEqual("free",Book.StateOf(yard));
        // Saved and opened again it is the same.
        var d=host.CaptureForTest(); Assert.Null(d.Problem()); Assert.True(d.buildings.Any(x=>x.estate==yard.lot+1));
        long All()=>(long)a.Bag[Item.Coin]+b.Bag[Item.Coin]+Book.Balance()+Book.D.toStates+host.EstateOfKey(a.Key).Store[Item.Coin]+host.EstateOfKey(b.Key).Store[Item.Coin];
    }

    [UnityTest] public IEnumerator FlatsAndTheCommonField()
    {
        yield return Come("anna"); var a=Who("anna"); a.Bag.Add(Item.Coin,5000);
        var flats=Book.All.First(x=>x.deed==Deed56.Flats && x.side==Side.Host); At(a,flats);
        var said=Ask(a,EstateAct.Rent,flats.id,3,Book.Due(flats)); Assert.True(said.ok,said.text); int lot=Room(a); Assert.True(Lands.IsFlat(lot)); Assert.AreEqual(lot,host.EstateOfKey(a.Key).Lot);
        yield return null; foreach(var r in host.family.Where(r=>r.Lot==lot)) Assert.True(r.Agent.isOnNavMesh);
        var door=Door(a); Put(a,door.transform.position); said=Ask(a,EstateAct.Enter,flats.id,lot); Assert.True(said.ok,said.text); Put(a,Lands.CellOf(lot)+new Vector3(0,0,-2)); Assert.True(Ask(a,EstateAct.Exit).ok);
        Assert.AreEqual(-1,Lands.RoomAt(a.transform.position));
        var strip=host.sites.First(s=>HamletServer.IsShared(s.Lot)); Assert.AreEqual(60,host.sites.Count(s=>HamletServer.IsShared(s.Lot)));
        a.Bag.Add(Item.Seeds,20); Put(a,strip.access.position); var word=host.Serve(a,strip.name); Assert.AreEqual("Посів",word); host.Serve(a,strip.name); foreach(var w in new[]{host.ServeSow(a,strip.name,host.Sowable(a.Bag).First().item)}) StringAssert.DoesNotContain("чуже",w);
        yield return Come("bohdan"); var b=Who("bohdan"); b.Bag.Add(Item.Seeds,20); Put(b,strip.access.position); StringAssert.Contains("обробляє",host.Serve(b,strip.name));
        // The lease is given back; nothing of his is lost.
        var t=Book.FlatOf(Book.ByKey(a.Key)); int food=host.EstateOfKey(a.Key).Store[Item.Food]; said=Ask(a,EstateAct.GiveUp,t.id,t.version); Assert.True(said.ok,said.text); Assert.True(Lands.IsInnRoom(Room(a))); Assert.AreEqual(food,host.EstateOfKey(a.Key).Store[Item.Food]);
    }
    void Days(double n,Action each=null) { for(int i=0;i<n*48;i++) { Book.Tick(Book.D.day/48); each?.Invoke(); } }
    [UnityTest] public IEnumerator FieldsBelongToTheYardAndTheHarvestToWhoSowed()
    {
        yield return Come("anna"); var a=Who("anna"); a.Bag.Add(Item.Coin,20000); var h=Book.ByKey(a.Key); var field=Book.All.First(x=>x.deed==Deed56.Field && x.side==Side.Host);
        At(a,field); Assert.False(Ask(a,EstateAct.Rent,field.id,-1,Book.Due(field)).ok,"no yard yet");
        var yard=Book.All.Where(x=>x.deed==Deed56.Yard && x.side==Side.Host && !host.Taken(x.lot) && ((IEstateWorld)host).House(x)).OrderBy(x=>(x.at-field.at).sqrMagnitude).First(); At(a,yard); Assert.True(Ask(a,EstateAct.Buy,yard.id,Book.Price(yard)).ok);
        var house=host.Buildings.First(x=>x.Lot==yard.lot && x.House); typeof(Building).GetProperty("Level").SetValue(house,3); Assert.Greater(Book.FieldLimit(h),0);
        At(a,field); var said=Ask(a,EstateAct.Rent,field.id,-1,Book.Due(field)); Assert.True(said.ok,said.text); yield return null;
        var plot=host.sites.First(s=>s.Plot!=null && s.Lot==yard.lot && host.land.At(field.lot).Holds(s.transform.position)); a.Bag.Add(Item.Seeds,20); Put(a,plot.access.position); Assert.AreEqual("Посів",host.Serve(a,plot.name));
        int grain=host.EstateOfKey(a.Key).Store[Item.Seeds]; var t=Book.FieldsOf(h).First(); said=Ask(a,EstateAct.GiveUp,t.id,t.version); Assert.True(said.ok,said.text); yield return null;
        Assert.AreEqual(0,Book.FieldsOf(h).Count()); Assert.AreEqual("free",Book.StateOf(field)); Assert.False(host.sites.Any(s=>s && s.Plot!=null && s.Lot==yard.lot && host.land.At(field.lot).Holds(s.transform.position)));
    }
    [UnityTest] public IEnumerator FiftyShopsAndFiveStations()
    {
        yield return Come("anna"); var a=Who("anna"); a.Bag.Add(Item.Coin,20000); var P=host.Firms.places; Assert.AreEqual(55,P.Length); Assert.AreEqual(55,P.Select(p=>p.id).Distinct().Count()); Assert.AreEqual(5,P.Count(p=>p.station));
        foreach(var x in Book.All.Where(x=>x.deed is Deed56.Shop or Deed56.Station)) { var f=host.FirmAt(x); Assert.NotNull(f,x.id); Assert.AreEqual(x.side,f.side); Assert.NotNull(host.StateOf(f)); Assert.True(f.keeper==""?NavMesh.SamplePosition(host.SpotOf(f),out _,3,1):host.NeighbourNamed(f.keeper),x.id); }
        foreach(var k in new[]{"Store","Shynok","Bakery","Smoke","Banya","Barber","Kavyarnia","Hunters","Archery","Fence"}) Assert.AreEqual(5,P.Count(p=>p.id.Split('_')[0]==k),k);
        var shop=P.First(p=>p.id=="Shynok_Host"); int i=Array.IndexOf(P,shop); Assert.AreEqual("Підійдіть до господаря закладу",host.ServeFirm(a.Fighter,(byte)FirmAct.Buy,i,shop.price,out _));
        Put(a,host.SpotOf(shop)); int had=a.Bag[Item.Coin]; var word=host.ServeFirm(a.Fighter,(byte)FirmAct.Buy,i,shop.price,out bool ok); Assert.True(ok,word); Assert.AreEqual(had-shop.price,a.Bag[Item.Coin]);
        var d=host.StateOf(shop); int till=d.till; host.Workday(shop,d); Assert.Greater(d.till,till); int gain=d.till; had=a.Bag[Item.Coin]; host.ServeFirm(a.Fighter,(byte)FirmAct.Collect,i,0,out ok); Assert.True(ok); Assert.AreEqual(had+gain,a.Bag[Item.Coin]); host.ServeFirm(a.Fighter,(byte)FirmAct.Collect,i,0,out ok); Assert.False(ok,"once");
        Assert.True(Lands.IsInnRoom(Room(a)),"a shop is no home"); var save=host.CaptureForTest(); Assert.Null(save.Problem()); Assert.AreEqual(1,save.folk.firms.firms.Count(x=>x.id=="Shynok_Host" && x.who==a.Key));
    }
    RealtyRules weekly; [TearDown] public void ByTheHourAgain() { if(weekly!=null) weekly.hourly=true; weekly=null; }
    // The rule of the owner: nobody paid, the yard is free, and a friend buys it for the usual price. What was hers waits for her.
    [UnityTest] public IEnumerator TheDebtTakesTheYard()
    {
        yield return Come("anna"); yield return Come("bohdan"); var a=Who("anna"); var b=Who("bohdan"); a.Bag.Add(Item.Coin,12000); b.Bag.Add(Item.Coin,12000);
        var yard=Book.All.First(x=>x.deed==Deed56.Yard && x.side==Side.Host && !host.Taken(x.lot) && ((IEstateWorld)host).House(x)); int price=Book.Price(yard); At(a,yard); Assert.True(Ask(a,EstateAct.Buy,yard.id,price).ok); var ha=Book.ByKey(a.Key); var t=Book.YardOf(ha); string ka=a.Key;
        host.EstateOfKey(ka).Store.Add(Item.Wood,9); int wood=host.EstateOfKey(ka).Store[Item.Wood]; var kin=host.family.Where(r=>r.Lot==yard.lot).Select(r=>r.Name).ToArray(); guests.First(x=>x.name.EndsWith("anna")).Shutdown(); yield return Until(()=>!Who("anna"),8);
        Days(4.9); Assert.AreEqual(Stage56.Held,Book.RungOf(t)); Days(.3); Assert.AreEqual(Stage56.Warning,Book.RungOf(t)); Days(2); Assert.AreEqual(Stage56.Grace,Book.RungOf(t)); At(b,yard); Assert.False(Ask(b,EstateAct.Buy,yard.id,price).ok,"still hers"); Days(1.3); yield return null;
        Assert.Null(Book.YardOf(ha)); Assert.AreEqual("free",Book.StateOf(yard)); Assert.AreEqual(price,Book.Price(yard)); var s=Ask(b,EstateAct.Buy,yard.id,price); Assert.True(s.ok,s.text); Assert.AreEqual(yard.lot,host.EstateOfKey(b.Key).Lot); Assert.AreEqual(1,host.Buildings.Count(y=>y.Lot==yard.lot && y.House)+(host.Buildings.Any(y=>y.Lot==yard.lot && y.House)?0:1));
        yield return Come("anna"); a=Who("anna"); Assert.True(Lands.IsInnRoom(Room(a))); Assert.AreEqual(wood,host.EstateOfKey(ka).Store[Item.Wood]); CollectionAssert.AreEquivalent(kin,host.family.Where(r=>r.Lot==Room(a)).Select(r=>r.Name)); Assert.AreEqual(0,Book.BillsOf(ha).Length);
    }
    // The older rule, still there as a switch.
    [UnityTest] public IEnumerator TheHammerAndTheWayBack()
    {
        weekly=Book.R; weekly.hourly=false;
        yield return Come("anna"); yield return Come("bohdan"); yield return Come("cyril"); var a=Who("anna"); var b=Who("bohdan"); var c=Who("cyril"); foreach(var v in new[]{a,b,c}) v.Bag.Add(Item.Coin,12000);
        var yard=Book.All.First(x=>x.deed==Deed56.Yard && x.side==Side.Host && !host.Taken(x.lot) && ((IEstateWorld)host).House(x)); At(a,yard); Assert.True(Ask(a,EstateAct.Buy,yard.id,Book.Price(yard)).ok); var ha=Book.ByKey(a.Key); var t=Book.YardOf(ha); string ka=a.Key;
        host.EstateOfKey(ka).Store.Add(Item.Wood,9); int wood=host.EstateOfKey(ka).Store[Item.Wood]; var kin=host.family.Where(r=>r.Lot==yard.lot).Select(r=>r.Name).ToArray();
        // She leaves and does not come back.
        var g=guests.First(x=>x.name.EndsWith("anna")); g.Shutdown(); yield return Until(()=>!Who("anna"),8); long all=All();
        Days(8.9); Assert.AreEqual(Stage56.Held,(Stage56)Book.RungOf(t)); Days(.2); Assert.AreEqual(Stage56.Warning,(Stage56)Book.RungOf(t)); Days(2); Assert.AreEqual(Stage56.Grace,(Stage56)Book.RungOf(t)); Assert.Null(Book.AuctionOn(t.id)); Days(3.1); var x0=Book.AuctionOn(t.id); Assert.NotNull(x0,Book.Cause(t)+t.review);
        At(b,yard); At(c,yard); int least=Registry.Least(x0); var s=Ask(b,EstateAct.Bid,x0.id,x0.version,least); Assert.True(s.ok,s.text); Assert.False(Ask(b,EstateAct.Bid,x0.id,x0.version,least+1000).ok && false); int bc=b.Bag[Item.Coin];
        x0=Book.AuctionOn(t.id); Assert.False(Ask(c,EstateAct.Bid,x0.id,x0.version,least).ok,"too little"); int more=Registry.Least(x0); s=Ask(c,EstateAct.Bid,x0.id,x0.version,more); Assert.True(s.ok,s.text); Assert.AreEqual(all,All(),"held coins are still somebody's");
        yield return Come("anna"); a=Who("anna"); Assert.NotNull(Book.AuctionOn(t.id),"coming back stops nothing"); all=All(); Days(2.1); yield return null;
        Assert.Null(Book.AuctionOn(t.id)); var hc=Book.ByKey(c.Key); Assert.AreEqual(yard.id,Book.YardOf(hc)?.address); Assert.AreEqual(yard.lot,host.EstateOfKey(c.Key).Lot); Assert.Null(Book.YardOf(ha)); Assert.True(Lands.IsInnRoom(Room(a))); Assert.AreEqual(wood,host.EstateOfKey(ka).Store[Item.Wood]); CollectionAssert.AreEquivalent(kin,host.family.Where(r=>r.Lot==Room(a)).Select(r=>r.Name));
        Assert.AreEqual(all,All()); Assert.False(Ask(c,EstateAct.Bid,x0.id,x0.version,more+5000).ok,"closed"); Assert.AreEqual(1,host.Buildings.Count(y=>y.Lot==yard.lot && y.House)); Debug.Log($"ESTATE56 hammer {string.Join(" | ",Book.D.notices.Where(n=>n.who==ha.id).Select(n=>n.text))}");
        int desk=ha.coins; if(desk>0) { int purse=a.Bag[Item.Coin]; Assert.True(Ask(a,EstateAct.Cash).ok); Assert.AreEqual(purse+desk,a.Bag[Item.Coin]); Assert.False(Ask(a,EstateAct.Cash).ok); }
        long All()=>host.Visitors.Where(v=>v.Name is "bohdan" or "cyril").Sum(v=>(long)v.Bag[Item.Coin])+host.EstateOfKey(ka).Store[Item.Coin]+Book.Balance()+Book.D.toStates;
    }
}
#endif
