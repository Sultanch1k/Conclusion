using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    // A place of business: what it gives to a guest, what it brings to its owner.
    public sealed partial class GameHud
    {
        Color FirmColour(Firm p)=>host.Mine(host.StateOf(p))?new Color(.26f,.62f,.32f):host.StateOf(p).name!=""?new Color(.25f,.45f,.75f):new Color(.62f,.36f,.66f);

        void DrawFirm(VisualElement into,Firm p)
        {
            var d=host.StateOf(p);
            bool mine=host.Mine(d);
            void Do(VisualElement row,string text,FirmAct what,int n=0,bool strong=false)=>Push(row,strong?"action strong":"action",()=>
            {
                bool ok=host.Business(Me,what,p,n);
                Sound(ok?what is FirmAct.Collect or FirmAct.Buy or FirmAct.Return?kit.sounds.coins:kit.sounds.done:kit.sounds.error); drawn=0;
            },text);

            into.Text(p.name,"subtitle");
            if(p.station && !DrawStation(into,p)) return;
            if(host.Gambles(facing)) DrawTable(into,facing);
            var guest=into.Box("section",true);
            if(d.broken)
            {
                guest.Text("Зачинено: "+p.breaks,"name alert");
                var cost=guest.Box("row folk-cost",true);
                foreach(var c in p.mend) { cost.Icon(kit.Of(c.item),"icon-s"); cost.Text($"{host.Bag[c.item]}/{c.n}",host.Bag[c.item]<c.n?"number alert":"number"); }
                Do(guest.Box("row fields",true),mine?"Полагодити":$"Полагодити за винагороду {host.Firms.thanks}",FirmAct.Repair,0,true);
            }
            else if(p.station)
            {
                guest.Text(p.serves+": "+p.gain,"note dark");
                var ways=guest.Box("row fields wrap",true); ways.style.flexWrap=Wrap.Wrap;
                for(int i=0;i<host.Firms.places.Length;i++) { var q=host.Firms.places[i]; if(q.station && q!=p) Do(ways,$"{q.name} ({SideName(q.side)}), {host.RideCost(p,q)}",FirmAct.Ride,i); }
            }
            else
            {
                guest.Text(p.gain,"note dark");
                if(p.takes!=Item.Count) guest.Text($"Потрібно: {Labels.Name(p.takes)} {host.Bag[p.takes]}/{p.takesN}","note");
                Do(guest.Box("row fields",true),mine?p.serves+", для вас даром":$"{p.serves}, {host.FeeOf(p)} монет",FirmAct.Use,0,true);
            }
            if(host.BoonNote() is {Length:>0} note) guest.Text("Діє: "+note,"note gain");

            into.Text(mine?"Ваш заклад":"Господарство","subtitle spaced");
            var own=into.Box("section",true);
            own.Text($"Чистий прибуток до {host.DayOf(p)} монет на день, податок {host.TaxOf(p)}% іде в скарбницю держави","note dark");
            own.Text($"Щодня потрібно: {Labels.Name(p.need)} {p.daily}. Без припасів гостей утричі менше, а після поломки їх немає зовсім","note");
            if(!mine)
            {
                if(d.name!="") own.Text(d.ask>0?$"Власник {d.name} продає заклад":$"Власник {d.name}, не продається","name");
                if(d.name=="" || d.ask>0) { int price=host.PriceOf(p); Do(own.Box("row fields",true),$"Купити заклад, {price} монет",FirmAct.Buy,price); }
                return;
            }
            own.Text($"Каса: {d.till} монет.  Припасів на {d.stock/p.daily} дн.  Сплачено податків: {d.taxed}",d.stock<p.daily?"note alert":"note gain");
            var row=own.Box("row fields",true);
            Do(row,$"Забрати {d.till}",FirmAct.Collect,0,true);
            Do(row,$"Поповнити запас: {Labels.Name(p.need)} {host.Bag[p.need]}",FirmAct.Supply);
            own.Text("Ціна для гостей: дешево кличе більше людей, дорого дає більше з кожного","note");
            var fees=own.Box("row quick",true);
            for(int i=0;i<3;i++) { int n=i; Push(fees,"chip small"+(d.fee==i?" on":""),()=>{ host.Business(Me,FirmAct.Fee,p,n); drawn=0; },FirmRules.fees[i]); }
            own.Text("Продаж іншому гравцеві","note");
            var asks=own.Box("row quick",true);
            for(int i=0;i<4;i++) { int n=i; Push(asks,"chip small"+(d.ask==i?" on":""),()=>{ host.Business(Me,FirmAct.Price,p,n); drawn=0; },i==0?"не продаю":$"за {Mathf.RoundToInt(p.price*FirmRules.asks[i])}"); }
            float sure=-10;
            Button back=null; back=Push(own.Box("row fields",true),"action",()=>
            {
                if(Time.unscaledTime-sure>4) { sure=Time.unscaledTime; back.Set("Точно продати державі?"); return; }
                Sound(host.Business(Me,FirmAct.Return,p)?kit.sounds.coins:kit.sounds.error); drawn=0;
            },$"Продати державі за {Mathf.RoundToInt(p.price*host.Firms.back)}");
        }
        static string SideName(Side s)=>s switch{Side.Tsar=>"Московія",Side.Khan=>"Крим",Side.Crown=>"Річ Посполита",Side.Free=>"Січ",_=>"Військо"};

        // The list of them all, in the window of holdings.
        void DrawFirms(VisualElement into)
        {
            into.Text("Заклади","subtitle spaced");
            into.Text($"Лазні, кав’ярні, шинки й станції по всіх краях. Гостям вони дають силу, власникові прибуток. Разом до {host.Firms.most} закладів. Купують у господаря на місці","note");
            foreach(var p in host.Firms.places.OrderByDescending(p=>host.Mine(host.StateOf(p))))
            {
                var d=host.StateOf(p); bool mine=host.Mine(d);
                var card=into.Box("section",true); card.style.borderLeftWidth=6; card.style.borderLeftColor=FirmColour(p);
                card.Text($"{p.name}, {SideName(p.side)}"+(mine?"  •  ваш":d.name!=""?"  •  "+d.name:"")+(d.name!="" && d.ask>0?"  •  продається":""),"name");
                card.Text(p.gain,"note dark");
                card.Text(d.broken?"Зламано: "+p.breaks:mine?$"Каса {d.till}, припасів на {d.stock/p.daily} дн.":$"Ціна {host.PriceOf(p)}, прибуток до {host.DayOf(p)} на день",d.broken?"note alert":mine?"note gain":"note");
                var at=p.station?host.StationSpot(p):host.SpotOf(p);
                Push(card.Box("row fields",true),"action",()=>{ GoTo(at,p.name); Show(Panel.None); },"Показати дорогу");
            }
        }
    }
}
