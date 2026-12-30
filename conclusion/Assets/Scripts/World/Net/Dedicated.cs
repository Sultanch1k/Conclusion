using System;
using System.IO;
using UnityEngine;

namespace Conclusion.World
{
    // A game started with -server: no picture, no sound and no hero of its own, everybody comes over the wire.
    //   Conclusion.exe -batchmode -nographics -server -name "Хутір" [-port 7777] [-seats 8] [-saves folder] [-always]
    // A game started with -join 192.168.0.10 goes straight to that world.
    public sealed class Dedicated : MonoBehaviour
    {
        // Checked with 64 and more connections [ТЕСТ]. Beyond that a server has too little time for the families.
        public const int Seats=8, Largest=64;
        // Putting an empty file with this name beside the save asks the server to save and to stop.
        const string Stop="stop";
        static string Word(string key) => Link.Told(key);
        static bool Has(string key) => Array.IndexOf(Environment.GetCommandLineArgs(),key)>=0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Prepare()
        {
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
                int seats=int.TryParse(Word("-seats"),out var s)?Mathf.Clamp(s,1,Largest):Seats;
                if(Link.Serve(host,Word("-name") ?? "Хутір","0.0.0.0",port,seats) is {} why) { Debug.LogError(why); Application.Quit(1); return; }
                Debug.Log($"SERVER ready  port {port}  seats {seats}  day {host.Days+1}  saves {SaveFiles.Folder}");
            }
            if(Time.unscaledTime<next) return;
            next=Time.unscaledTime+.5f;
            if(!Has("-always")) host.Doze();
            Application.targetFrameRate=host.Asleep?10:Link.Current && Link.Current.Crowded?40:60;
            if(!File.Exists(Ending)) return;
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
