using System;
using System.Collections;
using System.IO;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

// Block 40: the last campaign goes to the court of the king. The banner, the gate, the word, the duel in the ring, the storm.
public class CourtPlayTests : WirePlay
{
    const string Owner=HamletServer.Owner, Hetman="Богдан Хмельницький";
    WarRules War=>host.farm.war;
    WarNews Now=>host.Campaign;
    Trooper[] All=>host.wild.OfType<Trooper>().Where(t=>t is not Rover).ToArray();
    Trooper[] Out(Side side)=>All.Where(t=>t.side==side && t.gameObject.activeSelf && t.Alive).ToArray();
    Outpost Court=>War.posts.First(p=>p.id==HamletServer.Court);
    int At=>Array.IndexOf(War.posts,Court);
    float Clock=>(float)((host.Seconds/3600+8)%24);
    void Stand(Vector3 at,Vector3? look=null)
    {
        host.player.enabled=false;
        host.player.transform.position=host.land.Rest(at)+Vector3.up*.05f;
        if(look is {} l) { l.y=host.player.transform.position.y; host.player.transform.LookAt(l); }
        host.player.enabled=true;
        Physics.SyncTransforms();
    }
    IEnumerator Reopen(SaveData data)
    {
        Assert.IsNull(data.Problem());
        Link.Close();
        yield return Until(()=>!Link.Current && !GameObject.Find("Link"),5);
        var folder=Path.Combine(Application.temporaryCachePath,"war-"+Guid.NewGuid().ToString("N"));
        string usual=SaveFiles.Folder;
        SaveFiles.Automatic=false;
        SaveFiles.Folder=folder;
        new SaveFiles(folder).Write(data);
        SaveFiles.Automatic=true;
        yield return Load();
        SaveFiles.Automatic=false;
        SaveFiles.Folder=usual;
        Assert.True(host.Restored);
        Directory.Delete(folder,true);
    }
    // The other three posts are ours, the party stands before the gate.
    IEnumerator March3(bool all=true)
    {
        host.hunt=UnityEngine.Object.Instantiate(host.hunt); host.hunt.helpRange=0; host.hunt.raid.firstDay=9999;
        var data=host.Capture();
        if(all) foreach(var p in data.war.posts) if(p.id!=HamletServer.Court) p.side=Side.Host;
        yield return Reopen(data);
        host.hunt=UnityEngine.Object.Instantiate(host.hunt); host.hunt.helpRange=0; host.hunt.raid.firstDay=9999;
        for(int i=0;i<600 && Mathf.Abs(Clock-10)>.2f;i++) host.Advance(300);
        yield return null;
        var man=host.NeighbourNamed(Hetman);
        Stand(man.transform.position+man.transform.right*1.5f);
        yield return Until(()=>man.Seen,5);
        foreach(var h in host.Houses.Where(HamletServer.Leads)) host.RegardOf(host.Ties,h.Rule.id).opinion=War.leads+20;
        bool may=host.Speak(Owner,Parley.Lead,man,At);
        if(!all) { Assert.False(may,"The king is the last one"); yield break; }
        Assert.True(may,"Now the way to the king is open");
        Assert.AreEqual(HamletServer.Court,Now.goal);
        Stand(host.MusterOf(Side.Host)+Vector3.forward*3);
        for(int i=0;i<400 && Now.stage==March.Called;i++) { host.Advance(120); if(i%5==0) yield return null; }
        Assert.AreEqual(March.Way,Now.stage);
        Assert.AreEqual(War.courtSquad,Out(Side.Host).Length,"A greater party");
        Time.timeScale=5;
        float look=0;
        for(float end=Time.realtimeSinceStartup+110;Now.stage==March.Way && Time.realtimeSinceStartup<end;)
        {
            if(Time.time>look && Out(Side.Host).FirstOrDefault(t=>t.Attacks) is {} t) { look=Time.time+2; Stand(t.transform.position-t.transform.forward*5); }
            yield return null;
        }
        Assert.AreEqual(March.Fight,Now.stage,"They have come to the court");
        Time.timeScale=1;
        Assert.AreEqual(1,Now.court);
        var court=Object.FindAnyObjectByType<RoyalCourt>();
        yield return new WaitForSeconds(1.6f);
        Assert.True(court.bars.enabled,"The grille is down");
        Assert.True(host.Crowned.gameObject.activeSelf); Assert.Greater(host.Crowned.Whole,War.kingHealth-1);
        // Nobody touches him before the time comes.
        float health=host.Crowned.Health;
        host.Crowned.Wound(50,host.Hero);
        Assert.AreEqual(health,host.Crowned.Health); Assert.False(host.MayStrike(host.Hero,host.Crowned));
        foreach(var t in Out(Side.Crown).Where(t=>!t.royal)) t.Wound(1000,null);
        host.farm.war.second=0; host.farm.war.relief=.2f;
        var flag=host.SpotOf(Court);
        for(float end=Time.realtimeSinceStartup+60;Now.court==1 && Now.stage==March.Fight && Time.realtimeSinceStartup<end;)
        {
            Stand(flag+Vector3.right);
            foreach(var t in Out(Side.Crown).Where(t=>!t.royal)) t.Wound(1000,null);
            yield return null;
        }
        Assert.AreEqual(2,Now.court,"The banner is down, the gate opens");
        yield return new WaitForSeconds(.5f);
        Assert.False(court.bars.enabled);
        Assert.False(host.MayStrike(host.Hero,host.Crowned),"First a word");
    }
    IEnumerator Beside()
    {
        yield return new WaitForSeconds(2.5f);
        var king=host.Crowned.transform;
        Stand(king.position+king.forward*1.6f,king.position);
        yield return null; yield return null;
    }

