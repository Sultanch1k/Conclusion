using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Conclusion.World
{
    public enum QuestKind { Goods, Hunt, Letter }

    [Serializable]
    public sealed class QuestRules
    {
        [Header("LOGIC 14. The share, the first hour and the limits are ours")]
        public float everyHours=6, firstHour=1, offerHours=24, repeatHours=24;
        [Tooltip("Offers and accepted tasks for every household that is here now")] public int open=2;
        public int minDays=3, maxDays=6, rewardPerTier=100;
        [Tooltip("The same for a hunt [ТЕСТ]")] public int huntPerTier=70;
        public WishRules wishes=new();
        [Tooltip("While several households share an empty board, the next news comes in this many hours or sooner")] public float emptyHours=.5f;
        [Tooltip("The board has room for so many offers, however many players there are")] public int board=6;
        [Tooltip("Tasks one household can carry at a time")] public int hold=2;
        [Header("Beasts far from the hamlet")]
        public bool far=true;
        [Tooltip("Coins added for the way")] public int farPay=45;
        [Tooltip("Metres from a sown field to the boars that spoil it")] public float spoil=110;
        [Tooltip("The village asks for goods when the stall holds less than this share of its target")] public float shortage=.65f;
        [Tooltip("Total price of the goods for tiers 1, 2 and 3")] public int[] tiers={45,110,220};
        [Header("Reputation 0 to 100")]
        public float reputation=20, gain=3, gainPerTier=2, loss=5;
        [Tooltip("Harder tasks need trust: one tier more for every step")] public float trustStep=20;
        public Item[] goods={Item.Food,Item.Wood,Item.Stone,Item.Ore,Item.Board,Item.Hide,Item.Arrow};
    }

    // Names, not numbers, so that the save file survives new items.
    [Serializable]
    public sealed class Quest
    {
        public string id, target;
        public QuestKind kind;
        public int need, have, tier, reward;
        public double until;
        public bool taken;
        // Added later. A beast far from the hamlet: the number of its pack and where it was seen. Zero is any beast of that kind.
        public int herd;
        public Vector3 at;
        // Added later: the household of the leader who asks. Empty is the board by the stall.
        public string by="";
        // Added later: the player in the service of that leader who has passed it on to others.
        public string from="";
        public int tenure;
        public bool Passed=>!string.IsNullOrEmpty(from);
        public bool Board=>string.IsNullOrEmpty(by);
        public string Key=>herd>0?kind+target+herd:kind+target;
        public bool Far=>herd>0;
        public bool Band=>target=="Bandit";
        // It has a place of its own on the map.
        public bool Placed=>Far || Band || kind==QuestKind.Letter;
        // Tasks of a player who is away keep the time that is left, not the hour.
        internal Quest Shift(double by) { var q=(Quest)MemberwiseClone(); q.until+=by; return q; }
        public bool Wolf=>target=="Wolf";
        public bool Bear=>target=="Bear";
        public bool Good()=>!string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(target) && herd>=0 && !float.IsNaN(at.x+at.y+at.z) && !float.IsInfinity(at.x+at.y+at.z) && Enum.IsDefined(typeof(QuestKind),kind) && need>0 && have>=0 && have<=need && tier>0 && reward>=0 && !double.IsNaN(until) && !double.IsInfinity(until);
    }
    [Serializable] public struct Asked { public string key; public double at; }

    // The event director. Every task has a cause that is visible in the world.
    public sealed partial class HamletServer
    {
        // One board for the whole land, the tasks themselves belong to households. See Errands.
        readonly List<Quest> board=new();
        readonly List<Asked> asked=new();
        public int QuestRevision { get; private set; }
        double nextEvent;
        QuestRules Village=>farm.quests;

        void InitQuests()
        {
            mine.reputation=Village.reputation;
            nextEvent=Seconds+Village.firstHour*3600;
        }

        void QuestTick()
        {
            bool changed=board.RemoveAll(q=>Seconds>=q.until)>0;
            Forget();
            int homes=0;
            foreach(var (who,e) in Parties())
            {
                homes++;
                for(int i=e.taken.Count-1;i>=0;i--)
                {
                    if(Seconds<e.taken[i].until) continue;
                    var late=e.taken[i];
                    e.taken.RemoveAt(i);
                    Say(who,"Строк доручення минув  •  "+Disappoint(e,late));
                    changed=true;
                    SaveSoon();
                }
            }
            if(Track() | Deliver()) changed=true;
            if(changed) Repost();
            if(homes>1 && board.Count==0) nextEvent=Math.Min(nextEvent,Seconds+Village.emptyHours*3600);
            if(Seconds<nextEvent) return;
            // More households, more news.
            nextEvent=Seconds+Village.everyHours*3600/Math.Max(1,homes);
            Direct();
        }

        // Looks at real shortages and real animals, then picks one cause that was not used lately.
        internal bool Direct()
        {
            // Whoever has the least to choose from is asked first, and the task is made for his trust.
            int homes=0, held=0, least=int.MaxValue;
            Errands needy=null;
            foreach(var (_,e) in Parties())
            {
                homes++;
                int carried=e.Promised;
                held+=carried;
                int choice=carried+board.FindAll(q=>q.tier<=MostFor(e)).Count;
                if(choice>=least) continue;
                least=choice;
                needy=e;
            }
            if(needy==null || board.Count>=Village.board || board.Count+held>=Village.open*homes) return false;
            asked.RemoveAll(a=>Seconds-a.at>=Village.repeatHours*3600);
            var options=new List<Quest>();
            int most=MostFor(needy);
            foreach(var item in Village.goods)
            {
                int at=Array.FindIndex(marketConfig.goods,g=>g.item==item);
                if(at<0) continue;
                var good=marketConfig.goods[at];
                int stock=Market.Goods[item];
                int wanted=Market.Target(at);
                if(stock>=wanted*Village.shortage) continue;
                int need=wanted-stock, tier=TierOf(good.price*need);
                while(tier>most && need>1) tier=TierOf(good.price*--need);
                if(tier<=most) options.Add(new Quest{kind=QuestKind.Goods,target=item.ToString(),need=need,tier=tier});
            }
            int wolves=Array.FindAll(wild,p=>p.wolf && p.herd==0 && p.Alive).Length, boars=Array.FindAll(wild,p=>p.Breed=="Boar" && p.herd==0 && p.Alive).Length;
            if(wolves>0) options.Add(new Quest{kind=QuestKind.Hunt,target="Wolf",need=Mathf.Min(wolves,most),tier=Mathf.Min(wolves,most)});
            if(boars>0 && Array.Exists(Fields,f=>f.Plot.Stage is Phase.Growing or Phase.Ready)) options.Add(new Quest{kind=QuestKind.Hunt,target="Boar",need=1,tier=1});
            if(most>=3 && Array.Exists(wild,p=>p.bear && p.Alive)) options.Add(new Quest{kind=QuestKind.Hunt,target="Bear",need=1,tier=3});
            if(Village.far) Afar(options,most);
            options.RemoveAll(o=>asked.Exists(a=>a.key==o.Key) || board.Exists(q=>q.Key==o.Key) || Held(o.Key));
            if(options.Count==0) return false;
            // The same world and hour always give the same choice.
            var dice=new System.Random(1648+(int)(Seconds/3600)*31);
            var chosen=options[dice.Next(options.Count)];
            chosen.id="quest-"+(int)Seconds+"-"+chosen.Key;
            chosen.reward=(chosen.kind==QuestKind.Hunt?Village.huntPerTier:Village.rewardPerTier)*chosen.tier+(chosen.Far?Village.farPay:0);
            chosen.until=Seconds+Village.offerHours*3600;
            board.Add(chosen);
            asked.Add(new Asked{key=chosen.Key,at=Seconds});
            Repost();
            foreach(var (who,e) in Parties()) if(e.Promised<Village.hold && chosen.tier<=MostFor(e)) Say(who,"Нове доручення в Микити  •  ‹J›");
            SaveSoon();
            return true;
        }

        int TierOf(int value)
        {
            int t=1;
            foreach(int limit in Village.tiers) if(value>limit) t++;
            return t;
        }

        public int DaysFor(Quest q)=>Mathf.Min(Village.maxDays,Village.minDays+q.tier-1);
        public float TrustFor(Quest q)=>Village.gain+Village.gainPerTier*(q.tier-1);
        // What was given before and what can be given now: from the backpack only.
        public int QuestCount(Quest q)=>q.kind!=QuestKind.Goods?q.have:Known(q.target,out var i)?q.have+Bag[i]:0;

        public string TakeQuest(string sender,string id)
        {
            if(Visiting) return AskErrand(sender,id,Errand.Take);
            return IsServer && sender==Owner?Take(mine,AtMarket,id):Gone;
        }
        public string FinishQuest(string sender,string id)
        {
            if(Visiting) return AskErrand(sender,id,Errand.Finish);
            return IsServer && sender==Owner?Finish(Hero,mine,null,AtMarket,Bag,null,id,out _):Gone;
        }
        public bool DropQuest(string sender,string id)
        {
            if(Visiting) return AskErrand(sender,id,Errand.Drop)==null;
            return IsServer && sender==Owner && Drop(mine,id,out _);
        }

        void CaptureQuests(SaveData d)
        {
            d.quests=Quests.ToArray();
            d.asked=asked.ToArray();
            d.reputation=mine.reputation;
            d.questsDone=mine.done;
            d.nextEvent=nextEvent;
        }
        void RestoreQuests(SaveData d)
        {
            // Older files have no tasks yet.
            if(d.reputation<0) { nextEvent=Seconds+Village.firstHour*3600; return; }
            mine.taken.Clear();
            board.Clear();
            foreach(var q in d.quests) if(Somebodys(q)) (q.taken?mine.taken:board).Add(q);
            asked.Clear();
            asked.AddRange(d.asked);
            mine.reputation=d.reputation;
            mine.done=d.questsDone;
            nextEvent=d.nextEvent;
            Repost();
        }
    }
}
