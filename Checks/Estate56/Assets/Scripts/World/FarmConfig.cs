using System.Collections.Generic;
using UnityEngine;
using static Conclusion.World.Item;

namespace Conclusion.World
{
    public enum Item { Food, Wood, Stone, Ore, Coal, Seeds, Grain, Board, Ingot, Axe, Bow, Arrow,
        Hide, Leather, Armour, Bullet, Powder, Saltpeter, Sulfur, Coin, Sabre, Musket,
        Clay, Lime, Brick, Steel, Nails, Oak, Glass, Pick, Saw, Sickle, SteelAxe, SteelPick,
        Comb, Mead, Beer, Candle, Horse, Rod, Fish,
        Crumbs, BigFish, FriedFish, Soup, Borscht, Onion, Cabbage, Beet, Hops, Hemp, Bandage, Compost, Count }

    [System.Serializable] public struct Price { public Item item; public int n; public Price(Item item,int n) { this.item=item; this.n=n; } }

    [System.Serializable]
    public struct Recipe
    {
        public Item product, first, second;
        public int count, a, b;
        public float hours;
        [Tooltip("Where it is made")] public SiteKind station;
        [Tooltip("The level of the craft it asks for")] public int level;
        public Recipe(Item output,int quantity,float duration,Item input,int amount,Item other=Item.Count,int extra=0,SiteKind at=SiteKind.Bench,int skill=0)
        {
            product=output; count=quantity; hours=duration;
            first=input; a=amount; second=other; b=extra;
            station=at; level=skill;
        }
    }

