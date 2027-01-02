using System;
using System.Collections;
using System.IO;
using System.Linq;
using Conclusion.AI;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

// LOGIC Р1: people fall, lift one another, lose a fight together and wake up at home. Nobody dies.
public class DownfallPlayTests
{
    HamletServer host;
    Bandit[] robbers;
    const string Owner=HamletServer.Owner;

    [UnitySetUp] public IEnumerator Load() { yield return Open(); }
    IEnumerator Open()
    {
        yield return SceneManager.LoadSceneAsync("MainWorld");
        yield return null;
        host=Object.FindAnyObjectByType<HamletServer>();
        host.player.GetComponent<PlayerView>().enabled=false;
        host.hunt=Object.Instantiate(host.hunt);
        robbers=host.wild.OfType<Bandit>().Where(b=>b is not Trooper).ToArray();
    }
    Relative Man(string id)=>host.family.First(r=>r.id==id);
    void Stand(Vector3 at)
    {
        host.player.enabled=false;
        host.player.transform.position=at+Vector3.up*.05f;
        host.player.enabled=true;
        Physics.SyncTransforms();
    }
    void Strike(Relative r) => host.Needs.ApplyDamage(r.State,1000);
    static IEnumerator Until(Func<bool> done,float seconds,string what) { for(float end=Time.time+seconds;!done();) { Assert.Less(Time.time,end,what); yield return null; } }
    int[] Sum() => Enumerable.Range(0,(int)Item.Count).Select(i=>host.Bag[(Item)i]+host.Packs.Sum(b=>b.Goods[(Item)i])).ToArray();

    [UnityTest] public IEnumerator SettledHostGetsHelpFromHisOwnFamilyAcrossTheRiver()
    {
        int lot=Array.FindIndex(host.land.lots,l=>l.side==Side.Crown);
        Assert.GreaterOrEqual(lot,0);
        HamletServer.Chosen=new Beginning{side=Side.Crown,lot=lot};
        yield return Open();
        Assert.AreEqual(lot,host.HomeLot);
        Stand(new Vector3(-110,0,-80));
        var own=host.family.Where(r=>r.Lot==lot).ToArray();
        Assert.AreEqual(2,own.Length);
        Assert.True(own.All(r=>Vector3.Distance(r.transform.position,host.player.transform.position)>host.farm.home.neighbours));
        host.Harm(1000,null);
        Assert.True(host.Downed);
        yield return null;
        yield return null;
        Assert.True(own.Any(r=>host.Charge(r)==host.Self),"His relatives come even beyond the neighbours' range");
    }

    [UnityTest] public IEnumerator OldYardOwnerKeepsHisHomeAfterAnOath()
    {
        Assert.AreEqual(-1,host.HomeLot);
        host.Hero.Side=Side.Crown;
        Stand(host.square.position);
        foreach(var r in host.family) Strike(r);
        host.Harm(1000,null);
        Assert.True(host.Downed);
        yield return Until(()=>!host.Downed,host.hunt.defeat.hopeless+5,"back at home");
        Assert.Less(Vector3.Distance(host.player.transform.position,host.Hearth(-1).access.position),30,"An oath does not move the old yard");
    }

    [UnityTest] public IEnumerator TheHeroLiftsAFallenRelative()
    {
        Relative r=Man("Остап"), other=Man("Оксана");
        other.Agent.enabled=false;
        Stand(r.transform.position+Vector3.right*1.5f);
        float opinion=r.Nature.Opinion;
        Strike(r);
        yield return null;
        yield return null;
        Assert.True(r.Plight.Down);
        Assert.True(host.IsFallen(r.transform));
        Assert.False(host.Command(Owner,r,"Follow"),"The wounded take no orders");
        Assert.False(host.Talk(Owner,r));
        var at=r.transform.position;
        yield return new WaitForSeconds(1);
        Assert.Less(Vector3.Distance(at,r.transform.position),.1f);
        Assert.AreEqual(Act.None,r.Brain.Current);
        Assert.AreEqual(0,r.State.Health);
        Assert.AreSame(r.transform,host.Nearby());
        host.Interact(Owner,r.transform);
        Assert.AreEqual("Остап",host.Lifting?.name);
        yield return new WaitForSeconds(1);
        // A step breaks the help, it has to be taken up again.
        host.MoveIntent(Owner,Vector3.right*.01f,false);
        yield return null;
        Assert.IsNull(host.Lifting);
        host.Interact(Owner,r.transform);
        yield return Until(()=>!r.Plight.Down,host.hunt.reviveSeconds+2,"lift");
        Assert.AreEqual(Life.Recovering,r.Plight.State);
        Assert.AreEqual(host.hunt.reviveHealth,r.State.Health,1);
        Assert.Greater(r.Nature.Opinion,opinion+3);
        yield return Until(()=>r.Brain.Current!=Act.None,5,"goes on living");
        Assert.True(host.Command(Owner,r,"Follow"));
    }

