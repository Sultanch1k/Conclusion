using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;

public class Dye61Tests
{
    [Test] public void EveryMixtureIsARecipeOrSaysWhyNot()
    {
        var found=new System.Collections.Generic.HashSet<int>();
        for(int a=0;a<8;a++) for(int b=0;b<8;b++) for(int c=0;c<8;c++) { int k=DyeBook61.Brew(a,b,c); Assert.AreEqual(k,DyeBook61.Brew(c,a,b)); if(k>=0) found.Add(k); else Assert.False(string.IsNullOrWhiteSpace(DyeBook61.Why(new[]{a,b,c}))); }
        Assert.AreEqual(DyeBook61.Kinds,found.Count); Assert.AreEqual(8,DyeBook61.traits.Length); Assert.AreEqual(8,DyeBook61.looks.Length); Assert.AreEqual(CaseBook60.all.Length,DyeBook61.hidden.Distinct().Count()); Assert.AreEqual(-1,DyeBook61.Brew(0,0));
    }
    // Whatever the beginner mixes first, the thing he was asked for can still be brewed.
    [Test] public void TheGiftIsEnoughForTheLesson()
    {
        var kit=new[]{2,3,2,3,3,1,2,2};
        foreach(int want in new[]{0,1,2})
        {
            void Try(int[] left,int depth) { bool any=Enumerable.Range(0,8).All(j=>left[j]>=DyeBook61.Recipe(want).Count(x=>x==j)); Assert.True(any,"want "+want+" left "+string.Join(",",left)); if(depth==6) return; for(int k=0;k<DyeBook61.Kinds;k++) { if(k==want) continue; var need=DyeBook61.Recipe(k); var n=left.ToArray(); foreach(int j in need) n[j]--; if(n.All(x=>x>=0)) Try(n,depth+1); } }
            Try(kit,0);
        }
    }
    [Test] public void TheNeedleMeetsTheGreenInTime()
    {
        for(int seed=1;seed<300;seed++) for(int turn=0;turn<3;turn++) { float g=DyeBook61.Green(seed,turn); Assert.True(g-DyeBook61.Window/2>=0 && g+DyeBook61.Window/2<=1); Assert.True(Enumerable.Range(0,400).Any(i=>Mathf.Abs(DyeBook61.Needle(i*.01)-g)<.03f)); }
    }
    [Test] public void CitiesAskForThingsThatCanBeMade()
    {
        for(int day=0;day<400;day++) foreach(var s in new[]{Side.Host,Side.Crown,Side.Free,Side.Tsar,Side.Khan}) { var c=HamletServer.City61(s,day); Assert.AreEqual(3,c.Length); Assert.Less(c[0].kind,3); Assert.AreEqual(3,c.Select(x=>x.kind).Distinct().Count()); Assert.True(c.All(x=>x.price<=HamletServer.Reserve61)); CollectionAssert.AreEqual(c,HamletServer.City61(s,day)); for(int home=0;home<5;home++) { var d=new DyeData{home=home,step=4}; var b=HamletServer.City61(s,day,d); Assert.AreEqual(HamletServer.Want61(d),b[0].kind); Assert.AreEqual(3,b.Select(x=>x.kind).Distinct().Count()); d.starts=2; CollectionAssert.AreEqual(c,HamletServer.City61(s,day,d)); } }
    }
    [Test] public void BrokenRecordsAreMended()
    {
        var d=JsonUtility.FromJson<DyeData>("{}").Sound(); Assert.AreEqual(0,d.step); Assert.AreEqual(-1,d.brew); Assert.AreEqual(-1,d.shade); Assert.AreEqual(8,d.kit.Length);
        d=new DyeData{home=4,step=9,brew=50,kit=new[]{1,2},mark=900,pots=new[]{null,new DyePot{kind=99,left=1},new DyePot{kind=1,left=99},new DyePot{kind=1,left=2,no=1}}}.Sound(); Assert.AreEqual(4,d.step); Assert.AreEqual(-1,d.brew); Assert.AreEqual(0,d.mark); Assert.AreEqual(1,d.pots.Length); Assert.AreEqual(8,d.kit.Length);
    }
}
