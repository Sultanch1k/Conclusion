using System;
using System.Linq;
using UnityEngine;
using HomeKind=Conclusion.World.Grade;

namespace Conclusion.World
{
    public enum Plus58 : byte { None, Active, Unknown }
    // The record of a subscription. Only the server has it and only a provider changes it. There is no shop behind it: the one provider is a test.
    [Serializable] public sealed class Subscription58 { public string who="", plan="", provider=""; public long since, until; public bool doubt; public int version=1; }

    // How many horses a household may keep. The home decides it by its grade in the land book, never by its walls or their level.
    public sealed partial class HamletServer
    {
        internal static Func<long> Now58=()=>DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        public static bool TestPlus=>TestPlusWanted ?? Array.IndexOf(Environment.GetCommandLineArgs(),"-testplus")>=0;
        internal static bool? TestPlusWanted;

        // The main address: the yard, or the flat, or the room at the inn. A second home adds nothing.
        public HomeKind HomeGrade(Household56 h)=>registry?.YardOf(h) is {} y?registry.Of(y.address).grade:registry?.FlatOf(h)!=null?HomeKind.Flat:HomeKind.Room;
        public Plus58 PlusOf(Household56 h)
        {
            if(h==null || Array.Find(realty.plus,p=>p.who==h.id) is not {} r) return Plus58.None;
            return r.doubt?Plus58.Unknown:r.until>Now58()?Plus58.Active:Plus58.None;
        }
        // The same order twice leaves the same record.
        internal string Subscribe(Household56 h,int days,string by)
        {
            if(!TestPlus) return "Тестову підписку на цьому сервері вимкнено (ключ -testplus)";
            if(h==null) return "Такої родини немає";
            if(days is <0 or >366) return "Днів від 0 до 366";
            var r=Array.Find(realty.plus,p=>p.who==h.id);
            if(r==null) realty.plus=realty.plus.Append(r=new Subscription58{who=h.id,plan="royal-stable",provider="test",since=Now58()}).ToArray();
            r.until=Now58()+days*86400L; r.doubt=false; r.version++;
            registry.Note58(h,$"тестова підписка, днів {days}, {by}"); SaveSoon();
            return days>0?$"{h.name}: тестова підписка на {days} дн.":$"{h.name}: тестову підписку закінчено";
        }
        internal bool Doubt58(Household56 h,bool on) { if(Array.Find(realty.plus,p=>p.who==h?.id) is not {} r) return false; r.doubt=on; SaveSoon(); return true; }

        // ------------------------------------------------------------ counting
        // Everything he owns takes a place: in the stall, in the guarded stable, seized, wounded, on the stand, and the one he bids for.
        public int OwnedHorses(Fighter f)
        {
            int n=f.Stable.horses.Count(h=>!h.lent)+firmLand.rents.Count(r=>Visiting?f==Hero && r.name==Self2:r.who==KeyOf59(f));
            bool Is(string who,string name)=>Visiting?f==Hero && name==Self2:who!="" && who==(f==Hero?Myself:f.Key);
            return n+firmLand.lots.Count(l=>Is(l.who,l.name))+(Auction is {} a && Is(a.who,a.name)?1:0);
        }
        // Null when one more may come.
        string StallLacks(Fighter f,int more=1)
        {
            int owned=OwnedHorses(f), room=f.Stable.stalls;
            return owned+more<=room?null:$"Стійла зайняті: {owned} з {room}. {StallWord(f.Stable)}";
        }
        public static string StallWord(StableData s)=>(HomeKind)s.grade==HomeKind.TownHouse && !s.plus?"Третє стійло міського дому відкриває підписка":(HomeKind)s.grade==HomeKind.Mansion || s.grade<0?"Більше не тримає ніхто":"Більше місця дає більший дім";

