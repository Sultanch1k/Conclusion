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
    public sealed class Link : MonoBehaviour
    {
        public const int Protocol=38, Most=8;
        public const ushort Port=7777;
        const int Limit=4<<20;
        const string Strange="Гра не впізнала гостя", Other="У вас різні версії гри", Twice="Цей гравець уже тут", Full="Місць більше немає";
        const float SendEvery=.05f, SayEvery=.033f, Behind=.12f;
        public enum Stage { Off, Hosting, Joining, Visiting }
        public static Link Current { get; private set; }
        public static Stage State=>Current?Current.stage:Stage.Off;
        // Why the last connection ended. The next world tells it.
        public static string News;
        public static int Revision { get; private set; }

        [Serializable] sealed class Card { public int protocol; public string id, name; public byte side; }
        sealed class Member { public int stage=-1; public float reeled; public ulong client; public int slot; public string id, name; public Side side; public float asked, calm, told; public string purse, kin, folk; public float heard, met; public int board=-1; public Visitor who; public double[] last={}; public int vital; }

        Stage stage;
        NetworkManager net;
        UnityTransport wire;
        HamletServer host;
        readonly List<Member> members=new();
        bool over, reload, closing;
        int seats=Most-1;
        // The name of a dedicated server. Null while a player is the host.
        string server;

        public static string PlayerName { get => Told("-name") ?? PlayerPrefs.GetString("player.name","Гість"); set => PlayerPrefs.SetString("player.name",Clean(value)); }
        // The country he chooses when he comes into somebody else's world for the first time.
        public static Side PlayerSide { get => (Told("-side") is {} told?told=="crown":PlayerPrefs.GetInt("player.side",0)==1)?Side.Crown:Side.Host; set => PlayerPrefs.SetInt("player.side",(int)value); }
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
            l.net.NetworkConfig=new NetworkConfig{NetworkTransport=l.wire,EnableSceneManagement=false,ForceSamePrefabs=false,ConnectionApproval=true,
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
            if(seats>16) l.wire.MaxPacketQueueSize=2048;
            l.net.ConnectionApprovalCallback=l.Judge;
            l.net.OnClientConnectedCallback+=l.Arrive;
            l.net.OnClientDisconnectCallback+=l.Depart;
            if(!(plays?l.net.StartHost():l.net.StartServer())) { l.Drop(); return "Не вдалося відкрити гру. Можливо, порт "+port+" зайнятий"; }
            l.net.CustomMessagingManager.RegisterNamedMessageHandler("step",l.Hear);
            l.net.CustomMessagingManager.RegisterNamedMessageHandler("ask",l.Answer);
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
            var l=Make();
            l.host=own;
            l.wire.SetConnectionData(true,address,port);
            l.net.OnClientDisconnectCallback+=l.Lost;
            if(!l.net.StartClient()) { l.Drop(); return "Не вдалося почати з’єднання"; }
            var post=l.net.CustomMessagingManager;
            post.RegisterNamedMessageHandler("world",l.Enter);
            post.RegisterNamedMessageHandler("names",l.Meet);
            post.RegisterNamedMessageHandler("look",l.Watch);
            post.RegisterNamedMessageHandler("land",l.Till);
            post.RegisterNamedMessageHandler("arrow",l.Shoot);
            post.RegisterNamedMessageHandler("picked",l.Pick);
            post.RegisterNamedMessageHandler("own",l.Receive);
            post.RegisterNamedMessageHandler("kin",l.Hearken);
            post.RegisterNamedMessageHandler("board",l.Study);
            post.RegisterNamedMessageHandler("folk",l.Listen);
            post.RegisterNamedMessageHandler("line",l.Reel);
            post.RegisterNamedMessageHandler("note",l.Read);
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
            if(host) foreach(var m in members) host.Farewell(m.who);
            members.Clear();
            if(host) host.Company.Clear();
            closing=true;
        }
        void OnDestroy() { if(Current==this) Current=null; }

        void Update()
        {
            if(closing)
            {
                // The transport must outlive the last words of the manager.
                if(!net.IsListening && !net.ShutdownInProgress) Destroy(gameObject);
                return;
            }
            if(stage==Stage.Hosting && !host) over=true;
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
            members.RemoveAll(m=>!m.who && Time.unscaledTime-m.asked>15);
            Card card=null;
            try { if(ask.Payload!=null && ask.Payload.Length is >0 and <=512) card=JsonUtility.FromJson<Card>(Encoding.UTF8.GetString(ask.Payload)); } catch(ArgumentException) { }
            answer.Reason=card==null || string.IsNullOrEmpty(card.id) || card.id.Length>64 || card.id==HamletServer.Owner || card.side>(byte)Side.Crown?Strange:
                card.protocol!=Protocol?Other:
                server==null && card.id==PlayerId || members.Exists(m=>m.id==card.id)?Twice:
                members.Count>=seats?Full:"";
            answer.Approved=answer.Reason=="";
            if(!answer.Approved) return;
            int slot=1;
            while(members.Exists(m=>m.slot==slot)) slot++;
            members.Add(new Member{client=ask.ClientNetworkId,slot=slot,id=card.id,name=Clean(card.name),side=(Side)card.side,asked=Time.unscaledTime});
        }

        void Arrive(ulong client)
        {
            var m=members.Find(x=>x.client==client);
            if(m==null || !host) return;
            m.who=host.Admit(m.id,m.name,m.slot,m.side);
            var at=m.who.transform.position;
            Send("world",client,w=>
            {
                w.Write((ushort)m.slot);
                w.Write((byte)m.who.Look);
                Look.Put(w,at);
                Pack(w,JsonUtility.ToJson(host.Postcard()));
            });
            // Straight after the world, so that nobody appears in it later than the others.
            Send("land",client,w=>Pack(w,JsonUtility.ToJson(host.Survey())));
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
                if(server==null) { w.Write((ushort)0); w.Write((byte)0); w.Write(PlayerName); }
                foreach(var m in members) if(m.who) { w.Write((ushort)m.slot); w.Write((byte)m.who.Look); w.Write(m.name); }
            });
        }

        void Hear(ulong client,FastBufferReader data)
        {
            var m=members.Find(x=>x.client==client);
            if(m==null || !m.who) return;
            Open(data,r=>
            {
                var s=new Step(r.ReadUInt32(),r.ReadSingle(),r.ReadSingle(),r.ReadBoolean(),r.ReadByte(),r.ReadBoolean()?Look.Point(r):Vector3.zero);
                if(s.Good) m.who.Wish(s);
            });
        }

        enum Ask : byte { Use, Trade, Hold, Deal, Offer, Agree, Quit, Draw, Release, Swing, Eat, Wear, Settle, Move, Craft, Build, Demolish, Order, Talk, Gift, Attend, Errand, Drop, Hew, Shift, Folk, Lecture, Book, Improve, Fix, Counter, Handmade, War, Realm, Supply, Tax, Tap, Angle, Sow, Meal, Chum, Lair, Firm }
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
                    Ask.Settle=>host.ServeSettle(m.who,r.ReadByte()),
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
                    Ask.Firm=>host.ServeFirm(m.who.Fighter,r.ReadByte(),r.ReadInt32(),r.ReadInt32(),out _),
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

        float nextLook, nextLand;
        int seenWorks;
        string land;
        void LateUpdate()
        {
            if(stage!=Stage.Hosting || !host || Time.unscaledTime<nextLook) return;
            // A crowd is served in two halves, one after the other, so that no frame carries everything.
            int halves=Crowded?2:1;
            nextLook=Mathf.Max(nextLook+SendEvery/halves,Time.unscaledTime-SendEvery/2);
            half=(half+1)%halves;
            if(!members.Exists(m=>m.who)) { land=null; return; }
            Post(halves);
        }
        // Milliseconds of a tick for words [ТЕСТ].
        const int Spare=3;
        internal const int Few=48;
        // In a crowd idle news go half as often. Whoever has just done something is answered at once anyway.
        internal bool Crowded=>members.Count>Few;
        int half;
        int turn;
        readonly HashSet<Member> eager=new();
        void Words(Member m) { Tell(m); TellKin(m); TellBoard(m); TellFolk(m); }
        void Post(int halves)
        {
            foreach(var m in members)
            {
                if(!m.who || m.slot%halves!=half) continue;
                TellLine(m);
                List<byte[]> letters;
                letters=Letterbox(m);
                foreach(var letter in letters) Send("look",m.client,letter,NetworkDelivery.UnreliableSequenced);
            }
            // Words are heavier than places. Whoever has asked for something is answered at once, the rest in turn while there is time.
            foreach(var m in eager) if(m.who && members.Contains(m)) { if(Crowded) Tell(m); else Words(m); }
            eager.Clear();
            long began=System.Diagnostics.Stopwatch.GetTimestamp();
            for(int k=0;k<members.Count;k++)
            {
                turn=(turn+1)%members.Count;
                if(members[turn].who) Words(members[turn]);
                if((System.Diagnostics.Stopwatch.GetTimestamp()-began)*1000>Spare*System.Diagnostics.Stopwatch.Frequency) break;
            }
            Names();
            // What somebody has just built is seen at once.
            int works=host.BuildRevision+host.EstateRevision+host.KinRevision;
            if(works!=seenWorks) { seenWorks=works; nextLand=0; }
            if(Time.unscaledTime<nextLand) return;
            nextLand=Time.unscaledTime+2;
            var now=JsonUtility.ToJson(host.Survey());
            if(now==land) return;
            land=now;
            using var once=new MemoryStream(); using var pack=new BinaryWriter(once);
            Pack(pack,now); pack.Flush();
            var parcel=once.ToArray();
            foreach(var m in members) if(m.who) Send("land",m.client,parcel);
        }

        // Animals and people farther than this are lost in the haze, so a guest is not told about them.
        public const float Horizon=115;
        const int Packet=1180, Person=26;
        // What stands in a letter besides those whom it tells about.
        const int Head=43;
        // A crowd does not fit into one letter. Then so many letters go at once, the near ones and the long unheard ones first [ТЕСТ].
        const int Letters=2;
        // Whoever was not named for so long in a crowd has gone out of sight, seconds.
        const double Forgets=1;
        const ushort Enough=ushort.MaxValue;
        // Everybody is looked at once in a tick, however many are told about him.
        sealed class Figure { public Vector3 at; public bool here; public byte[] look, beast; public Transform who; public VillagerPose pose; public float turn; public int cost; public string home; }
        readonly List<Figure> beasts=new(), kinfolk=new(), players=new();
        int glanced=-1;
        // Where the player with this number stands in the list of players.
        readonly int[] places=new int[256];
        void Glance()
        {
            if(glanced==Time.frameCount) return;
            glanced=Time.frameCount;
            void Take(List<Figure> list,int i,Component who,bool person)
            {
                while(list.Count<=i) list.Add(new Figure());
                var f=list[i];
                f.look=f.beast=null; f.home=null; f.cost=2+Person;
                f.here=who && who.gameObject.activeSelf;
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
            for(int i=0;i<members.Count;i++) { Take(players,i,members[i].who,true); places[members[i].slot]=i; }
        }
        readonly MemoryStream sheet=new();
        BinaryWriter pen;
        byte[] LookOf(Figure f)
        {
            if(f.look!=null) return f.look;
            using var s=new MemoryStream(Person); using var w=new BinaryWriter(s);
            f.pose.Seen.Write(w); w.Flush();
            return f.look=s.ToArray();
        }

        byte[] BeastOf(int id)
        {
            if(beasts[id].beast!=null) return beasts[id].beast;
            using var s=new MemoryStream(Beast.Size); using var w=new BinaryWriter(s);
            host.wild[id].Describe().Write(w); w.Flush();
            return beasts[id].beast=s.ToArray();
        }

        // When this player heard of everybody last. Animals first, then the families, then players by their numbers.
        double[] Heard(Member m)
        {
            int n=host.wild.Length+host.family.Length+256;
            if(m.last.Length<n) { m.last=new double[n]; Array.Fill(m.last,double.NegativeInfinity); }
            return m.last;
        }
        float[] scores=new float[1024]; int[] order=new int[1024];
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
            void Offer(int id,float far,bool own,bool always)
            {
                if(count==order.Length) { Array.Resize(ref order,count*2); Array.Resize(ref scores,count*2); }
                double age=Math.Min(60,now-last[id]);
                // Players beyond the haze are only marks on the map.
                float gain=own?6:far<12*12?8:far<30*30?4:far<60*60?2:far<Horizon*Horizon?1:.2f;
                weight+=Cost(id);
                // Whom he has just heard about waits, unless everybody fits.
                if(always && far>=Horizon*Horizon && age<1 || far>=60*60 && age<.09f) { told.Add(id); return; }
                scores[count]=-(float)age*gain;
                order[count++]=id;
            }
            int Cost(int id)=>id<wild?beasts[id].cost:2+Person;
            for(int i=0;i<wild;i++) if(beasts[i].here) { float d=(beasts[i].at-eye).sqrMagnitude; if(d<Horizon*Horizon) Offer(i,d,false,false); }
            for(int i=0;i<kin;i++)
            {
                if(!kinfolk[i].here) continue;
                bool own=kinfolk[i].home!=null && kinfolk[i].home==m.who.Key;
                float d=(kinfolk[i].at-eye).sqrMagnitude;
                if(own || d<Horizon*Horizon) Offer(wild+i,d,own,false);
            }
            if(server==null) weight+=2+Person;
            for(int i=0;i<members.Count;i++) if(members[i].who) Offer(wild+kin+members[i].slot,(players[i].at-eye).sqrMagnitude,members[i]==m,true);
            bool whole=weight<=Packet;
            if(!whole) Array.Sort(scores,order,0,count);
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
            if(server==null) { w.Write((ushort)0); host.player.GetComponent<VillagerPose>().Seen.Write(w); }
            foreach(int id in chosen)
            {
                if(id<wild+kin) continue;
                int slot=id-wild-kin;
                w.Write((ushort)slot);
                w.Write(LookOf(players[places[slot]]));
            }
            foreach(int id in chosen) if(id>=wild && id<wild+kin) { w.Write((ushort)(id-wild)); w.Write(LookOf(kinfolk[id-wild])); }
            w.Write(Enough);
            w.Flush();
            post.Add(sheet.ToArray());
        }
        // For the tests: the first letter to somebody.
        internal byte[] Picture(Visitor who)=>Pictures(who)[0];
        internal List<byte[]> Pictures(Visitor who)=>Letterbox(members.Find(m=>m.who==who));

        internal void Shot(int number,Vector3 from,Vector3 to,int prey,bool whole,float air)
        {
            if(stage==Stage.Hosting) SendAll("arrow",w=>{ w.Write(number); Look.Put(w,from); Look.Put(w,to); w.Write((sbyte)prey); w.Write(whole); w.Write(air); });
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
        readonly Dictionary<int,int> looks=new();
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
                for(int n=r.ReadUInt16();n>0;n--) { int who=r.ReadUInt16(); looks[who]=r.ReadByte(); names[who]=Clean(r.ReadString()); }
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

        void Till(ulong _,FastBufferReader data)
        {
            if(stage!=Stage.Visiting) return;
            Open(data,r=>
            {
                var l=JsonUtility.FromJson<Land>(Unpack(r));
                if(host && host.Visiting) host.Redraw(l); else late=l;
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
        internal void AskSettle(int lot) => Beg(w=>{ w.Write((byte)Ask.Settle); w.Write((byte)lot); });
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
        internal void AskFirm(byte what,int place,int n) => Beg(w=>{ w.Write((byte)Ask.Firm); w.Write(what); w.Write(place); w.Write(n); });
        internal void AskLair(byte what,int place) => Beg(w=>{ w.Write((byte)Ask.Lair); w.Write(what); w.Write(place); });
        internal void AskMeal(Item what) => Beg(w=>{ w.Write((byte)Ask.Meal); w.Write((byte)what); });
        internal void AskFix(Item tool) => Beg(w=>{ w.Write((byte)Ask.Fix); w.Write((byte)tool); });
        internal void AskWear(bool on) => Beg(w=>{ w.Write((byte)Ask.Wear); w.Write(on); });

        Land late;
        internal void CatchUp() { if(late!=null) host.Redraw(late); late=null; if(purse!=null) host.Own(purse); purse=null; if(kin!=null) host.Own(kin); kin=null; if(board!=null) host.Own(board); board=null; if(folk!=null) host.Own(folk); folk=null; if(names.Count>0) Greet(); }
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
            News=why is Strange or Other or Twice or Full?why:stage==Stage.Joining?"Не вдалося з’єднатися. Перевірте адресу й чи відкрито гру":(OnServer?"Сервер зупинено":"Господар закрив гру")+" або зв’язок утрачено";
            if(stage==Stage.Joining && host) { host.Report(News); News=null; }
            Close();
        }

        // ------------------------------------------------------------ bytes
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
