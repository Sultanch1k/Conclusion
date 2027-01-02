using System;
using System.IO;
using UnityEngine;

namespace Conclusion.World
{
    // A game started with -server: no picture, no sound and no hero of its own, everybody comes over the wire.
    //   Conclusion.exe -batchmode -nographics -server -name "Хутір" [-port 7777] [-seats 200] [-saves folder] [-always]
    // A game started with -join 192.168.0.10 goes straight to that world.
    public sealed class Dedicated : MonoBehaviour
    {
        public const int Seats=200;
        internal static bool Headless {get;private set;}
        // Putting an empty file with this name beside the save asks the server to save and to stop.
        const string Stop="stop";
        static string Word(string key) => Link.Told(key);
        static bool Has(string key) => Array.IndexOf(Environment.GetCommandLineArgs(),key)>=0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Prepare()
        {
            Headless=Has("-server") && SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null;
            if(!Has("-server")) return;
            // The server keeps its own world and never touches the one the player has on the same computer.
            SaveFiles.Automatic=true;
            if(Word("-saves")==null) SaveFiles.Folder=Path.Combine(Application.persistentDataPath,"Server");
            Application.SetStackTraceLogType(LogType.Log,StackTraceLogType.None);
        }
        [RuntimeInitializeOnLoadMethod] static void Begin()
        {
            if(!Has("-server") && Word("-join")==null) return;
            var g=new GameObject("Dedicated");
            DontDestroyOnLoad(g);
            g.AddComponent<Dedicated>();
        }

        HamletServer host;
        float next;
        string Ending=>Path.Combine(SaveFiles.Folder,Stop);

        System.Collections.IEnumerator CheckDocks48()
        {
            yield return new WaitForSecondsRealtime(1);
            var f=host.GetComponent<Ferry48>();
            var wagon=host.Wagon;
            for(int i=0;i<6;i++){
                var from=f.banks[i];var to=f.banks[i^1];
                var dock=f.Mooring(i);var depth=host.land.Height(dock);
                if(depth>=0 || !f.HasBoat(i) || !UnityEngine.AI.NavMesh.SamplePosition(from,out var foot,3,1) ||
                   !wagon.Agent.Warp(foot.position) || !f.Carry(wagon,to)){
                    Debug.LogError($"DOCK48 fail {i} ground {depth}");Application.Quit(1);yield break;
                }
                yield return new WaitForSecondsRealtime(f.duration*.5f);
                var center=(dock+f.Mooring(i^1))*.5f;
                bool middle=f.Busy(i)&&Vector3.Distance(wagon.transform.position,center)<4;
                yield return new WaitForSecondsRealtime(f.duration*.5f+.25f);
                bool ok=middle && !f.Busy(i) && wagon.Agent.isOnNavMesh && wagon.Agent.updatePosition && Vector3.Distance(wagon.transform.position,to)<4;
                Debug.Log($"DOCK48 {i} pass {ok} shore {Vector3.Distance(from,dock)} ground {depth}");
                if(!ok){Application.Quit(1);yield break;}
            }
            Application.Quit(0);
        }
        // Orders for a server without a screen: one a line in this file. They are done and the file is gone.
        string Orders=>Path.Combine(SaveFiles.Folder,"orders.txt");
        void Listen()
        {
            if(!File.Exists(Orders)) return;
            string[] lines;
            try { lines=File.ReadAllLines(Orders); File.Delete(Orders); } catch(Exception e) when(e is IOException or UnauthorizedAccessException) { return; }
            foreach(var l in lines) if(l.Trim()!="") Debug.Log("ORDER "+(l.TrimStart().StartsWith("word")?"word":l)+"  >  "+(host.Govern(Power.Admin,"Сервер",null,l) ?? "виконано"));
        }
        float inspect48;
        void Update()
        {
            if(!host)
            {
                host=FindAnyObjectByType<HamletServer>();
                if(!host || !host.Ready) { host=null; return; }
                if(!Has("-server")) { if(Link.Join(host,Word("-join")) is {} no) host.Report(no); Destroy(gameObject); return; }
                if(File.Exists(Ending)) File.Delete(Ending);
                AudioListener.pause=true;
                QualitySettings.vSyncCount=0;
                foreach(var c in Camera.allCameras) c.enabled=false;
                ushort port=ushort.TryParse(Word("-port"),out var p)?p:Link.Port;
                int seats=int.TryParse(Word("-seats"),out var s)?Mathf.Clamp(s,1,Seats):Seats;
                if(Link.Serve(host,Word("-name") ?? "Хутір","0.0.0.0",port,seats) is {} why) { Debug.LogError(why); Application.Quit(1); return; }
                if(Has("-trial") && int.TryParse(Word("-kin"),out var kin)) { try { host.Populate(kin); } catch(System.Exception e) { Debug.LogException(e); } Debug.Log($"SERVER relatives {host.family.Length} lots {host.land.lots.Length}"); }
                if(Has("-trial") && Has("-docks48") && Has("-always"))StartCoroutine(CheckDocks48());
                else if(Has("-trial") && Has("-circuit48") && Has("-always")){host.CircuitTrial=true;Time.timeScale=10;Time.fixedDeltaTime=.1f;}
                host.FairTrial48=Has("-trial") && Has("-fair48");
                _=Peace.Code;
                Debug.Log($"SERVER ready  port {port}  seats {seats}  day {host.Days+1}  saves {SaveFiles.Folder}");
            }
            if(Time.unscaledTime<next && !(host.Asleep && host.Visitors.Count>0)) return;
            next=Time.unscaledTime+.5f;
            if(host.FairTrial48 && Time.unscaledTime>=inspect48){
                inspect48=Time.unscaledTime+5;int near=0,under=0;
                foreach(var v in host.Visitors){
                    var p=v.transform.position;
                    if(host.Below48(p))under++;
                    if((p-new Vector3(215,4.94f,45)).sqrMagnitude<40*40)near++;
                }
                Debug.Log($"GROUND48 n {host.Visitors.Count} near {near} under {under} rescued {host.Falls48}");
            }
            if(!Has("-always")) host.Doze();
            // Only for trials: players and server live faster together.
            if(Has("-trial") && !host.Asleep && float.TryParse(Word("-rush"),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out var rush)) Time.timeScale=Mathf.Clamp(rush,1,5);
            Application.targetFrameRate=host.Asleep && !(Link.Current && Link.Current.LargeServer)?10:60;
            Listen();
            if(!File.Exists(Ending) && !host.Closing()) return;
            enabled=false;
            bool saved=host.Save(HamletServer.Owner);
            Debug.Log("SERVER stops  saved "+saved);
            Link.Close();
            File.Delete(Ending);
            Application.Quit();
        }
    }

