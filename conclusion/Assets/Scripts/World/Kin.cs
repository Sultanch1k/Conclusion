using System;
using System.Collections.Generic;
using UnityEngine;

namespace Conclusion.World
{
    public enum Skill { Farming, Mining, Survival, Crafting, Melee, Shooting, Trade }

    [Serializable]
    public sealed class KinRules
    {
        [Header("LOGIC 5.2")]
        public float smart=1.2f, childLearns=.5f, teenLearns=1.2f;
        [Tooltip("Rolls below and above these shares of 100 give a weak or a strong gift for a skill")] public float weakBelow=40, strongAbove=60;
        [Tooltip("Practice in fighting gives less and less within one day, and never more than this")] public float combatDaily=60;
        [Header("LOGIC 2.3")]
        public float strong=1.1f, frail=.9f, sociable=1.2f, solitary=.8f;
        [Tooltip("Ours: how far a brave or a timid relative comes to help")] public float brave=1.3f, timid=.65f;
        [Header("LOGIC 10.1. Opinion from -100 to 100")]
        public float talk=1, praise=2, victory=10, wakeUp=5, giftShare=.1f, giftInNeed=2, fadePerMonth=1, deepFade=.25f;
        [Tooltip("Ours: conversations that change the opinion within one day")] public int talksPerDay=3;
        public int coinGift=10, memories=5;
        [Header("LOGIC 10.2. Mood from 0 to 100. How it is made up is ours")]
        public float slowBelow=20, stopBelow=10, slow=.5f, moodPerHour=8;
        public float food=.25f, rest=.25f, body=.15f, company=.3f, opinion=.15f;
    }

    [Serializable] public struct Memory { public string what; public float change; public double at; }

    // The part of a relative that is about character. Decided once for a world, then saved.
    public sealed class Character
    {
        public static readonly (string a,string b)[] Pairs={("Hardworking","Lazy"),("Frugal","Glutton"),("Smart",null),("Brave","Timid"),("Strong","Frail"),("Sociable","Solitary")};
        public string[] Traits { get; internal set; }={};
        public float Mood { get; internal set; }=70;
        // Everyday warmth fades by a point a month. What mattered stays longer.
        internal float everyday, deep;
        public float Opinion => Mathf.Clamp(everyday+deep,-100,100);
        public IReadOnlyList<Memory> Memories=>memories;
        internal readonly List<Memory> memories=new();
        internal int day=-1, talks, praised, victoryDay=-1;
        public bool Has(string trait)=>Array.IndexOf(Traits,trait)>=0;

        internal static bool Fits(string[] traits)
        {
            if(traits==null || traits.Length!=2) return false;
            int Pair(string t)=>Array.FindIndex(Pairs,p=>p.a==t || p.b==t);
            int first=Pair(traits[0]), second=Pair(traits[1]);
            return first>=0 && second>=0 && first!=second;
        }
        internal static string[] Roll(System.Random dice)
        {
            string One(int i)=>Pairs[i].b==null || dice.Next(2)==0?Pairs[i].a:Pairs[i].b;
            int x=dice.Next(Pairs.Length), y=(x+1+dice.Next(Pairs.Length-1))%Pairs.Length;
            return new[]{One(x),One(y)};
        }
        // The mean of three rolls keeps most people ordinary.
        internal static float Talent(System.Random dice,KinRules rules)
        {
            double roll=(dice.NextDouble()+dice.NextDouble()+dice.NextDouble())/3*100;
            return roll<rules.weakBelow?.5f:roll>rules.strongAbove?1.5f:1;
        }
    }

    public sealed partial class HamletServer
    {
        int worldSeed=1648;
        KinRules Kin=>farm.kin;

        internal void Shape(Relative r,int index,PersonData past)
        {
            var dice=new System.Random(unchecked(worldSeed*31+index*7919));
            var c=r.Nature;
            c.Traits=Character.Roll(dice);
            for(int i=0;i<r.Skills.talent.Length;i++) r.Skills.talent[i]=Character.Talent(dice,Kin);
            if(past==null) return;
            if(Character.Fits(past.traits)) c.Traits=past.traits;
            Array.Copy(past.talents,r.Skills.talent,Math.Min(past.talents.Length,r.Skills.talent.Length));
            if(past.mood<0) return;
            c.Mood=past.mood;
            c.everyday=past.everyday;
            c.deep=past.deep;
            c.day=past.day;
            c.talks=past.talks;
            c.praised=past.praised;
            c.victoryDay=past.victoryDay;
            c.memories.Clear();
            c.memories.AddRange(past.memories);
        }

