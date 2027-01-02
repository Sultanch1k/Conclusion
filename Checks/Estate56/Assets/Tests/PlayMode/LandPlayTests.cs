using System;
using System.Collections;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

// Block 42: one more piece of land for every improvement of the house, and moving to another country.
public class LandPlayTests : WirePlay
{
    const string Owner=HamletServer.Owner;
    FolkHouse Of(string id)=>host.Houses.First(h=>h.Rule.id==id);
    void Stand(Vector3 at)
    {
        host.player.enabled=false;
        host.player.transform.position=host.land.Rest(at)+Vector3.up*.05f;
        host.player.enabled=true;
        Physics.SyncTransforms();
    }
    Vector3 Mid(int lot)=>new(host.land.lots[lot].at.x,0,host.land.lots[lot].at.y);
    IEnumerator Begin(int lot)
    {
        Link.Close();
        yield return Until(()=>!Link.Current && !GameObject.Find("Link"),5);
        HamletServer.Chosen=new Beginning{side=host.land.lots[lot].side,lot=lot};
        yield return Load();
        yield return null;
        Assert.AreEqual(lot,host.HomeLot);
    }
    int Free(Side side,int not=-1) { for(int i=0;i<host.land.lots.Length;i++) if(i!=not && host.land.lots[i].side==side && !host.Taken(i)) return i; return -1; }

    [UnityTest] public IEnumerator EveryCountryHasRoom()
    {
        yield return null;
        var l=host.land.lots;
        Assert.AreEqual(27,l.Length);
        foreach(var (side,n) in new[]{(Side.Host,10),(Side.Crown,7),(Side.Tsar,4),(Side.Khan,4),(Side.Free,2)}) Assert.AreEqual(n,l.Count(x=>x.side==side),side.ToString());
        for(int i=10;i<l.Length;i++) for(int j=0;j<i;j++) Assert.False(Mathf.Abs(l[i].at.x-l[j].at.x)<l[i].half.x+l[j].half.x+2 && Mathf.Abs(l[i].at.y-l[j].at.y)<l[i].half.y+l[j].half.y+2,l[i].name+" "+l[j].name);
    }

    [UnityTest] public IEnumerator ABetterHouseGivesOneMoreField()
    {
        yield return Begin(0);
        OpenEverything();
        int more=Free(Side.Host,0);
        Stand(Mid(more)); yield return null;
        Assert.AreEqual(-1,host.Offered,"The first house has no right to more"); Assert.IsNotNull(host.FieldRefuses(0,more));
        host.Buildings.First(b=>b.Lot==0 && b.House).Improve(1);
        Assert.AreEqual(1,host.FieldRoom(0)); Assert.AreEqual(more,host.Offered);
        Assert.IsNull(host.Settle(Owner));
        Assert.AreEqual(0,host.HolderOf(more)); Assert.IsNull(host.EstateAt(more)); Assert.IsNotNull(host.FieldRefuses(0,Free(Side.Host,0)),"One step, one field");
        Assert.False(host.Allows(Side.Host,more),"Nobody settles there");
        host.Store.Grow(500); host.Store.Add(Item.Wood,60); host.Store.Add(Item.Seeds,20); host.Store.Add(Item.Food,60);
        int fields=host.FieldsOf(0).Length;
        host.farm.build.list.First(b=>b.id=="Field").most=9;
        Stand(Mid(more)+Vector3.back*3); yield return null;
        Assert.IsNull(host.Build(Owner,"Field",Mid(more)+Vector3.forward*1.5f,0));
        Assert.AreEqual(1,host.Buildings.Count(b=>b.Rule.id=="Field" && b.Lot==0 && host.land.lots[more].Holds(b.transform.position)),"It belongs to the homestead");
        var data=host.Capture();
        CollectionAssert.AreEqual(new[]{more},data.estates.First(e=>e.lot==0).fields);
        Assert.GreaterOrEqual(fields,1);
    }