    public sealed partial class HamletServer
    {
        // False on a dedicated server. There every player is a guest and nobody's computer is special.
        public bool Hosted { get; private set; }=true;
        // A server without a screen has nobody to show a pose to.
        public bool Blind=>!Hosted && SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null;
        public bool Ready=>IsServer && family.Length>0 && family[0].Brain!=null;

        // The hero of the scene leaves the world. Relatives go on with their usual work.
        internal void Vacate()
        {
            if(!Hosted) return;
            Hosted=false;
            StopWork();
            nursing=null;
            lying.Remove(Self);
            Self.State=Life.Active;
            Health=hunt.health;
            // What he has learned waits for him, only an exam cannot.
            if(study.paper!=0) Failed(study);
            mine.taken.Clear();
            Repost();
            Fighters.Remove(Hero);
            Hero.graceUntil=float.PositiveInfinity;
            multiplier=farm.normal;
            foreach(var r in family) if(r.Brain.Orders.Get(Conclusion.AI.Kind.Situational)?.Target is MoveTarget) Command(Owner,r,"Resume");
            ApplyPace();
            foreach(var h in FindObjectsByType<GameHud>(FindObjectsSortMode.None)) h.gameObject.SetActive(false);
            player.gameObject.SetActive(false);
        }

        // Nobody is here: the world waits. Fields do not dry and robbers do not come while all players sleep.
        public bool Asleep { get; private set; }
        internal void Doze()
        {
            bool empty=!Hosted && Visitors.Count==0;
            if(empty==Asleep) return;
            Asleep=empty;
            Time.timeScale=empty?0:1;
            if(!empty) { nextSave=Time.unscaledTime+autosaveSeconds; return; }
            WriteNow();
            // The same world written again and again would push the older copies out.
            nextSave=float.PositiveInfinity;
        }
    }
}




