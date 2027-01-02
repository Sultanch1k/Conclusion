using System;
using UnityEngine;

namespace Conclusion.World
{
    // The changing state of the world, separate from the configs. Items and places go by name,
    // so a new item in the middle of a list does not spoil older files.
    [Serializable]
    public sealed class SaveData
    {
        public const int Current=1;
        public int saveVersion;
        public string worldId, timestamp;
        public int seed;
        public double seconds;
        public float pace;
        public HeroData hero=new();
        public Amount[] bag={}, store={};
        public MarketData market=new();
        public CraftData craft=new();
        public PlotData[] plots={};
        public SiteData[] sites={};
        public PersonData[] family={};
        public AnimalData[] animals={};
        // Added later in version 1. A negative reputation means the file has none of this.
        public Quest[] quests={};
        public Asked[] asked={};
        public float reputation=-1;
        public int questsDone;
        public double nextEvent;
        public int built;
        public BuildData[] buildings={};
        public CraftData[] crafts={};
        public RaidData raid=new();
        public StudyData study=new();
        // Other players who have been here.
        public GuestData[] guests={};
        public PackData[] packs={};
        // The last night whose blue fires were lit.
        public int kindled;
        // Homesteads of the players on the free lots.
        public EstateData[] estates={};
        // The first furniture is given once, older worlds get it too.
        public bool furnished;
        // The number of the lot where the host lives plus one. Zero is the old yard, as in older files.
        public int home;
        // What the old yard has reached, see LadderRules.
        public string[] rungs={};
        // The settlement by the well. No homes means the file is older than it.
        public FolkData folk=new();
        // Shops, taverns and schools of the players.
        public VenueData[] venues={};
        // The posts on the roads and the campaign that is called.
        public WarData war=new();
        // The heaviest fish of every player.
        public CatchData[] catches={};
        public TrophyData[] trophies={}; public int legendOver=-1;
        // Communities of the players and what they have agreed on with the rulers.
        public RealmData[] realms={};
        public StateData[] states={};
        // Who owns and rents what. Empty in a world without the market.
        public RealtyData realty=new();

