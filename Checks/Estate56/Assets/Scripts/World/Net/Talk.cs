using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Netcode;
using UnityEngine;

namespace Conclusion.World
{
    // Words between players, and the desk of those who keep the peace. Everything is decided on the server.
    public sealed partial class Link
    {
        public const string Banned="Вам заборонено заходити на цей сервер", Sent="Вас попросили вийти з гри", Shut="Сервер тимчасово не приймає гравців";
        const int Longest=160;
        const float Near=40;
        enum Say49 : byte { Near, All, Order, Desk, Code, Complain }
        public readonly struct Word { public readonly string name, text; public readonly bool all, news, mine; public readonly float at; public Word(string name,string text,bool all,bool news,bool mine) { this.name=name; this.text=text; this.all=all; this.news=news; this.mine=mine; at=Time.unscaledTime; } }
        public static readonly List<Word> Talk=new();
        public static int WordRevision { get; private set; }
        // Whom this player does not want to hear. Kept until the game is closed.
        public static readonly HashSet<string> Deaf=new();
        public DeskData Desk { get; private set; }
        public int DeskRevision { get; private set; }
        int MySlot=>slot;
        public bool HasWord=>stretched!=null;

        void OpenTalk(bool server)
        {
            Talk.Clear();
            var post=net.CustomMessagingManager;
            if(server) { post.RegisterNamedMessageHandler("say",HearWords); return; }
            post.RegisterNamedMessageHandler("chat",(from,data)=>
            {
                if(from!=NetworkManager.ServerClientId) return;
                OpenSealed(data,seal,r=> { byte kind=r.ReadByte(); int slot=r.ReadUInt16(); var name=r.ReadString(); var text=r.ReadString(); Keep(new Word(name,text,kind==1,kind==2,slot==MySlot)); });
            });
            post.RegisterNamedMessageHandler("desk",(from,data)=>
            {
                if(from!=NetworkManager.ServerClientId) return;
                OpenSealed(data,seal,r=> { Desk=JsonUtility.FromJson<DeskData>(Unpack(r)); DeskRevision++; });
            });
        }
        // Mine, when this player is the guest.
        Seal seal;
        void Whisper(string what,ulong to,Seal with,Action<BinaryWriter> fill)
        {
            if(with==null) return;
            using var s=new MemoryStream(); using var w=new BinaryWriter(s); fill(w); w.Flush();
            Send(what,to,with.Close(s.ToArray()));
        }
        static void OpenSealed(FastBufferReader data,Seal with,Action<BinaryReader> read)
        {
            if(with==null) return;
            Open(data,r=> { byte[] text; try { text=with.Open(r.ReadBytes((int)(r.BaseStream.Length-r.BaseStream.Position))); } catch(System.Security.Cryptography.CryptographicException) { throw new InvalidDataException(); } using var x=new BinaryReader(new MemoryStream(text)); read(x); });
        }
        static void Keep(Word w)
        {
            if(!w.news && !w.mine && Deaf.Contains(w.name)) return;
            Talk.Add(w); if(Talk.Count>80) Talk.RemoveAt(0);
            WordRevision++;
        }

        // ------------------------------------------------------------ from this computer
        // Returns null when the words are on their way.
        public string Speak(string text,bool all)
        {
            text=Peace.Clean(text,Longest);
            if(text=="") return null;
            if(stage==Stage.Visiting) { Whisper("say",NetworkManager.ServerClientId,seal,w=>{ w.Write((byte)(all?Say49.All:Say49.Near)); w.Write(text); }); return null; }
            if(stage!=Stage.Hosting || server!=null) return "Поруч нікого немає";
            Spread(0,PlayerName,host.player.transform.position,text,all);
            return null;
        }
        public void Rule(string line)
        {
            if(stage==Stage.Visiting) Whisper("say",NetworkManager.ServerClientId,seal,w=>{ w.Write((byte)Say49.Order); w.Write(line); });
            else if(stage==Stage.Hosting && host) { if(host.Govern(Power.Admin,PlayerName,host.Hero,line) is {} said) host.Report(said); askDesk=0; }
        }
        float askDesk;
        // Called while the window is open.
        public void LookAtDesk()
        {
            if(Time.unscaledTime<askDesk) return;
            askDesk=Time.unscaledTime+1.5f;
            if(stage==Stage.Visiting) Whisper("say",NetworkManager.ServerClientId,seal,w=>w.Write((byte)Say49.Desk));
            else if(stage==Stage.Hosting && host) { Desk=host.Desk(Power.Admin); DeskRevision++; }
        }
        public void EnterCode(string code) { if(stage==Stage.Visiting) Whisper("say",NetworkManager.ServerClientId,seal,w=>{ w.Write((byte)Say49.Code); w.Write(Peace.Clean(code,40)); }); askDesk=Time.unscaledTime+.5f; }
        public void Complain(string about,string text)
        {
            if(stage==Stage.Visiting) Whisper("say",NetworkManager.ServerClientId,seal,w=>{ w.Write((byte)Say49.Complain); w.Write(Peace.Clean(about,40)); w.Write(Peace.Clean(text,300)); });
        }

