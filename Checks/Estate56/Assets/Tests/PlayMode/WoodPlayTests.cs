using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Conclusion.AI;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

public class WoodPlayTests : WirePlay
{
    const string Owner=HamletServer.Owner;
    readonly List<int> found=new();
    int[] All(SiteKind what,Vector3 at,float range) { found.Clear(); host.Woods.Collect(what,at,range,found); return found.OrderBy(i=>Vector3.Distance(host.Woods.Place(i),at)).ToArray(); }
    void Stand(Vector3 at)
    {
        host.player.enabled=false;
        host.player.transform.position=at+Vector3.up*.05f;
        host.player.enabled=true;
        Physics.SyncTransforms();
    }
    static Vector3 Beside(HamletServer h,int id,float turn=0)
    {
        for(int i=0;i<8;i++)
            if(NavMesh.SamplePosition(h.Woods.Place(id)+Quaternion.Euler(0,turn+i*45,0)*Vector3.forward*(h.Woods.Girth(id)+.7f),out var hit,.4f,NavMesh.AllAreas)) return hit.position;
        return h.Woods.Place(id)+Vector3.forward;
    }

    [UnityTest] public IEnumerator EveryHomesteadHasWoodBerriesAndStoneWithinReach()
    {
        yield return null;
        var path=new NavMeshPath();
        foreach(var lot in host.land.lots)
        {
            Assert.True(NavMesh.SamplePosition(host.land.Rest(new Vector3(lot.at.x,0,lot.at.y)),out var home,2,NavMesh.AllAreas),lot.name);
            int Reached(SiteKind what,float range,int enough)
            {
                int n=0;
                foreach(int id in All(what,home.position,range))
                    if(NavMesh.CalculatePath(home.position,Beside(host,id),NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete && ++n==enough) break;
                return n;
            }
            int trees=All(SiteKind.Timber,home.position,60).Length, bushes=All(SiteKind.Berries,home.position,60).Length, near=All(SiteKind.Berries,home.position,130).Length, rocks=All(SiteKind.Stone,home.position,130).Length;
            Debug.Log($"WOOD {lot.name}: trees {trees}, bushes {bushes} and {near}, boulders {rocks}");
            // The steppe of the khan has less wood.
            int least=lot.side==Side.Khan?15:40;
            Assert.AreEqual(least,Reached(SiteKind.Timber,60,least),lot.name);
            Assert.GreaterOrEqual(Reached(SiteKind.Berries,130,8),8,lot.name);
            Assert.GreaterOrEqual(Reached(SiteKind.Stone,130,2),2,lot.name);
        }
    }

    [UnityTest] public IEnumerator AnyTreeFallsAndGrowsAgain()
    {
        var woods=host.Woods;
        host.Store.Add(Item.Axe,1);
        int id=All(SiteKind.Timber,Vector3.zero,60).First(i=>host.sites.All(s=>Vector3.Distance(s.access.position,woods.Place(i))>5));
        Stand(Beside(host,id));
        yield return null;
        var near=host.Nearby();
        Assert.IsNotNull(near);
        var tree=near.GetComponent<WorldSite>();
        id=tree.Wild;
        Assert.GreaterOrEqual(id,0);
        Assert.AreEqual(Item.Wood,tree.Product);
        int full=woods.Of(id).units;
        Assert.AreEqual(full,tree.units);
        int wood=host.Bag[Item.Wood];
        StringAssert.Contains("ресурсу",host.Interact(Owner,near));
        Assert.AreSame(tree,host.Work);
        yield return null;
        Assert.AreSame(near,host.Nearby(),"The tree in work stays the one that is meant");
        for(int i=0;i<200 && host.Work;i++) host.Advance(60);
        Assert.AreEqual(wood+full,host.Bag[Item.Wood]);
        Assert.IsNull(host.Work);
        Assert.True(woods.Gone(id));
        Assert.AreEqual(1,woods.Felled);
        yield return null;
        Assert.AreNotSame(near,host.Nearby(),"A stump gives nothing");
        var trunk=woods.GetComponentsInChildren<CapsuleCollider>().OrderBy(c=>Vector2.Distance(new(c.center.x,c.center.z),new(woods.Place(id).x,woods.Place(id).z))).First();
        Assert.Less(trunk.height,.7f);
        // It does not come back around somebody who stands there, and comes back when he is gone.
        host.Advance(woods.Of(id).hours*3600+600);
        Assert.True(woods.Gone(id));
        Stand(Vector3.zero);
        host.Advance(120);
        Assert.False(woods.Gone(id));
        Assert.Greater(trunk.height,2);
        Assert.AreEqual(full,host.Wild(id).units);
        // One of the family two steps away does not hide the tree, one who stands close is the one that is meant.
        Stand(Beside(host,id));
        var man=host.family[1];
        man.Agent.enabled=false;
        man.transform.position=host.player.transform.position+(host.player.transform.position-woods.Place(id)).normalized*1.9f;
        Physics.SyncTransforms();
        Assert.True(host.Nearby().TryGetComponent<WorldSite>(out _),"The tree");
        man.transform.position=host.player.transform.position+(host.player.transform.position-woods.Place(id)).normalized*.8f;
        Assert.AreSame(man.transform,host.Nearby());
    }

    [UnityTest] public IEnumerator BushesAndBouldersAreWorkedToo()
    {
        foreach(var (what,item,units) in new[]{(SiteKind.Berries,Item.Food,3),(SiteKind.Stone,Item.Stone,6)})
        {
            int id=All(what,Vector3.zero,200).First(i=>host.sites.All(s=>Vector3.Distance(s.access.position,host.Woods.Place(i))>5) && All(SiteKind.Timber,host.Woods.Place(i),3).Length==0);
            Stand(Beside(host,id));
            yield return null;
            var near=host.Nearby();
            Assert.IsNotNull(near,what.ToString());
            Assert.AreEqual(id,near.GetComponent<WorldSite>().Wild);
            int had=host.Bag[item];
            host.Interact(Owner,near);
            for(int i=0;i<900 && host.Work;i++) host.Advance(60);
            Assert.AreEqual(had+units,host.Bag[item],what.ToString());
            Assert.True(host.Woods.Gone(id));
        }
    }

    [UnityTest] public IEnumerator AGuestCutsAndEverybodyIsTold()
    {
        var g=Guest("anna");
        yield return Until(()=>host.Company.Count==1 && g.IsConnectedClient,10);
        var v=host.Visitors[0];
        var ids=All(SiteKind.Timber,Vector3.zero,70);
        int id=ids[0], far=ids[^1];
        Put(v,Beside(host,id));
        // Neither a tree that is far nor one that does not exist.
        foreach(var name in new[]{"Wild "+far,"Wild 999999","Wild -1","Wild x","Wild "})
        {
            Use(g,name);
            yield return new WaitForSeconds(.2f);
            Assert.IsNull(v.Work,name);
        }
        Use(g,"Wild "+id);
        yield return Until(()=>v.Work,3);
        Assert.AreEqual(id,v.Work.Wild);
        int wood=v.Bag[Item.Wood];
        for(int i=0;i<200 && v.Work;i++) host.Advance(60);
        Assert.AreEqual(wood+host.Woods.Of(id).units,v.Bag[Item.Wood]);
        var land=host.Survey();
        CollectionAssert.Contains(land.cut.Where((_,i)=>i%2==0),id);
        // A thousand trees more still make a short letter.
        foreach(int i in All(SiteKind.Timber,Vector3.zero,400).Where(i=>!host.Woods.Gone(i)).Take(1000)) host.Woods.Cut(i,host.Seconds+i*37%345600,host.Seconds);
        Assert.Less(Link.Weight(JsonUtility.ToJson(host.Survey()))-Link.Weight(JsonUtility.ToJson(land)),7000);
    }

    [UnityTest] public IEnumerator TwoRelativesNeverTakeOneTree()
    {
        yield return null;
        foreach(var r in host.family) { host.Command(Owner,r,nameof(SiteKind.Timber)); }
        foreach(var s in host.sites) if(s.kind==SiteKind.Timber) s.units=0;
        Time.timeScale=4;
        yield return Until(()=>host.family.Take(2).All(r=>r.ActiveSite && r.ActiveSite.Wild>=0),60);
        foreach(var r in host.family.Take(2)) Assert.True(r.ActiveSite && r.ActiveSite.Wild>=0,r.Name+" "+r.Problem+" "+r.Brain.Current);
        Assert.AreNotSame(host.family[0].ActiveSite,host.family[1].ActiveSite);
        foreach(var r in host.family.Take(2)) Assert.Less(Vector3.Distance(r.transform.position,host.Pantry.access.position),host.homeRange+2);
        int cut=host.Woods.Felled;
        yield return Until(()=>host.Woods.Felled>=cut+2,60);
        Assert.GreaterOrEqual(host.Woods.Felled,cut+2,"They go on to the next tree");
    }
}
