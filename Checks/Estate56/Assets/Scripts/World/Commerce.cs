using System;
using System.Collections.Generic;
using UnityEngine;

namespace Conclusion.World
{
    // LOGIC P6 and 7.3. The numbers with no mark there are ours.
    [Serializable] public sealed class TradeRules
    {
        [Tooltip("LOGIC P6: game hours between two looks at the demand")] public float analysisHours=6;
        [Tooltip("For how many days of buying he wants to have goods")] public float daysAhead=2;
        [Tooltip("The wanted stock stays between these shares of the usual one")] public float least=.7f, most=1.8f;
        [Tooltip("How far one look can move it, a share of the usual stock")] public float rise=.15f, fall=.05f;
        [Header("The cart to the town, once a day")]
        public int planHour=5;
        [Tooltip("Town prices as a share of the usual price")] public float townBuy=1, townSell=.8f;
        [Tooltip("He fills the shelf up to the first share of the wanted stock and takes away what is above the second")] public float restock=.6f, keep=.8f;
        [Tooltip("The same for what a letter of the army asks him to bring")] public float wished=1.3f;
        [Tooltip("Pieces of goods one way")] public int cart=60;
        public float roadHours=10;
        [Tooltip("Coins for the driver and the oxen")] public int travelCost=12;
        [Tooltip("The road is not safe: the chance to lose half of everything")] public float risk=.06f;
        [Tooltip("He stays at home if the way brings less, coins")] public int minProfit=8;
        [Tooltip("Coins he always keeps to buy from people")] public int reserve=250;
        [Tooltip("What he lives on, coins a day")] public int livelihood=6;
        [Tooltip("Every homestead widens the daily limits by this share")] public float homeShare=.5f;
        [Tooltip("It widens the shelves and the cart by this share, up to so many times. The merchant takes this much more money for every new house [ТЕСТ]")] public float shelfShare=.25f, widest=6;
        public int homeCash=200;
    }

    // The cart on its way. No cart when it has no time to return.
    [Serializable] public sealed class TripData
    {
        public double back=-1;
        public int cash;
        public Amount[] goods={};
    }

    // What the merchant thinks about: what people take, what he lacks, and whether a cart to the town pays.
    public sealed partial class LocalMarket
    {
        // A world from before this had a merchant with this much money.
        const int OldCash=300;
        readonly float[] aim;
        readonly int[] taken;
        double looked=-1;
        int planned=-1;
        TradeRules Trading=>rules.trade;
        public TripData Trip {get; private set;}=new();
        public bool Away=>Trip.back>=0;
        // Homesteads around. More people buy and sell more in a day.
        public int Homes {get; private set;}
        // What he was asked to bring in a letter of the army, -1 is nothing. When a player has written it, the army pays the way and he goes even without a profit.
        public int Wish {get; internal set;}=-1;
        public bool Urged {get; internal set;}
        float Wide=>Mathf.Min(Trading.widest,1+Trading.shelfShare*Homes);
        public int Target(int index)=>Mathf.Max(1,Mathf.RoundToInt(aim[index]*Wide));
        // 0 is an empty shelf, 1 is as much as he wants to have.
        public float Plenty(int index)=>Goods[rules.goods[index].item]/(float)Target(index);
        int Daily(int index)=>Mathf.FloorToInt(rules.goods[index].daily*(1+Trading.homeShare*Homes));

        internal void Settle(int homes)
        {
            if(homes==Homes) return;
            // A new house is a new customer: he brings more money and more of the everyday goods.
            for(int k=Homes;k<homes;k++)
            {
                Cash+=Trading.homeCash; if(1+Trading.shelfShare*k>=Trading.widest) continue;
                foreach(var g in rules.goods) if(g.price<=10) Goods.Add(g.item,Mathf.CeilToInt(g.initial*Trading.shelfShare)); else if(g.price<=70 && k%2==0 && g.initial>0) Goods.Add(g.item,1);
            }
            Homes=homes;
            Revision++;
        }

        // Moves his affairs to this moment. Returns what people hear about it.
        internal string Pass(double now,int today,double hour,Func<double> dice)
        {
            string news=null;
            if(looked<0) looked=now;
            if(planned<0) planned=today;
            // After a long jump of the clock the older quarters say nothing new.
            looked=Math.Max(looked,now-4*Trading.analysisHours*3600);
            while(now-looked>=Trading.analysisHours*3600) { looked+=Trading.analysisHours*3600; Look(); }
            if(Away && now>=Trip.back) news=Return(dice()<Trading.risk);
            if(today>planned && hour>=Trading.planHour && !Away)
            {
                planned=today;
                Cash=Math.Max(0,Cash-Trading.livelihood);
                Depart(now);
                Revision++;
            }
            return news;
        }

