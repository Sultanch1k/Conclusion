using UnityEngine;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    public sealed partial class GameHud
    {
        Label questBadge;

        static string QuestTitle(Quest q)=>q.kind==QuestKind.Hunt?(q.Bear?"Уполювати ведмедя":q.Wolf?(q.need>1?"Уполювати вовків":"Уполювати вовка"):"Уполювати кабана"):
            "Привезти:  "+(System.Enum.TryParse<Item>(q.target,out var i)?Labels.Name(i):q.target);
        static string QuestCause(Quest q)=>q.kind==QuestKind.Hunt?(q.Bear?"Ведмідь оселився за хутором, і ніхто не зважується підійти.":q.Wolf?"Вовки ходять довкола хутора, люди бояться йти до лісу.":"Кабани внадилися до засіяних полів."):
            "У крамниці цього майже не лишилося, а люди питають.";
        Texture2D QuestIcon(Quest q)=>q.kind==QuestKind.Hunt?q.Wolf || q.Bear?kit.Of("a_Guard"):kit.Of(Item.Bow):System.Enum.TryParse<Item>(q.target,out var i)?kit.Of(i):null;
        static string DaysLeft(double seconds)
        {
            int hours=Mathf.Max(1,Mathf.CeilToInt((float)seconds/3600));
            return hours<24?hours+" год":hours/24+" д"+(hours%24>0?$" {hours%24} год":"");
        }
        string QuestGoal(Quest q)=>q.kind==QuestKind.Goods || host.QuestCount(q)<q.need?
            $"{QuestTitle(q)}  {Mathf.Min(host.QuestCount(q),q.need)}/{q.need}":"Поверніться до Микити по нагороду";

        void DrawQuests()
        {
            var top=page.Box("row market-top",true);
            top.Icon(kit.Of("p_Mykyta"),"portrait");
            var who=top.Box("grow",true);
            who.Text("Микита передає прохання хутора","name");
            who.Text(host.AtMarket?"Оберіть, за що візьметеся":"Щоб узяти або здати доручення, підійдіть до прилавка","note");
            var trust=top.Box("trust",true);
            trust.Text($"Репутація  {host.Reputation:0} зі 100","note dark");
            trust.Bar("teal").Fill(host.Reputation/100);

            if(host.Quests.Count==0)
            {
                var none=page.Box("section quest-none",true);
                none.Text("Зараз усі дають собі раду","subtitle");
                none.Text("Нове прохання з’явиться, коли в крамниці чогось забракне або звір підійде до хутора.","note");
                return;
            }
            foreach(var quest in host.Quests)
            {
                var q=quest;
                bool ready=q.taken && host.QuestCount(q)>=q.need;
                var card=page.Box("section row quest"+(q.taken?" taken":""),true);
                card.Icon(QuestIcon(q),"recipe-icon");
                var body=card.Box("grow quest-body",true);
                body.Text(QuestTitle(q)+"  ×"+q.need,"subtitle");
                body.Text(QuestCause(q),"note");
                var pay=body.Box("row quest-pay",true);
                pay.Icon(kit.Of(Item.Coin),"icon-s");
                pay.Text(q.reward.ToString(),"number");
                pay.Text($"репутація +{host.TrustFor(q):0}","note gap");
                var time=pay.Text("","note gap");
                live.Add(()=>time.Set((q.taken?"лишилося ":$"строк {host.DaysFor(q)} д, відповісти за ")+DaysLeft(q.until-host.Seconds)));
                if(q.taken)
                {
                    var bar=body.Bar(ready?"green":"gold");
                    bar.Fill((float)host.QuestCount(q)/q.need);
                }
                var side=card.Box("quest-side",true);
                if(q.taken) side.Text($"{Mathf.Min(host.QuestCount(q),q.need)} / {q.need}","number quest-count");
                var go=Push(side,"action strong",()=>
                {
                    int coins=q.reward;
                    var no=q.taken?host.FinishQuest(Me,q.id):host.TakeQuest(Me,q.id);
                    Sound(no!=null?kit.sounds.error:q.taken && ready?kit.sounds.coins:kit.sounds.done);
                    host.Report(no??(ready?$"Дякуємо!  +{coins} монет":"Доручення прийнято"));
                },q.taken?"Здати":"Узятися",kit.sounds.click);
                go.SetEnabled(host.AtMarket && (!q.taken || ready));
                float pressed=-10;
                Button drop=null;
                drop=Push(side,"action sell",()=>
                {
                    if(q.taken && Time.unscaledTime-pressed>4) { pressed=Time.unscaledTime; return; }
                    host.DropQuest(Me,q.id);
                },"Відмовитися");
                live.Add(()=>drop.text=Time.unscaledTime-pressed<4?"Точно? Репутація −"+host.farm.quests.loss:"Відмовитися");
            }
        }
    }
}
