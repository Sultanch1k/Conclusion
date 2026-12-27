using System;
using static Conclusion.World.Item;

namespace Conclusion.World
{
    public enum Phase { Empty, Sowing, Growing, Ready, Harvesting }

    public sealed class Plot
    {
        public Phase Stage { get; private set; }
        public double RipeAt { get; private set; }
        public double Labour { get; private set; }
        double remainder;
        int seedYield;
        readonly FarmConfig config;
        readonly Random random;
        public Plot(FarmConfig config,int seed)
        {
            this.config=config;
            random=new Random(seed);
        }
        public bool CanWork(bool sow,Stock stock) => sow ?
            Stage==Phase.Sowing || Stage==Phase.Empty && stock[Seeds]>=config.seedCost :
            Stage==Phase.Ready || Stage==Phase.Harvesting;
        public double Duration => (Stage is Phase.Harvesting or Phase.Ready ? config.harvestHours : config.sowHours)*3600;

        internal bool Begin(bool sow,Stock stock)
        {
            if(!CanWork(sow,stock)) return false;
            if(Stage==Phase.Empty)
            {
                if(!stock.Take(Seeds,config.seedCost)) return false;
                Stage=Phase.Sowing;
            }
            if(Stage==Phase.Ready) Stage=Phase.Harvesting;
            return true;
        }
        internal PlotData Capture(string id)=>new(){id=id,stage=(int)Stage,seedYield=seedYield,ripeAt=RipeAt,labour=Labour,remainder=remainder};
        internal void Restore(PlotData d)
        {
            Stage=(Phase)d.stage;
            seedYield=d.seedYield;
            RipeAt=d.ripeAt;
            Labour=Math.Min(Duration,d.labour);
            remainder=d.remainder;
        }
        internal void Tick(double now)
        {
            if(Stage==Phase.Growing && now>=RipeAt) Stage=Phase.Ready;
        }
        internal bool Work(double now,double seconds,Stock stock,double modifier)
        {
            if(Stage is not (Phase.Sowing or Phase.Harvesting)) return false;
            Labour=Math.Min(Duration,Labour+seconds);
            if(Labour<Duration) return false;
            if(Stage==Phase.Sowing)
            {
                RipeAt=now+config.growHours*3600;
                seedYield=random.Next(config.returnMin,config.returnMax+1);
                Stage=Phase.Growing;
            }
            else
            {
                double amount=config.yieldPerPlot*modifier+remainder;
                int whole=(int)Math.Floor(amount+1e-6);
                if(!stock.StoreHarvest(whole,seedYield)) return false;
                remainder=Math.Max(0,amount-whole);
                Stage=Phase.Empty;
            }
            Labour=0;
            return true;
        }
    }
}
