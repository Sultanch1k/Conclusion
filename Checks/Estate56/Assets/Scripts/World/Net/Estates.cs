using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Conclusion.AI;

namespace Conclusion.World
{
    [Serializable] public sealed class EstateData { public int lot; public string owner="", name=""; public Amount[] store={}; public RaidData raid=new(); public string[] rungs={}; public int[] fields={}; }
    [Serializable] public struct Gift { public Item item; public int n; }
    [Serializable] public sealed class EstateRules
    {
        [Tooltip("Slots of the first chest")] public int chest=40;
        [Tooltip("What a new settler finds in the chest")] public Gift[] gifts=Array.Empty<Gift>();
    }

    // A lot that a player has settled. Everything on it and in its store is his alone.
    public sealed class Estate
    {
        public int Lot { get; internal set; }
        public string Name { get; internal set; }
        // Who it is, known only to the host.
        internal string Owner;
        internal Stock Store;
        internal RaidData Raid=new();
        // What this homestead has reached, see LadderRules.
        internal string[] Rungs=Array.Empty<string>();
        // More land of the same homestead, a piece for every improvement of the house. What stands there belongs to the home lot.
        internal int[] Fields=Array.Empty<int>();
    }

    // Homesteads of the guests. The one from the scene stays with the host, or with the community on a server.
    public sealed partial class HamletServer
    {
        const int Nowhere=-2;
        readonly List<Estate> estates=new();
        public IReadOnlyList<Estate> Estates=>estates;
        public int EstateRevision { get; private set; }
        // The lot of the player at this computer while he is in somebody else's world. -1 while he has none.
        public int MyLot { get; private set; }=-1;
        // Where he lives himself. MyLot is the place of a friend while he works there with the friend's leave.
        public int MyHome { get; private set; }=-1;
        // There is a store that belongs to this player.
        public bool Settled=>!Visiting || MyLot>=0;

        public Estate EstateAt(int lot)=>lot<0?null:estates.Find(e=>e.Lot==lot);
        // ------------------------------------------------------------ more land
        // The fields of the old yard.
        int[] outland=Array.Empty<int>();
        public int[] LandsOf(int home)=>home<0?home==-1?outland:Array.Empty<int>():EstateAt(home)?.Fields ?? Array.Empty<int>();
        // Whose land it is: the home lot of the owner, or Nowhere while it is free.
        public int HolderOf(int lot)=>EstateAt(lot)!=null?lot:Array.IndexOf(outland,lot)>=0?-1:estates.Find(e=>Array.IndexOf(e.Fields,lot)>=0)?.Lot ?? Nowhere;
        public bool Taken(int lot)=>HolderOf(lot)!=Nowhere;
        public int FieldRoom(int home)=>Mathf.Max(0,HouseLevel(home)-1);
        internal bool Within(int home,Vector3 p,float edge=0)=>home>=0 && land.At(home) is {} yard && yard.Holds(p,edge) || land && Array.Exists(LandsOf(home),i=>land.At(i)?.Holds(p,edge)==true);
        public string FieldRefuses(int home,int lot)
        {
            if(Market56) return "Землю тут купують і наймають у земельній книзі";
            if(!land || home<-1 || (uint)lot>=(uint)land.lots.Length) return "Тут не вийде";
            if(Taken(lot)) return "Тут уже є господар";
            if(land.lots[lot].side!=SideOf(home)) return "Ця земля для підданих:  "+Labels.Name(SideOf(lot));
            return LandsOf(home).Length>=FieldRoom(home)?"Ще одну ділянку дає краща хата":null;
        }
        string Claim(Fighter man,int home,int lot)
        {
            if(man.Helpless) return "Ви поранені";
            if(FieldRefuses(home,lot) is {} no) return no;
            if(!land.lots[lot].Holds(man.Place)) return "Станьте на вільну ділянку";
            int[] more=LandsOf(home).Append(lot).ToArray();
            if(home<0) outland=more; else EstateAt(home).Fields=more;
            EstateRevision++; BuildRevision++;
            if(Homesteads.Current) Homesteads.Current.Clear(lot);
            SaveSoon();
            return $"Ділянка тепер ваша:  {land.lots[lot].name}. Скриня одна на всю землю";
        }

