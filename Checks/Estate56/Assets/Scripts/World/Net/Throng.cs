using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace Conclusion.World
{
    // CHECK COPY ONLY (47U). Many players of the real protocol in one process, without a world of their own.
    //   Conclusion.exe -batchmode -nographics -crowd 50 [-first 0] [-play spread|market|gate] [-join 127.0.0.1] [-port 7777] [-lag 100] [-loss 0.02] [-churn 20] [-pace 0.1]
    public sealed class Throng : MonoBehaviour
    {
        internal sealed class Bot
        {
            public int n;
            public NetworkManager net;
            public bool world, dead;
            public double asked, joined, lastLook=-1, act=-1;
            public Vector3 at, start, goal, before;
            public uint said;
            public float nextSay, nextGoal, nextAct;
            public bool axe; public int acts, revision;
            public readonly Dictionary<int,double> seen=new();
        }
        static HashSet<int> bandits=new();
        static Vector3 stall;
        int asked, traded, denied;

        static string Word(string k)=>Link.Told(k);
        static float Num(string k,float other)=>float.TryParse(Word(k),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out var v)?v:other;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin()
        {
            if(Word("-crowd")==null) return;
            var wild=FindAnyObjectByType<HamletServer>().wild;
            stall=FindAnyObjectByType<HamletServer>().trader.access.position;
            for(int i=0;i<wild.Length;i++) if(wild[i] is Bandit) bandits.Add(i);
            foreach(var g in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()) DestroyImmediate(g);
            Resources.UnloadUnusedAssets();
            Application.targetFrameRate=60;
            QualitySettings.vSyncCount=0;
            Application.runInBackground=true;
            Application.SetStackTraceLogType(LogType.Log,StackTraceLogType.None);
            DontDestroyOnLoad(new GameObject("Crowd",typeof(Throng)));
        }

        readonly List<Bot> bots=new();
        readonly List<float> gaps=new(), acks=new(), entries=new();
        internal static readonly List<float> Ages=new();
        readonly List<(double due,Action what)> later=new();
        System.Random dice;
        int count, first, lost, refused; long bytes, looks; float nextBirth, nextTold, began; string scene; bool churned;
        float lag, loss;

        void Start()
        {
            count=(int)Num("-crowd",8); first=(int)Num("-first",0); scene=Word("-play") ?? "spread"; lag=Num("-lag",0)/1000; loss=Num("-loss",0);
            dice=new System.Random(47+first); began=Time.unscaledTime;
        }

        void Birth(Bot b)
        {
            var g=new GameObject("Bot "+b.n); g.SetActive(false); g.transform.SetParent(transform);
            g.transform.SetParent(null); DontDestroyOnLoad(g);
            var wire=g.AddComponent<UnityTransport>(); wire.MaxPacketQueueSize=512;
            b.net=g.AddComponent<NetworkManager>();
            var card="{\"protocol\":"+Link.Protocol+",\"id\":\"bot"+b.n+"\",\"name\":\"Гравець"+b.n+"\",\"side\":"+(b.n%4==3?1:0)+"}";
            b.net.NetworkConfig=new NetworkConfig{ClientConnectionBufferTimeout=45,NetworkTransport=wire,EnableSceneManagement=false,ForceSamePrefabs=false,ConnectionApproval=true,ConnectionData=Encoding.UTF8.GetBytes(card)};
            wire.ConnectTimeoutMS=1000; wire.MaxConnectAttempts=10;
            wire.SetConnectionData(true,Word("-join") ?? "127.0.0.1",(ushort)Num("-port",7777));
            g.SetActive(true);
            b.dead=b.world=false; b.asked=Time.realtimeSinceStartupAsDouble; b.lastLook=-1; b.act=-1; b.seen.Clear(); b.said=0;
            var net=b.net;
            net.OnClientDisconnectCallback+=_=>
            {
                if(b.dead || b.net!=net) return;
                b.dead=true;
                if(b.world) lost++; else refused++;
                Debug.Log($"CROWD bot {b.n} {(b.world?"lost":"refused")}: {net.DisconnectReason}");
            };
            if(!net.StartClient()) Debug.LogError($"START FAILED {b.n}");
            var post=net.CustomMessagingManager;
            post.RegisterNamedMessageHandler("prove",(from,r)=>
            {
                var asked=new byte[r.Length-r.Position]; r.ReadBytesSafe(ref asked,asked.Length);
                var said=Passport.Reply(asked,"bot"+b.n,Link.GuestWord,out Seal _);
                using var w=new FastBufferWriter(said.Length,Unity.Collections.Allocator.Temp); w.WriteBytesSafe(said);
                net.CustomMessagingManager.SendNamedMessage("proof",from,w,NetworkDelivery.ReliableFragmentedSequenced);
            });
            foreach(var quiet in new[]{"names","wear","mace","land","part","arrow","picked","kin","board","folk","line","ferry48","room","realty","mine56"}) post.RegisterNamedMessageHandler(quiet,(_,r)=>bytes+=r.Length-r.Position);
            post.RegisterNamedMessageHandler("world",(_,r)=>
            {
                bytes+=r.Length-r.Position; if(!b.world) Debug.Log($"ENTER {b.n}"); b.world=true; b.joined=Time.realtimeSinceStartupAsDouble; entries.Add((float)(b.joined-b.asked)*1000);
            });
            BinaryReader All(FastBufferReader r) { var all=new byte[r.Length-r.Position]; bytes+=all.Length; r.ReadBytesSafe(ref all,all.Length); return new BinaryReader(new MemoryStream(all)); }
            post.RegisterNamedMessageHandler("note",(_,r)=>
            {
                var said=All(r).ReadString();
                if(said.Contains("монет")) traded++; else if(said.Contains("Ціна") || said.Contains("прилавк") || said.Contains("Немає") || said.Contains("Недостатньо")) denied++;
            });
            post.RegisterNamedMessageHandler("own",(_,r)=>
            {
                b.revision=JsonUtility.FromJson<Purse>(Link.Unpack(All(r))).revision;
                if(b.act>=0) { acks.Add((float)(Time.realtimeSinceStartupAsDouble-b.act)*1000+lag*500); b.act=-1; }
            });
            post.RegisterNamedMessageHandler("look",(_,data)=>
            {
                int n=data.Length-data.Position; bytes+=n;
                if(loss>0 && dice.NextDouble()<loss) return;
                var part=new byte[n]; data.ReadBytesSafe(ref part,n);
                using var r=new BinaryReader(new MemoryStream(part));
                double t=r.ReadDouble(), now=Time.realtimeSinceStartupAsDouble;
                r.ReadDouble();
                Link.Skip(r);
                b.at=Look.Point(r);
                if(b.start==default) b.start=b.at;
                if(b.lastLook>=0 && t>b.lastLook) gaps.Add((float)(t-b.lastLook)*1000);
                if(t>b.lastLook) { b.lastLook=t; looks++; }
                bool whole=r.ReadBoolean();
                void See(int id,Vector3 at)
                {
                    if((at-b.at).sqrMagnitude<30*30) { if(b.seen.TryGetValue(id,out var old) && t>old && t-old<5) Ages.Add((float)(t-old)*1000); b.seen[id]=t; }
                    else b.seen.Remove(id);
                }
                // Animals need the kinds of the world, so only people are followed. They stand after the animals.
                for(int k=r.ReadByte();k>0;k--) { int id=r.ReadByte(); Beast.Read(r); if(bandits.Contains(id)) Look.Read(r); else Look.ReadPlace(r); }
                for(int k=r.ReadUInt16();k>0;k--) { int id=r.ReadUInt16(); See(id,Look.Read(r).at); }
                for(int k;(k=r.ReadUInt16())!=ushort.MaxValue;) See(1000+k,Look.Read(r).at);
            });
        }

        void Tell(Bot b,string what,Action<BinaryWriter> fill,NetworkDelivery how)
        {
            using var s=new MemoryStream(); using var w=new BinaryWriter(s); fill(w); w.Flush();
            var all=s.ToArray();
            void Go()
            {
                if(b.dead || !b.net || !b.net.IsConnectedClient) return;
                using var buffer=new FastBufferWriter(all.Length,Allocator.Temp,all.Length+16);
                buffer.WriteBytesSafe(all);
                b.net.CustomMessagingManager.SendNamedMessage(what,NetworkManager.ServerClientId,buffer,how);
            }
            if(lag<=0) { Go(); return; }
            if(how==NetworkDelivery.UnreliableSequenced && dice.NextDouble()<loss) return;
            later.Add((Time.realtimeSinceStartupAsDouble+lag,Go));
        }

        void Goal(Bot b)
        {
            float Any(float r)=>(float)(dice.NextDouble()*2-1)*r;
            b.goal=scene switch
            {
                "tailor"=>new Vector3(HamletServer.tailorSpots[Side.Host].x+Any(6),0,HamletServer.tailorSpots[Side.Host].y+6+Any(4)),
                "market"=>stall+new Vector3(Any(14),0,Any(14)),
                "stall"=>stall+new Vector3(Any(1),0,Any(1)),
                "gate"=>new Vector3(Any(3),0,30+Any(3)),
                _=>Quaternion.Euler(0,b.n*137.5f,0)*Vector3.forward*(40+b.n%50*6)+new Vector3(Any(25),0,Any(25))
            }+(scene=="spread"?b.start:Vector3.zero);
        }

        void Update()
        {
            float now=Time.unscaledTime;
            if(bots.Count<count && now>=nextBirth)
            {
                nextBirth=now+Num("-pace",.1f);
                var b=new Bot{n=first+bots.Count}; bots.Add(b); Birth(b);
            }
            for(int i=0;i<later.Count;) if(later[i].due<=Time.realtimeSinceStartupAsDouble) { var go=later[i].what; later.RemoveAt(i); go(); } else i++;
            int churn=(int)Num("-churn",0);
            if(churn>0 && !churned && now-began>Num("-churnat",60))
            {
                churned=true;
                foreach(var b in bots.Take(churn)) { b.dead=true; b.net.Shutdown(); Destroy(b.net.gameObject,1); }
                StartCoroutine(Again(churn));
            }
            foreach(var b in bots)
            {
                if(b.dead || !b.world || !b.net.IsConnectedClient) continue;
                if(now>=b.nextGoal || (b.goal-b.at).sqrMagnitude<9 && scene=="spread") { b.nextGoal=now+6+(float)dice.NextDouble()*8; Goal(b); }
                if(now>=b.nextSay)
                {
                    b.nextSay=now+.033f;
                    var way=b.goal-b.at; way.y=0; way=way.sqrMagnitude>1?way.normalized:Vector3.zero;
                    b.said++;
                    Tell(b,"step",w=>{ w.Write(b.said); w.Write(way.x); w.Write(way.z); w.Write(b.n%3==0); w.Write((byte)0); w.Write(false); },NetworkDelivery.UnreliableSequenced);
                }
                if(now>=b.nextAct)
                {
                    if(b.nextAct>0)
                    {
                        // Takes the axe in hand and puts it away: the server answers with a new purse.
                        // Between them he strikes at the air and buys or sells one thing.
                        int k=b.acts++%4;
                        if(k==1) Tell(b,"ask",w=>w.Write((byte)9),NetworkDelivery.ReliableFragmentedSequenced);
                        else if(k==3) { asked++; Tell(b,"ask",w=>{ w.Write((byte)1); w.Write((byte)(b.n%4)); w.Write(b.acts%8<4); w.Write(1); w.Write(b.revision); },NetworkDelivery.ReliableFragmentedSequenced); }
                        else { b.axe=!b.axe; b.act=Time.realtimeSinceStartupAsDouble; Tell(b,"ask",w=>{ w.Write((byte)2); w.Write((byte)(b.axe?Item.Axe:Item.Count)); },NetworkDelivery.ReliableFragmentedSequenced); }
                    }
                    b.nextAct=now+4+(float)dice.NextDouble()*2;
                }
            }
            if(now<nextTold) return;
            if(nextTold>0)
            {
                int live=bots.Count(b=>b.world && !b.dead);
                Debug.Log($"CROWD t {now-began:0} live {live}/{count} lost {lost} refused {refused} looks/s {looks/5f/Mathf.Max(1,live):0.0} KB/s each {bytes/5120f/Mathf.Max(1,live):0.0} gap {Most(gaps,.5f):0}/{Most(gaps,.95f):0}/{Most(gaps,.99f):0} ack {Most(acks,.5f):0}/{Most(acks,.95f):0} n {acks.Count} age {Most(Ages,.5f):0}/{Most(Ages,.95f):0}/{Most(Ages,.99f):0} entry {Most(entries,.5f):0}/{Most(entries,.95f):0} trade {traded}/{asked} no {denied} fps {1/Time.smoothDeltaTime:0} span {Span():0}");
            }
            nextTold=now+5; gaps.Clear(); acks.Clear(); Ages.Clear(); bytes=looks=0;
        }
        float Span() { var l=bots.Where(b=>b.world && !b.dead).ToArray(); return l.Length<2?0:l.Max(b=>(b.at-l[0].at).magnitude); }
        System.Collections.IEnumerator Again(int n)
        {
            yield return new WaitForSecondsRealtime(3);
            entries.Clear();
            Debug.Log("CROWD "+n+" come back at once");
            foreach(var b in bots.Take(n)) Birth(b);
        }
        internal static float Most(List<float> l,float share) { if(l.Count==0) return -1; l.Sort(); return l[Mathf.Clamp(Mathf.CeilToInt(share*l.Count)-1,0,l.Count-1)]; }
    }
}

