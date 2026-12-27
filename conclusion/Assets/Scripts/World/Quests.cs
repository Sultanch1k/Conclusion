using System;
using System.Collections.Generic;
using UnityEngine;

namespace Conclusion.World
{
    public enum QuestKind { Goods, Hunt }

    [Serializable]
    public sealed class QuestRules
    {
        [Header("LOGIC 14. The share, the first hour and the limits are ours")]
        public float everyHours=6, firstHour=1, offerHours=24, repeatHours=24;
        public int open=2, minDays=3, maxDays=6, rewardPerTier=100;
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
        public string Key=>kind+target;
        public bool Wolf=>target=="Wolf";
        public bool Bear=>target=="Bear";
        public bool Good()=>!string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(target) && Enum.IsDefined(typeof(QuestKind),kind) && need>0 && have>=0 && tier>0 && reward>=0 && !double.IsNaN(until);
    }
    [Serializable] public struct Asked { public string key; public double at; }

    // The event director. Every task has a cause that is visible in the world.
    public sealed partial class HamletServer
    {
        readonly List<Quest> quests=new();
        readonly List<Asked> asked=new();
        public IReadOnlyList<Quest> Quests=>quests;
        public float Reputation { get; private set; }
        public int QuestsDone { get; private set; }
        public int QuestRevision { get; private set; }
        double nextEvent;
        QuestRules Village=>farm.quests;

        void InitQuests()
        {
            Reputation=Village.reputation;
            nextEvent=Seconds+Village.firstHour*3600;
        }

        void QuestTick()
        {
            // Errands are for a household with a hero. Guests do not have them yet.
            if(!Hosted) return;
            for(int i=quests.Count-1;i>=0;i--)
            {
                var q=quests[i];
                if(Seconds<q.until) continue;
                quests.RemoveAt(i);
                QuestRevision++;
                if(!q.taken) continue;
                Trust(-Village.loss);
                Report("Строк доручення минув  •  репутація −"+Village.loss);
                SaveSoon();
            }
            if(Seconds<nextEvent) return;
            nextEvent=Seconds+Village.everyHours*3600;
            Direct();
        }

        void Trust(float change)=>Reputation=Mathf.Clamp(Reputation+change,0,100);

        // Looks at real shortages and real animals, then picks one cause that was not used lately.
        internal bool Direct()
        {
            if(quests.Count>=Village.open) return false;
            asked.RemoveAll(a=>Seconds-a.at>=Village.repeatHours*3600);
            var options=new List<Quest>();
            int most=1+Mathf.FloorToInt(Reputation/Village.trustStep);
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
            options.RemoveAll(o=>asked.Exists(a=>a.key==o.Key) || quests.Exists(q=>q.Key==o.Key));
            if(options.Count==0) return false;
            // The same world and hour always give the same choice.
            var dice=new System.Random(1648+(int)(Seconds/3600)*31);
            var chosen=options[dice.Next(options.Count)];
            chosen.id="quest-"+(int)Seconds+"-"+chosen.Key;
            chosen.reward=Village.rewardPerTier*chosen.tier;
            chosen.until=Seconds+Village.offerHours*3600;
            quests.Add(chosen);
            asked.Add(new Asked{key=chosen.Key,at=Seconds});
            QuestRevision++;
            Report("Нове доручення в Микити  •  J");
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
        // Goods count from the backpack and the pantry together.
        public int QuestCount(Quest q)=>q.kind==QuestKind.Hunt?q.have:Known(q.target,out var i)?Bag[i]+Store[i]:0;

        public string TakeQuest(string sender,string id)
        {
            var q=quests.Find(x=>x.id==id);
            if(!IsServer || sender!=Owner || q==null || q.taken) return "Доручення вже недоступне";
            if(!AtMarket) return "Підійдіть до Микити";
            q.taken=true;
            q.until=Seconds+DaysFor(q)*86400;
            QuestRevision++;
            SaveSoon();
            return null;
        }

        public string FinishQuest(string sender,string id)
        {
            var q=quests.Find(x=>x.id==id);
            if(!IsServer || sender!=Owner || q==null || !q.taken) return "Доручення вже недоступне";
            if(!AtMarket) return "Підійдіть до Микити";
            if(QuestCount(q)<q.need) return "Ще не все готово";
            // Both inventories change only after every step has succeeded.
            var purse=Bag.Copy();
            var pantry=Store.Copy();
            if(q.kind==QuestKind.Goods)
            {
                Known(q.target,out var item);
                int own=Math.Min(purse[item],q.need);
                if(own>0 && !purse.Take(item,own) || q.need>own && !pantry.Take(item,q.need-own)) return "Ще не все готово";
            }
            if(!purse.Add(Item.Coin,q.reward)) return "Немає місця для монет";
            Bag.Commit(purse);
            Store.Commit(pantry);
            if(q.kind==QuestKind.Goods && Known(q.target,out var given)) Market.Receive(given,q.need);
            quests.Remove(q);
            Trust(TrustFor(q));
            QuestsDone++;
            QuestRevision++;
            SaveSoon();
            return null;
        }

        public bool DropQuest(string sender,string id)
        {
            var q=quests.Find(x=>x.id==id);
            if(!IsServer || sender!=Owner || q==null) return false;
            quests.Remove(q);
            if(q.taken) Trust(-Village.loss);
            QuestRevision++;
            SaveSoon();
            return true;
        }

        // Counts for the family as a whole, whoever struck last.
        internal void Felled(Prey p)
        {
            SharedVictory(p);
            Mourn(p);
            var q=quests.Find(x=>x.taken && x.kind==QuestKind.Hunt && x.target==p.Breed && x.have<x.need);
            if(q==null) return;
            q.have++;
            QuestRevision++;
        }

        void CaptureQuests(SaveData d)
        {
            d.quests=quests.ToArray();
            d.asked=asked.ToArray();
            d.reputation=Reputation;
            d.questsDone=QuestsDone;
            d.nextEvent=nextEvent;
        }
        void RestoreQuests(SaveData d)
        {
            // Older files have no tasks yet.
            if(d.reputation<0) { nextEvent=Seconds+Village.firstHour*3600; return; }
            quests.Clear();
            quests.AddRange(d.quests);
            asked.Clear();
            asked.AddRange(d.asked);
            Reputation=d.reputation;
            QuestsDone=d.questsDone;
            nextEvent=d.nextEvent;
        }
    }
}
