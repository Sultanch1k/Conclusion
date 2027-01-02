using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Conclusion.World
{
    // The coins of whoever offers lie with the fair until he is answered. The seller may ask for more once, and then the buyer decides.
    [Serializable] public sealed class HorseOffer { public int id, lot, coins, ask; public string who="", name="", seller="", sellerName=""; public double until; }
    // Two people beside each other. Every change makes a new version and takes both words back: one agrees only to what he has seen.
    [Serializable] public sealed class HorseDeal { public int id, version=1, coinsA, coinsB, days=3, bond; public bool rent, okA, okB; public string a="", aName="", b="", bName=""; public HorseData horseA=new(), horseB=new(); public int idA, idB; }
    // The horse lives with the tenant. Here is what it was when it went away, so that the owner gets it back even if the tenant never comes again.
    [Serializable] public sealed class HorseRent { public int id, bond; public string who="", name="", tenant="", tenantName=""; public HorseData horse=new(); public double until; }
    // A number without a horse: somebody has it in his drawer, or sells it.
    [Serializable] public sealed class Plate59
    {
        public int code, price; public string who="", name="";
        // The series of the world, and the royal one of the test shop.
        public const int Royal=10000;
        public static string Word(int v)=>v<=0?"без номера":v>Royal?$"КОР-{v-Royal:00}":$"КР-{v:0000}";
        public static string Kind(int v)=>v>Royal?"королівська серія":v is 7 or 1648 or 1234?"особливий":v<10?"перша десятка":v.ToString("0000").Distinct().Count()==1?"повтор":v%1000==0?"круглий":v<100?"низький":"звичайний";
    }

    public enum DealAct { Haggle=1, Drop, Yes, Ask, Propose=10, Mine, Coins, Days, Bond, Agree, Leave, PlateOff=20, PlateOn, PlateSell, PlateTake, Loan=25, Close, Return, Test=30, Refund }

    // The second market: haggling over the stand, an exchange, a short lease, numbers, paying by parts. Everything here happens in one piece or not at all.
    public sealed partial class HamletServer
    {
        public HorseOffer[] Bids59=>firmLand.offers;
        public HorseRent[] Rents=>firmLand.rents;
        public Plate59[] Plates=>firmLand.plates;
        public HorseDeal DealOf(Fighter f)=>Array.Find(firmLand.deals,d=>Visiting?d.aName==Self2 || d.bName==Self2:d.a==KeyOf59(f) || d.b==KeyOf59(f));
        public bool Mine(HorseOffer o)=>Visiting?o.name==Self2:o.who==Myself;
        public bool ToMe(HorseOffer o)=>Visiting?o.sellerName==Self2:o.seller==Myself;
        public bool Mine(Plate59 p)=>Visiting?p.name==Self2:p.who==Myself;
        public bool IsA(HorseDeal d)=>Visiting?d.aName==Self2:d.a==Myself;
        public bool Lets(HorseRent r)=>Visiting?r.name==Self2:r.who==Myself;
        string KeyOf59(Fighter f)=>f==Hero?Myself:f.Key;
        Fighter Here59(string key)=>Fighters.Find(x=>!x.Gone && KeyOf59(x)==key);
        void Tell59(string key,string text) { if(Here59(key) is {} f) Say(f,text); }
        public static int Op(DealAct what,int arg=0)=>(int)what+arg*32;
        void Changed59() { FolkRevision++; SaveSoon(); }

        // Null when it may change hands.
        public string Held59(Fighter f,HorseData h)
        {
            if(h==null) return "Такого коня немає"; var s=f.Stable;
            return h.lent?"Це кінь заїзду":h.rent>0?"Це орендований кінь":h.test?"Тестовий кінь Королівської конюшні не переходить до інших":h.Taken?$"{h.name} на штрафній стайні":h.Sick?$"{h.name} поранений":h.loan>0?$"{h.name} ще не виплачений":
                h.cargo.Length>0?"Спершу спорожніть сакви":s.letter>0 || s.course>=0 || s.Tries?"Спершу закінчіть почате":HorseOwed(h)>0?$"За коня {h.name} є борг у касі":null;
        }
        static HorseData Of59(Fighter f,int id)=>id<=0?null:Array.Find(f.Stable.horses,h=>h.id==id);
        // Out of one stable, into the other. The tax and the brand begin anew, the number and the story stay with the horse.
        void Hand59(Fighter from,Fighter to,HorseData h,int price)
        {
            if(HorseOf(from)==h) from.Dismount();
            if(h.Here) from.Bag.Take(Item.Horse,1); h.stored=false; Drop(from.Stable,h);
            Passed59(h,from.Name,price); h.brand=0; h.until=0; h.trust=0; h.bought=h.paid=FolkDays; h.cost=price>0?price:h.cost;
            to.Stable.gifted=true; Return56(to); to.Bag.Add(Item.Horse,1); Put(to.Stable,h);
        }
        internal void Passed59(HorseData h,string who,int price) { h.past=(h.past ?? Array.Empty<string>()).Append($"{who}, день {FolkDays+1}"+(price>0?$", {price} монет":"")).TakeLast(12).ToArray(); }

        // ------------------------------------------------------------ every request of this market
        string ServeDeal(Fighter f,int op,int n,out bool ok)
        {
            ok=false; if(op<0) return null; var what=(DealAct)(op%32); int arg=op/32; var s=f.Stable; var me=KeyOf59(f);
            var p=NearestStation(f.Place); bool fair=p!=null && Vector3.Distance(f.Place,NeighbourNamed(p.keeper) is {} k && k?k.transform.position:SpotOf(p))<Folk.reach+14;
            if(what<=DealAct.Ask || what>=DealAct.PlateOff && what!=DealAct.Return) if(!fair) return "Це роблять на поштовій станції";
            switch(what)
            {
                // -------------------------------------------- the stand
                case DealAct.Haggle:
                {
                    var l=Array.Find(firmLand.lots,x=>x.id==arg); if(l==null || l.won) return "Цього коня вже забрали";
                    if(l.who=="" || l.who==me) return "Тут не торгуються"; if(n<1 || n>=l.price) return $"Назвіть менше за {l.price}";
                    if(firmLand.offers.Any(o=>o.lot==l.id && o.who==me)) return "Ваша пропозиція вже чекає";
                    if(StallLacks(f,1+firmLand.offers.Count(o=>o.who==me)) is {} full) return full;
                    if(HorseRight(f,LineOf(l.horse),p.side) is {} no) return no;
                    if(!f.Bag.Take(Item.Coin,n)) return $"Потрібно монет: {n}";
                    firmLand.offers=firmLand.offers.Append(new HorseOffer{id=++firmLand.dealId,lot=l.id,coins=n,who=me,name=f.Name,seller=l.who,sellerName=l.name,until=Seconds+Horses.haggle*86400}).ToArray();
                    Tell59(l.who,$"{f.Name} дає {n} за коня {l.horse.name}. Відповісти можна на станції: «Торг»"); Changed59(); ok=true; return $"{n} монет лежать у ярмарку, доки вам не відповіли";
                }
                case DealAct.Drop:
                {
                    var o=Array.Find(firmLand.offers,x=>x.id==n); if(o==null || o.who!=me && o.seller!=me) return null;
                    Refund59(o,o.who==me?null:$"{f.Name} не погодився на {o.coins}. Монети повернуто"); ok=true; return o.who==me?$"Повернуто {o.coins} монет":"Відмовлено";
                }
                case DealAct.Ask:
                {
                    var o=Array.Find(firmLand.offers,x=>x.id==arg); var l=o==null?null:Array.Find(firmLand.lots,x=>x.id==o.lot); if(l==null || o.seller!=me) return null;
                    if(n<=o.coins || n>l.price) return $"Назвіть від {o.coins+1} до {l.price}";
                    o.ask=n; o.until=Math.Max(o.until,Seconds+86400); Tell59(o.who,$"{f.Name} просить {n} за коня {l.horse.name}"); Changed59(); ok=true; return $"Ви просите {n}";
                }
                case DealAct.Yes:
                {
                    var o=Array.Find(firmLand.offers,x=>x.id==n); var l=o==null?null:Array.Find(firmLand.lots,x=>x.id==o.lot); if(l==null || l.won) return "Пропозиції вже немає";
                    int price;
                    if(o.seller==me) { if(arg!=o.coins) return "Ціна змінилася, гляньте ще раз"; price=o.coins; }
                    else if(o.who==me && o.ask>0) { if(arg!=o.ask) return "Ціна змінилася, гляньте ще раз"; price=o.ask; if(!f.Bag.Take(Item.Coin,price-o.coins)) return $"Потрібно ще монет: {price-o.coins}"; }
                    else return null;
                    int cut=Mathf.Max(1,Mathf.RoundToInt(price*Horses.cut)); Collect(StateOf(p.side),cut); HorsePay(l.who,price-cut);
                    firmLand.offers=firmLand.offers.Where(x=>x!=o).ToArray(); foreach(var x in firmLand.offers.Where(x=>x.lot==l.id).ToArray()) Refund59(x,$"Коня {l.horse.name} продано іншому. Ваші монети повернуто");
                    Passed59(l.horse,l.name,price); Tell59(l.who,$"{l.horse.name} проданий: +{price-cut} монет"); l.who=o.who; l.name=o.name; l.price=price; l.won=true; l.horse.cost=price; l.horse.trust=0;
                    Tell59(o.who,$"{l.horse.name} ваш! Заберіть його на будь-якій станції: «Торг»"); Changed59(); ok=true; return o.seller==me?null:"Домовились";
                }
                // -------------------------------------------- face to face
                case DealAct.Propose:
                {
                    var o=Fighters.Find(x=>!x.Gone && x!=f && SlotOf59(x)==n); if(o==null || Vector3.Distance(o.Place,f.Place)>Near59) return "Підійдіть ближче одне до одного";
                    if(DealOf59(me)!=null) return "Спершу закінчіть попередню угоду"; if(DealOf59(KeyOf59(o))!=null) return $"{o.Name} зараз домовляється з іншим"; if(f.Helpless || o.Helpless) return "Зараз не вийде";
                    firmLand.deals=firmLand.deals.Append(new HorseDeal{id=++firmLand.dealId,a=me,aName=f.Name,b=KeyOf59(o),bName=o.Name,rent=arg==1}).ToArray();
                    Say(o,arg==1?$"{f.Name} пропонує вам коня в оренду":$"{f.Name} пропонує обмін конями"); Changed59(); ok=true; return null;
                }
                case DealAct.Leave:
                {
                    if(DealOf59(me) is not {} d) return null; Undeal(d,d.a==me?d.b:d.a,$"{f.Name} відмовився від угоди"); ok=true; return null;
                }
                case DealAct.Mine: case DealAct.Coins: case DealAct.Days: case DealAct.Bond:
                {
                    if(DealOf59(me) is not {} d) return null; bool first=d.a==me;
                    if(what==DealAct.Mine)
                    {
                        if(d.rent && !first) return "Коня дає той, хто здає"; var h=Of59(f,n); if(n>0 && Held59(f,h) is {} no) return no;
                        var seen=h==null?new HorseData():Clone59(h); if(first) { d.idA=n; d.horseA=seen; } else { d.idB=n; d.horseB=seen; }
                    }
                    else if(what==DealAct.Coins) { n=Mathf.Clamp(n,0,Horses.dearest); if(d.rent && first) return "Платить той, хто бере"; if(first) d.coinsA=n; else d.coinsB=n; }
                    else { if(!d.rent || !first) return null; if(what==DealAct.Days) d.days=Mathf.Clamp(n,1,Horses.rentDays); else d.bond=Mathf.Clamp(n,0,Horses.dearest); }
                    d.version++; d.okA=d.okB=false; Changed59(); ok=true; return null;
                }
                case DealAct.Agree:
                {
                    if(DealOf59(me) is not {} d) return null; if(n!=d.version) return "Умови змінилися, гляньте ще раз";
                    if(d.a==me) d.okA=true; else d.okB=true; ok=true; if(!d.okA || !d.okB) { Changed59(); return "Чекаємо на другого"; }
                    if(Strike59(d) is {} bad) { d.okA=d.okB=false; d.version++; Changed59(); Tell59(d.a,bad); if(d.b!=me) Tell59(d.b,bad); ok=false; return d.a==me?null:bad; }
                    return null;
                }
                case DealAct.Return:
                {
                    var h=Of59(f,n); var r=h==null?null:Array.Find(firmLand.rents,x=>x.id==h.rent); if(r==null) return null;
                    if(s.letter>0 || s.course>=0) return "Спершу закінчіть почате"; RentBack(r,f); ok=true; return null;
                }
                // -------------------------------------------- numbers
                case DealAct.PlateOff:
                {
                    var h=Of59(f,n); if(h==null || h.number<1 || h.brand==0 || h.lent || h.rent>0) return null; if(firmLand.plates.Count(x=>x.who==me)>=Horses.drawer) return $"У шухляді місце на {Horses.drawer} номерів";
                    if(!f.Bag.Take(Item.Coin,Horses.numbers[0])) return $"Потрібно монет: {Horses.numbers[0]}"; int fresh=FreeNumber(); if(fresh==0) return "Вільних номерів немає";
                    int was=h.number; h.number=fresh; firmLand.numbers=firmLand.numbers.Append(fresh).ToArray(); firmLand.plates=firmLand.plates.Append(new Plate59{code=was,who=me,name=f.Name}).ToArray();
                    Changed59(); ok=true; return $"{Plate59.Word(was)} у вашій шухляді, {h.name} має {Plate59.Word(fresh)}";
                }
                case DealAct.PlateOn:
                {
                    var h=Of59(f,n); var x=Array.Find(firmLand.plates,q=>q.code==arg && q.who==me && q.price==0); if(h==null || x==null || h.brand==0 || h.lent || h.rent>0 || h.Taken) return null;
                    if(!f.Bag.Take(Item.Coin,Horses.numbers[0])) return $"Потрібно монет: {Horses.numbers[0]}"; int was=h.number; h.number=arg;
                    firmLand.plates=firmLand.plates.Where(q=>q!=x).ToArray();
                    // An ordinary number goes back to the book, a rare one into the drawer.
                    if(was>0) { if(was<Plate59.Royal && NumberPrice(was)==Horses.numbers[0]) firmLand.numbers=firmLand.numbers.Where(v=>v!=was).ToArray(); else firmLand.plates=firmLand.plates.Append(new Plate59{code=was,who=me,name=f.Name}).ToArray(); }
                    Changed59(); ok=true; return $"{h.name}: {Plate59.Word(arg)}";
                }
                case DealAct.PlateSell:
                {
                    var x=Array.Find(firmLand.plates,q=>q.code==arg && q.who==me); if(x==null || n<0 || n>Horses.dearest) return null; if(arg>Plate59.Royal) return "Тестова серія не продається";
                    x.price=n; Changed59(); ok=true; return n==0?"Знято з торгу":$"{Plate59.Word(arg)} на торзі за {n}";
                }
                case DealAct.PlateTake:
                {
                    var x=Array.Find(firmLand.plates,q=>q.code==arg); if(x==null || x.price<1 || x.who==me) return "Номер уже продано"; if(x.price!=n) return "Ціна змінилася";
                    if(firmLand.plates.Count(q=>q.who==me)>=Horses.drawer) return $"У шухляді місце на {Horses.drawer} номерів"; if(!f.Bag.Take(Item.Coin,x.price)) return $"Потрібно монет: {x.price}";
                    int cut=Mathf.Max(1,Mathf.RoundToInt(x.price*Horses.cut)); Collect(StateOf(p.side),cut); HorsePay(x.who,x.price-cut); Tell59(x.who,$"{Plate59.Word(arg)} продано: +{x.price-cut} монет");
                    x.who=me; x.name=f.Name; x.price=0; Changed59(); ok=true; return $"{Plate59.Word(arg)} у вашій шухляді";
                }
                // -------------------------------------------- by parts
                case DealAct.Loan:
                {
                    if(!Horses.loans || !Market56) return "Розстрочки тут немає"; if((uint)n>=(uint)Horses.lines.Length) return null; var l=Horses.lines[n]; if(!Lends59(l) || !Stocked(l,p)) return "Такого коня в розстрочку не дають";
                    if(s.horses.Any(x=>x.loan>0) || firmLand.lots.Any(x=>x.who==me && x.horse.loan>0)) return "Одна розстрочка за раз"; if(StallLacks(f) is {} full) return full; if(HorseRight(f,l,p.side) is {} no) return no; if(!InStock(l)) return "Цього сезону такого коня вже продано"; if(!f.Bag.Fits(Item.Horse,1)) return "Немає місця в наплічнику";
                    var (first,part,all)=LoanOf(l,f,p.side); if(!f.Bag.Take(Item.Coin,first)) return $"Потрібно монет: {first}";
                    s.gifted=true; Return56(f); f.Bag.Add(Item.Horse,1); Collect(StateOf(p.side),first/10); Sold59(f,l);
                    var h=Born(l.id,0); h.cost=all; Mark58(h); h.loan=all-first; h.loanPart=part; h.loanDue=realty.clock+7*realty.day; Put(s,h); Changed59(); ok=true; return $"{h.name} ваш. Ще {h.loan} монет: по {part} на тиждень у касі";
                }
                case DealAct.Close:
                {
                    var h=Of59(f,n); if(h==null || h.loan<1) return null; if(!f.Bag.Take(Item.Coin,h.loan)) return $"Потрібно монет: {h.loan}"; Collect(StateOf(p.side),h.loan/10); h.loan=h.loanPart=0; h.loanDue=0; Changed59(); ok=true; return $"{h.name} повністю ваш";
                }
                case DealAct.Test: return Royal59(f,n,out ok);
                case DealAct.Refund: return Unroyal59(f,n,out ok);
            }
            return null;
        }
        internal const float Near59=12;
        internal static int SlotOf59(Fighter f)=>f.guest?f.guest.Slot:0;
        HorseDeal DealOf59(string key)=>Array.Find(firmLand.deals,d=>d.a==key || d.b==key);
        static HorseData Clone59(HorseData h)=>JsonUtility.FromJson<HorseData>(JsonUtility.ToJson(h));
        void Undeal(HorseDeal d,string tell,string why) { firmLand.deals=firmLand.deals.Where(x=>x!=d).ToArray(); if(tell!=null) Tell59(tell,why); FolkRevision++; }
        void Refund59(HorseOffer o,string why) { firmLand.offers=firmLand.offers.Where(x=>x!=o).ToArray(); HorsePay(o.who,o.coins); if(why!=null) Tell59(o.who,why); Changed59(); }

        // Everything is looked at again, and only then anything moves. Null when it is done.
        string Strike59(HorseDeal d)
        {
            var a=Here59(d.a); var b=Here59(d.b); if(a==null || b==null) return "Другого вже немає"; if(a.Helpless || b.Helpless) return "Зараз не вийде"; if(Vector3.Distance(a.Place,b.Place)>Near59) return "Підійдіть ближче одне до одного";
            var ha=Of59(a,d.idA); var hb=Of59(b,d.idB); if(d.idA>0 && Held59(a,ha) is {} n1) return n1; if(d.idB>0 && Held59(b,hb) is {} n2) return n2;
            if(d.rent)
            {
                if(ha==null) return "Оберіть коня"; if(StallLacks(b) is {} full) return $"{b.Name}: {full}"; if(HorseRight(b,LineOf(ha),b.Side) is {} no) return $"{b.Name}: {no}"; if(!b.Bag.Fits(Item.Horse,1)) return $"{b.Name}: немає місця в наплічнику";
                if(!b.Bag.Take(Item.Coin,d.coinsB+d.bond)) return $"{b.Name}: потрібно монет {d.coinsB+d.bond}";
                int cut=d.coinsB>0?Mathf.Max(1,Mathf.RoundToInt(d.coinsB*Horses.cut)):0; Collect(StateOf(b.Side),cut); HorsePay(d.a,d.coinsB-cut);
                if(HorseOf(a)==ha) a.Dismount(); if(ha.Here) a.Bag.Take(Item.Horse,1); ha.stored=false; Drop(a.Stable,ha);
                var r=new HorseRent{id=d.id,who=d.a,name=d.aName,tenant=d.b,tenantName=d.bName,bond=d.bond,until=Seconds+d.days*86400,horse=Clone59(ha)}; firmLand.rents=firmLand.rents.Append(r).ToArray();
                ha.rent=r.id; ha.trust=0; b.Stable.gifted=true; Return56(b); b.Bag.Add(Item.Horse,1); Put(b.Stable,ha);
                Undeal(d,null,null); Changed59(); Say(a,$"{ha.name} в оренді у {b.Name} на {d.days} дн."); Say(b,$"{ha.name} ваш на {d.days} дн. Застава {d.bond} повернеться разом із конем"); return null;
            }
            if(ha==null && hb==null) return "Покладіть на стіл хоч одного коня";
            // How many each of them has when it is over.
            if(hb!=null && StallLacks(a,ha==null?1:0) is {} f1) return $"{a.Name}: {f1}"; if(ha!=null && StallLacks(b,hb==null?1:0) is {} f2) return $"{b.Name}: {f2}";
            if(hb!=null && HorseRight(a,LineOf(hb),a.Side) is {} r1) return $"{a.Name}: {r1}"; if(ha!=null && HorseRight(b,LineOf(ha),b.Side) is {} r2) return $"{b.Name}: {r2}";
            if(a.Bag[Item.Coin]<d.coinsA) return $"{a.Name}: потрібно монет {d.coinsA}"; if(b.Bag[Item.Coin]<d.coinsB) return $"{b.Name}: потрібно монет {d.coinsB}";
            if(hb!=null && !(ha!=null && ha.Here) && !a.Bag.Fits(Item.Horse,1)) return $"{a.Name}: немає місця в наплічнику"; if(ha!=null && !(hb!=null && hb.Here) && !b.Bag.Fits(Item.Horse,1)) return $"{b.Name}: немає місця в наплічнику";
            if(d.coinsA>0) a.Bag.Take(Item.Coin,d.coinsA); if(d.coinsB>0) b.Bag.Take(Item.Coin,d.coinsB);
            int Left(int coins) { if(coins<1) return 0; int cut=Mathf.Max(1,Mathf.RoundToInt(coins*Horses.cut)); Collect(StateOf(a.Side),cut); return coins-cut; }
            HorsePay(d.b,Left(d.coinsA)); HorsePay(d.a,Left(d.coinsB));
            // Both leave first, so that nobody is over his count for a moment.
            if(ha!=null) Hand59(a,b,ha,d.coinsB); if(hb!=null) Hand59(b,a,hb,d.coinsA);
            Undeal(d,null,null); Changed59(); foreach(var x in new[]{a,b}) Say(x,"Угоду закрито. Поставте тавро на станції"); return null;
        }

        // ------------------------------------------------------------ a lease ends
        void RentBack(HorseRent r,Fighter tenant)
        {
            firmLand.rents=firmLand.rents.Where(x=>x!=r).ToArray(); var h=r.horse; int harm=0;
            if(tenant!=null && Array.Find(tenant.Stable.horses,x=>x.rent==r.id) is {} now)
            {
                if(HorseOf(tenant)==now) tenant.Dismount(); Unload(tenant,now); if(now.Here) tenant.Bag.Take(Item.Horse,1); Drop(tenant.Stable,now); now.stored=false; now.trust=r.horse.trust; now.until=r.horse.until; now.brand=r.horse.brand; h=now;
                // What is broken is mended out of the bond, and no more than that.
                if(!h.Sick) harm=Mathf.Min(r.bond,new[]{HorseAct.Heal,HorseAct.Shoe,HorseAct.Tack}.Sum(w=>Mathf.Max(0,MendCost(h,w)-MendCost(r.horse,w)))); else { harm=r.bond; h.sick=FolkDays; }
                Say(tenant,harm==0?$"{h.name} повернувся до {r.name}. Заставу {r.bond} віддано":$"{h.name} повернувся до {r.name}. Із застави пішло на догляд {harm}, віддано {r.bond-harm}");
            }
            h.rent=0; HorsePay(r.tenant,r.bond-harm); HorsePay(r.who,harm); Home59(r,h); Changed59();
        }
        void Home59(HorseRent r,HorseData h)
        {
            int brand=h.brand;
            if(Here59(r.who) is {} owner)
            {
                h.bought=h.paid=FolkDays; if(Market56) h.until=Math.Max(h.until,realty.clock); bool room=owner.Stable.horses.Count(x=>x.Here && !x.lent)<owner.Stable.stalls && owner.Bag.Add(Item.Horse,1);
                if(!room) { h.stored=true; h.left=Market56?h.until-realty.clock:0; h.wait=FolkDays; } Put(owner.Stable,h); Say(owner,$"{h.name} повернувся з оренди"); return;
            }
            Stand(h,r.who,r.name,Mathf.Max(1,LineOf(h).price)); firmLand.lots[^1].won=true; h.brand=brand;
        }
        // It did not live to the end of the lease: the bond is the owner's.
        void RentLost(HorseData h)
        {
            if(h.rent==0 || Array.Find(firmLand.rents,x=>x.id==h.rent) is not {} r) return;
            firmLand.rents=firmLand.rents.Where(x=>x!=r).ToArray(); HorsePay(r.who,r.bond); Tell59(r.who,$"{h.name} загинув в оренді. Застава {r.bond} ваша"); h.rent=0; Changed59();
        }
        void MarketTick59()
        {
            foreach(var o in firmLand.offers.ToArray()) if(Seconds>=o.until || !Array.Exists(firmLand.lots,l=>l.id==o.lot && !l.won)) Refund59(o,"На вашу ціну не відповіли. Монети повернуто");
            foreach(var d in firmLand.deals.ToArray())
            {
                var a=Here59(d.a); var b=Here59(d.b);
                if(a==null || b==null || Vector3.Distance(a.Place,b.Place)>Near59*2) { Undeal(d,d.a,"Угоду скасовано: ви розійшлися"); Tell59(d.b,"Угоду скасовано: ви розійшлися"); }
            }
            foreach(var r in firmLand.rents.ToArray())
            {
                if(Seconds<r.until) continue; var t=Here59(r.tenant);
                // Nobody is thrown out of the saddle: an hour of the game to get down.
                if(t!=null && Seconds<r.until+3600 && (t.Rides || t.Stable.letter>0 || t.Stable.course>=0)) { if(r.until+3600-Seconds>3590) Say(t,$"Оренда коня {r.horse.name} скінчилася. Злізьте з нього"); continue; }
                if(t!=null && (t.Stable.letter>0 || t.Stable.course>=0)) { t.Stable.letter=0; if(t.Stable.course>=0) LeaveRace(t); }
                RentBack(r,t);
            }
            // Somebody came back long after the lease was over: the horse is with its owner already.
            foreach(var f in Fighters)
            {
                if(f.Gone) continue;
                foreach(var h in f.Stable.horses.Where(x=>x.rent>0 && !Array.Exists(firmLand.rents,r=>r.id==x.rent)).ToArray()) { if(HorseOf(f)==h) f.Dismount(); Unload(f,h); if(h.Here) f.Bag.Take(Item.Horse,1); Drop(f.Stable,h); Say(f,$"Оренда скінчилася, {h.name} уже в господаря"); SaveSoon(); }
                foreach(var h in f.Stable.horses) if(h.loan>0 && h.Here && Market56 && realty.clock>=h.loanDue+Horses.Lost*realty.day) { Seize(f,h,"розстрочку прострочено"); h.due+=h.loan; h.loan=h.loanPart=0; SaveSoon(); }
            }
        }

        // ------------------------------------------------------------ paying by parts [ПРОПОЗИЦІЯ], only for a test
        public bool Lends59(HorseLine l)=>Horses.loans && !l.Legend && !l.royal && l.tier is >=3 and <=6;
        // The first payment, every next one, all together.
        public (int first,int part,int all) LoanOf(HorseLine l,Fighter f,Side at)
        {
            int all=Mathf.CeilToInt(PriceFor(f,l,at)*(1+Horses.loanMore)), first=Mathf.CeilToInt(all*Horses.loanFirst), part=Mathf.CeilToInt((all-first)/(float)Horses.loanParts); return (first,part,all);
        }
        public int LoanOwed(HorseData h)=>Market56 && h.loan>0 && !h.Taken && RealtyNow>=h.loanDue?Mathf.Min(h.loan,h.loanPart):0;
        public int HorseDue(HorseData h)=>HorseOwed(h)+LoanOwed(h);

        // ------------------------------------------------------------ the royal stable: a shop of the test, nothing is ever charged
        // The server makes the receipt itself. A client can only ask, and the same receipt never gives a second horse.
        public const int Serie59=50;
        public static readonly int[] usd59={50,65,80};
        string Royal59(Fighter f,int line,out bool ok)
        {
            ok=false; if(!TestPlus) return "Королівська конюшня відкрита лише в тестовому режимі"; if((uint)line>=(uint)Horses.lines.Length || !Horses.lines[line].royal) return null; var l=Horses.lines[line];
            if(StallLacks(f) is {} full) return full+". Оплату не почато"; if(!f.Bag.Fits(Item.Horse,1)) return "Немає місця в наплічнику. Оплату не почато";
            int no=1+firmLand.royals.Count(r=>r.line==l.id); if(no>Serie59) return "Серію вичерпано";
            return Receipt59(f,new Royal59Data{receipt="test-"+Guid.NewGuid().ToString("N"),line=l.id,who=KeyOf59(f),serial=no},out ok);
        }
        internal string Receipt59(Fighter f,Royal59Data r,out bool ok)
        {
            ok=false; if(Array.Exists(firmLand.royals,x=>x.receipt==r.receipt)) return "Цю квитанцію вже видано"; if(r.who!=KeyOf59(f) || Horses.Of(r.line) is not {royal:true} l || StallLacks(f)!=null || !f.Bag.Add(Item.Horse,1)) return "Зараз не вийде";
            f.Stable.gifted=true; Return56(f); var h=Born(l.id,0); h.test=true; h.serial=r.serial; h.saddle=2; h.bridle=h.stirrup=h.gilt=true; h.plume=2; h.mane=3; h.trim=l.id=="Onyx"?5:7; h.brand=(int)f.Side+1; h.until=realty.clock+7*realty.day; Mark58(h); r.horse=h.id;
            firmLand.royals=firmLand.royals.Append(r).ToArray(); Put(f.Stable,h);
            if(!firmLand.numbers.Contains(Plate59.Royal+r.serial)) Numbered(h,Plate59.Royal+r.serial);
            Changed59(); ok=true; return $"{l.name} № {r.serial} з {Serie59} у вашій стайні. Тест: грошей не списано";
        }
        string Unroyal59(Fighter f,int id,out bool ok)
        {
            ok=false; var h=Of59(f,id); var r=Array.Find(firmLand.royals,x=>x.horse==id && x.who==KeyOf59(f) && !x.back); if(h==null || r==null || !h.test) return null; if(f.Stable.letter>0 || f.Stable.course>=0) return "Спершу закінчіть почате";
            if(HorseOf(f)==h) f.Dismount(); Unload(f,h); if(h.Here) f.Bag.Take(Item.Horse,1); Drop(f.Stable,h); Released(h); r.back=true; Changed59(); ok=true; return "Тестову покупку повернуто";
        }

        // ------------------------------------------------------------ the file and the letters
        static void Hide59(FirmsData d,string who)
        {
            d.offers=d.offers.Where(o=>o.who==who || o.seller==who).ToArray(); foreach(var o in d.offers) { if(o.who==who) o.name=Self2; if(o.seller==who) o.sellerName=Self2; o.who=o.seller=""; }
            d.deals=d.deals.Where(x=>x.a==who || x.b==who).ToArray(); foreach(var x in d.deals) { if(x.a==who) x.aName=Self2; else x.bName=Self2; x.a=x.b=""; }
            d.rents=d.rents.Where(r=>r.who==who || r.tenant==who).ToArray(); foreach(var r in d.rents) { if(r.who==who) r.name=Self2; if(r.tenant==who) r.tenantName=Self2; r.who=r.tenant=""; }
            d.plates=d.plates.Where(p=>p.who==who || p.price>0).ToArray(); foreach(var p in d.plates) { if(p.who==who) p.name=Self2; p.who=""; }
            d.royals=Array.Empty<Royal59Data>();
        }
        void RestoreDeals()
        {
            var g=firmLand; g.offers=Array.FindAll(g.offers ?? Array.Empty<HorseOffer>(),o=>o?.who!=null && o.coins>0); g.rents=Array.FindAll(g.rents ?? Array.Empty<HorseRent>(),r=>r?.horse!=null && r.id>0 && Horses.Of(r.horse.line)!=null && !double.IsNaN(r.until));
            g.plates=Array.FindAll(g.plates ?? Array.Empty<Plate59>(),p=>p?.who!=null && p.code>0); g.royals??=Array.Empty<Royal59Data>(); g.deals??=Array.Empty<HorseDeal>();
            // A talk does not outlive the evening.
            if(!Visiting) g.deals=Array.Empty<HorseDeal>();
        }
    }
    [Serializable] public sealed class Royal59Data { public string receipt="", line="", who=""; public int serial, horse; public bool back; }
}
