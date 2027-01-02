using System;
using UnityEngine;
using Conclusion.AI;

namespace Conclusion.World
{
    internal sealed class Worker
    {
        internal readonly double[] fraction=new double[(int)Item.Count];
        internal readonly double[] xp=new double[7];
        internal readonly float[] talent={1,1,1,1,1,1,1};
        // Fighting practice of the current day.
        internal double drill;
        internal int drillDay=-1;
    }

    public sealed partial class HamletServer
    {
        public FarmConfig farm;
        public Stock Store {get; private set;}
        public Stock Bag {get; private set;}
        public WorldSite[] Fields {get; private set;}
        public WorldSite Work {get; private set;}
        public string Notice {get; private set;}
        public float NoticeUntil {get; private set;}
        public bool Waiting {get; private set;}
        // The clock belongs to everybody: with others about nobody can hurry it, only a night in which all of them sleep passes quickly.
        public float Speed => Raiding || Campaigning(Hero)?farm.normal:Slumbers?farm.comfort.night:!Alone?farm.normal:Waiting?farm.wait:multiplier;
        readonly Worker hero=new Worker();


        void InitFarm()
        {
            Market=new LocalMarket(marketConfig,farm);
            common=Store=new Stock(farm.warehouse,farm.stack);
            Bag=new Stock(farm.bag,farm.stack,true);
            Store.Add(Item.Food,Pantry.units);
            Store.Add(Item.Wood,farm.wood);
            Store.Add(Item.Seeds,farm.seeds);
            Bag.Add(Item.Axe,1);
            Bag.Add(Item.Bow,1);
            Bag.Add(Item.Arrow,farm.arrows);
            Bag.Add(Item.Coin,farm.coins);
            Pantry.FoodStore=Store;
            Fields=Array.FindAll(sites,s=>s.kind==SiteKind.Field);
            Array.Sort(Fields,(a,b)=>a.transform.position.x.CompareTo(b.transform.position.x));
            for(int i=0;i<Fields.Length;i++) Fields[i].Plot=new Plot(farm,1648+i);
            multiplier=farm.normal;
        }

        public void Pace(string sender,bool wait,bool cycle)
        {
            if(!IsServer || sender!=Owner) return;
            if(!Alone) { if(cycle) Report("Разом із друзями час іде однаково для всіх"); Waiting=false; return; }
            if(Waiting==wait && !cycle) return;
            Waiting=wait;
            if(cycle) multiplier=multiplier==farm.normal?farm.fast:multiplier==farm.fast?farm.faster:farm.normal;
            ApplyPace();
        }

        public void SetPace(string sender,int step)
        {
            if(!IsServer || sender!=Owner || (uint)step>2 || !Alone) return;
            multiplier=step==0?farm.normal:step==1?farm.fast:farm.faster;
            ApplyPace();
        }

        void ApplyPace()
        {
            // Keep path traversal responsive during fast-forward without teleporting actors.
            float pace=Mathf.Max(1,Mathf.Sqrt(Speed/farm.normal));
            foreach(var r in family)
            {
                bool hurries=r.Defending || r.Rescuing;
                r.Agent.speed=r.Listening && !hurries?0:(hurries?Mathf.Max(r.walkSpeed,hunt.helpRun):r.walkSpeed)*pace;
                r.Agent.acceleration=r.acceleration*pace*pace*(hurries?2:1);
            }
        }

        public void Report(string text)
        {
            Notice=text;
            NoticeUntil=Time.unscaledTime+3;
            // Nobody looks at the screen of a server, but somebody reads its log.
            if(!Hosted) Debug.Log($"{DateTime.Now:HH:mm:ss}  {text}");
        }

