using UnityEngine;

namespace Conclusion.World
{
    public sealed partial class HamletServer
    {
        public MarketConfig marketConfig;
        public WorldSite trader;
        public LocalMarket Market {get; private set;}
        public int Days => (int)((Seconds+8*3600)/86400);
        public bool AtMarket => trader && trader.isActiveAndEnabled &&
            Vector3.Distance(player.transform.position,trader.access.position)<interactionRange &&
            Nearby()==trader.transform;
        public bool HasTraded {get; private set;}
        public bool HasGathered {get; private set;}
        public bool HasSold {get; private set;}

        public string Trade(string sender,int index,bool buy,int quantity,int revision)
        {
            if(Helpless) return "Ви поранені";
            if(Visiting && AtMarket && Link.Current) { Link.Current.AskTrade(index,buy,quantity,revision); return null; }
            if(!IsServer || sender!=Owner || !AtMarket) return "Підійдіть до прилавка";
            if((uint)index<(uint)marketConfig.goods.Length && marketConfig.goods[index].item==Item.Horse) return "Кіньми торгують на поштових станціях";
            int sum=Market.Quote(index,buy,quantity);
            int tax=buy?TaxOn(sum,WellState):0;
            string error=Market.Exchange(Bag,Bag,index,buy,quantity,revision,null,tax);
            if(error==null)
            {
                HasTraded=true;
                if(!buy) HasSold=true;
                Collect(WellState,tax);
                Dealt(Hero,buy,sum);
                SaveSoon();
            }
            return error;
        }

        double nextSupplyCheck, nextRetry;
        // How many people are still to look for work again, and who is next. All at once would stop the server for a moment.
        int asking, askedLast;
        void MarketTick()
        {
            Market.NewDay(Days);
            Market.Settle(estates.Count);
            Instruct();
            // On a guarded road nobody is robbed.
            if(Market.Pass(Seconds,Days,(Seconds/3600+8)%24,()=>Guarded(Road)?1:new System.Random(unchecked(worldSeed*13+Days*6151)).NextDouble()) is {} news) { Tell(news); SaveSoon(); }
            QuestTick();
            for(int i=0;i<8 && asking>0 && family.Length>0;i++,asking--)
            {
                var r=family[askedLast=(askedLast+1)%family.Length];
                r.Brain.Orders.ConditionsChanged();
                AskAgain(r);
            }
            if(Seconds<nextSupplyCheck) return;
            nextSupplyCheck=Seconds+60;
            bool available=false;
            foreach(var s in sites)
                if(s.Renew(Seconds,marketConfig.renewalHours*3600*(s.kind==SiteKind.Vein?farm.veinRest:1))) available=true;
            // A blocked order gets another look every quarter of an hour, not only when a resource returns.
            if(Seconds>=nextRetry) { nextRetry=Seconds+900; available=true; }
            if(Regrow()) available=true;
            if(available) asking=family.Length;
        }
    }
}
