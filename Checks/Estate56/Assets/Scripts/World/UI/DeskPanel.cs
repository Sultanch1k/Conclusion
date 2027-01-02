using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    // One sheet at the table of the collector: what is owed, and one button for all of it.
    public sealed partial class GameHud
    {
        VisualElement deskBox; int deskSign;
        int Owed56=>host.Realty is {} m?m.bills.Sum(b=>b.left)+HorseBills().Sum(h=>host.HorseDue(h)):0;
        System.Collections.Generic.IEnumerable<HorseData> HorseBills()=>host.Hero.Stable.horses.Where(h=>host.HorseDue(h)>0);
        bool Pressing56=>host.Realty is {} m && Owed56>0 && (m.rights.Any(t=>t.stage>0) || HorseBills().Any(h=>host.RealtyNow>h.until+host.Horses.free*m.day));
        // A few coins of this hour are no reason to lead anybody to the desk.
        bool Worth56=>host.Realty is {} m && Owed56>0 && (HorseBills().Any() || m.rights.Any(t=>t.cap==0 && t.debt>0 || t.cap>0 && t.debt*4>=t.cap) || m.bills.Any(b=>b.left>0 && !m.rights.Any(t=>t.id==b.title)));
        Vector3? TaxSpot()=>Worth56 && host.Market56 && host.NearestDesk is {} d?host.BeforeDesk(d):null;
        string DeskHint()=>Owed56>0?"Каса: сплатити "+Sum56(Owed56):"Каса: усе сплачено";
        void OpenDesk56() { Show(Panel.None); deskSign=0; deskBox?.RemoveFromHierarchy(); deskBox=chrome.Box("section door56 desk56"); deskBox.style.position=Position.Absolute; deskBox.style.left=new Length(50,LengthUnit.Percent); deskBox.style.top=new Length(42,LengthUnit.Percent); DrawTill(); Sound(kit.sounds.open); }
        void CloseDesk() { deskBox?.RemoveFromHierarchy(); deskBox=null; }
        void WatchDesk()
        {
            if(deskBox!=null && (Shown!=Panel.None || !host.ByDesk || host.Helpless)) CloseDesk();
            if(saddleUp && host.Bag[Item.Horse]>0) { saddleUp=false; host.Equip(Me,Item.Horse); }
            if(deskBox==null) return;
            var m=host.Realty; int sign=HashCode.Combine(Owed56,m.means,m.rights.Length); if(sign!=deskSign) DrawTill();
        }
        void DrawTill()
        {
            var m=host.Realty; if(m==null) return; deskSign=HashCode.Combine(Owed56,m.means,m.rights.Length); deskBox.Clear();
            int owed=Owed56, can=Mathf.Min(owed,m.means);
            deskBox.Text("Каса","subtitle");
            foreach(var g in m.bills.Where(b=>b.left>0).GroupBy(b=>b.basis))
            {
                var r=deskBox.Box("row",true); var own=Array.Find(m.rights,t=>t.id==g.First().title && t.cap>0); double due=own?.deadline ?? g.Min(b=>b.due); bool late=due<host.RealtyClock;
                r.Text(own==null?g.Key:$"{g.Key}, {own.debt} з {own.cap}","name grow"); r.Text(late?"прострочено":"ще "+Span56(due-host.RealtyClock),late?"note alert gap":"note gap"); r.Text(Sum56(g.Sum(b=>b.left)),"number gap");
            }
            foreach(var h in HorseBills().Where(h=>host.LoanOwed(h)>0)) { var r=deskBox.Box("row",true); r.Text("Розстрочка за коня, "+h.name,"name grow"); r.Text("ще "+Span56(h.loanDue+host.Horses.Lost*m.day-host.RealtyClock),"note gap"); r.Text(Sum56(host.LoanOwed(h)),"number gap"); }
            foreach(var h in HorseBills().Where(h=>host.HorseOwed(h)>0)) { var r=deskBox.Box("row",true); double end=h.until+host.Horses.Lost*m.day; r.Text("Податок за коня, "+h.name,"name grow"); r.Text("ще "+Span56(end-host.RealtyClock),"note gap"); r.Text(Sum56(host.HorseOwed(h)),"number gap"); }
            if(owed>0)
            {
                deskBox.Text("У вас "+Sum56(m.means)+" разом зі скринею","note");
                var pay=Push(deskBox,"action strong",()=>{ bool ok=host.Realtor(EstateAct.Pay,"",can); Sound(ok?kit.sounds.coins:kit.sounds.error); deskSign=0; },can<owed?$"Сплатити, що є: {Sum56(can)} з {owed}":"Сплатити все: "+Sum56(owed)); pay.SetEnabled(can>0);
            }
            else
            {
                deskBox.Text(m.rights.Length==0?"Ви нічого не винні. Кімната в заїзді безплатна.":"Усе сплачено.","name");
                if(m.rights.Any(t=>t.cap>0)) deskBox.Text($"Податок додається щогодини, за тиждень набіжить {Sum56(m.rights.Sum(t=>t.due))}","note"); else if(m.rights.Length>0) { double next=m.rights.Min(t=>t.next); int sum=m.rights.Where(t=>t.next<next+m.day).Sum(t=>t.due); deskBox.Text($"Наступний рахунок: {Sum56(sum)}, через {Span56(next-host.RealtyClock)}","note"); }
            }
            deskBox.Text(host.Rules56.hourly?"Платять особисто, досить раз на тиждень. Коли борг дійде до межі, двір продадуть іншому":"Платять особисто. Хто не прийшов, втрачає двір, поле чи коня","note");
            Push(deskBox,"action",CloseDesk,"Закрити");
        }
        // The horse of the inn: one press, and he is in the saddle.
        bool saddleUp;
        string NagHint()=>host.Horses.nag>0 && host.Hero.Stable.gifted?$"Узяти коня заїзду на день: {host.Horses.nag} монети":"Узяти коня заїзду";
        string MeetHint(Traveller t)
        {
            bool met=host.Met59(host.Hero,t.party); var w=host.Wares59(t.party);
            return t.stray?$"Завернути вола до гурту: {HamletServer.StrayPay} монет":HamletServer.KindOf(t.party) switch
            {
                Meet59.Chumaks=>met?"Чумаки":$"Чумаки: {Labels.Name(w.item)}, {w.n} за {w.coins} монет", Meet59.Pedlar=>met?"Мандрівний крамар":$"Мандрівний крамар: {Labels.Name(w.item)}, {w.n} за {w.coins} монет",
                Meet59.Patrol=>met?"Роз’їзд":host.Hero.Stable.letter>0?"Роз’їзд: попросити охорони для листа":"Привітатися з роз’їздом",
                Meet59.Wright=>met?"Майстер біля воза":$"Полагодити колесо: дошка або 2 деревини, дають {HamletServer.WrightPay} монет", _=>met?"Гуртівники":"Гуртівники: спитати, що сталося"
            };
        }
        void TakeNag() { bool ok=host.Stabling(Me,HorseAct.Nag); saddleUp=ok; Sound(ok?kit.sounds.done:kit.sounds.error); }
        // At the station: what the newcomer has come for is on top, one button at a time.
        void NewHorse(VisualElement into,int at)
        {
            var s=host.Hero.Stable; if(!host.Market56) return; int raw=Array.FindIndex(s.horses,h=>!h.lent && h.Here && h.brand==0);
            int hungry=host.OwnGoal && s.own==3?Array.FindIndex(s.horses,h=>!h.lent && h.Here):-1;
            if(hungry>=0) { var k=into.Box("section",true); k.Text($"{s.horses[hungry].name} ще не знає вашої руки","subtitle"); k.Text("Нагодований кінь довше скаче. Зерно можна давати й у дорозі зі свого наплічника","note dark"); HorseButton(Wrapped(k),$"Нагодувати, {host.Horses.oats}",HorseAct.Feed,at,hungry,true); return; }
            if(raw<0 && !(host.OwnGoal && s.own<2)) return;
            var c=into.Box("section",true);
            if(raw>=0) { c.Text($"{s.horses[raw].name} ще без тавра","subtitle"); c.Text("Тавро доводить, що кінь ваш. Потім сплатіть за нього в касі, і він ваш на тиждень уперед.","note dark"); HorseButton(Wrapped(c),$"Поставити тавро, {host.BrandCost(s.horses[raw])}",HorseAct.Register,at,raw,true); return; }
            int need=host.OwnNeed(host.MySide), have=host.Bag[Item.Coin]; c.Text("Ваш перший кінь","subtitle"); var here=host.Firms.places[at].side; int dear=host.OwnNeedAt(here);
            c.Text($"Селянський кінь, тавро й податок за тиждень: {need} монет. У вас {have}","name"); c.Bar("gold").Fill(have/(float)need);
            if(have>=need && have<dear)
            {
                // Enough for a horse at home, not for the price a stranger pays here.
                c.Text($"Тут для приїжджих кінь дорожчий: разом {dear} монет. У вашій землі ваших грошей уже досить","note dark"); if(host.FirstHorseAt() is {} home) Push(Wrapped(c),"action",()=>{ GoTo(host.StationSpot(home),"Перший кінь"); Show(Panel.None); },"Показати дорогу");
            }
            else if(have>=need) { c.Text("Він слухається краще за позиченого, його можна навчати, продати й виставити на перегони. Позиченого заберуть назад","note dark"); HorseButton(Wrapped(c),$"Купити, {host.HorsePrice(host.Horses.lines[0],host.Firms.places[at].side,host.MySide)}",HorseAct.Buy,at,0,true); }
            else Earn59(c);
        }
        // Equal ways to the first coins. Nobody has to carry letters all day.
        void Earn59(VisualElement into)
        {
            into.Text("Заробити можна по-різному, оберіть своє:","note dark");
            void Way(string what,Vector3? at,string name) { var r=into.Box("row need",true); r.Text(what,"note dark grow"); if(at is {} spot) Push(r,"chip small",()=>{ GoTo(spot,name); Show(Panel.None); },"Показати"); }
            var me=host.Outer(host.player.transform.position); int c=HamletServer.CourseOf(host.NearestStation(me)), to=c<0?-1:host.LetterTo(c,0,host.Hero.Stable);
            Way(to<0?"Листи верхи на поштовій станції":$"Листи верхи: близько {host.LetterPay(HorseRoads.metres[c][to],0)} монет за дві-три хвилини",host.StationSpot(host.NearestStation(me)),"Поштова станція");
            Way("Дерево, камінь, риба, шкури: купує Микита",host.trader?host.trader.access.position:null,"Ярмарок");
            Way("Смуга на громадському лані: посіяли, пішли у справах, повернулися на жнива",host.sites.Where(x=>x && HamletServer.IsShared(x.Lot)).OrderBy(x=>(x.access.position-me).sqrMagnitude).FirstOrDefault()?.access.position,"Громадський лан");
            Way("Доручення людей і дошка замовлень: ‹J›",null,"");
        }
        void DesksOnMap(VisualElement paper)
        {
            foreach(var d in host.Desks56) { var at=host.BeforeDesk(d); var e=Push(paper,"yard-dot land56 till56",()=>GoTo(at,"Каса")); e.Add(new Label("К"){pickingMode=PickingMode.Ignore}); Pin(e,at); }
            foreach(var d in host.Posts56) { var at=d.transform.position; var e=Push(paper,"yard-dot land56 till56 post56",()=>GoTo(at,"Коні заїзду")); e.Add(new Label("7"){pickingMode=PickingMode.Ignore}); Pin(e,at); }
        }
    }
}
