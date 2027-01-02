using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    // The land book: what is his, what is free, what it costs, and the steps of every deal.
    public sealed partial class GameHud
    {
        int bookPage; string bookId; int bookUnit=-1; int bookKind=-1, bookSide=-1, bookPrice; bool bookFreeOnly=true; int bookShown=40;
        string sure56; float sureAt56=-10; int unseen56=-1; int ask56; Label bookBadge;
        static readonly string[] kinds56={"Хати","Садиби","Міські доми","Маєтки","Квартири","Заїзди","Заклади","Станції","Поля","Громадські лани"};
        static readonly (Leave56 right,string name)[] leaves56={(Leave56.Enter,"заходити"),(Leave56.Live,"жити"),(Leave56.Store,"скриня"),(Leave56.Build,"будувати"),(Leave56.Work,"працювати")};
        static string StateName(string s)=>s switch{"free"=>"вільно","sale"=>"продає власник","owned"=>"зайнято","auction"=>"торги","review"=>"на розгляді",_=>s};
        string Sum56(int n)=>n.ToString("N0",System.Globalization.CultureInfo.InvariantCulture).Replace(","," ")+" монет";
        // Days of the calendar of the book. In a trial world such a day is short.
        string Span56(double seconds)
        {
            double d=host.Realty?.day ?? 86400; double days=seconds/d;
            if(seconds<=0) return "зараз";
            return days>=1?$"{days:0.#} дн.":days*24>=1?$"{days*24:0.#} год":$"{Math.Max(1,days*1440):0} хв";
        }
        internal void OpenBook(string id,int unit=-1) { bookPage=1; bookId=id; bookUnit=unit; ask56=0; sure56=null; Show(Panel.Estate); Sound(kit.sounds.open); }
        int EstateSign()
        {
            var m=host.Realty; var s=new HashCode(); s.Add(host.RealtyRevision); s.Add(bookPage); s.Add(bookId); s.Add(bookUnit); s.Add(bookKind); s.Add(bookSide); s.Add(bookPrice); s.Add(bookFreeOnly); s.Add(bookShown); s.Add(ask56); if(host.FirmAt(host.Addressed(bookId)) is {} firm) { s.Add(host.FolkRevision); s.Add(JsonUtility.ToJson(host.StateOf(firm))); }
            s.Add(Time.unscaledTime-sureAt56<6?sure56:null); s.Add((int)(host.RealtyClock/Math.Max(1,(m?.day ?? 86400)/24/6))); s.Add(host.Here56()?.id); return s.ToHashCode();
        }
        // Money and land never change hands at one click: the second press repeats the sum.
        void Deal56(VisualElement row,string text,string confirm,Func<bool> act,bool strong=true,bool on=true)
        {
            bool now=sure56==confirm && Time.unscaledTime-sureAt56<6;
            var b=Push(row,strong?"action strong":"action",()=>
            {
                if(!now) { sure56=confirm; sureAt56=Time.unscaledTime; drawn=0; return; }
                sure56=null; bool ok=act(); Sound(ok?kit.sounds.coins:kit.sounds.error); drawn=0;
            },now?confirm:text);
            b.SetEnabled(on);
        }
        void DrawEstate()
        {
            var m=host.Realty; if(m==null) { page.Text("Земельна книга ще не відкрита.","note"); return; }
            var bar=page.Box("row tabs",true);
            int fresh=m.notices.Count(n=>!n.seen);
            string[] names={"Моє","Книга адрес","Звістки"};
            for(int i=0;i<3;i++) { int n=i; Push(bar,"action tab"+(bookPage==i?" on":""),()=>{ bookPage=n; bookId=null; drawn=0; },names[i]); }
            bar.Box("grow",true); bar.Text("У касі: "+Sum56(m.coins),"note dark");
            if(m.coins>0) Push(bar,"action",()=>Act56(EstateAct.Cash),"Забрати");
            if(bookPage==1 && bookId!=null) { DrawAddress(m); return; }
            var list=page.Add(new ScrollView(ScrollViewMode.Vertical){horizontalScrollerVisibility=ScrollerVisibility.Hidden},"scroll");
            if(bookPage==0) DrawMine(list,m); else if(bookPage==1) DrawBook(list,m); else foreach(var n in m.notices) { var c=list.Box("section page56",true); c.Text(n.text,"name"); c.Text(Span56(Math.Max(1,host.RealtyClock-n.at))+" тому","note"); }
            if(bookPage==2 && m.notices.Length==0) list.Text("Звісток немає.","note");
        }
        void Act56(EstateAct what,string id="",int a=0,int b=0,string text="") { bool ok=host.Realtor(what,id,a,b,text); Sound(ok?kit.sounds.done:kit.sounds.error); drawn=0; }

        void DrawMine(VisualElement list,Mine56 m)
        {
            // The room that nobody can take away.
            var inn=host.Addressed(m.inn); var c=list.Box("section page56",true);
            c.Text(m.old?"Ваш старий хутір":inn==null?"Кімнати ще немає":"Кімната: "+inn.name,"subtitle");
            c.Text(m.old?"Ви живете на хуторі з початку цього світу. Він не підлягає ні податку, ні торгам. За бажанням можна переїхати до заїзду.":"Безплатно й назавжди. Сюди ви повернетеся, хоч би що сталося з двором.","note");
            var r=c.Box("row fields",true);
            if(m.old) Deal56(r,"Переїхати до заїзду","Точно переїхати? Хутір залишиться порожнім",()=>host.Realtor(EstateAct.MoveOut));
            if(inn!=null) { Push(r,"action",()=>GoTo(new Vector3(inn.gate.x,0,inn.gate.y),inn.name),"Показати дорогу"); if(m.room>0) Friends56(c,m,m.id,m.guests,31); }
            if(m.locker.Length>0) { var l=c.Box("row",true); l.Text("У сховищі: "+string.Join(", ",m.locker.Take(6).Select(x=>$"{(Enum.TryParse<Item>(x.item,out var i)?Labels.Name(i):x.item)} {x.n:0}")),"note dark grow"); Push(l,"action",()=>Act56(EstateAct.Locker),"Забрати речі"); }
            foreach(var t in m.rights)
            {
                var a=host.Addressed(t.address); if(a==null) continue; var s=list.Box("section page56"+(t.stage>0 || t.debt>0?" rank mine":""),true);
                var top=s.Box("row",true); var body=top.Box("grow",true);
                body.Text(a.name+(t.unit>=0?$", квартира {t.unit+1}":""),"subtitle"); body.Text($"{kinds56[(int)a.grade]}  •  {(t.hold==Hold.Own?"власність":t.hold==Hold.Lease?"оренда":"користування")}{(t.state!=""?"  •  "+t.state:"")}","note dark");
                Push(top,"action",()=>{ bookPage=1; bookId=t.address; bookUnit=t.unit; drawn=0; },"Відкрити"); Push(top,"action",()=>GoTo(new Vector3(a.gate.x,0,a.gate.y),a.name),"Дорога");
                if(t.hold==Hold.Lease && t.until>0) s.Text("Договір діє ще "+Span56(t.until-host.RealtyClock),"note");
                if(a.deed==Deed56.Yard) Clock56(s,m,t);
                var bills=m.bills.Where(b=>b.title==t.id && b.left>0).ToArray();
                foreach(var b in bills) s.Text($"{b.basis}: лишилося {Sum56(b.left)} з {b.sum}, {(b.due>host.RealtyClock?"сплатити за "+Span56(b.due-host.RealtyClock):"прострочено "+Span56(host.RealtyClock-b.due))}, одержувач {(b.to==""?"громада краю":host.NameOfState(b.to))}","note"+(b.due<host.RealtyClock?" alert":" dark"));
                if(t.debt>0)
                {
                    var p=s.Box("row fields",true);
                    if(host.ByDesk) Push(p,"action strong",OpenDesk56,"Сплатити в касі"); else if(host.NearestDesk is {} till) Push(p,"action strong",()=>GoTo(host.BeforeDesk(till),"Каса"),"Дорога до каси");
                }
                else s.Text($"Боргу немає. {(a.deed==Deed56.Flats?"Оренда":"Податок")} {Sum56(t.due)} за тиждень","note gain");
            }
            var others=m.rooms.Where(x=>!x.own).ToArray();
            if(others.Length>0) { list.Text("Куди вас запрошено","subtitle spaced"); foreach(var o in others) list.Box("row",true).Text(o.name+"  •  "+(host.Addressed(o.door)?.name ?? ""),"note dark"); }
            if(!m.yard && !m.old) { var n=list.Box("section page56",true); n.Text("Двору ще немає","subtitle"); n.Text("Працюйте, торгуйте, беріть доручення й сійте на громадському лані. Коли назбираєте грошей, оберіть двір або квартиру в книзі.","note"); Push(n.Box("row fields",true),"action strong",()=>{ bookPage=1; bookId=null; bookKind=-1; bookFreeOnly=true; drawn=0; },"Переглянути вільне"); }
            if(m.tally>0) list.Text($"Ваш внесок на громадських ланах: {m.tally} врожаїв","note");
        }
        // Both clocks side by side: what the right still needs.
        void Clock56(VisualElement s,Mine56 m,Right56 t)
        {
            string stage=((Stage56)t.stage) switch{Stage56.Held=>"Право надійне",Stage56.Warning=>"Попередження",Stage56.Grace=>"Останні дні",Stage56.Auction=>"Торги",_=>"На розгляді"};
            if(t.cap>0)
            {
                s.Text($"{stage}.  Борг {t.debt} з {t.cap}."+(t.paused?"  Облік призупинено.":$"  Якщо не платити, право пропаде через {Span56(t.deadline-host.RealtyClock)}."),t.stage>0?"name alert":"note gain");
                s.Text($"Податок додається щогодини, {Sum56(t.due)} за тиждень. Платять у касі біля заїзду, досить зайти раз на тиждень.","note"); return;
            }
            s.Text($"{stage}."+(t.debt>0?$"  Є несплачений рахунок: {t.debt}.":$"  Сплачено. Наступний рахунок через {Span56(t.next-host.RealtyClock)}.")+(t.paused?"  Облік призупинено.":""),t.stage>0?"name alert":"note gain");
            if(t.stage>0) s.Text($"{t.cause}. До торгів лишилося {Span56(t.deadline-host.RealtyClock)}","note alert");
        }
        void Friends56(VisualElement c,Mine56 m,string id,Permit56[] friends,int most)
        {
            string Name(string who)=>m.near.FirstOrDefault(n=>n.id==who)?.name ?? "друг";
            void Row(string who,int rights)
            {
                var r=c.Box("row quick",true); r.Text(Name(who)+":","note dark gap");
                foreach(var (right,name) in leaves56) { int bit=(int)right; Push(r,"chip small"+((rights&bit)!=0?" on":""),()=>{ int next=rights^bit; if(next!=0) next|=(int)Leave56.Enter; if(bit==(int)Leave56.Enter && (rights&bit)!=0) next=0; Act56(EstateAct.Invite,who,next,0,"0"); },name); }
            }
            if(friends.Length>0) { c.Text("Хто має ваші ключі","note dark"); foreach(var f in friends) Row(f.who,f.rights); }
            var near=m.near.Where(n=>!Array.Exists(friends,f=>f.who==n.id)).Take(8).ToArray();
            if(near.Length>0) { var r=c.Box("row quick",true); r.style.flexWrap=Wrap.Wrap; r.Text("Запросити:","note gap"); foreach(var n in near) Push(r,"chip small",()=>Act56(EstateAct.Invite,n.id,(int)Leave56.Enter,0,"0"),Tongue.AsIs+n.name); }
        }

        void DrawBook(VisualElement list,Mine56 m)
        {
            void Chips(string title,(string name,int v)[] all,int now,Action<int> set) { var r=list.Box("row quick",true); r.style.flexWrap=Wrap.Wrap; if(title!=null) r.Text(title,"note gap"); foreach(var (name,v) in all) Push(r,"chip small"+(now==v?" on":""),()=>{ set(v); bookShown=40; drawn=0; },name); }
            Chips(null,new[]{("Усе",-1)}.Concat(kinds56.Select((k,i)=>(k,i))).ToArray(),bookKind,v=>bookKind=v);
            Chips(null,new[]{("Усі краї",-1)}.Concat(Countries48.Select(s=>(s==Side.Free?"Січ":Labels.Name(s),(int)s))).ToArray(),bookSide,v=>bookSide=v);
            Chips(null,new[]{("Будь-яка ціна",0),("до 1000",1000),("до 2500",2500),("до 5000",5000)},bookPrice,v=>bookPrice=v);
            Chips(null,new[]{("Вільне й на продаж",1),("Усі адреси",0)},bookFreeOnly?1:0,v=>bookFreeOnly=v==1);
            var man=host.player.transform.position; var from=new Vector2(man.x,man.z); if(Lands.Beyond(man)) { var g=host.Outer(man); from=new Vector2(g.x,g.z); }
            bool Open(Row56 r,Address a)=>a.deed is Deed56.Inn or Deed56.Common || r.state is "free" or "sale" or "auction";
            int Cost(Row56 r)=>r.state=="auction"?r.least:r.price>0?r.price:r.rent;
            var rows=host.Rows.Select(r=>(r,a:host.Addressed(r.id))).Where(x=>x.a!=null && (bookKind<0 || (int)x.a.grade==bookKind) && (bookSide<0 || (int)x.a.side==bookSide) && (bookPrice==0 || Cost(x.r)<=bookPrice) && (!bookFreeOnly || Open(x.r,x.a)))
                .GroupBy(x=>x.r.id).Select(g=>(g.First().a,rows:g.Select(x=>x.r).ToArray())).OrderBy(x=>(x.a.at-from).sqrMagnitude).ToArray();
            if(rows.Length==0)
            {
                var e=list.Box("section page56",true); e.Text("Нічого вільного за цими умовами","name"); e.Text("Можна чекати звістки, обрати інший край або лишитися в кімнаті. Звістка не тримає місця за вами.","note");
                if(bookKind>=0 && bookSide>=0) { string want=$"{bookSide}:{bookKind}"; Push(e.Box("row fields",true),"action",()=>Act56(EstateAct.Want,want),m.wants.Contains(want)?"Більше не сповіщати":"Сповістити, коли звільниться"); }
                return;
            }
            list.Text($"Знайдено: {rows.Length}. Найближчі перші","note");
            foreach(var (a,rr) in rows.Take(bookShown))
            {
                var r0=rr[0]; int free=rr.Count(r=>r.state=="free");
                var b=Push(list,"row section book56",()=>{ bookId=a.id; bookUnit=a.deed==Deed56.Flats?Math.Max(0,rr.FirstOrDefault(r=>r.state=="free")?.unit ?? 0):-1; drawn=0; });
                var body=b.Box("grow",true); body.Text(a.name,"name"); body.Text($"{kinds56[(int)a.grade]}  •  {(a.side==Side.Free?"Січ":Labels.Name(a.side))}  •  {Mathf.RoundToInt((a.at-from).magnitude/10)*10} м","note");
                b.Text(a.deed==Deed56.Flats?$"вільно {free}":a.deed==Deed56.Inn?"кімнати для всіх":a.deed==Deed56.Common?"для всіх":StateName(r0.state),"note dark gap");
                b.Text(Cost(r0)>0?Sum56(Cost(r0)):"","number gap");
            }
            if(rows.Length>bookShown) Push(list.Box("row fields",true),"action",()=>{ bookShown+=40; drawn=0; },"Показати ще");
        }

        bool mapLand;
        static Color LandColour(string state,bool own)=>own?new Color(.16f,.45f,.75f):state switch{"free"=>new Color(.24f,.62f,.30f),"sale"=>new Color(.93f,.66f,.16f),"auction"=>new Color(.82f,.25f,.18f),_=>new Color(.55f,.52f,.46f)};
        // The same filters as in the book, on the paper. One press opens the card.
        void LandOnMap(VisualElement paper)
        {
            var m=host.Realty; if(m==null) return;
            foreach(var g in host.Rows.GroupBy(r=>r.id))
            {
                var a=host.Addressed(g.Key); if(a==null || bookKind>=0 && (int)a.grade!=bookKind || bookSide>=0 && (int)a.side!=bookSide) continue;
                bool own=m.inn==a.id || Array.Exists(m.rights,t=>t.address==a.id); string state=a.deed is Deed56.Inn or Deed56.Common?"free":g.FirstOrDefault(r=>r.state=="free")?.state ?? g.First().state;
                if(bookFreeOnly && !own && state is not ("free" or "sale" or "auction")) continue;
                var e=Push(paper,"yard-dot land56",()=>OpenBook(a.id,a.deed==Deed56.Flats?Math.Max(0,g.FirstOrDefault(r=>r.state=="free")?.unit ?? 0):-1)); e.style.backgroundColor=LandColour(state,own); Pin(e,new Vector3(a.at.x,0,a.at.y));
            }
        }
        void LandKinds(VisualElement info)
        {
            var r=info.Box("row quick",true); r.style.flexWrap=Wrap.Wrap; Push(r,"chip small"+(bookKind<0?" on":""),()=>{ bookKind=-1; drawn=0; },"Усе");
            for(int i=0;i<kinds56.Length;i++) { int n=i; Push(r,"chip small"+(bookKind==i?" on":""),()=>{ bookKind=n; drawn=0; },kinds56[i]); }
            Push(r,"chip small"+(bookFreeOnly?" on":""),()=>{ bookFreeOnly=!bookFreeOnly; drawn=0; },"Лише вільне");
            info.Text(host.Rules56.hourly?"Зелене вільне, золоте продають, синє ваше, сіре зайняте":"Зелене вільне, золоте продають, червоне на торгах, синє ваше, сіре зайняте","note");
        }

        void DrawAddress(Mine56 m)
        {
            var a=host.Addressed(bookId); var r=host.RowOf(bookId,a?.deed==Deed56.Flats?bookUnit:-1); if(a==null || r==null) { bookId=null; drawn=0; return; }
            var mine=Array.Find(m.rights,t=>t.address==a.id && t.unit==r.unit); var s=page.Add(new ScrollView(ScrollViewMode.Vertical){horizontalScrollerVisibility=ScrollerVisibility.Hidden},"scroll");
            var head=s.Box("row",true); Push(head,"chip small",()=>{ bookId=null; drawn=0; },"← До книги"); head.Box("grow",true); Push(head,"action",()=>GoTo(new Vector3(a.gate.x,0,a.gate.y),a.name),"Показати дорогу");
            s.Text(a.name,"subtitle spaced");
            s.Text($"{a.id}  •  {kinds56[(int)a.grade]}  •  {(a.side==Side.Free?"Січ":Labels.Name(a.side))}  •  податки збирає {(r.ruler==""?"громада краю":host.NameOfState(r.ruler))}","note dark");
            if(a.deed==Deed56.Flats) { var q=s.Box("row quick",true); for(int i=0;i<Lands.Doors;i++) { int n=i; var x=host.RowOf(a.id,i); Push(q,"chip small"+(bookUnit==i?" on":""),()=>{ bookUnit=n; drawn=0; },$"{i+1}"+(x?.state=="free"?"":" ×")); } s.Text($"Квартира {bookUnit+1}: {StateName(r.state)}{(r.who!="" && r.state!="free"?", мешкає "+r.who:"")}","name"); }
            else if(a.deed is not (Deed56.Inn or Deed56.Common)) s.Text($"{StateName(r.state)}{(r.who!=""?", власник "+r.who:"")}","name");
            if(a.deed==Deed56.Yard)
            {
                s.Text(r.goods.Length>0?"Разом із землею: "+string.Join(", ",r.goods):r.house?"Готова хата стоїть на дворі":"Порожня земля. Хату поставите самі: B, Надворі, Хата","note dark");
                s.Text($"Розмір {a.half.x*2:0} на {a.half.y*2:0} м.  Податок {Sum56(r.rent)} за тиждень, додається щогодини.  Полів поруч можна мати: {m.fields}","note");
            }
            var deal=s.Box("section page56",true); var acts=deal.Box("row fields",true); acts.style.flexWrap=Wrap.Wrap;
            switch(a.deed)
            {
                case Deed56.Inn:
                    deal.Text("Спільна зала відкрита всім, за дверима в кожної родини своя кімната. Платити не треба.","note");
                    if(m.inn!=a.id) Deal56(acts,"Перейти сюди жити","Точно змінити заїзд?",()=>host.Realtor(EstateAct.Inn,a.id)); else acts.Text("Ваша кімната тут","note gain"); return;
                case Deed56.Common: deal.Text("Шість смуг. Хто посіяв, за тим смуга до жнив. Урожай ваш.","note"); return;
                case Deed56.Shop: case Deed56.Station: deal.Text("Право на заклад не дає житла, а борг за двір не зачіпає заклад. Справи ведуть на місці, біля дверей або прилавка.","note"); if(host.FirmAt(a) is {} firm) { facing=null; DrawFirm(s,firm); } return;
            }
            bool full=m.means<Cost();
            int Cost()=>r.state=="auction"?r.least:a.deed==Deed56.Yard?r.price:r.rent;
            if(mine!=null)
            {
                if(r.state=="auction") { deal.Text($"Двір на торгах. Ставок {r.bids}, закриття за {Span56(r.ends-host.RealtyClock)}, ваші речі й родина в безпеці","name alert"); return; }
                if(a.deed==Deed56.Yard)
                {
                    Clock56(deal,m,mine); deal.Text("Ціна продажу","note dark"); int guide=Math.Max(100,r.price>0?r.price:1000); if(ask56<=0) ask56=mine.price>0?mine.price:guide;
                    var q=deal.Box("row quick",true); foreach(int d in new[]{-1000,-100,100,1000}) Push(q,"chip small",()=>{ ask56=Mathf.Clamp(ask56+d,1,1000000); drawn=0; },(d>0?"+":"")+d); q.Text(Sum56(ask56),"number gap");
                    int fee=Mathf.FloorToInt(ask56*host.Rules56.fee); deal.Text($"Вам лишиться {Sum56(Math.Max(0,ask56-fee-mine.debt))}: збір {fee}{(mine.debt>0?$", борг {mine.debt}":"")}","note");
                    var z=deal.Box("row fields",true); Deal56(z,mine.price>0?"Змінити ціну":"Виставити на продаж",$"Виставити за {ask56}?",()=>host.Realtor(EstateAct.Sell,mine.id,mine.version,ask56));
                    if(mine.price>0) Push(z,"action",()=>Act56(EstateAct.Unlist,mine.id),"Зняти з продажу");
                    deal.Text("Переїзд: двір і споруди лишаються громаді. Гроші, скриня, родина, вироби й незавершена робота переходять до кімнати. Чого не вміщує скриня, чекає у сховищі.","note");
                    Deal56(deal.Box("row fields",true),"Переїхати до заїзду","Точно віддати двір і переїхати?",()=>host.Realtor(EstateAct.MoveOut,mine.id,mine.version),false); Friends56(deal,m,mine.id,mine.friends,31);
                }
                else
                {
                    if(a.deed==Deed56.Flats) Deal56(acts,"Продовжити договір",$"Продовжити на {host.Rules56.weeks} тиж.?",()=>host.Realtor(EstateAct.Extend,mine.id,mine.version));
                    Deal56(acts,a.deed==Deed56.Flats?"Відмовитися від квартири":"Повернути поле","Точно відмовитися?",()=>host.Realtor(EstateAct.GiveUp,mine.id,mine.version),false); if(mine.debt>0) deal.Text($"Борг {Sum56(mine.debt)} треба закрити до виходу або його візьмуть із каси","note alert"); if(a.deed==Deed56.Flats) Friends56(deal,m,mine.id,mine.friends,31);
                }
                return;
            }
            deal.Text($"Ваші гроші разом: {Sum56(m.means)}","note");
            if(r.state=="auction")
            {
                deal.Text($"Торги закриються за {Span56(r.ends-host.RealtyClock)}. Ставок {r.bids}. Найменша ставка зараз {Sum56(r.least)}","name"); deal.Text("Продається право на двір і перелічені споруди. Ставку тримаємо в касі й повертаємо, щойно її перебито.","note");
                if(ask56<r.least) ask56=r.least; var q=deal.Box("row quick",true); foreach(int d in new[]{50,200,1000}) Push(q,"chip small",()=>{ ask56+=d; drawn=0; },"+"+d); Push(q,"chip small",()=>{ ask56=r.least; drawn=0; },"Найменша");
                Deal56(deal.Box("row fields",true),"Поставити "+Sum56(ask56),$"Підтвердити ставку {ask56}?",()=>host.Realtor(EstateAct.Bid,r.deal,r.version,ask56),true,m.means>=ask56 && !m.yard); if(m.yard) deal.Text("У вас уже є двір","note alert"); return;
            }
            if(r.state is "free" or "sale")
            {
                bool rent=a.deed!=Deed56.Yard; if(!rent && m.yard) { deal.Text("У вас уже є двір. Спершу продайте його або переїдьте.","note alert"); return; }
                Deal56(acts,rent?$"Взяти за {Sum56(r.rent)} на тиждень":$"Купити за {Sum56(r.price)}",rent?$"Підтвердити {r.rent} за перший тиждень?":$"Підтвердити купівлю за {r.price}?",()=>rent?host.Realtor(EstateAct.Rent,a.id,a.deed==Deed56.Flats?r.unit:-1,r.rent):host.Realtor(EstateAct.Buy,a.id,r.price),true,!full);
                deal.Text(full?$"Бракує {Sum56(Cost()-m.means)}":a.deed==Deed56.Flats?$"Договір на {host.Rules56.weeks} тижні. Перший тиждень зараз, далі щотижня. Родина й речі переїдуть разом із вами":rent?"Поле потребує хати поруч. Урожай ваш, доки діє право":$"Переїде ваша родина, скриня й майстерні. Далі податок {Sum56(r.rent)} на тиждень",full?"note alert":"note");
            }
            else { deal.Text("Зараз зайнято","note"); Push(acts,"action",()=>Act56(EstateAct.Want,a.id),m.wants.Contains(a.id)?"Більше не сповіщати":"Сповістити, коли звільниться"); }
        }

        internal bool OfferAddress() { var a=host.Here56(); if(a==null || Array.Exists(host.Realty?.rights ?? Array.Empty<Right56>(),t=>t.address==a.id)) return false; OpenBook(a.id); return true; }
        // At a door with several rooms behind it the player says which one he wants.
        string doorChoice; VisualElement doorBox;
        void OpenDoor56(RoomDoor d)
        {
            if(d.Out) { Act56(EstateAct.Exit); return; }
            var m=host.Realty; var rooms=m?.rooms.Where(x=>x.door==d.home.id).ToArray() ?? Array.Empty<Room56>();
            if(rooms.Length==1) { Act56(EstateAct.Enter,d.home.id,rooms[0].lot); return; }
            if(rooms.Length==0) { OpenBook(d.home.id,d.home.deed==Deed56.Flats?Math.Max(0,host.Rows.FirstOrDefault(r=>r.id==d.home.id && r.state=="free")?.unit ?? 0):-1); return; }
            doorChoice=d.home.id; doorBox?.RemoveFromHierarchy(); doorBox=chrome.Box("section door56"); doorBox.style.position=Position.Absolute; doorBox.style.left=new Length(50,LengthUnit.Percent); doorBox.style.top=new Length(40,LengthUnit.Percent); doorBox.style.backgroundColor=new Color(.99f,.97f,.9f,.97f);
            doorBox.Text("До кого зайти?","subtitle"); foreach(var r in rooms) Push(doorBox,"action",()=>{ doorBox.RemoveFromHierarchy(); doorChoice=null; Act56(EstateAct.Enter,d.home.id,r.lot); },r.name); Push(doorBox,"action",()=>{ doorBox.RemoveFromHierarchy(); doorChoice=null; },"Нікуди");
        }
        void WatchBook()
        {
            if(!host.Market56) return; var m=host.Realty; if(m==null) return;
            WatchDesk(); WatchCase(); WatchDyes(); WatchAttire(); WatchMace(); WatchGoal();
            if(doorChoice!=null && !(player.Near && player.Near.TryGetComponent<RoomDoor>(out _))) { doorBox?.RemoveFromHierarchy(); doorChoice=null; }
            int fresh=0; foreach(var n in m.notices) if(!n.seen) fresh++;
            int last=m.notices.Length>0?m.notices[0].n:0;
            if(unseen56>=0 && last>unseen56) { host.Report(m.notices[0].text); Sound(kit.sounds.open); } unseen56=last;
            int call=m.rights.Count(t=>t.stage>0 || t.cap==0 && t.debt>0)+(m.coins>0?1:0); bookBadge?.Set(call.ToString()); bookBadge?.Show(call>0);
        }
        string DoorHint(RoomDoor d)
        {
            if(d.Out) return "Вийти надвір";
            var rooms=host.Realty?.rooms.Where(x=>x.door==d.home.id).ToArray() ?? Array.Empty<Room56>();
            return rooms.Length==0?(d.home.deed==Deed56.Flats?"Квартири: переглянути":"Кімнати: переглянути"):rooms.Length==1?"Зайти:  "+rooms[0].name:"Зайти до кімнат";
        }
    }
}
