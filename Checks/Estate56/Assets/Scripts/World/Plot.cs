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
        // Block 43. What stands here, what stood here before, what the family means to sow next, and whether the ground was manured.
        public Item Crop { get; private set; }=Grain;
        public Item Last { get; private set; }=Item.Count;
        public Item Plan=Grain;
        public bool Fed;
        CropRule Rule=>config.garden.Of(Crop);
        // Seconds from the sowing to the harvest.
        public double Grows=>(Crop==Grain?config.growHours:Rule.hours*(config.growHours<GardenRules.Calm?config.growHours/GardenRules.Calm*config.garden.slower:1))*3600*(Fed?1-config.garden.sooner:1);
        static bool Has(CropRule c,Stock stock)=>stock[c.seed]>=c.sown;
        // The planned crop if there is something to plant. Otherwise another one, better not the same as last time.
        public CropRule Pick(Stock stock)
        {
            var plan=config.garden.Of(Plan);
            if(Has(plan,stock)) return plan;
            CropRule any=null;
            foreach(var c in config.garden.crops) if(Has(c,stock) && (any==null || any.item==Last)) any=c;
            return any;
        }
        int seedYield;
        readonly FarmConfig config;
        readonly Random random;
        public Plot(FarmConfig config,int seed)
        {
            this.config=config;
            random=new Random(seed);
        }
        public bool CanWork(bool sow,Stock stock) => sow ?
            Stage==Phase.Sowing || Stage==Phase.Empty && Pick(stock)!=null :
            Stage==Phase.Ready || Stage==Phase.Harvesting;
        public double Duration => (Stage is Phase.Harvesting or Phase.Ready ? config.harvestHours : config.sowHours)*3600;

        internal bool Begin(bool sow,Stock stock)
        {
            if(!CanWork(sow,stock)) return false;
            if(Stage==Phase.Empty)
            {
                var c=Pick(stock);
                if(c==null || !stock.Take(c.seed,c.sown)) return false;
                Crop=c.item;
                Stage=Phase.Sowing;
            }
            if(Stage==Phase.Ready) Stage=Phase.Harvesting;
            return true;
        }
        internal PlotData Capture(string id)=>new(){id=id,stage=(int)Stage,seedYield=seedYield,ripeAt=RipeAt,labour=Labour,remainder=remainder,crop=(int)Crop,last=(int)Last,plan=(int)Plan,fed=Fed};
        internal void Restore(PlotData d)
        {
            Stage=(Phase)d.stage;
            seedYield=d.seedYield;
            RipeAt=d.ripeAt;
            // A world saved before the gardens says nothing here, and nothing means rye.
            Item Known(int i,Item no)=>i>0 && config.garden.Grows((Item)i)?(Item)i:no;
            Crop=Known(d.crop,Grain); Last=Known(d.last,Item.Count); Plan=Known(d.plan,Grain); Fed=d.fed;
            Labour=Math.Min(Duration,d.labour);
            remainder=d.remainder;
        }
        internal void Tick(double now)
        {
            // Sown in an older version, when vegetables took an hour of real time.
            if(Stage==Phase.Growing) RipeAt=Math.Min(RipeAt,now+Grows);
            if(Stage==Phase.Growing && now>=RipeAt) Stage=Phase.Ready;
        }
        internal bool Work(double now,double seconds,Stock stock,double modifier)
        {
            if(Stage is not (Phase.Sowing or Phase.Harvesting)) return false;
            Labour=Math.Min(Duration,Labour+seconds);
            if(Labour<Duration) return false;
            if(Stage==Phase.Sowing)
            {
                RipeAt=now+Grows;
                seedYield=random.Next(config.returnMin,config.returnMax+1);
                Stage=Phase.Growing;
            }
            else
            {
                double amount=(Crop==Grain?config.yieldPerPlot:Rule.yield)*modifier*(Fed?1+config.garden.rich:1)*(Crop==Last?1-config.garden.tired:1)+remainder;
                int whole=(int)Math.Floor(amount+1e-6);
                if(Crop==Grain?!stock.StoreHarvest(whole,seedYield):!stock.Add(Crop,whole)) return false;
                remainder=Math.Max(0,amount-whole);
                Stage=Phase.Empty;
                Last=Crop; Fed=false;
            }
            Labour=0;
            return true;
        }
    }
}