        // Null when the file can be used. Checked in full before anything in the world changes.
        public string Problem()
        {
            if(saveVersion<1 || string.IsNullOrEmpty(worldId)) return "Файл пошкоджено";
            if(saveVersion>Current) return "Збереження зроблено новішою версією гри";
            bool ok=Good(seconds) && seconds>=0 && Good(pace) && hero!=null && market!=null && craft!=null &&
                bag!=null && store!=null && plots!=null && sites!=null && family!=null && animals!=null && quests!=null && asked!=null && buildings!=null && crafts!=null && guests!=null && packs!=null && estates!=null && folk!=null && venues!=null;
            if(!ok) return "Файл пошкоджено";
            ok=Near(hero.at) && Good(hero.turn) && Good(hero.yaw) && Good(hero.pitch) && Share(hero.health) && Share(hero.satiety) && Good(hero.downFor) && Good(hero.load) && hero.armour>0 && hero.armour<=1 && Worth(hero.fresh,hero.freshGain,hero.full) && Worth(hero.keen,0,0) && hero.side<=(byte)Side.Khan && home>=0 && Fine(folk) && Fine(hero.skills) &&
                Fine(bag) && Fine(store) && Fine(market.goods) && Fine(market.bought) && Fine(market.sold) && Fine(market.aim) && Fine(market.taken) && Good(market.looked) && market.homes>=0 && market.trip!=null && Good(market.trip.back) && market.trip.cash>=0 && Fine(market.trip.goods) && market.cash>=0 && market.experience>=0 &&
                Good(craft.started) && Good(craft.finish) &&
                Array.TrueForAll(plots,p=>(uint)p.stage<=(uint)Phase.Harvesting && Good(p.ripeAt) && Good(p.labour) && p.labour>=0 && Good(p.remainder) && p.remainder>=0 && p.seedYield>=0) &&
                Array.TrueForAll(sites,s=>s.units>=0 && s.full>=0 && Good(s.restoreAt)) &&
                Array.TrueForAll(family,f=>Near(f.at) && Good(f.turn) && Share(f.satiety) && Share(f.energy) && Share(f.health) && Share(f.social) && Good(f.lastTalk) && Near(f.post) && Fine(f.skills) && Fine(f) && Good(f.learnLeft) && f.learnLeft>=0 && f.estate>=0 && f.look>=0) &&
                Array.TrueForAll(buildings,b=>!string.IsNullOrEmpty(b.id) && Near(b.at) && Good(b.turn) && Good(b.started) && Good(b.done) && Good(b.strength) && b.estate>=0 && b.level>=0 && Good(b.upFrom) && Good(b.upTo) && (b.owed==null || Fine(b.owed))) &&
                Array.TrueForAll(estates,e=>e!=null && e.lot>=-1 && e.fields!=null && e.owner!=null && e.name!=null && e.rungs!=null && Fine(e.store) && Fine(e.raid)) && rungs!=null && Whole(hero.tools) &&
                Array.TrueForAll(guests,g=>g!=null && !string.IsNullOrEmpty(g.id) && Whole(g.tools) && Near(g.at) && Fine(g.bag) && Fine(g.skills) && g.trade>=0 && Good(g.health) && g.health<=100 && Share(g.satiety) && Good(g.reputation) && g.reputation<=100 && g.quests!=null && Array.TrueForAll(g.quests,q=>q!=null && q.Good()) && g.armour>0 && g.armour<=1 && g.load>=0 && g.load<=1 && Worth(g.fresh,g.freshGain,g.full) && Worth(g.keen,0,0) && g.side<=(byte)Side.Khan && Fine(g.regards) && g.study!=null && g.study.Good()) &&
                Array.TrueForAll(packs,p=>p!=null && !string.IsNullOrEmpty(p.id) && p.owner!=null && Near(p.at) && Fine(p.goods) && Good(p.until) && p.wear>0 && p.wear<=1) &&
                Array.TrueForAll(venues,v=>v!=null && v.Good()) && war!=null && war.Good() && HamletServer.Fine(realms) && HamletServer.Fine(states) &&
                Array.TrueForAll(crafts,c=>c!=null && Good(c.started) && Good(c.finish) && c.left>=0 && Fine(c.tray)) && built>=0 &&
                Array.TrueForAll(quests,q=>q!=null && q.Good()) && study!=null && study.Good() && Fine(raid) && Good(reputation) && reputation<=100 && Good(nextEvent) &&
                Array.TrueForAll(animals,a=>Near(a.at) && Good(a.turn) && Good(a.health) && a.health>=0 && a.loot>=0 && a.more>=0 && a.arrows>=0 && Good(a.goneAt));
            if(ok && realty is {market:true} && !realty.Sound()) return "Земельну книгу пошкоджено";
            return ok?null:"Файл пошкоджено";
        }

        static bool Whole(float[] left)=>left!=null && Array.TrueForAll(left,v=>v>0 && v<=1);
        static bool Good(double v)=>!double.IsNaN(v) && !double.IsInfinity(v);
        static bool Worth(float fresh,float gain,float full)=>fresh>=0 && fresh<=7200 && gain>=0 && gain<=1 && full>=0 && full<=7200;
        internal static bool Fine(FolkData d)=>d!=null && d.homes!=null && (d.powers==null || d.powers.Fine()) && (d.lairs==null || d.lairs.Fine()) && Array.TrueForAll(d.homes,h=>h!=null && h.id!=null && Fine(h.stock) && Fine(h.sold)) && Fine(d.regards) && HamletServer.Fine(d.ranks);
        static bool Fine(Regard[] list)=>list!=null && Array.TrueForAll(list,r=>r!=null && r.home!=null && Share(r.opinion) && Good(r.deals) && r.deals>=0 && Good(r.goods) && r.goods>=0 && r.served>=0 && r.done>=0 && r.terms>=0 && r.scandals>=0 && r.owed>=0);
        static bool Share(float v)=>v>=0 && v<=100;
        static bool Near(Vector3 p)=>Good(p.x) && Good(p.y) && Good(p.z) && (Mathf.Abs(p.x)<=1040 && Mathf.Abs(p.z)<=1040 || Lands.RoomAt(p)>=0 && p.x<4000 && p.z<4000) && Mathf.Abs(p.y)<1000;
        static bool Fine(Amount[] list)=>list!=null && Array.TrueForAll(list,a=>Good(a.n) && a.n>=0 && a.n<1e6);
        static bool Fine(RaidData r)=>r!=null && Good(r.at) && r.quiet>=0 && r.seen>=0;
        static bool Fine(PersonData p)=>p.traits!=null && p.talents!=null && Array.TrueForAll(p.talents,t=>t>=.5f && t<=1.5f) && Good(p.mood) && p.mood<=100 &&
            Math.Abs(p.everyday)<=100 && Math.Abs(p.deep)<=100 && p.memories!=null && Array.TrueForAll(p.memories,m=>m.what!=null && Good(m.change) && Good(m.at));
        static bool Fine(SkillData s)=>s!=null && s.crafting>=0 && s.trade>=0 && Good(s.trade) && Good(s.crafting) && s.melee>=0 && Good(s.melee) && s.drill>=0 && Good(s.drill) && s.farming>=0 && Good(s.farming) && s.mining>=0 && Good(s.mining) &&
            s.survival>=0 && Good(s.survival) && s.shooting>=0 && Good(s.shooting) && Fine(s.unfinished);
    }