    [UnityTest] public IEnumerator RelativesLiftEachOtherButNotUnderBlows()
    {
        Relative r=Man("Остап"), other=Man("Оксана");
        Stand(new Vector3(20,0,-20));
        other.Agent.Warp(r.transform.position+Vector3.right*5);
        host.hunt.helpRange=0;
        host.hunt.raid.staySeconds=60;
        host.hunt.raid.sack=1000;
        host.StartRaid(1,0);
        var thief=robbers[0];
        thief.Agent.Warp(r.transform.position+Vector3.forward*3);
        Strike(r);
        yield return null;
        yield return null;
        Assert.AreSame(r.Plight,host.Charge(other));
        for(float end=Time.time+2;Time.time<end;)
        {
            if(thief.Alive) thief.Agent.Warp(r.transform.position+Vector3.forward*3);
            other.Agent.Warp(r.transform.position+Vector3.right*5);
            yield return null;
        }
        Assert.True(r.Plight.Down);
        host.hunt.defeat.peril=0;
        yield return Until(()=>!r.Plight.Down,15,"lift "+other.Brain.Current);
        Assert.IsNull(other.Tending);
        yield return Until(()=>!other.Rescuing,2,"done helping");
    }

    [UnityTest] public IEnumerator TheWholeGroupFallsAndWakesAtHomeWithoutItsBelongings()
    {
        Relative r=Man("Остап"), far=Man("Оксана");
        far.Agent.enabled=false;
        var place=new Vector3(3,0,-5);
        Stand(place);
        r.Agent.Warp(place+Vector3.right*2);
        host.Bag.Add(Item.Wood,7);
        host.Equip(Owner,Item.Axe);
        host.StartRaid(1,0);
        int[] before=Sum();
        host.Bag.Add(Item.Armour,1);
        Assert.True(host.Wear(Owner,true));
        float began=Time.time;
        int coins=host.Bag[Item.Coin], store=Enumerable.Range(0,(int)Item.Count).Sum(i=>host.Store[(Item)i]);
        double xp=host.PracticeOf(null,Skill.Mining), when=host.Seconds;
        float reputation=host.Reputation;
        Strike(r);
        host.Harm(1000,null);
        Assert.True(host.Downed);
        yield return Until(()=>host.Veil>0,host.hunt.defeat.hopeless+2,"defeat");
        yield return Until(()=>host.Veil>=1,3,"dark");
        yield return null;
        Assert.AreEqual(1,host.Defeats);
        Assert.True(robbers.All(b=>!b.gameObject.activeSelf || b.Doing==Bandit.Plan.Leave),"The robbers go away");
        Assert.False(host.Downed);
        Assert.AreEqual(Life.Recovering,host.Self.State);
        Assert.True(host.Helpless);
        Assert.False(host.Swing(Owner));
        CollectionAssert.AreEqual(before,Sum(),"Only the worn armour is lost, nothing is doubled");
        Assert.False(host.Armoured);
        Assert.AreEqual(0,host.Bag[Item.Coin]);
        Assert.AreEqual(0,host.Bag[Item.Axe],"The thing from the hand lies there too");
        var pack=host.Packs.Single();
        Assert.AreEqual(1,pack.Goods[Item.Axe]);
        Assert.AreEqual(coins,pack.Goods[Item.Coin]);
        Assert.Less(Vector3.Distance(pack.transform.position,place),2.6f);
        Assert.NotNull(host.SickBed);
        Assert.False(r.Plight.Down);
        yield return Until(()=>!host.Helpless,10,"wake");
        Assert.AreEqual(0,host.Veil);
        Assert.IsNull(host.SickBed);
        Assert.Less(Time.time-began,host.hunt.defeat.hopeless+8,"A few seconds and not hours");
        Assert.Less(host.Seconds-when,3600);
        Assert.GreaterOrEqual(host.Health,host.hunt.defeat.bedHealth-1);
        Assert.GreaterOrEqual(r.State.Health,host.hunt.defeat.bedHealth-1);
        Assert.GreaterOrEqual(Enumerable.Range(0,(int)Item.Count).Sum(i=>host.Store[(Item)i]),store-12,"The stores are not touched, people only eat");
        Assert.AreEqual(xp,host.PracticeOf(null,Skill.Mining));
        Assert.AreEqual(reputation,host.Reputation);
        // The way back.
        Stand(pack.transform.position+Vector3.right);
        yield return null;
        Assert.AreSame(pack.transform,host.Nearby());
        host.Interact(Owner,pack.transform);
        CollectionAssert.AreEqual(before,Sum());
        Assert.AreEqual(coins,host.Bag[Item.Coin]);
        Assert.IsEmpty(host.Packs);
    }

