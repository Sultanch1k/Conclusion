using System;
using System.Collections;
using System.Linq;
using Conclusion.AI;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

public class CoursePlayTests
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
    void Coins(int n)
    {
        host.Bag.Take(Item.Coin,host.Bag[Item.Coin]);
        if(n>0) Assert.True(host.Bag.Add(Item.Coin,n));
    }
    IEnumerator AtTheClerk(int coins)
    {
        Coins(coins);
        Stand(host.office.access.position);
        yield return null;
        Assert.True(host.AtOffice);
    }
    bool Do(Lecture what,int arg=0)=>host.Attend(Owner,what,arg);
    // Answers the paper on the table with the wanted number of right answers.
    void Write(Course c,int right)
    {
        Assert.True(Do(Lecture.Sit));
        var paper=ExamPaper.Of(c,host.Exam.number,host.farm.courses.questions);
        for(int i=0;i<paper.Length;i++)
        {
            int good=Array.IndexOf(paper[i].order,0);
            int one=ExamPaper.Reply(i,i<right?good:(good+1)%3);
            Assert.True(Do(Lecture.Answer,one));
            Assert.False(Do(Lecture.Answer,one),"The same answer never counts for the next question");
        }
        Assert.AreEqual(0,host.Exam.number,"The paper has gone back");
    }
    void Learn(Course c)
    {
        Assert.True(Do(Lecture.Enrol,(int)c));
        Assert.True(Do(Lecture.Heard));
        Pupil.Master(host,host.Hero,c); host.Advance(30);
        Assert.True(host.ReadyForExam);
        Write(c,5);
        Assert.True(host.Passed(c));
    }

    [UnityTest] public IEnumerator ALessonADeedAndAnExamMakeACertificate()
    {
        Coins(150);
        Assert.False(Do(Lecture.Enrol,(int)Course.Trade),"Far from the clerk");
        Assert.AreEqual(150,host.Bag[Item.Coin]);
        yield return AtTheClerk(150);
        Assert.False(host.Attend("stranger",Lecture.Enrol,(int)Course.Trade));
        Assert.True(Do(Lecture.Enrol,(int)Course.Trade));
        Assert.AreEqual(50,host.Bag[Item.Coin]);
        Assert.False(Do(Lecture.Enrol,(int)Course.Supply),"One at a time");
        Assert.False(Do(Lecture.Sit),"Nothing is known yet");
        Assert.True(Do(Lecture.Heard));
        Assert.False(Do(Lecture.Heard),"The same lesson does not count twice");
        Assert.AreEqual(.1f,host.Learned,.01f);
        // Trade itself is the practice: what is paid and what is earned counts.
        Stand(host.trader.access.position);
        yield return null;
        host.Bag.Add(Item.Coin,900);
        int wood=Array.FindIndex(host.marketConfig.goods,g=>g.item==Item.Wood);
        for(int i=0;i<6;i++) Assert.IsNull(host.Trade(Owner,wood,i%2==0,1,host.Market.Revision));
        Assert.Greater(host.Deeds,0);
        Assert.False(host.ReadyForExam,"There is still a trial"); Pupil.Master(host,host.Hero,Course.Trade); Assert.AreEqual(host.DeedsOf(Course.Trade),host.Deeds); host.Advance(30);
        Assert.True(host.ReadyForExam);
        Assert.False(Do(Lecture.Sit),"The exam is at the clerk's");
        yield return AtTheClerk(50);
        float before=host.Reputation;
        Write(Course.Trade,5);
        Assert.True(host.Passed(Course.Trade));
        Assert.IsNull(host.Studying);
        Assert.Greater(host.Reputation,before);
        Assert.AreEqual(host.Days,host.PassedOn(Course.Trade));
        Assert.False(Do(Lecture.Enrol,(int)Course.Trade),"Already passed");
        Assert.False(Do(Lecture.Enrol,(int)Course.Supply),"Not enough coins");
        Assert.AreEqual(50,host.Bag[Item.Coin]);
    }

    [UnityTest] public IEnumerator WaitingAloneBringsNobodyToTheExam()
    {
        yield return AtTheClerk(100);
        Assert.True(Do(Lecture.Enrol,(int)Course.Diplomacy));
        Stand(host.trader.access.position);
        host.Advance(20*3600);
        Assert.AreEqual(0,host.Learned);
        Pupil.Master(host,host.Hero,Course.Diplomacy); host.Advance(30);
        Assert.AreEqual(.9f,host.Learned,.01f);
        Assert.False(host.ReadyForExam,"Nobody passes without the lesson");
        yield return AtTheClerk(0);
        Assert.False(Do(Lecture.Sit));
        Assert.True(Do(Lecture.Heard));
        Assert.True(host.ReadyForExam);
        Assert.AreEqual(Course.Diplomacy,host.Studying,"Without the exam there is no certificate");
        Assert.False(host.Passed(Course.Diplomacy));
    }

    [UnityTest] public IEnumerator AFailedExamAndALeftCourseCostTimeButNoMoney()
    {
        yield return AtTheClerk(100);
        Assert.True(Do(Lecture.Enrol,(int)Course.Tactics));
        Assert.True(Do(Lecture.Heard));
        host.Deed(host.Hero,Course.Supply,5);
        Assert.AreEqual(0,host.Deeds,"A deed of another course");
        Pupil.Master(host,host.Hero,Course.Tactics); host.Advance(30);
        Write(Course.Tactics,3);
        Assert.False(host.Passed(Course.Tactics));
        Assert.AreEqual(Course.Tactics,host.Studying);
        Assert.False(host.ReadyForExam);
        // Time alone does not help, the pages do.
        host.Advance(3600);
        Assert.True(Do(Lecture.Heard));
        Assert.False(Do(Lecture.Sit),"The clerk lets him wait");
        host.Advance(2.2*3600);
        Assert.True(host.ReadyForExam);
        // Whoever walks away from the exam has failed it.
        Assert.True(Do(Lecture.Sit));
        Stand(host.trader.access.position);
        host.Advance(30);
        Assert.AreEqual(0,host.Exam.number);
        Assert.False(host.ReadyForExam);
        var d=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(host.Capture()));
        Assert.IsNull(d.Problem());
        Assert.AreEqual("Tactics",d.study.now);
        Assert.Greater(d.study.known,.7f);
        Assert.AreEqual(new[]{"Tactics"},d.study.paid);
        Assert.True(Do(Lecture.Leave));
        Assert.IsNull(host.Studying);
        yield return AtTheClerk(0);
        Assert.True(Do(Lecture.Enrol,(int)Course.Tactics),"The fee is paid once");
        Assert.AreEqual(0,host.Learned,"The lost hours do not count");
        Assert.IsNotNull(JsonUtility.FromJson<SaveData>("{}").study,"Older files");
    }

    [UnityTest] public IEnumerator EveryCertificateIsGoodForSomething()
    {
        yield return AtTheClerk(600);
        int room=host.Bag.Capacity;
        float hit=host.Trained(host.Hero);
        var r=host.Household[0];
        var site=host.sites.First(s=>s.kind==SiteKind.Timber);
        double pace=host.Rate(site,r);
        int wood=Array.FindIndex(host.marketConfig.goods,g=>g.item==Item.Armour);
        if(wood<0) wood=0;
        int price=host.Market.Quote(wood,false,1);
        var q=new Quest{reward=200};
        foreach(Course c in Enum.GetValues(typeof(Course))) Learn(c);
        Assert.AreEqual(room+4,host.Bag.Capacity,"Supply");
        Assert.Greater(host.Trained(host.Hero),hit,"Tactics");
        Assert.AreEqual(pace*1.1,host.Rate(site,r),pace*.001,"Administration");
        Assert.GreaterOrEqual(host.Market.Quote(wood,false,1),price,"Trade");
        Assert.AreEqual(2,host.Market.Bargain);
        Assert.AreEqual(230,host.RewardFor(q),"Finance");
        var h=host.Houses[0];
        float was=host.OpinionOf(h);
        var n=host.folk.First(x=>x.home==h.Rule.id);
        n.Agent.enabled=false;
        n.transform.position=host.player.transform.position+Vector3.forward;
        Assert.True(host.Speak(Owner,Parley.Talk,n));
        Assert.AreEqual(was+host.farm.folk.talk*1.5f,host.OpinionOf(h),.01f,"Diplomacy");
    }

    [UnityTest] public IEnumerator ARelativeReadsABookOnABenchAndGoesBackToWork()
    {
        var r=host.Household.First(x=>x.Context.Age>=16);
        host.Order(Owner,r,"Timber");
        Stand(r.transform.position+Vector3.right*2);
        Coins(0);
        Assert.IsNotNull(host.GiveBook(Owner,r,Skill.Farming),"Books cost money");
        Coins(300);
        Assert.IsNotNull(host.GiveBook(Owner,r,Skill.Crafting),"There is no such book");
        Assert.IsNotNull(host.GiveBook("stranger",r,Skill.Farming));
        int level=host.LevelOf(r,Skill.Farming), price=host.BookPrice(r,Skill.Farming);
        Assert.IsNull(host.GiveBook(Owner,r,Skill.Farming));
        Assert.AreEqual(300-price,host.Bag[Item.Coin]);
        Assert.AreEqual(SiteKind.Learn,r.job);
        Assert.IsNotNull(host.GiveBook(Owner,r,Skill.Mining),"One book at a time");
        for(float t=0;t<40 && !r.Reading;t+=Time.deltaTime) yield return null;
        Assert.True(r.Reading,r.Problem);
        Assert.AreEqual(SiteKind.Seat,r.Seat.kind);
        host.Advance(3600);
        Assert.Greater(host.ReadShare(r),.05f);
        var d=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(host.Capture()));
        Assert.IsNull(d.Problem());
        var p=d.family.First(x=>x.id==r.id);
        Assert.AreEqual("Farming",p.learns);
        Assert.AreEqual("Timber",p.before);
        host.Read(r,24*3600);
        host.Advance(120);
        Assert.IsNull(r.Learns);
        Assert.AreEqual(level+1,host.LevelOf(r,Skill.Farming));
        Assert.AreEqual(SiteKind.Timber,r.job);
        Assert.False(r.Reading);
    }

    [UnityTest] public IEnumerator ABookIsWorthTheLevelThatWasPaidFor()
    {
        var r=host.Household.First(x=>x.Context.Age>=16);
        Stand(r.transform.position+Vector3.right*2);
        Coins(500);
        // The only bench at home is his own for the moment.
        var seats=host.sites.Where(s=>s.kind==SiteKind.Seat && s.Lot==r.Lot).ToArray();
        foreach(var s in seats) if(!s.TryReserve(s==seats[0]?r.id:"somebody",Act.Idle,out _)) Assert.Fail("The benches are free at the start");
        Assert.IsNotNull(host.GiveBook(Owner,r,Skill.Mining),"No bench is free");
        r.Seat=seats[0];
        Assert.AreEqual(seats[0],host.Desk(r));
        r.Seat=null;
        foreach(var s in seats) s.Release(s==seats[0]?r.id:"somebody",Act.Idle);
        r.Skills.xp[(int)Skill.Mining]=0;
        int price=host.BookPrice(r,Skill.Mining);
        Assert.IsNull(host.GiveBook(Owner,r,Skill.Mining));
        // Meanwhile he learns more by work than the book can teach.
        r.Skills.xp[(int)Skill.Mining]=host.farm.levels[2];
        Assert.Greater(host.BookPrice(r,Skill.Mining),price);
        var p=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(host.Capture())).family.First(x=>x.id==r.id);
        Assert.AreEqual(1,p.learnTo);
        Assert.True(host.Read(r,24*3600));
        Assert.AreEqual(3,host.LevelOf(r,Skill.Mining),"A cheap book is not a dear one");
        yield return null;
    }

    [UnityTest] public IEnumerator TheOfficeCanBeReachedOnFoot()
    {
        var path=new NavMeshPath();
        yield return new WaitForSeconds(.5f); // the house cuts its place out of the ground
        Assert.True(NavMesh.CalculatePath(host.trader.access.position,host.office.access.position,NavMesh.AllAreas,path));
        Assert.AreEqual(NavMeshPathStatus.PathComplete,path.status);
        foreach(var road in host.hunt.raid.roads)
        {
            Assert.True(NavMesh.SamplePosition(new Vector3(road.x,0,road.y),out var from,3,NavMesh.AllAreas));
            Assert.True(NavMesh.CalculatePath(from.position,host.Pantry.access.position,NavMesh.AllAreas,path));
            Assert.AreEqual(NavMeshPathStatus.PathComplete,path.status,road.ToString());
        }
    }

    // A file from the time when one stood eight hours at the clerk's.
    [Test] public void ACourseBeganBeforeTheExamsGoesOn()
    {
        var d=JsonUtility.FromJson<StudyData>("{\"now\":\"Trade\",\"until\":7200,\"passed\":[\"Supply\"],\"paid\":[\"Supply\",\"Trade\"]}");
        Assert.IsNotNull(d.passed);
        Assert.AreEqual(0,d.known);
        Assert.IsNotNull(d.days);
    }
}
