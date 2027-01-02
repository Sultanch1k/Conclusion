using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;

// 47U: what a player is told when more people stand around him than fit into one letter.
public class CrowdWirePlayTests : WirePlay
{
    Visitor Man(string id)=>host.Company.Select(c=>c.who.GetComponent<Visitor>()).First(v=>v.Name==id);
    static (bool whole,List<int> people) Read(byte[] letter)
    {
        using var r=new BinaryReader(new MemoryStream(letter));
        r.ReadDouble(); r.ReadDouble(); r.ReadBytes(5); r.ReadUInt32(); r.ReadBytes(12);
        bool whole=r.ReadBoolean();
        for(int k=r.ReadByte();k>0;k--) { int i=r.ReadByte(); Beast.Read(r); if(Object.FindAnyObjectByType<HamletServer>().wild[i] is Bandit) Look.Read(r); else Look.ReadPlace(r); }
        var people=new List<int>();
        for(int n=r.ReadUInt16();n>0;n--) { people.Add(r.ReadUInt16()); Look.Read(r); }
        while(r.ReadUInt16()!=ushort.MaxValue) Look.Read(r);
        Assert.AreEqual(letter.Length,r.BaseStream.Position,"Every letter can be read without the others");
        return (whole,people);
    }

    [UnityTest,Timeout(120000)] public IEnumerator ACrowdComesInPartsAndNobodyIsForgotten()
    {
        const int Many=60;
        Link.Close();
        yield return Until(()=>!GameObject.Find("Link"),5);
        Assert.IsNull(Link.Serve(host,"Ярмарок","127.0.0.1",Port,Many));
        var all=new List<NetworkManager>();
        for(int i=0;i<Many;i++) { all.Add(Guest("c"+i)); if(i%4==3) yield return null; }
        yield return Until(()=>host.Company.Count==Many,30);
        Assert.AreEqual(Many,host.Company.Count);
        for(int i=0;i<Many;i++) Put(Man("c"+i),host.trader.access.position+new Vector3(i%8-3.5f,0,i/8-3.5f)*1.5f);
        yield return null;

        var eye=Man("c0");
        var heard=new HashSet<int>();
        float began=Time.unscaledTime;
        while(heard.Count<Many && Time.unscaledTime-began<2)
        {
            var letters=Link.Current.Pictures(eye);
            Assert.LessOrEqual(letters.Count,2);
            foreach(var l in letters)
            {
                Assert.LessOrEqual(l.Length,1180,"One packet");
                var (whole,people)=Read(l);
                Assert.False(whole,"A part does not say that the others are gone");
                Assert.AreEqual(people.Count,people.Distinct().Count());
                heard.UnionWith(people);
            }
            yield return null;
        }
        Assert.AreEqual(Many,heard.Count,"Everybody is told about, the long unheard ones first");
        Assert.Less(Time.unscaledTime-began,1);

        // One more than there are seats does not come in, and nobody falls out because of it.
        var extra=Guest("late");
        yield return Until(()=>!string.IsNullOrEmpty(extra.DisconnectReason),10);
        StringAssert.Contains("немає",extra.DisconnectReason.ToLower());
        // An older game is not let in either.
        all[^1].Shutdown();
        yield return Until(()=>host.Company.Count==Many-1,10);
        var old=Guest("old",Link.Protocol-1);
        yield return Until(()=>!string.IsNullOrEmpty(old.DisconnectReason),10);
        Assert.IsNotEmpty(old.DisconnectReason);
        Assert.AreEqual(Many-1,host.Company.Count);

        // When the crowd is gone, one whole letter is enough again.
        foreach(var g in all.Skip(5)) g.Shutdown();
        yield return Until(()=>host.Company.Count==5,20);
        Put(eye,host.land.Rest(host.trader.access.position));
        yield return null;
        var few=Link.Current.Pictures(eye);
        Assert.AreEqual(1,few.Count);
        Assert.True(Read(few[0]).whole);
        Assert.AreEqual(5,Read(few[0]).people.Count);
    }
    [UnityTest,Timeout(90000)] public IEnumerator PreviousPacketSurvivesFreshPoseAndReuse()
    {
        Link.Close();
        yield return Until(()=>!GameObject.Find("Link"),5);
        Assert.IsNull(Link.Serve(host,"Buffer","127.0.0.1",Port,4));
        var one=Guest("first");
        var two=Guest("second");
        yield return Until(()=>host.Company.Count==2,20);
        Assert.AreEqual(2,host.Company.Count);
        var a=Man("first");
        var b=Man("second");
        var here=host.land.Rest(host.trader.access.position);
        Put(a,here);
        Put(b,here+Vector3.right);
        yield return null;
        var old=Link.Current.Picture(a);
        var saved=(byte[])old.Clone();
        var original=Read(old);
        Assert.True(original.whole);
        Assert.AreEqual(2,original.people.Count);
        for(int i=0;i<6;i++)
        {
            Put(b,here+Vector3.right*(2+i));
            yield return null;
            foreach(var who in new[]{b,a}){
                byte[] fresh=Link.Current.Picture(who);
                Assert.AreNotSame(old,fresh);
                Assert.LessOrEqual(fresh.Length,1180);
                CollectionAssert.AreEquivalent(original.people,Read(fresh).people);
            }
            CollectionAssert.AreEqual(saved,old);
        }
        Assert.True(one.IsConnectedClient && two.IsConnectedClient);
    }

}
