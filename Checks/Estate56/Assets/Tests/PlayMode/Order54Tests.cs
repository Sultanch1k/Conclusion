#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using Conclusion.World;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

// Who may order on a server, and what a player can never do by himself.
public class Order54Tests : Wire48Base
{
    readonly Dictionary<NetworkManager,List<string>> chats=new(), notes=new();
    RSACryptoServiceProvider one, two;
    Visitor Of(string id)=>host.Visitors.Find(v=>v.Id==id);
    static List<string> Ear(NetworkManager n,string what,bool chat)
    {
        var l=new List<string>();
        n.CustomMessagingManager.RegisterNamedMessageHandler(what,(_,r)=>
        {
            var b=new byte[r.Length-r.Position]; r.ReadBytesSafe(ref b,b.Length);
            if(chat) { Assert.IsFalse(System.Text.Encoding.UTF8.GetString(b).Contains("день"),"talk is hidden on the wire"); b=Seals[n].Open(b); }
            using var x=new BinaryReader(new MemoryStream(b));
            if(!chat) { l.Add(x.ReadString()); return; }
            x.ReadByte(); x.ReadUInt16(); x.ReadString(); l.Add(x.ReadString());
        });
        return l;
    }
    IEnumerator Come(string id,RSACryptoServiceProvider pen)
    {
        Pen=pen; var n=Guest(id); chats[n]=Ear(n,"chat",true); notes[n]=Ear(n,"note",false);
        yield return Until(()=>Of(id) || n.DisconnectReason!="",15); last=n;
    }
    NetworkManager last;
    static void Say(NetworkManager n,byte kind,params string[] text)=>Tell(n,w=>{ w.Write(kind); foreach(var t in text) w.Write(t); },"say");
    [SetUp] public void Clean() { Peace.Forget(); Silent=false; Link.GuestWord=""; one=new RSACryptoServiceProvider(2048); two=new RSACryptoServiceProvider(2048); }
    [TearDown] public void End() { Peace.Forget(); Pen=null; one.Dispose(); two.Dispose(); }

