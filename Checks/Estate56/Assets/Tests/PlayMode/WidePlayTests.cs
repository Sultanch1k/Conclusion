using System;
using System.Collections;
using System.IO;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

// Block 41: the larger land, its four new places, their papers and tolls, and the wire that reaches the far edge.
public class WidePlayTests : WirePlay
{
    const string Owner=HamletServer.Owner;
    static readonly string[] New={"Voivode","Prikaz","Streltsy","Merchant","Armourer","OrBey","Customs","Garrison","Herdsman","Bazaar","Kosh","Kurin","Forge","Abbot","Hospice"};
    FolkHouse Of(string id)=>host.Houses.First(h=>h.Rule.id==id);
    Neighbour[] People=>host.folk.Where(n=>host.HomeOf(n) is {} h && New.Contains(h.Rule.id)).ToArray();
    float Clock=>(float)((host.Seconds/3600+8)%24);
    void Stand(Vector3 at)
    {
        host.player.enabled=false;
        host.player.transform.position=host.land.Rest(at)+Vector3.up*.05f;
        host.player.enabled=true;
        Physics.SyncTransforms();
    }
    IEnumerator Day() { host.hunt=UnityEngine.Object.Instantiate(host.hunt); host.hunt.helpRange=0; host.hunt.raid.firstDay=9999; for(int i=0;i<600 && Mathf.Abs(Mathf.DeltaAngle(Clock*15,10*15))>1.3f;i++) host.Advance(300); yield return new WaitForSeconds(.5f); }
    IEnumerator Visit(Neighbour n)
    {
        for(int i=0;i<3;i++) { Stand(n.transform.position+n.transform.forward*1.5f); yield return new WaitForSeconds(.4f); }
        yield return Until(()=>n.Seen,5);
        Assert.True(n.Seen,n.called);
    }

    [UnityTest] public IEnumerator EveryNewHouseHasPeopleWithADayAndAWayToTheirPlaces()
    {
        yield return Day();
        Assert.AreEqual(400,host.land.half); Assert.AreEqual(800,host.land.chartSize);
        foreach(var id in New) Assert.True(People.Any(n=>n.home==id),id);
        Assert.AreEqual(host.folk.Length,host.folk.Select(n=>n.called).Distinct().Count(),"No name twice");
        foreach(var n in People) for(double at=0;at<86400;at+=3600) Assert.IsNotNull(n.Planned(at),n.called);
        var path=new NavMeshPath();
        foreach(var n in People) foreach(var s in n.day.SelectMany(d=>d.spots).Distinct())
        {
            Assert.True(NavMesh.SamplePosition(n.day[0].spots[0].transform.position,out var a,1.5f,NavMesh.AllAreas) & NavMesh.SamplePosition(s.transform.position,out var b,1.5f,NavMesh.AllAreas),n.called+" "+s.name);
            NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path);
            Assert.AreEqual(NavMeshPathStatus.PathComplete,path.status,n.called+" "+s.name);
        }
        foreach(var name in new[]{"Путивль","Ор-Капи","Кіш","Печерний монастир"}) Assert.True(host.land.places.Any(p=>p.name==name && p.chart),name);
        foreach(var p in host.wild.Where(x=>x is not Rover)) Assert.False(host.havens.Any(r=>r.Contains(new Vector2(p.transform.position.x,p.transform.position.z))),p.name+" lives in a town");
    }

    [UnityTest] public IEnumerator EachCountryTakesItsTollUntilItsPaperIsBought()
    {
        yield return Day();
        // The khan is an ally at the start, and allies pay nothing.
        Assert.AreEqual(0,host.Toll(Of("Bazaar"))); host.Between(Side.Host,Side.Khan).pact=Pact.None;
        foreach(var (desk,shop,side) in new[]{("Prikaz","Merchant",Side.Tsar),("Customs","Bazaar",Side.Khan)})
        {
            Assert.AreEqual(side,Of(desk).Rule.side);
            Assert.Greater(host.Toll(Of(shop)),0,shop);
            Assert.False(host.HasPaper(side));
            int right=Array.FindIndex(Of(desk).Rule.services,s=>s.kind==Favour.Citizen);
            var service=Of(desk).Rule.services[right];
            var man=People.First(n=>n.home==desk);
            yield return Visit(man);
            host.RegardOf(host.Ties,desk).opinion=service.trust;
            host.Hero.Bag.Add(Item.Coin,service.coins*2);
            Assert.True(host.Speak(Owner,Parley.Serve,man,right),desk);
            Assert.True(host.HasPaper(side)); Assert.AreEqual(0,host.Toll(Of(shop)),shop);
        }
        Assert.False(host.IsCitizen,"The town over the river has its own book");
        Assert.AreEqual(0,host.Toll(Of("Kurin"))); Assert.AreEqual(0,host.Toll(Of("Hospice")));
    }

    [UnityTest] public IEnumerator TheTaxOfANeighbourStaysInHisTreasury()
    {
        yield return Day();
        Assert.IsNotNull(host.State("Tsar")); Assert.IsNotNull(host.State("Khan"));
        var man=People.First(n=>n.home=="Bazaar");
        yield return Visit(man);
        host.State("Khan").tax=50;
        int before=host.State("Khan").coins, other=host.State("Host").coins;
        var h=Of("Bazaar"); int mutton=Array.FindIndex(h.Rule.services,s=>s.id=="Mutton");
        host.Hero.Bag.Add(Item.Coin,300);
        Assert.True(host.Speak(Owner,Parley.Serve,man,mutton));
        Assert.Greater(host.State("Khan").coins,before); Assert.AreEqual(other,host.State("Host").coins);
    }

    [Test] public void AManAtTheFarEdgeIsSeenWhereHeStands()
    {
        foreach(var at in new[]{new Vector3(396,3,-396),new Vector3(-420,-1.5f,420),new Vector3(.5f,0,-.25f)})
        {
            var a=new Look{at=at};
            using var m=new MemoryStream(); using(var w=new BinaryWriter(m,System.Text.Encoding.UTF8,true)) a.WritePlace(w);
            m.Position=0; using var r=new BinaryReader(m); var b=Look.ReadPlace(r);
            Assert.Less(Vector3.Distance(at,b.at),.03f,at.ToString());
        }
    }
}
