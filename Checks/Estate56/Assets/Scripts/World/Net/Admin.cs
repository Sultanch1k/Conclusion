using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Conclusion.World
{
    public enum Power : byte { Player, Moderator, Admin }

    // What the server keeps about order in it, beside the save and apart from it: a new world does not forgive a cheat.
    [Serializable] public sealed class OrderBook
    {
        [Serializable] public sealed class Trusted { public string pass, name; public int power; }
        [Serializable] public sealed class Ban { public string pass, id, name, why, by; public long until; }
        [Serializable] public sealed class Complaint { public int id; public string from, about, text, at; }
        public Trusted[] trusted={}; public Ban[] bans={}; public Complaint[] complaints={};
        public bool closed; public int nextComplaint=1;
    }
    // What a moderator sees. Nothing of it goes to other players.
    [Serializable] public sealed class DeskData
    {
        [Serializable] public sealed class Man { public int slot, coins, ping, minutes, power; public string name, side, place; public bool muted, down; }
        public Man[] men={}; public OrderBook.Ban[] bans={}; public OrderBook.Complaint[] complaints={}; public string[] log={};
        public int power, seats, day, fps, memory, money; public float hours, script; public string saved=""; public string[] marks={}; public int faults; public bool closed, locked, alone;
    }

    public static class Peace
    {
        static string Folder=>SaveFiles.Folder;
        static string Book=>Path.Combine(Folder,"order.json");
        static string CodeFile=>Path.Combine(Folder,"admin-code.txt");
        static string Diary=>Path.Combine(Folder,"order.log");
        static OrderBook book; static string bookOf;
        // Tests do not write beside anybody's game.
        static bool Keeps=>SaveFiles.Automatic;
        public static OrderBook Now
        {
            get
            {
                if(book!=null && bookOf==Folder) return book;
                bookOf=Folder; book=null;
                try { if(Keeps && File.Exists(Book)) book=JsonUtility.FromJson<OrderBook>(File.ReadAllText(Book)); }
                catch(Exception e) when(e is IOException or ArgumentException or UnauthorizedAccessException)
                {
                    Debug.LogError("ORDER the book cannot be read, a new one is begun: "+e.Message);
                    try { File.Copy(Book,Book+".broken",true); } catch(Exception x) when(x is IOException or UnauthorizedAccessException) { }
                }
                return book??=new OrderBook();
            }
        }
        public static void Forget() { book=null; log.Clear(); }
        internal static void Keep()
        {
            if(!Keeps) return;
            try
            {
                Directory.CreateDirectory(Folder);
                File.WriteAllText(Book+".tmp",JsonUtility.ToJson(Now,true));
                if(File.Exists(Book)) File.Replace(Book+".tmp",Book,null); else File.Move(Book+".tmp",Book);
            }
            catch(Exception e) when(e is IOException or UnauthorizedAccessException) { Debug.LogError("ORDER the book is not written: "+e.Message); }
        }
        // The word that makes the first administrator. It lies beside the save, so only who runs the server can read it.
        static string code;
        public static string Code
        {
            get
            {
                if(code!=null) return code;
                try { if(Keeps && File.Exists(CodeFile)) code=File.ReadAllText(CodeFile).Trim(); } catch(Exception e) when(e is IOException or UnauthorizedAccessException) { }
                if(code is {Length:>=8}) return code;
                const string letters="ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
                code=new string(Passport.Random(12).Select(b=>letters[b%letters.Length]).ToArray());
                try { if(Keeps) { Directory.CreateDirectory(Folder); File.WriteAllText(CodeFile,code); } } catch(Exception e) when(e is IOException or UnauthorizedAccessException) { Debug.LogError("ORDER the code is not written"); }
                return code;
            }
        }
        internal static readonly List<string> log=new();
        internal static void Write(string text)
        {
            var line=$"{DateTime.Now:dd.MM HH:mm}  {text}";
            log.Add(line); if(log.Count>60) log.RemoveAt(0);
            if(!Keeps) return;
            try
            {
                Directory.CreateDirectory(Folder);
                if(File.Exists(Diary) && new FileInfo(Diary).Length>2_000_000) { File.Delete(Diary+".old"); File.Move(Diary,Diary+".old"); }
                File.AppendAllText(Diary,line+"\n");
            }
            catch(Exception e) when(e is IOException or UnauthorizedAccessException) { }
        }
        static long Clock=>DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        internal static OrderBook.Ban Banned(string pass,string id)
        {
            var b=Array.Find(Now.bans,x=>(x.pass!="" && x.pass==pass || x.id==id) && (x.until==0 || x.until>Clock));
            return b;
        }
        internal static Power PowerOf(string pass)=>string.IsNullOrEmpty(pass)?Power.Player:(Power)(Array.Find(Now.trusted,t=>t.pass==pass)?.power ?? 0);
        internal static void Trust(string pass,string name,Power p)
        {
            Now.trusted=Now.trusted.Where(t=>t.pass!=pass).Concat(p==Power.Player?Array.Empty<OrderBook.Trusted>():new[]{new OrderBook.Trusted{pass=pass,name=name,power=(int)p}}).ToArray();
            Keep();
        }
        internal static void Shut(string pass,string id,string name,string why,string by,double hours)
        {
            Now.bans=Now.bans.Where(b=>b.id!=id && (b.until==0 || b.until>Clock)).Append(new OrderBook.Ban{pass=pass??"",id=id,name=name,why=why,by=by,until=hours<=0?0:Clock+(long)(hours*3600)}).ToArray();
            Keep();
        }
        internal static string Until(OrderBook.Ban b)=>b.until==0?"назавжди":"до "+DateTimeOffset.FromUnixTimeSeconds(b.until).ToLocalTime().ToString("dd.MM HH:mm");
        // Words of players: no tags, no line breaks, not too long.
        internal static string Clean(string s,int most)
        {
            var b=new StringBuilder();
            foreach(char c in s??"") { if(b.Length>=most) break; if(char.IsControl(c) || c is '<' or '>' || char.GetUnicodeCategory(c)==UnicodeCategory.Format) continue; b.Append(c); }
            return b.ToString().Trim();
        }
    }

    public sealed partial class HamletServer
    {
        // ------------------------------------------------------------ orders of those who keep the peace
        // One line of words, the same from the window and from the file of a server without a screen. Null when it is not known.
        internal string Govern(Power power,string by,Fighter self,string line)
        {
            if(power==Power.Player) return "Це може лише модератор";
            var part=Peace.Clean(line,400).Split(' ',StringSplitOptions.RemoveEmptyEntries);
            if(part.Length==0) return null;
            string Rest(int from)=>string.Join(" ",part.Skip(from));
            int N(int i,int other=0)=>i<part.Length && int.TryParse(part[i],out int v)?v:other;
            Visitor Who()=>Visitors.Find(v=>v.Slot==N(1,-1));
            bool full=power==Power.Admin;
            void Log(string text) => Peace.Write(by+": "+text);
            // Nobody orders about those of his own rank or above.
            string Above(Visitor v)=>v==self?.guest?"Це ви самі":!full && Peace.PowerOf(v.Pass)!=Power.Player?"Він теж пильнує ладу":null;
            switch(part[0])
            {
                case "estate": { var said=Estates56(part,by,full); Log("земля: "+string.Join(" ",part.Skip(1))); return said; }
                case "say":
                    if(Rest(1)=="") return "Напишіть оголошення";
                    Proclaim(Rest(1)); Log("оголошення: "+Rest(1)); return "Оголошено всім";
                case "kick": case "ban": case "mute":
                {
                    if(Who() is not {} v) return "Такого гравця немає";
                    if(Above(v) is {} no) return no;
                    if(part[0]=="mute") { int minutes=Mathf.Clamp(N(2,10),0,1440); v.MutedUntil=Time.unscaledTime+minutes*60; Say(v,minutes>0?$"Вам заборонено писати {minutes} хв":"Ви знову можете писати"); Log($"{v.Name}: мовчати {minutes} хв"); return minutes>0?$"{v.Name} мовчатиме {minutes} хв":$"{v.Name} знову може писати"; }
                    var why=part[0]=="ban"?Rest(3):Rest(2);
                    if(part[0]=="ban") { int hours=Mathf.Max(0,N(2,24)); if(!full && (hours==0 || hours>72)) return "Модератор забороняє вхід не більше ніж на 72 години"; Peace.Shut(v.Pass,v.Id,v.Name,why,by,hours); Log($"{v.Name}: вхід заборонено на {(hours==0?"завжди":hours+" год")}. {why}"); }
                    else Log($"{v.Name}: вигнано. {why}");
                    var name=v.Name;
                    Link.Current?.Expel(v,part[0]=="ban"?Link.Banned:Link.Sent);
                    return name+(part[0]=="ban"?": вхід заборонено":" більше не в грі");
                }
                case "unban":
                {
                    var b=Array.Find(Peace.Now.bans,x=>x.id==Rest(1)); if(b==null) return "Такої заборони немає";
                    Peace.Now.bans=Peace.Now.bans.Where(x=>x!=b).ToArray(); Peace.Keep(); Log(b.name+": вхід дозволено"); return b.name+" знову може зайти";
                }
                case "done": Peace.Now.complaints=Peace.Now.complaints.Where(c=>c.id!=N(1)).ToArray(); Peace.Keep(); Log("скаргу "+N(1)+" закрито"); return "Скаргу закрито";
                case "goto": case "bring":
                {
                    if(Who() is not {} v) return "Такого гравця немає";
                    var (who,at)=part[0]=="goto"?(self,v.transform.position):(v.Fighter,self?.Place ?? default);
                    if(who==null || self==null) return "Для цього треба бути в грі";
                    if(part[0]=="bring") Say(v,by+" кличе вас до себе");
                    Log(part[0]=="goto"?"до "+v.Name:"кличе "+v.Name);
                    return Ferry(who,at)?null:"Поруч немає місця";
                }
                case "home":
                {
                    // Somebody is stuck where he cannot get out.
                    if(Who() is not {} v) return "Такого гравця немає";
                    Log(v.Name+": на безпечне місце"); return Ferry(v.Fighter,Doorstep(v.Fighter.Side))?v.Name+" стоїть коло столиці":"Там немає місця";
                }
            }
            if(!full) return "Це може лише адміністратор";
            switch(part[0])
            {
                case "heal":
                {
                    var f=N(1,-1)==0?self:Who()?.Fighter; if(f==null) return "Такого гравця немає";
                    if(f.Helpless) Rise(f.Plight,hunt.health); f.Health=hunt.health; f.Satiety=100; Log(f.Name+": зцілено"); return f.Name+" здоровий і ситий";
                }
                case "give":
                {
                    var f=N(1,-1)==0?self:Who()?.Fighter; if(f==null) return "Такого гравця немає";
                    if(part.Length<3 || !Enum.TryParse<Item>(part[2],true,out var item) || item<0 || item>=Item.Count) return "Такої речі немає";
                    int n=Mathf.Clamp(N(3,1),1,5000), before=f.Bag[item]; f.Bag.Add(item,n); int got=f.Bag[item]-before;
                    Log($"{f.Name}: видано {Labels.Name(item)} ×{got}"); Say(f,$"Від управителя: {Labels.Name(item)} ×{got}"); return got>0?$"{f.Name} отримав {Labels.Name(item)} ×{got}":"У нього немає місця";
                }
                case "trust":
                {
                    if(Who() is not {} v) return "Такого гравця немає";
                    if(Above(v) is {} no) return no;
                    var p=(Power)Mathf.Clamp(N(2),0,1); Peace.Trust(v.Pass,v.Name,p); Log($"{v.Name}: {(p==Power.Moderator?"модератор":"звичайний гравець")}");
                    Say(v,p==Power.Moderator?"Тепер ви модератор. Керування: F8":"Ви більше не модератор"); return v.Name+(p==Power.Moderator?" тепер модератор":" тепер звичайний гравець");
                }
                case "close": Peace.Now.closed=N(1)==1; Peace.Keep(); Log(Peace.Now.closed?"вхід закрито":"вхід відкрито"); return Peace.Now.closed?"Нові гравці не зайдуть. Модератори зможуть":"Вхід відкрито";
                case "word":
                    if(!Link.Current) return "Гру не відкрито";
                    Link.Current.Reword(Rest(1)); Log(Rest(1)==""?"пароль знято":"пароль змінено"); return Rest(1)==""?"Вхід без пароля":"Новий пароль діє для тих, хто заходитиме";
                case "save": { bool ok=CanSave && WriteNow(); Log("збереження: "+(ok?"так":"ні")); return ok?"Світ збережено":SaveProblem??"Зараз зберегти не можна"; }
                case "mark":
                {
                    if(!CanSave || !WriteNow()) return SaveProblem??"Зараз зберегти не можна";
                    string name=null; try { name=files.Mark(); } catch(Exception e) when(e is IOException or UnauthorizedAccessException) { Debug.LogWarning(e.Message); }
                    Log("копія світу "+name); return name==null?"Копію не зроблено":"Копію світу зроблено";
                }
                case "back":
                {
                    if(GoBack(Rest(1)) is {} no) return no;
                    Log("світ повернуто до копії "+Rest(1)); Proclaim("Світ повертається до копії. Зайдіть знову за хвилину"); return "Повертаємо світ до копії";
                }
                case "stop":
                    if(Hosted) return "Це лише для окремого сервера";
                    stopAt=Time.unscaledTime+Mathf.Clamp(N(1,5),0,60)*60; warned=-1; Log($"зупинка за {N(1,5)} хв"); return $"Сервер зупиниться за {N(1,5)} хв";
                case "stay": stopAt=float.PositiveInfinity; Proclaim("Сервер працює далі"); Log("зупинку скасовано"); return "Зупинку скасовано";
            }
            return "Невідомий наказ: "+part[0];
        }
        float stopAt=float.PositiveInfinity; int warned=-1;
        // Everybody is told in good time. True when the time has come.
        internal bool Closing()
        {
            if(float.IsPositiveInfinity(stopAt)) return false;
            float left=stopAt-Time.unscaledTime;
            if(left<=0) return true;
            foreach(int s in new[]{10,60,300,900}) if(left<=s) { if(warned!=s) { warned=s; Proclaim(s<60?"Сервер зупиняється. Усе збережено":$"Сервер зупиниться за {Mathf.CeilToInt(left/60)} хв. Усе буде збережено"); } break; }
            return false;
        }
        internal void Proclaim(string text) { Tell("Оголошення: "+text); if(Link.Current) Link.Current.Shout(text); }
        bool Ferry(Fighter f,Vector3 at)
        {
            for(int i=0;i<12;i++)
            {
                var p=at+Quaternion.Euler(0,i*30,0)*Vector3.forward*(1.4f+i*.15f);
                if(!UnityEngine.AI.NavMesh.SamplePosition(p,out var hit,2,UnityEngine.AI.NavMesh.AllAreas)) continue;
                if(Physics.CheckCapsule(hit.position+Vector3.up*.5f,hit.position+Vector3.up*1.6f,.3f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) continue;
                f.Dismount(); f.Body.enabled=false; f.At.position=hit.position+Vector3.up*.05f; f.Body.enabled=true; Physics.SyncTransforms(); f.graceUntil=Time.time+5;
                return true;
            }
            return false;
        }

        internal DeskData Desk(Power power)
        {
            var d=new DeskData{power=(int)power,day=Days+1,hours=(float)Hour,closed=Peace.Now.closed,complaints=Peace.Now.complaints,bans=Peace.Now.bans.Select(b=>new OrderBook.Ban{id=b.id,name=b.name,why=b.why,by=b.by,until=b.until}).ToArray(),
                log=Peace.log.Skip(Math.Max(0,Peace.log.Count-14)).Reverse().ToArray(),saved=SavedAt is {} t?t.ToString("HH:mm"):"",fps=Mathf.RoundToInt(1/Mathf.Max(.001f,Time.smoothDeltaTime)),memory=(int)(GC.GetTotalMemory(false)>>20)};
            if(Link.Current) { d.seats=Link.Current.Room; d.locked=Link.Current.HasWord; }
            d.men=Visitors.Select(v=>new DeskData.Man{slot=v.Slot,name=v.Name,coins=v.Bag[Item.Coin],side=Labels.Name(v.Fighter.Side),place=$"{v.transform.position.x:0}, {v.transform.position.z:0}",muted=v.MutedUntil>Time.unscaledTime,down=v.Fighter.Helpless,
                power=(int)Peace.PowerOf(v.Pass),minutes=(int)((Time.unscaledTime-v.Since)/60),ping=Link.Current?Link.Current.PingOf(v):0}).ToArray();
            d.alone=Hosted; d.faults=Faults.Count; if(power==Power.Admin) d.marks=Marks();
            d.money=d.men.Sum(m=>m.coins);
            return d;
        }
        // A player tells about another one or about something broken.
        internal string Complain(string from,string about,string text)
        {
            text=Peace.Clean(text,300); about=Peace.Clean(about,40);
            if(text=="") return "Опишіть, що сталося";
            var b=Peace.Now;
            if(b.complaints.Count(c=>c.from==from)>=5) return "Ваші попередні звернення ще розглядають";
            b.complaints=b.complaints.Append(new OrderBook.Complaint{id=b.nextComplaint++,from=from,about=about,text=text,at=DateTime.Now.ToString("dd.MM HH:mm")}).ToArray();
            if(b.complaints.Length>200) b.complaints=b.complaints.Skip(b.complaints.Length-200).ToArray();
            Peace.Keep();
            foreach(var v in Visitors) if(Peace.PowerOf(v.Pass)!=Power.Player) Say(v,"Нове звернення від "+from+"  •  F8");
            return "Звернення надіслано. Дякуємо";
        }
    }
}
