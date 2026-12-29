using System;
using System.Collections;
using System.IO;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

// Block 35: a leader calls, a party gathers and walks to a post, both sides fight and the flag changes. Nobody dies for good.
public class WarPlayTests : WirePlay
{
    const string Owner=HamletServer.Owner, Hetman="Богдан Хмельницький";
    WarRules War=>host.farm.war;
    WarNews Now=>host.Campaign;
    Trooper[] All=>host.wild.OfType<Trooper>().Where(t=>t is not Rover).ToArray();
    Trooper[] Out(Side side)=>All.Where(t=>t.side==side && t.gameObject.activeSelf).ToArray();
    Outpost Post(string id)=>War.posts.First(p=>p.id==id);
    float Clock=>(float)((host.Seconds/3600+8)%24);
    void Stand(Vector3 at)
    {
        host.player.enabled=false;
        host.player.transform.position=host.land.Rest(at)+Vector3.up*.05f;
        host.player.enabled=true;
        Physics.SyncTransforms();
    }
    IEnumerator Visit(string who)
    {
        for(int i=0;i<600 && Mathf.Abs(Clock-10)>.2f;i++) host.Advance(300);
        yield return null;
        var t=host.NeighbourNamed(who).transform;
        Stand(t.position+Quaternion.Euler(0,t.eulerAngles.y+100,0)*Vector3.forward*1.5f);
        yield return Until(()=>host.NeighbourNamed(who).Seen,5);
        yield return null;
    }
    void Trusted(float opinion) { foreach(var h in host.Houses.Where(HamletServer.Leads)) host.RegardOf(host.Ties,h.Rule.id).opinion=opinion; }
    void Safe() { host.hunt=UnityEngine.Object.Instantiate(host.hunt); host.hunt.helpRange=0; host.hunt.raid.firstDay=9999; }
    // The clock goes on to the hour of the start, the party walks by itself.
    IEnumerator Go(float speed=4)
    {
        Stand(host.MusterOf(Now.side)+Vector3.forward*3);
        for(int i=0;i<400 && Now.stage==March.Called;i++) { host.Advance(120); if(i%5==0) yield return null; }
        Assert.AreEqual(March.Way,Now.stage);
        Time.timeScale=speed;
    }
    IEnumerator Follow(float seconds,March stage)
    {
        float look=0;
        for(float end=Time.realtimeSinceStartup+seconds;Now.stage==stage && Time.realtimeSinceStartup<end;)
        {
            if(Time.time>look && Out(Now.side).FirstOrDefault(t=>t.Attacks) is {} t) { look=Time.time+2; Stand(t.transform.position-t.transform.forward*5); }
            yield return null;
        }
    }

