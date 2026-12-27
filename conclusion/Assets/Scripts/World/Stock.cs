using System;
using static Conclusion.World.Item;

namespace Conclusion.World
{
    public sealed class Stock
    {
        readonly int[] items=new int[(int)Count];
        readonly int limit;
        public int Capacity { get; private set; }
        public int this[Item i] => (uint)i<items.Length ? items[(int)i] : 0;
        public int Used { get; private set; }

        public Stock(int size,int stack)
        {
            if(size<=0 || stack<=0) throw new ArgumentOutOfRangeException();
            Capacity=size;
            limit=stack;
        }
        internal void Grow(int slots) => Capacity=Math.Max(1,Capacity+slots);
        int Slots(Item i,int n) => i is Axe or Bow or Armour or Sabre or Musket ? n : n==0?0:1+(n-1)/limit;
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
            var copy=new Stock(Capacity,limit);
            copy.Commit(this);
            return copy;
        }

        internal void Commit(Stock other)
        {
            Array.Copy(other.items,items,items.Length);
            Used=other.Used;
        }

        public bool CanMake(Recipe r) => this[r.first]>=r.a && this[r.second]>=r.b &&
            (r.product!=Powder || this[Sulfur]>0);

        internal bool Spend(Recipe r)
        {
            if(!CanMake(r)) return false;
            Take(r.first,r.a);
            if(r.b>0) Take(r.second,r.b);
            if(r.product==Powder) Take(Sulfur,1);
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
        internal bool Start(Stock stock,Recipe r,double now,float pace=1)
        {
            if(Busy || !stock.Spend(r)) return false;
            Current=r;
            Started=now;
            Finish=now+r.hours*3600/pace;
            Busy=true;
            return true;
        }
        internal void Restore(Recipe r,double started,double finish)
        {
            Current=r;
            Started=started;
            Finish=finish;
            Busy=true;
        }
        internal void Clear() => Busy=false;
        internal bool Tick(Stock stock,double now)
        {
            if(!Busy || now<Finish || !stock.Add(Current.product,Current.count)) return false;
            Busy=false;
            return true;
        }
    }
}
