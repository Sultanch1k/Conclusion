using System;

namespace Conclusion.World
{
    public sealed partial class LocalMarket
    {
        readonly MarketConfig rules;
        readonly FarmConfig farm;
        readonly int[] bought, sold;
        int day;
        public Stock Goods {get;}
        public int Cash {get; private set;}
        public int Revision {get; private set;}
        public int Experience {get; private set;}
        public int Skill => farm.Level(Experience);
        // A course of trade adds this to the skill, for the player at this computer.
        public int Bargain {get; internal set;}

        public LocalMarket(MarketConfig rules,FarmConfig farm)
        {
            this.rules=rules;
            this.farm=farm;
            Cash=rules.cash;
            Goods=new Stock(rules.slots,farm.stack);
            bought=new int[rules.goods.Length];
            sold=new int[rules.goods.Length];
            taken=new int[rules.goods.Length];
            aim=Array.ConvertAll(rules.goods,g=>(float)g.target);
            foreach(var g in rules.goods)
                if(!Goods.Add(g.item,g.initial)) throw new ArgumentException("Market capacity");
        }

        Amount[] Named(int[] count)
        {
            var list=new Amount[count.Length];
            for(int i=0;i<count.Length;i++) list[i]=new Amount{item=rules.goods[i].item.ToString(),n=count[i]};
            return list;
        }
        internal MarketData Capture()=>new(){cash=Cash,experience=Experience,day=day,bought=Named(bought),sold=Named(sold),
            goods=Named(Array.ConvertAll(rules.goods,g=>Goods[g.item])),
            era=1,aim=Aims(),taken=Named(Array.ConvertAll(taken,n=>Math.Max(0,n))),looked=looked,planned=planned,homes=Homes,trip=new TripData{back=Trip.back,cash=Trip.cash,goods=Trip.goods}};
        Amount[] Aims()
        {
            var list=new Amount[aim.Length];
            for(int i=0;i<list.Length;i++) list[i]=new Amount{item=rules.goods[i].item.ToString(),n=Math.Round(aim[i],2)};
            return list;
        }
        internal void Restore(MarketData d)
        {
            Cash=d.cash+(d.era<1?Math.Max(0,rules.cash-OldCash):0);
            looked=d.looked;
            planned=d.planned;
            Homes=d.homes;
            Trip=d.trip??new TripData();
            Experience=d.experience;
            day=d.day;
            for(int i=0;i<rules.goods.Length;i++)
            {
                var item=rules.goods[i].item;
                double Of(Amount[] list,double missing)
                {
                    int at=Array.FindIndex(list,a=>a.item==item.ToString());
                    return at<0?missing:list[at].n;
                }
                int n=(int)Of(d.goods,rules.goods[i].initial);
                Goods.Take(item,Goods[item]);
                while(n>0 && !Goods.Add(item,n)) n--;
                bought[i]=(int)Of(d.bought,0);
                sold[i]=(int)Of(d.sold,0);
                taken[i]=(int)Of(d.taken,0);
                aim[i]=(float)Of(d.aim,rules.goods[i].target);
            }
            Revision++;
        }

        // Goods brought for the village fill the stall as far as they fit.
        internal void Receive(Item item,int n)
        {
            while(n>0 && !Goods.Add(item,n)) n--;
            Revision++;
        }

        public int Remaining(int index,bool buy) => Daily(index)-(buy?bought:sold)[index];

        internal void NewDay(int currentDay)
        {
            if(currentDay<=day) return;
            day=currentDay;
            Array.Clear(bought,0,bought.Length);
            Array.Clear(sold,0,sold.Length);
            Revision++;
        }

        public const int HorseLeast=3000, HorseCart=200, HorseShare=100;
        // LOGIC §7. Purchase uses pre-stock, sale uses post-stock, one unit at a time.
        public static int Price(Good good,int merchantStock,int skill,bool buy,int quantity)
        {
            if(quantity<1 || merchantStock<0 || (buy && merchantStock<quantity)) return 0;
            int total=0;
            decimal spread=buy?1.15m-.02m*skill:.85m+.02m*skill;
            for(int i=0;i<quantity;i++)
            {
                int s=buy?merchantStock-i:merchantStock+i+1;
                decimal multiplier=(decimal)Math.Clamp(Math.Sqrt((good.target+1d)/(s+1d)),.5,2);
                decimal value=good.price*multiplier*spread;
                int price=(int)(buy?decimal.Ceiling(value):decimal.Floor(value));
                // The owner's word: nobody gets a horse for less.
                if(buy && good.item==Item.Horse) price=Math.Max(price,HorseLeast);
                if(price<=0) return 0;
                total=checked(total+price);
            }
            return total;
        }

        // A guest has a trading practice of his own, the goods and the money of the merchant are the same for all.
        int SkillOf(int[] own)=>own==null?Skill+Bargain:farm.Level(own[0])+own[1];
        internal void Practise(int by) { int was=Skill; Experience+=by; if(Skill!=was) Revision++; }
        // What anybody without practice pays here for one piece, 0 when there is none.
        internal int Asks(Item item)
        {
            int at=Array.FindIndex(rules.goods,g=>g.item==item);
            if(at<0 || Goods[item]<1) return 0;
            var good=rules.goods[at];
            good.target=Target(at);
            return Price(good,Goods[item],0,true,1);
        }
        internal void Stamp(int revision)=>Revision=revision;
        internal void Stir()=>Revision++;
        public int Quote(int index,bool buy,int quantity,int[] own=null)
        {
            if((uint)index>=rules.goods.Length || quantity<1 || quantity>rules.maxBatch ||
                quantity>Remaining(index,buy)) return 0;
            var good=rules.goods[index];
            good.target=Target(index);
            return Price(good,Goods[good.item],SkillOf(own),buy,quantity);
        }

        // Commit the three inventories only after all debits, slot checks and credits succeed.
        internal string Exchange(Stock bag,Stock cargo,int index,bool buy,int qty,int revision,int[] own=null,int tax=0)
        {
            if(revision!=Revision) return "Ціни змінились. Перевірте суму";
            int amount=Quote(index,buy,qty,own);
            if(amount==0) return "Недостатній запас або денний ліміт";
            Item item=rules.goods[index].item;
            var wallet=bag.Copy();
            var load=cargo==bag?wallet:cargo.Copy();
            var stall=Goods.Copy();
            if(buy)
            {
                if(!wallet.Take(Item.Coin,amount+tax)) return "Бракує монет у наплічнику";
                if(!stall.MoveTo(load,item,qty)) return "Бракує місця";
            }
            else
            {
                if(Cash<amount) return "У купця бракує монет";
                if(load[item]<qty) return "У вас замало товару";
                if(!load.MoveTo(stall,item,qty)) return "Склад купця повний";
                if(!wallet.Add(Item.Coin,amount)) return "Немає місця для монет";
            }
            bag.Commit(wallet);
            if(cargo!=bag) cargo.Commit(load);
            Goods.Commit(stall);
            // The horses belong to a breeder far away: Mykyta keeps only his share, the rest leaves the world.
            Cash+=!buy?-amount:item==Item.Horse?HorseShare*qty:amount;
            (buy?bought:sold)[index]+=qty;
            taken[index]+=buy?qty:-qty;
            if(own==null) Experience+=rules.purchaseXp*qty; else own[0]+=rules.purchaseXp*qty;
            Revision++;
            return null;
        }
    }
}
