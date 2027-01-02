using System;
using System.Collections.Generic;
using System.Linq;
using Conclusion.AI;
using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    // The registry meets the world: what a deal means for the chest, the family, the walls and the people who stand there.
    public sealed partial class HamletServer : IEstateWorld
    {
        RealtyData realty=new(); Registry registry;
        public Registry Registry=>registry;
        // Only a world that was begun with the market has one. Every other world lives by the old rules.
        public bool Market56=>realty!=null && realty.market && Addresses.Current;
        internal static bool? Market56Wanted;
        static bool WantsMarket=>Market56Wanted ?? Array.IndexOf(Environment.GetCommandLineArgs(),"-market")>=0;
        internal string KeyOf(Estate e)=>e.Owner==Owner?Owner:KeyOf(e.Owner);
        internal Estate EstateOfKey(string key)=>estates.Find(e=>KeyOf(e)==key);
        Fighter Online(string key)=>Fighters.Find(f=>!f.Gone && f.Key==key);

        // Before the homesteads and the buildings, because they ask whose land it is.
        void ReadRealty(RealtyData d)
        {
            realty=d ?? new RealtyData();
            if(Visiting) { registry=null; return; }
            StartRegistry();
        }
        void StartRegistry()
        {
            if(!Addresses.Current) { if(realty.market) Debug.LogError("REALTY no addresses in this scene"); return; }
            registry=new Registry(realty,farm.realty,Addresses.Current.list,this){FieldLimit=h=>EstateOfKey(h.key) is {} e && !Lands.IsRoom(e.Lot)?FieldRoom(e.Lot):0};
            if(double.TryParse(Link.Told("-estateday"),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out var day) && day>=10 && Math.Abs(day-realty.day)>.5) registry.SetDay(day,"запуск");
        }
        // After everything else of the file is back. An old world is moved over once; nobody owes for the time before.
        void OpenMarket()
        {
            if(registry==null && !Visiting) StartRegistry();
            if(registry==null || !realty.market && !WantsMarket) return;
            if(!realty.market)
            {
                realty.market=true; realty.day=registry.R.day; StartRegistry();
                var old=estates.ConvertAll(e=>new Registry.Settler(e.Lot,KeyOf(e),e.Name,SideOf(e.Lot),e.Fields));
                foreach(var m in registry.Adopt(old,false)) if(m.state!="перенесено") Debug.LogWarning($"REALTY review lot {m.lot}: {m.state}");
                Debug.Log($"REALTY market opens, moved {old.Count} homesteads");
            }
            Addresses.Current.added.gameObject.SetActive(true);
            SetUp();
            foreach(var e in estates.ToArray()) if(registry.ByKey(KeyOf(e)) is {} h && e.Lot!=registry.Seat(h)) Debug.LogWarning($"REALTY household {h.id} lives on {e.Lot}, the registry says {registry.Seat(h)}");
            foreach(var e in estates) if(Lands.IsRoom(e.Lot)) Lay(e.Lot);
            Common();
        }
        void SettleMarket()
        {
            if(!Market56 || registry==null) return;
            if(Hosted && !Choosing)
            {
                // The master of the old yard stays there until he moves of his own will.
                if(HomeLot>=0) Lodge(Owner,Link.PlayerName,Hero.Side);
                else if(Restored56) registry.Enrol(Owner,Link.PlayerName,Hero.Side);
                else { Lodge(Owner,Link.PlayerName,Hero.Side); Place(Outside(DoorOf(HomeLot))); }
                if(Lands.Beyond(player.transform.position)) { int lot=Lands.RoomAt(player.transform.position); if(lot>=0 && (registry.RightsOn(lot,Owner)&Leave56.Enter)!=0) Chamber(lot); else Place(Outside(DoorOf(HomeLot))); }
            }
            int n=registry.Recover(); if(n>0) Debug.Log($"REALTY finished {n} interrupted deals");
        }

        // Whoever comes here for the first time has a room at the inn of his country, two relatives and the things for the start. Once.
        internal Household56 Lodge(string key,string name,Side side)
        {
            var h=registry.Enrol(key,name,side);
            int lot=registry.Seat(h);
            var e=EstateOfKey(key);
            if(e==null)
            {
                e=Found(lot,key==Owner?Owner:key.Substring(KeyOf("").Length),name);
                if(key==Owner) { HomeLot=lot; Store=e.Store; }
                e.Raid.last=Days;
                if(!h.kit) { h.kit=true; foreach(var g in farm.build.estate.gifts) e.Store.Add(g.item,g.n); }
                Lay(lot); Furnish56(lot); MoveIn(lot);
            }
            else if(e.Lot!=lot) MoveHome(e,lot,h);
            return h;
        }

        // ------------------------------------------------------------ what the registry asks
        int IEstateWorld.Coins(string key) { long n=(Online(key)?.Bag[Item.Coin] ?? 0)+(long)(EstateOfKey(key)?.Store?[Item.Coin] ?? 0); return (int)Math.Min(int.MaxValue,n); }
        bool IEstateWorld.Charge(string key,int coins)
        {
            var bag=Online(key)?.Bag; var store=EstateOfKey(key)?.Store; int a=bag?[Item.Coin] ?? 0, b=store?[Item.Coin] ?? 0;
            if(coins<0 || (long)a+b<coins) return false;
            int one=Math.Min(a,coins); if(one>0) bag.Take(Item.Coin,one); if(coins>one) store.Take(Item.Coin,coins-one);
            return true;
        }
        readonly Dictionary<string,int> nearLots=new();
        // The power over a piece of land is the power over the yard nearest to it.
        int NearLot(Address a)
        {
            if(a.deed==Deed56.Yard) return a.lot;
            if(nearLots.TryGetValue(a.id,out int lot)) return lot;
            float best=float.MaxValue; for(int i=0;i<land.lots.Length;i++) { float d=(land.lots[i].at-a.at).sqrMagnitude; if(d<best && land.lots[i].side==a.side) { best=d; lot=i; } }
            return nearLots[a.id]=lot;
        }
        string IEstateWorld.Ruler(Address a)=>StateAt(NearLot(a));
        void IEstateWorld.Collect(string state,int coins)=>Collect(state,coins);
        bool Personal(Building b)=>b.Rule.gift || b.Rule.Movable && !b.House;
        IEnumerable<Building> Walls56(int lot)=>buildings.Where(b=>b.Lot==lot && !Personal(b) && land.At(lot).Holds(b.transform.position,-1));
        string[] IEstateWorld.Works(Address a)
        {
            var list=Walls56(a.lot).Select(b=>b.Name).ToList();
            if(list.Count==0 && ReadyHouse(a.lot)) list.Add("Хата (готова, переходить з двором)");
            return list.ToArray();
        }
        int IEstateWorld.Stamp(Address a) { int n=17; foreach(var b in Walls56(a.lot)) foreach(char c in b.name+b.Level+b.Ready) n=unchecked(n*31+c); return n; }
        bool IEstateWorld.House(Address a)=>buildings.Exists(b=>b.Lot==a.lot && b.House) || ReadyHouse(a.lot);
        bool ReadyHouse(int lot)=>Array.IndexOf(realty.bare,lot)<0 && Homesteads.Current && (Homesteads.Current.Offers(lot)!=null || Grand59(lot));
        // Nobody pays for a mansion to sleep on the grass: where the map shows no house of its own, a new one is put up with the deed.
        bool Grand59(int lot)=>lot<land.lots.Length && Addresses.Current && Array.Exists(Addresses.Current.list,a=>a.lot==lot && a.deed==Deed56.Yard && a.grade==Grade59);
        const Grade Grade59=Conclusion.World.Grade.Mansion;
        public bool Bare56(int lot)=>Array.IndexOf(realty.bare,lot)>=0;
        bool IEstateWorld.Tell(string key,string text) { if(Online(key) is not {} f) return false; Say(f,text); return true; }
        void IEstateWorld.Keep() { EstateRevision++; SaveSoon(); if(stop56>0 && --stop56==0) throw new InvalidOperationException("stopped in the middle of a deal"); }
        // Only for the tests: the world falls after so many steps.
        internal int stop56;
        [Serializable] sealed class Chronicle { public string title="", owner=""; public EstateData estate=new(); public BuildData[] buildings={}; public CraftData[] crafts={}; public PlotData[] plots={}; }
        string IEstateWorld.Describe(Title56 t)
        {
            var d=new SaveData(); CaptureBuildings(d); var h=registry.Home(t.who); var e=EstateOfKey(h.key); if(e==null) return null;
            var mine=new HashSet<string>(buildings.Where(b=>b.Lot==e.Lot).Select(b=>b.name));
            return JsonUtility.ToJson(new Chronicle{title=t.id,owner=h.id,estate=Array.Find(CaptureEstates(),x=>x.lot==e.Lot),buildings=Array.FindAll(d.buildings,b=>mine.Contains(b.id)),crafts=Array.FindAll(d.crafts,c=>mine.Contains(c.place)),plots=Array.FindAll(CapturePlots(),p=>mine.Contains(p.id))});
        }

        // ------------------------------------------------------------ a deal in the world
        void IEstateWorld.Leave(Title56 t,Household56 who,bool bare)
        {
            var a=registry.Of(t.address); var e=EstateOfKey(who.key); if(e==null) return;
            if(a.deed==Deed56.Field)
            {
                foreach(var b in buildings.FindAll(b=>b.Lot==e.Lot && land.At(a.lot).Holds(b.transform.position,-.5f))) Salvage(b,e,who,true);
                e.Fields=e.Fields.Where(i=>i!=a.lot).ToArray(); EstateRevision++; BuildRevision++; Overflow(e,who); return;
            }
            int lot=a.deed==Deed56.Yard?a.lot:Lands.Flat+registry.FlatIndex(a.id)*Lands.Doors+t.unit;
            if(e.Lot==lot) MoveHome(e,Lands.Room+who.room,who);
        }
        void IEstateWorld.Enter(Title56 t,Household56 who)
        {
            var a=registry.Of(t.address); var e=EstateOfKey(who.key); if(e==null) return;
            if(a.deed==Deed56.Field)
            {
                if(Array.IndexOf(e.Fields,a.lot)<0) e.Fields=e.Fields.Append(a.lot).ToArray();
                var l=land.At(a.lot); var rule=Array.Find(farm.build.list,b=>b.station && b.kind==SiteKind.Field);
                if(!buildings.Exists(b=>b.Field && l.Holds(b.transform.position)))
                { var at=land.Rest(new Vector3(l.at.x,0,l.at.y)); Open(Put(rule,rule.id+"-"+(++built),at,l.turn,Seconds,Seconds,e.Lot)); Physics.SyncTransforms(); }
                EstateRevision++; BuildRevision++; Roused(e.Lot); return;
            }
            MoveHome(e,a.deed==Deed56.Yard?a.lot:Lands.Flat+registry.FlatIndex(a.id)*Lands.Doors+t.unit,who);
        }
        void Roused(int lot) { foreach(var r in family) if(r.Lot==lot) r.Brain?.Orders.ConditionsChanged(); }

        // The chest, the family and everything that can be carried go along. Walls stay where they stand, with their levels and doors.
        internal void MoveHome(Estate e,int to,Household56 h)
        {
            int old=e.Lot; if(old==to) return;
            string key=KeyOf(e);
            foreach(var f in Fighters)
            {
                if(f.Gone) continue;
                if(f.Seat && f.Seat.Lot==old) StandUp(f);
                if(f.Work && f.Work.Lot==old) { if(f==Hero) StopWork(); else Halt(f.guest); }
            }
            bool room=Lands.IsRoom(old);
            // Fields beside the yard go along only when the new house still has a right to them: the registry decides that afterwards.
            foreach(var b in buildings.FindAll(b=>b.Lot==old))
            {
                bool inside=room || land.At(old).Holds(b.transform.position,-1);
                if(room || !inside || Personal(b) || !b.Ready) { if(inside) { Salvage(b,e,h,room || Personal(b)); continue; } b.Rehome(to); continue; }
                Strip56(b,e,h);
            }
            // Whoever stands under the roof that is no longer his, friend or owner, finds himself before the door.
            var gate=room?DoorOf(old):null; var yard=room?default:GateOf(old);
            foreach(var f in Fighters) if(!f.Gone && (room?Lands.RoomAt(f.Place)==old:House.Around(f.Place) is {} roof && roof.Lot==old)) Place(f.Body,room?Outside(gate):yard);
            foreach(var g in absent) if(room?Lands.RoomAt(g.at)==old:House.Around(g.at) is {} roof2 && roof2.Lot==old) g.at=room?Outside(gate):yard;
            e.Lot=to; if(e.Owner==Owner) HomeLot=to;
            e.Raid=new RaidData{last=Days};
            if(!room && !Lands.IsRoom(to)) { }
            if(!Lands.IsRoom(to))
            {
                Inherit(to,e);
                if(!Indoors59(to)) PlaceChest(to);
            }
            else { Lay(to); Furnish56(to); }
            foreach(var r in family)
            {
                if(r.Lot!=old) continue;
                r.Bed=null; r.Seat=null; r.Lot=to; r.Household=HouseholdOf(to);
                var l=land.At(to); var at=Lands.IsRoom(to)?Lands.CellOf(to)+new Vector3(r.feminine?-.8f:.8f,0,-.6f):land.Rest(new Vector3(l.gate.x+l.inward.x*3+(r.feminine?.6f:-.6f),0,l.gate.y+l.inward.y*3));
                if(NavMesh.SamplePosition(at,out var ground,5,NavMesh.AllAreas)) r.GetComponent<NavMeshAgent>().Warp(ground.position);
                r.Brain?.Orders.ConditionsChanged();
            }
            MoveIn(to);
            // Everybody has a bed.
            if(!Lands.IsRoom(to))
            {
                var bed=Array.Find(farm.build.list,b=>b.station && b.kind==SiteKind.Bed);
                for(int have=CountOf(bed,to);bed!=null && have<2;have++) if(Room(to,bed) is {} place) Open(Put(bed,bed.id+"-"+(++built),place.at,place.turn,Seconds,Seconds,to)); else break;
            }
            if(room) Unlay(old);
            Overflow(e,h);
            EstateRevision++; BuildRevision++; KinRevision++; VenueRevision++;
        }
        // The chest, two beds and a table stand in the house that came with the yard, not on the grass before it.
        bool Indoors59(int lot)
        {
            Physics.SyncTransforms();
            if(buildings.Find(b=>b.Lot==lot && b.Ready && b.House) is not {} home) return false;
            var room=home.House.transform; bool chest=buildings.Exists(b=>b.Lot==lot && b.Rule.gift);
            foreach(var (id,x,z,turn) in new[]{("Chest",-3.05f,1.95f,0f),("Bed",2.65f,1.94f,0f),("Bed",2.65f,-1.94f,180f),("Table",-.15f,1.75f,0f),("Seat",-.15f,.92f,0f)})
            {
                var rule=id=="Chest"?Array.Find(farm.build.list,b=>b.gift):Array.Find(farm.build.list,b=>b.id==id); if(rule==null || !rule.look || id=="Chest" && chest) continue;
                var at=room.TransformPoint(new Vector3(x,.02f,z)); var q=room.rotation*Quaternion.Euler(0,turn,0);
                if(Physics.CheckBox(at+Vector3.up*(rule.size.y/2+.2f),new Vector3(rule.size.x/2-.08f,rule.size.y/2-.1f,rule.size.z/2-.08f),q,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) continue;
                Open(Put(rule,rule.id+"-"+(++built),at,q.eulerAngles.y,Seconds,Seconds,lot)); Physics.SyncTransforms(); if(id=="Chest") chest=true;
            }
            return chest;
        }
        static Item? Known56(string s)=>Enum.TryParse<Item>(s,out var i) && i<Item.Count?i:null;
        void Locker(Household56 h,Item i,int n)
        {
            if(n<=0) return; var list=h.locker.ToList(); int at=list.FindIndex(a=>a.item==i.ToString());
            if(at<0) list.Add(new Amount{item=i.ToString(),n=n}); else { var a=list[at]; a.n+=n; list[at]=a; } h.locker=list.ToArray();
        }
        void Keep56(Estate e,Household56 h,Item i,int n) { if(n>0 && !e.Store.Add(i,n)) Locker(h,i,n); }
        // What no longer fits into the smaller chest waits in the store of the inn.
        void Overflow(Estate e,Household56 h)
        {
            for(var i=Item.Count-1;i>=0 && e.Store.Used>e.Store.Capacity;i--)
                while(e.Store[i]>0 && e.Store.Used>e.Store.Capacity) { int n=Math.Min(e.Store[i],i==Item.Coin?e.Store[i]:10); e.Store.Take(i,n); if(i==Item.Coin) h.coins+=n; else Locker(h,i,n); }
        }
        // What lies in a workshop and on a field belongs to whoever has worked there.
        void Strip56(Building b,Estate e,Household56 h)
        {
            foreach(var s in b.Rooms.Append(b.Site)) if(s && s.Shop!=null) { foreach(var p in s.Shop.Belongs()) Keep56(e,h,p.item,p.n); s.Shop.See(new CraftData{left=0},null); s.Shop.Clear(); }
            if(b.Site && b.Site.Plot!=null) Reap56(b.Site,e,h);
            foreach(var p in b.Brought) Keep56(e,h,p.item,p.n);
            b.Owe(Array.Empty<Price>()); if(b.Improving) { foreach(var p in b.Next.cost) Keep56(e,h,p.item,p.n); b.Begin(0,0); }
            if(VenueAt(b) is {} v) { h.coins+=Mathf.Max(0,v.Data.till); v.Data.till=0; venues.Remove(v); VenueRevision++; }
            if(b.Slots>0) e.Store.Grow(-b.Slots);
            if(b.Site && b.Site.FoodStore==e.Store) b.Site.FoodStore=null;
        }
        void Reap56(WorldSite s,Estate e,Household56 h)
        {
            var d=s.Plot.Capture(s.name); var crop=farm.garden.Of(s.Plot.Crop);
            if(s.Plot.Stage is Phase.Ready or Phase.Harvesting) Keep56(e,h,s.Plot.Crop,Mathf.Max(1,Mathf.RoundToInt(crop.yield*(float)(1-s.Plot.Labour/Math.Max(1,s.Plot.Duration)))));
            else if(s.Plot.Stage is Phase.Growing or Phase.Sowing) Keep56(e,h,crop.seed,crop.sown);
            d.stage=0; d.labour=0; d.remainder=0; s.Plot.Restore(d); s.Refresh(Seconds,farm);
        }
        // A thing that is taken along comes back as the whole of its material. What the inn has lent stays there.
        void Salvage(Building b,Estate e,Household56 h,bool whole)
        {
            Strip56(b,e,h); if(b.Slots>0) e.Store.Grow(b.Slots);
            if(!b.Rule.gift && !b.name.StartsWith("Inn-") && !b.Planned)
            {
                foreach(var p in b.Rule.Cost) Keep56(e,h,p.item,whole?p.n:Mathf.FloorToInt(p.n*farm.build.refund));
                for(int i=0;i<b.Level;i++) foreach(var p in b.Rule.steps[i].cost) Keep56(e,h,p.item,whole?p.n:Mathf.FloorToInt(p.n*farm.build.refund));
            }
            if(VenueAt(b) is {} v) { venues.Remove(v); VenueRevision++; }
            bool ready=b.Ready; int slots=b.Slots; Remove(b); if(!ready && slots>0) { }
        }
        // The new owner gets what stands there. A house that only stood for the picture becomes a real one on the same spot.
        void Inherit(int lot,Estate e)
        {
            var stands=buildings.FindAll(b=>b.Lot==lot);
            foreach(var b in stands) { if(b.Ready && b.Slots>0) e.Store.Grow(b.Slots); if(b.Site && b.Site.kind==SiteKind.Pantry) b.Site.FoodStore=e.Store; }
            if(Homesteads.Current)
            {
                bool grand=ReadyHouse(lot) && Grand59(lot); var old=ReadyHouse(lot)?Homesteads.Current.Offers(lot):null; Vector3 at=default; float turn=0;
                if(old) { at=old.transform.position; turn=old.transform.eulerAngles.y; }
                Homesteads.Current.Clear(lot);
                if(Array.IndexOf(realty.bare,lot)<0) realty.bare=realty.bare.Append(lot).ToArray();
                var rule=Array.Find(farm.build.list,x=>x.id==HouseId);
                if(!old && grand && rule!=null && rule.look && !stands.Exists(b=>b.House) && Room(lot,rule) is {} free)
                {
                    Open(Put(rule,rule.id+"-"+(++built),Footing(rule,free.at,free.turn),free.turn,Seconds,Seconds,lot)); Physics.SyncTransforms();
                }
                if(old && rule!=null && rule.look && !stands.Exists(b=>b.House))
                {
                    float face=turn-rule.turn; var spot=land.Rest(at-Quaternion.Euler(0,face,0)*rule.shift);
                    bool fits=true; for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2) fits&=land.At(lot).Holds(spot+Quaternion.Euler(0,face,0)*new Vector3(rule.size.x/2*x,0,rule.size.z/2*z),-.6f);
                    if(!fits && Room(lot,rule) is {} place) { spot=place.at; face=place.turn; }
                    Open(Put(rule,rule.id+"-"+(++built),Footing(rule,spot,face),face,Seconds,Seconds,lot));
                    Physics.SyncTransforms();
                }
            }
        }
        internal Vector3 GateOf(int lot) { var l=land.At(lot); return land.Rest(new Vector3(l.gate.x-l.inward.x*1.5f,0,l.gate.y-l.inward.y*1.5f)); }

        // ------------------------------------------------------------ what is closed while a deal goes on
        string Sealed(int lot)
        {
            if(!Market56 || registry==null || registry.OnLot(lot) is not {} t) return null;
            return t.busy!=""?"Зараз триває угода":registry.AuctionOn(t.id)!=null?"Двір на торгах: нічого не можна ставити чи розбирати":null;
        }
        // Where this guest is at home now: in his own place, or with friends who have given him the key of the chest.
        internal Estate HomeNow(Visitor v,Leave56 need=Leave56.Store)
        {
            var own=EstateOf(v); if(!Market56 || registry==null) return own;
            int here=LotUnder(v.transform.position);
            return here>=0 && own?.Lot!=here && (registry.RightsOn(here,v.Key)&need)!=0 && EstateAt(here) is {} theirs?theirs:own;
        }
        internal int LotUnder(Vector3 p)=>Lands.Beyond(p)?Lands.RoomAt(p):land?land.LotAt(p):-1;
        bool May(Visitor v,WorldSite s)
        {
            if(!Market56 || registry==null || s.Lot<0) return false;
            var need=s.kind switch{SiteKind.Pantry=>Leave56.Store,SiteKind.Bed or SiteKind.Seat=>Leave56.Live,_=>Leave56.Work};
            return (registry.RightsOn(s.Lot,v.Key)&need)!=0;
        }

        // ------------------------------------------------------------ time
        double realtyLook;
        void RealtyTick()
        {
            if(registry==null || !realty.market) return;
            // Real seconds, never the speed of the game. A frame that hung for long is not the players' fault.
            registry.Tick(Math.Min(Time.unscaledDeltaTime,.5));
            RoomTick();
        }
        static Effort? EffortOf(Feat f)=>f switch{Feat.Harvest=>Effort.Harvest,Feat.Errand or Feat.Embassy=>Effort.Errand,Feat.Bandit=>Effort.Defence,Feat.House=>Effort.Building,_=>null};
        internal void Toiled(Fighter f,Effort what,string about,int worth=1) { if(registry!=null && realty.market && f!=null && !f.Gone) registry.Act(f.Key,what,about,worth); }
    }
}
