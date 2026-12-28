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

// What a player does with his own hands: chop, strike, aim, throw away. For the host and for a guest.
public class HandsPlayTests : WirePlay
{
    const string Owner=HamletServer.Owner;
    const byte DropWish=22, HewWish=23, HoldWish=2;
    void Approach(WorldSite s)
    {
        host.player.enabled=false;
        host.player.transform.position=s.access.position+Vector3.up*.03f;
        host.player.enabled=true;
        Physics.SyncTransforms();
    }
    void Calm() { foreach(var p in host.wild) p.gameObject.SetActive(false); }

    [UnityTest] public IEnumerator TheAxeWorksWhileTheButtonIsHeld()
    {
        Calm();
        var tree=Tree();
        Approach(tree);
        Assert.True(host.Equip(Owner,Item.Axe));
        yield return null;
        Assert.AreEqual(tree,host.Handy(host.Nearby()));
        Assert.True(host.Hew(Owner,true));
        Assert.AreEqual(tree,host.Work);
        // One click is one whole blow, then the work ends by itself.
        float start=Time.time;
        while(host.Work && Time.time-start<4) { host.Hew(Owner,false); yield return null; }
        Assert.That(Time.time-start,Is.InRange(.9f,1.6f));
        Assert.False(host.Hewing);
        yield return new WaitForSeconds(.5f);
        int wood=host.Bag[Item.Wood], left=tree.units;
        Assert.True(host.Hew(Owner,true));
        host.Advance(3601/(host.Rate(tree)*host.farm.workPace*host.farm.handPace));
        Assert.AreEqual(wood+1,host.Bag[Item.Wood]);
        Assert.AreEqual(left-1,tree.units);
        // The other tools do not fell trees, and E still starts a work that goes on alone.
        host.StopWork();
        host.Hew(Owner,false,true);
        host.Bag.Add(Item.Sabre,1);
        host.Equip(Owner,Item.Sabre);
        yield return new WaitForSeconds(.5f);
        Assert.False(host.Hew(Owner,true));
        host.Interact(Owner,tree.transform);
        yield return new WaitForSeconds(.3f);
        host.Hew(Owner,false);
        Assert.AreEqual(tree,host.Work);
    }

    [UnityTest] public IEnumerator AFastCalendarDoesNotFillTheBackpack()
    {
        Calm();
        var tree=Tree();
        tree.units=1000;
        Approach(tree);
        host.Equip(Owner,Item.Axe);
        yield return null;
        var got=new System.Collections.Generic.List<int>();
        foreach(int step in new[]{0,2})
        {
            host.SetPace(Owner,step);
            int wood=host.Bag[Item.Wood];
            Assert.True(host.Hew(Owner,true));
            // The same real minute at two speeds of the calendar.
            for(int i=0;i<60;i++) host.Advance(host.gameSecondsPerSecond*host.Speed);
            got.Add(host.Bag[Item.Wood]-wood);
            host.Hew(Owner,false,true);
            host.StopWork();
            yield return new WaitForSeconds(.4f);
        }
        Assert.That(got[0],Is.InRange(8,11),"About six seconds for a log with the plain axe");
        Assert.That(got[1],Is.InRange(got[0]-1,got[0]+1));
    }

    [UnityTest] public IEnumerator BlowIsShortAndTheLegsGoOn()
    {
        Calm();
        host.Equip(Owner,Item.Axe);
        var pose=host.player.GetComponent<VillagerPose>();
        yield return new WaitForSeconds(.3f);
        var body=pose.animator;
        int layer=body.GetLayerIndex("Blow");
        Assert.AreEqual(3,layer);
        Assert.AreEqual(0,body.GetLayerWeight(layer),.01f);
        Assert.True(host.Swing(Owner));
        float start=Time.time, most=0;
        while(Time.time-start<.3f) { most=Mathf.Max(most,body.GetLayerWeight(layer)); yield return null; }
        Assert.Greater(most,.95f);
        Assert.True(body.GetCurrentAnimatorStateInfo(layer).IsName("Hew"));
        Assert.AreEqual(VillagerPose.Motion.Move,pose.Current,"The legs are free");
        while(host.Hero.Striking) yield return null;
        Assert.Less(Time.time-start,.65f);
        yield return new WaitForSeconds(.3f);
        Assert.AreEqual(0,body.GetLayerWeight(layer),.01f);
        // The sabre goes there and back.
        host.Bag.Add(Item.Sabre,1);
        host.Equip(Owner,Item.Sabre);
        yield return new WaitForSeconds(.6f);
        var seen=new System.Collections.Generic.HashSet<string>();
        for(int i=0;i<2;i++)
        {
            Assert.True(host.Swing(Owner));
            yield return new WaitForSeconds(.25f);
            foreach(var n in new[]{"Slash","Back"}) if(body.GetCurrentAnimatorStateInfo(layer).IsName(n)) seen.Add(n);
            yield return new WaitForSeconds(host.hunt.sabreInterval-.2f);
        }
        Assert.AreEqual(2,seen.Count);
    }

