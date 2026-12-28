using System;
using System.Collections;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;

// A guest learns by the same rules, and what he knows waits for him.
public class CourseWirePlayTests : WirePlay
{
    static void Ask(NetworkManager who,byte act,byte arg=0)=>Tell(who,w=>{ w.Write((byte)26); w.Write(act); w.Write(arg); },"ask");
    static void Ask(NetworkManager who,Lecture act,int arg=0)=>Ask(who,(byte)act,(byte)arg);

    [UnityTest] public IEnumerator AGuestLearnsPassesAndComesBackWithHisCertificate()
    {
        var g=Guest("anna");
        yield return Until(()=>host.Visitors.Count==1 && g.IsConnectedClient,10);
        var v=host.Visitors[0];
        int room=v.Bag.Capacity;
        v.Bag.Add(Item.Coin,200);
        int coins=v.Bag[Item.Coin];
        Put(v,host.trader.access.position);
        Ask(g,Lecture.Enrol,(int)Course.Supply);
        yield return new WaitForSeconds(.4f);
        Assert.AreEqual("",v.Study.now,"Far from the clerk");
        Put(v,host.office.access.position);
        Ask(g,99);
        Ask(g,Lecture.Enrol,200);
        yield return new WaitForSeconds(.4f);
        Assert.AreEqual("",v.Study.now,"Nonsense");
        Ask(g,Lecture.Enrol,(int)Course.Supply);
        yield return Until(()=>v.Study.now=="Supply",5);
        Assert.AreEqual(coins-100,v.Bag[Item.Coin]);
        Ask(g,Lecture.Heard);
        yield return Until(()=>v.Study.heard,5);
        Assert.Null(host.Studying,"The host learns nothing from it");
        Pupil.Master(host,v.Fighter,Course.Supply); host.Advance(30);
        Ask(g,Lecture.Sit);
        yield return Until(()=>v.Study.paper!=0,5);
        var paper=ExamPaper.Of(Course.Supply,v.Study.paper,host.farm.courses.questions);
        for(int i=0;i<paper.Length;i++)
        {
            int one=ExamPaper.Reply(i,Array.IndexOf(paper[i].order,0));
            Ask(g,Lecture.Answer,one);
            Ask(g,Lecture.Answer,one);
            yield return Until(()=>v.Study.at==i+1 || v.Study.paper==0,5);
        }
        Assert.Contains("Supply",v.Study.passed);
        Assert.AreEqual(room+4,v.Bag.Capacity);
        // His own computer is told the same.
        var purse=JsonUtility.FromJson<Purse>(JsonUtility.ToJson(host.Describe(v)));
        Assert.True(purse.own.study.Good());
        Assert.Contains("Supply",purse.own.study.passed);
        Assert.IsNull(JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(host.Capture())).Problem());
        Assert.IsEmpty(host.Postcard().study.passed,"What the host knows is his own matter");
        // The bigger backpack is full when he goes and nothing is lost when he comes.
        foreach(var i in new[]{Item.Wood,Item.Stone,Item.Ore}) while(v.Bag.Add(i,20)) { }
        int wood=v.Bag[Item.Wood], used=v.Bag.Used;
        Assert.Greater(used,room);
        g.Shutdown();
        yield return Until(()=>host.Visitors.Count==0,10);
        var again=Guest("anna");
        yield return Until(()=>host.Visitors.Count==1 && again.IsConnectedClient,10);
        v=host.Visitors[0];
        Assert.Contains("Supply",v.Study.passed);
        Assert.AreEqual(room+4,v.Bag.Capacity);
        Assert.AreEqual(used,v.Bag.Used);
        Assert.AreEqual(wood,v.Bag[Item.Wood]);
    }

    [UnityTest] public IEnumerator AGuestCannotGiveBooksToStrangers()
    {
        var g=Guest("borys");
        yield return Until(()=>host.Visitors.Count==1 && g.IsConnectedClient,10);
        var v=host.Visitors[0];
        v.Bag.Add(Item.Coin,500);
        int coins=v.Bag[Item.Coin];
        var r=host.Household[0];
        Put(v,r.transform.position+Vector3.right);
        Tell(g,w=>{ w.Write((byte)27); w.Write(r.id); w.Write((byte)Skill.Farming); },"ask");
        Tell(g,w=>{ w.Write((byte)27); w.Write("nobody"); w.Write((byte)77); },"ask");
        yield return new WaitForSeconds(.6f);
        Assert.IsNull(r.Learns);
        Assert.AreEqual(coins,v.Bag[Item.Coin]);
        Assert.AreEqual(1,host.Visitors.Count);
    }
}
