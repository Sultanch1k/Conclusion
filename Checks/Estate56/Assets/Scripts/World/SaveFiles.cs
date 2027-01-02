using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace Conclusion.World
{
    // One current file and rotating copies. A crash while writing never harms the last good file.
    public sealed class SaveFiles
    {
        public const int Copies=3;
        // Tests and check builds turn this off or point it elsewhere, so they never touch the player's own game.
        public static bool Automatic=!Application.isBatchMode;
        public static string Folder=FromArguments() ?? Path.Combine(Application.persistentDataPath,"Lead48Saves");
        static string FromArguments()
        {
            var a=Environment.GetCommandLineArgs();
            int i=Array.IndexOf(a,"-saves");
            return i>=0 && i+1<a.Length?a[i+1]:null;
        }

        readonly string folder;
        public SaveFiles(string folder) => this.folder=folder;
        string Main=>Path.Combine(folder,"world.json");
        string Copy(int n)=>Path.Combine(folder,$"world.{n}.json");

        // Copies are at least this far apart, so frequent saves do not push older ones out.
        public void Write(SaveData data,double minutesBetweenCopies=5)
        {
            Directory.CreateDirectory(folder);
            // What the game itself would refuse to read later must be seen now, not after the evening is lost.
            if(data.Problem() is {} refused) Debug.LogError("SAVE of this world would be refused: "+refused);
            var bytes=new UTF8Encoding(false).GetBytes(JsonUtility.ToJson(data,true));
            var fresh=Main+".tmp";
            using(var f=new FileStream(fresh,FileMode.Create,FileAccess.Write))
            {
                f.Write(bytes,0,bytes.Length);
                f.Flush(true);
            }
            if(!File.Exists(Main)) { File.Move(fresh,Main); return; }
            bool rotate=!File.Exists(Copy(1)) || (DateTime.UtcNow-File.GetLastWriteTimeUtc(Copy(1))).TotalMinutes>=minutesBetweenCopies;
            // A broken main file must not replace a good copy.
            if(rotate && Open(Main,out _)!=null)
            {
                if(File.Exists(Copy(Copies))) File.Delete(Copy(Copies));
                for(int i=Copies-1;i>0;i--) if(File.Exists(Copy(i))) File.Move(Copy(i),Copy(i+1));
                File.Copy(Main,Copy(1));
                File.SetLastWriteTimeUtc(Copy(1),DateTime.UtcNow);
            }
            File.Replace(fresh,Main,null);
        }

        static SaveData Open(string path,out string problem)
        {
            problem=null;
            if(!File.Exists(path)) return null;
            try
            {
                var data=JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                problem=data==null?"Файл пошкоджено":data.Problem();
                return problem==null?data:null;
            }
            catch(Exception e)
            {
                Debug.LogWarning("Save "+path+": "+e.Message);
                problem="Файл пошкоджено";
                return null;
            }
        }

        // The newest file that can be used. Problem explains why an earlier choice was skipped.
        public SaveData Read(out string problem,out bool newer)
        {
            problem=null;
            newer=false;
            for(int i=0;i<=Copies;i++)
            {
                var path=i==0?Main:Copy(i);
                var data=Open(path,out var issue);
                if(data!=null) return data;
                problem??=issue;
                // An older copy next to a file from a newer game would silently lose progress.
                if(i==0 && issue!=null && Version(path)>SaveData.Current) { newer=true; return null; }
            }
            return null;
        }

        static int Version(string path)
        {
            try { return JsonUtility.FromJson<SaveData>(File.ReadAllText(path)).saveVersion; }
            catch(Exception) { return 0; }
        }

        // ------------------------------------------------------------ marks: copies by the day and by hand, to go back to
        public const int Most=12;
        string Shelf=>Path.Combine(folder,"Marks");
        public string[] Marks()
        {
            if(!Directory.Exists(Shelf)) return Array.Empty<string>();
            var all=Array.ConvertAll(Directory.GetFiles(Shelf,"*.json"),Path.GetFileNameWithoutExtension);
            Array.Sort(all,(x,y)=>string.CompareOrdinal(y,x));
            return all;
        }
        // The name is the time. Null when there is nothing whole to copy.
        public string Mark()
        {
            if(Open(Main,out _)==null) return null;
            Directory.CreateDirectory(Shelf);
            var name=DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss");
            File.Copy(Main,Path.Combine(Shelf,name+".json"),true);
            var all=Marks();
            for(int i=Most;i<all.Length;i++) File.Delete(Path.Combine(Shelf,all[i]+".json"));
            return name;
        }
        // Once a day by itself.
        public void MarkDay()
        {
            var all=Marks();
            if(all.Length==0 || string.CompareOrdinal(all[0],DateTime.Now.ToString("yyyy-MM-dd"))<0) Mark();
        }
        // The world of today is set aside and not lost.
        public bool Return(string name)
        {
            if(Array.IndexOf(Marks(),name)<0) return false;
            var from=Path.Combine(Shelf,name+".json");
            if(Open(from,out _)==null) return false;
            SetAside();
            File.Copy(from,Main);
            return true;
        }

        // Nothing is deleted: the old world moves to its own folder.
        public void SetAside()
        {
            if(!Directory.Exists(folder)) return;
            var files=Directory.GetFiles(folder,"world*.json");
            if(files.Length==0) return;
            var target=Path.Combine(folder,"Previous",DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
            Directory.CreateDirectory(target);
            foreach(var f in files) File.Move(f,Path.Combine(target,Path.GetFileName(f)));
        }
    }
}