    [Serializable] public struct Amount { public string item; public double n; }
    [Serializable] public sealed class SkillData { public double farming, mining, survival, shooting, crafting, melee, trade, drill; public int drillDay=-1; public Amount[] unfinished={}; }
    [Serializable] public sealed class HeroData
    {
        public Vector3 at;
        public float turn, yaw, pitch, health, downFor;
        public bool downed, gathered, traded, sold, hunted;
        public string hand;
        // Added later in version 1.
        public bool worn;
        public float load=1, armour=1;
        public SkillData skills=new();
        // Real seconds of rest and of a good dinner that are left.
        public float fresh, freshGain, full, keen, satiety=80;
        // Whose subject he is, see Side. Older files know only the first one.
        public byte side;
        // What is left of the tools, see Gear.Worn. Empty: all of them are new.
        public float[] tools={};
        public StableData stable=new();
    }
    [Serializable] public sealed class MarketData { public int cash, experience, day; public Amount[] goods={}, bought={}, sold={};
        // Demand and the cart, added later in version 1. Era 0 is a merchant from before that.
        public int era, planned=-1, homes;
        public double looked=-1;
        public Amount[] aim={}, taken={};
        public TripData trip=new();
    }
    [Serializable] public sealed class CraftData { public string place, product; public double started, finish; public int left=1; public bool paid; public Amount[] tray={}; }
    [Serializable] public struct PlotData { public string id; public int stage, seedYield, crop, last, plan; public bool fed; public double ripeAt, labour, remainder; }
    [Serializable] public struct BuildData
    {
        public string id, kind;
        public Vector3 at;
        public float turn, strength;
        public double started, done;
        public bool ready;
        // The number of the lot plus one. Zero is the old yard, as in older files.
        public int estate;
        // How many times it has been made better and the work on the next step.
        public int level;
        public double upFrom, upTo;
        // Only marked so far, and what has not been brought yet for it or for its next step.
        public bool planned;
        public Amount[] owed;
    }
    [Serializable] public struct SiteData { public string id; public int units, full; public double restoreAt; }
    [Serializable] public sealed class PersonData
    {
        public string id, job, order;
        public Vector3 at, post;
        public float turn, satiety, energy, health, social;
        public double lastTalk;
        public int collected;
        public bool asleep;
        public SkillData skills=new();
        // Character, added later in version 1. A negative mood means the file has none of this.
        public string[] traits={};
        public float[] talents={};
        public float mood=-1, everyday, deep;
        public int day=-1, talks, praised, victoryDay=-1;
        public Memory[] memories={};
        // The families of the players, added later. The number of the lot plus one, zero is the old yard.
        public int estate, look;
        public string called="";
        public bool woman;
        // The book that is being read and the work before it, added later.
        public string learns="", before="";
        public double learnLeft;
        public int learnTo;
    }
    [Serializable] public struct AnimalData { public string id; public Vector3 at; public float turn, health; public int loot, more, arrows; public bool dead, gone; public double goneAt; }
}