        internal Estate EstateOf(Visitor v)=>v?estates.Find(e=>e.Owner==v.Id):null;
        bool Holds(Visitor v,WorldSite s)=>s && s.Lot>=0 && (EstateAt(s.Lot) is {} e && e.Owner==v.Id || May(v,s));
        public bool Ours(int lot)=>Visiting?MyLot>=0 && lot==MyLot:lot<0?HomeLot<0:lot==HomeLot;
        // On a guest's computer the only store is his own.
        internal Stock StoreOf(int lot)=>Visiting?Ours(lot)?Store:null:lot<0?common:EstateAt(lot)?.Store;
        internal void Herald(int lot,string text)
        {
            // How the people of the old yard are doing is no news for a host who lives elsewhere.
            if(lot<0 && HomeLot>=0 && Hosted) return;
            if(lot<0 || Ours(lot) && Hosted) { Report(text); return; }
            var e=EstateAt(lot);
            if(e!=null && Visitors.Find(v=>v.Id==e.Owner) is {} v && v) Say(v,text);
        }

        // Whoever builds, pays and stands somewhere: the hero here, or a guest.
        internal readonly struct Party
        {
            public readonly Transform body;
            public readonly int lot;
            public readonly Stock store;
            public readonly Fighter man;
            public Party(Fighter man,int lot,Stock store) { this.man=man; body=man.At; this.lot=lot; this.store=store; }
        }
        Party Here=>new(Hero,!Visiting?HomeLot:MyLot<0?Nowhere:MyLot,Store);
        Party PartyOf(Visitor v) { var e=HomeNow(v,Leave56.Build); return new(v.Fighter,e?.Lot ?? Nowhere,e?.Store); }