    [CreateAssetMenu(menuName="Conclusion/Farm")]
    public sealed class FarmConfig : ScriptableObject
    {
        public int warehouse=200, bag=20, stack=20, wood=30, seeds=10, arrows=20, coins=50;
        public int seedCost=5, returnMin=5, returnMax=10, yieldPerPlot=30;
        [Tooltip("With so much corn in the chest relatives do not sow of their own accord")] public int plenty=120;
        [Tooltip("How much faster than on foot")] public float ride=1.8f;
        public float sowHours=2, growHours=72, harvestHours=2;
        public float oreRate=1, mineralRate=1, snareRate=.5f, clayRate=3;
        [Tooltip("How much more a vein deep in the ground gives, and how hard an old oak is")] public float veinShare=2.5f, oakShare=.5f;
        [Tooltip("How many times longer a deep vein takes to open again than a place in the open")] public float veinRest=4;
        public float skillBonus=.08f, noTool=.5f, basic=.8f, quality=1, improved=1.2f;
        public float child=.5f, teen=.8f, low=.7f, critical=.3f, lowAt=30, criticalAt=10;
        public float xpPerHour=1;
        public int[] levels={20,60,150,300,600};
        [Tooltip("Labour, practice and crafting run this many times faster than the calendar. 1 keeps the LOGIC.md hours.")]
        public float workPace=1;
        [Tooltip("Labour of relatives next to the pace of the player")]
        public float helperPace=1;
        [Tooltip("How fast a player gathers with his own hands next to the labour above. Does not grow when the calendar runs")]
        public float handPace=.4f;
        [Tooltip("Relatives find other useful work while the ordered one has nothing left")]
        public bool helpersAdapt=true;
        [Tooltip("Metres around the pantry for walks in free time")]
        public float strollRadius=10;
        public float normal=1, fast=10, faster=30, wait=100, overload=.7f;
        public float followGap=2, patrolRadius=3, commandRange=80;
        public QuestRules quests=new();
        public KinRules kin=new();
        public BuildRules build=new();
        public CourseRules courses=new();
        public HouseholdRules home=new();
        public ComfortRules comfort=new();
        public RealtyRules realty=new();
        public FolkRules folk=new();
        public CampRules camp=new();
        public RankRules ranks=new();
        public SideRules sides=new();
        public ToolRules tools=new();
        public LadderRules ladder=new();
        public VenueRules venues=new();
        public WarRules war=new();
        public RealmRules realm=new();
        public NightRules nights=new();
        public TaxRules taxes=new();
        public AngleRules angling=new();
        [System.NonSerialized] public GardenRules garden=new();
        [System.NonSerialized] public PowerRules powers=new();
        [System.NonSerialized] public LairRules lairs=new();
        [System.NonSerialized] public FirmRules firms=new();
        [System.NonSerialized] public HorseRules horses=new();
        [System.NonSerialized] public GameRules games=new();
        [System.NonSerialized] public RoadRules road=new();
        // Combs in a full hive.
        [System.NonSerialized] public int hive=8;
        // Not in the assets: the numbers are here and nowhere else. New ones go to the end, a letter names a recipe by its place.
        public Recipe[] recipes={
            new(Food,1,.25f,Grain,2,at:SiteKind.Oven),
            new(Board,1,.5f,Wood,2),
            new(Ingot,1,1,Ore,1,Coal,1,SiteKind.Forge),
            new(Axe,1,3,Ingot,2,Board,1,SiteKind.Forge),
            new(Bow,1,3,Board,3,Hide,1),
            new(Arrow,5,.25f,Wood,1,Ingot,1),
            new(Bullet,10,.5f,Ingot,1,at:SiteKind.Forge),
            new(Powder,5,1,Coal,2,Saltpeter,1),
            new(Leather,1,.5f,Hide,1,Wood,1),
            new(Armour,1,6,Leather,4),
            new(Sabre,1,4,Ingot,3,Leather,1,SiteKind.Forge),
            // Block 33. A saw gives more boards from the same trunk, a kiln turns clay, stone and wood into something better.
            new(Board,3,.5f,Wood,4,at:SiteKind.Trestle),
            new(Nails,10,.5f,Ingot,1,at:SiteKind.Forge),
            new(Pick,1,3,Ingot,2,Board,1,SiteKind.Forge),
            new(Saw,1,3,Ingot,2,Board,1,SiteKind.Forge),
            new(Sickle,1,2,Ingot,1,Board,1,SiteKind.Forge),
            new(Steel,1,2,Ingot,2,Coal,2,SiteKind.Forge,1),
            new(SteelAxe,1,5,Steel,2,Board,1,SiteKind.Forge,2),
            new(SteelPick,1,5,Steel,2,Board,1,SiteKind.Forge,2),
            new(Brick,4,1,Clay,4,Wood,1,SiteKind.Kiln),
            new(Lime,2,1,Stone,3,Wood,1,SiteKind.Kiln),
            new(Coal,3,1.5f,Wood,4,at:SiteKind.Kiln),
            // Block 34. What a shop and a tavern live on.
            new(Beer,4,1,Grain,4,Wood,1,SiteKind.Brew),
            new(Mead,3,1.5f,Comb,2,Wood,1,SiteKind.Brew),
            new(Item.Candle,4,.5f,Comb,1),
            // [ТЕСТ] By hand, anywhere and without a workshop: slower and more wood, but nobody is ever stuck.
            new(Board,1,2,Wood,3,at:SiteKind.Hands),
            new(Arrow,3,2,Wood,1,Stone,1,SiteKind.Hands),
            new(Bow,1,6,Wood,8,Hide,2,SiteKind.Hands),
            // Block 40. The rod is made on the bank, the fish goes into the oven with a little flour.
            new(Item.Rod,1,1.5f,Wood,3,at:SiteKind.Hands),
            // Block 43. This one was bread out of fish and pleased nobody: now it is fried, and there is a kitchen for the rest.
            new(Item.FriedFish,2,.5f,Item.Fish,2,Wood,1,SiteKind.Oven),
            new(Item.Soup,2,1,Item.Fish,3,Item.Onion,1,SiteKind.Oven),
            new(Item.Borscht,2,1,Item.Beet,2,Item.Cabbage,1,SiteKind.Oven),
            new(Item.FriedFish,8,1,Item.BigFish,1,Wood,1,SiteKind.Oven),
            new(Item.Crumbs,6,.15f,Food,1,at:SiteKind.Hands),
            new(Item.Compost,2,1,Grain,6,at:SiteKind.Hands),
            new(Item.Bandage,2,.5f,Item.Hemp,2,at:SiteKind.Hands),
            new(Beer,8,1,Grain,4,Item.Hops,2,SiteKind.Brew)
        };
        // An asset keeps the number that meant "nothing" on the day it was saved. What costs nothing is nothing, whatever the list has grown to.
        void OnEnable()
        {
            for(int i=0;i<recipes.Length;i++) if(recipes[i].b<=0) recipes[i].second=Item.Count;
            foreach(var b in build.list) if(b.b<=0) b.second=Item.Count;
        }
        public static IEnumerable<Price> CostOf(Recipe r)
        {
            if(r.a>0) yield return new Price(r.first,r.a);
            if(r.b>0) yield return new Price(r.second,r.b);
            if(r.product==Powder) yield return new Price(Sulfur,1);
        }

        public int Level(double xp)
        {
            int n=0;
            while(n<levels.Length && xp>=levels[n]) n++;
            return n;
        }

        public double Modifier(int age,int level,NPCNeedsState needs,float tool)
        {
            float min=needs==null?100:Mathf.Min(Mathf.Min(needs.Satiety,needs.Energy),Mathf.Min(needs.Health,needs.SocialNeed));
            return (1+skillBonus*level)*(age<12?child:age<16?teen:1)*
                (min<criticalAt?critical:min<=lowAt?low:1)*tool;
        }
    }
}
