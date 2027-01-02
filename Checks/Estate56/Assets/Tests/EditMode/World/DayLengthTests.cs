using Conclusion.World;
using NUnit.Framework;
using UnityEngine;

// A world that was opened first with a short day and then with a usual one is the same world: its file must be read again.
public class DayLengthTests
{
    [Test] public void AnotherLengthOfTheDayDoesNotSpoilTheFile()
    {
        var d=new RealtyData{market=true,clock=1058,day=1200,homes=new[]{new Household56{id="H-0001",key="household-1",name="Костя",active=0}},titles=new[]{new Title56{id="T-1",address="a",who="H-0001",since=100}},bills=new[]{new Bill56{id="B-1",sum=5,left=5,due=300}}};
        Assert.True(d.Sound()); double k=86400/d.day; foreach(var h in d.homes) h.active=d.clock+(h.active-d.clock)*k; foreach(var t in d.titles) t.since=d.clock+(t.since-d.clock)*k; foreach(var b in d.bills) b.due=d.clock+(b.due-d.clock)*k; d.day=86400;
        Assert.Less(d.homes[0].active,0); Assert.True(d.Sound()); Assert.True(JsonUtility.FromJson<RealtyData>(JsonUtility.ToJson(d)).Sound()); d.homes[0].active=double.NaN; Assert.False(d.Sound());
    }
}
