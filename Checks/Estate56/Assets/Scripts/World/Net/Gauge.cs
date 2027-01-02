using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Debug=UnityEngine.Debug;

namespace Conclusion.World
{
    // CHECK COPY ONLY (47U). With -gauge the game writes every five seconds how long its frames were and what they were made of.
    [DefaultExecutionOrder(-32000)]
    public sealed class Gauge : MonoBehaviour
    {
        public static double Net; public static long Sent;
        // What the post weighs, by the name of the letter.
        static readonly SortedDictionary<string,(long bytes,int n)> mail=new(StringComparer.Ordinal);
        static bool weighs;
        internal static void Mail(string what,int bytes) { Sent+=bytes; if(!weighs) return; mail.TryGetValue(what,out var t); mail[what]=(t.bytes+bytes,t.n+1); }
        // Where the time of the scripts goes: using(Gauge.At("walk")) { ... }
        static readonly SortedDictionary<string,(long sum,long most)> parts=new(StringComparer.Ordinal);
        public readonly struct Part : IDisposable
        {
            readonly string name; readonly long began;
            public Part(string n) { name=n; began=Stopwatch.GetTimestamp(); }
            public void Dispose() { parts.TryGetValue(name,out var t); long d=Stopwatch.GetTimestamp()-began; parts[name]=(t.sum+d,Math.Max(t.most,d)); }
        }
        public static Part At(string name)=>new(name);
        static readonly List<float> frames=new(), nets=new(), scripts=new();
        internal static long Began;
        float next, shot=20; int gc; TimeSpan cpu; double wall;

        [RuntimeInitializeOnLoadMethod] static void Begin()
        {
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-gauge")<0) return;
            Application.SetStackTraceLogType(LogType.Log,StackTraceLogType.None);
            weighs=true;
            DontDestroyOnLoad(new GameObject("Gauge",typeof(Gauge),typeof(GaugeEnd)));
        }
        void Update()
        {
            Began=Stopwatch.GetTimestamp();
            frames.Add(Time.unscaledDeltaTime*1000);
            if(Net>0) nets.Add((float)Net);
            Net=0;
            if(Link.Told("-shoot") is {} folder && Time.unscaledTime>shot) { shot=Time.unscaledTime+15; ScreenCapture.CaptureScreenshot(folder+"/client"+(int)shot+".png"); }
            if(Time.unscaledTime<next) return;
            using var me=Process.GetCurrentProcess();
            double now=Time.realtimeSinceStartupAsDouble;
            if(next>0) Debug.Log($"GAUGE t {now:0} people {(Link.Current?Link.Current.People:0)} frame {P(frames,.5f):0.0}/{P(frames,.95f):0.0}/{P(frames,.99f):0.0} net {P(nets,.5f):0.0}/{P(nets,.95f):0.0}/{P(nets,.99f):0.0} script {P(scripts,.5f):0.0}/{P(scripts,.95f):0.0}/{P(scripts,.99f):0.0} fps {frames.Count/(now-wall):0} sent KB/s {Sent/1024/(now-wall):0} cpu {(me.TotalProcessorTime-cpu).TotalSeconds/(now-wall)*100:0}% rss {me.WorkingSet64>>20} heap {GC.GetTotalMemory(false)>>20} gc {GC.CollectionCount(0)-gc}");
            if(next>0) { var s="PARTS ms a frame^most "; foreach(var p in parts) s+=$" {p.Key} {p.Value.sum*1000.0/Stopwatch.Frequency/frames.Count:0.00}^{p.Value.most*1000.0/Stopwatch.Frequency:0}"; Debug.Log(s); }
            if(next>0) { var s="MAIL KB a second/letters "; foreach(var p in mail) s+=$" {p.Key} {p.Value.bytes/1024f/(now-wall):0}/{p.Value.n/(now-wall):0}"; Debug.Log(s); }
            mail.Clear();
            parts.Clear();
            next=Time.unscaledTime+5; wall=now; cpu=me.TotalProcessorTime; gc=GC.CollectionCount(0); Sent=0; frames.Clear(); nets.Clear(); scripts.Clear();
        }
        static float P(List<float> l,float s)=>Throng.Most(l,s);
        internal static void End() { if(Began!=0) scripts.Add((Stopwatch.GetTimestamp()-Began)*1000f/Stopwatch.Frequency); }
    }
}

