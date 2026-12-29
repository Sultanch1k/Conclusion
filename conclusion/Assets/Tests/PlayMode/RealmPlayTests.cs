using System;
using System.Collections;
using System.IO;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

// Block 36: a community of the players from its first day to a land of its own.
public class RealmPlayTests : WirePlay
{
    const string Owner=HamletServer.Owner, Hetman="Богдан Хмельницький";
    RealmRules Rules=>host.farm.realm;
    RealmNews Mine=>host.MyRealm;
    RealmData Data=>host.RealmOf(Owner);
    WarNews Now=>host.Campaign;
    float Clock=>(float)((host.Seconds/3600+8)%24);
    Trooper[] Out(Side side)=>host.wild.OfType<Trooper>().Where(t=>t is not Rover).Where(t=>t.side==side && t.gameObject.activeSelf).ToArray();
    void Stand(Vector3 at)
    {
        host.player.enabled=false;
        host.player.transform.position=host.land.Rest(at)+Vector3.up*.05f;
        host.player.enabled=true;
        Physics.SyncTransforms();
    }
    Neighbour Head(string home)=>host.folk.First(n=>n.home==home);
    IEnumerator Visit(Neighbour n)
    {
        for(int i=0;i<600 && Mathf.Abs(Clock-11)>.2f;i++) host.Advance(300);
        yield return null;
        Stand(n.transform.position+n.transform.right*1.4f);
        yield return Until(()=>n.Seen,5);
        yield return null;
    }
    void Like(string home,float v)=>host.RegardOf(host.Ties,home).opinion=v;
    void Dawn() { int day=host.FolkDays; for(int i=0;i<400 && host.FolkDays==day;i++) host.Advance(300); host.Advance(300); }
    void Safe() { host.hunt.helpRange=0; host.hunt.raid.firstDay=9999; }
    void Found()
    {
        host.Bag.Add(Item.Coin,Rules.price+200);
        Assert.True(host.Govern(Owner,RealmAct.Found,"Три Криниці",2));
        Assert.NotNull(Mine);
    }
    void Join(params string[] homes) => Data.folds=homes.Select(h=>new Fold{home=h}).ToArray();

    [UnityTest] public IEnumerator AFamilyJoinsPaysAndLeavesAndTheFileKnowsIt()
    {
        Safe();
        host.Bag.Take(Item.Coin,host.Bag[Item.Coin]);
        Assert.False(host.Govern(Owner,RealmAct.Found,"Три Криниці",2),"Not for nothing");
        Assert.False(host.Govern(Owner,RealmAct.Hire));
        host.Bag.Add(Item.Coin,Rules.price+200);
        Assert.False(host.Govern(Owner,RealmAct.Found," x ",2)); Assert.False(host.Govern(Owner,RealmAct.Found,"Три Криниці",99));
        Assert.True(host.Govern(Owner,RealmAct.Found," Три <Криниці> ",2));
        Assert.AreEqual("Три Криниці",Mine.name); Assert.AreEqual(200,host.Bag[Item.Coin]); Assert.True(Mine.leads && Mine.keeps && Mine.commands);
        Assert.False(host.Govern(Owner,RealmAct.Found,"Друга",1),"One is enough");
        yield return new WaitForSeconds(.8f);
        Assert.NotNull(GameObject.Find("Banner seat:"+Mine.id));

        var miller=Head("Miller");
        yield return Visit(miller);
        Like("Miller",20);
        Assert.False(host.Speak(Owner,Parley.Sway,miller),"They do not know him yet");
        Like("Miller",70);
        Assert.True(host.Speak(Owner,Parley.Sway,miller)); Assert.False(host.Speak(Owner,Parley.Sway,miller));
        Assert.AreEqual(1,Mine.families);
        Assert.True(host.Govern(Owner,RealmAct.Put,"",100)); Assert.AreEqual(100,Mine.coins);
        Assert.True(host.Govern(Owner,RealmAct.Hire)); Assert.True(host.Govern(Owner,RealmAct.Hire)); Assert.False(host.Govern(Owner,RealmAct.Hire),"Two at this stage");
        Assert.True(host.Govern(Owner,RealmAct.Appoint,"",(int)Trustee.Treasurer,1)); Assert.AreEqual(miller.called,Mine.staff[0]);
        int coins=Mine.coins, net=Mine.income-Mine.wages;
        Assert.Less(net,0,"One family does not feed two men");
        Dawn();
        Assert.AreEqual(coins+net,Mine.coins);

        // Large contributions and a quarrel: a day of doubt, then they go.
        Assert.True(host.Govern(Owner,RealmAct.Levy,"",3));
        Like("Miller",30);
        Dawn(); Assert.True(Data.folds[0].uneasy);
        Like("Miller",30);
        Dawn(); Assert.AreEqual(0,Mine.families); Assert.AreEqual("",Mine.staff[0]);
        // Nobody to pay: the men go as well, there are never debts below nothing.
        for(int i=0;i<8;i++) Dawn();
        Assert.AreEqual(0,Mine.guards); Assert.GreaterOrEqual(Mine.coins,0);
        Assert.True(host.Govern(Owner,RealmAct.Put,"",30));
        yield return Reopen(host.Capture());
        Assert.AreEqual("Три Криниці",Mine.name); Assert.AreEqual(2,Mine.color); Assert.Greater(Mine.coins,0); Assert.Greater(Mine.book.Length,3);
        int left=Mine.coins, had=host.Bag[Item.Coin];
        Assert.True(host.Govern(Owner,RealmAct.Leave)); Assert.IsNull(Mine); Assert.AreEqual(had+left,host.Bag[Item.Coin]);
    }

