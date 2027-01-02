using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    // Service in the army: how one gets there, what it asks and what it can do.
    public sealed partial class GameHud
    {
        static string RankIcon(Rank k)=>k.decree switch { Decree.Watch=>"a_Guard", Decree.Cargo=>"a_Orders", Decree.Toll=>"a_Market", _=>"a_Bag" };
        string Might(Rank k)=>k.decree switch
        {
            Decree.Watch when host.SideOf(k)>Side.Crown=>"Щодня призначає патруль або охорону садиби",
            Decree.Purchase when host.SideOf(k)>Side.Crown=>"Щодня обирає товар для закупівлі за підвищеною ціною у цьому дворі",
            Decree.Watch when host.SideOf(k)==Side.Crown=>"Щодня вирішує, що стережуть гайдуки: шлях до Мостища чи чиюсь садибу",
            Decree.Toll=>"Щодня встановлює мито для чужих і має від нього п’яту частину", Decree.Purchase when host.SideOf(k)==Side.Crown=>"Щодня вирішує, за що замок платить дорожче",
            Decree.Watch=>"Щодня вирішує, що стереже дозор: шлях, хутір чи чиюсь садибу", Decree.Cargo=>"Щодня пише до міста, що має привезти віз Микити", _=>"Щодня вирішує, за що військо платить дорожче"
        };
        static string Signed(float v)=>v<0?"−"+Mathf.RoundToInt(-v):"+"+Mathf.RoundToInt(v);
        // Game seconds as minutes on the player's own clock.
        string RealTime(double seconds)=>$"{Mathf.Max(1,Mathf.CeilToInt((float)seconds/(host.gameSecondsPerSecond*60)))} хв";

        void DrawRank(VisualElement into,Neighbour n,FolkHouse h)
        {
            var k=host.RankOf(h);
            var d=host.NewsOf(k);
            if(d==null) return;
            host.Ties.Regards.TryGetValue(k.home,out var r);
            var rules=host.farm.ranks;
            into.Text(d.mine?"Ваша служба":"Служба • "+Labels.Name(h.Rule.side),"subtitle spaced");
            var card=into.Box("section rank"+(d.mine?" mine":""),true);
            var top=card.Box("row",true);
            top.Icon(kit.Of(RankIcon(k)),"icon-l");
            var body=top.Box("grow folk-body",true);
            body.Text(k.name,"subtitle");
            body.Text(d.mine?"Це ваша посада":d.player?"Зараз служить гравець "+d.name:$"Зараз служить {d.name}. Гравець може його заступити","note");
            body.Text(Might(k),"note dark");
            string land=Town(h)?"Crown":"Host";
            bool purse=host.KeeperOf(land)==k;
            if(purse) body.Text($"Відає казною й податком на купівлю, зараз {host.TaxAt(land)}%","note dark");
            body.Text("Сьогодні:  "+host.DecreeLine(k,d.pick),"rank-today");
            var side=top.Box("folk-side",true);
            Button Act(Parley act,string classes,string text,AudioClip good) => Push(side,classes,()=>Sound(host.Speak(Me,act,n)?good:kit.sounds.error),text);

            if(!string.IsNullOrEmpty(r?.verdict)) card.Text(r.verdict,"rank-verdict");
            if(purse) Push(side,"action",()=>{ taxes=true; powers=holds=false; Show(Panel.Realm); },"Податки й казна");
            // What was earned waits for him even when he does not serve any more.
            if(d.mine || r?.owed>0) DrawWage(side,n,r?.owed ?? 0);
            if(d.mine) DrawService(card,side,n,k,d); else
            {
                var no=host.Unfit(k);
                if(d.answer<0)
                {
                    Act(Parley.Plead,"action strong","Проситися",kit.sounds.done).SetEnabled(no==null);
                    if(no==null && host.MeritOf(k).Total<=d.rival) side.Text($"Поки що сильніший {d.name}","note folk-why");
                    else if(no!=null && !no.StartsWith("Ще треба")) side.Text(no,"note folk-why");
                    foreach(var (done,text) in host.StepsTo(k)) body.Text((done?"✓  ":"○  ")+text,done?"note":"note dark");
                }
                else
                {
                    var wait=side.Text("","note folk-why");
                    live.Add(()=>wait.Set(d.answer==0?"Прохання подано. Рішення, коли скінчиться чинна служба":host.Seconds>=d.answer?"Ось-ось вирішать":"Прохання подано. Рішення за "+RealTime(d.answer-host.Seconds)));
                }
                if(d.others>0) side.Text($"Просяться ще: {d.others}","note folk-why");

                // Every part of the score, so that nobody has to guess what is missing.
                var m=host.MeritOf(k);
                var sum=card.Box("row rank-sum",true);
                void Part(string name,float v,string how)
                {
                    var p=sum.Box("rank-part",true);
                    p.Text(Signed(v),v<0?"number alert":"number");
                    p.Text(name,"name");
                    p.Text(how,"note");
                }
                Part("Уміння",m.skill,$"{Mathf.RoundToInt(m.skill/rules.skill)} з {rules.skillMost}: свідоцтво й справи");
                Part(Town(h)?"Довіра містечка":"Довіра війська",m.trust,"усі три керівники");
                Part("Приязнь",m.regard,"до вас "+h.Rule.office.to);
                Part("Служба",m.terms,"відслужені строки");
                Part(Town(h)?"Слово урядника":"Слово гетьмана",m.ally,m.ally>0?Town(h)?"урядник за вас":"гетьман за вас":$"з приязні {rules.allied:0}");
                if(m.renown>0) Part("Заклади",m.renown,"слава вашої торгівлі й школи");
                if(m.scandals>0) Part("Звільнення",-m.scandals,"про це пам’ятають");
                float most=Mathf.Max(60,Mathf.Max(m.Total,d.rival));
                var duel=card.Box("row rank-duel",true);
                void Side(string name,float v,string tone) { var s=duel.Box("grow rank-side",true); s.Text($"{name}:  {v:0}","note dark"); s.Bar(tone).Fill(v/most); }
                Side("Ваш бал",m.Total,m.Total>d.rival?"green":"gold");
                Side(d.name,d.rival,"teal");
            }
        }

        void DrawWage(VisualElement side,Neighbour n,int owed)
        {
            var pay=Push(side,owed>0?"action strong":"action",()=>Sound(host.Speak(Me,Parley.Wage,n)?kit.sounds.coins:kit.sounds.error),owed>0?$"Платня  +{owed}":"Платні поки немає");
            pay.SetEnabled(owed>0);
        }

        void DrawService(VisualElement card,VisualElement side,Neighbour n,Rank k,RankNews d)
        {
            var rules=host.farm.ranks;
            float pressed=-10;
            var leave=Push(side,"action sell",()=>
            {
                if(Time.unscaledTime-pressed>4) { pressed=Time.unscaledTime; return; }
                Sound(host.Speak(Me,Parley.Resign,n)?kit.sounds.click:kit.sounds.error);
            },"Скласти посаду");
            live.Add(()=>leave.Set(Time.unscaledTime-pressed<4?"Точно скласти?":"Скласти посаду"));

            var sum=card.Box("row rank-sum",true);
            var days=sum.Box("rank-part",true);
            days.Text($"{d.served} / {rules.days}","number");
            days.Text("Дні зі справою","name");
            days.Text($"весь строк дає ще {rules.bonus} монет","note");
            var today=sum.Box("rank-part wide",true);
            today.Text(d.did?"Є":"Ще ні","number"+(d.did?"":" alert"));
            today.Text("Справа цього дня","name");
            today.Text(d.did?$"на світанку платня +{k.pay}":host.Company.Count>0?"виконайте доручення вище або передайте його іншому":"виконайте доручення, воно вище","note");
            var bad=sum.Box("rank-part",true);
            bad.Text($"{d.strikes} / {rules.warnings}","number"+(d.strikes>0?" alert":""));
            bad.Text("Попередження","name");
            bad.Text("на третьому звільняють","note");

            card.Text(d.chosen?"Наказ на сьогодні дано. Новий можна дати на світанку":"Дайте наказ на сьогодні","name rank-ask");
            card.Text(k.decree switch
            {
                Decree.Watch when Town(host.HomeOf(n))=>"Діє до світанку. Коли шлях під вартою, зранку кожна родина містечка має свій крам",
                Decree.Toll=>"Діє до світанку. П’ята частина зібраного мита піде до вашої платні",
                Decree.Watch=>"Діє до світанку. Віз повертається близько 15:00: він дійде цілим, коли дозор тоді на шляху",
                Decree.Cargo=>"Віз вирушає о 5:00 і повертається близько 15:00. За дорогу платить військо",
                _=>Town(host.HomeOf(n))?"Діє до світанку. Зайве лишиться в коморі":"Діє до світанку. Зайве лишиться в обозі"
            },"note");
            var list=card.Box("row rank-choices",true);
            var choices=host.Choices(k);
            for(int i=0;i<choices.Count;i++)
            {
                int at=i;
                var b=Push(list,"action rank-choice"+(choices[i]==d.pick?" on":""),()=>Sound(host.Speak(Me,Parley.Decree,n,at)?kit.sounds.done:kit.sounds.error),"");
                if(HamletServer.Known(choices[i],out var item)) b.Icon(kit.Of(item),"icon-s");
                b.Text(host.NameOf(k,choices[i]),"");
                b.SetEnabled(!d.chosen);
            }
        }

        // What the men in service have decided for today, for everybody to read.
        bool allLands;
        void DrawDecrees(VisualElement into)
        {
            if(host.Ranks.Length==0) return;
            foreach(var land in Countries48)
            {
            // Other countries are far away: their affairs are read on demand.
            if(land!=host.MySide && !allLands) continue;
            var box=into.Box("section quest-others",true);
            var seat=land switch{Side.Host=>"Криничне • гетьман",Side.Crown=>"Королівський двір • король",Side.Free=>"Січ • кошовий",Side.Tsar=>"Путивль • цар",_=>"Ор-Капи • хан"};
            box.Text(Labels.Name(land)+" • "+seat,"subtitle");
            box.Text(land==host.MySide?"Для заяви на службу підійдіть до керівника й натисніть ‹E›":"Для служби потрібне підданство цієї сторони","note");
            foreach(var d in host.Ranks)
            {
                if(Array.Find(host.farm.ranks.list,x=>x.id==d.id) is not {} k || host.SideOf(k)!=land) continue;
                var line=box.Box("row",true);
                line.Icon(kit.Of(RankIcon(k)),"icon-s");
                line.Text(host.DecreeLine(k,d.pick),"note dark grow gap");
                line.Text(k.name+" • "+(d.mine?"ви":d.name),"note");
                var official=Array.Find(host.folk,n=>n && n.home==k.home);
                if(official)Push(line,"chip small",()=>{GoTo(official.transform.position,official.called);Show(Panel.None);},"↗ "+official.called);
            }
            }
            Push(Wrapped(into),"action",()=>{ allLands=!allLands; drawn=0; },allLands?"Лише мій край":"Що діється в інших краях");
        }
    }
}