    [UnityTest] public IEnumerator ArrowSentIntoTheSkyComesDownFar()
    {
        Calm();
        Assert.True(NavMesh.SamplePosition(new Vector3(0,0,-60),out var at,40,NavMesh.AllAreas));
        host.player.enabled=false;
        host.player.transform.position=at.position+Vector3.up*.05f;
        host.player.enabled=true;
        Physics.SyncTransforms();
        host.Equip(Owner,Item.Bow);
        var highest=new System.Collections.Generic.List<float>();
        foreach(float rise in new[]{0f,40f})
        {
            yield return new WaitForSeconds(host.hunt.bowInterval+.1f);
            // A way with nothing overhead.
            var way=Vector3.zero;
            for(int a=0;a<360 && way==Vector3.zero;a+=15)
            {
                var d=Quaternion.Euler(-rise,a,0)*Vector3.forward;
                if(!Physics.SphereCast(host.player.transform.position+Vector3.up*1.5f,.4f,d,out _,rise>0?25:12)) way=d;
            }
            Assert.AreNotEqual(Vector3.zero,way);
            host.Aim(Owner,way);
            Assert.True(host.Draw(Owner,true));
            for(float t=0;t<host.hunt.draw+.1f;t+=Time.deltaTime) { host.Aim(Owner,way); yield return null; }
            Assert.True(host.Release(Owner));
            yield return null;
            var arrow=Object.FindObjectsByType<ArrowFlight>().First(x=>!x.Landed);
            float top=0, begun=Time.time;
            while(arrow && !arrow.Landed && Time.time-begun<14) { top=Mathf.Max(top,arrow.transform.position.y); yield return null; }
            Assert.Less(Time.time-begun,13);
            highest.Add(top);
        }
        Assert.Less(highest[0],4);
        Assert.Greater(highest[1],25);
    }

    [UnityTest] public IEnumerator ThingsLieWhereTheyAreThrownAndGoToWhoeverTakesThem()
    {
        Calm();
        var g=Guest("anna");
        yield return Until(()=>host.Company.Count==1 && g.IsConnectedClient,10);
        var anna=host.Visitors.Find(v=>v.Id=="anna");
        Assert.True(NavMesh.SamplePosition(new Vector3(0,0,-12),out var at,8,NavMesh.AllAreas));
        host.player.enabled=false;
        host.player.transform.position=at.position+Vector3.up*.05f;
        host.player.enabled=true;
        Physics.SyncTransforms();
        host.Bag.Add(Item.Stone,7);
        int before=host.Bag[Item.Stone];
        Assert.False(host.Drop("other",Item.Stone,1));
        Assert.False(host.Drop(Owner,Item.Stone,before+1));
        Assert.False(host.Drop(Owner,Item.Stone,0));
        Assert.True(host.Drop(Owner,Item.Stone,5));
        Assert.AreEqual(before-5,host.Bag[Item.Stone]);
        var heap=host.Packs.Single();
        Assert.True(heap.Free);
        Assert.AreEqual(5,heap.Goods[Item.Stone]);
        Assert.True(host.Drop(Owner,Item.Stone,1));
        Assert.AreEqual(1,host.Packs.Count,"The same heap");
        // A world on the disk remembers it.
        yield return null;
        // The guest takes it and throws something of his own.
        Put(anna,heap.transform.position+Vector3.right*.8f);
        yield return new WaitForSeconds(.2f);
        int stones=anna.Bag[Item.Stone];
        Use(g,heap.name);
        yield return Until(()=>anna.Bag[Item.Stone]>stones,3);
        Assert.AreEqual(stones+6,anna.Bag[Item.Stone]);
        Assert.IsEmpty(host.Packs);
        yield return new WaitForSecondsRealtime(.3f);
        Tell(g,w=>{ w.Write(DropWish); w.Write((byte)Item.Stone); w.Write(9999); },"ask");
        yield return new WaitForSecondsRealtime(.3f);
        Assert.IsEmpty(host.Packs,"Nobody throws what he has not");
        Tell(g,w=>{ w.Write(DropWish); w.Write((byte)Item.Stone); w.Write(2); },"ask");
        yield return Until(()=>host.Packs.Count>0,3);
        Assert.AreEqual(2,host.Packs.Single().Goods[Item.Stone]);
        Assert.AreEqual(stones+4,anna.Bag[Item.Stone]);
        host.Advance(25*3600);
        Assert.IsEmpty(host.Packs,"Nothing lies there for ever");
    }

