using UnityEngine;
using static Conclusion.World.Item;

namespace Conclusion.World
{
    public enum Item { Food, Wood, Stone, Ore, Coal, Seeds, Grain, Board, Ingot, Axe, Bow, Arrow,
        Hide, Leather, Armour, Bullet, Powder, Saltpeter, Sulfur, Coin, Sabre, Musket, Count }

    [System.Serializable]
    public struct Recipe
    {
        public Item product, first, second;
        public int count, a, b;
        public float hours;
        public Recipe(Item output,int quantity,float duration,Item input,int amount,Item other=Item.Count,int extra=0)
        {
            product=output; count=quantity; hours=duration;
            first=input; a=amount; second=other; b=extra;
        }
    }

    [CreateAssetMenu(menuName="Conclusion/Farm")]
    public sealed class FarmConfig : ScriptableObject
    {
        public int warehouse=200, bag=20, stack=20, wood=30, seeds=10, arrows=20, coins=50;
        public int seedCost=5, returnMin=5, returnMax=10, yieldPerPlot=30;
        public float sowHours=2, growHours=72, harvestHours=2;
        public float oreRate=1, mineralRate=1, snareRate=.5f;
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
        public FolkRules folk=new();
        public CampRules camp=new();
        public RankRules ranks=new();
        public SideRules sides=new();
        public Recipe[] recipes={
            new Recipe(Food,1,.25f,Grain,2),
            new Recipe(Board,1,.5f,Wood,2),
            new Recipe(Ingot,1,1,Ore,1,Coal,1),
            new Recipe(Axe,1,3,Ingot,2,Board,1),
            new Recipe(Bow,1,3,Board,3,Hide,1),
            new Recipe(Arrow,5,.25f,Wood,1,Ingot,1),
            new Recipe(Bullet,10,.5f,Ingot,1),
            new Recipe(Powder,5,1,Coal,2,Saltpeter,1),
            new Recipe(Leather,1,.5f,Hide,1,Wood,1),
            new Recipe(Armour,1,6,Leather,4),
            new Recipe(Sabre,1,4,Ingot,3,Leather,1)
        };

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
