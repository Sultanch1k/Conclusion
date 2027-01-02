using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;

public class Case60Tests
{
    [Test] public void EveryStoryIsWhole()
    {
        Assert.AreEqual(15,CaseBook60.all.Length);
        foreach(var r in CaseBook60.all)
        {
            foreach(var s in new[]{r.title,r.find,r.place,r.start,r.script,r.sign,r.home,r.thanks,r.proud,r.kept}.Concat(r.who).Concat(r.says)) Assert.False(string.IsNullOrWhiteSpace(s),r.title);
            Assert.AreEqual(3,r.who.Distinct().Count(),r.title); Assert.AreEqual(3,r.says.Length); Assert.Less(r.heir,3); if(r.kind==1) { Assert.AreEqual(3,r.traces.Length); Assert.AreEqual(3,r.signs.Length); }
        }
        Assert.AreEqual(15,CaseBook60.all.Select(r=>r.place).Distinct().Count()); Assert.AreEqual(45,CaseBook60.all.SelectMany(r=>r.who).Distinct().Count());
        foreach(var k in new[]{0,1,2}) Assert.AreEqual(5,CaseBook60.all.Count(r=>r.kind==k));
    }
    [Test] public void EveryRiddleHasOneAnswer()
    {
        for(int seed=1;seed<400;seed++)
        {
            var (book,right)=HamletServer.SealsOf(seed); Assert.AreEqual(4,book.Distinct().Count(),"seed "+seed); Assert.Less(right,4);
            Assert.True(HamletServer.TornOf(seed).All(t=>t is >0 and <4)); CollectionAssert.AreEquivalent(new[]{0,1,2},HamletServer.TracesOf(seed));
            foreach(var r in CaseBook60.all.Take(3)) { int a=HamletServer.AnswerOf(r,seed), aim=HamletServer.AimOf(r,seed); Assert.AreEqual(a,HamletServer.AnswerOf(r,seed)); Assert.True(r.kind==2?aim is >3 and <8:aim is >=0 and <4); if(r.kind!=2) continue; var torn=HamletServer.TornOf(seed); for(int i=0;i<9;i++,a/=4) Assert.AreEqual(0,(torn[i]+a%4)%4); }
        }
        Assert.Greater(Enumerable.Range(1,200).Select(s=>HamletServer.SealsOf(s).right).Distinct().Count(),3);
    }
    [Test] public void BrokenRecordsAreMended()
    {
        var d=new CaseData{active=99,step=7}.Sound(); Assert.AreEqual(-1,d.active); Assert.AreEqual(0,d.step);
        d=new CaseData{active=2,step=3,marks=new[]{new Vector3(float.NaN,0,0)},kinds=new[]{1}}.Sound(); Assert.AreEqual(2,d.active); Assert.AreEqual(0,d.marks.Length);
        d=new CaseData{active=2,step=3,done=new[]{new CaseEnd{no=2},new CaseEnd{no=2,end=1},new CaseEnd{no=77},null}}.Sound(); Assert.AreEqual(1,d.done.Length); Assert.AreEqual(-1,d.active,"what is closed is not open");
        Assert.AreEqual(0,HamletServer.NextCase(new CaseData(),CaseBook60.all[0].side)); d=new CaseData{done=new[]{new CaseEnd{no=0}}}; Assert.AreEqual(1,HamletServer.NextCase(d,CaseBook60.all[0].side));
    }
}
