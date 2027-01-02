using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    // The fair, the deed, the drawer with numbers and the sheet of a deal between two people.
    public sealed partial class GameHud
    {
        void DealButton(VisualElement row,string text,DealAct what,int arg,int n,bool strong=false)=>HorseButton(row,text,HorseAct.Deal,HamletServer.Op(what,arg),n,strong);
        // What is paid or taken for good is asked for twice.
        void DealSure(VisualElement row,string text,DealAct what,int arg,int n)=>HorseSure(row,text,HorseAct.Deal,HamletServer.Op(what,arg),n);
        void DealSign(ref HashCode s)
        {
            s.Add(marketClass); s.Add(marketSort); s.Add(compareA); s.Add(compareB); s.Add(deedOf); s.Add(host.Hero.Stable.shop);
            foreach(var o in host.Bids59) { s.Add(o.id); s.Add(o.coins); s.Add(o.ask); } foreach(var r in host.Rents) s.Add(r.id); foreach(var p in host.Plates) { s.Add(p.code); s.Add(p.price); s.Add(p.name); }
            if(host.DealOf(host.Hero) is {} d) { s.Add(d.id); s.Add(d.version); s.Add(d.okA); s.Add(d.okB); }
            s.Add(NearPeople().Sum(x=>x.slot*7+1)); foreach(var h in host.Hero.Stable.horses) { s.Add(h.loan); s.Add(h.rent); s.Add(h.number); }
        }
        System.Collections.Generic.IEnumerable<(string name,int slot)> NearPeople()
        {
            var at=host.player.transform.position; foreach(var (who,name,slot) in host.Company) if(who && who!=host.player.transform && (who.position-at).sqrMagnitude<HamletServer.Near59*HamletServer.Near59) yield return (name,slot);
        }
        string Who59(string name)=>name=="\u0001"?"ви":name;
        string Left59(double until)=>Eta48(until-host.Seconds);
        // A field with one button: the number is read when the button is pressed.
        void Sum59(VisualElement into,string label,int start,string button,Action<int> act)
        {
            var row=into.Box("row fields",true); if(label!="") row.Text(label,"note dark"); var field=row.Add(new TextField{value=start.ToString(),maxLength=7},"entry"); field.style.width=100;
            Push(row,"action",()=>{ if(!int.TryParse(field.value,out int v)) { Sound(kit.sounds.error); return; } act(v); drawn=0; },button);
        }
        void Ask59(DealAct what,int arg,int n) { bool ok=host.Stabling(Me,HorseAct.Deal,HamletServer.Op(what,arg),n); Sound(ok?kit.sounds.coins:kit.sounds.error); }

        // ------------------------------------------------------------ the deed
        int deedOf;
        void DrawDeed(VisualElement card,HorseData h)
        {
            Push(Wrapped(card),"chip small"+(deedOf==h.id && h.id>0?" on":""),()=>{ deedOf=deedOf==h.id?0:h.id; drawn=0; },"Грамота"); if(deedOf!=h.id || h.id==0) return;
            var l=host.Horses.Of(h.line); var box=card.Box("section",true);
            box.Text($"ГРАМОТА № {h.id}","subtitle"); box.Text($"{h.name}, {l.name}, {HorseRules.tiers[l.tier]}"+(h.serial>0?$", № {h.serial} з {HamletServer.Serie59}":""),"name");
            if(l.from!="") box.Text($"Походження: {l.from}"+(l.blood!=""?$", {l.blood}":""),"note dark");
            box.Text($"Колекційний номер: {Plate59.Word(h.number)}, {Plate59.Kind(h.number)}","note dark"); box.Text(h.brand>0?$"Державне тавро: {SideName((Side)(h.brand-1))}":"Державного тавра немає. При зміні власника його ставлять знову, номер лишається","note dark");
            box.Text($"У власності з дня {h.bought+1}"+(h.cost>0?$", заплачено {h.cost}":"")+$".  Стан: {(h.Taken?"штрафна стайня":h.stored?"під охороною":h.rent>0?"в оренді":h.Sick?"поранений":"здоровий, у стайні")}","note dark");
            box.Text($"Дорога {h.ridden/1000:0.0} км, листів {h.runs}.  Перегони: золото {h.cups[0]}, срібло {h.cups[1]}, бронза {h.cups[2]}","note dark"); if(h.loan>0) box.Text($"Обтяження: розстрочка, лишилося {h.loan}","note alert");
            box.Text(h.past.Length==0?"Ви перший господар":"Попередні господарі:","note"); foreach(var p in h.past.Reverse()) box.Text(p,"note dark");
        }
        // Everything about the tax of one horse in one place.
        void DrawTax(VisualElement card,HorseData h)
        {
            var r=host.Horses; var l=r.Of(h.line); if(!host.Market56 || h.brand==0 || h.lent || h.rent>0) return; double day=host.Realty?.day ?? 86400; int owed=host.HorseOwed(h);
            card.Text(owed>0?$"Сплатіть податок, інакше коня заберуть: {owed} монет у касі біля заїзду, лишилося {Span56(h.until+r.Lost*day-host.RealtyNow)}":$"Податок: {r.week[l.tier]} монет, наступний за {Span56(h.until-host.RealtyNow)} справжнього часу. Каса біля заїзду, гроші йдуть скарбниці",owed>0?"note alert":"note");
            if(owed>0) card.Text($"Потім штрафна стайня: викуп на станції, {r.kept} ігрових днів, далі кінь іде на торг","note");
            if(h.loan>0) { card.Text($"Розстрочка: лишилося {h.loan}, по {h.loanPart} на тиждень, {(host.LoanOwed(h)>0?"платіж уже чекає в касі":"наступний платіж за "+Span56(h.loanDue-host.RealtyNow))}",host.LoanOwed(h)>0?"note alert":"note"); DealSure(Wrapped(card),$"Закрити розстрочку, {h.loan}",DealAct.Close,0,h.id); }
        }

        // ------------------------------------------------------------ comparison in the yard
        int compareA=-1, compareB=-1;
        void CompareChip(VisualElement row,int i)
        {
            bool on=compareA==i || compareB==i;
            Push(row,"chip small"+(on?" on":""),()=>{ if(compareA==i) compareA=-1; else if(compareB==i) compareB=-1; else if(compareA<0) compareA=i; else compareB=i; drawn=0; },on?"Порівнюємо":"Порівняти");
        }
        void DrawCompare(VisualElement into)
        {
            if(compareA<0 || compareB<0) return; var r=host.Horses; var a=r.lines[compareA]; var b=r.lines[compareB]; var card=into.Box("section",true); card.Text("Порівняння","subtitle");
            void Row(string what,string x,string y,int better) { var row=card.Box("row",true); var n=row.Text(what,"note"); n.style.width=110; n.style.flexShrink=0; var p=row.Text(x,better>0?"note gain":"note dark"); p.style.width=130; p.style.flexShrink=0; row.Text(y,better<0?"note gain":"note dark"); }
            void Num(string what,float x,float y,string unit="",bool less=false) => Row(what,$"{x:0.##}{unit}",$"{y:0.##}{unit}",Mathf.Approximately(x,y)?0:(x>y)!=less?1:-1);
            Row("",a.name,b.name,0); Num("Клас",a.tier,b.tier); Num("Швидкість",a.kmh,b.kmh," км/год"); Num("Ривок",a.gain,b.gain); Num("Подих",a.breath,b.breath," м"); Num("Поворот",a.turn,b.turn); Num("Міцність",a.grit,b.grit); Num("Відвага",a.nerve*100,b.nerve*100,"%");
            Num("Сумки",a.load,b.load); Num("Зерно на день",a.eats,b.eats,"",true); Num("Податок",r.week[a.tier],r.week[b.tier],"",true); Num("Ціна",a.price,b.price,"",true); Push(Wrapped(card),"action",()=>{ compareA=compareB=-1; drawn=0; },"Сховати");
        }

        // ------------------------------------------------------------ haggling
        int marketClass, marketSort;
        void DrawFilters(VisualElement into)
        {
            var row=Wrapped(into); for(int c=0;c<9;c++) { int n=c; if(c>0 && !host.Lots.Any(x=>host.Horses.Of(x.horse.line)?.tier==c)) continue; Push(row,"chip small"+(marketClass==c?" on":""),()=>{ marketClass=n; drawn=0; },c==0?"Усі класи":HorseRules.tiers[c]); }
            var sorts=new[]{"Дешевші","Дорожчі","Славніші"}; for(int k=0;k<3;k++) { int n=k; Push(row,"chip small"+(marketSort==k?" on":""),()=>{ marketSort=n; drawn=0; },sorts[k]); }
        }
        HorseLot[] Shown59()
        {
            var all=host.Lots.Where(x=>host.Horses.Of(x.horse.line) is {} l && (marketClass==0 || l.tier==marketClass)); return (marketSort==0?all.OrderBy(x=>x.price):marketSort==1?all.OrderByDescending(x=>x.price):all.OrderByDescending(x=>host.FameOf(x.horse))).ToArray();
        }
        void DrawHaggle(VisualElement card,HorseLot lot,bool mine)
        {
            if(lot.won || lot.name=="") { if(!lot.won) card.Text("Державний продаж, тут не торгуються","note"); return; }
            foreach(var o in host.Bids59.Where(x=>x.lot==lot.id))
            {
                if(mine && host.ToMe(o))
                {
                    card.Text($"{o.name} дає {o.coins}"+(o.ask>0?$", ви просите {o.ask}":"")+$".  Чекає ще {Left59(o.until)}","name"); var row=Wrapped(card); DealSure(row,$"Продати за {o.coins}",DealAct.Yes,o.coins,o.id); DealButton(row,"Відмовити",DealAct.Drop,0,o.id);
                    int id=o.id; Sum59(card,"Моя ціна",Mathf.Max(o.coins+1,(o.coins+lot.price)/2),"Попросити",v=>Ask59(DealAct.Ask,id,v));
                }
                else if(!mine)
                {
                    card.Text(o.ask>0?$"Ви дали {o.coins}, продавець просить {o.ask}":$"Ви дали {o.coins}. Монети лежать у ярмарку, відповідь прийде за {Left59(o.until)}","note gain"); var row=Wrapped(card); if(o.ask>0) DealSure(row,$"Погодитись, доплатити {o.ask-o.coins}",DealAct.Yes,o.ask,o.id); DealButton(row,"Забрати монети",DealAct.Drop,0,o.id);
                }
            }
            if(!mine && !host.Bids59.Any(x=>x.lot==lot.id && !host.ToMe(x)) && lot.price>1) { int id=lot.id; Sum59(card,"Моя ціна",Mathf.Max(1,lot.price*85/100),"Запропонувати",v=>Ask59(DealAct.Haggle,id,v)); }
        }

        // ------------------------------------------------------------ numbers
        void DrawPlates(VisualElement into)
        {
            into.Text("Номери","subtitle spaced"); into.Text("Номер живе окремо від коня: його переставляють, збирають і продають. Двох однакових у світі немає","note"); var s=host.Hero.Stable; int move=host.Horses.numbers[0];
            var mine=host.Plates.Where(host.Mine).ToArray(); var drawer=into.Box("section",true); drawer.Text($"Ваша шухляда, {mine.Length} з {host.Horses.drawer}","name");
            foreach(var p in mine)
            {
                drawer.Text($"{Plate59.Word(p.code)}, {Plate59.Kind(p.code)}"+(p.price>0?$"  •  на торзі за {p.price}":""),"name"); var row=Wrapped(drawer);
                if(p.price>0) { DealButton(row,"Зняти з торгу",DealAct.PlateSell,p.code,0); continue; }
                foreach(var h in s.horses.Where(h=>h.brand>0 && !h.lent && h.rent==0 && !h.Taken)) DealButton(row,$"На коня {h.name}, {move}",DealAct.PlateOn,p.code,h.id);
                int code=p.code; if(code<Plate59.Royal) Sum59(drawer,"Ціна",host.NumberPrice(code),"На торг",v=>Ask59(DealAct.PlateSell,code,v));
            }
            var off=Wrapped(drawer); foreach(var h in s.horses.Where(h=>h.brand>0 && h.number>0 && !h.lent && h.rent==0)) DealButton(off,$"Зняти {Plate59.Word(h.number)} з коня {h.name}, {move}",DealAct.PlateOff,0,h.id);
            foreach(var p in host.Plates.Where(p=>!host.Mine(p) && p.price>0).OrderBy(p=>p.code)) { var card=into.Box("section",true); card.Text($"{Plate59.Word(p.code)}, {Plate59.Kind(p.code)}","name"); card.Text("Продає "+p.name,"note"); DealSure(Wrapped(card),$"Купити, {p.price}",DealAct.PlateTake,p.code,p.price); }
        }

        // ------------------------------------------------------------ two people at one table
        void DrawDeals(VisualElement into)
        {
            var s=host.Hero.Stable; into.Text("Угода віч-на-віч","subtitle spaced"); var d=host.DealOf(host.Hero);
            if(d==null)
            {
                var near=NearPeople().ToArray(); var box=into.Box("section",true); if(near.Length==0) box.Text("Станьте поруч з іншим гравцем, і тут можна буде помінятися кіньми або здати коня в оренду","note dark");
                foreach(var (name,slot) in near) { box.Text(name,"name"); var row=Wrapped(box); DealButton(row,"Обмін або продаж",DealAct.Propose,0,slot,true); DealButton(row,"Здати коня в оренду",DealAct.Propose,1,slot); }
            }
            else
            {
                bool a=host.IsA(d); var box=into.Box("section",true); string other=a?d.bName:d.aName; box.Text(d.rent?a?$"Ви здаєте коня: {other}":$"{other} здає вам коня":$"Обмін: ви і {other}","name");
                void Side59(string title,HorseData h,int coins)
                {
                    box.Text(title,"subtitle spaced"); if(h.line!="") { var l=host.Horses.Of(h.line); box.Text($"{h.name}, {l.name}, {HorseRules.tiers[l.tier]}, {Plate59.Word(h.number)}","name"); box.Text($"Здоровʼя {h.health*100:0}%, підкови {h.shoes*100:0}%, збруя {h.tack*100:0}%.  {h.ridden/1000:0.0} км, господарів до того {h.past.Length}{Tuned(h)}","note dark"); }
                    if(coins>0) box.Text($"{coins} монет","name"); if(h.line=="" && coins==0) box.Text("ще нічого","note");
                }
                if(d.rent) { Side59("Кінь",d.horseA,0); box.Text($"На {d.days} дн. гри (день гри триває 20 хвилин).  Плата {d.coinsB}, застава {d.bond}","name"); box.Text("Застава повертається разом із конем, з неї йде лише ремонт. Корм на тому, хто їздить, податок оренди не стосується","note"); }
                else { Side59("Ви даєте",a?d.horseA:d.horseB,a?d.coinsA:d.coinsB); Side59("Ви отримуєте",a?d.horseB:d.horseA,a?d.coinsB:d.coinsA); box.Text($"Із доплати скарбниці йде {Mathf.RoundToInt(host.Horses.cut*100)}%. Тавро ставлять наново, номер іде з конем","note"); }
                if(!d.rent || a) { var row=Wrapped(box); foreach(var h in s.horses.Where(h=>!h.lent && !h.test && h.loan==0 && h.rent==0 && !h.Taken)) DealButton(row,h.name,DealAct.Mine,0,h.id); if(!d.rent) DealButton(row,"Без коня",DealAct.Mine,0,0); }
                if(d.rent && a) { Sum59(box,"Днів",d.days,"Записати",v=>Ask59(DealAct.Days,0,v)); Sum59(box,"Застава",d.bond>0?d.bond:d.horseA.line!=""?Mathf.RoundToInt(host.Horses.Of(d.horseA.line).price*.5f):0,"Записати",v=>Ask59(DealAct.Bond,0,v)); }
                if(!d.rent || !a) Sum59(box,d.rent?"Ваша плата":"Ваша доплата",a?d.coinsA:d.coinsB,"Записати",v=>Ask59(DealAct.Coins,0,v));
                bool me=a?d.okA:d.okB, he=a?d.okB:d.okA; box.Text((me?"Ви згодні":"Ви ще не погодились")+".  "+(he?$"{other}: згода":$"{other} ще думає"),he?"note gain":"note"); var end=Wrapped(box); if(!me) DealSure(end,"Згода",DealAct.Agree,0,d.version); DealButton(end,"Відмовитись",DealAct.Leave,0,0);
            }
            foreach(var r in host.Rents)
            {
                var box=into.Box("section",true); bool mine=host.Lets(r); box.Text(mine?$"{r.horse.name} в оренді у {r.tenantName}":$"{r.horse.name} орендований у {r.name}","name"); box.Text($"Ще {Left59(r.until)}.  Застава {r.bond}","note dark");
                if(!mine && s.horses.FirstOrDefault(h=>h.rent==r.id) is {} h) DealSure(Wrapped(box),"Повернути раніше",DealAct.Return,0,h.id);
            }
        }

        // ------------------------------------------------------------ the royal stable: a test of a shop window
        void DrawRoyal(VisualElement into)
        {
            into.Text("Королівська конюшня","subtitle spaced"); into.Text("ТЕСТ: справжніх списань немає. Ціни орієнтовні. Стійла ці коні не додають, тестовий кінь не продається і не переходить до інших","note alert"); int k=0;
            for(int i=0;i<host.Horses.lines.Length;i++)
            {
                var l=host.Horses.lines[i]; if(!l.royal) continue; var card=Card(into,l,$"{l.name}, {HorseRules.tiers[l.tier]}"); card.Text($"{char.ToUpper(l.trait[0])+l.trait.Substring(1)}.  Серія з {HamletServer.Serie59} коней","note dark");
                card.Text($"Швидкість {l.kmh:0} км/год, подиху на {l.breath:0} м.  Для порівняння: найкращий кінь, якого заробляють у грі, має {host.Horses.lines.Where(x=>!x.royal).Max(x=>x.kmh):0} км/год","note"); card.Text($"У наборі: черкеське сідло, набірна вуздечка, стремена, позолота, султан, заплетена грива, номер серії КОР.  Орієнтовно ${HamletServer.usd59[Mathf.Min(k++,2)]}","note");
                DealSure(Wrapped(card),"Отримати тестовою квитанцією",DealAct.Test,0,i); var s=host.Hero.Stable; foreach(var h in s.horses.Where(h=>h.test && h.line==l.id)) DealSure(Wrapped(card),$"Повернути покупку: {h.name}",DealAct.Refund,0,h.id);
            }
        }
    }
}