        // ------------------------------------------------------------ settling
        // The free lot under the feet of a guest who has none, or -1.
        public int Offered
        {
            get
            {
                if(!land || Choosing || Market56) return -1;
                int lot=land.LotAt(player.transform.position);
                if(lot<0) return -1;
                return (Settled?FieldRefuses(Here.lot,lot)==null:Allows(MySide,lot))?lot:-1;
            }
        }
        public string Settle(string sender)
        {
            int lot=Offered;
            if(sender!=Owner || lot<0) return "Тут не можна оселитися";
            if(!Visiting) { if(FieldRefuses(HomeLot,lot) is {} no) return no; Report(Claim(Hero,HomeLot,lot)); return null; }
            if(!Link.Current) return "Тут не можна оселитися";
            Link.Current.AskSettle(lot);
            return null;
        }
        internal string ServeSettle(Visitor v,int lot)
        {
            if(v.Fighter.Helpless) return "Ви поранені";
            if(Market56) return "Землю тут купують і наймають у земельній книзі";
            if(EstateOf(v) is {} mine) return Claim(v.Fighter,mine.Lot,lot);
            if(!land || (uint)lot>=(uint)land.lots.Length || !land.lots[lot].Holds(v.transform.position)) return "Станьте на вільну ділянку";
            if(EstateAt(lot) is {} other) return "Тут уже живе "+other.Name;
            if(Taken(lot)) return "Тут уже є господар";
            if(!Allows(v.Fighter.Side,lot)) return "Ця земля для підданих:  "+Labels.Name(SideOf(lot));
            var e=Found(lot,v.Id,v.Name);
            // The first days are quiet.
            e.Raid.last=Days;
            foreach(var g in farm.build.estate.gifts) e.Store.Add(g.item,g.n);
            PlaceChest(lot);
            MoveIn(lot);
            SaveSoon();
            Tell(v.Name+" оселяється:  "+land.lots[lot].name);
            var kin=Array.FindAll(family,r=>r.Lot==lot);
            return kin.Length<2?"Це ваша земля. Скриня з припасами поруч":$"Це ваша земля. З вами житимуть {kin[0].Name} і {kin[1].Name}";
        }
        internal Estate Found(int lot,string owner,string name)
        {
            var e=new Estate{Lot=lot,Owner=owner,Name=name,Store=Visiting?null:new Stock(farm.build.estate.chest,farm.stack)};
            estates.Add(e);
            EstateRevision++;
            if(Homesteads.Current) Homesteads.Current.Clear(lot);
            return e;
        }
        void PlaceChest(int lot)
        {
            var rule=Array.Find(farm.build.list,b=>b.gift);
            if(rule==null) return;
            var l=land.At(lot);
            var deep=new Vector3(l.inward.x,0,l.inward.y).normalized;
            if(deep==Vector3.zero) deep=Vector3.forward;
            var side=Vector3.Cross(Vector3.up,deep);
            var middle=new Vector3(l.at.x,0,l.at.y);
            var at=land.Rest(middle+deep*4);
            // Nobody gets a chest on his head.
            foreach(var shift in new[]{deep*4,deep*4+side*4,deep*4-side*4,-deep*3,deep*8})
            {
                at=land.Rest(middle+shift);
                if(!Visitors.Exists(v=>(v.transform.position-at).sqrMagnitude<4) && !Physics.CheckSphere(at+Vector3.up,.9f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) break;
            }
            Open(Put(rule,rule.id+"-"+(++built),at,Mathf.Atan2(deep.x,deep.z)*Mathf.Rad2Deg,Seconds,Seconds,lot));
        }

        // ------------------------------------------------------------ the household over the wire
        public bool HasPick=>Gear.Best(Bag,SiteKind.Vein)!=Item.Count;
        internal static bool Kept(Item i)=>Gear.Heavy(i) || i is Item.Horse or Item.Bow or Item.Arrow or Item.Coin or Item.Armour or Item.Bullet or Item.Powder or Item.Sabre or Item.Musket or Item.Sickle;
        // Moves everything that is not a tool, a weapon or money. The rest stays when the chest is full.
        internal static int Unload(Stock bag,Stock store)
        {
            int moved=0;
            for(var i=(Item)0;i<Item.Count;i++)
            {
                int n=Kept(i)?0:bag[i];
                while(n>0 && !store.Fits(i,n)) n--;
                if(n>0 && bag.MoveTo(store,i,n)) moved+=n;
            }
            return moved;
        }
        WorldSite OwnBeside(Visitor v,Predicate<WorldSite> which)=>Array.Find(sites,s=>Holds(v,s) && which(s) && Beside(v,s,Late));

        // Item.Count means the whole catch.
        internal string ServeMove(Visitor v,Item item,bool deposit,int n)
        {
            if(v.Fighter.Helpless) return "Ви поранені";
            var chest=OwnBeside(v,s=>s.kind==SiteKind.Pantry);
            if(!chest) return "Підійдіть до своєї скрині";
            var store=StoreOf(chest.Lot);
            if(item==Item.Count && deposit)
            {
                int moved=Unload(v.Bag,store);
                return moved>0?"До скрині складено: "+moved:"Бракує місця";
            }
            if((uint)item>=(uint)Item.Count || n<=0) return "Такої речі немає";
            if(deposit && item==Item.Horse) return "Коня в скриню не кладуть";
            return (deposit?v.Bag.MoveTo(store,item,n):store.MoveTo(v.Bag,item,n))?null:"Бракує місця";
        }
        internal string ServeCraft(Visitor v,int index,int n)
        {
            if(v.Fighter.Helpless || (uint)index>=(uint)farm.recipes.Length) return "Зараз не вийде";
            var recipe=farm.recipes[index];
            var kind=recipe.station;
            var s=OwnBeside(v,x=>x.kind==kind && !x.Shop.Busy);
            if(!s) s=OwnBeside(v,x=>x.kind==kind);
            if(!s) return "Підійдіть ближче  •  "+Labels.Station(kind).ToLower();
            if(n==0)
            {
                foreach(var x in sites) if(x.kind==kind && x.Shop is {Busy:true} && Holds(v,x) && Beside(v,x,Late)) x.Shop.LastOne();
                return null;
            }
            if(Level(v.Fighter,Skill.Crafting)<recipe.level) return $"Потрібне ремесло рівня {recipe.level}";
            if(s.Shop.Order(v.Bag,recipe,Seconds,(float)PaceOf(v.Skills,s.Lot),Mathf.Clamp(n,1,MostAtOnce))==0) return s.Shop.Busy?"Майстерня зайнята":"У наплічнику бракує матеріалів";
            Train(v.Fighter,Skill.Crafting,recipe.hours*farm.xpPerHour);
            SaveSoon();
            return null;
        }
        internal string ServeBuild(Visitor v,string id,Vector3 at,float turn)
        {
            if(v.Fighter.Helpless) return "Ви поранені";
            return Erect(PartyOf(v),id,at,turn,PaceOf(v.Skills,PartyOf(v).lot));
        }
        internal string ServeSupply(Visitor v,string name)
            => v.Fighter.Helpless?"Ви поранені":Give(PartyOf(v),buildings.Find(x=>x.name==name),PaceOf(v.Skills,PartyOf(v).lot));
        internal string ServeDemolish(Visitor v,string name)
        {
            if(v.Fighter.Helpless) return "Ви поранені";
            var b=buildings.Find(x=>x.name==name);
            var no=TakeDown(PartyOf(v),b);
            return no ?? "Розібрано  •  матеріали у скрині";
        }

        internal string ServeImprove(Visitor v,string name)
            => v.Fighter.Helpless?"Ви поранені":Better(PartyOf(v),buildings.Find(x=>x.name==name),v.Fighter,PaceOf(v.Skills,PartyOf(v).lot));

        internal string ServeShift(Visitor v,string name,Vector3 at,float turn)
            => v.Fighter.Helpless?"Ви поранені":Rearrange(PartyOf(v),buildings.Find(x=>x.name==name),at,turn);

        // Sowing and reaping of a guest on his own field.
        string Till(Visitor v,WorldSite s)
        {
            if(v.Work==s) { Halt(v); return "Роботу призупинено"; }
            Halt(v);
            StandUp(v.Fighter);
            v.Nursing=null;
            if(IsShared(s.Lot) && Strip56(v.Fighter,s) is {} kept) return kept;
            if(s.Plot.Stage==Phase.Growing) return "Дозрівання • "+Eta(s.Plot.RipeAt-Seconds);
            bool sow=s.Plot.Stage is Phase.Empty or Phase.Sowing;
            if(!s.TryReserve(v.Key,Act.Work,out var reason)) return reason;
            if(!s.Plot.Begin(sow,v.Bag)) { s.Release(v.Key,Act.Work); return "У наплічнику бракує насіння"; }
            v.Work=s;
            return sow?"Посів":"Жнива";
        }
        void TillTick(Visitor v,WorldSite s,double elapsed)
        {
            if(s.Plot.Labour<s.Plot.Duration) Train(v.Fighter,Skill.Farming,elapsed/3600*farm.xpPerHour);
            int clean=Gleaned(v.Fighter);
            if(s.Plot.Work(Seconds,elapsed,v.Bag,RateOf(s,v.Skills,16,null,ToolFor(s,v.Fighter))))
            {
                Halt(v); if(clean>0 && s.Plot.Stage==Phase.Empty) v.Bag.Add(s.Plot.Last,clean);
                if(s.Plot.Stage==Phase.Empty) { Did(v.Fighter,Feat.Harvest,1,(int)s.Plot.Last); if(!IsShared(s.Lot)) Toiled(v.Fighter,Effort.Harvest,s.name); }
                if(IsShared(s.Lot)) KeepStrip(v.Fighter.Key,v.Fighter,s,s.Plot.Stage==Phase.Empty);
                Say(v,s.Plot.Stage==Phase.Growing?"Поле засіяно":Reaped(s.Plot.Last,"в наплічнику"));
                SaveSoon();
            }
            else if(s.Plot.Labour>=s.Plot.Duration) { Halt(v); Say(v,"Звільніть місце в наплічнику"); }
        }
        // Fields that players have made. The two of the old homestead are in Fields.
        IEnumerable<WorldSite> Croplands()
        {
            foreach(var b in buildings) if(b.Site && b.Site.Plot!=null) yield return b.Site;
        }
        PlotData[] CapturePlots()
        {
            var list=new List<PlotData>();
            foreach(var f in Fields) list.Add(f.Plot.Capture(f.name));
            foreach(var f in Croplands()) list.Add(f.Plot.Capture(f.name));
            return list.ToArray();
        }
        void RestorePlots(PlotData[] list)
        {
            foreach(var p in list)
                foreach(var s in sites) if(s.Plot!=null && s.name==p.id) { s.Plot.Restore(p); break; }
        }
        // A new field takes its corn from the old one.
        void Plough(Building b)
        {
            int seed=1648;
            foreach(char c in b.name) seed=(seed*31+c)&0xffffff;
            b.Site.Plot=new Plot(farm,seed);
            var like=Array.Find(Fields,f=>f.crop);
            if(!like) return;
            b.Site.green=like.green;
            b.Site.ripe=like.ripe;
            b.Site.crop=Instantiate(like.crop.gameObject,b.transform).transform;
            b.Site.crop.localPosition=Vector3.up*.07f;
            b.Site.crop.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------ keeping
        EstateData[] CaptureEstates(bool open=true)=>(outland.Length==0?Array.Empty<EstateData>():new[]{new EstateData{lot=-1,fields=outland}}).Concat((open?estates:estates.FindAll(e=>!Lands.IsRoom(e.Lot))).ConvertAll(e=>new EstateData{lot=e.Lot,name=e.Name,owner=open?e.Owner:"",store=open?List(i=>e.Store[i]+Stolen(i,e.Lot)):Array.Empty<Amount>(),raid=open?e.Raid:new(),rungs=open?e.Rungs:Array.Empty<string>(),fields=e.Fields})).ToArray();
        // Before the buildings, because they stand on somebody's land.
        void RestoreEstates(EstateData[] list)
        {
            estates.Clear();
            EstateRevision++;
            outland=Array.Empty<int>();
            foreach(var d in list)
            {
                if(!land || d.lot>=0 && !land.Has(d.lot)) continue;
                var more=Array.FindAll(d.fields ?? Array.Empty<int>(),i=>i>=0 && land.Has(i));
                if(d.lot<0) outland=more; else if(EstateAt(d.lot)==null) Found(d.lot,d.owner,d.name).Fields=more;
            }
        }
        // After the buildings, because the stores make the chest larger.
        void FillEstates(EstateData[] list)
        {
            foreach(var d in list)
            {
                if(EstateAt(d.lot) is not {Store:{}} e || e.Owner!=d.owner) continue;
                e.Rungs=d.rungs;
                e.Store.Grow(StageSlots(StageOf(e.Rungs)));
                Fill(e.Store,d.store);
                e.Raid=d.raid;
                // A world from before these raids starts with quiet days too.
                if(e.Raid.last<0) e.Raid.last=Days;
            }
        }

        // ------------------------------------------------------------ on the guest's computer
        void OwnEstate(Purse p)
        {
            if(MyHome!=p.home) { MyHome=p.home; EstateRevision++; }
            if(MyLot!=p.lot)
            {
                MyLot=p.lot;
                BuildRevision++;
                EstateRevision++;
            }
            bool danger=p.raid>Nowhere;
            // The bell is heard at home, or near the old yard.
            if(danger && !Raiding && (p.raid<0?Pantry && Vector3.Distance(Pantry.access.position,player.transform.position)<60:Ours(p.raid))) Alarms++;
            Raiding=danger;
            RaidLot=danger?p.raid:-1;
            mineRungs=p.rungs;
            Store.Grow(Math.Max(1,p.room)-Store.Capacity);
            Fill(Store,p.store);
        }
        void SeeEstates(EstateData[] list)
        {
            if(Array.FindAll(list,d=>d.lot>=0).Length==estates.Count && Array.TrueForAll(list,d=>(d.lot<0 || EstateAt(d.lot)?.Name==d.name) && LandsOf(d.lot).SequenceEqual(d.fields)) && (outland.Length==0 || Array.Exists(list,d=>d.lot<0))) return;
            RestoreEstates(list);
        }
        void SeeCrafts(CraftData[] list)
        {
            foreach(var s in sites)
            {
                if(s.Shop==null) continue;
                var c=Array.Find(list,x=>x.place==s.name);
                int at=c==null || c.product==""?-1:RecipeOf(c,s);
                s.Shop.See(c,at<0?null:farm.recipes[at]);
            }
        }
    }
}
