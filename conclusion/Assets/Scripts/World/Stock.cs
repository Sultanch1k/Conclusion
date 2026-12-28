using System;
using System.Collections.Generic;
using static Conclusion.World.Item;

namespace Conclusion.World
{
    public sealed class Stock
    {
        readonly int[] items=new int[(int)Count];
        readonly int limit;
        // What a person has with him: coins go into the purse, the first of every tool to the belt, the first stack of shots to the quiver.
        readonly bool worn;
        public int Capacity { get; private set; }
        public int this[Item i] => (uint)i<items.Length ? items[(int)i] : 0;
        public int Used { get; private set; }

        public Stock(int size,int stack,bool worn=false)
        {
            if(size<=0 || stack<=0) throw new ArgumentOutOfRangeException();
            Capacity=size;
            limit=stack;
            this.worn=worn;
        }
        internal void Grow(int slots) => Capacity=Math.Max(1,Capacity+slots);
        public static bool Tool(Item i) => i is Axe or Bow or Armour or Sabre or Musket or Pick or Saw or Sickle or SteelAxe or SteelPick;
        public static bool Shot(Item i) => i is Arrow or Bullet or Powder;
        // How many of these lie in the slots. The rest has a place of its own.
        public int Loose(Item i) => !worn?this[i]:Loose(i,this[i]);
        int Loose(Item i,int n) => !worn?n:i==Coin?0:Tool(i)?Math.Max(0,n-1):Shot(i)?Math.Max(0,n-limit):n;
        int Slots(Item i,int n)
        {
            n=Loose(i,n);
            return Tool(i)?n:n==0?0:i==Coin?1:1+(n-1)/limit;
        }
        public bool Fits(Item i,int n) => (uint)i<items.Length && n>=0 && this[i]<=int.MaxValue-n &&
            (long)Used+Slots(i,this[i]+n)-Slots(i,this[i])<=Capacity;

        internal bool Add(Item i,int n)
        {
            if(!Fits(i,n)) return false;
            Change(i,n);
            return true;
        }

        void Change(Item i,int delta)
        {
            Used+=Slots(i,this[i]+delta)-Slots(i,this[i]);
            items[(int)i]+=delta;
        }

        internal bool Take(Item i,int n)
        {
            if(n<=0 || this[i]<n) return false;
            Change(i,-n);
            return true;
        }

        internal bool MoveTo(Stock other,Item i,int n)
        {
            if(other==null || other==this || !other.Fits(i,n) || !Take(i,n)) return false;
            return other.Add(i,n);
        }

        internal Stock Copy()
        {
            var copy=new Stock(Capacity,limit,worn);
            copy.Commit(this);
            return copy;
        }

        internal void Commit(Stock other)
        {
            Array.Copy(other.items,items,items.Length);
            Used=other.Used;
        }

        public bool CanMake(Recipe r) => Has(FarmConfig.CostOf(r));
        internal bool Spend(Recipe r) => Pay(FarmConfig.CostOf(r));
        public bool Has(IEnumerable<Price> cost) { foreach(var p in cost) if(this[p.item]<p.n) return false; return true; }
        internal bool Pay(IEnumerable<Price> cost)
        {
            if(!Has(cost)) return false;
            foreach(var p in cost) if(p.n>0) Take(p.item,p.n);
            return true;
        }
        internal bool StoreHarvest(int grain,int seed)
        {
            if(!Add(Grain,grain)) return false;
            if(Add(Seeds,seed)) return true;
            Take(Grain,grain);
            return false;
        }
    }

    public sealed class Workshop
    {
        public Recipe Current { get; private set; }
        public double Finish { get; private set; }
        public double Started { get; private set; }
        public bool Busy { get; private set; }
        // Pieces that are still to be made, with the one in work. Every piece is paid for when it is begun.
        public int Left { get; private set; }
        // Pieces of this order that are ready, and how many of them came with the last tick.
        internal int Total, Made;
        // The order has ended early because there was nothing left to make it from.
        internal bool Dry;
        bool waited;
        internal bool Start(Stock stock,Recipe r,double now,float pace=1,int n=1)
        {
            if(Busy || !stock.Spend(r)) return false;
            Current=r;
            Started=now;
            Finish=now+r.hours*3600/pace;
            Left=Math.Max(1,n);
            Total=0;
            waited=Dry=false;
            Busy=true;
            return true;
        }
        internal void Restore(Recipe r,double started,double finish,int left=1)
        {
            Left=Math.Max(1,left);
            Current=r;
            Started=started;
            Finish=finish;
            Busy=true;
        }
        internal void Clear() { Busy=false; Left=0; }
        // The piece in work is finished, no new one is begun.
        internal void LastOne() => Left=Math.Min(Left,1);
        internal bool Tick(Stock stock,double now)
        {
            Made=0;
            while(Busy && now>=Finish)
            {
                if(!stock.Add(Current.product,Current.count)) { waited=true; break; }
                Made++;
                Total++;
                Left--;
                double span=Finish-Started;
                if(Left>0 && stock.Spend(Current))
                {
                    // The clock may have run far ahead. Time lost on a full chest is not given back.
                    Started=waited?now:Finish;
                    Finish=Started+span;
                    waited=false;
                    continue;
                }
                Dry=Left>0;
                Left=0;
                Busy=false;
            }
            return Made>0;
        }
    }
}