        internal static void Describe(Relative r,PersonData d)
        {
            var c=r.Nature;
            d.traits=c.Traits;
            d.talents=(float[])r.Skills.talent.Clone();
            d.mood=c.Mood;
            d.everyday=c.everyday;
            d.deep=c.deep;
            d.day=c.day;
            d.talks=c.talks;
            d.praised=c.praised;
            d.victoryDay=c.victoryDay;
            d.memories=c.memories.ToArray();
        }

        // ------------------------------------------------------------ skills
        static Skill SkillOf(SiteKind kind)=>kind==SiteKind.Field?Skill.Farming:kind is SiteKind.Berries or SiteKind.Snare or SiteKind.Hive?Skill.Survival:Skill.Mining;
        public int LevelOf(Relative r,Skill s)=>farm.Level((r?r.Skills:hero).xp[(int)s]);
        public double PracticeOf(Relative r,Skill s)=>(r?r.Skills:hero).xp[(int)s];
        public float TalentOf(Relative r,Skill s)=>(r?r.Skills:hero).talent[(int)s];

        // LOGIC 5.2: time x talent x age x trait. The caller gives the time or the hit.
        internal void Practice(Relative r,Skill s,double xp)
        {
            int now=Learn(r?r.Skills:hero,r?r.Context.Age:16,r && r.Nature.Has("Smart")?Kin.smart:1,s,xp);
            if(now>=0) Herald(r?r.Lot:-1,(r?r.Name:"Ви")+"  •  "+Labels.Name(s)+": рівень "+now);
        }
        internal void Train(Fighter f,Skill s,double xp)
        {
            if(f.Gone) return;
            int now=Learn(f.Skills,16,1,s,xp);
            if(now>=0) Say(f,"Ви  •  "+Labels.Name(s)+": рівень "+now);
        }
        // Returns the new level, or -1 when it has not changed.
        int Learn(Worker w,int age,double gift,Skill s,double xp)
        {
            if(s is Skill.Melee or Skill.Shooting)
            {
                if(w.drillDay!=Days) { w.drillDay=Days; w.drill=0; }
                xp*=Math.Max(0,1-w.drill/Kin.combatDaily);
                w.drill+=xp;
            }
            xp*=w.talent[(int)s]*(age<12?Kin.childLearns:age<16?Kin.teenLearns:1)*gift;
            int before=farm.Level(w.xp[(int)s]);
            w.xp[(int)s]+=xp;
            int now=farm.Level(w.xp[(int)s]);
            if(now==before) return -1;
            SaveSoon();
            return now;
        }

        public double CraftPace=>PaceOf(hero,Here.lot);
        double PaceOf(Worker w,int lot)=>farm.workPace*(1+farm.skillBonus*farm.Level(w.xp[(int)Skill.Crafting]))*StageCraft(lot);
        internal float MeleeDamage(Relative r,float weapon,bool flank)=>hunt.Damage(weapon,LevelOf(r,Skill.Melee),luck(),flank)*(!r?1:r.Nature.Has("Strong")?Kin.strong:r.Nature.Has("Frail")?Kin.frail:1);
        internal float HelpRange(Relative r)=>hunt.helpRange*(r.Nature.Has("Brave")?Kin.brave:r.Nature.Has("Timid")?Kin.timid:1);

        // ------------------------------------------------------------ mood and opinion
        public bool Refuses(Relative r)=>r && r.Nature.Mood<Kin.stopBelow;
        internal float MoodPace(Relative r)=>!r?1:r.Nature.Mood<Kin.stopBelow?0:r.Nature.Mood<Kin.slowBelow?Kin.slow:1;
        public float MoodGoal(Relative r)
        {
            var s=r.State;
            return Mathf.Clamp(50+(s.Satiety-50)*Kin.food+(s.Energy-50)*Kin.rest+(s.Health-50)*Kin.body+(s.SocialNeed-50)*Kin.company+r.Nature.Opinion*Kin.opinion+farm.comfort.mood*Comfort(r.Lot)/100,0,100);
        }

