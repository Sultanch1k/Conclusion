using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    // The window of a shop, a tavern or a school: the owner sets it up here, everybody else buys here.
    public sealed partial class GameHud
    {
        string counterName;
        Venue Venue=>counterName==null?null:host.VenueNamed(counterName);
        void OpenVenue(WorldSite s) { counterName=s.name; Show(Panel.Venue); }
        int VenueSign() { var h=new HashCode(); h.Add(host.VenueRevision); foreach(var r in host.Household) h.Add(r.job); h.Add(host.HeroNear(Venue)); return h.ToHashCode(); }
        static Texture2D VenueIcon(UiKit kit,SiteKind k)=>kit.Of(k==SiteKind.Shop?"a_Market":k==SiteKind.Tavern?"Beer":"a_Book") ?? kit.Of(Item.Beer);

        void Run(Ledger act,Item item=Item.Count,int n=0,int price=0,AudioClip good=null)
        {
            var no=host.Counter(Me,Venue,act,item,n,price);
            Sound(no==null?good?good:kit.sounds.click:kit.sounds.error);
            if(no!=null) host.Report(no);
        }
        // Minus, a number and plus. With shift the step is ten times larger.
        void Dial(VisualElement parent,string value,Action<int> turn,string tip)
        {
            var box=parent.Box("row dial",true);
            box.tooltip=Tongue.Say(tip);
            void Knob(string text,int way)
            {
                var b=box.Add(new Button{focusable=false,text=text},"dial-knob");
                b.RegisterCallback<ClickEvent>(e=>turn(way*(e.shiftKey?10:1)));
                b.RegisterCallback<PointerEnterEvent>(_=>Sound(kit.sounds.hover,.6f));
            }
            Knob("−",-1);
            box.Text(value,"number dial-value");
            Knob("+",1);
        }
        static string FameWord(float f)=>f<15?"Про вас іще не чули":f<35?"Сусіди знають":f<60?"Добра слава":f<80?"Хвалять по всій окрузі":"Їдуть здалеку";

        void DrawVenue()
        {
            var v=Venue;
            if(v==null || !v.At) { page.Text("Заклад саме відчиняють. Зачекайте мить","note"); return; }
            var d=v.Data;
            bool mine=host.Ours(v.Lot);
            var top=page.Box("row market-top",true);
            top.Icon(VenueIcon(kit,v.Kind),"icon-l");
            var who=top.Box("grow venue-who",true);
            who.Text(v.Name+(mine?"":"  •  "+host.OwnerOf(v.Lot)),"name");
            var state=who.Text("","note");
            live.Add(()=>
            {
                bool open=host.OpenNow(v.Kind);
                string hours=$"{host.Opens(v.Kind):0}:00–{host.Closes(v.Kind):0}:00";
                state.Set(!open?$"Зараз зачинено, працює {hours}":d.keeper!=""?v.Kind==SiteKind.School?$"Урок веде {d.keeper}, до {host.Closes(v.Kind):0}:00":$"За прилавком {d.keeper}, відчинено до {host.Closes(v.Kind):0}:00":v.Kind==SiteKind.School?mine?"Уроків немає. Учіть самі або пошліть когось із рідних":"Уроків немає, нікому вчити":mine?"Зачинено: станьте за прилавок або пошліть когось із рідних":"Зачинено, за прилавком нікого немає");
                state.EnableInClassList("alert",open && d.keeper=="");
            });
            var trust=top.Box("trust folk-trust",true);
            trust.Text(FameWord(d.fame),"name");
            trust.Bar("green").Fill(d.fame/100);
            trust.Text($"Добра слава {d.fame:0} зі 100"+(d.graduates>0?$", випускників {d.graduates}":""),"note dark");
            Purse(top);
            if(mine) { Staff(v); if(v.Kind==SiteKind.School) DrawSchool(v); else DrawKeeping(v); }
            else if(v.Kind==SiteKind.School) DrawClass(v);
            else DrawBuying(v);
        }

        // Who stands behind the counter.
        void Staff(Venue v)
        {
            var row=page.Box("row folk-acts",true);
            row.Text(v.Kind==SiteKind.School?"Учителює:":"За прилавком:","note");
            foreach(var r in host.Household)
            {
                var kin=r;
                bool on=r.job==v.Kind;
                var b=Push(row,"action shop-tab"+(on?" strong":""),()=>
                {
                    bool ok=host.Command(Me,kin,on?host.WorkBefore(kin).ToString():v.Kind.ToString());
                    Heard(kin,ok);
                    if(!ok) Sound(kit.sounds.error);
                });
                b.Icon(Face(r),"icon-s");
                b.Text(on?r.Name+", щодня":"Послати:  "+r.Name,"name");
                b.tooltip=Tongue.Say($"Торгівля {host.LevelOf(r,Skill.Trade)} із {host.farm.levels.Length}. У решту часу працює, як раніше");
            }
            row.Text("або станьте туди самі","note gap");
        }

        void DrawKeeping(Venue v)
        {
            var d=v.Data;
            var columns=page.Box("row columns",true);
            var left=columns.Box("venue-side",true);
            left.Text(v.Kind==SiteKind.Shop?$"Зайнято полиць: {d.shelves.Length} із {host.ShelvesOf(v)}":$"Що подають. Місць за столами: {host.SeatsOf(v)}","subtitle");
            var list=left.Add(new ScrollView(ScrollViewMode.Vertical){horizontalScrollerVisibility=ScrollerVisibility.Hidden},"scroll");
            foreach(var s in d.shelves)
            {
                var w=s;
                var item=s.What;
                if(item==Item.Count) continue;
                int all=host.Store?[item] ?? 0, fair=host.Expected(v,item);
                var row=list.Box("row good ware",true);
                row.Icon(kit.Of(item),"icon-m");
                var name=row.Box("grow",true);
                name.Text(Labels.Name(item),"name");
                name.Text(s.has==0?all==0?"у скрині немає":"усе лишили собі":s.price>fair*1.15f?$"задорого, дають до {fair}":s.price<fair*.8f?$"дешево, дали б і {fair}":$"люди дають до {fair}","note"+(s.has==0 || s.price>fair*1.15f?" alert":""));
                var stock=row.Box("ware-n",true);
                stock.Text(s.has.ToString(),"number"+(s.has==0?" faint":""));
                stock.Text("на продаж","note");
                Dial(row,s.price.ToString(),by=>Run(Ledger.Put,item,w.keep,Mathf.Max(1,w.price+by)),"Ціна за штуку. Із Shift крок у десять разів більший");
                row.Icon(kit.Of(Item.Coin),"icon-xs");
                Dial(row,s.keep.ToString(),by=>Run(Ledger.Put,item,Mathf.Max(0,w.keep+by),w.price),"Скільки лишати вдома. Цього не продадуть");
                if(v.Kind==SiteKind.Shop) Push(row,"dial-knob drop",()=>Run(Ledger.Drop,item),"×").tooltip=Tongue.Say("Прибрати з полиці"); else row.Box("dial-gap",true);
            }
            if(d.shelves.Length==0) list.Text("Полиці порожні. Оберіть нижче, що продавати. Товар лежить у вашій скрині, на полиці його лише показують.","note");
            if(v.Kind==SiteKind.Shop && d.shelves.Length<host.ShelvesOf(v))
            {
                list.Text("Викласти на полицю","subtitle spaced");
                var grid=list.Box("grid",true);
                bool any=false;
                for(var i=(Item)0;i<Item.Count;i++)
                {
                    var item=i;
                    int n=host.Store?[i] ?? 0;
                    if(n==0 || !host.Sells(v,i) || v.Of(i)!=null) continue;
                    any=true;
                    var s=Push(grid,"slot goods",()=>Run(Ledger.Put,item,0,host.Expected(v,item),kit.sounds.item));
                    s.Icon(kit.Of(i),"slot-icon");
                    s.Text(n.ToString(),"slot-count");
                    s.tooltip=Tongue.Say($"{Labels.Name(i)}, люди дають до {host.Expected(v,i)}");
                }
                if(!any) grid.Text("У скрині немає нічого, що можна продати","note");
            }
            var right=columns.Box("venue-book",true);
            Day(right,v);
        }

        void Day(VisualElement right,Venue v)
        {
            var d=v.Data;
            var box=right.Box("section venue-till",true);
            var line=box.Box("row",true);
            line.Icon(kit.Of(Item.Coin),"icon-m");
            var sum=line.Box("grow",true);
            sum.Text(d.till.ToString(),"purse-number");
            sum.Text("у скриньці","note");
            var take=Push(line,"action strong",()=>Run(Ledger.Take,good:kit.sounds.coins),"Забрати виторг");
            take.SetEnabled(d.till>0);
            box.Text($"Монет сьогодні: {d.coins}, учора: {d.coinsBefore}. "+(v.Kind==SiteKind.School?$"Учнів: {d.guests}. Вибуло: {d.missed}.":$"Покупців: {d.guests}. Без покупки: {d.missed}."),"note");
            if(v.Kind==SiteKind.School) return;
            var o=d.order;
            if(o.who!="")
            {
                var want=right.Box("section row venue-order",true);
                want.Icon(kit.Of(o.What),"icon-l").Text("×"+o.n,"slot-count");
                var t=want.Box("grow folk-body",true);
                t.Text("Велике замовлення","name");
                t.Text($"{o.who} дасть монет: {o.pay}. У скрині {host.Store?[o.What] ?? 0} з {o.n}","note");
                var left=t.Text("","note");
                live.Add(()=>left.Set("Чекатиме ще "+host.Eta(o.until-host.Seconds)));
                Push(want,"action strong",()=>Run(Ledger.Deliver,good:kit.sounds.coins),"Віддати").SetEnabled((host.Store?[o.What] ?? 0)>=o.n);
            }
            var asked=new Dictionary<(Item,Outcome),int>();
            foreach(var e in d.book) if(e.How is Outcome.Missing or Outcome.Dear && e.What!=Item.Count) asked[(e.What,e.How)]=(asked.TryGetValue((e.What,e.How),out int n)?n:0)+1;
            void Asked(Outcome how,string title)
            {
                var row=(VisualElement)null;
                foreach(var p in asked)
                {
                    if(p.Key.Item2!=how) continue;
                    if(row==null) { right.Text(title,"subtitle venue-title"); row=right.Box("row venue-asked",true); }
                    var c=row.Box("venue-ask",true);
                    c.Icon(kit.Of(p.Key.Item1),"icon-s");
                    c.Text("×"+p.Value,"note dark");
                    c.tooltip=Tongue.Say(Labels.Name(p.Key.Item1));
                }
            }
            Asked(Outcome.Missing,"Питали, а в нас немає");
            Asked(Outcome.Dear,"Сказали, що задорого");
            right.Text("Книга дня","subtitle venue-title");
            var book=right.Add(new ScrollView(ScrollViewMode.Vertical){horizontalScrollerVisibility=ScrollerVisibility.Hidden},"scroll");
            if(d.book.Length==0) book.Text("Ще ніхто не приходив. Тут з’являться записи про відвідини.","note");
            for(int i=d.book.Length-1,k=0;i>=0 && k<14;i--,k++)
            {
                var e=d.book[i];
                int minute=(int)((e.at/60+480)%1440);
                var row=book.Box("row venue-line",true);
                row.Text($"{minute/60}:{minute%60:00}","note venue-hour");
                row.Text(e.who,"note dark grow");
                if(e.What!=Item.Count) row.Icon(kit.Of(e.What),"icon-xs");
                row.Text(e.How switch { Outcome.Sold=>$"×{e.n}  +{e.coins}", Outcome.Dear=>"задорого", Outcome.Missing=>"немає", _=>"зачинено" },"note "+(e.How==Outcome.Sold?"gain":"alert"));
            }
        }

        void DrawSchool(Venue v)
        {
            var d=v.Data;
            int seats=host.SeatsOf(v), fair=host.FairFee(v);
            var columns=page.Box("row columns",true);
            var left=columns.Box("venue-side",true);
            var list=left.Add(new ScrollView(ScrollViewMode.Vertical){horizontalScrollerVisibility=ScrollerVisibility.Hidden},"scroll");
            VisualElement Card(string icon,string name,string note)
            {
                var c=list.Box("row good school-row",true);
                c.Icon(kit.Of(icon) ?? kit.Of(Enum.TryParse<Item>(icon,out var i)?i:Item.Coin),"icon-l");
                var t=c.Box("grow folk-body",true);
                t.Text(name,"name");
                t.Text(note,"note");
                return c;
            }
            Card("a_Talk",$"Учнів {d.pupils} із {seats}",d.pupils==0?"Діти прийдуть, щойно почнеться перший урок":"Приходять щоранку, якщо є кому вчити").Box("school-bar",true).Bar("teal").Fill(d.pupils/(float)seats);
            Dial(Card("Coin","Плата за день науки",d.fee>fair*1.3f?$"Задорого: люди вважають справедливою плату {fair}":d.fee==0?"Вчите задарма. Слава росте, монет немає":$"Справедливою вважають плату {fair}"),d.fee.ToString(),by=>Run(Ledger.Fee,Item.Count,Mathf.Max(0,d.fee+by)),"Монет за одного учня на день");
            Dial(Card("a_Heart","Місця для вбогих",$"Їх учать без плати. Добра слава від них росте вдвічі швидше"),d.poor.ToString(),by=>Run(Ledger.Poor,Item.Count,Mathf.Max(0,d.poor+by)),"Скільки дітей учити задарма");
            Card("Candle",d.lit?"Сьогодні запалили свічку":"Свічку ще не запалили","Щодня одна зі скрині. При світлі краще вчаться, а слава школи зростає");
            Card("a_Orders",$"Випускників {d.graduates}","Кожен, хто вивчився, славить вашу школу. Ваш вплив в окрузі від цього росте");
            Card("a_Book",$"Ви й рідні вчитеся на {Mathf.RoundToInt(host.farm.venues.ownKin*(v.Level+1)*100)}% швидше","Поки діє школа, швидше йдуть і книжки вдома, і наука в писаря Луки");
            Day(columns.Box("venue-book",true),v);
        }

        void DrawClass(Venue v)
        {
            var d=v.Data;
            var box=page.Box("section venue-class",true);
            box.Text($"Тут учаться {d.pupils} із {host.SeatsOf(v)}, випускників {d.graduates}.","name");
            box.Text(d.fee==0?"Науку дають задарма.":$"Монет за день: {d.fee}. Місць для вбогих: {d.poor}.","note");
        }

        void DrawBuying(Venue v)
        {
            var d=v.Data;
            var list=page.Add(new ScrollView(ScrollViewMode.Vertical){horizontalScrollerVisibility=ScrollerVisibility.Hidden},"scroll trade");
            foreach(var s in d.shelves)
            {
                var w=s;
                var item=s.What;
                if(item==Item.Count || s.has<=0) continue;
                var row=list.Box("row good",true);
                var name=row.Box("row col-name",true);
                name.Icon(kit.Of(item),"icon-m");
                name.Text(Labels.Name(item),"name");
                row.Text("є "+s.has,"note col-n");
                row.Text($"у вас {host.Bag[item]}","note col-n");
                foreach(int n in new[]{1,5})
                {
                    int many=n, sum=n*s.price;
                    sum+=host.TaxOn(sum,host.StateAt(v.Lot));
                    var b=Push(row.Box("col-b",true),"action trade-button",()=>Run(Ledger.Buy,item,many,w.price,kit.sounds.coins),$"×{n}   {sum}",kit.sounds.click);
                    b.Icon(kit.Of(Item.Coin),"icon-xs coin");
                    b.SetEnabled(d.keeper!="" && s.has>=n && host.Bag[Item.Coin]>=sum);
                }
            }
            if(list.childCount==0) list.Text("Полиці порожні","note");
            page.Text("Монети йдуть господареві закладу. Що краще тут торгують, то більше людей приходить."+TaxNote(host.StateAt(v.Lot)),"note foot");
        }
    }
}
