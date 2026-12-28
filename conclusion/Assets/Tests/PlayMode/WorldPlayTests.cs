using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Conclusion.AI;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

// The big country around the hamlet.
public class WorldPlayTests
{
    HamletServer host;
    Lands land;
    const string Owner=HamletServer.Owner;
    [UnitySetUp] public IEnumerator Load()
    {
        yield return SceneManager.LoadSceneAsync("MainWorld");
        yield return null;
        host=Object.FindAnyObjectByType<HamletServer>();
        land=host.land;
        host.player.GetComponent<PlayerView>().enabled=false;
    }
    [TearDown] public void Normal() => Time.timeScale=1;
    void Stand(Vector3 at)
    {
        host.player.enabled=false;
        host.player.transform.position=at+Vector3.up*.05f;
        host.player.enabled=true;
        Physics.SyncTransforms();
    }
    static Vector3 Flat(Vector3 v) { v.y=0; return v; }
    // Walks straight with the same steps as a player and gives the way that was really made.
    IEnumerator Walk(Vector3 way,float metres,System.Action<float> made)
    {
        var from=host.player.transform.position;
        way=Flat(way).normalized;
        for(float t=0;t<metres/host.sprint;t+=Time.deltaTime) { host.MoveIntent(Owner,way,true); yield return null; }
        made(Vector3.Dot(host.player.transform.position-from,way));
    }