        // The old chest or any store built later.
        public bool IsPantry(Transform t)=>t && t.TryGetComponent<WorldSite>(out var s) && s.kind==SiteKind.Pantry && Ours(s.Lot) && (Visiting || s.FoodStore!=null);
        // Item.Count means everything but tools, weapons and money.
        public bool Transfer(string sender,Item item,bool deposit,int n)
        {
            if(!Active || sender!=Owner || Helpless || !IsPantry(Nearby()) || n<=0) return false;
            if(Visiting)
            {
                if(item!=Item.Count && (deposit?Bag:Store)[item]<n || !Link.Current) return false;
                Link.Current.AskMove(item,deposit,n);
                return true;
            }
            if(item==Item.Count) return deposit && Unload(Bag,Store)>0;
            if(deposit && item==Item.Horse) { Report("Коня в скриню не кладуть"); return false; }
            return deposit?Bag.MoveTo(Store,item,n):Store.MoveTo(Bag,item,n);
        }

        Item grip=Item.Count;
        // What the player shows in hand. It stays in the backpack, so weight, trade and crafting do not change.
        public Item InHand => (uint)grip<(uint)Item.Count && Bag[grip]>0 ? grip : Item.Count;
        internal void Dismount() => grip=Item.Count;
        public bool Equip(string sender,Item item)
        {
            if(item==Item.Horse && player && House.Around(player.transform.position)) { Report("Коня в хату не заводять"); return false; }
            if(item==Item.Horse && HorseLacks(Hero) is {} ill) { Report(ill); return false; }
            if(!Active || sender!=Owner || Helpless || item!=Item.Count && Bag[item]==0) return false;
            if(Visiting && Link.Current) Link.Current.AskHold(item);
            Drawing=false;
            grip=item;
            return true;
        }

        public const int MostAtOnce=50;
        // How many pieces the things in the backpack allow in one order. The chest is only for keeping.
        public int Portions(Recipe r)
        {
            int most=MostAtOnce;
            foreach(var p in FarmConfig.CostOf(r)) if(p.n>0) most=Mathf.Min(most,Bag[p.item]/p.n);
            return most;
        }
        public bool Craft(string sender,int index,int n=1)
        {
            if(!Active || sender!=Owner || Helpless || (uint)index>=farm.recipes.Length) return false;
            if(farm.recipes[index].station==SiteKind.Hands) return MakeByHand(sender,index,n)==null;
            var recipe=farm.recipes[index];
            var s=StationFor(recipe.station);
            if(!s || LevelOf(null,Skill.Crafting)<recipe.level) return false;
            if(!Visiting) return MakeAt(s,recipe,n);
            if(s.Shop.Busy || !Bag.CanMake(recipe) || !Link.Current) return false;
            Link.Current.AskCraft(index,Mathf.Clamp(n,1,MostAtOnce));
            return true;
        }

        // The workshop finishes what it has in work and begins nothing new.
        public void QuitCraft(string sender,SiteKind kind)
        {
            if(!Active || sender!=Owner || !(StationFor(kind) is {} s) || !s || !s.Shop.Busy) return;
            s.Shop.LastOne();
            if(Visiting && Link.Current) Link.Current.AskCraft(Array.IndexOf(farm.recipes,s.Shop.Current),0);
        }

        bool MakeAt(WorldSite s,Recipe recipe,int n)
        {
            if(s.Shop.Order(Bag,recipe,Seconds,(float)CraftPace,Mathf.Clamp(n,1,MostAtOnce))==0) return false;
            Practice(null,Skill.Crafting,recipe.hours*farm.xpPerHour);
            return true;
        }

        public void StopWork()
        {
            if(!IsServer || !Work) return;
            Work.Release(Owner,Act.Work);
            Work=null;
            hews=false;
        }

        string BeginWork(WorldSite s)
        {
            if(Work==s) { StopWork(); return "Роботу призупинено"; }
            if(Work) StopWork();
            nursing=null;
            StandUp(Hero);
            bool sow=s.Plot!=null && s.Plot.Stage is Phase.Empty or Phase.Sowing;
            if(s.Plot?.Stage==Phase.Growing) return "Дозрівання • "+Eta(s.Plot.RipeAt-Seconds);
            if(Lacks(s) is {} lacks) return lacks;
            if(!s.TryReserve(Owner,Act.Work,out var reason)) return reason;
            if(s.Plot!=null && !s.Plot.Begin(sow,Bag))
            {
                s.Release(Owner,Act.Work);
                return "У наплічнику бракує насіння";
            }
            Work=s;

            return s.Plot==null?"Збір ресурсу • "+s.units:sow?"Посів":"Жнива";
        }