    [UnityTest] public IEnumerator TheHetmanGivesLibertiesAndThenTheLand()
    {
        Safe();
        Found();
        var man=host.NeighbourNamed(Hetman);
        yield return Visit(man);
        float liked=host.RegardOf(host.Ties,"Hetman").opinion=50;
        Assert.True(host.Speak(Owner,Parley.Treat,man));
        Assert.AreEqual(-1,Mine.price,"Nobody stands behind him"); Assert.Less(host.RegardOf(host.Ties,"Hetman").opinion,liked);
        Assert.False(host.Speak(Owner,Parley.Treat,man),"Once a day");
        foreach(var h in host.Houses) host.RegardOf(host.Ties,h.Rule.id).opinion=90;
        Join("Smith","Keeper","Tanner","Miller","Healer");
        Data.coins=400; Data.guards=2;
        Dawn();
        yield return Visit(man);
        Assert.True(host.Speak(Owner,Parley.Treat,man)); Assert.Greater(Mine.price,0); Assert.AreEqual(Bond.Liberty,Mine.offered);
        Assert.True(host.Speak(Owner,Parley.Agree,man,1)); Assert.AreEqual(Bond.Liberty,Mine.stage); Assert.Greater(Mine.tribute,0);
        Data.guards=4; Data.coins=2000;
        foreach(var h in host.Houses) host.RegardOf(host.Ties,h.Rule.id).opinion=100;
        Join("Smith","Keeper","Tanner","Miller","Healer","Stall","Gunsmith");
        Dawn();
        yield return Visit(man);
        Debug.Log($"REALM weight {Mine.weight.Total} temper {host.TemperOf(Side.Host).name} "+JsonUtility.ToJson(Mine.weight));
        Assert.True(host.Speak(Owner,Parley.Treat,man)); Assert.AreEqual(Bond.Free,Mine.offered); Assert.Greater(Mine.price,0);
        Assert.True(host.Speak(Owner,Parley.Agree,man,1));
        Assert.AreEqual(Bond.Free,Mine.stage); Assert.False(Mine.wrath); Assert.AreEqual(0,Mine.tribute); Assert.True(Mine.village); Assert.AreEqual(Side.Free,host.MyFlag);
        yield return new WaitForSeconds(.8f);
        Assert.NotNull(GameObject.Find("Banner well"));

        // The way of its own: the whole guard goes to a post.
        int hill=Array.FindIndex(host.farm.war.posts,p=>p.id=="Hill");
        // The two rulers may be on the march just now. Men walk by frames, not by the clock, so they are given time to finish.
        Stand(new Vector3(-150,0,52));
        bool went=false;
        float until=Time.realtimeSinceStartup+150;
        while(Time.realtimeSinceStartup<until && !(went=host.Govern(Owner,RealmAct.March,"",hill)))
        {
            bool walking=Now.stage is March.Way or March.Fight;
            Time.timeScale=walking?6:1;
            if(!walking) host.Advance(300);
            yield return null;
        }
        Time.timeScale=1;
        Assert.True(went); Data.guards=4; Assert.AreEqual(Side.Free,Now.side); Assert.AreEqual(Mine.id,Now.realm); Assert.True(Now.joined);
        Stand(host.MusterOf(Side.Free)+Vector3.forward*3);
        for(int i=0;i<400 && Now.stage==March.Called;i++) { host.Advance(120); if(i%5==0) yield return null; }
        Assert.AreEqual(March.Way,Now.stage); Assert.AreEqual(Mine.guards,Out(Side.Free).Length); Assert.True(Now.leads);
        Assert.True(host.Command(Owner,WarOrder.Retreat));
        yield return new WaitForSeconds(.5f);
        Assert.AreEqual(March.Peace,Now.stage);
    }

