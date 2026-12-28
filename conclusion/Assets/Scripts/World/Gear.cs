using System;
using UnityEngine;

namespace Conclusion.World
{
    // [ТЕСТ] How long a tool lasts and what it asks for when it is mended.
    [Serializable] public sealed class ToolRules
    {
        [Tooltip("Pieces of wood, stone or ore before an iron tool breaks, and before one of steel does")] public int iron=90, steel=320;
        [Tooltip("With a sickle the harvest goes so many times faster")] public float sickle=1.5f;
        [Tooltip("Metal for one repair at the own forge")] public int metal=1;
        [Tooltip("Below this share of its life the owner is warned")] public float warn=.15f;
        [Tooltip("Steel cuts deeper in a fight too")] public float blow=1.25f;
    }

    // Which tool does what. The best one in the backpack counts, nobody has to look for it in the middle of the work.
    public static class Gear
    {
        static readonly Item[] axes={Item.SteelAxe,Item.Axe}, picks={Item.SteelPick,Item.Pick}, none={};
        // The ones that wear out, in the order in which they are kept.
        public static readonly Item[] Worn={Item.Axe,Item.Pick,Item.SteelAxe,Item.SteelPick};
        public static bool Axe(Item i)=>i is Item.Axe or Item.SteelAxe;
        public static bool Pick(Item i)=>i is Item.Pick or Item.SteelPick;
        // Heavy things on a handle are swung in the same way.
        public static bool Heavy(Item i)=>Axe(i) || Pick(i);
        public static bool Steel(Item i)=>i is Item.SteelAxe or Item.SteelPick;
        public static Item Metal(Item tool)=>Steel(tool)?Item.Steel:Item.Ingot;
        public static string Model(Item i)=>Axe(i)?"Tool_Axe":Pick(i)?"Tool_Pick":null;
        public static Item[] For(SiteKind kind)=>kind switch
        {
            SiteKind.Timber or SiteKind.Oak=>axes,
            SiteKind.Stone or SiteKind.Ore or SiteKind.Coal or SiteKind.Sulfur or SiteKind.Saltpeter or SiteKind.Clay or SiteKind.Vein=>picks,
            _=>none
        };
        public static Item Best(Stock bag,SiteKind kind)
        {
            foreach(var i in For(kind)) if(bag!=null && bag[i]>0) return i;
            return Item.Count;
        }
        // Null when this work can be done with this tool, otherwise what is missing.
        public static string Lacks(SiteKind kind,Item tool)=>kind switch
        {
            SiteKind.Vein when !Pick(tool)=>"Глибоку жилу голіруч не візьмеш  •  потрібне кайло",
            SiteKind.Oak when !Axe(tool)=>"Старий дуб голіруч не зрубати  •  потрібна сокира",
            _=>null
        };
        // An ordinary axe splits an old oak into firewood. Only steel takes the beams out of it whole.
        public static Item Yield(WorldSite s,Item tool)=>s.kind==SiteKind.Oak && tool!=Item.SteelAxe?Item.Wood:s.Product;
    }

    public sealed partial class HamletServer
    {
        ToolRules Tools=>farm.tools;
        // LOGIC 4: bare hands, a plain tool, a better one. What needs no tool goes at the usual pace.
        internal float Grade(SiteKind kind,Item tool)=>Gear.For(kind).Length==0?farm.quality:tool==Item.Count?farm.noTool:Gear.Steel(tool)?farm.improved:farm.basic;
        // The tool in use at this place. Relatives have axes of their own and take what lies in the store of the household.
        internal Item ToolFor(WorldSite s,Fighter f,Relative r=null)
        {
            if(s.kind==SiteKind.Field) return (r?StoreOf(r.Lot):f.Bag)?[Item.Sickle]>0 || !r && StoreOf(LotOf(f))?[Item.Sickle]>0?Item.Sickle:Item.Count;
            if(!r) return Gear.Best(f.Bag,s.kind);
            var best=Gear.Best(StoreOf(r.Lot),s.kind);
            return best==Item.Count && s.kind==SiteKind.Timber?Item.Axe:best;
        }
        public Item ToolFor(WorldSite s)=>ToolFor(s,Hero);
        internal Item Yield(WorldSite s,Fighter f,Relative r=null)=>Gear.Yield(s,ToolFor(s,f,r));
        // What the hero lacks for this place, or null.
        public string Lacks(WorldSite s)=>s?Gear.Lacks(s.kind,ToolFor(s,Hero)):null;

        // One piece less in the life of the tool. A broken one leaves its metal behind.
        void Blunt(Fighter f,SiteKind kind)
        {
            var tool=Gear.Best(f.Bag,kind);
            if(tool==Item.Count) return;
            float before=f.ToolLeft(tool), left=before-1f/Mathf.Max(1,Gear.Steel(tool)?Tools.steel:Tools.iron);
            if(left>1e-4f)
            {
                f.Hone(tool,left);
                if(before>=Tools.warn && left<Tools.warn) Say(f,Labels.Name(tool)+" от-от зламається  •  полагодьте в кузні");
                return;
            }
            f.Hone(tool,1);
            f.Bag.Take(tool,1);
            f.Bag.Add(Gear.Metal(tool),1);
            Say(f,Labels.Name(tool)+(Gear.Axe(tool)?" зламалася":" зламалося")+"  •  лишився метал");
            SaveSoon();
        }

        // At the own forge: a piece of metal and the tool is like new.
        public bool AtForge => StationFor(SiteKind.Forge);
        public bool Dull(Item tool)=>Gear.Heavy(tool) && Bag[tool]>0 && Hero.ToolLeft(tool)<.97f;
        public string Fix(string sender,Item tool)
        {
            if(!Active || sender!=Owner || Helpless) return "Зараз не вийде";
            if(!AtForge) return "Підійдіть до своєї кузні";
            if(!Visiting) return Fix(Hero,Store,tool);
            if(!Link.Current) return "Зараз не вийде";
            Link.Current.AskFix(tool);
            return null;
        }
        string Fix(Fighter f,Stock store,Item tool)
        {
            if(!Gear.Heavy(tool) || f.Bag[tool]==0) return "Такого інструменту немає в наплічнику";
            if(f.ToolLeft(tool)>=.97f) return "Він іще як новий";
            var metal=Gear.Metal(tool);
            if(store==null || !store.Take(metal,Tools.metal)) return "Бракує:  "+Labels.Name(metal).ToLower();
            f.Hone(tool,1);
            SaveSoon();
            Say(f,Labels.Name(tool)+(Gear.Axe(tool)?" знову як нова":" знову як нове"));
            return null;
        }
        internal string ServeFix(Visitor v,Item tool)
        {
            if(v.Fighter.Helpless) return "Ви поранені";
            var forge=OwnBeside(v,s=>s.kind==SiteKind.Forge);
            return forge?Fix(v.Fighter,StoreOf(forge.Lot),tool):"Підійдіть до своєї кузні";
        }
        // The one that will break first, for a smith who asks no questions.
        static Item Dullest(Fighter f)
        {
            var worst=Item.Count;
            foreach(var i in Gear.Worn) if(f.Bag[i]>0 && f.ToolLeft(i)<(worst==Item.Count?.97f:f.ToolLeft(worst))) worst=i;
            return worst;
        }
    }
}
