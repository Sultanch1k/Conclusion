using System.Collections;
using System.Linq;
using System.Reflection;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Game for eight families: the herds go about, run together and grow again out of sight.
public class HerdPlayTests
{
    const string Owner=HamletServer.Owner;
    HamletServer host;

    [UnitySetUp] public IEnumerator Open()
    {
        Time.timeScale=1;
        yield return SceneManager.LoadSceneAsync("MainWorld");
        yield return null;
        host=Object.FindAnyObjectByType<HamletServer>();
        yield return new WaitForSeconds(1.2f);
    }
    [TearDown] public void Close() { Time.timeScale=1; }

    void Stand(Vector3 p)
    {
        host.player.enabled=false;
        host.player.transform.position=host.land.Rest(p)+Vector3.up*.05f;
        host.player.enabled=true;
        Physics.SyncTransforms();
    }
    Prey[] Heads(Herd h)=>host.wild.Where(p=>p.herd==h.id).ToArray();
    Herd Deer=>host.herds.First(h=>Heads(h)[0].deer);
    static float Far(Vector3 a,Vector3 b) { a.y=b.y; return Vector3.Distance(a,b); }
    static void Late(Prey p) => typeof(Prey).GetField("goneAt",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(p,0d);

    [UnityTest] public IEnumerator EveryHomesteadHasGameNearBy()
    {
        var path=new NavMeshPath();
        foreach(var l in host.land.lots)
        {
            var home=host.land.Rest(new Vector3(l.at.x,0,l.at.y));
            // Beyond the old edge live animals of their own that keep to one place.
            if(System.Array.IndexOf(host.land.lots,l)>=10) { Assert.True(host.wild.Any(p=>!p.wolf && p.gameObject.activeSelf && Far(p.transform.position,home)<170),l.name+" has no game"); continue; }
            foreach(bool deer in new[]{true,false})
                Assert.True(host.herds.Any(h=>Heads(h)[0].deer==deer && h.glades.Any(g=>Far(new Vector3(g.x,0,g.y),home)<host.hunt.herds.reach)),l.name+(deer?" has no deer":" has no boar"));
            Assert.True(host.herds.Any(h=>Heads(h)[0].deer && h.glades.All(g=>Far(new Vector3(g.x,0,g.y),home)<host.hunt.herds.reach)),l.name+" sees its deer leave for good");
        }
        foreach(var p in host.wild.Where(p=>p.wolf)) Assert.AreEqual(48,p.GetComponent<PreyPose>().bow,"A far wolf bows its head like the others");
        foreach(var h in host.herds)
        {
            Assert.GreaterOrEqual(h.glades.Length,2);
            foreach(var g in h.glades)
            {
                var at=host.land.Rest(new Vector3(g.x,0,g.y));
                Assert.Less(host.land.LotAt(at),0,"A herd grazes on somebody's homestead");
                Assert.True(NavMesh.SamplePosition(at,out var hit,2,NavMesh.AllAreas) && NavMesh.CalculatePath(host.player.transform.position,hit.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete,$"No way to {g}");
            }
        }
        yield return null;
    }

    [UnityTest] public IEnumerator AHerdGoesToAnotherGlade()
    {
        var h=Deer;
        int was=h.at;
        Assert.GreaterOrEqual(was,0);
        foreach(var p in Heads(h)) Assert.Less(Far(p.transform.position,h.Place),14);
        h.until=0;
        yield return new WaitForSeconds(1.5f);
        Assert.AreNotEqual(was,h.at);
        Time.timeScale=6;
        for(float end=Time.time+90;Heads(h).Any(p=>Far(p.transform.position,h.Place)>14);) { Assert.Less(Time.time,end,"Somebody stayed behind"); yield return null; }
        Assert.True(Heads(h).All(p=>p.Mood==Mood.Calm));
    }

    [UnityTest] public IEnumerator OneFrightenedDeerTakesTheOthersAlong()
    {
        var h=Deer;
        var heads=Heads(h);
        var at=heads[0].transform.position;
        Stand(at+Vector3.right*6);
        int harm=host.Harmed;
        heads[0].Wound(5,host.Hero);
        Assert.True(heads.All(p=>p.Mood==Mood.Flee),string.Join(" ",heads.Select(p=>p.Mood)));
        Time.timeScale=3;
        for(float end=Time.time+40;heads.Any(p=>Far(p.transform.position,host.player.transform.position)<30 || p.Mood!=Mood.Calm);) { Assert.Less(Time.time,end,string.Join(" ",heads.Select(p=>p.Mood+" "+Far(p.transform.position,host.player.transform.position)))); yield return null; }
        Assert.Greater(heads.Max(p=>p.Hits),0);
        Assert.AreEqual(harm,host.Harmed,"Deer never fight");
        Assert.Less(heads.Max(p=>Far(p.transform.position,heads[0].transform.position)),25,"They stay together");
    }

    [UnityTest] public IEnumerator NewGameComesOutOfSight()
    {
        var h=Deer;
        var deer=Heads(h)[0];
        host.luck=()=>0;
        deer.Wound(1000,host.Hero);
        Assert.False(deer.Alive);
        Stand(deer.transform.position+Vector3.right*.8f);
        yield return null;
        int food=host.Bag[Item.Food], hide=host.Bag[Item.Hide];
        Assert.AreEqual(deer.transform,host.Nearby());
        host.Interact(Owner,deer.transform);
        Assert.AreEqual(food+5,host.Bag[Item.Food]);
        Assert.AreEqual(hide+1,host.Bag[Item.Hide]);
        Late(deer);
        yield return null; yield return null;
        Assert.False(deer.gameObject.activeSelf,"The carcass is gone");
        // The hero waits on the glade: nobody appears before his eyes. The others would lead the herd away from him.
        foreach(var p in Heads(h)) if(p!=deer) p.Wound(1000,false);
        Stand(h.Place);
        h.until=double.MaxValue;
        Late(deer);
        yield return new WaitForSeconds(.5f);
        Assert.False(deer.gameObject.activeSelf);
        Stand(Vector3.zero);
        yield return new WaitForSeconds(.5f);
        Assert.True(deer.Alive && deer.gameObject.activeSelf);
        Assert.Less(Far(deer.transform.position,h.Place),14);
        Assert.AreEqual(deer.Kind.health,deer.Health);
    }

    [UnityTest] public IEnumerator RelativesHuntDeerNearHome()
    {
        var man=host.family.First(r=>r.id=="Остап");
        foreach(var p in host.wild.Where(p=>p.Breed=="Boar")) p.Wound(1000,false);
        var game=host.Game(man);
        Assert.NotNull(game);
        Assert.True(game.deer);
        Assert.Less(host.FromHome(man,game),host.hunt.herds.reach);
        host.luck=()=>0;
        int food=host.Store[Item.Food], hide=host.Store[Item.Hide];
        Assert.True(host.Command(Owner,man,"Hunt"));
        Time.timeScale=4;
        for(float end=Time.time+240;host.Store[Item.Hide]==hide;) { Assert.Less(Time.time,end,man.Problem+" shots "+man.Shots); yield return null; }
        Assert.Greater(host.Store[Item.Food],food);
        // Far beyond the land of the family there is nothing for them.
        foreach(var p in host.wild.Where(p=>host.FromHome(man,p)<host.hunt.herds.reach)) p.Wound(1000,false);
        Assert.IsNull(host.Game(man));
    }
}
