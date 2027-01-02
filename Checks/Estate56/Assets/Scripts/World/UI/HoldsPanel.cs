using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    // The holdings, the thrones and the road that joins them.
    public sealed partial class GameHud
    {
        Color HoldColour(Lair l)=>l.throne?new Color(.93f,.71f,.16f):host.HolderOf(l)==null?new Color(.45f,.44f,.42f):host.Mine(l)?new Color(.26f,.62f,.32f):new Color(.25f,.45f,.75f);
        string Onward()=>host.NextStep is {} s?"Шлях:  "+s.text:null;
        void DrawHolds(VisualElement into)
        {
            var w=host.Wilds;
            into.Text("Шлях","subtitle");
            var road=into.Box("section",true);
            if(host.NextStep is {} step)
            {
                road.Text($"{host.MyPath.step+1} з {w.path.Length}.  {step.text}","name");
                road.Text($"Нагорода {step.coins} монет","note gain");
                road.Bar("gold").Fill(host.MyPath.step/(float)w.path.Length);
                if(host.StepSpot() is {} at) Push(road,"action",()=>{ GoTo(at,"Шлях"); Show(Panel.None); },"Показати дорогу");
            }
            else road.Text("Шлях пройдено. Край знає ваше ім’я","name");
            DrawHorses(into);
            into.Text($"Володіння, ваших {host.Holdings}","subtitle spaced");
            into.Text("Розбийте ватагу й станьте коло прапора. Товар копиться три дні, його забирають коло прапора. Без варти ватага повернеться","note");
            foreach(var l in w.places) if(!l.throne) Card(l);
            DrawFirms(into);
            into.Text("Престоли","subtitle spaced");
            into.Text($"Потрібна війна між державами, {w.holdings} володіння й сусіднє з престолом місце. Виклик кидають правителю в розмові","note");
            foreach(var l in w.places) if(l.throne && l.seat!=host.MySide) Card(l);
            if(host.MySide!=Side.Crown) into.Box("section",true).Text("Королівський двір: візьміть останнім походом. Назавжди "+HamletServer.GiftOf(Side.Crown)+(host.Trophy(Side.Crown)?"  •  здобуто":""),host.Trophy(Side.Crown)?"note gain":"note dark");

            void Card(Lair l)
            {
                var d=host.HolderOf(l);
                bool mine=host.Mine(l);
                var card=into.Box("section",true);
                card.style.borderLeftWidth=6; card.style.borderLeftColor=HoldColour(l);
                card.Text(l.name+(d==null?l.throne?"":"  •  ватага":mine?"  •  ваше":"  •  "+d.name),"name");
                card.Text($"{Labels.Name(l.good)} {l.perDay} на день: {l.what}","note dark");
                if(l.throne) card.Text("Назавжди: "+HamletServer.GiftOf(l.seat)+(host.Trophy(l.seat)?"  •  здобуто":""),host.Trophy(l.seat)?"note gain":"note");
                if(l.throne && d==null && host.Refuses(l) is {} no) card.Text(no,"note alert");
                if(mine) card.Text($"Чекає: {host.Pile(l)}.  Лишилося {host.Eta(d.until-host.Seconds)}","note gain");
                var row=card.Box("row fields",true);
                var at=host.SpotOf(l);
                Push(row,"action",()=>{ GoTo(at,l.name); Show(Panel.None); },"Показати дорогу");
                if(mine && !l.throne) Push(row,"action",()=>{ Sound(host.Holding(Me,0,l)?kit.sounds.done:kit.sounds.error); drawn=0; },$"Варта на {w.guard:0} дні, {host.GuardPrice}").SetEnabled(host.Bag[Item.Coin]>=host.GuardPrice);
            }
        }
    }
}
