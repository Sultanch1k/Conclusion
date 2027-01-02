using System;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// The owner's table of 1 January 2027: how many horses a home keeps.
public sealed class Stall58Tests
{
    readonly HorseRules r=new();
    [TestCase(Grade.Room,1,1)] [TestCase(Grade.Flat,1,1)] [TestCase(Grade.Cottage,2,2)] [TestCase(Grade.Farmstead,2,2)] [TestCase(Grade.TownHouse,2,3)] [TestCase(Grade.Mansion,5,5)]
    public void TheHomeDecides(Grade g,int plain,int plus) { Assert.AreEqual(plain,r.StallsAt(g,false)); Assert.AreEqual(plus,r.StallsAt(g,true)); }

    // The same question to the land book itself: every address of the real map that one can live at.
    [Test] public void EveryAddressOfTheMapHasItsPlaces()
    {
        var text=System.IO.File.ReadAllText("Assets/Stage48/World48K.unity"); var all=System.Text.RegularExpressions.Regex.Matches(text,@"deed: (\d)\s+grade: (\d)").Select(m=>(deed:(Deed56)int.Parse(m.Groups[1].Value),grade:(Grade)int.Parse(m.Groups[2].Value))).ToArray();
        Assert.AreEqual(290,all.Count(a=>a.deed==Deed56.Yard)); Assert.True(all.Where(a=>a.deed==Deed56.Yard).All(a=>a.grade<=Grade.Mansion)); Assert.True(all.Where(a=>a.deed==Deed56.Flats).All(a=>a.grade==Grade.Flat)); Assert.True(all.Where(a=>a.deed==Deed56.Inn).All(a=>a.grade==Grade.Room));
        foreach(var a in all.Where(a=>a.deed is Deed56.Yard or Deed56.Flats or Deed56.Inn)) Assert.AreEqual(a.grade switch{Grade.Mansion=>5,Grade.Flat or Grade.Room=>1,_=>2},r.StallsAt(a.grade,false));
        Assert.AreEqual(1,Enum.GetValues(typeof(Grade)).Cast<Grade>().Count(g=>r.StallsAt(g,true)>r.StallsAt(g,false)),"only the town house");
    }
    [Test] public void AnOldStableComesBackWhole()
    {
        var s=JsonUtility.FromJson<StableData>("{\"horses\":[{\"line\":\"Village\",\"name\":\"А\",\"taken\":-1,\"brand\":1,\"number\":1234},{\"line\":\"Khan\",\"name\":\"Б\",\"taken\":-1,\"ridden\":900}],\"stalls\":3}").Sound(r);
        Assert.AreEqual(2,s.horses.Length); Assert.AreEqual(3,s.stalls); Assert.False(s.settled); Assert.True(s.horses.All(h=>h.Here)); Assert.AreEqual(1234,s.horses[0].number); Assert.AreEqual(900,s.horses[1].ridden);
    }
}