    [UnityTest] public IEnumerator TheWholeHomesteadMovesToTheTsar()
    {
        yield return Begin(0);
        var hut=host.Buildings.First(b=>b.Lot==0 && b.House); int slots=hut.Slots; hut.Improve(1); host.Store.Grow(hut.Slots-slots);
        host.Hero.Bag.Grow(100);
        var ruler=Of("Voivode"); var s=ruler.Rule.services.First(x=>x.kind==Favour.Move);
        Assert.AreEqual(Side.Host,host.MySide); Assert.IsNull(host.MoveRefuses(host.Hero,Side.Tsar)); Assert.IsNotNull(host.MoveRefuses(host.Hero,Side.Host));
        Assert.Greater(host.PriceOf(ruler,s),s.coins,"A better house costs more to move");
        Assert.Greater(host.Toll(Of("Merchant")),0);
        yield return new WaitForSeconds(2.5f);
        int count=host.Buildings.Count(b=>b.Lot==0); var ids=host.Buildings.Where(b=>b.Lot==0).Select(b=>b.name).OrderBy(x=>x).ToArray();
        int food=host.Store[Item.Food], room=host.Store.Capacity, stage=host.StageOf(0), slots0=host.Buildings.Where(b=>b.Lot==0 && b.Ready).Sum(b=>b.Slots); var kin=host.family.Where(r=>r.Lot==0).ToArray();
        string said=host.Relocate(host.Hero,host.TiesOf(host.Hero.Key),Side.Tsar);
        yield return new WaitForSeconds(1);
        int now=host.HomeLot; var lot=host.land.lots[now];
        Assert.AreEqual(Side.Tsar,lot.side,said); Assert.AreEqual(Side.Tsar,host.MySide); Assert.False(host.Taken(0)); Assert.AreEqual(now,host.Abode);
        CollectionAssert.AreEqual(ids,host.Buildings.Where(b=>b.Lot==now).Select(b=>b.name).OrderBy(x=>x).ToArray()); Assert.AreEqual(0,host.Buildings.Count(b=>b.Lot==0));
        foreach(var b in host.Buildings.Where(b=>b.Lot==now)) Assert.True(lot.Holds(b.transform.position),b.name);
        Assert.AreEqual(2,host.HouseLevel(now)); // A step of the homestead that was due is taken on the way and makes the chest larger.
        Assert.AreEqual(slots0,host.Buildings.Where(b=>b.Lot==now && b.Ready).Sum(b=>b.Slots));
        Assert.AreEqual(food,host.Store[Item.Food],"food"); Assert.AreEqual(room+(host.StageOf(now)>stage?60:0),host.Store.Capacity,$"room, stage {stage} and {host.StageOf(now)}");
        Assert.AreEqual(count,ids.Length); Assert.AreEqual(2,kin.Length);
        foreach(var r in kin) { Assert.AreEqual(now,r.Lot); Assert.Less(Vector3.Distance(r.transform.position,Mid(now)),30,r.id); Assert.True(r.GetComponent<NavMeshAgent>().isOnNavMesh); }
        Assert.AreEqual(0,host.Toll(Of("Merchant")),"His own people pay no toll");
        Assert.IsNull(host.Capture().Problem());
        yield return new WaitForSeconds(3);
        Assert.True(kin.All(r=>r.gameObject.activeSelf));
    }

    [UnityTest] public IEnumerator TheOldYardStaysAndTheHeroGoesToTheSich()
    {
        yield return null;
        Assert.AreEqual(-1,host.HomeLot);
        var hut=host.Buildings.First(b=>b.Lot==-1 && b.House); int slots=hut.Slots; hut.Improve(1); host.Store.Grow(hut.Slots-slots);
        host.Store.Add(Item.Wood,40);
        int wood=host.Store[Item.Wood], people=host.family.Count(r=>r.Lot==-1);
        Assert.IsNull(host.MoveRefuses(host.Hero,Side.Free));
        host.Relocate(host.Hero,host.TiesOf(host.Hero.Key),Side.Free);
        yield return new WaitForSeconds(1);
        int now=host.HomeLot;
        Assert.AreEqual(Side.Free,host.SideOf(now)); Assert.AreEqual(2,host.HouseLevel(now)); Assert.AreEqual(wood,host.Store[Item.Wood]);
        Assert.AreEqual(people,host.family.Count(r=>r.Lot==-1)); Assert.AreEqual(2,host.family.Count(r=>r.Lot==now && r.gameObject.activeSelf));
        Assert.True(host.HasChest); Assert.IsNull(host.Capture().Problem());
        // And on to the khan with everything.
        host.Relocate(host.Hero,host.TiesOf(host.Hero.Key),Side.Khan);
        yield return new WaitForSeconds(1);
        Assert.AreEqual(Side.Khan,host.SideOf(host.HomeLot)); Assert.AreEqual(2,host.HouseLevel(host.HomeLot)); Assert.AreEqual(wood,host.Store[Item.Wood]);
    }

    [UnityTest] public IEnumerator AGuestMovesTooAndTakesAField()
    {
        Guest("anna");
        yield return Until(()=>host.Visitors.Count==1,8);
        var v=host.Visitors[0];
        int lot=Free(Side.Host);
        Put(v,host.land.Rest(Mid(lot)));
        host.ServeSettle(v,lot);
        Assert.AreEqual(lot,host.HomeOf(v.Fighter));
        yield return null;
        host.Relocate(v.Fighter,host.TiesOf(v.Fighter.Key),Side.Khan);
        yield return new WaitForSeconds(1);
        int now=host.HomeOf(v.Fighter);
        Assert.AreEqual(Side.Khan,host.SideOf(now)); Assert.AreEqual(Side.Khan,v.Fighter.Side); Assert.IsNull(host.EstateAt(lot)); Assert.AreEqual(-1,host.HomeLot);
        Assert.True(host.Buildings.Any(b=>b.Lot==now && b.Rule.gift),"The chest came along");
        Assert.AreEqual(2,host.family.Count(r=>r.Lot==now && r.gameObject.activeSelf));
    }
}