        void KinTick(double elapsed)
        {
            float hours=(float)(elapsed/3600), months=hours/720;
            foreach(var r in family)
            {
                var c=r.Nature;
                c.Mood=Mathf.MoveTowards(c.Mood,MoodGoal(r),Kin.moodPerHour*hours);
                c.everyday=Mathf.MoveTowards(c.everyday,0,Kin.fadePerMonth*months);
                c.deep=Mathf.MoveTowards(c.deep,0,Kin.deepFade*months);
            }
        }

        internal float Feel(Relative r,float change,string what=null)
        {
            var c=r.Nature;
            change*=c.Has("Sociable")?Kin.sociable:c.Has("Solitary")?Kin.solitary:1;
            if(what==null) c.everyday=Mathf.Clamp(c.everyday+change,-100,100);
            else
            {
                c.deep=Mathf.Clamp(c.deep+change,-100,100);
                c.memories.Add(new Memory{what=what,change=change,at=Seconds});
                if(c.memories.Count>Kin.memories) c.memories.RemoveAt(0);
            }
            // A kind word or an insult is felt at once, the rest comes with time.
            c.Mood=Mathf.Clamp(c.Mood+change,0,100);
            return change;
        }

        void Chatted(Relative r,Topic topic)
        {
            var c=r.Nature;
            if(c.day!=Days) { c.day=Days; c.talks=0; }
            if(c.talks>=Kin.talksPerDay) return;
            c.talks++;
            bool earned=topic==Topic.Praise && r.Collected>c.praised;
            if(earned) c.praised=r.Collected;
            Feel(r,earned?Kin.praise:Kin.talk);
        }

        public float GiftValue(Item item)
        {
            if(item==Item.Coin) return Kin.coinGift;
            int at=Array.FindIndex(marketConfig.goods,g=>g.item==item);
            return at<0?0:marketConfig.goods[at].price;
        }

        // The gift is kept or eaten, so it cannot be taken back from the pantry and given again.
        public string Gift(string sender,Relative r,Item item)
        {
            if(!Active || !r || Array.IndexOf(family,r)<0 || (Visiting?sender!=Owner || !Ours(r.Lot) || !Link.Current:sender!=r.Household) || LeaderOf(r) is not {} giver) return "Зараз не вийде";
            if(giver.Helpless || (Visiting?IsFallen(r.transform):r.Plight.Down)) return "Зараз не до подарунків";
            if(r.State.ActivityMode==NPCActivityMode.Sleeping) return r.Name+" спить";
            if(!Present(r,TalkRange)) return "Підійдіть ближче";
            float value=GiftValue(item);
            int n=item==Item.Coin?Kin.coinGift:1;
            if(value<=0 || giver.Bag[item]<n) return "Цього немає в наплічнику";
            if(Visiting) { Link.Current.AskGift(r.id,item); return null; }
            giver.Bag.Take(item,n);
            bool needed=item==Item.Food && r.State.Satiety<needsConfig.Thresholds.SatietyUrgent;
            if(item==Item.Food) Needs.ConsumeFood(r.State);
            float change=value*Kin.giftShare*(needed?Kin.giftInNeed:1);
            // Dear gifts are remembered, small ones are simply pleasant.
            change=Feel(r,change,change>=Kin.praise?"gift:"+item:null);
            r.SpeakUntil=Time.time+2;
            Herald(r.Lot,$"{r.Name} приймає подарунок  •  ставлення +{change:0.#}");
            SaveSoon();
            return null;
        }

        // Called when a beast falls that the hero and a relative fought together.
        void SharedVictory(Prey p)
        {
            if(Time.time>=p.MarkedUntil) return;
            foreach(var r in family)
            {
                if(!r.Defending || r.Quarry!=p || r.Nature.victoryDay==Days) continue;
                r.Nature.victoryDay=Days;
                Feel(r,Kin.victory,p.Breed.ToLowerInvariant());
            }
        }
    }
}