    [UnityTest] public IEnumerator TheOneWhoLeadsBeatsTheKingInTheRing()
    {
        yield return March3();
        yield return Beside();
        Assert.AreEqual(host.Crowned.transform,host.Nearby(),"E is for the king");
        host.Interact(Owner,host.Crowned.transform);
        Assert.AreEqual(3,Now.court); Assert.True(host.MayStrike(host.Hero,host.Crowned));
        Assert.False(All.Where(t=>t is not King).Any(t=>host.MayStrike(host.Hero,t)),"Only the two of them");
        var king=host.Crowned; var ring=host.Within(0,15);
        int coins=host.Bag[Item.Coin];
        // The great blow: he lifts the sabre, whoever stays is hit.
        host.hunt.raid.skill=-99;
        bool lifted=false; float before=0;
        for(float end=Time.time+16;Time.time<end && !lifted;) { host.Hero.Health=100; before=host.Health; Stand(king.transform.position+king.transform.forward*1.7f,king.transform.position); yield return null; lifted=Now.sweep; }
        Assert.True(lifted,"He lifts it"); Assert.AreEqual(3,Now.court);
        host.Hero.Health=100;
        for(float end=Time.time+3;Now.sweep && Time.time<end;) { Stand(king.transform.position+king.transform.forward*2.8f,king.transform.position); yield return null; }
        Assert.Less(host.Health,90,"It is felt");
        // Whoever jumps away is safe.
        lifted=false;
        for(float end=Time.time+16;Time.time<end && !lifted;) { host.Hero.Health=100; Stand(king.transform.position+king.transform.forward*1.7f,king.transform.position); yield return null; lifted=Now.sweep; }
        Assert.True(lifted);
        host.Hero.Health=100;
        Stand(king.transform.position+(ring-king.transform.position).normalized*.1f+king.transform.forward*(War.sweepReach+1.6f),king.transform.position);
        for(float end=Time.time+3;Now.sweep && Time.time<end;) yield return null;
        Assert.Greater(host.Health,95,"A step back in time saves");
        Assert.AreEqual(3,Now.court);
        for(int i=0;i<200 && Now.stage==March.Fight;i++)
        {
            host.Hero.Health=100;
            Stand(king.transform.position+king.transform.forward*1.6f,king.transform.position);
            king.Wound(40,host.Hero);
            yield return new WaitForSeconds(.1f);
        }
        Assert.AreEqual(March.Peace,Now.stage); Assert.AreEqual(Side.Host,host.HolderOf(Court));
        Assert.True(king.Alive,"He yields, he is not killed");
        Assert.GreaterOrEqual(host.Bag[Item.Coin],coins+War.courtPay);
        yield return new WaitForSeconds(1);
        Assert.AreEqual(0,Now.court);
        // The file remembers it, and after some days he is back.
        var data=host.Capture(); Assert.IsNull(data.Problem());
        yield return Reopen(data);
        Assert.AreEqual(Side.Host,host.HolderOf(Court));
        for(int i=0;i<4000 && host.HolderOf(Court)!=Side.Crown;i++) { host.Advance(600); if(i%10==0) yield return null; }
        Assert.AreEqual(Side.Crown,host.HolderOf(Court));
    }