        // ------------------------------------------------------------ on the server
        void HearWords(ulong client,FastBufferReader data)
        {
            var m=members.Find(x=>x.client==client);
            if(m==null || !m.who || !host || data.Length-data.Position>3000) return;
            // A short burst is a talk, a long one is a flood.
            m.breath=Mathf.Max(m.breath,Time.unscaledTime-6)+1;
            if(m.breath>Time.unscaledTime) { if(m.breath<Time.unscaledTime+1.2f) Note(m.who,"Не так швидко"); m.breath=Mathf.Min(m.breath,Time.unscaledTime+3); return; }
            OpenSealed(data,m.seal,r=>
            {
                var what=(Say49)r.ReadByte();
                var power=Peace.PowerOf(m.pass);
                switch(what)
                {
                    case Say49.Near: case Say49.All:
                        var text=Peace.Clean(r.ReadString(),Longest);
                        if(text=="") return;
                        if(m.who.MutedUntil>Time.unscaledTime) { Note(m.who,$"Вам ще {Mathf.CeilToInt((m.who.MutedUntil-Time.unscaledTime)/60)} хв заборонено писати"); return; }
                        Spread(m.slot,m.name,m.who.transform.position,text,what==Say49.All);
                        return;
                    case Say49.Order:
                        m.breath-=.7f;
                        if(host.Govern(power,m.name,m.who.Fighter,r.ReadString()) is {} said && m.who) Note(m.who,said);
                        if(members.Contains(m)) SendDesk(m);
                        return;
                    case Say49.Desk: m.breath-=.8f; SendDesk(m); return;
                    case Say49.Code:
                        var tried=r.ReadString().Trim().ToUpperInvariant();
                        if(++m.guesses>5) { Peace.Write(m.name+": забагато хибних кодів"); Expel(m.who,Sent); return; }
                        if(tried!=Peace.Code) { Note(m.who,"Код не підходить"); return; }
                        m.guesses=0; Peace.Trust(m.pass,m.name,Power.Admin); Peace.Write(m.name+": тепер адміністратор"); Note(m.who,"Тепер ви адміністратор цього сервера"); SendDesk(m);
                        return;
                    case Say49.Complain: Note(m.who,host.Complain(m.name,r.ReadString(),r.ReadString())); return;
                    default: throw new InvalidDataException();
                }
            });
        }
        void SendDesk(Member m)
        {
            var power=Peace.PowerOf(m.pass);
            var now=JsonUtility.ToJson(power==Power.Player?new DeskData():host.Desk(power));
            Whisper("desk",m.client,m.seal,w=>Pack(w,now));
        }
        void Spread(int slot,string name,Vector3 from,string text,bool all)
        {
            foreach(var m in members)
                if(m.who && (all || m.slot==slot || (m.who.transform.position-from).sqrMagnitude<Near*Near))
                    Whisper("chat",m.client,m.seal,w=>{ w.Write((byte)(all?1:0)); w.Write((ushort)slot); w.Write(name); w.Write(text); });
            if(server==null && (all || slot==0 || (host.player.transform.position-from).sqrMagnitude<Near*Near)) Keep(new Word(name,text,all,false,slot==0));
        }
        internal void Shout(string text)
        {
            foreach(var m in members) if(m.who) Whisper("chat",m.client,m.seal,w=>{ w.Write((byte)2); w.Write((ushort)0); w.Write(""); w.Write(text); });
            if(server==null) Keep(new Word("",text,true,true,false));
        }
        internal void Expel(Visitor who,string why)
        {
            var m=members.Find(x=>x.who==who);
            if(m==null) return;
            Depart(m.client);
            net.DisconnectClient(m.client,why);
        }
        internal void Reword(string word) { HostWord=word; stretched=string.IsNullOrEmpty(word)?null:Passport.Stretch(word,salt); }
        internal int PingOf(Visitor v) => members.Find(x=>x.who==v) is {} m?(int)wire.GetCurrentRtt(m.client):0;
    }
}
