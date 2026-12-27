using System.Collections;
using System.Linq;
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
        Assert.True(host.Bag.Add(Item.Coin,n));
    }

    [UnityTest] public IEnumerator ACourseTakesMoneyAndEightHours()
    {
        Coins(150);
        Assert.IsNotNull(host.Enrol(Owner,Course.Trade),"Far from the clerk");
        Assert.AreEqual(150,host.Bag[Item.Coin]);
        Stand(host.office.access.position);
        yield return null;
        Assert.True(host.AtOffice);
        Assert.IsNotNull(host.Enrol("stranger",Course.Trade));
        Assert.IsNull(host.Enrol(Owner,Course.Trade));
        Assert.AreEqual(50,host.Bag[Item.Coin]);
        Assert.IsNotNull(host.Enrol(Owner,Course.Supply),"One at a time");
        host.Advance(7.9*3600);
        Assert.AreEqual(Course.Trade,host.Studying);
        host.Advance(.2*3600);
        Assert.IsNull(host.Studying);
        Assert.True(host.Passed(Course.Trade));
        Assert.IsNotNull(host.Enrol(Owner,Course.Trade),"Already passed");
        Assert.IsNotNull(host.Enrol(Owner,Course.Supply),"Not enough coins");
        Assert.AreEqual(50,host.Bag[Item.Coin]);
    }

    [UnityTest] public IEnumerator LeavingLosesTheTimeButNotTheFee()
    {
        Coins(100);
        Stand(host.office.access.position);
        yield return null;
        Assert.IsNull(host.Enrol(Owner,Course.Tactics));
        host.Advance(7*3600);
        Stand(host.trader.access.position);
        host.Advance(120);
        Assert.IsNull(host.Studying);
        Assert.False(host.Passed(Course.Tactics));
        Stand(host.office.access.position);
        yield return null;
        Assert.IsNull(host.Enrol(Owner,Course.Tactics));
        Assert.AreEqual(0,host.Bag[Item.Coin]);
        host.Advance(2*3600);
        Assert.AreEqual(Course.Tactics,host.Studying,"The lost hours do not count");
        var d=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(host.Capture()));
        Assert.IsNull(d.Problem());
        Assert.AreEqual("Tactics",d.study.now);
        Assert.AreEqual(new[]{"Tactics"},d.study.paid);
        Assert.IsNotNull(JsonUtility.FromJson<SaveData>("{}").study,"Older files");
    }

    [UnityTest] public IEnumerator TheOfficeCanBeReachedOnFootAndARaidEndsTheLesson()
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
        Coins(100);
        Stand(host.office.access.position);
        yield return null;
        Assert.IsNull(host.Enrol(Owner,Course.Finance));
        Assert.True(host.StartRaid(1,0));
        host.Advance(60);
        Assert.IsNull(host.Studying);
        Assert.True(host.Paid(Course.Finance));
        Assert.IsNotNull(host.Enrol(Owner,Course.Finance));
    }
}
