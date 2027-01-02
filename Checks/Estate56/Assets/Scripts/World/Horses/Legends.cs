using System;
using System.Linq;
using UnityEngine;

namespace Conclusion.World
{
    // One horse in the whole world for every great name. It is not stronger than the best noble ones: it is known by everybody.
    // The people are real, the horses and their names are the legend of this game.
    [Serializable] public sealed class HorseAuction { public string line="", who="", name=""; public int price; public double until; }
    // Who has it and who had it before.
    [Serializable] public sealed class HorseStory { public string line="", owner=""; public string[] past={}; }
    [Serializable] public sealed class HorseFame { public string horse="", line="", owner=""; public int number, fame; }

    public sealed partial class HamletServer
    {
        public HorseAuction Auction=>firmLand.auction.line!=""?firmLand.auction:null;
        public HorseStory StoryOf(string line)=>Array.Find(firmLand.stories,x=>x.line==line);
        public HorseFame[] Famous=>firmLand.fames;
        public bool Mine(HorseAuction a)=>Visiting?a.name==Self2:a.who!="" && a.who==Myself;
        public int LeastBid(HorseAuction a)=>a.name==""?a.price:a.price+Mathf.Max(10,Mathf.CeilToInt(a.price*Horses.step));
        // How much people talk of a horse: its line, its way, its victories, its dress.
        public int FameOf(HorseData h)
        {
            var l=LineOf(h);
            int f=l.Legend?300:l.tier*12;
            f+=h.wins*8+h.runs+(int)(h.ridden/2000)+h.saddle*6+Gear59.Shine(h)+(h.bells?4:0)+(h.trim>=7?10:h.trim>0?3:0)+(h.number>0?Mathf.RoundToInt(Mathf.Sqrt(NumberPrice(h.number))):0);
            return l.Legend && StoryOf(l.id) is {} s?f+s.past.Length*10:f;
        }

        HorseStory Story(string line)
        {
            if(StoryOf(line) is {} s) return s;
            s=new HorseStory{line=line}; firmLand.stories=firmLand.stories.Append(s).ToArray(); return s;
        }
        // It leaves its master for good: a legend waits for the next auction, the number is free again.
        void Released(HorseData h)
        {
            RentLost(h); Numbered(h,0);
            firmLand.fames=firmLand.fames.Where(x=>x.horse!=h.name || x.line!=h.line).ToArray();
            if(LineOf(h).Legend) { var s=Story(h.line); Pass(s,""); }
        }
        static void Pass(HorseStory s,string to)
        {
            if(s.owner==to) return;
            if(s.owner!="" && s.owner!=to) s.past=s.past.Append(s.owner).TakeLast(6).ToArray();
            s.owner=to;
        }
        bool Free48(HorseLine l)=>l.Legend && !(StoryOf(l.id) is {owner:not ""}) && !Array.Exists(firmLand.lots,x=>x.horse.line==l.id) && !loose.Exists(h=>h.line==l.id);

        void LegendTick()
        {
            var a=firmLand.auction;
            if(a.line!="")
            {
                if(Seconds<a.until) return;
                var l=Horses.Of(a.line);
                if(a.who=="") { firmLand.lastLegend=a.line; Announce($"«{l.name}» ніхто не купив. Він ще повернеться на торг"); }
                else
                {
                    firmLand.lastLegend=a.line; Pass(Story(l.id),a.name);
                    var h=Born(l.id,0); h.name=l.horse; h.cost=a.price;
                    Stand(h,a.who,a.name,a.price); firmLand.lots[^1].won=true;
                    Announce($"{a.name} виграє торг за {a.price} монет: {l.horse}, {l.name}!");
                    if(Fighters.Find(f=>f.Key==a.who && !f.Gone) is {} f) Say(f,$"{l.horse} ваш! Заберіть його на будь-якій станції: вкладка «Торг»");
                }
                firmLand.auction=new HorseAuction(); firmLand.nextLegend=Seconds+Horses.pause*86400; FolkRevision++; SaveSoon();
                return;
            }
            if(firmLand.nextLegend<=0) firmLand.nextLegend=Seconds+Horses.firstLegend*86400;
            if(Seconds<firmLand.nextLegend) return;
            var free=Horses.lines.Where(Free48).ToArray();
            if(free.Length==0) { firmLand.nextLegend=Seconds+86400; return; }
            // The one nobody wanted last time waits while there is another.
            var pick=free.Where(l=>l.id!=firmLand.lastLegend).DefaultIfEmpty(free[0]).ToArray();
            var next=pick[Mathf.Min(pick.Length-1,(int)(luck()*pick.Length))];
            firmLand.auction=new HorseAuction{line=next.id,price=next.price,until=Seconds+Horses.auction*86400};
            FolkRevision++; SaveSoon();
            Announce($"Великий торг! {next.horse}, {next.name}. Ставки від {next.price} монет на всіх станціях");
        }

        string Bid(Fighter f,Firm p,int coins,out bool done)
        {
            done=false; var a=Auction;
            if(a==null) return "Торг уже скінчився";
            var l=Horses.Of(a.line);
            if(a.who==f.Key) return "Ваша ставка й так найвища";
            if(HorseRight(f,l,p.side) is {} no) return no;
            if(StallLacks(f) is {} full) return full;
            if(coins<LeastBid(a)) return $"Найменша ставка {LeastBid(a)} монет";
            if(coins>HorseRules.Asks) return null;
            if(!f.Bag.Take(Item.Coin,coins)) return $"Потрібно монет: {coins}";
            // The one before gets everything back, also when he is away.
            if(a.who!="")
            {
                HorsePay(a.who,a.price);
                if(Fighters.Find(x=>x.Key==a.who && !x.Gone) is {} other) Say(other,$"{f.Name} перебиває вашу ставку: {coins} за коня {l.horse}. Ваші {a.price} монет повернуто");
            }
            a.who=f.Key; a.name=f.Name; a.price=coins;
            // Nobody wins by the last second.
            a.until=Math.Max(a.until,Seconds+3600);
            FolkRevision++; done=true; return $"Ставку {coins} прийнято. Якщо її переб’ють, монети повернуться";
        }

        // Every second for whoever is here: whose legend it is, and who is talked of most.
        void FameTick(Fighter f)
        {
            foreach(var h in f.Stable.horses)
            {
                if(LineOf(h).Legend) Pass(Story(h.line),f.Name);
                int fame=FameOf(h);
                if(fame<10) continue;
                var row=Array.Find(firmLand.fames,x=>x.line==h.line && (x.number==h.number && x.number>0 || x.horse==h.name && x.owner==f.Name));
                if(row!=null && row.fame==fame && row.owner==f.Name && row.horse==h.name && row.number==h.number) continue;
                if(row==null)
                {
                    if(firmLand.fames.Length>=10 && fame<=firmLand.fames.Min(x=>x.fame)) continue;
                    row=new HorseFame{line=h.line}; firmLand.fames=firmLand.fames.Append(row).ToArray(); FolkRevision++;
                }
                row.horse=h.name; row.number=h.number; row.owner=f.Name; row.fame=fame;
                firmLand.fames=firmLand.fames.OrderByDescending(x=>x.fame).Take(10).ToArray();
            }
        }
        // What stands under the name of a rider, for everybody.
        public string LegendUnder(Transform who)=>who && who.TryGetComponent<VillagerPose>(out var pose) && pose.Horse && pose.Horse.Ridden && pose.Horse.Line is {Legend:true} l?$"{l.horse}, {l.name}":null;
    }
}
