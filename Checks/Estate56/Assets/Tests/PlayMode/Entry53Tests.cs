#if UNITY_EDITOR
using System.Collections;
using System.Security.Cryptography;
using Conclusion.World;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;

// Nobody comes in under the name of another player, and nobody without the word of the server.
public class Entry53Tests : Wire48Base
{
    bool In(NetworkManager n,string id)=>host.Visitors.Exists(v=>v.Id==id) && n.IsConnectedClient;
    [UnityTest,Timeout(200000)] public IEnumerator AStrangerCannotTakeMyName()
    {
        Pen=null; Silent=false; Link.GuestWord="";
        try
        {
            var me=Guest("mine-53"); yield return Until(()=>In(me,"mine-53"),15); Assert.IsTrue(In(me,"mine-53"));
            host.Visitors.Find(v=>v.Id=="mine-53").Bag.Add(Item.Coin,77); int coins=host.Visitors.Find(v=>v.Id=="mine-53").Bag[Item.Coin];
            me.Shutdown(); yield return Until(()=>!host.Visitors.Exists(v=>v.Id=="mine-53"),15);
            Pen=new RSACryptoServiceProvider(2048);
            var thief=Guest("mine-53"); yield return Until(()=>!thief.IsListening || thief.DisconnectReason!="",15);
            Assert.IsFalse(host.Visitors.Exists(v=>v.Id=="mine-53"),"the thief is not in"); StringAssert.Contains("іншого комп",thief.DisconnectReason);
            Pen=null;
            var again=Guest("mine-53"); yield return Until(()=>In(again,"mine-53"),15);
            Assert.AreEqual(coins,host.Visitors.Find(v=>v.Id=="mine-53").Bag[Item.Coin],"my things wait for me");
            var twin=Guest("mine-53"); yield return Until(()=>!twin.IsListening || twin.DisconnectReason!="",15);
            StringAssert.Contains("уже тут",twin.DisconnectReason); Assert.IsTrue(In(again,"mine-53"));
            // His line has been dead for a while: the same key takes the place back with everything in it.
            yield return new WaitForSeconds(3.5f); var back=Guest("mine-53"); yield return Until(()=>!again.IsConnectedClient && In(back,"mine-53"),15);
            Assert.IsTrue(In(back,"mine-53")); Assert.AreEqual(1,host.Visitors.FindAll(v=>v.Id=="mine-53").Count); Assert.AreEqual(coins,host.Visitors.Find(v=>v.Id=="mine-53").Bag[Item.Coin]);
            // Says a name and stays silent: he sees nothing, can do nothing, and keeps nobody out.
            Silent=true; var mute=Guest("other-53"); yield return Until(()=>mute.IsConnectedClient,15); yield return new WaitForSeconds(1);
            Use(mute,"anything"); Assert.IsFalse(host.Visitors.Exists(v=>v.Id=="other-53"));
            Silent=false; var true1=Guest("other-53"); yield return Until(()=>In(true1,"other-53"),15); Assert.IsTrue(In(true1,"other-53"));
            yield return Until(()=>!mute.IsConnectedClient,25); Assert.IsFalse(mute.IsConnectedClient,"the silent one is sent away"); Assert.IsTrue(In(true1,"other-53"));
        }
        finally { Pen=null; Silent=false; }
    }
    [UnityTest,Timeout(200000)] public IEnumerator AServerMayAskForAWord()
    {
        Pen=null; Silent=false; Link.Close(); yield return Until(()=>!Link.Current && !NetworkManager.Singleton,10); yield return new WaitForSeconds(1);
        try
        {
            Link.HostWord="калина"; string no="?"; yield return Until(()=>(no=Link.Open(host,"127.0.0.1",Port))==null,10); Assert.IsNull(no);
            Link.GuestWord="верба"; var wrong=Guest("word-53"); yield return Until(()=>!wrong.IsListening || wrong.DisconnectReason!="",15);
            Assert.IsFalse(host.Visitors.Exists(v=>v.Id=="word-53")); StringAssert.Contains("Пароль",wrong.DisconnectReason);
            Link.GuestWord="калина"; var right=Guest("word-53"); yield return Until(()=>In(right,"word-53"),15); Assert.IsTrue(In(right,"word-53"));
        }
        finally { Link.HostWord=Link.GuestWord=""; }
    }
}
#endif