    [UnityTest] public IEnumerator LateReleaseLeavesTheHostsNewWorkAlone()
    {
        Calm();
        var tree=Tree();
        Approach(tree);
        Assert.True(host.Equip(Owner,Item.Axe));
        yield return null;
        Assert.True(host.Hew(Owner,true));
        Assert.AreEqual(tree,host.Work);
        host.Interact(Owner,tree.transform);
        Assert.IsNull(host.Work);
        host.Interact(Owner,tree.transform);
        Assert.AreEqual(tree,host.Work);
        host.Hew(Owner,false,true);
        Assert.AreEqual(tree,host.Work,"Releasing the old swing must not cancel E");
        Assert.False(host.Hewing);
    }

    [UnityTest] public IEnumerator LateReleaseLeavesTheGuestsNewWorkAlone()
    {
        Calm();
        var g=Guest("borys");
        yield return Until(()=>host.Company.Count==1 && g.IsConnectedClient,10);
        var visitor=host.Visitors.Find(v=>v.Id=="borys");
        var tree=Tree();
        Put(visitor,tree.access.position);
        yield return new WaitForSeconds(.2f);
        Tell(g,w=>{ w.Write(HoldWish); w.Write((byte)Item.Axe); },"ask");
        yield return Until(()=>visitor.InHand==Item.Axe,3);
        Assert.AreEqual(Item.Axe,visitor.InHand);
        Use(g,tree.name);
        yield return Until(()=>visitor.Work,3);
        Assert.AreEqual(tree,visitor.Work);
        Tell(g,w=>{ w.Write(HewWish); w.Write(""); },"ask");
        // The next ordered request confirms the host has processed the release.
        Tell(g,w=>{ w.Write(HoldWish); w.Write((byte)Item.Count); },"ask");
        yield return Until(()=>visitor.InHand==Item.Count,3);
        Assert.AreEqual(Item.Count,visitor.InHand);
        Assert.AreEqual(tree,visitor.Work,"A late release must not cancel E");
    }

    [UnityTest] public IEnumerator AGuestChopsWhileHeHolds()
    {
        Calm();
        var g=Guest("borys");
        yield return Until(()=>host.Company.Count==1 && g.IsConnectedClient,10);
        var borys=host.Visitors.Find(v=>v.Id=="borys");
        var tree=Tree();
        Put(borys,tree.access.position);
        yield return new WaitForSeconds(.2f);
        Tell(g,w=>{ w.Write(HewWish); w.Write(tree.name); },"ask");
        yield return new WaitForSecondsRealtime(.4f);
        Assert.IsNull(borys.Work,"Empty hands do not fell a tree");
        Tell(g,w=>{ w.Write(HoldWish); w.Write((byte)Item.Axe); },"ask");
        yield return Until(()=>borys.InHand==Item.Axe,3);
        Tell(g,w=>{ w.Write(HewWish); w.Write(tree.name); },"ask");
        yield return Until(()=>borys.Work,3);
        Assert.AreEqual(tree,borys.Work);
        int wood=borys.Bag[Item.Wood];
        host.Advance(3601/(host.Rate(tree)*host.farm.workPace*host.farm.handPace));
        Assert.AreEqual(wood+1,borys.Bag[Item.Wood]);
        Tell(g,w=>{ w.Write(HewWish); w.Write(""); },"ask");
        yield return Until(()=>!borys.Work,3);
        Assert.IsNull(borys.Work);
    }

    [UnityTest] public IEnumerator AnOldTreeOfTheYardFalls()
    {
        var tree=host.sites.First(s=>s.kind==SiteKind.Timber && s.Occupant==null && s.transform.Cast<Transform>().Any(c=>c.name=="Fir"));
        var fir=tree.transform.Cast<Transform>().First(c=>c.name=="Fir");
        yield return new WaitForSeconds(1.8f);
        Assert.IsEmpty(Object.FindObjectsByType<Falling>());
        Assert.True(fir.gameObject.activeSelf);
        tree.units=1;
        Assert.True(tree.TryReserve(Owner,Conclusion.AI.Act.Work,out _));
        Assert.True(tree.Extract(Owner,new Stock(5,20)));
        yield return null;
        Assert.False(fir.gameObject.activeSelf);
        var down=Object.FindObjectsByType<Falling>().Single();
        Assert.IsEmpty(down.GetComponentsInChildren<Collider>());
        yield return Until(()=>!down,15);
        Assert.True(!down,"It does not lie there for ever");
    }
}
