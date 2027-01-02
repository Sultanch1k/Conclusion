using System;
using System.IO;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;

public class SaveTests
{
    string folder;
    SaveFiles files;
    [SetUp] public void Make()
    {
        folder=Path.Combine(Path.GetTempPath(),"conclusion-saves-"+Guid.NewGuid().ToString("N"));
        files=new SaveFiles(folder);
    }
    [TearDown] public void Drop() { if(Directory.Exists(folder)) Directory.Delete(folder,true); }

    static SaveData World(double seconds) => new(){saveVersion=SaveData.Current,worldId="w",seconds=seconds,pace=1,hero=new HeroData{health=80}};
    string Main=>Path.Combine(folder,"world.json");
    int Count=>Directory.GetFiles(folder,"world.*.json").Length;

    [Test] public void ReadsBackWhatWasWritten()
    {
        Assert.IsNull(files.Read(out var none,out _));
        Assert.IsNull(none);
        var d=World(1234.5);
        d.bag=new[]{new Amount{item="Coin",n=7}};
        files.Write(d);
        var back=files.Read(out var problem,out _);
        Assert.IsNull(problem);
        Assert.AreEqual(1234.5,back.seconds);
        Assert.AreEqual(("Coin",7d),(back.bag[0].item,back.bag[0].n));
        Assert.False(File.Exists(Main+".tmp"));
    }

    [Test] public void KeepsThreeOlderCopies()
    {
        for(int i=1;i<=6;i++) files.Write(World(i),0);
        Assert.AreEqual(3,Count);
        Assert.AreEqual(6,files.Read(out _,out _).seconds);
        Assert.AreEqual(5,JsonUtility.FromJson<SaveData>(File.ReadAllText(Path.Combine(folder,"world.1.json"))).seconds);
        Assert.AreEqual(3,JsonUtility.FromJson<SaveData>(File.ReadAllText(Path.Combine(folder,"world.3.json"))).seconds);
    }

    [Test] public void FrequentSavesDoNotPushCopiesOut()
    {
        for(int i=1;i<=6;i++) files.Write(World(i));
        Assert.AreEqual(1,Count);
    }

    [TestCase("")]
    [TestCase("{\"saveVersion\":1,\"worldId\":\"w\",\"seco")]
    [TestCase("{\"saveVersion\":1,\"worldId\":\"w\",\"seconds\":-5}")]
    public void DamagedFileFallsBackToTheCopy(string text)
    {
        files.Write(World(1),0);
        files.Write(World(2),0);
        File.WriteAllText(Main,text);
        var d=files.Read(out var problem,out var newer);
        Assert.AreEqual(1,d.seconds);
        Assert.IsNotNull(problem);
        Assert.False(newer);
        files.Write(World(3),0);
        Assert.AreEqual(1,JsonUtility.FromJson<SaveData>(File.ReadAllText(Path.Combine(folder,"world.1.json"))).seconds,"A damaged file never becomes a copy");
    }

    // Worlds from before the settlement know nothing of it, neither the world nor its guests.
    [Test] public void AWorldFromBeforeTheSettlementStillOpens()
    {
        var d=World(5);
        d.guests=new[]{new GuestData{id="ivan",name="Іван",health=50}};
        var text=JsonUtility.ToJson(d);
        // The whole branch goes, however much has grown on it since.
        int from=text.IndexOf(",\"folk\":{"), to=text.IndexOf('{',from), deep=0; do { if(text[to]=='{') deep++; else if(text[to]=='}') deep--; to++; } while(deep>0); text=text.Remove(from,to-from);
        foreach(var gone in new[]{",\"regards\":\\[\\]",",\"keen\":[0-9.]+"}) text=System.Text.RegularExpressions.Regex.Replace(text,gone,"");
        StringAssert.DoesNotContain("folk",text); StringAssert.DoesNotContain("regards",text); StringAssert.DoesNotContain("keen",text);
        Directory.CreateDirectory(folder);
        File.WriteAllText(Main,text);
        var back=files.Read(out var problem,out _);
        Assert.IsNull(problem);
        Assert.AreEqual(0,back.folk.homes.Length);
        Assert.AreEqual(0,back.guests[0].regards.Length);
    }

    [Test] public void NewerVersionIsRefusedAndLeftAlone()
    {
        files.Write(World(1),0);
        var d=World(2);
        d.saveVersion=SaveData.Current+1;
        File.WriteAllText(Main,JsonUtility.ToJson(d));
        Assert.IsNull(files.Read(out var problem,out var newer));
        Assert.True(newer);
        StringAssert.Contains("новішою",problem);
    }

    [Test] public void NewGameKeepsTheOldWorldAside()
    {
        files.Write(World(1),0);
        files.Write(World(2),0);
        files.SetAside();
        Assert.IsNull(files.Read(out _,out _));
        Assert.AreEqual(2,Directory.GetFiles(Path.Combine(folder,"Previous"),"*.json",SearchOption.AllDirectories).Length);
    }

    [Test] public void BadNumbersAreRejected()
    {
        Assert.IsNull(World(1).Problem());
        var d=World(1); d.hero.at=new Vector3(float.NaN,0,0);
        Assert.IsNotNull(d.Problem());
        d=World(1); d.store=new[]{new Amount{item="Food",n=-3}};
        Assert.IsNotNull(d.Problem());
        d=World(1); d.family=new[]{new PersonData{id="x",satiety=140}};
        Assert.IsNotNull(d.Problem());
        // A relative of a homestead, and one that says nonsense about where he lives.
        d.family=new[]{new PersonData{id="kin-1-1",called="Олена",estate=1,woman=true,satiety=60,energy=60,health=100,social=50}};
        Assert.IsNull(d.Problem());
        d.family[0].estate=-2;
        Assert.IsNotNull(d.Problem());
    }
}
