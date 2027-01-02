#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Conclusion.World;
using NUnit.Framework;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object=UnityEngine.Object;

// The host is the real one. Guests are bare connections, so a test can also send what the game never would.
public abstract class Wire48Base
{
    // Two editors may run these tests at the same time.
    protected static readonly ushort Port=(ushort)(17000+System.Diagnostics.Process.GetCurrentProcess().Id%3000);
    protected HamletServer host;
    protected readonly List<NetworkManager> guests=new();

    [UnitySetUp] public IEnumerator Load()
    {
        yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Stage48/World48K.unity",new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;
        host=Object.FindAnyObjectByType<HamletServer>();
        host.player.GetComponent<PlayerView>().enabled=false;
        Assert.IsNull(Link.Open(host,"127.0.0.1",Port));
    }
    [UnityTearDown] public IEnumerator Leave()
    {
        foreach(var g in guests) if(g.IsListening) g.Shutdown();
        yield return Until(()=>!guests.Exists(g=>g.IsListening || g.ShutdownInProgress),5);
        foreach(var g in guests) Object.Destroy(g.gameObject);
        guests.Clear();
        Link.Close();
        yield return Until(()=>!Link.Current,5);
        Time.timeScale=1;
        yield return null;
    }
    // Carries everything a marked place asks for out of the store of its household, without the way there and back.
    protected void Fill(Building b) { host.Stack(b,host.StoreOf(b.Lot),host.CraftPace,int.MaxValue); Assert.AreEqual(0,b.Owed.Count,b.name); }
    // The levels of the house have tests of their own.
    protected void OpenEverything()
    {
        host.farm=Object.Instantiate(host.farm);
        foreach(var b in host.Buildings) typeof(Building).GetProperty("Rule").SetValue(b,Array.Find(host.farm.build.list,r=>r.id==b.Rule.id));
        foreach(var b in host.farm.build.list) { b.house=0; foreach(var s in b.steps) { s.house=0; s.takes=Array.Empty<string>(); } }
    }
    protected static IEnumerator Until(Func<bool> done,float seconds) { for(float end=Time.realtimeSinceStartup+seconds;!done() && Time.realtimeSinceStartup<end;) yield return null; }

    protected static System.Security.Cryptography.RSACryptoServiceProvider Pen;
    protected static bool Silent;
    protected static readonly Dictionary<NetworkManager,Seal> Seals=new();
    protected NetworkManager Guest(string id,int protocol=Link.Protocol,Side side=Side.Host)
    {
        var g=new GameObject("Bare guest "+id);
        g.SetActive(false);
        Object.DontDestroyOnLoad(g);
        var wire=g.AddComponent<UnityTransport>();
        wire.SetConnectionData(true,"127.0.0.1",Port);
        var n=g.AddComponent<NetworkManager>();
        n.NetworkConfig=new NetworkConfig{NetworkTransport=wire,EnableSceneManagement=false,ForceSamePrefabs=false,ConnectionApproval=true,
            ConnectionData=Encoding.UTF8.GetBytes($"{{\"protocol\":{protocol},\"id\":\"{id}\",\"name\":\"{id}\",\"side\":{(int)side}}}")};
        g.SetActive(true);
        guests.Add(n);
        Assert.True(n.StartClient());
        n.CustomMessagingManager.RegisterNamedMessageHandler("prove",(_,r)=>
        {
            var asked=new byte[r.Length-r.Position]; r.ReadBytesSafe(ref asked,asked.Length);
            if(Silent) return;
            var said=Passport.Reply(asked,id,Link.GuestWord,out var seal,Pen);
            Seals[n]=seal;
            Tell(n,w=>w.Write(said),"proof");
        });
        return n;
    }
    protected static void Tell(NetworkManager from,Action<BinaryWriter> fill,string what="step")
    {
        using var s=new MemoryStream();
        using var w=new BinaryWriter(s);
        fill(w);
        w.Flush();
        using var b=new FastBufferWriter((int)s.Length+128,Allocator.Temp);
        b.WriteBytesSafe(what=="say"?Seals[from].Close(s.ToArray()):s.ToArray());
        from.CustomMessagingManager.SendNamedMessage(what,NetworkManager.ServerClientId,b);
    }
    protected static void Walk(NetworkManager who,uint number,float x,float z,bool run=false) => Tell(who,w=>{ w.Write(number); w.Write(x); w.Write(z); w.Write(run); w.Write((byte)0); w.Write(false); });

    protected static void Use(NetworkManager who,string place) => Tell(who,w=>{ w.Write((byte)0); w.Write(place); },"ask");
    protected static void Sell(NetworkManager who,int index,int quantity,int revision,bool buy=false) => Tell(who,w=>{ w.Write((byte)1); w.Write((byte)index); w.Write(buy); w.Write(quantity); w.Write(revision); },"ask");
    protected static void Put(Visitor v,Vector3 at)
    {
        var body=v.GetComponent<CharacterController>();
        body.enabled=false;
        v.transform.position=at+Vector3.up*.05f;
        body.enabled=true;
        Physics.SyncTransforms();
    }
    protected WorldSite Tree() => Array.Find(host.sites,s=>s.kind==SiteKind.Timber && s.units>2 && s.Occupant==null);
}

public class Play48Smoke:Wire48Base {
 [UnityTest] public IEnumerator LoadAndConnect(){
 Assert.AreEqual(290,host.land.lots.Length);
 Assert.GreaterOrEqual(host.sites.Length,193); Assert.GreaterOrEqual(host.wild.Length,48);
 Assert.IsTrue(UnityEngine.AI.NavMesh.SamplePosition(host.player.transform.position,out _,3,1));
 var guest=Guest("guest48");yield return Until(()=>guest.IsConnectedClient && host.Company.Count==1,15);
 Assert.IsTrue(guest.IsConnectedClient);Assert.AreEqual(1,host.Company.Count);
 var active=Object.FindObjectsByType<UnityEngine.AI.NavMeshAgent>(FindObjectsSortMode.None).Where(a=>a.isActiveAndEnabled).ToArray();
 Debug.Log($"48Live agents {active.Count(a=>a.isOnNavMesh)}/{active.Length}");
 Assert.True(active.All(a=>a.isOnNavMesh));
 }
}
#endif