        public string Eta(double seconds)
        {
            int t=Mathf.CeilToInt((float)Math.Max(0,seconds)/(gameSecondsPerSecond*Speed));
            return $"{t/60}:{t%60:00}";
        }

        public double Rate(WorldSite s,Relative r=null)
        {
            return RateOf(s,r?r.Skills:hero,r?r.Context.Age:16,r?r.State:null,ToolFor(s,Hero,r))*MoodPace(r)*KinPace(r);
        }
        double RateOf(WorldSite s,Worker skills,int age,NPCNeedsState state,Item tool)
        {
            bool reaps=s.Plot!=null && s.Plot.Stage is (Phase.Ready or Phase.Harvesting) && tool==Item.Sickle;
            float grade=s.kind!=SiteKind.Field?Grade(s.kind,tool):reaps?Tools.sickle:1;
            double m=farm.Modifier(age,farm.Level(skills.xp[(int)SkillOf(s.kind)]),state,grade);
            return m*(s.kind switch
            {
                SiteKind.Berries=>berryRate, SiteKind.Timber=>timberRate, SiteKind.Stone=>stoneRate,
                SiteKind.Ore=>farm.oreRate, SiteKind.Snare=>farm.snareRate, SiteKind.Field=>1,
                SiteKind.Clay=>farm.clayRate, SiteKind.Hive=>berryRate, SiteKind.Oak=>timberRate*farm.oakShare, SiteKind.Vein=>farm.oreRate*farm.veinShare,
                _=>farm.mineralRate
            });
        }

        // Real time left on the current unit or field stage, at the present pace.
        public string TimeLeft(WorldSite s,Relative r=null)
        {
            double duration=s.Plot?.Duration ?? 3600/Rate(s,r);
            return Eta(duration*(1-ProgressOf(s,r))/(farm.workPace*(r?farm.helperPace:(s.Product==Item.Count?1:Hands(1))*Vigour(Hero,s))));
        }

        public float ProgressOf(WorldSite s,Relative r=null) => s.Plot!=null ?
            (float)(s.Plot.Labour/s.Plot.Duration) : (float)(r?r.Skills:hero).fraction[(int)Yield(s,Hero,r)];

        // Credits earned time only to the current resource. Field work belongs to its plot.
        internal Progress Produce(WorldSite s,Relative r,double elapsed,out string reason)
        {
            var worker=r?r.Skills:hero;
            var store=r?StoreOf(r.Lot):Store;
            var output=r?store:Bag;
            reason="Немає місця";
            if(Refuses(r)) { reason="Немає настрою працювати"; return Progress.Failed; }
            double rate=Rate(s,r);
            elapsed*=farm.workPace*(r?farm.helperPace:1);
            if(s.Plot!=null)
            {
                if(s.Plot.Labour<s.Plot.Duration) Practice(r,SkillOf(s.kind),elapsed/3600*farm.xpPerHour);
                int grain=output[Item.Grain];
                int clean=r?0:Gleaned(Hero);
                if(s.Plot.Work(Seconds,elapsed*(r?1:Tempo(Hero)),output,rate))
                {
                    if(clean>0 && s.Plot.Stage==Phase.Empty) output.Add(s.Plot.Last,clean);
                    SaveSoon();
                    if(s.Plot.Stage==Phase.Empty) Did(r?r.Household==Owner?Hosted?Hero:null:Fighters.Find(f=>f.guest && f.Key==r.Household):Hero,Feat.Harvest,1,(int)s.Plot.Last);
                    if(!r && s.Plot.Stage==Phase.Empty && !IsShared(s.Lot)) Toiled(Hero,Effort.Harvest,s.name);
                    if(IsShared(s.Lot)) KeepStrip(r?r.Household:Hero.Key,r?null:Hero,s,s.Plot.Stage==Phase.Empty);
                    if(r) Deed(r.Household,Course.Administration,output[Item.Grain]-grain);
                    Herald(s.Lot,s.Plot.Stage==Phase.Growing?"Поле засіяно":Reaped(s.Plot.Last,r?s.Lot<0?"на складі":"у скрині":"в наплічнику"));
                    return Progress.Done;
                }
                return s.Plot.Labour>=s.Plot.Duration?Progress.Failed:Progress.Running;
            }
            if(Gear.Lacks(s.kind,ToolFor(s,Hero,r)) is {} lacks) { reason=lacks; return Progress.Failed; }
            var gives=Yield(s,Hero,r);
            if(!output.Fits(gives,1)) return Progress.Failed;
            Practice(r,SkillOf(s.kind),elapsed/3600*farm.xpPerHour);
            ref double part=ref worker.fraction[(int)gives];
            part+=rate*elapsed/3600*(r?1:Tempo(Hero));
            if(part<1-1e-9) return Progress.Running;
            if(!s.Extract(r?r.id:Owner,output,gives)) return Progress.Failed;
            part=Math.Max(0,part-1);
            if(r) { r.Collected++; Deed(r.Household,Course.Administration,1); }
            else
            {
                HasGathered=true;
                Report("+1  "+Labels.Name(gives)+"  •  наплічник");
                Blunt(Hero,s.kind);
            }
            return s.units==0?Progress.Done:Progress.Running;
        }