    [UnityTest] public IEnumerator TheHetmanCallsAndAPostChangesHands()
    {
        Safe();
        Assert.AreEqual(39,All.Length); Assert.True(All.All(t=>!t.gameObject.activeSelf),"At first nobody is about");
        Assert.AreEqual(1,host.Held(Side.Host)); Assert.AreEqual(3,host.Held(Side.Crown));
        Assert.AreEqual(4,Object.FindObjectsByType<PostView>(FindObjectsSortMode.None).Length);
        for(int i=0;i<400 && Now.stage==March.Peace;i++) { host.Advance(600); yield return null; }
        Assert.AreEqual(March.Called,Now.stage); Assert.AreEqual(Side.Host,Now.side); Assert.AreEqual("Ford",Now.goal,"The nearest one");
        double start=Now.at;
        yield return Visit(Hetman);
        if(Now.stage!=March.Called || Now.at!=start) for(int i=0;i<900 && !(Now.stage==March.Called && Now.side==Side.Host);i++) { host.Advance(300); yield return null; }
        Assert.AreEqual(March.Called,Now.stage);
        var ford=host.Goal;
        yield return null;
        var man=host.NeighbourNamed(Hetman);
        Stand(man.transform.position+man.transform.right*1.5f);
        yield return Until(()=>man.Seen,5);
        Assert.True(host.Speak(Owner,Parley.Enlist,man)); Assert.True(Now.joined);
        Assert.True(host.Speak(Owner,Parley.Enlist,man)); Assert.False(Now.joined,"He may change his mind");
        Assert.True(host.Speak(Owner,Parley.Enlist,man));
        int coins=host.Bag[Item.Coin];
        float liked=host.RegardOf(host.Ties,"Hetman").opinion;
        yield return Go();
        Assert.AreEqual(War.squad,Out(Side.Host).Length); Assert.False(Now.leads);
        yield return Follow(70,March.Way);
        Assert.AreEqual(March.Fight,Now.stage,"They have come");
        Assert.Less(Vector3.Distance(Out(Side.Host)[0].transform.position,host.SpotOf(ford)),45);
        Assert.AreEqual(War.guard,Now.theirs);
        // The odds are helped a little, the walls of the fight are the same.
        foreach(var t in Out(Side.Crown)) t.Wound(t.Health-5,null);
        host.farm.war.second=0;
        Stand(host.SpotOf(ford)+Quaternion.Euler(0,ford.turn,0)*Vector3.forward*20);
        yield return Until(()=>Now.stage!=March.Fight,100);
        Assert.AreEqual(March.Peace,Now.stage);
        Debug.Log($"WAR ford is {host.HolderOf(ford)} coins {host.Bag[Item.Coin]-coins} regard {host.RegardOf(host.Ties,"Hetman").opinion-liked}");
        Assert.AreEqual(Side.Host,host.HolderOf(ford)); Assert.AreEqual(2,host.Held(Side.Host));
        Assert.GreaterOrEqual(host.Bag[Item.Coin],coins+War.pay); Assert.Greater(host.RegardOf(host.Ties,"Hetman").opinion,liked);
        Assert.Greater(Now.next,host.Seconds,"They rest");
        yield return new WaitForSeconds(3);
        Assert.Greater(Out(Side.Host).Count(t=>t.Alive),0,"Those who won stay by the flag");
        // The flag and the file know it.
        Assert.True(Object.FindObjectsByType<PostView>(FindObjectsSortMode.None).First(v=>v.id==ford.id).flags[0].gameObject.activeSelf);
        Time.timeScale=1;
        var data=host.Capture();
        yield return Reopen(data);
        Assert.AreEqual(Side.Host,host.HolderOf(Post(ford.id))); Assert.AreEqual(March.Peace,Now.stage);
        Assert.True(All.Where(t=>t.gameObject.activeSelf).All(t=>Vector3.Distance(t.transform.position,host.SpotOf(Post(ford.id)))<20));
    }

    [UnityTest] public IEnumerator ATrustedOneLeadsHoldsLiftsAndCallsBack()
    {
        Safe();
        yield return Visit(Hetman);
        var man=host.NeighbourNamed(Hetman);
        int fork=Array.FindIndex(War.posts,p=>p.id=="Ford");
        Trusted(War.leads-5);
        Assert.False(host.Speak(Owner,Parley.Lead,man,fork),"Trust comes first");
        Trusted(War.leads+5);
        Assert.False(host.Speak(Owner,Parley.Lead,man,Array.FindIndex(War.posts,p=>p.id=="Hill")),"It is ours already");
        Assert.True(host.Speak(Owner,Parley.Lead,man,fork));
        Assert.AreEqual(March.Called,Now.stage); Assert.True(Now.joined);
        Assert.False(host.Speak(Owner,Parley.Enlist,man),"The one who called cannot stay at home");
        Assert.False(host.Command(Owner,WarOrder.Attack),"Not yet");
        yield return Go();
        Assert.True(Now.leads);
        // Nobody strikes his own.
        Assert.False(host.CanRaise(Out(Side.Host)[0]));
        yield return Follow(70,March.Way);
        Assert.AreEqual(March.Fight,Now.stage);
        Time.timeScale=2;
        // They keep the line until the word.
        Stand(host.MusterOf(Side.Host));
        yield return new WaitForSeconds(6);
        Assert.AreEqual(WarOrder.Hold,Now.order); Assert.AreEqual(War.squad,Now.ours); Assert.AreEqual(War.guard,Now.theirs);
        var hurt=Out(Side.Host).Last();
        hurt.Wound(500,null);
        yield return null;
        Assert.AreEqual(War.squad-1,Now.ours); Assert.True(host.CanRaise(hurt));
        Stand(hurt.transform.position+Vector3.right*1.2f);
        host.Interact(Owner,hurt.transform);
        yield return null;
        Assert.True(hurt.Alive); Assert.AreEqual(War.squad,Now.ours);
        Assert.True(host.Command(Owner,WarOrder.Attack)); Assert.AreEqual(WarOrder.Attack,Now.order);
        yield return Until(()=>Out(Side.Host).Any(t=>t.Fights) || Now.stage!=March.Fight,20);
        Assert.AreEqual(March.Fight,Now.stage);
        Assert.True(host.Command(Owner,WarOrder.Retreat));
        yield return new WaitForSeconds(.5f);
        Assert.AreEqual(March.Peace,Now.stage); Assert.AreEqual(Side.Crown,host.HolderOf(Post("Ford")));
        Time.timeScale=4;
        yield return Until(()=>!Out(Side.Host).Any(t=>t.Alive),25);
        Assert.AreEqual(0,Out(Side.Host).Count(t=>t.Alive),"They have gone home");
    }

