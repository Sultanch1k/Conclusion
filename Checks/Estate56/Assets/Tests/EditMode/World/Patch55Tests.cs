using System;
using System.IO;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;

public class Patch55Tests
{
    static string There(string a,byte[] p) { using var r=new BinaryReader(new MemoryStream(p)); return Patch.Apply(a,r); }
    [Test] public void AnyChangeArrivesWholeAndASmallOneIsSmall()
    {
        var dice=new Random(7);
        string One(int n)=>"{\"id\":\"двір "+n+"\",\"a\":"+dice.Next(9)+",\"b\":["+dice.Next(99)+","+dice.Next(99)+"],\"name\":\"Остап\"}";
        for(int round=0;round<300;round++)
        {
            var list=Enumerable.Range(0,dice.Next(1,60)).Select(One).ToList(); string old="{\"l\":["+string.Join(",",list)+"]}";
            for(int k=dice.Next(5);k>0;k--) switch(dice.Next(3)) { case 0: list.Insert(dice.Next(list.Count+1),One(1000+k)); break; case 1: if(list.Count>0) list.RemoveAt(dice.Next(list.Count)); break; default: if(list.Count>0) list[dice.Next(list.Count)]=One(k); break; }
            string now="{\"l\":["+string.Join(",",list)+"]}";
            Assert.AreEqual(now,There(old,Patch.Make(old,now)));
        }
        var big=Enumerable.Range(0,2000).Select(One).ToList(); string was=string.Join(",",big); big[900]=One(5); big.Insert(40,One(6)); string next=string.Join(",",big);
        var patch=Patch.Make(was,next); Assert.Less(patch.Length,400); Assert.AreEqual(next,There(was,patch));
        Assert.AreEqual("",There("abc",Patch.Make("abc",""))); Assert.AreEqual("abc",There("",Patch.Make("","abc")));
        Assert.Throws<InvalidDataException>(()=>There(was+" ",patch)); Assert.Throws<InvalidDataException>(()=>There(null,patch));
    }
}