    [UnityTest] public IEnumerator WhoeverTakesFreedomDefendsHisBanner()
    {
        Safe();
        Found();
        Assert.False(host.Govern(Owner,RealmAct.Proclaim),"Nobody is behind him");
        Join("Smith","Keeper","Miller");
        Data.guards=3; Data.coins=600;
        Like("Hetman",80);
        for(int i=0;i<600 && Mathf.Abs(Clock-7)>.2f;i++) host.Advance(300);
        Assert.True(host.Govern(Owner,RealmAct.Proclaim));
        Assert.True(Mine.wrath); Assert.Less(host.RegardOf(host.Ties,"Hetman").opinion,60);
        for(int stand=1;stand<=Rules.stands;stand++)
        {
            Data.guards=6; Data.coins=600;
            for(int i=0;i<900 && Now.stage==March.Peace;i++) { host.Advance(300); if(i%5==0) yield return null; }
            Assert.AreEqual("seat:"+Mine.id,Now.goal); Assert.AreEqual(Side.Host,Now.side);
            var seat=host.Goal;
            Assert.AreEqual("Три Криниці",seat.name);
            Stand(host.SpotOf(seat)+Vector3.right*2);
            for(int i=0;i<400 && Now.stage==March.Called;i++) { host.Advance(120); if(i%5==0) yield return null; }
            Assert.AreEqual(March.Way,Now.stage);
            Time.timeScale=6;
            yield return Until(()=>Now.stage!=March.Way,70);
            Assert.AreEqual(March.Fight,Now.stage,"They have come to the gate");
            Assert.GreaterOrEqual(Out(Side.Free).Length,4);
            Assert.False(Out(Side.Free).Any(t=>!host.Ally(t)));
            // The attackers have a bad day.
            foreach(var t in Out(Side.Host)) { typeof(Prey).GetProperty("Health").GetSetMethod(true).Invoke(t,new object[]{12f}); t.Spirit.Shake(60,host.hunt.morale); }
            yield return Until(()=>Now.stage!=March.Fight,90);
            Time.timeScale=1;
            Assert.AreEqual(March.Peace,Now.stage);
            Debug.Log($"REALM stand {stand} repelled {Mine.repelled} stage {Mine.stage} wrath {Mine.wrath}");
            if(stand<Rules.stands) Assert.AreEqual(stand,Mine.repelled);
        }
        Assert.False(Mine.wrath,"They have made peace"); Assert.AreEqual(Bond.Free,Mine.stage);
    }

    [UnityTest] public IEnumerator AGuestAsksHelpsAndCannotGovern()
    {
        Safe();
        Found();
        var g=Guest("ivan");
        yield return Until(()=>host.Company.Count==1 && g.IsConnectedClient,8);
        yield return new WaitForSecondsRealtime(.3f);
        var v=host.Visitors.Find(x=>x.Id=="ivan");
        void Ask(byte act,string text="",int a=0,int b=0)=>Tell(g,w=>{ w.Write((byte)33); w.Write(act); w.Write(text); w.Write(a); w.Write(b); },"ask");
        Ask(200); Ask((byte)RealmAct.Hire); Ask((byte)RealmAct.Admit); Ask((byte)RealmAct.Found,"Чужа",1);
        yield return new WaitForSecondsRealtime(.6f);
        Assert.AreEqual(1,host.Realms.Length,"He has no land yet"); Assert.AreEqual(1,Mine.mates.Length);
        Ask((byte)RealmAct.Ask,Mine.id);
        yield return Until(()=>Mine.asks.Length==1,3);
        Assert.AreEqual("ivan",Mine.asks[0]);
        Assert.True(host.Govern(Owner,RealmAct.Admit)); Assert.AreEqual(2,Mine.mates.Length); Assert.AreEqual(0,Mine.asks.Length);
        v.Bag.Add(Item.Coin,40);
        Ask((byte)RealmAct.Put,"",40);
        yield return Until(()=>Mine.coins==40,3);
        Assert.AreEqual(40,Mine.coins);
        Ask((byte)RealmAct.Take,"",40); Ask((byte)RealmAct.Proclaim); Ask((byte)RealmAct.Expel,"",0);
        yield return new WaitForSecondsRealtime(.6f);
        Assert.AreEqual(40,Mine.coins,"Only the head and the treasurer"); Assert.AreEqual(2,Mine.mates.Length);
        Assert.True(host.Govern(Owner,RealmAct.Appoint,"",(int)Trustee.Treasurer,1));
        Ask((byte)RealmAct.Take,"",15);
        yield return Until(()=>Mine.coins==25,3);
        Assert.AreEqual(25,Mine.coins);
        // The head goes, the other one stays with the banner.
        Assert.True(host.Govern(Owner,RealmAct.Leave)); Assert.IsNull(Mine); Assert.AreEqual("ivan",host.Realms[0].head); Assert.AreEqual(0,host.Realms[0].coins,"The coins of others are not seen");
        Assert.IsNull(host.Capture().Problem()); Assert.True(g.IsConnectedClient);
    }

    IEnumerator Reopen(SaveData data)
    {
        Assert.IsNull(data.Problem());
        Link.Close();
        yield return Until(()=>!Link.Current && !GameObject.Find("Link"),5);
        var folder=Path.Combine(Application.temporaryCachePath,"realm-"+Guid.NewGuid().ToString("N"));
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