        // LOGIC P6. What is bought more gets a bigger place on the shelf and a higher price, what nobody wants gets cheaper.
        void Look()
        {
            for(int i=0;i<aim.Length;i++)
            {
                float usual=rules.goods[i].target;
                float perDay=Math.Max(0,taken[i])*24/Trading.analysisHours/Wide;
                float wish=Mathf.Clamp(usual*.5f+perDay*Trading.daysAhead,usual*Trading.least,usual*Trading.most);
                // An empty shelf tells nothing about what people want.
                if(taken[i]<=0 && Goods[rules.goods[i].item]==0) wish=Mathf.Max(wish,aim[i]);
                aim[i]=Mathf.Clamp(wish,aim[i]-usual*Trading.fall,aim[i]+usual*Trading.rise);
                taken[i]=0;
            }
            Revision++;
        }

        // LOGIC 7.3: profit = revenue - purchaseCost - travelCost - expectedLoss, and he goes only when it is worth the risk.
        internal bool Depart(double now)
        {
            var t=Trading;
            var goods=rules.goods;
            var order=new List<int>();
            for(int i=0;i<goods.Length;i++) order.Add(i);
            // Dear goods leave first, empty shelves are filled first.
            order.Sort((a,b)=>goods[a].price!=goods[b].price?goods[b].price.CompareTo(goods[a].price):a.CompareTo(b));
            var send=new int[goods.Length];
            int room=Mathf.RoundToInt(t.cart*Wide);
            double sale=0;
            foreach(int i in order)
            {
                send[i]=goods[i].item==Item.Horse?0:Mathf.Clamp(Goods[goods[i].item]-Mathf.CeilToInt(aim[i]*Wide*t.keep),0,room);
                room-=send[i];
                sale+=send[i]*goods[i].price*(double)t.townSell;
            }
            order.Sort((a,b)=>(a==Wish)!=(b==Wish)?a==Wish?-1:1:Plenty(a)!=Plenty(b)?Plenty(a).CompareTo(Plenty(b)):a.CompareTo(b));
            var bring=new int[goods.Length];
            room=Mathf.RoundToInt(t.cart*Wide);
            bool urged=Urged && Wish>=0 && Mathf.RoundToInt(aim[Wish]*Wide*t.wished)>Goods[goods[Wish].item];
            int way=urged?0:t.travelCost, purse=Cash-t.reserve-way;
            double cost=0, worth=0;
            foreach(int i in order)
            {
                int have=Goods[goods[i].item], lack=Mathf.RoundToInt(aim[i]*Wide*(i==Wish?t.wished:t.restock))-have;
                double each=goods[i].item==Item.Horse?HorseCart:goods[i].price*(double)t.townBuy;
                if(lack<=0 || room<=0) continue;
                int n=(int)Math.Min(Math.Min(lack,room),Math.Max(0,Math.Floor((purse-cost)/each)));
                if(n<=0) continue;
                var good=goods[i];
                good.target=Target(i);
                double value=good.item==Item.Horse?(HorseCart+HorseShare)*n:Price(good,have+n,0,true,n);
                // What would not even pay for itself stays in the town.
                if(!(urged && i==Wish) && value<=n*each) continue;
                bring[i]=n;
                room-=n;
                cost+=n*each;
                worth+=value;
            }
            int paid=(int)Math.Ceiling(cost);
            if(urged && bring[Wish]==0) { urged=false; way=t.travelCost; }
            double profit=sale+worth-paid-way-t.risk*.5*(sale+worth);
            if(profit<t.minProfit && !urged || Cash<paid+way) return false;
            for(int i=0;i<goods.Length;i++) if(send[i]>0) Goods.Take(goods[i].item,send[i]);
            Cash-=paid+way;
            Trip=new TripData{back=now+t.roadHours*3600,cash=(int)Math.Floor(sale),goods=Array.FindAll(Named(bring),a=>a.n>0)};
            Revision++;
            return true;
        }

        string Return(bool robbed)
        {
            var list=new List<string>();
            foreach(var a in Trip.goods)
            {
                int n=(int)a.n/(robbed?2:1);
                if(n<=0 || !Enum.TryParse<Item>(a.item,out var item)) continue;
                while(n>0 && !Goods.Add(item,n)) n--;
                if(n>0) list.Add($"{Labels.Name(item)} ×{n}");
            }
            Cash+=Trip.cash/(robbed?2:1);
            Trip=new TripData();
            Revision++;
            if(robbed) return "Віз Микити пограбували на дорозі  •  половину втрачено";
            if(list.Count>3) { list.RemoveRange(3,list.Count-3); list.Add("та інше"); }
            return "Віз Микити повернувся з міста"+(list.Count>0?"  •  "+string.Join(", ",list):"");
        }
    }
}
