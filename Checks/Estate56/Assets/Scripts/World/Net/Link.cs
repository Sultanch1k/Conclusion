using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace Conclusion.World
{
    // The wire between the world and its players. The world decides everything. Guests send where they want to go
    // and receive pictures of it. LOGIC 1.2: Listen Host, 2 to 4 players, or a dedicated server without a hero.
    [DefaultExecutionOrder(100)]
    public sealed partial class Link : MonoBehaviour
    {
        public const int Protocol=69, Most=8;
        public const ushort Port=7777;
        const int Limit=4<<20;
        const string Foreign="Під цим гравцем уже заходили з іншого комп’ютера", Locked="Пароль не підходить", Strange="Гра не впізнала гостя", Other="У вас різні версії гри", Twice="Цей гравець уже тут", Full="Місць більше немає";
        const float SendEvery=.05f, SayEvery=.033f, Behind=.12f;
        public enum Stage { Off, Hosting, Joining, Visiting }
        public static Link Current { get; private set; }
        public static Stage State=>Current?Current.stage:Stage.Off;
        // Why the last connection ended. The next world tells it.
        public static string News;
        public static int Revision { get; private set; }

        [Serializable] sealed class Card { public int protocol; public string id, name; public byte side; }
        sealed class Member { public byte[] question; public string pass; public float quizzed=-1, lastWord, breath; public int guesses; public Seal seal; public int stage=-1; public float reeled; public ulong client; public int slot; public string id, name; public Side side; public float asked, calm, told; public string purse, kin, folk; public float heard, met; public int board=-1; public Visitor who; public string land; public int lands; public double[] last={}; public double full=double.NegativeInfinity; public long sign; public int vital; public string inside, mine56; public int insideWorks, insideKey, book56, bookAt=-1, mineAt=-1; public float insideNext, mineNext; }

        Stage stage;
        NetworkManager net;
        UnityTransport wire;
        HamletServer host;
        readonly List<Member> members=new();
        bool over, reload, closing;
        int seats=Most-1;
        // The name of a dedicated server. Null while a player is the host.
        string server;

        public static string PlayerName { get => Told("-name") ?? PlayerPrefs.GetString("player.name",Tongue.Say("Гість")); set => PlayerPrefs.SetString("player.name",Clean(value)); }
        // The country he chooses when he comes into somebody else's world for the first time.
        public static Side PlayerSide { get { int v=Told("-side") is {} raw ? (Enum.TryParse<Side>(raw,true,out var s)?(int)s:0):PlayerPrefs.GetInt("player.side",0);return v>=0 && v<=(int)Side.Khan?(Side)v:Side.Host; } set => PlayerPrefs.SetInt("player.side",(int)value); }
        public static string PlayerId
        {
            get
            {
                if(Told("-player") is {} told) return told;
                var id=PlayerPrefs.GetString("player.id","");
                if(id=="") PlayerPrefs.SetString("player.id",id=Guid.NewGuid().ToString("N"));
                return id;
            }
        }
        // Several games on one computer need different players.
        internal static string Told(string key)
        {
            var a=Environment.GetCommandLineArgs();
            int i=Array.IndexOf(a,key);
            return i>=0 && i+1<a.Length?a[i+1]:null;
        }
        static string Clean(string s)
        {
            s=new string((s??"").Where(c=>!char.IsControl(c) && c is not ('<' or '>')).Take(20).ToArray()).Trim();
            return s==""?"Гість":s;
        }

        // ------------------------------------------------------------ opening and closing
        static Link Make()
        {
            // The world of a host must go on while the window is behind another one.
            background=Application.runInBackground;
            Application.runInBackground=true;
            var g=new GameObject("Link");
            g.SetActive(false);
            DontDestroyOnLoad(g);
            var l=g.AddComponent<Link>();
            l.wire=g.AddComponent<UnityTransport>();
            l.net=g.AddComponent<NetworkManager>();
            l.net.NetworkConfig=new NetworkConfig{ClientConnectionBufferTimeout=45,NetworkTransport=l.wire,EnableSceneManagement=false,ForceSamePrefabs=false,ConnectionApproval=true,
                ConnectionData=Encoding.UTF8.GetBytes(JsonUtility.ToJson(new Card{protocol=Protocol,id=PlayerId,name=PlayerName,side=(byte)PlayerSide}))};
            l.wire.ConnectTimeoutMS=1000;
            l.wire.MaxConnectAttempts=8;
            g.SetActive(true);
            return Current=l;
        }

        public static string Open(HamletServer host,string listen="0.0.0.0",ushort port=Port) => Begin(host,true,null,listen,port,Most-1);
        // A dedicated server. All seats are for guests, the world has no hero of its own.
        public static string Serve(HamletServer host,string name,string listen="0.0.0.0",ushort port=Port,int seats=Dedicated.Seats) => Begin(host,false,Clean(name),listen,port,seats);
        static string Begin(HamletServer host,bool plays,string name,string listen,ushort port,int seats)
        {
            if(Current || !host || !host.IsServer || host.Choosing || plays && !host.Hosted) return "Зараз не вийде";
            var l=Make();
            l.host=host;
            l.seats=seats;
            l.server=name;
            l.wire.SetConnectionData(true,"127.0.0.1",port,listen);
            if(seats>16) l.wire.MaxPacketQueueSize=8192;
            l.net.ConnectionApprovalCallback=l.Judge;
            l.net.OnClientConnectedCallback+=l.Arrive;
            l.net.OnClientDisconnectCallback+=l.Depart;
            if(!(plays?l.net.StartHost():l.net.StartServer())) { l.Drop(); return "Не вдалося відкрити гру. Можливо, порт "+port+" зайнятий"; }
            Passport.Gate();
            l.salt=Passport.Random(16);
            l.stretched=string.IsNullOrEmpty(HostWord)?null:Passport.Stretch(HostWord,l.salt);
            l.net.CustomMessagingManager.RegisterNamedMessageHandler("proof",l.Verify);
            l.net.CustomMessagingManager.RegisterNamedMessageHandler("step",l.Hear);
            l.net.CustomMessagingManager.RegisterNamedMessageHandler("ask",l.Answer);
            l.OpenTalk(true);
            l.stage=Stage.Hosting;
            if(!plays) host.Vacate();
            Revision++;
            return null;
        }

        public static string Join(HamletServer own,string address,ushort port=Port)
        {
            if(Current || !own || !own.IsServer) return "Зараз не вийде";
            address=(address??"").Trim();
            if(address.Contains(':'))
            {
                var part=address.Split(':');
                if(part.Length!=2 || !ushort.TryParse(part[1],out port)) return "Адреса має вигляд 192.168.0.10";
                address=part[0];
            }
            if(!System.Net.IPAddress.TryParse(address,out var ip) || ip.AddressFamily!=AddressFamily.InterNetwork) return "Адреса має вигляд 192.168.0.10";
            Passport.Prepare();
            var l=Make();
            l.host=own;
            l.wire.MaxPacketQueueSize=512; l.wire.SetConnectionData(true,address,port);
            l.net.OnClientDisconnectCallback+=l.Lost;
            if(!l.net.StartClient()) { l.Drop(); return "Не вдалося почати з’єднання"; }
            var post=l.net.CustomMessagingManager;
            post.RegisterNamedMessageHandler("prove",l.Prove);
            post.RegisterNamedMessageHandler("world",l.Enter);
            post.RegisterNamedMessageHandler("ferry48",l.ReceiveFerries);
            post.RegisterNamedMessageHandler("names",l.Meet);
            post.RegisterNamedMessageHandler("wear",l.HearWear); post.RegisterNamedMessageHandler("mace",l.HearMace);
            post.RegisterNamedMessageHandler("look",l.Watch);
            post.RegisterNamedMessageHandler("land",l.Till);
            post.RegisterNamedMessageHandler("part",l.Part);
            post.RegisterNamedMessageHandler("arrow",l.Shoot);
            post.RegisterNamedMessageHandler("picked",l.Pick);
            post.RegisterNamedMessageHandler("own",l.Receive);
            post.RegisterNamedMessageHandler("kin",l.Hearken);
            post.RegisterNamedMessageHandler("board",l.Study);
            post.RegisterNamedMessageHandler("folk",l.Listen);
            post.RegisterNamedMessageHandler("line",l.Reel);
            post.RegisterNamedMessageHandler("note",l.Read);
            post.RegisterNamedMessageHandler("room",l.SeeInside);
            post.RegisterNamedMessageHandler("realty",l.SeeBook);
            post.RegisterNamedMessageHandler("mine56",l.SeeMine);
            l.OpenTalk(false);
            l.stage=Stage.Joining;
            Revision++;
            return null;
        }

        // The player closes the game for others, or goes home.
        public static void Close()
        {
            if(!Current) return;
            Current.reload=Current.stage==Stage.Visiting;
            Current.over=true;
        }

        static bool background;
        void Drop()
        {
            if(Current==this) { Current=null; Application.runInBackground=background; }
            Revision++;
            stage=Stage.Off;
            net.OnClientConnectedCallback-=Arrive;
            net.OnClientDisconnectCallback-=Depart;
            net.OnClientDisconnectCallback-=Lost;
            if(net.IsListening) net.Shutdown();
            if(host) foreach(var m in members) if(m.who) host.Farewell(m.who);
            members.Clear();
            if(host) host.Company.Clear();
            closing=true;
        }
        void OnDestroy() { if(Current==this) Current=null; }

        // Reserve identity and seat at approval, then release snapshots in bounded batches.
        readonly Queue<(ulong client,NetworkManager.ConnectionApprovalResponse response)> admissions=new();
        void Update()
        {
            if(closing)
            {
                // The transport must outlive the last words of the manager.
                if(!net.IsListening && !net.ShutdownInProgress) Destroy(gameObject);
                return;
            }
            if(stage==Stage.Hosting && !host) over=true;
            if(!over && stage==Stage.Hosting && admissions.Count>0){
                for(int i=0;i<1 && admissions.Count>0;i++){
                    var a=admissions.Dequeue();
                    a.response.Approved=members.Exists(x=>x.client==a.client);
                    a.response.Pending=false;
                }
            }
            if(!over && stage==Stage.Hosting) Hurry();
            if(over)
            {
                var scene=host && reload?host.gameObject.scene.name:null;
                Drop();
                if(scene!=null) UnityEngine.SceneManagement.SceneManager.LoadScene(scene);
                return;
            }
            if(stage!=Stage.Visiting || !host || !host.Visiting || !synced) return;
            double t=Time.unscaledTimeAsDouble+shift-Behind;
            foreach(var p in puppets) if(p) p.Step(t);
        }

        // ------------------------------------------------------------ host
        void Judge(NetworkManager.ConnectionApprovalRequest ask,NetworkManager.ConnectionApprovalResponse answer)
        {
            answer.CreatePlayerObject=false;
            if(ask.ClientNetworkId==NetworkManager.ServerClientId) { answer.Approved=true; return; }
            members.RemoveAll(m=>!m.who && Time.unscaledTime-m.asked>45);
            Card card=null;
            try { if(ask.Payload!=null && ask.Payload.Length is >0 and <=512) card=JsonUtility.FromJson<Card>(Encoding.UTF8.GetString(ask.Payload)); } catch(ArgumentException) { }
            answer.Reason=card==null || string.IsNullOrEmpty(card.id) || card.id.Length>64 || card.id==HamletServer.Owner || card.side>(byte)Side.Khan?Strange:
                card.protocol!=Protocol?Other:
                server==null && card.id==PlayerId?Twice:
                members.Count>=seats?Full:"";
            answer.Approved=answer.Reason=="";
            if(!answer.Approved) return;
            int slot=1;
            while(members.Exists(m=>m.slot==slot)) slot++;
            members.Add(new Member{client=ask.ClientNetworkId,slot=slot,id=card.id,name=Clean(card.name),side=(Side)card.side,asked=Time.unscaledTime});
            if(seats>16){if(Dedicated.Headless && host.Asleep)Application.targetFrameRate=60; answer.Pending=true; admissions.Enqueue((ask.ClientNetworkId,answer));}
        }

        // Reuse only the public portion of a burst. The player header and
        // private state are always sent separately. Never cache across hosts.
        byte[] joinWorld48,joinLand48; string joinText;
        float expires48;
        (int,int,int) revisions48;
        static byte[] Compressed48(string json){
            using var stream=new MemoryStream();
            using var writer=new BinaryWriter(stream);
            Pack(writer,json); writer.Flush(); return stream.ToArray();
        }
        void Entry48(){
            var rev=(host.BuildRevision,host.EstateRevision,host.KinRevision);
            if(seats>16 && joinWorld48!=null && rev==revisions48 && Time.unscaledTime<expires48)return;
            revisions48=rev;
            expires48=Time.unscaledTime+.2f;
            joinWorld48=Compressed48(JsonUtility.ToJson(host.Postcard()));
            joinText=JsonUtility.ToJson(host.Survey()); joinLand48=Compressed48(joinText);
        }
        // The word a guest must know. Empty lets everybody in.
        public static string HostWord=Told("-password") ?? "", GuestWord=Told("-password") ?? "";
        byte[] salt, stretched;
        // Whoever is let in by the wire must first prove who he is.
        void Arrive(ulong client)
        {
            var m=members.Find(x=>x.client==client);
            if(m==null || !host || m.question!=null) return;
            m.question=Passport.Random(32);
            m.quizzed=Time.unscaledTime;
            Send("prove",client,w=>Passport.Ask(w,salt,m.question,stretched!=null));
        }
        void Prove(ulong from,FastBufferReader data)
        {
            if(from!=NetworkManager.ServerClientId || stage!=Stage.Joining || data.Length-data.Position!=Passport.Asked) return;
            var asked=new byte[Passport.Asked];
            data.ReadBytesSafe(ref asked,asked.Length);
            Send("proof",from,Passport.Reply(asked,PlayerId,GuestWord,out seal));
        }
        void Verify(ulong client,FastBufferReader data)
        {
            var m=members.Find(x=>x.client==client);
            if(m==null || !host || m.question==null || m.pass!=null) return;
            string pass=null, no=Strange; Seal own=null;
            Open(data,r=> { pass=Passport.Check(r,m.id,m.question,stretched,out bool right,out own); if(!right) no=Locked; });
            // One question is good for one answer.
            m.question=Array.Empty<byte>();
            // His game has fallen, and the old line is not yet given up: he takes his place back.
            if(pass!=null && members.Find(x=>x!=m && x.id==m.id && x.pass==pass && Time.unscaledTime-x.lastWord>3) is {} ghost) { var gone=ghost.client; Depart(gone); net.DisconnectClient(gone,Twice); }
            if(pass!=null)
                no=members.Exists(x=>x!=m && x.id==m.id && x.pass!=null)?Twice:host.PassOf(m.id) is {} known && known!=pass?Foreign:Peace.Banned(pass,m.id)!=null?Banned:Peace.Now.closed && Peace.PowerOf(pass)==Power.Player?Shut:null;
            if(no!=null) { Debug.Log($"ENTRY refused slot {m.slot}: {no}"); members.Remove(m); net.DisconnectClient(client,no); return; }
            m.pass=pass;
            m.seal=own;
            m.lastWord=Time.unscaledTime;
            Receive(client,m);
        }
        void Hurry()
        {
            for(int i=members.Count-1;i>=0;i--)
                if(members[i] is {} m && m.pass==null && m.quizzed>=0 && Time.unscaledTime-m.quizzed>15) { members.RemoveAt(i); net.DisconnectClient(m.client,Strange); }
        }
        void Receive(ulong client,Member m)
        {
            if(seats>16) Debug.Log($"ADMIT slot={m.slot} wait={Time.unscaledTime-m.asked:F2}");
            if(seats>16)burstUntil=Time.unscaledTime+.55f;
            m.who=host.Admit(m.id,m.name,m.slot,m.side);
            m.who.Pass=m.pass;
            m.who.Since=Time.unscaledTime;
            var at=m.who.transform.position;
            Entry48();
            Send("world",client,w=>
            {
                w.Write((ushort)m.slot);
                w.Write((byte)m.who.Look);
                Look.Put(w,at);
                w.Write(joinWorld48);
            });
            // Straight after the world, so that nobody appears in it later than the others.
            Send("land",client,joinLand48); m.land=joinText; m.lands=0;
            if(host.TryGetComponent<Ferry48>(out var ferry))Send("ferry48",client,ferry.Write);
            Introduce();
            host.Tell(m.name+" приєднується до гри");
        }

        void Depart(ulong client)
        {
            var m=members.Find(x=>x.client==client);
            if(m==null) return;
            members.Remove(m);
            if(m.who && host) { host.Farewell(m.who); host.Tell(m.name+" залишає гру"); }
            m.who=null;
            Introduce();
        }

        void Introduce()
        {
            Revision++;
            if(!host) return;
            host.Company.Clear();
            foreach(var m in members) if(m.who) host.Company.Add((m.who.transform,m.name,m.slot));
            unnamed=true;
            Names();
        }
        // Many who come at once are told about in one list.
        bool unnamed; float nextNames;
        void Names()
        {
            if(!unnamed || Time.unscaledTime<nextNames) return;
            unnamed=false;
            nextNames=Time.unscaledTime+(members.Count>16?1:0);
            SendAll("names",w=>
            {
                w.Write(server ?? "");
                w.Write((ushort)(seats+(server==null?1:0)));
                w.Write((ushort)Seen);
                if(server==null) { w.Write((ushort)0); w.Write((byte)0); w.Write(host.Attire.worn); w.Write(PlayerName); }
                foreach(var m in members) if(m.who) { w.Write((ushort)m.slot); w.Write((byte)m.who.Look); w.Write(m.who.Fighter.Stable.attire.worn); w.Write(m.name); }
            });
        }

        void Hear(ulong client,FastBufferReader data)
        {
            var m=members.Find(x=>x.client==client);
            if(m==null || !m.who) return;
            m.lastWord=Time.unscaledTime;
            Open(data,r=>
            {
                var s=new Step(r.ReadUInt32(),r.ReadSingle(),r.ReadSingle(),r.ReadBoolean(),r.ReadByte(),r.ReadBoolean()?Look.Point(r):Vector3.zero);
                if(s.Good) m.who.Wish(s);
            });
        }

        enum Ask : byte { Use, Trade, Hold, Deal, Offer, Agree, Quit, Draw, Release, Swing, Eat, Wear, Settle, Move, Craft, Build, Demolish, Order, Talk, Gift, Attend, Errand, Drop, Hew, Shift, Folk, Lecture, Book, Improve, Fix, Counter, Handmade, War, Realm, Supply, Tax, Tap, Angle, Sow, Meal, Chum, Lair, Firm, Ferry, Horse, Game, Wish, Estate }
        void Answer(ulong client,FastBufferReader data)
        {
            var m=members.Find(x=>x.client==client);
            if(m==null || !m.who) return;
            // Nobody presses keys faster than this.
            if(Time.unscaledTime<m.calm-1) return;
            m.calm=Mathf.Max(m.calm,Time.unscaledTime)+.08f;
            Open(data,r=>
            {
                string reply=(Ask)r.ReadByte() switch
                {
                    Ask.Use=>host.Serve(m.who,r.ReadString()),
                    Ask.Trade=>host.Serve(m.who,r.ReadByte(),r.ReadBoolean(),r.ReadInt32(),r.ReadInt32()),
                    Ask.Hold=>host.Serve(m.who,(Item)r.ReadByte()),
                    Ask.Deal=>host.ServeDeal(m.who,r.ReadUInt16()),
                    Ask.Offer=>host.ServeOffer(m.who,(Item)r.ReadByte(),r.ReadInt32()),
                    Ask.Agree=>host.ServeAgree(m.who,r.ReadInt32()),
                    Ask.Quit=>host.ServeQuit(m.who),
                    Ask.Draw=>host.ServeDraw(m.who,r.ReadBoolean()),
                    Ask.Release=>host.ServeRelease(m.who,Look.Point(r)),
                    Ask.Swing=>host.ServeSwing(m.who),
                    Ask.Eat=>host.ServeEat(m.who),
                    Ask.Wear=>host.ServeWear(m.who,r.ReadBoolean()),
                    Ask.Settle=>host.ServeSettle(m.who,r.ReadUInt16()),
                    Ask.Move=>host.ServeMove(m.who,(Item)r.ReadByte(),r.ReadBoolean(),r.ReadInt32()),
                    Ask.Craft=>host.ServeCraft(m.who,r.ReadByte(),r.ReadByte()),
                    Ask.Handmade=>host.ServeHandmade(m.who,r.ReadByte(),r.ReadByte()),
                    Ask.Build=>host.ServeBuild(m.who,r.ReadString(),Look.Point(r),r.ReadSingle()),
                    Ask.Demolish=>host.ServeDemolish(m.who,r.ReadString()),
                    Ask.Order=>host.ServeOrder(m.who,r.ReadString(),r.ReadString()),
                    Ask.Talk=>host.ServeTalk(m.who,r.ReadString(),r.ReadByte()),
                    Ask.Gift=>host.ServeGift(m.who,r.ReadString(),(Item)r.ReadByte()),
                    Ask.Attend=>host.ServeAttend(m.who,r.ReadString(),r.ReadBoolean()),
                    Ask.Errand=>host.ServeErrand(m.who,(Errand)r.ReadByte(),r.ReadString()),
                    Ask.Drop=>host.ServeDrop(m.who,(Item)r.ReadByte(),r.ReadInt32()),
                    Ask.Hew=>host.ServeHew(m.who,r.ReadString()),
                    Ask.Shift=>host.ServeShift(m.who,r.ReadString(),Look.Point(r),r.ReadSingle()),
                    Ask.Folk=>host.ServeFolk(m.who,(Parley)r.ReadByte(),r.ReadString(),r.ReadByte(),r.ReadInt32()),
                    Ask.Lecture=>host.ServeLecture(m.who,(Lecture)r.ReadByte(),r.ReadByte()),
                    Ask.Book=>host.ServeBook(m.who,r.ReadString(),r.ReadByte()),
                    Ask.Improve=>host.ServeImprove(m.who,r.ReadString()),
                    Ask.Supply=>host.ServeSupply(m.who,r.ReadString()),
                    Ask.Counter=>host.ServeCounter(m.who,(Ledger)r.ReadByte(),r.ReadString(),(Item)r.ReadByte(),r.ReadInt32(),r.ReadInt32()),
                    Ask.Fix=>host.ServeFix(m.who,(Item)r.ReadByte()),
                    Ask.War=>host.Command(m.who.Fighter,(WarOrder)r.ReadByte()),
                    Ask.Tap=>host.ServeTap(m.who,r.ReadInt32(),r.ReadSingle()),
                    Ask.Angle=>host.ServeAngle(m.who,r.ReadBoolean(),Look.Point(r)),
                    Ask.Sow=>host.ServeSow(m.who,r.ReadString(),(Item)r.ReadByte()),
                    Ask.Chum=>host.Chum(m.who.Fighter,Look.Point(r)),
                    Ask.Lair=>host.ServeLair(m.who.Fighter,r.ReadByte(),r.ReadInt32(),out _),
                    Ask.Ferry=>host.ServeFerry(m.who.Fighter,r.ReadByte()),
                    Ask.Estate=>host.ServeEstate(m.who.Fighter,(EstateAct)r.ReadByte(),r.ReadString(),r.ReadInt32(),r.ReadInt32(),r.ReadString(),r.ReadInt64()).text,
                    Ask.Firm=>host.ServeFirm(m.who.Fighter,r.ReadByte(),r.ReadInt32(),r.ReadInt32(),out _),
                    Ask.Horse=>host.ServeHorse(m.who.Fighter,r.ReadByte(),r.ReadInt32(),r.ReadInt32(),out _),
                    Ask.Game=>host.ServeGame(m.who.Fighter,r.ReadByte(),r.ReadString(),r.ReadInt32(),out _),
                    Ask.Wish=>host.ServeWish(m.who.Fighter,r.ReadByte(),r.ReadInt32(),r.ReadInt32(),r.ReadInt32(),out _),
                    Ask.Meal=>host.ServeMeal(m.who,(Item)r.ReadByte()),
                    Ask.Tax=>host.ServeTax(m.who,r.ReadString(),r.ReadBoolean(),r.ReadInt32()),
                    Ask.Realm=>host.ServeRealm(m.who,(RealmAct)r.ReadByte(),r.ReadString(),r.ReadInt32(),r.ReadInt32()),
                    _=>throw new InvalidDataException()
                };
                m.told=m.heard=m.met=0;
                eager.Add(m);
                if(reply!=null) Note(m.who,reply);
            });
        }
        internal void Note(Visitor who,string text)
        {
            var m=members.Find(x=>x.who==who);
            if(m!=null && stage==Stage.Hosting) Send("note",m.client,w=>w.Write(text));
        }
        void Tell(Member m)
        {
            // A wound is told at once also in a crowd.
            var f=m.who.Fighter;
            int vital=(Mathf.RoundToInt(f.Health)*8+(int)f.Plight.State)*16+(int)f.faint;
            if(Time.unscaledTime<m.told-(vital!=m.vital?.75f:0)) return;
            m.vital=vital;
            m.told=Time.unscaledTime+(Crowded?1:.25f);
            var now=JsonUtility.ToJson(host.Describe(m.who));
            if(now==m.purse) return;
            m.purse=now;
            Send("own",m.client,w=>Pack(w,now));
        }
        // The board by the stall and what everybody has promised. Only when something has changed there.
        void TellBoard(Member m)
        {
            if(m.board==host.QuestRevision) return;
            m.board=host.QuestRevision;
            Send("board",m.client,w=>Pack(w,JsonUtility.ToJson(host.BoardFor(m.who))));
        }
        // How the family of this player is doing. Twice a second is enough for bars and words.
        void TellKin(Member m)
        {
            if(Time.unscaledTime<m.heard) return;
            m.heard=Time.unscaledTime+(Crowded?1:.5f);
            var news=host.News(m.who);
            if(news.list.Length==0) return;
            var now=JsonUtility.ToJson(news);
            if(now==m.kin) return;
            m.kin=now;
            Send("kin",m.client,w=>Pack(w,now));
        }

        // How the settlement stands to this player and what it needs.
        void TellFolk(Member m)
        {
            if(Time.unscaledTime<m.met) return;
            m.met=Time.unscaledTime+(Crowded?5:1);
            var now=JsonUtility.ToJson(host.LetterFor(m.who));
            if(now==m.folk) return;
            m.folk=now;
            Send("folk",m.client,w=>Pack(w,now));
        }

        // The line in the water. A bite is told at once, the rest four times a second.
        void TellLine(Member m)
        {
            int now=m.who.Fighter.Line is {} a?(int)a.stage:-1;
            if(now==m.stage && (now<0 || Time.unscaledTime<m.reeled)) return;
            m.stage=now;
            m.reeled=Time.unscaledTime+.25f;
            Send("line",m.client,w=>Pack(w,JsonUtility.ToJson(host.ViewLine(m.who))));
        }
        void Reel(ulong _,FastBufferReader data)
        {
            if(host && host.Visiting) Open(data,r=>host.OwnLine(JsonUtility.FromJson<LineView>(Unpack(r))));
        }

        float nextLook, nextLand, burstUntil, landSent;
        int seenWorks;
        string land;
        void LateUpdate()
        {
            if(stage!=Stage.Hosting || !host || Time.unscaledTime<nextLook) return;
            // A crowd is served in staggered groups, one after the other, so that no frame carries everything.
            int halves=members.Count>128?3:Crowded?2:1;
            nextLook=Mathf.Max(nextLook+SendEvery/Math.Min(2,halves),Time.unscaledTime-SendEvery/2);
            half=(half+1)%halves;
            if(!members.Exists(m=>m.who)) { land=null; return; }
            long since=System.Diagnostics.Stopwatch.GetTimestamp();
            Post(halves);
            Gauge.Net=(System.Diagnostics.Stopwatch.GetTimestamp()-since)*1000d/System.Diagnostics.Stopwatch.Frequency;
        }
        // Milliseconds of a tick for words [ТЕСТ].
        const int Spare=3;
        internal const int Few=48;
        // In a crowd idle news go half as often. Whoever has just done something is answered at once anyway.
        internal bool LargeServer=>seats>16;
        internal bool Crowded=>members.Count>Few;
        int half;
        int turn;
        readonly HashSet<Member> eager=new();
        void Words(Member m) { using(Gauge.At("n.own")) Tell(m); using(Gauge.At("n.kin")) TellKin(m); using(Gauge.At("n.board")) TellBoard(m); using(Gauge.At("n.folk")) TellFolk(m); using(Gauge.At("n.realty")) TellRealty(m); }
        void Post(int halves)
        {
            foreach(var m in members)
            {
                if(!m.who || m.slot%halves!=half) continue;
                TellLine(m); TellRoom(m);
                List<byte[]> letters;
                using(Gauge.At("n.box")) letters=Letterbox(m);
                using(Gauge.At("n.send")) foreach(var letter in letters) Send("look",m.client,letter,NetworkDelivery.UnreliableSequenced);
            }
            // Words are heavier than places. Whoever has asked for something is answered at once, the rest in turn while there is time.
            using(Gauge.At("n.eager")) foreach(var m in eager) if(m.who && members.Contains(m)) { if(Crowded) { using(Gauge.At("n.own")) Tell(m); } else Words(m); }
            eager.Clear();
            long began=System.Diagnostics.Stopwatch.GetTimestamp();
            using(Gauge.At("n.words")) for(int k=0;k<members.Count;k++)
            {
                turn=(turn+1)%members.Count;
                if(members[turn].who) Words(members[turn]);
                if((System.Diagnostics.Stopwatch.GetTimestamp()-began)*1000>(Crowded?1.55:Spare)*System.Diagnostics.Stopwatch.Frequency) break;
            }
            using(Gauge.At("n.names")) Names();
            using var ground=Gauge.At("n.land");
            if(comparing!=null)
            {
                if(!comparing.IsCompleted) return;
                var done=comparing; comparing=null;
                if(done.IsFaulted) { Debug.LogException(done.Exception); foreach(var m in members) m.land=null; }
                else
                {
                    var (text,changes,full)=done.Result;
                    foreach(var m in members)
                    {
                        // Who came in the meantime waits for the next round.
                        if(!m.who || ReferenceEquals(m.land,text)) continue;
                        if(full!=null && (m.land==null || m.lands>=59)) { Send("land",m.client,full); m.lands=0; }
                        else if(m.land!=null && changes.TryGetValue(m.land,out var change)) { Send("part",m.client,change); m.lands++; }
                        else continue;
                        m.land=text;
                    }
                }
            }
            // What somebody has just built is seen at once.
            int works=host.BuildRevision+host.EstateRevision+host.KinRevision;
            if(works!=seenWorks) { seenWorks=works; nextLand=0; }
            // Coalesce estate changes during admission. New clients still receive land directly.
            if(Time.unscaledTime<burstUntil && Time.unscaledTime<landSent+.5f)return;
            if(Time.unscaledTime<nextLand) return;
            landSent=Time.unscaledTime;
            nextLand=Time.unscaledTime+2;
            Land seen; string now;
            using(Gauge.At("n.seen")) seen=host.Survey();
            using(Gauge.At("n.json")) now=JsonUtility.ToJson(seen);
            if(now==land) now=land; else { land=now; expires48=0; }
            // Everybody gets what has changed since the land he knows; once in a while the whole of it, so that no mistake lasts.
            // The comparing is done aside, the game does not wait for it.
            var bases=members.Where(m=>m.who && m.land!=null && !ReferenceEquals(m.land,now)).Select(m=>m.land).Distinct(SameText.It).ToArray();
            bool all=members.Exists(m=>m.who && (m.land==null || !ReferenceEquals(m.land,now) && m.lands>=59));
            if(bases.Length==0 && !all) return;
            comparing=System.Threading.Tasks.Task.Run(()=>(now,bases.ToDictionary(b=>b,b=>Squeezed(Patch.Make(b,now)),SameText.It),all?Compressed48(now):null));
        }

        // Animals and people farther than this are lost in the haze, so a guest is not told about them.
        public const float Horizon=115;
        const int Packet=1180, Person=28;
        // What stands in a letter besides those whom it tells about.
        const int Head=43;
        // A crowd does not fit into one letter. Then so many letters go at once, the near ones and the long unheard ones first [ТЕСТ].
        const int Letters=2;
        // Whoever was not named for so long in a crowd has gone out of sight, seconds.
        const double Forgets=1;
        const ushort Enough=ushort.MaxValue;
        // Everybody is looked at once in a tick, however many are told about him.
        sealed class Figure { public Vector3 rest; public double moved; public float restTurn; public byte[] old, oldBeast; public int checkedAt=-1; public Vector3 at; public bool here; public byte[] look, beast; public bool encoded, present; public int beastFrame=-1; public Transform who; public VillagerPose pose; public float turn; public int cost; public string home; }
        readonly List<Figure> beasts=new(), kinfolk=new(), players=new();
        int glanced=-1;
        // Where the player with this number stands in the list of players.
        readonly int[] places=new int[256];
        // Rebuild once per snapshot. Distant members of the same family still receive their updates.
        readonly Dictionary<(int x,int z),List<int>> cells48=new();
        readonly Dictionary<string,List<int>> home48=new();
        static (int,int) Cell48(Vector3 p)=>(Mathf.FloorToInt(p.x/Horizon),Mathf.FloorToInt(p.z/Horizon));
        void Glance()
        {
            if(glanced==Time.frameCount) return;
            glanced=Time.frameCount;
            void Take(List<Figure> list,int i,Component who,bool person)
            {
                while(list.Count<=i) list.Add(new Figure());
                var f=list[i];
                f.encoded=false; f.present=who; f.home=null; f.cost=2+Person;
                f.here=f.present && who.gameObject.activeSelf;
                if(!f.here) return;
                if(f.who!=who.transform) { f.who=who.transform; f.pose=person?who.GetComponent<VillagerPose>():null; }
                f.at=f.who.position;
            }
            for(int i=0;i<host.wild.Length;i++)
            {
                bool person=host.wild[i] is Bandit;
                Take(beasts,i,host.wild[i],person);
                beasts[i].cost=1+Beast.Size+(person?Person:Look.Small);
                if(beasts[i].here && !person) beasts[i].turn=beasts[i].who.eulerAngles.y;
            }
            for(int i=0;i<host.family.Length;i++) { Take(kinfolk,i,host.family[i],true); if(host.family[i] is {} r && r && r.Lot>=0) kinfolk[i].home=r.Household; }
            foreach(var cell in cells48.Values)cell.Clear();
            foreach(var home in home48.Values)home.Clear();
            for(int i=0;i<host.family.Length;i++){
                var k=kinfolk[i];if(!k.here)continue;
                var cell=Cell48(k.at);
                if(!cells48.TryGetValue(cell,out var entries))cells48[cell]=entries=new();
                entries.Add(i);
                if(k.home==null)continue;
                if(!home48.TryGetValue(k.home,out var kin))home48[k.home]=kin=new();
                kin.Add(i);
            }
            for(int i=0;i<members.Count;i++) { Take(players,i,members[i].who,true); places[members[i].slot]=i; }
        }
        readonly MemoryStream sheet=new();
        BinaryWriter pen;
        byte[] LookOf(Figure f)
        {
            if(f.encoded) return f.look;
            f.look??=new byte[Person];
            EncodeInto(f.look,f.pose.Seen);
            f.encoded=true;
            return f.look;
        }

        // Shared scratch buffer is separate from the outgoing packet. Only complete
        // packet copies go to the transport. Cached figure bytes stay on the server.
        readonly MemoryStream scratch=new(Person);
        BinaryWriter scratchWriter;
        BinaryWriter BeginFigure()
        {
            scratch.SetLength(0);
            return scratchWriter??=new BinaryWriter(scratch);
        }
        void FinishFigure(byte[] destination)
        {
            scratchWriter.Flush();
            if(scratch.Length!=destination.Length) throw new InvalidDataException("Unexpected network figure size");
            Buffer.BlockCopy(scratch.GetBuffer(),0,destination,0,destination.Length);
        }
        void EncodeInto(byte[] destination,Look look)
        {
            look.Write(BeginFigure());
            FinishFigure(destination);
        }
        byte[] BeastOf(int id)
        {
            var f=beasts[id];
            if(f.beastFrame==Time.frameCount && f.beast!=null) return f.beast;
            f.beast??=new byte[Beast.Size];
            var w=BeginFigure();
            host.wild[id].Describe().Write(w);
            FinishFigure(f.beast);
            f.beastFrame=Time.frameCount;
            return f.beast;
        }

        // When this player heard of everybody last. Animals first, then the families, then players by their numbers.
        double[] Heard(Member m)
        {
            int n=host.wild.Length+host.family.Length+256;
            if(m.last.Length<n) { m.last=new double[n]; Array.Fill(m.last,double.NegativeInfinity); }
            return m.last;
        }
        float[] scores=new float[1024]; int[] order=new int[1024];
        // Most scores repeat because whole groups were last seen in the same frame.
        // Partition only the prefix that can fit in the two packets.
        void Priority48(int count){
            int lo=0,hi=count-1;
            const int needed=Letters*Packet/(1+Beast.Size+Look.Small)+2;
            while(hi>=needed && lo<hi){
                int a=lo,b=hi;
                float pivot=scores[(a+b)/2];
                for(int i=a;i<=b;){
                    int j;
                    if(scores[i]<pivot)j=a++;
                    else if(scores[i]>pivot)j=b--;
                    else {i++;continue;}
                    bool smaller=scores[i]<pivot;
                    (scores[i],scores[j])=(scores[j],scores[i]);
                    (order[i],order[j])=(order[j],order[i]);
                    if(smaller)i++;
                }
                if(needed<a)hi=a-1;
                else if(needed>b)lo=b+1;
                else break;
            }
            Array.Sort(scores,order,0,Math.Min(count,needed));
        }
        // Whoever stands still is named only so often, seconds; a loss of two letters in a row still does not hide him [ТЕСТ].
        const double Calm=.33;
        // When this figure changed last: a step of two centimetres, a turn, a gesture, a wound.
        double Moved(int id,int wild,int kin)
        {
            var f=id<wild?beasts[id]:id<wild+kin?kinfolk[id-wild]:players[places[id-wild-kin]];
            if(f.checkedAt==Time.frameCount) return f.moved;
            f.checkedAt=Time.frameCount;
            bool same=(f.at-f.rest).sqrMagnitude<.0004f;
            static bool Alike(byte[] now,ref byte[] old,int from)
            {
                bool yes=old!=null && old.Length==now.Length;
                for(int i=from;yes && i<now.Length;i++) yes=now[i]==old[i];
                if(yes) return true;
                if(old==null || old.Length!=now.Length) old=new byte[now.Length];
                Buffer.BlockCopy(now,0,old,0,now.Length);
                return false;
            }
            // The first twelve bytes of a person are his place.
            if(id>=wild || host.wild[id] is Bandit) same&=Alike(LookOf(f),ref f.old,12);
            if(id<wild) { same&=Alike(BeastOf(id),ref f.oldBeast,0) && Mathf.Abs(Mathf.DeltaAngle(f.turn,f.restTurn))<1; }
            if(!same) { f.rest=f.at; f.restTurn=f.turn; f.moved=Time.unscaledTimeAsDouble; }
            return f.moved;
        }
        readonly List<int> chosen=new(), told=new();
        readonly List<byte[]> post=new();

        // Letters about whom this player sees. One is the rule: it names everybody, and whoever is missing in it is gone.
        List<byte[]> Letterbox(Member m)
        {
            Glance();
            post.Clear(); chosen.Clear(); told.Clear();
            var eye=m.who.transform.position;
            var last=Heard(m);
            double now=Time.unscaledTimeAsDouble;
            int wild=host.wild.Length, kin=host.family.Length, count=0, weight=Head;
            long sign=0; double apart=Crowded?.19:.09;
            void Offer(int id,float far,bool own,bool always)
            {
                if(count==order.Length) { Array.Resize(ref order,count*2); Array.Resize(ref scores,count*2); }
                double age=Math.Min(60,now-last[id]);
                // Players beyond the haze are only marks on the map.
                float gain=own?6:far<12*12?8:far<30*30?4:far<60*60?2:far<Horizon*Horizon?1:.2f;
                weight+=Cost(id); sign+=(id+1L)*(id+1L)*2654435761L;
                // Whom he has just heard about waits, unless everybody fits.
                if(always && far>=Horizon*Horizon && age<1 || far>=60*60 && age<apart || age<Calm && now-Moved(id,wild,kin)>.25) { told.Add(id); return; }
                scores[count]=-(float)age*gain;
                order[count++]=id;
            }
            int Cost(int id)=>id<wild?beasts[id].cost:2+Person;
            for(int i=0;i<wild;i++) if(beasts[i].here) { float d=(beasts[i].at-eye).sqrMagnitude; if(d<Horizon*Horizon) Offer(i,d,false,false); }
            var homeKey=m.who.Key; int inside=Lands.RoomAt(eye);
            var (cx,cz)=Cell48(eye);
            for(int x=cx-1;x<=cx+1;x++)for(int z=cz-1;z<=cz+1;z++){
                if(!cells48.TryGetValue((x,z),out var local))continue;
                foreach(int i in local){
                    var k=kinfolk[i];
                    float d=(k.at-eye).sqrMagnitude;
                    if(inside!=Lands.RoomAt(k.at) && k.home!=homeKey)continue;
                    if(d<Horizon*Horizon)Offer(wild+i,d,k.home!=null && k.home==homeKey,false);
                }
            }
            if(homeKey!=null && home48.TryGetValue(homeKey,out var ownKin))foreach(int i in ownKin){
                float d=(kinfolk[i].at-eye).sqrMagnitude;
                if(d>=Horizon*Horizon)Offer(wild+i,d,true,false);
            }
            if(server==null) weight+=2+Person;
            for(int i=0;i<members.Count;i++) if(players[i].present) Offer(wild+kin+members[i].slot,(players[i].at-eye).sqrMagnitude,members[i]==m,true);
            bool whole=weight<=Packet;
            // Everybody at once when somebody has come or gone, and now and then; between that only those who move.
            if(whole && sign==m.sign && now-m.full<Calm) whole=false;
            else if(whole) { m.sign=sign; m.full=now; }
            if(!whole) Priority48(count);
            else foreach(int id in told) { if(count==order.Length) { Array.Resize(ref order,count*2); Array.Resize(ref scores,count*2); } order[count++]=id; }
            int room=Packet-Head-(server==null?2+Person:0), letters=1, left=room;
            for(int k=0;k<count;k++)
            {
                int c=Cost(order[k]);
                if(left<c) { if(++letters>Letters) break; Put(m,eye,false,wild,kin); chosen.Clear(); left=room; }
                left-=c;
                chosen.Add(order[k]);
                last[order[k]]=now;
            }
            Put(m,eye,whole,wild,kin);
            return post;
        }
        void Put(Member m,Vector3 eye,bool whole,int wild,int kin)
        {
            pen??=new BinaryWriter(sheet);
            sheet.SetLength(0);
            var w=pen;
            w.Write(Time.unscaledTimeAsDouble); w.Write(host.Seconds); w.Write((ushort)host.Abed); w.Write((ushort)host.Playing); w.Write(host.Slumbers); w.Write(m.who.Heard); Look.Put(w,eye);
            w.Write(whole);
            int beastly=0, people=server==null?1:0;
            foreach(int id in chosen) if(id<wild) beastly++; else if(id>=wild+kin) people++;
            w.Write((byte)beastly);
            foreach(int id in chosen)
            {
                if(id>=wild) continue;
                w.Write((byte)id);
                w.Write(BeastOf(id));
                if(host.wild[id] is Bandit) w.Write(LookOf(beasts[id]));
                else new Look{at=beasts[id].at-eye,turn=beasts[id].turn}.WritePlace(w);
            }
            w.Write((ushort)people);
            if(server==null) { w.Write((ushort)0); w.Write(Veiled(host.player.transform.position,Lands.RoomAt(eye),HostLook())); }
            foreach(int id in chosen)
            {
                if(id<wild+kin) continue;
                int slot=id-wild-kin;
                w.Write((ushort)slot);
                w.Write(Veiled(players[places[slot]].at,Lands.RoomAt(eye),LookOf(players[places[slot]])));
            }
            foreach(int id in chosen) if(id>=wild && id<wild+kin) { w.Write((ushort)(id-wild)); w.Write(LookOf(kinfolk[id-wild])); }
            w.Write(Enough);
            w.Flush();
            post.Add(sheet.ToArray());
        }
        // For the tests: the first letter to somebody.
        internal byte[] Picture(Visitor who)=>Pictures(who)[0];
        internal List<byte[]> Pictures(Visitor who) { var m=members.Find(x=>x.who==who); m.full=double.NegativeInfinity; return Letterbox(m); }

        internal void Shot(int number,Vector3 from,Vector3 to,int prey,bool whole,float air)
        {
            if(stage==Stage.Hosting) foreach(var m in members) if(m.who && Lands.RoomAt(from)==Lands.RoomAt(m.who.transform.position)) Send("arrow",m.client,w=>{ w.Write(number); Look.Put(w,from); Look.Put(w,to); w.Write((sbyte)prey); w.Write(whole); w.Write(air); });
        }
        internal void Picked(int number) { if(stage==Stage.Hosting) SendAll("picked",w=>w.Write(number)); }

        // ------------------------------------------------------------ guest
        SaveData world;
        int slot, look;
        Vector3 start;
        bool synced;
        int strange;
        double shift;
        Puppet[] puppets={};
        readonly Dictionary<int,Puppet> others=new();
        readonly Dictionary<int,string> names=new();
        readonly Dictionary<int,int> looks=new(), wears=new();
        // What the others have on. One who changes his coat is told about in one short word.
        internal int WearOf(int slot)=>wears.TryGetValue(slot,out int c)?c:0;
        internal void TellWear(int slot,int code) { if(stage==Stage.Hosting) SendAll("wear",w=>{ w.Write((ushort)slot); w.Write(code); }); }
        internal void TellMace(int slot,int step,int taps,int score) { if(stage==Stage.Hosting) SendAll("mace",w=>{ w.Write((ushort)slot); w.Write((byte)step); w.Write(taps); w.Write((sbyte)score); }); }
        void HearMace(ulong _,FastBufferReader data) { if(host && host.Visiting) Open(data,r=>host.HearMace(r.ReadUInt16(),slot,r.ReadByte(),r.ReadInt32(),r.ReadSByte())); }
        void HearWear(ulong _,FastBufferReader data) => Open(data,r=>{ int who=r.ReadUInt16(); wears[who]=r.ReadInt32(); });
        readonly List<(uint number,Vector3 at)> path=new();
        uint said;
        float nextSay, still;

        void Enter(ulong _,FastBufferReader data)
        {
            if(stage!=Stage.Joining) return;
            Open(data,r=>{ slot=r.ReadUInt16(); look=r.ReadByte(); start=Look.Point(r); world=JsonUtility.FromJson<SaveData>(Unpack(r)); });
            if(world==null || world.Problem()!=null) { News="Не вдалося прочитати світ господаря"; world=null; Close(); return; }
            stage=Stage.Visiting;
            Revision++;
            host.Depart();
            host=null;
        }

        // The scene has opened again and asks whose world it is.
        internal bool Take(HamletServer h,out SaveData data,out int mine,out Vector3 at)
        {
            data=world; mine=look; at=start;
            if(stage!=Stage.Visiting || world==null) return false;
            world=null;
            host=h;
            return true;
        }
        internal void Settle()
        {
            var beds=Array.FindAll(host.sites,s=>s.kind==SiteKind.Bed);
            foreach(var r in host.family) r.GetComponent<Puppet>().Bed=beds.OrderBy(b=>(b.access.position-r.transform.position).sqrMagnitude).FirstOrDefault()?.transform;
            Gather();
        }
        // The bed or the bench of somebody who is seen resting.
        Transform RestAt(in Look l) { bool lies=l.Has(Look.Rest); return lies || l.motion>=(byte)VillagerPose.Motion.Sit?Closest(l.at,lies?SiteKind.Bed:SiteKind.Seat):null; }
        Transform Closest(Vector3 at,SiteKind kind) => Array.FindAll(host.sites,s=>s.kind==kind).OrderBy(b=>(b.access.position-at).sqrMagnitude).FirstOrDefault()?.transform;
        internal void Gather() => puppets=host.family.Select(r=>r.GetComponent<Puppet>()).Where(p=>p).Concat(host.wild.Select(p=>p.GetComponent<Puppet>())).Concat(others.Values).ToArray();

        void Meet(ulong _,FastBufferReader data)
        {
            Open(data,r=>
            {
                server=r.ReadString();
                if(server!="") server=Clean(server);
                seats=r.ReadUInt16();
                names.Clear();
                for(int n=r.ReadUInt16();n>0;n--) { int who=r.ReadUInt16(); looks[who]=r.ReadByte(); wears[who]=r.ReadInt32(); names[who]=Clean(r.ReadString()); }
            });
            Revision++;
            if(host && host.Visiting) Greet();
        }
        void Greet()
        {
            foreach(var gone in others.Keys.Where(k=>!names.ContainsKey(k)).ToArray()) { Destroy(others[gone].gameObject); others.Remove(gone); }
            host.Company.Clear();
            foreach(var o in others) host.Company.Add((o.Value.transform,names[o.Key],o.Key));
            Gather();
        }
        // Where the guest is: at somebody's home or on a server.
        public string Whereabouts=>string.IsNullOrEmpty(server)?"Ви в гостях.  Господар: "+(names.TryGetValue(0,out var n)?n:"…"):"Ви на сервері «"+server+"»";
        public bool OnServer=>!string.IsNullOrEmpty(server);
        public int Room=>stage==Stage.Hosting?seats+(server==null?1:0):seats;

        void Watch(ulong _,FastBufferReader data)
        {
            if(stage!=Stage.Visiting || !host || !host.Visiting) return;
            Open(data,r=>
            {
                double t=r.ReadDouble(), off=t-Time.unscaledTimeAsDouble;
                // One late letter is only a hiccup. A clock that is wrong for half a second in a row is really wrong.
                strange=synced && Math.Abs(off-shift)>.25?strange+1:0;
                if(!synced || strange>10) { shift=off; strange=0; } else if(strange==0) shift+=(off-shift)*.05;
                host.SetClock(r.ReadDouble());
                host.Nightfall(r.ReadUInt16(),r.ReadUInt16(),r.ReadBoolean());
                uint heard=r.ReadUInt32();
                var mine=Look.Point(r);
                bool whole=r.ReadBoolean();
                void See(Puppet p) => met[p]=t;
                for(int n=r.ReadByte();n>0;n--)
                {
                    int i=r.ReadByte();
                    if(i>=host.wild.Length) throw new InvalidDataException();
                    var p=host.wild[i];
                    var b=Beast.Read(r);
                    var l=p is Bandit?Look.Read(r):Look.ReadPlace(r);
                    if(p is not Bandit) l.at+=mine;
                    var puppet=p.GetComponent<Puppet>();
                    puppet.Push(t,l,b);
                    See(puppet);
                }
                for(int n=r.ReadUInt16();n>0;n--)
                {
                    int who=r.ReadUInt16();
                    var l=Look.Read(r);
                    if(who==slot || !names.ContainsKey(who)) continue;
                    if(!others.TryGetValue(who,out var o)) { others[who]=o=host.Welcome(who,looks[who],l.at,false).GetComponent<Puppet>(); Greet(); }
                    if(RestAt(l) is {} place) o.Bed=place;
                    o.Push(t,l);
                }
                for(int n;(n=r.ReadUInt16())!=Enough;)
                {
                    var l=Look.Read(r);
                    // The letter about a newcomer may still be on its way.
                    if(n>=host.family.Length || !host.family[n].TryGetComponent<Puppet>(out var puppet)) continue;
                    if(RestAt(l) is {} place) puppet.Bed=place;
                    puppet.Push(t,l);
                    See(puppet);
                }
                // A letter that names everybody says by silence who is gone. In a crowd it takes a while.
                void Miss(Component c) { if(c.TryGetComponent<Puppet>(out var p) && (!met.TryGetValue(p,out var at) || (whole?at<t:t-at>Forgets))) p.Push(t,default,default,true); }
                foreach(var p in host.wild) Miss(p);
                foreach(var p in host.family) Miss(p);
                Correct(heard,mine);
                synced=true;
            });
        }

        // Walks at once and does not wait for the answer. The host's word is still the last one.
        internal void Say(Vector3 way,bool run,int jumps,Vector3 aim)
        {
            if(way!=Vector3.zero) still=Time.unscaledTime;
            if(!synced || Time.unscaledTime<nextSay) return;
            nextSay=Time.unscaledTime+SayEvery;
            said++;
            path.Add((said,host.player.transform.position));
            if(path.Count>90) path.RemoveAt(0);
            Send("step",NetworkManager.ServerClientId,w=>{ w.Write(said); w.Write(way.x); w.Write(way.z); w.Write(run); w.Write((byte)jumps); w.Write(aim!=Vector3.zero); if(aim!=Vector3.zero) Look.Put(w,aim); },NetworkDelivery.UnreliableSequenced);
        }
        readonly Drift drift=new();
        void Correct(uint heard,Vector3 there)
        {
            int i=path.FindIndex(p=>p.number==heard);
            if(i<0) return;
            path.RemoveRange(0,i);
            var miss=there-path[0].at;
            float far=miss.magnitude;
            if(far>3) { host.Place(there); path.Clear(); return; }
            miss.y=0;
            // While walking the two are a few steps apart in time, standing still they must agree.
            float spare=Time.unscaledTime-still>.4f?.04f:.45f;
            if(drift.Stuck(miss.magnitude,spare,Time.unscaledTime)) { host.Place(there); path.Clear(); return; }
            if(miss.magnitude<=spare) return;
            var fix=miss*((miss.magnitude-spare)/miss.magnitude*.3f);
            host.player.Move(fix);
            for(int k=0;k<path.Count;k++) path[k]=(path[k].number,path[k].at+fix);
        }

        System.Threading.Tasks.Task<(string text,Dictionary<string,byte[]> changes,byte[] full)> comparing;
        // The text of the land is long: for every player it is enough to know that it is the very same object.
        sealed class SameText : IEqualityComparer<string>
        {
            internal static readonly SameText It=new();
            public bool Equals(string a,string b)=>ReferenceEquals(a,b);
            public int GetHashCode(string s)=>System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(s);
        }
        static byte[] Squeezed(byte[] b)
        {
            using var s=new MemoryStream(); using(var z=new GZipStream(s,System.IO.Compression.CompressionLevel.Fastest,true)) z.Write(b,0,b.Length);
            return s.ToArray();
        }
        string known;
        void Part(ulong _,FastBufferReader data)
        {
            if(stage!=Stage.Visiting) return;
            Open(data,r=>
            {
                using var z=new BinaryReader(new GZipStream(r.BaseStream,CompressionMode.Decompress,true));
                known=Patch.Apply(known,z); Sown(known);
            });
        }
        void Sown(string text) { var l=JsonUtility.FromJson<Land>(text); if(host && host.Visiting) host.Redraw(l); else late=l; }
        void Till(ulong _,FastBufferReader data)
        {
            if(stage!=Stage.Visiting) return;
            Open(data,r=>
            {
                known=Unpack(r); Sown(known);
            });
        }
        readonly Dictionary<Puppet,double> met=new();
        KinLetter kin;
        void Hearken(ulong _,FastBufferReader data)
        {
            if(stage!=Stage.Visiting) return;
            Open(data,r=>
            {
                var l=JsonUtility.FromJson<KinLetter>(Unpack(r));
                if(host && host.Visiting) host.Own(l); else kin=l;
            });
        }
        BoardLetter board;
        void Study(ulong _,FastBufferReader data)
        {
            if(stage!=Stage.Visiting) return;
            Open(data,r=>
            {
                var l=JsonUtility.FromJson<BoardLetter>(Unpack(r));
                if(host && host.Visiting) host.Own(l); else board=l;
            });
        }
        FolkLetter folk;
        void Listen(ulong _,FastBufferReader data)
        {
            if(stage!=Stage.Visiting) return;
            Open(data,r=>
            {
                var l=JsonUtility.FromJson<FolkLetter>(Unpack(r));
                if(host && host.Visiting) host.Own(l); else folk=l;
            });
        }
        Purse purse;
        void Receive(ulong _,FastBufferReader data)
        {
            if(stage!=Stage.Visiting) return;
            Open(data,r=>
            {
                var p=JsonUtility.FromJson<Purse>(Unpack(r));
                if(host && host.Visiting) host.Own(p); else purse=p;
            });
        }
        void Read(ulong _,FastBufferReader data)
        {
            if(host && host.Visiting) Open(data,r=>host.Report(r.ReadString()));
        }
        void Beg(Action<BinaryWriter> what) { if(stage==Stage.Visiting) Send("ask",NetworkManager.ServerClientId,what); }
        internal void AskUse(string place) => Beg(w=>{ w.Write((byte)Ask.Use); w.Write(place); });
        internal void AskTrade(int index,bool buy,int quantity,int revision) => Beg(w=>{ w.Write((byte)Ask.Trade); w.Write((byte)index); w.Write(buy); w.Write(quantity); w.Write(revision); });
        internal void AskDeal(int slot) => Beg(w=>{ w.Write((byte)Ask.Deal); w.Write((ushort)slot); });
        internal void AskOffer(Item item,int n) => Beg(w=>{ w.Write((byte)Ask.Offer); w.Write((byte)item); w.Write(n); });
        internal void AskAgree(int revision) => Beg(w=>{ w.Write((byte)Ask.Agree); w.Write(revision); });
        internal void AskQuit() => Beg(w=>w.Write((byte)Ask.Quit));
        internal void AskHold(Item item) => Beg(w=>{ w.Write((byte)Ask.Hold); w.Write((byte)item); });

        internal void AskDraw(bool on) => Beg(w=>{ w.Write((byte)Ask.Draw); w.Write(on); });
        internal void AskRelease(Vector3 way) => Beg(w=>{ w.Write((byte)Ask.Release); Look.Put(w,way); });
        internal void AskSwing() => Beg(w=>w.Write((byte)Ask.Swing));
        internal void AskEat() => Beg(w=>w.Write((byte)Ask.Eat));
        internal void AskSettle(int lot) => Beg(w=>{ w.Write((byte)Ask.Settle); w.Write(checked((ushort)lot)); });
        internal void AskMove(Item item,bool deposit,int n) => Beg(w=>{ w.Write((byte)Ask.Move); w.Write((byte)item); w.Write(deposit); w.Write(n); });
        internal void AskHandmade(int index,int n) => Beg(w=>{ w.Write((byte)Ask.Handmade); w.Write((byte)index); w.Write((byte)n); });
        internal void AskCraft(int index,int n) => Beg(w=>{ w.Write((byte)Ask.Craft); w.Write((byte)index); w.Write((byte)n); });
        internal void AskBuild(string id,Vector3 at,float turn) => Beg(w=>{ w.Write((byte)Ask.Build); w.Write(id); Look.Put(w,at); w.Write(turn); });
        internal void AskDemolish(string name) => Beg(w=>{ w.Write((byte)Ask.Demolish); w.Write(name); });
        internal void AskOrder(string who,string key) => Beg(w=>{ w.Write((byte)Ask.Order); w.Write(who); w.Write(key); });
        internal void AskTalk(string who,Topic topic) => Beg(w=>{ w.Write((byte)Ask.Talk); w.Write(who); w.Write((byte)topic); });
        internal void AskGift(string who,Item item) => Beg(w=>{ w.Write((byte)Ask.Gift); w.Write(who); w.Write((byte)item); });
        internal void AskAttend(string who,bool on) => Beg(w=>{ w.Write((byte)Ask.Attend); w.Write(who); w.Write(on); });
        internal void AskErrand(string id,Errand what) => Beg(w=>{ w.Write((byte)Ask.Errand); w.Write((byte)what); w.Write(id); });
        internal void AskDrop(Item item,int n) => Beg(w=>{ w.Write((byte)Ask.Drop); w.Write((byte)item); w.Write(n); });
        // An empty name puts the tool down.
        internal void AskHew(string place) => Beg(w=>{ w.Write((byte)Ask.Hew); w.Write(place); });
        internal void AskShift(string name,Vector3 at,float turn) => Beg(w=>{ w.Write((byte)Ask.Shift); w.Write(name); Look.Put(w,at); w.Write(turn); });
        internal void AskFolk(Parley what,string who,int index,int n) => Beg(w=>{ w.Write((byte)Ask.Folk); w.Write((byte)what); w.Write(who); w.Write((byte)index); w.Write(n); });
        internal void AskLecture(Lecture what,int arg) => Beg(w=>{ w.Write((byte)Ask.Lecture); w.Write((byte)what); w.Write((byte)arg); });
        internal void AskBook(string who,Skill skill) => Beg(w=>{ w.Write((byte)Ask.Book); w.Write(who); w.Write((byte)skill); });
        internal void AskImprove(string name) => Beg(w=>{ w.Write((byte)Ask.Improve); w.Write(name); });
        internal void AskSupply(string name) => Beg(w=>{ w.Write((byte)Ask.Supply); w.Write(name); });
        internal void AskCounter(Ledger act,string place,Item item,int n,int price) => Beg(w=>{ w.Write((byte)Ask.Counter); w.Write((byte)act); w.Write(place); w.Write((byte)item); w.Write(n); w.Write(price); });
        internal void AskWar(WarOrder what) => Beg(w=>{ w.Write((byte)Ask.War); w.Write((byte)what); });
        internal void AskTap(int way,float place) => Beg(w=>{ w.Write((byte)Ask.Tap); w.Write(way); w.Write(place); });
        internal void AskAngle(bool down,Vector3 way) => Beg(w=>{ w.Write((byte)Ask.Angle); w.Write(down); Look.Put(w,way); });
        internal void AskTax(string state,bool spend,int value) => Beg(w=>{ w.Write((byte)Ask.Tax); w.Write(state ?? ""); w.Write(spend); w.Write(value); });
        internal void AskRealm(RealmAct what,string text,int a,int b) => Beg(w=>{ w.Write((byte)Ask.Realm); w.Write((byte)what); w.Write(text ?? ""); w.Write(a); w.Write(b); });
        internal void AskSow(string field,Item what) => Beg(w=>{ w.Write((byte)Ask.Sow); w.Write(field ?? ""); w.Write((byte)what); });
        internal void AskChum(Vector3 way) => Beg(w=>{ w.Write((byte)Ask.Chum); Look.Put(w,way); });
        internal void AskFerry(int i)=>Beg(w=>{w.Write((byte)Ask.Ferry);w.Write(checked((byte)i));});
        internal void AskHorse(byte what,int station,int n) => Beg(w=>{ w.Write((byte)Ask.Horse); w.Write(what); w.Write(station); w.Write(n); });
        internal void AskGame(byte what,string at,int n) => Beg(w=>{ w.Write((byte)Ask.Game); w.Write(what); w.Write(at); w.Write(n); });
        internal void AskWish(byte what,int a,int n,int coins) => Beg(w=>{ w.Write((byte)Ask.Wish); w.Write(what); w.Write(a); w.Write(n); w.Write(coins); });
        internal void AskFirm(byte what,int place,int n) => Beg(w=>{ w.Write((byte)Ask.Firm); w.Write(what); w.Write(place); w.Write(n); });
        internal void AskLair(byte what,int place) => Beg(w=>{ w.Write((byte)Ask.Lair); w.Write(what); w.Write(place); });
        internal void AskMeal(Item what) => Beg(w=>{ w.Write((byte)Ask.Meal); w.Write((byte)what); });
        internal void AskFix(Item tool) => Beg(w=>{ w.Write((byte)Ask.Fix); w.Write((byte)tool); });
        internal void AskWear(bool on) => Beg(w=>{ w.Write((byte)Ask.Wear); w.Write(on); });

        Land late;
        internal void CatchUp() {
            if(pendingFerries!=null && host.TryGetComponent<Ferry48>(out var ferry)){
                using var reader=new BinaryReader(new MemoryStream(pendingFerries));
                ferry.Read(reader,Time.unscaledTime-receivedFerries);
            }
            pendingFerries=null;
            if(late!=null) host.Redraw(late); late=null; CatchUp56(); if(purse!=null) host.Own(purse); purse=null; if(kin!=null) host.Own(kin); kin=null; if(board!=null) host.Own(board); board=null; if(folk!=null) host.Own(folk); folk=null; if(names.Count>0) Greet(); }
        void Shoot(ulong _,FastBufferReader data)
        {
            if(host && host.Visiting) Open(data,r=>host.Loose(r.ReadInt32(),Look.Point(r),Look.Point(r),r.ReadSByte(),r.ReadBoolean(),r.ReadSingle()));
        }
        void Pick(ulong _,FastBufferReader data)
        {
            if(host && host.Visiting) Open(data,r=>host.Vanish(r.ReadInt32()));
        }

        void Lost(ulong _)
        {
            // Only our own words are for the player, the library has its own in English.
            var why=net.DisconnectReason;
            News=why is Banned or Sent or Shut or Strange or Foreign or Locked or Other or Twice or Full?why:stage==Stage.Joining?"Не вдалося з’єднатися. Перевірте адресу й чи відкрито гру":(OnServer?"Сервер зупинено":"Господар закрив гру")+" або зв’язок утрачено";
            if(stage==Stage.Joining && host) { host.Report(News); News=null; }
            Close();
        }

        // ------------------------------------------------------------ bytes
        internal void SendFerries(Ferry48 ferry){if(stage==Stage.Hosting)SendAll("ferry48",ferry.Write);}
        byte[] pendingFerries;
        float receivedFerries;
        void ReceiveFerries(ulong from,FastBufferReader data){
            if(from!=NetworkManager.ServerClientId)return;
            Open(data,r=>{
                if(host && host.TryGetComponent<Ferry48>(out var ferry)){
                    pendingFerries=null;
                    ferry.Read(r);
                }else{
                    receivedFerries=Time.unscaledTime;
                    pendingFerries=r.ReadBytes((int)r.BaseStream.Length);
                }
            });
        }
        void SendAll(string what,Action<BinaryWriter> fill) { foreach(var m in members) if(m.who) Send(what,m.client,fill); }
        void Send(string what,ulong to,Action<BinaryWriter> fill,NetworkDelivery how=NetworkDelivery.ReliableFragmentedSequenced)
        {
            using var s=new MemoryStream();
            using var w=new BinaryWriter(s);
            fill(w);
            w.Flush();
            Send(what,to,s.ToArray(),how);
        }
        void Send(string what,ulong to,byte[] bytes,NetworkDelivery how=NetworkDelivery.ReliableFragmentedSequenced)
        {
            using var buffer=new FastBufferWriter(bytes.Length,Allocator.Temp,bytes.Length+16);
            buffer.WriteBytesSafe(bytes);
            Gauge.Mail(what,bytes.Length);
            net.CustomMessagingManager.SendNamedMessage(what,to,buffer,how);
        }
        // Whatever comes over the wire may be broken. A bad message is dropped as a whole.
        static void Open(FastBufferReader data,Action<BinaryReader> read)
        {
            int n=data.Length-data.Position;
            if(n<=0 || n>Limit) return;
            var bytes=new byte[n];
            data.ReadBytesSafe(ref bytes,n);
            try { using var r=new BinaryReader(new MemoryStream(bytes)); read(r); }
            catch(Exception e) when(e is IOException or InvalidDataException or ArgumentException or FormatException) { Debug.LogWarning("Dropped a message: "+e.Message); }
        }
        internal static void Pack(BinaryWriter w,string text)
        {
            using var s=new MemoryStream();
            using(var z=new GZipStream(s,System.IO.Compression.CompressionLevel.Fastest,true)) { var b=Encoding.UTF8.GetBytes(text); z.Write(b,0,b.Length); }
            w.Write((int)s.Length);
            w.Write(s.ToArray());
        }
        // What stands between the clock and the own place in the head of a letter (47U, for Throng).
        internal static void Skip(BinaryReader r) { r.ReadUInt16(); r.ReadUInt16(); r.ReadBoolean(); r.ReadUInt32(); }
        internal static int Weight(string text) { using var s=new MemoryStream(); using var w=new BinaryWriter(s); Pack(w,text); return (int)s.Length; }
        internal static string Unpack(BinaryReader r)
        {
            int n=r.ReadInt32();
            if(n<=0 || n>Limit) throw new InvalidDataException();
            using var z=new GZipStream(new MemoryStream(r.ReadBytes(n)),CompressionMode.Decompress);
            using var all=new MemoryStream();
            var part=new byte[16384];
            for(int k;(k=z.Read(part,0,part.Length))>0;) { all.Write(part,0,k); if(all.Length>Limit) throw new InvalidDataException(); }
            return Encoding.UTF8.GetString(all.ToArray());
        }

        // Addresses in the home network. A friend types one of these.
        public static string[] Addresses()
        {
            try
            {
                return NetworkInterface.GetAllNetworkInterfaces().Where(n=>n.OperationalStatus==OperationalStatus.Up && n.NetworkInterfaceType!=NetworkInterfaceType.Loopback && !n.Description.Contains("Hyper-V"))
                    .OrderByDescending(n=>n.GetIPProperties().GatewayAddresses.Count).SelectMany(n=>n.GetIPProperties().UnicastAddresses)
                    .Where(a=>a.Address.AddressFamily==AddressFamily.InterNetwork && !a.Address.ToString().StartsWith("169.254")).Select(a=>a.Address.ToString()).Distinct().Take(3).ToArray();
            }
            catch(NetworkInformationException) { return new string[0]; }
        }
        int Seen=>members.Count(m=>m.who)+(server==null?1:0);
        public int People=>stage==Stage.Hosting?Seen:names.Count;
    }
}








