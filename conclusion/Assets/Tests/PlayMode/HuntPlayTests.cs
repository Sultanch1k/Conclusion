using System.Collections;
using System.Linq;
using Conclusion.AI;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class HuntPlayTests
{
    HamletServer host;
    const string Owner=HamletServer.Owner;
    [UnitySetUp] public IEnumerator Load()
    {
        yield return SceneManager.LoadSceneAsync("MainWorld");
        yield return null;
        host=Object.FindAnyObjectByType<HamletServer>();
        host.player.GetComponent<PlayerView>().enabled=false;
    }
    void Stand(Vector3 at)
    {
        host.player.enabled=false;
        host.player.transform.position=at+Vector3.up*.05f;
        host.player.enabled=true;
        Physics.SyncTransforms();
    }
    Vector3 ClearSpot(Prey p,float far)
    {
        for(int i=0;i<24;i++)
        {
            var at=p.transform.position+Quaternion.Euler(0,i*15,0)*Vector3.forward*far;
            if(!Physics.CheckSphere(at+Vector3.up,.6f) && HamletServer.Sees(at+Vector3.up*1.45f,p)) return at;
        }
        Assert.Fail("No clear spot");
        return default;
    }
    IEnumerator Shoot(Prey p)
    {
        for(float end=Time.time+4;!host.Draw(Owner,true);) { Assert.Less(Time.time,end); yield return null; }
        while(host.DrawShare<1) yield return null;
        host.Aim(Owner,p.Heart-(host.player.transform.position+Vector3.up*1.45f));
        Assert.True(host.Release(Owner));
        yield return new WaitForSeconds(1);
    }

    [UnityTest] public IEnumerator BowTakesABoarAndGivesFood()
    {
        var boar=host.wild.First(p=>!p.wolf);
        int arrows=host.Bag[Item.Arrow], food=host.Bag[Item.Food];
        host.luck=()=>0;
        Assert.False(host.Draw(Owner,true),"The bow is not in the hand");
        Assert.True(host.Equip(Owner,Item.Bow));
        Assert.False(host.Draw("other",true));
        Assert.True(host.Draw(Owner,true));
        Assert.False(host.Release(Owner),"Released too early");
        Assert.AreEqual(arrows,host.Bag[Item.Arrow]);
        Stand(ClearSpot(boar,7));
        yield return Shoot(boar);
        Assert.AreEqual(arrows-1,host.Bag[Item.Arrow]);
        Assert.AreEqual(76,boar.Health,.01f);
        boar.Wound(1000,true);
        Assert.False(boar.Alive);
        yield return null;
        Stand(boar.transform.position+Vector3.right*.8f);
        yield return null;
        Assert.AreEqual(boar.transform,host.Nearby());
        host.Interact(Owner,boar.transform);
        Assert.AreEqual(food+8,host.Bag[Item.Food]);
        Assert.AreEqual(arrows,host.Bag[Item.Arrow],"The arrow comes back");
        Assert.True(host.HasHunted);
    }

    [UnityTest] public IEnumerator AMissHurtsNobody()
    {
        var boar=host.wild.First(p=>!p.wolf);
        host.luck=()=>.999;
        host.Equip(Owner,Item.Bow);
        Stand(ClearSpot(boar,9));
        yield return Shoot(boar);
        Assert.IsEmpty(host.wild.Where(p=>Mathf.Abs(p.Health-p.Whole)>.01f).Select(p=>p.name+" "+p.Health+" of "+p.Whole));
    }

    [UnityTest] public IEnumerator WolfAttacksButNotInTheYard()
    {
        var wolf=host.wild.First(p=>p.wolf);
        Stand(ClearSpot(wolf,3));
        for(float end=Time.time+10;host.Harmed==0;) { Assert.Less(Time.time,end,wolf.Mood.ToString()); yield return null; }
        Assert.LessOrEqual(host.Health,90);
        Stand(new Vector3(0,0,0));
        yield return new WaitForSeconds(3);
        int before=host.Harmed;
        Assert.True(host.wild.Where(p=>p.wolf).All(p=>p.Mood is not (Mood.Chase or Mood.Attack)));
        yield return new WaitForSeconds(2);
        Assert.AreEqual(before,host.Harmed);
    }

    [UnityTest] public IEnumerator FamilyLiftsTheWoundedHero()
    {
        Stand(host.family[0].transform.position+Vector3.right*1.5f);
        host.Harm(1000,null);
        Assert.True(host.Downed);
        Assert.AreEqual(0,host.Health);
        for(float end=Time.time+30;host.Downed;) { Assert.Less(Time.time,end); yield return null; }
        Assert.AreEqual(host.hunt.reviveHealth,host.Health,.5f);
        host.Equip(Owner,Item.Count);
        host.Bag.Add(Item.Food,1);
        Assert.True(host.Equip(Owner,Item.Food));
        float was=host.Health;
        Assert.True(host.Eat(Owner));
        Assert.AreEqual(was+host.hunt.mealHealth,host.Health,.01f);
    }

    [UnityTest] public IEnumerator RelativeHuntsWithTheSpareBow()
    {
        var man=host.family.First(r=>r.id=="Остап");
        host.luck=()=>0;
        int arrows=host.Store[Item.Arrow];
        Assert.True(host.Command(Owner,man,"Hunt"));
        for(float end=Time.time+90;man.Shots==0;) { Assert.Less(Time.time,end,man.Problem); yield return null; }
        yield return new WaitForSeconds(1);
        Assert.Less(host.Store[Item.Arrow],arrows);
        Assert.True(host.wild.Any(p=>!p.wolf && p.Health<p.Kind.health));
        Assert.True(host.wild.Where(p=>p.wolf).All(p=>p.Health==p.Kind.health));
    }

    [UnityTest] public IEnumerator RelativeNearbyDefendsTheHero([Values(true,false)] bool bow)
    {
        var man=host.family.First(r=>r.id=="Остап");
        var boar=host.wild.First(p=>!p.wolf);
        if(!bow) host.Store.Take(Item.Bow,host.Store[Item.Bow]);
        host.hunt=Object.Instantiate(host.hunt); // the hero must survive this
        host.luck=()=>.5;
        var spot=ClearSpot(boar,5);
        Stand(spot);
        man.Agent.Warp(ClearSpot(boar,bow?9:4));
        Assert.IsNull(host.Foe(man));
        boar.Wound(20,true);
        for(float end=Time.time+25;boar.Health>79.9f || man.Defending==false && boar.Health==80;)
        {
            Assert.Less(Time.time,end,$"{boar.Mood} {man.Brain.Current} {man.Problem}");
            if(boar.Mood is not (Mood.Chase or Mood.Attack)) boar.TroubleUntil=Time.time+1; // the animal keeps bothering the hero
            yield return null;
        }
        Assert.Less(boar.Health,80);
        Assert.AreEqual(bow,man.Shots>0);
        boar.Wound(1000,false,man);
        for(float end=Time.time+5;man.Defending;) { Assert.Less(Time.time,end); yield return null; }
        Assert.AreEqual(boar.Kind.amount,boar.Loot,"The kill stays for the hero");
        for(float end=Time.time+5;man.Brain.Current==Act.Defend;) { Assert.Less(Time.time,end); yield return null; }
    }

    [UnityTest] public IEnumerator OnlyACompanionJoinsTheHunt()
    {
        var boar=host.wild.First(p=>!p.wolf);
        Stand(ClearSpot(boar,6));
        foreach(var r in host.family) r.Agent.Warp(host.player.transform.position+Vector3.right);
        Assert.True(host.Command(Owner,host.family[0],"Follow"));
        boar.MarkedUntil=Time.time+5;
        Assert.AreEqual(boar,host.Foe(host.family[0]));
        Assert.IsNull(host.Foe(host.family[1]));
        yield return null;
    }

    [UnityTest] public IEnumerator ThePackComesToTheForestWorker()
    {
        var wolf=host.wild.First(p=>p.wolf);
        Stand(new Vector3(-11,0,-15.5f));
        host.SetPace(Owner,2);
        for(float end=Time.time+100;host.Harmed==0;)
        {
            Assert.Less(Time.time,end,$"wolf at {wolf.transform.position} {wolf.Mood}");
            Assert.False(host.wild.Any(p=>p.wolf && p.Mood==Mood.Calm && host.InYard(p.transform.position)),"The pack goes around the yard");
            yield return null;
        }
        Assert.Greater(host.wild.Where(p=>p.wolf).Max(p=>p.Howls),0);
    }
}