    [UnityTest] public IEnumerator ThePostCallsForHelpAndTheFlagTakesTime()
    {
        Safe();
        yield return Visit(Hetman);
        Trusted(War.leads+5);
        Assert.True(host.Speak(Owner,Parley.Lead,host.NeighbourNamed(Hetman),Array.FindIndex(War.posts,p=>p.id=="Ford")));
        yield return Go();
        yield return Follow(70,March.Way);
        Assert.AreEqual(March.Fight,Now.stage);
        Time.timeScale=1;
        var flag=host.SpotOf(host.Goal);
        // One player: the usual number, but better men, and a sergeant among them.
        var first=Out(Side.Crown);
        Assert.AreEqual(War.guard,first.Length);
        Assert.True(first.All(t=>t.Whole>t.Kind.health*1.1f && t.Force>1)); Assert.AreEqual(1,first.Count(t=>t.Elder));
        Assert.Greater(first.First(t=>t.Elder).Whole,first.First(t=>!t.Elder).Whole*1.5f);
        Assert.False(Now.relief);
        // Half of them fall, the horn calls.
        foreach(var t in first.Take(3)) t.Wound(1000,null);
        yield return new WaitForSeconds(.3f);
        Assert.True(Now.relief,"The horn");
        foreach(var t in first.Skip(3)) t.Wound(1000,null);
        // The party keeps its line far from the flag, so that nobody meets the second wave on the way.
        host.farm.war.ponder=999;
        host.hunt.raid.skill=-99;
        Stand(flag+Vector3.right);
        yield return new WaitForSeconds(War.relief+.6f);
        Assert.AreEqual(March.Fight,Now.stage,"The flag is not theirs yet"); Assert.Less(Now.taken,1);
        var second=Out(Side.Crown).Where(t=>t.Stands).ToArray();
        Assert.AreEqual(War.second+1,second.Length);
        Assert.True(second.All(t=>Vector3.Distance(t.transform.position,flag)>15),"They come from afar");
        yield return Until(()=>second.Any(t=>Vector3.Distance(t.transform.position,flag)<16),25);
        Assert.True(second.Any(t=>Vector3.Distance(t.transform.position,flag)<16),"They reach the flag");
        foreach(var t in second) t.Wound(1000,null);
        yield return null;
        float from=Time.time;
        for(float end=Time.realtimeSinceStartup+40;Now.stage==March.Fight && Time.realtimeSinceStartup<end;) { Stand(flag+Vector3.right); yield return null; }
        Assert.AreEqual(March.Peace,Now.stage); Assert.AreEqual(Side.Host,host.HolderOf(Post("Ford")));
        Assert.Greater(Time.time-from,2,"It has to be held");
        yield return new WaitForSeconds(1);
        Assert.False(Now.relief);
        Assert.True(Out(Side.Host).All(t=>t.Whole==t.Kind.health));
    }