        void FarmTick(double elapsed)
        {
            using(Gauge.At("f.HeapTick")) HeapTick();
            using(Gauge.At("f.MarketTick")) MarketTick();
            using(Gauge.At("f.KinTick")) KinTick(elapsed);
            foreach(var r in family)
            {
                var orders=r.Brain.Orders;
                var pending=orders.Get(Kind.Situational);
                if(pending!=null && (pending.Target is MoveTarget move && move.Finished ||
                    pending.Target.Action==Act.Sleep && r.State.Energy>=needsConfig.Thresholds.EnergyTarget))
                    orders.EndEvent(pending.OrderId);
            }
            foreach(var s in Fields)
            {
                var stage=s.Plot.Stage;
                s.Refresh(Seconds,farm);
                if(stage==Phase.Growing && s.Plot.Stage==Phase.Ready) Herald(-1,"Урожай достиг • час жнив");
            }
            foreach(var s in Croplands())
            {
                var stage=s.Plot.Stage;
                s.Refresh(Seconds,farm);
                if(stage==Phase.Growing && s.Plot.Stage==Phase.Ready) Herald(s.Lot,"Урожай достиг • час жнив");
            }
            using(Gauge.At("f.HandTick")) HandTick();
            using(Gauge.At("f.ShopTick")) ShopTick();
            using(Gauge.At("f.BuildTick")) BuildTick();
            using(Gauge.At("f.LadderTick")) LadderTick();
            using(Gauge.At("f.StudyTick")) StudyTick(elapsed);
            using(Gauge.At("f.BookTick")) BookTick();
            using(Gauge.At("f.SupplyTick")) SupplyTick();
            // The last hour of a day belongs to that day.
            using(Gauge.At("f.RankTick")) RankTick(elapsed);
            using(Gauge.At("f.FolkTick")) FolkTick();
            using(Gauge.At("f.VenueTick")) VenueTick(elapsed);
            using(Gauge.At("f.guests")) foreach(var v in Visitors.ToArray()) GuestTick(v,elapsed);
            if(!Work) return;
            // Whoever has put the axe away does not chop any more.
            if(hews && !Suits(InHand,Work)) { hews=false; StopWork(); return; }
            if(!Work.Holds(Owner,Act.Work) || Work.Away(player.transform.position,out _)>interactionRange)
            {
                StopWork();
                return;
            }
            var result=Produce(Work,null,(Work.Product==Item.Count?elapsed:Hands(elapsed))*Vigour(Hero,Work),out var problem);
            if(result==Progress.Failed) Report(problem);
            if(result!=Progress.Running) StopWork();
        }
    }
}
