using System.Collections;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

public class ArmsPlayTests
{
    HamletServer host;
    const string Owner=HamletServer.Owner;
    [UnitySetUp] public IEnumerator Load()
    {
        yield return SceneManager.LoadSceneAsync("MainWorld");
        yield return null;
        host=Object.FindAnyObjectByType<HamletServer>();
        host.player.GetComponent<PlayerView>().enabled=false;
        host.hunt=Object.Instantiate(host.hunt);
    }
    void Stand(Vector3 at,Vector3 look)
    {
        host.player.enabled=false;
        look.y=0;
        host.player.transform.SetPositionAndRotation(at+Vector3.up*.05f,Quaternion.LookRotation(look));
        host.player.enabled=true;
        Physics.SyncTransforms();
    }
    // Open ground at a given distance, so that no tree decides the result.
    Vector3 Clear(Prey p,float far)
    {
        for(int a=0;a<360;a+=10)
        {
            var q=p.transform.position+Quaternion.Euler(0,a,0)*Vector3.forward*far;
            if(NavMesh.SamplePosition(q,out var g,.4f,NavMesh.AllAreas) && !Physics.CheckSphere(g.position+Vector3.up*1.4f,.6f) &&
                !Physics.Linecast(g.position+Vector3.up*1.45f,p.Heart) && !Physics.Linecast(g.position+Vector3.up*1.45f,p.transform.position+Vector3.up*.2f)) return g.position;
        }
        Assert.Fail("No clear ground around "+p.name);
        return default;
    }
    IEnumerator Fire(Prey p)
    {
        var way=p.Heart-(host.player.transform.position+Vector3.up*1.45f);
        host.Aim(Owner,way);
        Assert.True(host.Draw(Owner,true));
        yield return new WaitForSeconds(host.hunt.musketDraw+.1f);
        host.Aim(Owner,p.Heart-(host.player.transform.position+Vector3.up*1.45f));
        Assert.AreEqual(p,host.Sight(out _,out _));
        Assert.True(host.Release(Owner));
    }

    [UnityTest] public IEnumerator MusketSpendsPowderScaresAndLoadsInTheHands()
    {
        var boar=host.wild.First(p=>p.Breed=="Boar");
        host.luck=()=>.6;
        host.hunt.musketLoad=1.5f;
        host.Bag.Add(Item.Musket,1);
        Assert.True(host.Equip(Owner,Item.Musket));
        var at=Clear(boar,9);
        Stand(at,boar.transform.position-at);
        Assert.False(host.Draw(Owner,true),"No bullet and no powder");
        host.Bag.Add(Item.Bullet,3);
        host.Bag.Add(Item.Powder,3);
        yield return Fire(boar);
        Assert.AreEqual((2,2),(host.Bag[Item.Bullet],host.Bag[Item.Powder]));
        Assert.AreEqual(boar.Kind.health-45,boar.Health,.01f);
        Assert.False(host.Draw(Owner,true),"Empty barrel");
        // Put away, it does not load itself.
        host.Equip(Owner,Item.Axe);
        float load=host.Load;
        yield return new WaitForSeconds(.5f);
        Assert.AreEqual(load,host.Load);
        host.Equip(Owner,Item.Musket);
        yield return new WaitForSeconds(1.8f);
        Assert.AreEqual(1,host.Load);
    }

    [UnityTest] public IEnumerator ShotsScareWolvesButNotTheBear()
    {
        var wolf=host.wild.First(p=>p.wolf);
        var bear=host.wild.First(p=>p.bear);
        host.hunt.scare=1;
        yield return null;
        wolf.Startle(wolf.transform.position+Vector3.forward);
        bear.Startle(bear.transform.position+Vector3.forward);
        Assert.AreEqual(Mood.Flee,wolf.Mood);
        Assert.AreEqual(Mood.Calm,bear.Mood);
    }

    [UnityTest] public IEnumerator BearHitsHardArmourHelpsAndTheSabreBeatsTheAxe()
    {
        var bear=host.wild.First(p=>p.bear);
        Assert.AreEqual((200f,25f,2f,3,12),(bear.Kind.health,bear.Kind.damage,bear.Kind.interval,bear.Loot,bear.More));
        host.luck=()=>.6;
        host.hunt.helpRange=0;
        host.hunt.mendPerSecond=0;
        host.Harm(25,bear);
        Assert.AreEqual(75,host.Health,.01f);
        Assert.False(host.Wear(Owner,true),"Nothing to wear");
        host.Bag.Add(Item.Armour,1);
        Assert.True(host.Wear(Owner,true));
        host.Harm(25,bear);
        Assert.AreEqual(55,host.Health,.01f);
        yield return null;
        Assert.AreEqual("Hero_Armour",host.player.GetComponent<VillagerPose>().visual.outfit.name);
        host.Bag.Add(Item.Sabre,1);
        host.Equip(Owner,Item.Sabre);
        bear.Agent.enabled=false;
        var at=Clear(bear,1.9f);
        bear.transform.rotation=Quaternion.LookRotation(at-bear.transform.position);
        Stand(at,bear.transform.position-at);
        Assert.True(host.Swing(Owner));
        yield return new WaitForSeconds(.9f);
        Assert.AreEqual(200-host.hunt.sabreDamage,bear.Health,.01f);
        host.Equip(Owner,Item.Count);
        yield return new WaitForSeconds(.5f);
        Stand(at,bear.transform.position-at);
        Assert.True(host.Swing(Owner),"Fists");
        yield return new WaitForSeconds(.9f);
        Assert.AreEqual(200-host.hunt.sabreDamage-host.hunt.fistDamage,bear.Health,.01f);
        bear.Wound(1000,true);
        yield return null;
        host.Interact(Owner,bear.transform);
        Assert.AreEqual((3,12),(host.Bag[Item.Hide],host.Bag[Item.Food]));
    }

    [UnityTest] public IEnumerator CoverLowersTheChance()
    {
        var boar=host.wild.First(p=>p.Breed=="Boar");
        var at=Clear(boar,9);
        yield return null;
        var eye=at+Vector3.up*1.45f;
        Assert.AreEqual(0,host.Cover(eye,boar));
        var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
        void Raise(float height) { wall.transform.localScale=new Vector3(3,height,.1f); var side=(at-boar.transform.position).normalized; wall.transform.SetPositionAndRotation(boar.transform.position+side*1.1f+Vector3.up*height/2,Quaternion.LookRotation(side)); Physics.SyncTransforms(); }
        Raise(.45f);
        Assert.AreEqual(20,host.Cover(eye,boar));
        Raise(.85f);
        Assert.AreEqual(40,host.Cover(eye,boar));
        Raise(3);
        Assert.AreEqual(-1,host.Cover(eye,boar));
        Object.Destroy(wall);
    }

    [UnityTest] public IEnumerator OnlyOwnedWeaponsShowOnTheBeltAndTheSaveKeepsThem()
    {
        host.Bag.Add(Item.Musket,1);
        host.Bag.Add(Item.Armour,1);
        host.Wear(Owner,true);
        host.Equip(Owner,Item.Musket);
        yield return null;
        var d=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(host.Capture()));
        Assert.IsNull(d.Problem());
        Assert.True(d.hero.worn);
        Assert.AreEqual("Musket",d.hero.hand);
        Assert.AreEqual(1,JsonUtility.FromJson<SaveData>("{\"hero\":{\"health\":5}}").hero.load,"Older files have a loaded musket");
        Assert.AreEqual(12,d.animals.First(a=>a.id.StartsWith("Bear")).more);
    }
}
