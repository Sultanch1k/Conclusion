using System;
using System.Collections.Generic;
using System.Linq;

namespace Conclusion.World
{
    // What the registry needs from the world around it. Tests give it a small world of paper.
    public interface IEstateWorld
    {
        // Coins the household carries. Nobody can be charged while he is away.
        int Coins(string key);
        bool Charge(string key,int coins);
        // The state that rules the address now, and what it gets.
        string Ruler(Address a);
        void Collect(string state,int coins);
        // What stands on a yard, in words, and how much building there has been: a changed yard is another bargain.
        string[] Works(Address a); int Stamp(Address a); bool House(Address a);
        // The household leaves the place or comes to it. Called once for every step of a deal.
        void Leave(Title56 t,Household56 who,bool bare); void Enter(Title56 t,Household56 who);
        string Describe(Title56 t);
        // False when he could not be told.
        bool Tell(string key,string text);
        void Keep();
        // Why this yard cannot be given to anybody, or null.
        string Barred(Address a);
    }
    public readonly struct Said { public readonly bool ok; public readonly string text; public Said(bool ok,string text) { this.ok=ok; this.text=text; } public static implicit operator Said(string no)=>new(false,no); }

    // Who has the right to what. It decides, counts and remembers; it moves nobody and draws nothing.
    public sealed partial class Registry
    {
        public readonly RealtyData D; public readonly RealtyRules R; readonly IEstateWorld w; readonly Dictionary<string,Address> map; public readonly Address[] All;
        public int Revision { get; private set; }
        // For the tests: the deal stops after this step as if the power had gone.
        public int StopAfter=-1;
        public sealed class Stopped : Exception { }
        public Registry(RealtyData d,RealtyRules r,Address[] all,IEstateWorld world) { D=d; R=r; w=world; All=all; map=all.ToDictionary(a=>a.id); if(D.day<=0) D.day=R.day; }
        public double Day=>D.day;
        public double Clock=>D.clock;
        public Address Of(string id)=>id!=null && map.TryGetValue(id,out var a)?a:null;
        static void Add<T>(ref T[] list,T x) { Array.Resize(ref list,list.Length+1); list[^1]=x; }
        string Id(string kind)=>kind+D.next++;
        void Touch() { Revision++; w.Keep(); }
        void Log(string what,string who,string title,string text,int sum=0)
        {
            Add(ref D.journal,new Entry56{n=D.next++,at=D.clock,when=DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"),what=what,who=who ?? "",title=title ?? "",text=text,sum=sum});
            if(D.journal.Length>4000) D.journal=D.journal[^3000..];
        }

        internal void Note58(Household56 h,string text) { Log("підписка",h.id,"",text); Touch(); }

        // ------------------------------------------------------------ households
        public Household56 Home(string id)=>string.IsNullOrEmpty(id)?null:Array.Find(D.homes,h=>h.id==id);
        public Household56 ByKey(string key)=>Array.Find(D.homes,h=>h.key==key);
        // A household gets its number once. The name, the seat in the game and the address may change, the number never does.
        public Household56 Enrol(string key,string name,Side side)
        {
            var h=ByKey(key);
            if(h!=null) { if(!string.IsNullOrEmpty(name) && h.name!=name) { h.name=name; Touch(); } return h; }
            h=new Household56{id="H-"+(D.rooms+1).ToString("0000"),key=key,name=name ?? "",side=(byte)side,room=D.rooms++,active=D.clock};
            h.inn=FirstInn(side)?.id ?? All.FirstOrDefault(a=>a.deed==Deed56.Inn)?.id ?? "";
            Add(ref D.homes,h); Log("родина",h.id,"","Записано в реєстр"); Touch(); return h;
        }
        // The first inn of the Sich stands a kilometre away from its people, beyond the Dnipro: a newcomer wakes in the second one.
        public Address FirstInn(Side side)=>Inns(side).OrderBy(a=>a.id=="З-06"?0:1).FirstOrDefault();
        public Address[] Inns(Side side)=>Array.FindAll(All,a=>a.deed==Deed56.Inn && a.side==side);
        public Said ChooseInn(Household56 h,string inn)
        {
            if(Of(inn) is not {deed:Deed56.Inn} a) return "Такого заїзду немає";
            h.inn=inn; h.known=true; Touch(); return new Said(true,"Ваша кімната тепер тут: "+a.name);
        }

        // ------------------------------------------------------------ rights
        public Title56 Title(string id)=>Array.Find(D.titles,t=>t.id==id);
        public Title56 TitleAt(string address,int unit=-1)=>Array.Find(D.titles,t=>t.address==address && t.unit==unit);
        public IEnumerable<Title56> Of(Household56 h)=>D.titles.Where(t=>h!=null && t.who==h.id);
        public Title56 YardOf(Household56 h)=>Of(h).FirstOrDefault(t=>Of(t.address).deed==Deed56.Yard);
        public Title56 FlatOf(Household56 h)=>Of(h).FirstOrDefault(t=>Of(t.address).deed==Deed56.Flats);
        public Title56[] FieldsOf(Household56 h)=>Of(h).Where(t=>Of(t.address).deed==Deed56.Field).ToArray();
        // Where the household lives: its yard, its flat, or the room at the inn that nobody can take away.
        public int Seat(Household56 h)=>YardOf(h) is {} y?Of(y.address).lot:FlatOf(h) is {} f?Lands.Flat+FlatIndex(f.address)*Lands.Doors+f.unit:Lands.Room+h.room;
        public int FlatIndex(string address)=>Array.FindIndex(Array.FindAll(All,a=>a.deed==Deed56.Flats),a=>a.id==address);
        // Which door leads to the home of this household.
        public Address DoorOf(Household56 h)=>YardOf(h) is {} y?Of(y.address):FlatOf(h) is {} f?Of(f.address):Of(h.inn);
        // The title of a lot, or the household whose room it is.
        public Title56 OnLot(int lot)
        {
            if(Lands.IsFlat(lot)) { var all=Array.FindAll(All,a=>a.deed==Deed56.Flats); int n=(lot-Lands.Flat)/Lands.Doors; return n<all.Length?TitleAt(all[n].id,(lot-Lands.Flat)%Lands.Doors):null; }
            var a=Array.Find(All,x=>x.lot==lot); return a==null?null:TitleAt(a.id);
        }
        public Household56 Keeper(int lot)=>Lands.IsInnRoom(lot)?Array.Find(D.homes,h=>h.room==lot-Lands.Room):OnLot(lot) is {} t?Home(t.who):null;
        // Rights of somebody on a lot: everything for the master, what the master has allowed for a friend, nothing for the rest.
        public Leave56 RightsOn(int lot,string key)
        {
            var k=Keeper(lot); if(k==null || key==null) return Leave56.None;
            if(k.key==key) return (Leave56)31;
            var h=ByKey(key); if(h==null) return Leave56.None;
            var list=Lands.IsInnRoom(lot)?Friends(k):OnLot(lot)?.friends;
            return list==null?Leave56.None:(Leave56)(Array.Find(list,f=>f.who==h.id && (f.until<=0 || f.until>D.clock))?.rights ?? 0);
        }
        // Guests of an inn room hang on a title that is made for them; it is never billed and never sold.
        Permit56[] Friends(Household56 h)=>Array.Find(D.titles,t=>t.id=="R-"+h.id)?.friends ?? Array.Empty<Permit56>();
        Title56 RoomTitle(Household56 h)
        {
            var t=Array.Find(D.titles,x=>x.id=="R-"+h.id);
            if(t==null) { t=new Title56{id="R-"+h.id,address="",who="",hold=Hold.Use,since=D.clock,review="room"}; Add(ref D.titles,t); }
            return t;
        }
        public Title56 HomeTitle(Household56 h)=>YardOf(h) ?? FlatOf(h) ?? RoomTitle(h);
        public Said Invite(Household56 h,string friend,Leave56 rights,int rent=0,int weeks=0)
        {
            var g=Home(friend); if(g==null || g==h) return "Такого гравця в реєстрі немає";
            if(h.coins<0 || rent<0 || rent>100000 || weeks<0 || weeks>52) return "Хибна умова";
            var t=HomeTitle(h); if(t.busy!="") return "Зараз триває угода";
            t.friends=Array.FindAll(t.friends,f=>f.who!=friend);
            if(rights!=Leave56.None) Add(ref t.friends,new Permit56{who=friend,rights=(byte)rights,rent=rent,until=weeks>0?D.clock+weeks*7*Day:0,paid=D.clock});
            Notify(g,rights==Leave56.None?$"{h.name}: ваші ключі відкликано":$"{h.name} запрошує вас до себе: {RightsText(rights)}"+(rent>0?$". Плата {rent} монет на тиждень":""),t.id);
            Log("дозвіл",h.id,t.id,g.id+" → "+(byte)rights,rent); Touch();
            return new Said(true,rights==Leave56.None?"Ключі відкликано":"Запрошено: "+g.name);
        }
        public static string RightsText(Leave56 r)=>r==Leave56.None?"нічого":string.Join(", ",new[]{(Leave56.Enter,"заходити"),(Leave56.Live,"ночувати"),(Leave56.Store,"користуватися скринею"),(Leave56.Build,"будувати"),(Leave56.Work,"працювати в полі")}.Where(x=>(r&x.Item1)!=0).Select(x=>x.Item2));
        // A friend goes away by himself.
        public Said Quit(Household56 g,string title)
        {
            var t=Title(title); if(t==null || !Array.Exists(t.friends,f=>f.who==g.id)) return "Ви тут і так не мешкаєте";
            t.friends=Array.FindAll(t.friends,f=>f.who!=g.id); Log("дозвіл",g.id,t.id,"пішов сам"); Touch(); return new Said(true,"Ви повернули ключі");
        }

        // ------------------------------------------------------------ money
        public int Means(Household56 h)=>h==null?0:Sum(h.coins,w.Coins(h.key));
        // First what lies at the office, then the purse.
        public bool Charge(Household56 h,int sum) { if(!Take(h,sum)) return false; Touch(); return true; }
        bool Take(Household56 h,int sum)
        {
            if(sum<0) return false; if(sum==0) return true;
            int desk=Math.Min(h.coins,sum), rest=sum-desk;
            if(rest>0 && !w.Charge(h.key,rest)) return false;
            h.coins-=desk; D.paidIn=Sum(D.paidIn,rest); return true;
        }
        void Give(Household56 h,int sum) { if(sum>0) h.coins=Sum(h.coins,sum); }
        static int Sum(int a,int b)=>(int)Math.Min(int.MaxValue,(long)a+b);
        void ToState(string state,int sum) { if(sum<=0) return; w.Collect(state,sum); D.toStates=Sum(D.toStates,sum); }
        // Coins of the registry that belong to somebody: nothing is made here and nothing disappears.
        public long Balance()=>D.homes.Sum(h=>(long)h.coins)+D.auctions.Sum(a=>a.bids.Sum(b=>(long)b.held))+D.works.Sum(o=>(long)o.held);
        public int Withdraw(Household56 h) { int n=h.coins; h.coins=0; D.paidOut=Sum(D.paidOut,n); if(n>0) { Log("каса",h.id,"","видано",n); Touch(); } return n; }

        // ------------------------------------------------------------ what it costs
        public int Price(Address a)=>R.price[(int)a.grade]+(a.deed==Deed56.Yard && w.House(a)?R.house:0);
        // For a week. By the hour it is the same sum in small parts.
        public int Due(Address a)=>R.hourly?(int)Math.Ceiling(R.hour[(int)a.grade]*168.0):R.due[(int)a.grade];
        // The debt at which the right is gone.
        public int Cap(Address a)=>(int)Math.Ceiling(R.hour[(int)a.grade]*(double)R.lastHour);
        public Offer56 OfferOn(string address) { var t=TitleAt(address); return t==null?null:Array.Find(D.offers,o=>o.title==t.id); }
        public Auction56 AuctionOn(string title)=>Array.Find(D.auctions,a=>a.title==title && !a.closed);
        // free, sale, owned, auction, review
        public string StateOf(Address a,int unit=-1)
        {
            var t=TitleAt(a.id,unit);
            return t==null?"free":t.review!=""?"review":AuctionOn(t.id)!=null?"auction":Array.Exists(D.offers,o=>o.title==t.id)?"sale":"owned";
        }

        // ------------------------------------------------------------ one request, one answer
        // The same request a second time gets the same answer and costs nothing.
        public Said Once(string key,long nonce,Func<Said> act)
        {
            if(nonce!=0 && Array.Find(D.answers,x=>x.who==key && x.nonce==nonce) is {} old) return new Said(old.ok,old.text);
            var said=act();
            if(nonce!=0)
            {
                Add(ref D.answers,new Answer56{who=key,nonce=nonce,ok=said.ok,text=said.text ?? ""});
                var mine=D.answers.Where(x=>x.who==key).ToArray();
                if(mine.Length>24) { var drop=mine[0]; D.answers=Array.FindAll(D.answers,x=>x!=drop); }
            }
            return said;
        }

        // ------------------------------------------------------------ from the country to the first owner
        public string WhyNotYard(Household56 h)
            => Of(h).Count(t=>Of(t.address).deed==Deed56.Yard)>=R.yards?"Двір у вас уже є. Спершу продайте його або переїдьте":D.works.Any(o=>o.to==h.id)?"Дочекайтеся кінця попередньої угоди":null;
        public Said Buy(Household56 h,string address,int price)
        {
            if(Of(address) is not {deed:Deed56.Yard} a) return "Це не продається";
            if(WhyNotYard(h) is {} no) return no;
            var t=TitleAt(address);
            if(t!=null)
            {
                var o=Array.Find(D.offers,x=>x.title==t.id);
                return o==null?"Двір уже має господаря":Accept(h,o.id,o.version,price);
            }
            if(w.Barred(a) is {} bar) return bar;
            if(price!=Price(a)) return $"Ціна вже інша: {Price(a)}";
            if(Means(h)<price) return $"Потрібно монет: {price}. У вас {Means(h)}";
            return Start(new Operation56{kind="first",title="",from="",to=h.id,sum=price,note=address});
        }
        public Said Sell(Household56 h,string title,int version,int price)
        {
            var t=Title(title);
            if(Mine(h,t,version) is {} no) return no;
            if(Of(t.address).deed!=Deed56.Yard) return "Продати можна лише власний двір";
            if(price<1 || price>1000000) return "Ціна від 1 до 1000000 монет";
            if(AuctionOn(t.id)!=null) return "Двір уже на торгах";
            var o=Array.Find(D.offers,x=>x.title==t.id);
            if(o==null) Add(ref D.offers,o=new Offer56{id=Id("O-"),title=t.id,by=h.id});
            o.price=price; o.version=D.next++; o.at=D.clock; o.works=w.Stamp(Of(t.address));
            Log("продаж",h.id,t.id,"Виставлено",price); Touch();
            return new Said(true,$"Виставлено за {price}. Після збору{(Debt(t)>0?" й боргу":"")} ви отримаєте {Net(t,price)}");
        }
        // What the seller really gets.
        public int Net(Title56 t,int price)=>Math.Max(0,price-Fee(price)-Debt(t));
        public int Fee(int price)=>(int)Math.Floor(price*(double)R.fee);
        public Said Withdraw(Household56 h,string title)
        {
            var t=Title(title); if(t==null || t.who!=h.id) return "Це не ваше право";
            if(t.busy!="") return "Угода вже триває";
            if(!Array.Exists(D.offers,o=>o.title==title)) return "Оголошення немає";
            D.offers=Array.FindAll(D.offers,o=>o.title!=title); Log("продаж",h.id,title,"Знято з продажу"); Touch(); return new Said(true,"Двір знято з продажу");
        }
        public Said Accept(Household56 h,string offer,int version,int price)
        {
            var o=Array.Find(D.offers,x=>x.id==offer); if(o==null) return "Оголошення вже немає";
            var t=Title(o.title); if(t==null || t.who!=o.by) return "Оголошення вже не чинне";
            if(t.who==h.id) return "Це ваш власний двір";
            if(t.busy!="") return "Цей двір саме купують";
            if(WhyNotYard(h) is {} no) return no;
            if(o.version!=version || o.price!=price) return $"Умови змінилися. Тепер ціна {o.price}";
            if(w.Stamp(Of(t.address))!=o.works) { o.works=w.Stamp(Of(t.address)); o.version=D.next++; Touch(); return "Двір перебудовано. Перегляньте його ще раз і підтвердьте"; }
            if(Means(h)<price) return $"Потрібно монет: {price}. У вас {Means(h)}";
            return Start(new Operation56{kind="sale",title=t.id,from=t.who,to=h.id,sum=price});
        }
        string Mine(Household56 h,Title56 t,int version)
            => t==null || t.who!=h.id?"Це не ваше право":t.version!=version?"Право вже змінилося. Відкрийте картку ще раз":t.busy!=""?"Зараз триває угода":t.review!=""?"Право на розгляді: "+t.review:null;
        // He goes back to the inn of his own will. Nothing of his is lost, the yard returns to the country.
        public Said MoveOut(Household56 h,string title,int version)
        {
            var t=Title(title); if(Mine(h,t,version) is {} no) return no;
            if(AuctionOn(t.id)!=null) return "Двір уже на торгах";
            if(Array.Exists(D.offers,o=>o.title==t.id)) return "Спершу зніміть двір з продажу";
            return Start(new Operation56{kind="leave",title=t.id,from=h.id,to="",sum=0});
        }

        // ------------------------------------------------------------ flats and fields
        public Said Rent(Household56 h,string address,int unit,int price)
        {
            if(Of(address) is not {} a || a.deed is not (Deed56.Flats or Deed56.Field)) return "Це не здається";
            bool flat=a.deed==Deed56.Flats;
            if(flat?(uint)unit>=Lands.Doors:unit!=-1) return "Такої квартири немає";
            if(TitleAt(address,unit)!=null) return flat?"Квартиру вже винайнято":"Поле вже має господаря";
            if(flat && !R.flatBesideYard && YardOf(h)!=null) return "У вас є власний двір";
            if(flat && Of(h).Count(t=>Of(t.address).deed==Deed56.Flats)>=R.flats) return "Одна квартира у вас уже є";
            if(!flat && FieldLimit!=null && FieldsOf(h).Length>=FieldLimit(h)) return YardOf(h)==null?"Поле дають до власного двору":"Ще одне поле дає краща хата";
            if(price!=Due(a)) return $"Плата вже інша: {Due(a)}";
            if(Means(h)<price) return $"Потрібно монет за перший тиждень: {price}";
            return Start(new Operation56{kind=flat?"lease":"field",title="",to=h.id,sum=price,note=address+"/"+unit});
        }
        // How many fields the house of this household allows.
        public Func<Household56,int> FieldLimit;
        public Said Extend(Household56 h,string title,int version)
        {
            var t=Title(title); if(Mine(h,t,version) is {} no) return no;
            if(t.until<=0) return "Це право без строку";
            if(Debt(t)>0) return "Спершу сплатіть борг";
            t.ending=false; t.until=Math.Min(t.until+R.weeks*7*Day,D.clock+3*R.weeks*7*Day); Log("оренда",h.id,t.id,"Продовжено"); Touch(); return new Said(true,"Оренду продовжено");
        }
        public Said GiveUp(Household56 h,string title,int version)
        {
            var t=Title(title); if(Mine(h,t,version) is {} no) return no;
            if(Of(t.address).deed is not (Deed56.Flats or Deed56.Field)) return "Для двору є продаж або переїзд";
            return Start(new Operation56{kind="return",title=t.id,from=h.id,to=""});
        }

        // ------------------------------------------------------------ a deal, step by step
        // 0 nothing is taken yet; 1 the coins are in the deal; 2 the old master has left; 3 the new one has come; 4 everybody has been paid; then it is over.
        Said Start(Operation56 o)
        {
            o.id=Id("D-"); o.at=D.clock;
            if(Title(o.title) is {} t) { if(t.busy!="") return "Зараз триває угода"; t.busy=o.id; }
            Add(ref D.works,o); Log("угода",o.to==""?o.from:o.to,o.title,o.kind+" почато",o.sum);
            return Go(o);
        }
        void Step(Operation56 o,int phase) { o.phase=phase; Touch(); if(StopAfter==phase) throw new Stopped(); }
        Said Go(Operation56 o)
        {
            var to=Home(o.to); var from=Home(o.from); var t=Title(o.title);
            if(o.phase==0)
            {
                if(StopAfter==0) throw new Stopped();
                if(to!=null && o.held==0 && o.sum>0 && !Take(to,o.sum)) { Cancel(o); return $"Потрібно монет: {o.sum}"; }
                o.held=to!=null?o.sum:0; Step(o,1);
            }
            if(o.phase==1)
            {
                if(t!=null && from!=null)
                {
                    w.Leave(t,from,o.bare);
                    // Old keys, bids on it, and everything sent before this moment are worth nothing now.
                    t.version=D.next++; t.friends=Array.Empty<Permit56>();
                    D.offers=Array.FindAll(D.offers,x=>x.title!=t.id);
                }
                Step(o,2);
            }
            if(o.phase==2)
            {
                if(to!=null)
                {
                    if(t==null)
                    {
                        var part=o.note.Split('/'); var a=Of(part[0]); int unit=part.Length>1?int.Parse(part[1]):-1;
                        t=new Title56{id=Id("T-"),address=a.id,unit=unit,hold=a.deed==Deed56.Yard?Hold.Own:a.deed==Deed56.Flats?Hold.Lease:Hold.Use,version=D.next++,busy=o.id};
                        o.title=t.id; Add(ref D.titles,t);
                    }
                    var home=Of(t.address);
                    t.who=to.id; t.since=D.clock; t.period=0; t.told=0; t.review=""; t.rent=Due(home);
                    t.until=home.deed==Deed56.Flats?D.clock+R.weeks*7*Day:0;
                    // A flat is given back when its tenant gets a yard of his own.
                    if(home.deed==Deed56.Yard && !R.flatBesideYard) foreach(var f in Of(to).Where(x=>x.hold==Hold.Lease).ToArray()) Drop(f,to);
                    w.Enter(t,to); to.active=D.clock;
                }
                else if(t!=null) { Forgive(t); D.titles=Array.FindAll(D.titles,x=>x!=t); }
                Step(o,3);
            }
            if(o.phase==3)
            {
                int left=o.held;
                if(t!=null && o.held>0)
                {
                    var a=Of(t.address);
                    if(from!=null)
                    {
                        int fee=Fee(o.sum); ToState(w.Ruler(a),Math.Min(left,fee)); left-=Math.Min(left,fee);
                        foreach(var b in Array.FindAll(D.bills,x=>x.who==from.id && x.title==t.id && x.left>0).OrderBy(x=>x.made)) { int n=Math.Min(left,b.left); b.left-=n; left-=n; b.paidTo=w.Ruler(a); ToState(b.paidTo,n); }
                        Give(from,left); o.paid=left;
                    }
                    else ToState(w.Ruler(a),left);
                }
                else if(o.held>0 && to!=null) Give(to,left);
                o.held=0;
                if(from!=null && t!=null) foreach(var b in D.bills) if(b.who==from.id && b.title==t.id) b.left=0;
                // The first week of a lease or of a field is paid together with the deal.
                if(t!=null && from==null && t.hold is Hold.Lease or Hold.Use && t!=null) { t.period=1; Add(ref D.bills,new Bill56{id=t.id+"/"+t.version+"/1",title=t.id,who=t.who,basis="Перший тиждень",period=1,sum=o.sum,left=0,made=D.clock,due=D.clock,to=w.Ruler(Of(t.address))}); }
                Step(o,4);
            }
            if(t!=null) { t.busy=""; }
            D.works=Array.FindAll(D.works,x=>x!=o);
            string where=Of(t?.address ?? o.note.Split('/')[0])?.name ?? "";
            string done=o.kind switch{"first"=>$"{where}: двір тепер ваш. Сплачено {o.sum}","sale" or "auction"=>$"{where}: двір тепер ваш. Сплачено {o.sum}","lease"=>$"{where}: ключ від квартири {t.unit+1} ваш. Перший тиждень сплачено","field"=>$"{where}: поле ваше, перший тиждень сплачено",_=>"Право повернуто. Ваші речі в кімнаті заїзду або у сховищі"};
            if(from!=null && o.kind is "sale" or "auction") Notify(from,$"{where} продано за {o.sum}. Після збору й боргу вам належить {o.paid} монет, вони чекають у вашій касі",t?.id);
            Log("угода",o.to==""?o.from:o.to,o.title,o.kind+" завершено",o.sum);
            if(t==null || D.titles.All(x=>x!=t)) Freed(Of(o.note!=""?o.note.Split('/')[0]:t?.address));
            Touch();
            return new Said(true,done);
            
        }
        void Cancel(Operation56 o)
        {
            if(o.held>0 && Home(o.to) is {} h) Give(h,o.held); o.held=0;
            if(Title(o.title) is {} t && t.busy==o.id) t.busy="";
            D.works=Array.FindAll(D.works,x=>x!=o); Log("угода",o.to,o.title,o.kind+" скасовано",o.sum); Touch();
        }
        void Drop(Title56 t,Household56 h) { Forgive(t); D.titles=Array.FindAll(D.titles,x=>x!=t); Log("оренда",h.id,t.id,"Квартиру повернуто"); Freed(Of(t.address)); }
        // A title that is gone leaves no debts behind.
        void Forgive(Title56 t) { foreach(var b in D.bills) if(b.title==t.id) b.left=0; }
        // After the power has come back. A deal without the coins is off, every other one is brought to its end.
        public int Recover()
        {
            int n=0;
            foreach(var o in D.works.ToArray()) { n++; Log("відновлення",o.to,o.title,$"{o.kind} з кроку {o.phase}"); if(o.phase==0 && o.held==0) Cancel(o); else Go(o); }
            return n;
        }

        // ------------------------------------------------------------ notices
        public void Notify(Household56 h,string text,string title=null)
        {
            if(h==null) return;
            Add(ref D.notices,new Notice56{n=D.next++,who=h.id,text=text,title=title ?? "",at=D.clock,seen=w.Tell(h.key,text)});
            var mine=D.notices.Where(x=>x.who==h.id).ToArray(); if(mine.Length>30) { var old=mine[0]; D.notices=Array.FindAll(D.notices,x=>x!=old); }
        }
        public Notice56[] Unseen(Household56 h) { var l=Array.FindAll(D.notices,x=>x.who==h.id && !x.seen); foreach(var x in l) x.seen=true; if(l.Length>0) Touch(); return l; }
        public Said Want(Household56 h,string what)
        {
            if(string.IsNullOrEmpty(what) || what.Length>24) return "Хибний запит";
            bool had=h.wants.Contains(what); h.wants=had?h.wants.Where(x=>x!=what).ToArray():h.wants.Append(what).Take(8).ToArray(); Touch();
            return new Said(true,had?"Більше не повідомлятимемо":"Повідомимо, щойно щось звільниться. Черга адресу не гарантує");
        }
        static string Wish(Address a)=>$"{(byte)a.side}:{(byte)a.grade}";
        void Freed(Address a) { if(a!=null) foreach(var h in D.homes) if(h.wants.Contains(Wish(a)) || h.wants.Contains(a.id)) Notify(h,"Звільнилося: "+a.name); }
    }
}