    [UnityTest] public IEnumerator ArmourWearsOutAndBreaks()
    {
        host.Bag.Add(Item.Armour,2);
        Assert.True(host.Wear(Owner,true));
        host.hunt.armourStrength=10;
        host.Harm(25,null);
        Assert.AreEqual(80,host.Health,.6f);
        Assert.AreEqual(.5f,host.Hero.ArmourLeft,.01f);
        Assert.True(host.Armoured);
        host.Harm(25,null);
        Assert.False(host.Armoured,"Broken");
        Assert.AreEqual(1,host.Bag[Item.Armour],"Only the broken one is gone");
        Assert.AreEqual(1,host.Hero.ArmourLeft);
        float was=host.Health;
        host.Harm(25,null);
        Assert.AreEqual(was-25,host.Health,.6f);
        yield return null;
    }

    [UnityTest] public IEnumerator OrdinaryHarmNeverKills()
    {
        // Help comes slowly here, so that everybody is struck again and again.
        host.hunt.defeat.hopeless=host.hunt.defeat.kinWaits=.5f;
        host.hunt.defeat.fade=host.hunt.defeat.pass=host.hunt.defeat.wake=.1f;
        host.hunt.graceSeconds=0;
        for(int k=0;k<5;k++)
        {
            foreach(var r in host.family) Strike(r);
            host.Harm(5000,null);
            for(int i=0;i<4;i++) { yield return null; host.Harm(5000,null); foreach(var r in host.family) if(!r.Plight.Down) Strike(r); }
            foreach(var p in host.family.Select(r=>r.Plight).Append(host.Self)) Assert.That(p.State,Is.EqualTo(Life.Downed));
            yield return Until(()=>!host.Helpless && host.family.All(r=>!r.Plight.Down),10,"round "+k);
        }
        Assert.AreEqual(5,host.Defeats);
        Assert.True(host.family.All(r=>r && r.State.Health>0));
        Assert.LessOrEqual(host.Packs.Count,2,"Nothing to lose twice");
    }

    [UnityTest] public IEnumerator HungerBringsDownButDoesNotKill()
    {
        var r=Man("Остап");
        host.Store.Take(Item.Food,host.Store[Item.Food]);
        host.Needs.ApplyDamage(r.State,r.State.Health-1);
        host.hunt.defeat.kinWaits=1;
        Man("Оксана").Agent.enabled=false;
        host.Advance(3600*60);
        yield return null;
        yield return null;
        Assert.True(r.Plight.Down);
        yield return Until(()=>!r.Plight.Down,4,"carried home");
        Assert.Greater(r.State.Health,0);
    }

    [UnityTest] public IEnumerator TheWoundedAndTheirThingsSurviveLoading()
    {
        string usual=SaveFiles.Folder, folder=Path.Combine(Path.GetTempPath(),"conclusion-fall-"+Guid.NewGuid().ToString("N"));
        SaveFiles.Folder=folder;
        SaveFiles.Automatic=true;
        try
        {
            yield return Open();
            foreach(var x in host.family) x.Agent.enabled=false;
            var r=Man("Остап");
            var pack=host.Leave(host.Bag,Owner,"Я",new Vector3(3,0,-5));
            int coins=pack.Goods[Item.Coin], arrows=pack.Goods[Item.Arrow];
            Assert.Greater(coins,0);
            Strike(r);
            yield return null;
            yield return null;
            Assert.True(r.Plight.Down);
            Assert.True(host.Save(Owner));
            yield return Open();
            Assert.True(host.Restored);
            foreach(var x in host.family) x.Agent.enabled=false;
            yield return null;
            Assert.True(Man("Остап").Plight.Down);
            var back=host.Packs.Single();
            Assert.AreEqual(coins,back.Goods[Item.Coin]);
            Assert.AreEqual(arrows,back.Goods[Item.Arrow]);
            Assert.AreEqual(0,host.Bag[Item.Coin]);
            Assert.True(host.Mine(back));
        }
        finally
        {
            SaveFiles.Automatic=false;
            SaveFiles.Folder=usual;
            if(Directory.Exists(folder)) Directory.Delete(folder,true);
        }
    }
}