    [UnityTest,Timeout(200000)] public IEnumerator OnlyTheTrustedGiveOrders()
    {
        yield return Come("keeper-54",one); var keeper=last; yield return Come("player-54",two); var player=last;
        Assert.IsTrue(Of("keeper-54")); Assert.IsTrue(Of("player-54")); int slot=Of("player-54").Slot, mine=Of("keeper-54").Slot;
        int coins=Of("player-54").Bag[Item.Coin];
        // A bare hand-made message of a player does nothing.
        Say(player,2,$"give {slot} Coin 500"); Say(player,2,$"kick {mine}"); yield return new WaitForSeconds(1);
        Assert.AreEqual(coins,Of("player-54").Bag[Item.Coin]); Assert.IsTrue(Of("keeper-54"));
        Say(player,4,"NOTTHECODE"); yield return new WaitForSeconds(.5f); Assert.AreEqual(Power.Player,Peace.PowerOf(Of("player-54").Pass));
        Say(keeper,4,Peace.Code); yield return Until(()=>Peace.PowerOf(Of("keeper-54").Pass)==Power.Admin,5); Assert.AreEqual(Power.Admin,Peace.PowerOf(Of("keeper-54").Pass));
        Say(keeper,2,$"give {slot} Coin 25"); yield return Until(()=>Of("player-54").Bag[Item.Coin]==coins+25,5); Assert.AreEqual(coins+25,Of("player-54").Bag[Item.Coin]);
        // A moderator keeps the peace and gives nothing.
        Say(keeper,2,$"trust {slot} 1"); yield return Until(()=>Peace.PowerOf(Of("player-54").Pass)==Power.Moderator,5);
        Say(player,2,$"give {slot} Coin 500"); Say(player,2,$"kick {mine}"); yield return new WaitForSeconds(1);
        Assert.AreEqual(coins+25,Of("player-54").Bag[Item.Coin]); Assert.IsTrue(Of("keeper-54"),"an administrator is not sent away by a moderator");
        Say(keeper,2,$"trust {slot} 0"); yield return new WaitForSeconds(.5f);
        // Brought over, healed.
        yield return new WaitForSeconds(1); Of("player-54").Fighter.GetType().GetProperty("Health").SetValue(Of("player-54").Fighter,20f);
        Say(keeper,2,$"bring {slot}"); yield return Until(()=>Vector3.Distance(Of("player-54").transform.position,Of("keeper-54").transform.position)<5,5); Assert.Less(Vector3.Distance(Of("player-54").transform.position,Of("keeper-54").transform.position),5);
        Say(keeper,2,$"heal {slot}"); yield return Until(()=>Of("player-54").Fighter.Health>90,5); Assert.Greater(Of("player-54").Fighter.Health,90);
        // The ban holds for the key, whatever name he takes.
        Say(keeper,2,$"ban {slot} 24 заважає іншим"); yield return Until(()=>!Of("player-54"),10); Assert.IsFalse(Of("player-54"));
        yield return Until(()=>!player.IsConnectedClient,10); StringAssert.Contains("заборонено",player.DisconnectReason);
        yield return Come("other-54",two); Assert.IsFalse(Of("other-54")); StringAssert.Contains("заборонено",last.DisconnectReason);
        Say(keeper,2,"unban player-54"); yield return Until(()=>Peace.Now.bans.Length==0,5);
        yield return Come("player-54",two); Assert.IsTrue(Of("player-54"),"let in again"); Assert.AreEqual(coins+25,Of("player-54").Bag[Item.Coin]);
        // The gate is closed for the new ones only.
        Say(keeper,2,"close 1"); yield return Until(()=>Peace.Now.closed,5); last.Shutdown(); yield return Until(()=>!Of("player-54"),10);
        yield return Come("player-54",two); Assert.IsFalse(Of("player-54")); Assert.IsTrue(Of("keeper-54"));
        Assert.IsTrue(Peace.Now.bans.Length==0); Assert.IsNotNull(host.Govern(Power.Admin,"test",null,"nonsense"));
    }
    [UnityTest,Timeout(200000)] public IEnumerator WordsGoWhereTheyShould()
    {
        yield return Come("near-54",one); var near=last; yield return Come("far-54",two); var far=last;
        Put(Of("far-54"),Of("near-54").transform.position+new Vector3(200,0,0)); Say(near,0,"тихо <b>тут</b>"); yield return Until(()=>chats[near].Count>0,5); yield return new WaitForSeconds(.5f);
        Assert.AreEqual(1,chats[near].Count); StringAssert.DoesNotContain("<",chats[near][0]); Assert.AreEqual(0,chats[far].Count,"too far to hear");
        Say(near,1,"добрий день усім"); yield return Until(()=>chats[far].Count>0,5); Assert.AreEqual("добрий день усім",chats[far][0]);
        yield return new WaitForSeconds(3); int before=chats[far].Count; for(int i=0;i<30;i++) Say(near,1,"x"+i); yield return new WaitForSeconds(1.5f);
        Assert.LessOrEqual(chats[far].Count-before,8,"a flood is cut"); yield return new WaitForSeconds(5);
        host.Govern(Power.Admin,"test",null,$"mute {Of("near-54").Slot} 5"); before=chats[far].Count; Say(near,1,"мене чути?"); yield return new WaitForSeconds(1); Assert.AreEqual(before,chats[far].Count);
        Say(far,5,"near-54","лається"); yield return Until(()=>Peace.Now.complaints.Length==1,5); Assert.AreEqual("near-54",Peace.Now.complaints[0].about);
        host.Govern(Power.Admin,"test",null,"say Увечері ярмарок"); yield return Until(()=>chats[far].Contains("Увечері ярмарок"),5); Assert.IsTrue(chats[far].Contains("Увечері ярмарок"));
    }
    [Test] public void CopiesOfTheWorldComeBack()
    {
        var at=Path.Combine(Application.temporaryCachePath,"Marks54-"+System.Guid.NewGuid().ToString("N"));
        var f=new SaveFiles(at); var d=host.Capture(); d.seconds=1000; f.Write(d); var name=f.Mark(); Assert.IsNotNull(name); f.MarkDay(); Assert.AreEqual(1,f.Marks().Length,"one a day");
        d.seconds=5000; f.Write(d); Assert.AreEqual(5000,f.Read(out _,out _).seconds); Assert.IsFalse(f.Return("../world")); Assert.IsTrue(f.Return(name)); Assert.AreEqual(1000,f.Read(out _,out _).seconds);
        Assert.IsTrue(Directory.GetFiles(Path.Combine(at,"Previous"),"world.json",SearchOption.AllDirectories).Length==1,"today is kept too");
        File.WriteAllText(Path.Combine(at,"world.json"),"{broken"); Assert.IsNull(f.Mark(),"a broken file is not a mark");
    }
    [UnityTest,Explicit,Timeout(300000)] public IEnumerator HowItLooks()
    {
        yield return Come("Остап",one); yield return Come("Марія",two); yield return Come("Іван Гук",null);
        Of("Остап").Bag.Add(Item.Coin,120); host.Complain("Марія","Остап","Забрав колоди з мого двору й не віддає"); Peace.Shut("x","y","Розбишака","лайка в розмові","Костя",72); Peace.Write("Костя: оголошення: Увечері ярмарок");
        var hud=Object.FindAnyObjectByType<GameHud>(); var doc=Object.FindAnyObjectByType<UIDocument>(); var rt=new RenderTexture(1600,900,24); doc.panelSettings.targetTexture=rt; Camera.main.targetTexture=rt;
        const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
        void Field(string n,object v)=>typeof(GameHud).GetField(n,F).SetValue(hud,v);
        IEnumerator Shot(string n) { yield return new WaitForSeconds(2); var i=new Texture2D(1600,900,TextureFormat.RGB24,false); yield return null; RenderTexture.active=rt; i.ReadPixels(new Rect(0,0,1600,900),0,0); i.Apply(); RenderTexture.active=null; File.WriteAllBytes("D:/CONCLUSION/Checks/Look52/"+n+".jpg",i.EncodeToJPG(88)); }
        hud.Toggle(GameHud.Panel.Desk); Field("deskMan",Of("Остап").Slot); yield return Shot("a_men"); Field("deskTab",1); yield return Shot("a_server"); Field("deskTab",2); yield return Shot("a_pleas");
        Field("deskTab",3); yield return Shot("a_bans"); hud.Toggle(GameHud.Panel.Desk); Put(Of("Марія"),host.player.transform.position+Vector3.right*2); Say(guests[1],0,"Добрий день! Продаєте мед?"); host.Proclaim("Увечері ярмарок коло столиці"); yield return new WaitForSeconds(.5f); Link.Current.Speak("Так, два горщики",false);
        typeof(GameHud).GetMethod("OpenTalk",F).Invoke(hud,null); yield return Shot("a_talk"); Camera.main.targetTexture=null; doc.panelSettings.targetTexture=null;
    }
}
#endif