    [UnityTest] public IEnumerator EveryPlaceHasGroundAndARoadHome()
    {
        yield return null;
        Assert.GreaterOrEqual(land.half,200);
        Assert.AreEqual(27,land.lots.Length);
        Assert.NotNull(land.chart);
        Assert.AreEqual(land.places.Length,land.places.Select(p=>p.name).Distinct().Count(),"Every name once");
        Assert.True(NavMesh.SamplePosition(host.player.transform.position,out var home,2,NavMesh.AllAreas));
        var path=new NavMeshPath();
        // The search of the engine gives up on very long ways, so a road may lead over places that are already known.
        var known=new List<Vector3>{home.position};
        void Reach(string what,Vector3 at,float spread)
        {
            Assert.True(NavMesh.SamplePosition(at,out var end,spread,NavMesh.AllAreas),what+" has no ground "+at);
            bool Road(Vector3 a,Vector3 b)=>NavMesh.CalculatePath(a,b,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete;
            Assert.True(known.OrderBy(k=>(k-end.position).sqrMagnitude).Any(k=>Road(k,end.position)) || Road(home.position,end.position),what+" cannot be reached "+at);
            known.Add(end.position);
        }
        foreach(var l in land.lots)
        {
            Reach(l.name,land.Rest(new Vector3(l.at.x,0,l.at.y)),1.5f);
            Reach(l.name+" gate",land.Rest(new Vector3(l.gate.x,0,l.gate.y)),1.5f);
            // A homestead needs level and free ground.
            for(int i=-1;i<2;i++) for(int j=-1;j<2;j++)
            {
                var at=land.Rest(new Vector3(l.at.x+i*l.half.x*.8f,0,l.at.y+j*l.half.y*.8f));
                Assert.Less(at.y,.25f,l.name+" is not level "+at);
                Assert.False(Physics.CheckSphere(at+Vector3.up*1.2f,.8f),l.name+" is not free "+at);
            }
        }
        foreach(var s in host.sites.Where(s=>s.kind!=SiteKind.Bed)) Reach(s.name,s.access.position,1.2f);
        foreach(var p in host.wild.Where(p=>p.gameObject.activeSelf)) Reach(p.name,p.transform.position,2);
    }

    [UnityTest] public IEnumerator NobodyWalksOutOfTheWorldOrIntoTheRiver()
    {
        Time.timeScale=2;
        float made=0;
        foreach(var (at,way) in new[]{(new Vector3(190,0,25),Vector3.right),(new Vector3(-190,0,-20),Vector3.left),(new Vector3(30,0,190),Vector3.forward),(new Vector3(25,0,-190),Vector3.back)})
        {
            Stand(land.Rest(at));
            yield return Walk(way,40,m=>made=m);
            var p=host.player.transform.position;
            Assert.Less(Mathf.Max(Mathf.Abs(p.x),Mathf.Abs(p.z)),land.half+1.5f,"Out of the world from "+at);
            Assert.Greater(p.y,land.Height(p)-.3f,"Fell through the ground at "+p);
        }
        // The bridge carries over the river, the water beside it does not.
        Stand(land.Rest(new Vector3(82,0,12)));
        yield return Walk(Vector3.right,25,m=>made=m);
        Assert.Greater(made,22,"The bridge is closed");
        Assert.Greater(host.player.transform.position.y,-.2f);
        Stand(land.Rest(new Vector3(82,0,30)));
        yield return Walk(Vector3.right,30,m=>made=m);
        Assert.Less(made,20,"Walked over deep water to "+host.player.transform.position);
        // The ford.
        var ford=land.places.First(p=>p.name=="Брід").at;
        Stand(land.Rest(new Vector3(ford.x-13,0,ford.y)));
        yield return Walk(Vector3.right,26,m=>made=m);
        Assert.Greater(made,21,"The ford is closed");
    }

    [UnityTest] public IEnumerator TrunksAreSolidAndTheHeroStandsOnHills()
    {
        yield return null;
        var trunk=land.GetComponentsInChildren<CapsuleCollider>().Where(c=>c.name=="Trunks").OrderBy(c=>(c.center-new Vector3(-75,0,-110)).sqrMagnitude).First();
        var at=Flat(trunk.center);
        float made=0;
        Stand(land.Rest(at+Vector3.left*2));
        yield return Walk(Vector3.right,2.2f,m=>made=m);
        Assert.Greater(Vector3.Distance(Flat(host.player.transform.position),at),trunk.radius*.9f,"Walked into the trunk");
        var kurgan=land.places.First(p=>p.name=="Козацька могила").at;
        Stand(land.Rest(new Vector3(kurgan.x,0,kurgan.y+16)));
        float low=host.player.transform.position.y;
        yield return Walk(Vector3.back,15,m=>made=m);
        Assert.Greater(host.player.transform.position.y,low+1.5f,"The kurgan cannot be climbed");
    }

    [UnityTest] public IEnumerator RelativesWorkNearHomeAndAPlayerFarAway()
    {
        yield return null;
        foreach(var kind in new[]{SiteKind.Timber,SiteKind.Berries})
        {
            var s=host.Closest(host.family[1],kind,Act.Work);
            Assert.NotNull(s,kind.ToString());
            Assert.Less(Vector3.Distance(s.access.position,host.Pantry.access.position),host.homeRange,kind.ToString());
        }
        var far=host.sites.Where(s=>s.Product==Item.Coal && s.units>0).OrderByDescending(s=>Flat(s.access.position).magnitude).First();
        Assert.Greater(Flat(far.access.position).magnitude,90,"The quarry is far away");
        Stand(far.access.position);
        yield return null;
        int had=host.Bag[Item.Coal];
        host.Interact(Owner,far.transform);
        Assert.AreEqual(far,host.Work);
        Time.timeScale=6;
        for(float end=Time.time+90;host.Bag[Item.Coal]==had && Time.time<end;) yield return null;
        Assert.Greater(host.Bag[Item.Coal],had,"Nothing was dug");
    }

    [UnityTest] public IEnumerator FarHerdsKeepTheirPlace()
    {
        yield return null;
        var far=host.wild.Where(p=>p.herd>0 && p.Alive).ToArray();
        Assert.Greater(far.Length,12);
        var from=far.ToDictionary(p=>p,p=>p.transform.position);
        Time.timeScale=8;
        yield return new WaitForSeconds(60);
        Assert.True(far.Any(p=>Vector3.Distance(p.transform.position,from[p])>1),"Nobody moves");
        foreach(var p in far) Assert.Less(Vector3.Distance(p.transform.position,from[p]),60,p.name+" left its land");
        foreach(var p in far) Assert.Less(Mathf.Abs(p.transform.position.y-land.Rest(p.transform.position).y),.6f,p.name+" is not on the ground");
        // Tasks of the hamlet never count the wolves of a far forest.
        Assert.True(host.wild.Any(p=>p.wolf && p.herd==0) && host.wild.Any(p=>p.wolf && p.herd>0));
    }

    [UnityTest] public IEnumerator TheMapKnowsWhereTheHeroStands()
    {
        var hud=Object.FindAnyObjectByType<GameHud>();
        yield return null;
        Assert.AreEqual(new Vector2(.5f,.5f),land.OnChart(Vector3.zero));
        Assert.Greater(land.OnChart(new Vector3(0,0,100)).y,.6f,"North is up");
        Assert.AreEqual("Хутір",land.At(host.player.transform.position)?.name);
        var lot=land.lots[0];
        Stand(land.Rest(new Vector3(lot.at.x,0,lot.at.y)));
        yield return null;
        Assert.AreEqual(lot.name,land.At(host.player.transform.position)?.name);
        hud.Toggle(GameHud.Panel.Map);
        yield return null;
        yield return null;
        var root=hud.Document.rootVisualElement;
        Assert.AreEqual(lot.name,root.Q<Label>(className:"subtitle").text);
        Assert.AreEqual(land.places.Count(p=>p.chart),root.Query<Label>(className:"place-name").ToList().Count(l=>!l.ClassListContains("fort-name")));
        Assert.NotNull(root.Q(className:"me"));
        hud.Toggle(GameHud.Panel.Map);
        Assert.AreEqual(GameHud.Panel.None,hud.Shown);
    }
}