    [UnityTest] public IEnumerator InPeaceTheGuardsStandAndNobodyStrikesThem()
    {
        Safe();
        foreach(var p in War.posts)
        {
            Stand(host.SpotOf(p)+Quaternion.Euler(0,p.turn,0)*Vector3.forward*14);
            yield return new WaitForSeconds(1.4f);
            var men=Out(p.side).Where(t=>!t.royal).ToArray();
            int watch=p.id==HamletServer.Court?War.courtGuard:War.guard;
            Assert.AreEqual(watch,men.Count(t=>Vector3.Distance(t.transform.position,host.SpotOf(p))<9),p.id);
            Assert.AreEqual(watch,All.Count(t=>t.gameObject.activeSelf && !t.royal),"Only one post is alive at a time");
            float health=host.Health;
            Stand(men[0].transform.position+men[0].transform.forward*1.4f);
            host.player.transform.LookAt(men[0].transform.position);
            host.Swing(Owner);
            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(men[0].Kind.health,men[0].Health,p.id); Assert.AreEqual(health,host.Health); Assert.False(men.Any(t=>t.Fights));
        }
        Stand(new Vector3(-150,0,52));
        yield return new WaitForSeconds(1.4f);
        Assert.AreEqual(0,All.Count(t=>t.gameObject.activeSelf));
        // Without anybody by, the campaigns still go on and change the map.
        int news=0;
        for(int i=0;i<2400 && news<3;i++) { var s=Now.stage; host.Advance(600); yield return null; if(s!=March.Peace && Now.stage==March.Peace) news++; }
        Assert.AreEqual(3,news);
        Assert.IsNull(host.Capture().Problem());
    }

    [UnityTest] public IEnumerator AGuestSeesTheCampaignAndCannotOrderIt()
    {
        Safe();
        var g=Guest("ivan");
        yield return Until(()=>host.Company.Count==1 && g.IsConnectedClient,8);
        yield return new WaitForSecondsRealtime(.3f);
        var v=host.Visitors.Find(x=>x.Id=="ivan");
        void Ask(Parley act,int index=0)=>Tell(g,w=>{ w.Write((byte)25); w.Write((byte)act); w.Write(Hetman); w.Write((byte)index); w.Write(0); },"ask");
        void Order(byte what)=>Tell(g,w=>{ w.Write((byte)32); w.Write(what); },"ask");
        yield return Visit(Hetman);
        var man=host.NeighbourNamed(Hetman);
        Put(v,host.land.Rest(man.transform.position+man.transform.right*1.6f));
        Ask(Parley.Lead,0);
        yield return new WaitForSecondsRealtime(.6f);
        Assert.AreEqual(March.Peace,Now.stage,"Nobody trusts him yet");
        foreach(var h in host.Houses.Where(HamletServer.Leads)) host.RegardOf(v.Ties,h.Rule.id).opinion=War.leads+5;
        Ask(Parley.Lead,0);
        yield return Until(()=>Now.stage==March.Called,3);
        Assert.AreEqual(March.Called,Now.stage); Assert.False(Now.joined); Assert.AreEqual(1,Now.players);
        Order(0); Order(200);
        yield return new WaitForSecondsRealtime(.5f);
        Assert.True(host.Speak(Owner,Parley.Enlist,man));
        Put(v,host.MusterOf(Side.Host)+Vector3.right*4);
        yield return Go(1);
        Assert.False(Now.leads); Assert.AreEqual(2,Now.players);
        Assert.False(host.Command(Owner,WarOrder.Attack),"There is one voice");
        Order((byte)WarOrder.Retreat);
        yield return Until(()=>Now.stage==March.Peace,3);
        Assert.AreEqual(March.Peace,Now.stage,"The one who called has turned back");
        Assert.True(g.IsConnectedClient);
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
}