        // ------------------------------------------------------------ every second
        void StallTick(Fighter f)
        {
            var s=f.Stable; int old=s.stalls; s.shop=TestPlus;
            if(!Market56 || registry==null) { s.grade=-1; s.stalls=Horses.plain; s.settled=true; return; }
            var home=registry.ByKey(f==Hero?Owner:f.Key); if(home==null) return;
            // Places bought by the rules of block 49 are paid back once: nobody sells them any more.
            if(!s.settled)
            {
                s.settled=true; int back=0; for(int i=1;i<old;i++) back+=Horses.stall*i;
                if(back>0) { HorsePay(f.Key,back); Say(f,$"Місця в стайні тепер дає житло. За куплені раніше стійла повернуто {back} монет"); SaveSoon(); }
            }
            var plus=PlusOf(home); var grade=HomeGrade(home);
            // When nobody knows whether it is paid, nothing is taken away.
            bool has=plus==Plus58.Active || plus==Plus58.Unknown && s.plus;
            int now=Horses.StallsAt(grade,has);
            if(s.grade!=(int)grade || s.plus!=has || old!=now)
            {
                bool told=s.grade>=0; s.grade=(int)grade; s.plus=has; s.stalls=now;
                if(told && now!=old) Say(f,$"Місць у вашій стайні: {now}");
                SaveSoon();
            }
            // Nobody is thrown out of the saddle, off a track or away from a letter.
            if(f.Rides || s.letter>0 || s.course>=0 || s.Tries) return;
            while(s.horses.Count(h=>h.Here && !h.lent)>s.stalls)
            {
                var h=Array.FindLast(s.horses,x=>x.Here && !x.lent);
                if(!Shelter(f,h)) break;
                Say(f,$"{h.name} стоїть у громадській стайні під охороною: удома місць {s.stalls}. З ним нічого не станеться, корму й податку не просять");
            }
            // A place has become free, so the guarded one goes home by itself.
            while(s.horses.Count(h=>h.Here && !h.lent)<s.stalls && Array.Find(s.horses,x=>x.stored) is {} back && Unshelter(f,back)) Say(f,$"{back.name} знову у вашій стайні");
        }
        // Nothing of the horse changes while it is there. What is left of the paid week waits with it.
        bool Shelter(Fighter f,HorseData h)
        {
            if(!h.Here || h.lent || !f.Bag.Take(Item.Horse,1)) return false;
            h.stored=true; h.left=Market56?h.until-realty.clock:0; h.wait=FolkDays; SaveSoon(); return true;
        }
        bool Unshelter(Fighter f,HorseData h)
        {
            if(!h.stored || !f.Bag.Fits(Item.Horse,1)) return false;
            if(!f.Bag.Add(Item.Horse,1)) return false;
            h.stored=false; int days=Mathf.Max(0,FolkDays-h.wait); h.bought+=days; h.paid+=days; if(h.sick>=0) h.sick+=days;
            if(Market56 && h.until>0) h.until=Math.Max(.001,realty.clock+h.left);
            SaveSoon(); return true;
        }
        // He chooses himself which ones stand at home.
        string Exchange58(Fighter f,HorseData h,out bool done)
        {
            done=false; var s=f.Stable;
            if(!h.stored) return $"{h.name} і так удома";
            if(f.Rides || s.letter>0 || s.course>=0 || s.Tries) return "Спершу закінчіть почате й злізьте з коня";
            string other="";
            if(s.horses.Count(x=>x.Here && !x.lent)>=s.stalls)
            {
                var last=Array.FindLast(s.horses,x=>x.Here && !x.lent);
                if(last==null || !Shelter(f,last)) return "Зараз не вийде";
                other=$", {last.name} лишається під охороною";
            }
            if(!Unshelter(f,h)) return "Немає місця в наплічнику";
            // The first in the row is the last to go.
            s.horses=new[]{h}.Concat(s.horses.Where(x=>x!=h)).ToArray();
            done=true; return $"{h.name} тепер у вашій стайні{other}";
        }
        // A number that stays with the horse whoever has it, so that the same one is never in two places.
        void Mark58(HorseData h) { if(h.id==0) h.id=++firmLand.horseId; else if(h.id>firmLand.horseId) firmLand.horseId=h.id; }
    }
}
