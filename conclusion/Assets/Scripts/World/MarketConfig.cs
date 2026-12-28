using UnityEngine;
using static Conclusion.World.Item;

namespace Conclusion.World
{
    [System.Serializable]
    public struct Good
    {
        public Item item;
        public int price, target, initial, daily;
        public Good(Item item,int price,int target,int initial,int daily)
        {
            this.item=item;
            this.price=price;
            this.target=target;
            this.initial=initial;
            this.daily=daily;
        }
    }

    [CreateAssetMenu(menuName="Conclusion/Market")]
    public sealed class MarketConfig : ScriptableObject
    {
        // LOGIC P6
        public int cash=1000, slots=200, maxBatch=50;
        public float renewalHours=8;
        public int purchaseXp=1;
        public TradeRules trade=new();
        public Good[] goods={
            new Good(Food,3,14,10,20),new Good(Wood,2,20,12,30),
            new Good(Stone,3,10,5,20),new Good(Ore,8,7,5,12),
            new Good(Coal,4,8,8,16),new Good(Seeds,2,10,9,20),
            new Good(Grain,2,60,20,150),new Good(Board,5,6,3,10),
            new Good(Ingot,14,5,3,8),new Good(Axe,35,3,2,3),
            new Good(Bow,39,3,1,3),new Good(Arrow,4,20,20,35),
            new Good(Hide,20,4,2,8),new Good(Leather,24,4,4,8),
            new Good(Armour,108,2,1,2),new Good(Bullet,2,15,12,30),
            new Good(Powder,6,5,5,10),new Good(Saltpeter,7,6,4,8),new Good(Sulfur,6,6,4,8),
            new Good(Sabre,72,2,1,2),new Good(Musket,180,1,1,1),new Good(Horse,3200,2,3,3),new Good(Rod,12,3,2,4),new Good(Fish,4,12,6,14),
            // Block 43. The big one is bought here for a third of what a court gives.
            new Good(BigFish,28,2,0,2),new Good(FriedFish,6,8,4,10),new Good(Soup,9,6,2,8),new Good(Borscht,10,6,2,8),new Good(Onion,3,16,6,20),
            new Good(Cabbage,4,16,0,20),new Good(Beet,3,16,0,20),new Good(Hops,6,12,0,16),new Good(Hemp,6,12,0,16),new Good(Bandage,9,6,2,8),new Good(Compost,3,8,4,10)
        };
    }
}
