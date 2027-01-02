using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Conclusion.World
{
    // Every fault of a finished game is written down beside the save, each kind once, so a player can send one small file.
    public static class Faults
    {
        static readonly Dictionary<int,int> met=new();
        static readonly object gate=new();
        static string file, running;
        public static int Count { get; private set; }
        // The last run ended without saying goodbye.
        public static bool Crashed { get; private set; }
        public static string Folder=>file==null?null:Path.GetDirectoryName(file);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Begin()
        {
            if(Application.isEditor) return;
            try
            {
                var at=Path.Combine(SaveFiles.Folder,"Faults"); Directory.CreateDirectory(at);
                file=Path.Combine(at,"faults.txt"); running=Path.Combine(at,"running");
                if(File.Exists(file) && new FileInfo(file).Length>1_000_000) { File.Delete(file+".old"); File.Move(file,file+".old"); }
                Crashed=File.Exists(running);
                File.WriteAllText(running,"");
                if(Crashed) Put("The last run ended suddenly");
            }
            catch(Exception e) when(e is IOException or UnauthorizedAccessException) { file=null; return; }
            Application.logMessageReceivedThreaded+=Hear;
            Application.quitting+=()=>{ try { File.Delete(running); } catch(Exception e) when(e is IOException or UnauthorizedAccessException) { } };
        }
        static void Hear(string text,string trace,LogType kind)
        {
            if(kind is not (LogType.Exception or LogType.Error or LogType.Assert)) return;
            // A computer without a picture complains of this at every frame.
            if(text.Contains("Instancing is not supported")) return;
            lock(gate)
            {
                int key=HashCode.Combine(text.Length>60?text.Substring(0,60):text,trace);
                met.TryGetValue(key,out int n); met[key]=n+1; Count++;
                if(n>0 || met.Count>200) return;
                Put(kind+": "+text+"\n"+trace);
            }
        }
        static void Put(string text)
        {
            try { File.AppendAllText(file,$"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {Application.version}  {text}\n"); }
            catch(Exception e) when(e is IOException or UnauthorizedAccessException) { }
        }
    }
}
