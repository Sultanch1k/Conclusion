using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    // The taxes of every land and what its treasury pays for. Whoever keeps them decides here, everybody else can read.
    public sealed partial class GameHud
    {
        bool taxes, powers, holds;
        // The tax that is on the slider and has not been announced yet.
        readonly Dictionary<string,int> wished=new();

        void DrawCountry()
        {
            var bar=page.Box("row tabs",true);
            Push(bar,"action tab"+(taxes || powers || holds?"":" on"),()=>{ taxes=powers=holds=false; drawn=0; },"Громада");
            Push(bar,"action tab"+(taxes && !powers && !holds?" on":""),()=>{ taxes=true; powers=holds=false; drawn=0; },"Податки й казна");
            Push(bar,"action tab"+(powers && !holds?" on":""),()=>{ powers=true; holds=false; drawn=0; },"Держави");
            Push(bar,"action tab"+(holds?" on":""),()=>{ holds=true; drawn=0; },"Володіння");
            if(holds) { DrawHolds(page.Add(new ScrollView(ScrollViewMode.Vertical){horizontalScrollerVisibility=ScrollerVisibility.Hidden},"scroll")); return; }
            if(powers) { DrawPowers(page.Add(new ScrollView(ScrollViewMode.Vertical){horizontalScrollerVisibility=ScrollerVisibility.Hidden},"scroll")); return; }
            if(!taxes) { DrawRealm(); return; }
            var rules=host.farm.taxes;
            var scroll=page.Add(new ScrollView(ScrollViewMode.Vertical){horizontalScrollerVisibility=ScrollerVisibility.Hidden},"scroll");
            scroll.Text($"Податок додається до кожної купівлі на цій землі. {rules.wear*100:0}% його з’їдають збирачі, папір і дорога, і ці гроші зникають зі світу. Решта лягає в казну.","note");
            foreach(var id in host.Countries()) DrawState(scroll,id);
        }
        void DrawState(VisualElement into,string id)
        {
            var rules=host.farm.taxes;
            var s=host.State(id) ?? new StateData{id=id};
            bool mine=host.Keeps(id);
            var card=into.Box("section rank"+(mine?" mine":""),true);
            var top=card.Box("row",true);
            top.Icon(kit.Of("a_Market"),"icon-l");
            var body=top.Box("grow folk-body",true);
            body.Text(host.NameOfState(id)+(id==host.MyState?"  •  ваша держава":""),"subtitle");
            body.Text(mine?"Податками й казною відаєте ви":"Податками й казною відає "+host.KeeperName(id),"note dark");
            var sum=card.Box("row rank-sum",true);
            Figure(sum,s.tax+"%","Податок на купівлю",s.tax==0?"нічого зверху":$"до товару за 100 монет ще {s.tax}");
            Figure(sum,host.CoinsOf(id).ToString(),"У казні",$"з того, що понад {rules.calm}, щодня тане десята частина");
            Figure(sum,s.gone.ToString(),"Витрачено назавжди","ці монети вже не повернуться");

            if(mine)
            {
                int wish=wished.TryGetValue(id,out var w)?w:s.tax;
                var row=card.Box("row setting",true);
                var name=row.Text($"Новий податок  {wish}%","name setting-name");
                var slide=row.Add(new SliderInt(0,rules.most){focusable=false,value=wish},"slider");
                Button go=null;
                bool rested=s.day!=host.FolkDays;
                slide.RegisterValueChangedCallback(e=>
                {
                    int to=Mathf.RoundToInt(e.newValue/(float)rules.step)*rules.step;
                    wished[id]=to;
                    slide.SetValueWithoutNotify(to);
                    name.Set($"Новий податок  {to}%");
                    go.SetEnabled(rested && to!=s.tax);
                });
                go=Push(row,"action strong",()=>
                {
                    int to=wished.TryGetValue(id,out var n)?n:s.tax;
                    bool ok=host.Tax(Me,id,false,to);
                    Sound(ok?kit.sounds.done:kit.sounds.error);
                    if(ok) wished.Remove(id);
                },"Оголосити");
                go.SetEnabled(rested && wish!=s.tax);
                card.Text(rested?"Міняти можна раз на день. Високий податок наповнює казну, та крамниці біля вас продають менше.":"Сьогодні вже оголошено, наступна зміна на світанку.","note");
            }

            foreach(var one in rules.list)
            {
                var o=one;
                int left=s.until[(int)o.what]-host.FolkDays;
                var line=card.Box("row rank-choices",true);
                line.Icon(kit.Of(o.what switch { Outlay.Watch=>"a_Guard", Outlay.Bread=>"a_Berries", Outlay.Crafts=>"a_Work", _=>"a_Orders" }),"icon-s");
                line.Text(o.name+":  "+o.note,left>0?"note dark grow gap":"note grow gap");
                if(left>0) line.Text(left==1?"до світанку":$"ще {left} дні","note gain");
                else if(mine) Push(line,"action",()=>Sound(host.Tax(Me,id,true,Array.IndexOf(rules.list,o))?kit.sounds.done:kit.sounds.error),$"Оплатити {o.cost}").SetEnabled(host.CoinsOf(id)>=o.cost);
                else line.Text(o.cost+" монет","note");
            }
        }
        int TaxSign()
        {
            var sign=new HashCode();
            sign.Add(HorseSign()); sign.Add(taxes); sign.Add(powers); sign.Add(holds); sign.Add((int)(host.Seconds/1800)); sign.Add(host.FolkRevision); sign.Add(host.FolkDays); sign.Add(host.MyRank);
            foreach(var s in host.States) { sign.Add(s.id); sign.Add(s.tax); sign.Add(host.CoinsOf(s.id)); sign.Add(s.gone); sign.Add(s.day); foreach(int d in s.until) sign.Add(d); }
            return sign.ToHashCode();
        }
        // Under a list of prices.
        string TaxNote(string state) => host.TaxAt(state) is > 0 and var t?$"  Податок {t}% уже в ціні ({host.NameOfState(state)}).":"";
    }
}