    [UnityTest] public IEnumerator TheStormBringsTheGuardOutOfThePalace()
    {
        yield return March3();
        host.Hero.Health=100;
        int before=Out(Side.Crown).Length;
        Assert.True(host.Command(Owner,WarOrder.Attack));
        yield return new WaitForSeconds(.4f);
        Assert.AreEqual(4,Now.court); Assert.Greater(Out(Side.Crown).Length,before-1); Assert.Greater(Now.theirs,4);
        Time.timeScale=2;
        yield return Until(()=>Out(Side.Host).Any(t=>t.Fights),20);
        Assert.True(Out(Side.Host).Any(t=>t.Fights));
        int calls=Out(Side.Crown).Length;
        var king=host.Crowned;
        king.Wound(king.Health-king.Whole*.45f,host.Hero);
        yield return new WaitForSeconds(.5f);
        Assert.Greater(Out(Side.Crown).Length,calls-2,"At half of his strength he calls the rest");
        Assert.Less(Now.king,.6f);
        Assert.True(host.Command(Owner,WarOrder.Retreat));
        yield return new WaitForSeconds(.6f);
        Assert.AreEqual(March.Peace,Now.stage); Assert.AreEqual(Side.Crown,host.HolderOf(Court));
        Assert.AreEqual(king.Whole,king.Health,1,"He is whole again");
    }

    [UnityTest] public IEnumerator InPeaceTheKingReceivesAndTheCourtIsTheLastGoal()
    {
        yield return March3(false);
        Stand(host.Within(0,12));
        yield return new WaitForSeconds(2);
        var court=Object.FindAnyObjectByType<RoyalCourt>();
        Assert.False(court.bars.enabled,"In peace the gate is open");
        Assert.True(host.Crowned.gameObject.activeSelf); Assert.AreEqual(5,All.Count(t=>t.royal && t.gameObject.activeSelf));
        Assert.True(court.GetComponentsInChildren<Renderer>().Length>10);
        var path=new NavMeshPath();
        NavMesh.SamplePosition(host.Within(0,-8),out var a,2,NavMesh.AllAreas); NavMesh.SamplePosition(host.Within(0,19),out var b,2,NavMesh.AllAreas);
        Assert.True(NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path)); Assert.AreEqual(NavMeshPathStatus.PathComplete,path.status);
        yield return Beside();
        Assert.AreEqual(host.Crowned.transform,host.Nearby());
        float health=host.Crowned.Health;
        host.Interact(Owner,host.Crowned.transform);
        yield return null;
        Assert.False(string.IsNullOrEmpty(host.WordsOf(host.Crowned)));
        host.Swing(Owner);
        yield return new WaitForSeconds(1.2f);
        Assert.AreEqual(health,host.Crowned.Health);
        // Without players nobody takes the king.
        for(int i=0;i<900;i++) { host.Advance(600); if(i%6==0) yield return null; }
        Assert.AreEqual(Side.Crown,host.HolderOf(Court));
    }
}
