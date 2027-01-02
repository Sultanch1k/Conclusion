using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Conclusion.World
{
    public enum EstateAct : byte { Enter, Exit, Inn, Buy, Sell, Unlist, MoveOut, Rent, Extend, GiveUp, Pay, Auto, Bid, Invite, Quit, Cash, Locker, Want }

    // A line of the public book: what stands at an address and what is done with it. No purses and no stores.
    [Serializable] public sealed class Row56 { public string id=""; public int unit=-1; public string state="", who="", home=""; public int price, rent, version, least, bids; public string deal=""; public double ends; public string[] goods={}; public string ruler=""; public bool house; internal int ver; }
    [Serializable] public sealed class Book56 { public int ver; public int[] bare={}; public Strip56[] strips={}; public Row56[] rows={}; }
    [Serializable] public sealed class Room56 { public int lot; public string name="", door=""; public byte rights; public bool own; }
    [Serializable] public sealed class Right56 { public string id="", address=""; public int unit=-1, version, debt, price, due, cap; public Hold hold; public byte stage; public double idle, late, until, deadline, next; public string cause="", state=""; public Permit56[] friends={}; public bool paused; }
    // What only this household is told.
    [Serializable] public sealed class Mine56
    {
        public double clock, day=86400; public string id="", inn="", key=""; public int coins, means, tally, points, fields, room; public bool known, auto, yard, old; public double active;
        public Right56[] rights={}; public Bill56[] bills={}; public Notice56[] notices={}; public Room56[] rooms={}; public Amount[] locker={}; public string[] wants={}; public Permit56[] guests={};
        public Near56[] near={};
    }
    [Serializable] public sealed class Near56 { public string id="", name=""; }
    [Serializable] public sealed class RoomLand { public BuildData[] buildings={}; public CraftData[] crafts={}; public EstateData[] estates={}; }

    public sealed partial class HamletServer
    {
        static HamletServer ruling;
        void OnEnable() { ruling=this; Conclusion.AI.NavMeshNeedTarget.Way=(a,to,path)=>ruling && ruling.Market56?ruling.Head(a,to,path):Conclusion.AI.NavMeshNeedTarget.Straight(a,to,path); }
        bool Restored56;
        Land outer56=new(); RoomLand inner56=new();

        internal RealtyData Public56()=>Market56?new RealtyData{market=true,bare=realty.bare}:new RealtyData();
        void SeeMarket() { if(Market56) SetUp(); }
        string IEstateWorld.Barred(Address a)=>a.deed==Deed56.Yard && Taken(a.lot)?"Цю землю вже обробляє "+(EstateAt(HolderOf(a.lot))?.Name ?? "інший господар"):null;

        void Joined(Visitor v)
        {
            var h=Lodge(v.Key,v.Name,v.Fighter.Side);
            var at=v.transform.position;
            if(Lands.Beyond(at))
            {
                int lot=Lands.RoomAt(at);
                if(lot>=0 && (registry.RightsOn(lot,v.Key)&Leave56.Enter)!=0) { Chamber(lot); Lay(lot); } else Place(v.Body,Outside(registry.DoorOf(h)));
            }
            registry.Unseen(h);
        }

        // ------------------------------------------------------------ doors
        // Which rooms behind this door are open to this household.
        internal List<Room56> RoomsOf(Household56 h)
        {
            var list=new List<Room56>(); if(h==null) return list;
            void Add(int lot,string name,Leave56 rights,bool own) { if((rights&Leave56.Enter)!=0 && DoorOf(lot) is {} a && !list.Exists(x=>x.lot==lot)) list.Add(new Room56{lot=lot,name=name,door=a.id,rights=(byte)rights,own=own}); }
            int seat=registry.Seat(h); if(Lands.IsRoom(seat)) Add(seat,Lands.IsFlat(seat)?land.At(seat).name:"Ваша кімната",(Leave56)31,true);
            foreach(var t in realty.titles) if(Array.Find(t.friends,f=>f.who==h.id) is {} p)
            {
                int lot; string who;
                if(t.id.StartsWith("R-")) { var k=registry.Home(t.id[2..]); if(k==null || registry.Seat(k)!=Lands.Room+k.room) continue; lot=Lands.Room+k.room; who=k.name; }
                else if(t.unit>=0) { lot=Lands.Flat+registry.FlatIndex(t.address)*Lands.Doors+t.unit; who=registry.Home(t.who)?.name; }
                else continue;
                Add(lot,"У гості: "+who,registry.RightsOn(lot,h.key),false);
            }
            return list;
        }
        internal string ThroughDoor(Fighter f,RoomDoor d)
        {
            if(registry==null || !d) return "Двері зачинено";
            if(d.Out) return Exit56(f,d.lot) ?? "Ви надворі";
            var list=RoomsOf(registry.ByKey(f.Key)).FindAll(r=>r.door==d.home.id);
            return list.Count==0?"За цими дверима у вас немає кімнати":Enter56(f,d,(list.Find(r=>r.own) ?? list[0]).lot);
        }
        bool Open56(WorldSite s)=>Visiting && mine56!=null && s && Array.Exists(mine56.rooms,r=>r.lot==s.Lot && !r.own && (r.rights&(byte)(s.kind==SiteKind.Pantry?Leave56.Store:s.kind==SiteKind.Bed?Leave56.Live:Leave56.Work))!=0);

        // ------------------------------------------------------------ requests
        readonly Dictionary<string,float> asked56=new();
        // For the tests.
        internal void Calm56(string key)=>asked56.Remove(key);
        internal int CountOfKind(SiteKind kind,int lot)=>Array.FindAll(sites,s=>s.Lot==lot && s.kind==kind).Length;
        internal SaveData CaptureForTest()=>Capture();
        public bool Realtor(EstateAct what,string id="",int a=0,int b=0,string text="")
        {
            if(!Active || !Market56) return false;
            long nonce=BitConverter.ToInt64(Guid.NewGuid().ToByteArray(),0);
            if(Visiting) { if(!Link.Current) return false; Link.Current.AskEstate(what,id,a,b,text,nonce); return true; }
            var said=ServeEstate(Hero,what,id,a,b,text,nonce); if(said.text!=null) Report(said.text); return said.ok;
        }
        bool Beside56(Fighter f,Address a) { var d=new Vector2(f.Place.x-a.at.x,f.Place.z-a.at.y); float r=Mathf.Max(a.half.x,a.half.y)+16; return d.sqrMagnitude<r*r; }
        // The book lies at every inn and in every house with flats. A yard is also bought at its own gate.
        bool AtBook(Fighter f,Address about)
        {
            if(about!=null && !Lands.Beyond(f.Place) && Beside56(f,about)) return true;
            foreach(var d in doors56) if(d && !d.Out && (about==null || d.home.side==about.side) && (d.transform.position-f.Place).sqrMagnitude<14*14) return true;
            return false;
        }
        internal Said ServeEstate(Fighter f,EstateAct what,string id,int a,int b,string text,long nonce)
        {
            if(!Market56 || registry==null || f==null || f.Gone || what>EstateAct.Want || id==null || id.Length>40 || text==null || text.Length>80) return "Зараз не вийде";
            var h=registry.ByKey(f.Key); if(h==null) return "Спершу запишіться в заїзді";
            if(f.Helpless) return "Ви поранені";
            // One after another: nobody reads and confirms faster than this.
            if(asked56.TryGetValue(f.Key,out float last) && Time.unscaledTime-last<.15f) return "Не так швидко";
            asked56[f.Key]=Time.unscaledTime;
            return registry.Once(f.Key,nonce,()=>Do());
            Said Do()
            {
                var t=registry.Title(id); var place=registry.Of(id) ?? registry.Of(t?.address);
                bool war=what is EstateAct.Buy or EstateAct.Sell or EstateAct.MoveOut or EstateAct.Rent or EstateAct.GiveUp;
                if(war && (Hunted(f) || Time.time-f.lastHarm<Peace56)) return "Спершу відбийтеся від ворогів";
                if(war && Raiding && RaidLot==(EstateOfKey(f.Key)?.Lot ?? -2)) return "Спершу відбийте напад на свій двір";
                if(what is EstateAct.Buy or EstateAct.Rent && !AtBook(f,place)) return "Підійдіть до цього місця або до дверей заїзду в цій країні";
                if(what==EstateAct.Bid && registry.Of(registry.Title(Array.Find(realty.auctions,x=>x.id==id)?.title)?.address) is {} sold && !AtBook(f,sold)) return "Ставку приймають біля самого двору або в заїзді цієї країни";
                switch(what)
                {
                    case EstateAct.Enter: { var d=doors56.Find(x=>!x.Out && x.home.id==id); var no=Enter56(f,d,a); return new Said(Lands.RoomAt(f.Place)==a,no); }
                    case EstateAct.Exit: { var no=Exit56(f,Lands.RoomAt(f.Place)); return no==null?new Said(true,null):no; }
                    case EstateAct.Inn:
                    {
                        if(registry.Of(id) is not {deed:Deed56.Inn} inn) return "Такого заїзду немає";
                        if(Fighters.Exists(x=>!x.Gone && Lands.RoomAt(x.Place)==Lands.Room+h.room)) return "Спершу вийдіть з кімнати";
                        if(h.known && !AtBook(f,inn)) return "Підійдіть до дверей цього заїзду";
                        bool first=!h.known; var said=registry.ChooseInn(h,id); if(!said.ok) return said;
                        Rehang(Lands.Room+h.room); if(first) Place(f.Body,Outside(inn)); return said;
                    }
                    case EstateAct.Buy: return registry.YardOf(h)==null && f==Hero && HomeLot<0?"Спершу переїдьте зі старого хутора до заїзду":registry.Buy(h,id,a);
                    case EstateAct.Sell: return registry.Sell(h,id,a,b);
                    case EstateAct.Unlist: return registry.Withdraw(h,id);
                    case EstateAct.MoveOut: if(id=="" && f==Hero && Hosted && HomeLot<0) return LeaveOldYard(h); return registry.MoveOut(h,id,a);
                    case EstateAct.Rent: return registry.Rent(h,id,a,b);
                    case EstateAct.Extend: return registry.Extend(h,id,a);
                    case EstateAct.GiveUp: return registry.GiveUp(h,id,a);
                    case EstateAct.Pay: return AtDesk(f)?PayAll(f,h,id,a):"Податки платять особисто, у касі біля заїзду";
                    case EstateAct.Auto: return registry.Auto(h,a!=0);
                    case EstateAct.Bid: return registry.Bid(h,id,a,b);
                    case EstateAct.Invite: return registry.Invite(h,id,(Leave56)(a&31),b,int.TryParse(text,out int weeks)?weeks:0);
                    case EstateAct.Quit: return registry.Quit(h,id);
                    case EstateAct.Cash:
                    {
                        int n=h.coins; if(n==0) return "У касі порожньо"; if(!f.Bag.Fits(Item.Coin,n)) return "Немає місця для монет";
                        f.Bag.Add(Item.Coin,registry.Withdraw(h)); return new Said(true,$"+{n} монет із каси");
                    }
                    case EstateAct.Locker: return Unlock56(f,h);
                    case EstateAct.Want: return registry.Want(h,id);
                }
                return "Зараз не вийде";
            }
        }
        // Everything that fits goes into the backpack, each thing leaves the store exactly once.
        Said Unlock56(Fighter f,Household56 h)
        {
            if(h.locker.Length==0) return "У сховищі порожньо";
            int got=0; var left=new List<Amount>();
            foreach(var x in h.locker)
            {
                var y=x; if(Known56(x.item) is not {} i) { left.Add(x); continue; }
                int n=(int)x.n; while(n>0 && !f.Bag.Fits(i,n)) n--; if(n>0) { f.Bag.Add(i,n); got+=n; y.n-=n; } if(y.n>=1) left.Add(y);
            }
            h.locker=left.ToArray(); ((IEstateWorld)this).Keep();
            return got>0?new Said(true,$"Забрано речей: {got}"+(left.Count>0?". Решта чекає, звільніть місце":"")):"Немає місця в наплічнику";
        }
        // The master of an old world leaves the first yard. Its people stay, his goods go with him.
        Said LeaveOldYard(Household56 h)
        {
            var goods=common; StopWork(); StandUp(Hero);
            outland=Array.Empty<int>(); h.kit=true; Lodge(Owner,Link.PlayerName,(Side)h.side); var e=EstateOfKey(Owner);
            for(var i=(Item)0;i<Item.Count;i++) { int n=goods[i]; if(n<=0) continue; goods.Take(i,n); if(i==Item.Coin) h.coins+=n; else { int k=n; while(k>0 && !e.Store.Fits(i,k)) k--; if(k>0) e.Store.Add(i,k); Locker(h,i,n-k); } }
            Place(Outside(registry.DoorOf(h))); EstateRevision++; BuildRevision++; KinRevision++; SaveSoon();
            return new Said(true,"Ви переїхали до заїзду. Речі, що не вмістилися, чекають у сховищі");
        }

        // ------------------------------------------------------------ the book and the private page
        readonly Dictionary<string,Row56> rows56=new(); int bookVer, bookSeen=-1; float bookLook; string bareSeen="";
        internal Book56 Book56(int since)
        {
            if(registry==null) return null;
            if(bookSeen!=registry.Revision+BuildRevision && Time.unscaledTime>=bookLook)
            {
                bookSeen=registry.Revision+BuildRevision; bookLook=Time.unscaledTime+2; bool any=false; int next=bookVer+1;
                foreach(var a in registry.All) for(int u=a.deed==Deed56.Flats?0:-1;u<(a.deed==Deed56.Flats?Lands.Doors:0);u++)
                {
                    var t=registry.TitleAt(a.id,u); var r=new Row56{id=a.id,unit=u,state=registry.StateOf(a,u),price=a.deed==Deed56.Yard?registry.Price(a):0,rent=registry.Due(a),ruler=StateAt(NearLot(a)),house=a.deed==Deed56.Yard && ((IEstateWorld)this).House(a)};
                    if(t!=null)
                    {
                        r.who=registry.Home(t.who)?.name ?? ""; r.home=t.who;
                        if(Array.Find(realty.offers,o=>o.title==t.id) is {} o) { r.deal=o.id; r.price=o.price; r.version=o.version; r.goods=((IEstateWorld)this).Works(a); }
                        if(registry.AuctionOn(t.id) is {} x) { r.deal=x.id; r.version=x.version; r.least=Registry.Least(x); r.bids=x.bids.Length; r.ends=x.ends; r.goods=x.goods; }
                    }
                    else if(a.deed==Deed56.Yard && Taken(a.lot)) { r.state="owned"; r.who=EstateAt(HolderOf(a.lot))?.Name ?? ""; }
                    else if(a.deed==Deed56.Yard && r.house) r.goods=((IEstateWorld)this).Works(a);
                    string key=a.id+"/"+u; r.ver=rows56.TryGetValue(key,out var old)?old.ver:0;
                    if(old==null || JsonUtility.ToJson(old)!=JsonUtility.ToJson(r)) { r.ver=next; rows56[key]=r; any=true; }
                }
                string bare=string.Join(",",realty.bare)+"/"+string.Join(",",realty.strips.Where(x=>x.until>realty.clock).Select(x=>x.id+x.who)); if(bare!=bareSeen) { bareSeen=bare; any=true; }
                if(any) bookVer=next;
            }
            return since==bookVer?null:new Book56{ver=bookVer,bare=realty.bare,strips=Array.FindAll(realty.strips,x=>x.until>realty.clock),rows=rows56.Values.Where(r=>r.ver>since).ToArray()};
        }
        internal Mine56 Mine56(Fighter f)
        {
            var h=registry?.ByKey(f.Key); if(h==null) return null;
            var m=new Mine56{clock=Math.Floor(realty.clock/5)*5,day=realty.day,id=h.id,inn=h.inn,coins=h.coins,means=registry.Means(h),tally=h.tally,points=h.points,known=h.known,auto=h.auto,active=h.active,locker=h.locker,wants=h.wants,room=Lands.Room+h.room,
                yard=registry.YardOf(h)!=null,old=f==Hero && HomeLot<0,fields=registry.FieldLimit(h),bills=registry.BillsOf(h),notices=realty.notices.Where(n=>n.who==h.id).Reverse().Take(20).ToArray(),rooms=RoomsOf(h).ToArray(),
                guests=Array.Find(realty.titles,t=>t.id=="R-"+h.id)?.friends ?? Array.Empty<Permit56>()};
            m.rights=registry.Of(h).Where(t=>t.address!="").Select(t=>new Right56{next=registry.NextBill(t),id=t.id,address=t.address,unit=t.unit,version=t.version,hold=t.hold,debt=registry.Debt(t),cap=registry.R.hourly?registry.Cap(registry.Of(t.address)):0,due=registry.Due(registry.Of(t.address)),price=Array.Find(realty.offers,o=>o.title==t.id)?.price ?? 0,
                stage=(byte)registry.RungOf(t),idle=Math.Floor(registry.Idle(t)*100)/100,late=Math.Floor(registry.Late(t)*100)/100,until=t.until,deadline=Math.Floor(registry.Deadline(t)/5)*5,cause=registry.Cause(t),state=t.review!=""?t.review:registry.AuctionOn(t.id)!=null?"на торгах":"",friends=t.friends,paused=t.paused}).ToArray();
            m.near=Fighters.Where(x=>!x.Gone && x!=f && (x!=Hero || Hosted)).Select(x=>registry.ByKey(x.Key)).Where(x=>x!=null).Select(x=>new Near56{id=x.id,name=x.name}).Concat(registry.Of(h).SelectMany(t=>t.friends).Concat(m.guests).Select(p=>registry.Home(p.who)).Where(x=>x!=null).Select(x=>new Near56{id=x.id,name=x.name})).GroupBy(x=>x.id).Select(g=>g.First()).ToArray();
            return m;
        }
        // What stands in the rooms this player may see: his own and the one he is in.
        internal RoomLand RoomLandFor(Visitor v)
        {
            int own=EstateOf(v)?.Lot ?? -1, here=Lands.RoomAt(v.transform.position);
            bool Sees(int lot)=>Lands.IsRoom(lot) && (lot==own || lot==here);
            if(!Lands.IsRoom(own) && here<0) return new RoomLand();
            var d=new SaveData(); CaptureBuildings(d,b=>b && Sees(b.Lot));
            return new RoomLand{buildings=d.buildings,crafts=d.crafts,estates=estates.Where(e=>Sees(e.Lot)).Select(e=>new EstateData{lot=e.Lot,name=e.Name}).ToArray()};
        }
        internal int RoomKey(Visitor v)=>HashCode.Combine(EstateOf(v)?.Lot ?? -1,Lands.RoomAt(v.transform.position));

        // ------------------------------------------------------------ on the player's computer
        Mine56 mine56; double mineAt; readonly Dictionary<string,Row56> seenRows=new();
        public int RealtyRevision { get; private set; }
        internal void See(Book56 b)
        {
            foreach(var r in b.rows) seenRows[r.id+"/"+r.unit]=r;
            realty.bare=b.bare; realty.strips=b.strips; RealtyRevision++;
        }
        // A strip of the common field that somebody else works on.
        internal bool Busy56(WorldSite s)=>Array.Find(realty.strips,x=>x.id==s.name) is {} x && mine56!=null && x.who!=mine56.id && (Visiting || x.until>realty.clock);
        internal void See(Mine56 m) { mine56=m; mineAt=Time.unscaledTimeAsDouble; RealtyRevision++; }
        internal void See(RoomLand l)
        {
            inner56=l; SeeEstates(outer56.estates.Concat(l.estates).ToArray());
            foreach(var b in buildings.ToArray()) if(Lands.IsRoom(b.Lot) && !Array.Exists(l.buildings,x=>x.id==b.name && x.estate==b.Lot+1)) Remove(b);
            SeeBuildings(l.buildings); OutfitAll(); SeeCrafts(outer56.crafts.Concat(l.crafts).ToArray());
        }
        internal RealtyRules Rules56=>farm.realty ?? (plain56??=new RealtyRules()); RealtyRules plain56;
        float mineLook;
        // The same page for the host's own hero, read from the book itself.
        public Mine56 Realty
        {
            get
            {
                if(!Market56) return null;
                if(!Visiting && Time.unscaledTime>=mineLook) { mineLook=Time.unscaledTime+.5f; var b=Book56(bookMine); if(b!=null) { bookMine=b.ver; foreach(var r in b.rows) seenRows[r.id+"/"+r.unit]=r; RealtyRevision++; } var m=Mine56(Hero); if(m!=null && (mine56==null || JsonUtility.ToJson(m)!=JsonUtility.ToJson(mine56))) RealtyRevision++; mine56=m; mineAt=Time.unscaledTimeAsDouble; }
                return mine56;
            }
        }
        int bookMine;
        public double RealtyClock=>mine56==null?0:mine56.clock+(Time.unscaledTimeAsDouble-mineAt);
        public Row56 RowOf(string id,int unit=-1)=>seenRows.TryGetValue(id+"/"+unit,out var r)?r:null;
        public IEnumerable<Row56> Rows=>seenRows.Values;
        public Address Addressed(string id)=>Addresses.Current?Addresses.Current.Of(id):null;
        // The address under the feet: a yard, a field, or a door with rooms behind it.
        public Address Here56()
        {
            if(!Market56 || Lands.Beyond(player.transform.position)) return null;
            foreach(var d in doors56) if(AtDoor(player.transform.position,d)) return d.home;
            var p=player.transform.position; int lot=land.LotAt(p);
            if(lot>=0) return Array.Find(Addresses.Current.list,a=>a.deed==Deed56.Yard && a.lot==lot);
            if(Array.Find(Addresses.Current.list,a=>a.deed==Deed56.Shop && a.added && (a.gate-new Vector2(p.x,p.z)).sqrMagnitude<9) is {} shop) return shop;
            return Array.Find(Addresses.Current.list,a=>a.deed is Deed56.Field && Mathf.Abs(a.at.x-p.x)<14 && Mathf.Abs(a.at.y-p.z)<14 && land.At(a.lot).Holds(p));
        }

        // ------------------------------------------------------------ the keeper of the server
        internal string Estates56(string[] part,string by,bool full)
        {
            if(!Market56 || registry==null) return "У цьому світі немає земельної книги";
            string P(int i)=>i<part.Length?part[i]:""; string Rest(int i)=>string.Join(" ",part.Skip(i));
            switch(P(1))
            {
                case "": case "info": return $"Родин {realty.homes.Length}, прав {realty.titles.Count(t=>t.address!="")}, оголошень {realty.offers.Length}, торгів {realty.auctions.Count(a=>!a.closed)}, на розгляді {realty.titles.Count(t=>t.review!="" && t.review!="room")}, день {realty.day:0} с";
                case "find": { var l=realty.homes.Where(h=>h.name.Contains(Rest(2),StringComparison.OrdinalIgnoreCase)).Take(8).Select(h=>$"{h.id} {h.name}: {string.Join(", ",registry.Of(h).Where(t=>t.address!="").Select(t=>t.id+" "+t.address+" "+registry.RungOf(t)))}"); var s=string.Join("; ",l); return s==""?"Не знайдено":s; }
                case "log": return string.Join("\n",realty.journal.Where(e=>P(2)=="" || e.who==P(2) || e.title==P(2)).TakeLast(12).Select(e=>$"{e.when} {e.what} {e.who} {e.title} {e.text} {(e.sum!=0?e.sum.ToString():"")}"));
                case "review": { var s=string.Join("; ",realty.titles.Where(t=>t.review!="" && t.review!="room").Select(t=>$"{t.id} {t.address}: {t.review}")); return s==""?"Справ немає":s; }
                case "pause": return full?registry.Halt(P(2),true,Rest(3),by).text:"Це може лише адміністратор";
                case "resume": return full?registry.Halt(P(2),false,Rest(3),by).text:"Це може лише адміністратор";
                case "back": case "stock": return full?registry.Judge(P(2),P(1),Rest(3),by).text:"Це може лише адміністратор";
                // Only for a trial world: the calendar of property runs faster.
                case "day": { if(!full) return "Це може лише адміністратор"; if(!double.TryParse(P(2),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out var d) || d<10 || d>86400) return "Вкажіть тривалість доби в секундах, від 10 до 86400"; registry.SetDay(d,by); return $"Доба обліку тепер {d:0} с"; }
                // estate plus H-0001 30: a subscription of the test provider, no money anywhere. 0 ends it, -1 pretends that the provider does not answer.
                case "plus": { if(!full) return "Це може лише адміністратор"; var h=registry.Home(P(2)); int.TryParse(P(3),out int n); return n<0?Doubt58(h,true)?"Стан підписки тепер невідомий":"Запису немає":Subscribe(h,n,by); }
                case "save": { var path=System.IO.Path.Combine(SaveFiles.Folder ?? Application.persistentDataPath,$"realty-{DateTime.Now:yyyyMMdd-HHmmss}.json"); System.IO.File.WriteAllText(path,JsonUtility.ToJson(realty,true)); return "Записано: "+System.IO.Path.GetFileName(path); }
            }
            return "estate info | find ім’я | log [id] | review | pause id причина | resume id причина | back id причина | stock id причина | day секунди | plus id дні | save";
        }
    }
}
