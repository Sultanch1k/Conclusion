using UnityEngine;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    public sealed partial class GameHud
    {
        Label questBadge;

        static string QuestTitle(Quest q)=>q.kind==QuestKind.Letter?"Віднести лист:  "+q.target:q.kind==QuestKind.Hunt?(q.Band?"Розігнати ватагу":q.Bear?"Уполювати ведмедя":q.Wolf?(q.need>1?"Уполювати вовків":"Уполювати вовка"):q.need>1?"Уполювати кабанів":"Уполювати кабана"):
            "Привезти:  "+(System.Enum.TryParse<Item>(q.target,out var i)?Labels.Name(i):q.target);
        string QuestCause(Quest q)=>q.kind==QuestKind.Letter?"Віддайте лист у руки й принесіть відповідь.":q.Band?"Розбійники засіли коло шляху й грабують подорожніх.":!q.Board?host.SideOf(q)==Side.Crown?TownCause(q):ArmyCause(q):q.kind==QuestKind.Hunt?q.Far?(q.Bear?"Ведмідь не пускає людей до далекого лісу.":q.Wolf?"Зграя тримається біля дороги, подорожні бояться йти.":"Кабани внадилися до поля одного з поселенців."):
            (q.Bear?"Ведмідь оселився за хутором, і ніхто не зважується підійти.":q.Wolf?"Вовки ходять довкола хутора, люди бояться йти до лісу.":"Кабани внадилися до засіяних полів."):
            "У крамниці цього майже не лишилося, а люди питають.";
        static string TownCause(Quest q)=>q.kind==QuestKind.Hunt?q.Bear?"Ведмідь тримає дорогу, і вози з крамом стоять.":q.Wolf?"Зграя ходить за валом, худобу бояться виганяти.":"Кабани риють міські городи.":
            System.Enum.TryParse<Item>(q.target,out var i)?i switch
            {
                Item.Food or Item.Grain=>"Гайдукам і челяді треба харчів.", Item.Board or Item.Stone=>"Вал і частокіл просять ремонту.", Item.Leather=>"Потрібні ремені й чоботи для сторожі.",
                Item.Powder=>"Порох у замку відсирів.", Item.Arrow=>"На валу бракує стріл.", Item.Ingot or Item.Steel=>"Зброяреві нема з чого кувати.", Item.Brick or Item.Lime=>"Мури самі себе не полагодять.", Item.Nails or Item.Oak=>"Теслі стоять без діла.", _=>"Замкові це потрібно."
            }:"";
        static string ArmyCause(Quest q)=>q.kind==QuestKind.Hunt?q.Bear?"Ведмідь перейняв дорогу військовим роз’їздам.":q.Wolf?"Зграя лякає коней, і табун доводиться стерегти всю ніч.":"Кабани топчуть попас, де стоять військові коні.":
            System.Enum.TryParse<Item>(q.target,out var i)?i switch
            {
                Item.Food=>"Військо треба нагодувати.", Item.Arrow=>"Сагайдаки порожніють.", Item.Bullet=>"Куль лишилося на один бій.", Item.Board=>"Вози треба полагодити до походу.",
                Item.Leather=>"Потрібні ремені, підпруги й чоботи.", Item.Powder=>"Гармати без пороху мовчать.", Item.Saltpeter or Item.Sulfur=>"З цього роблять порох для гармат.", _=>"Військо цього потребує."
            }:"";
        Texture2D QuestIcon(Quest q)=>q.kind==QuestKind.Letter?kit.Of("a_Orders"):q.Band?kit.Of(Item.Sabre):q.kind==QuestKind.Hunt?q.Wolf || q.Bear?kit.Of("a_Guard"):kit.Of(Item.Bow):System.Enum.TryParse<Item>(q.target,out var i)?kit.Of(i):null;
        static string DaysLeft(double seconds)
        {
            int hours=Mathf.Max(1,Mathf.CeilToInt((float)seconds/3600));
            return hours<24?hours+" год":hours/24+" д"+(hours%24>0?$" {hours%24} год":"");
        }
        string QuestGoal(Quest q)=>q.kind==QuestKind.Goods || host.QuestCount(q)<q.need?
            (q.kind==QuestKind.Letter?QuestTitle(q):$"{QuestTitle(q)}  {Mathf.Min(host.QuestCount(q),q.need)}/{q.need}")+(q.Placed?"  •  "+Whither(host.Whereto(q) ?? q.at,true):""):q.Board?"Поверніться до Микити по нагороду":$"Поверніться до {host.AskerOf(q)}"+(host.Whereto(q) is {} at?"  •  "+Whither(at,true):"");
        string Whither(Vector3 at,bool brief=false)=>host.land?host.land.Whither(at,brief):"";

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
                var none=page.Box("section quest-none",true); none.style.flexShrink=0;
                none.Text("Зараз усі дають собі раду","subtitle");
                none.Text("Нове прохання з’явиться, коли в крамниці чогось забракне або звір підійде до хутора.","note");
            }
            int carried=0;
            foreach(var q in host.Quests) if(q.taken && q.Board) carried++;
            // The board and three leaders together may ask for more than fits into the window.
            var list=page.Add(new ScrollView(ScrollViewMode.Vertical){horizontalScrollerVisibility=ScrollerVisibility.Hidden},"scroll");
            DrawTale(list); DrawCases(list); DrawDyeCard(list); DrawAttireCard(list); DrawRelics(list);
            foreach(var quest in host.Quests)
            {
                var q=quest;
                bool ready=q.taken && host.QuestCount(q)>=q.need, some=q.taken && q.Board && q.kind==QuestKind.Goods && host.QuestCount(q)>q.have, trusted=q.taken || q.tier<=host.MostTier;
                var card=list.Box("section row quest"+(q.taken?" taken":""),true);
                card.Icon(QuestIcon(q),"recipe-icon");
                var body=card.Box("grow quest-body",true);
                body.Text(QuestTitle(q)+(q.kind==QuestKind.Letter?"":"  ×"+q.need),"subtitle");
                body.Text(QuestCause(q),"note");
                if(host.Whereto(q) is {} spot) body.Text((ready?"Куди вертатися:  ":"Де шукати:  ")+Whither(spot),"note dark");
                if(!q.Board) body.Text("Доручення "+host.AskerOf(q),"note");
                var pay=body.Box("row quest-pay",true);
                pay.Icon(kit.Of(Item.Coin),"icon-s");
                pay.Text(host.RewardFor(q).ToString(),"number");
                pay.Text($"{(q.Board?"репутація":"приязнь")} +{host.TrustBy(q):0}","note gap");
                var time=pay.Text("","note gap");
                live.Add(()=>time.Set((q.taken?"лишилося ":$"строк {host.DaysFor(q)} д, відповісти за ")+DaysLeft(q.until-host.Seconds)));
                if(q.taken)
                {
                    var bar=body.Bar(ready?"green":"gold");
                    bar.Fill((float)host.QuestCount(q)/q.need);
                }
                var side=card.Box("quest-side",true);
                if(q.taken) side.Text($"{Mathf.Min(host.QuestCount(q),q.need)} / {q.need}","number quest-count");
                if(!q.Board) side.Text(ready?host.SideOf(q) switch{Side.Crown=>"Доповідайте в Мостищі",Side.Tsar=>"Доповідайте в Путивлі",Side.Khan=>"Доповідайте в Ор-Капи",Side.Free=>"Доповідайте на Січі",_=>"Доповідайте в таборі"}:"","note quest-trust");
                var go=!q.Board?null:Push(side,"action strong",()=>
                {
                    int coins=host.RewardFor(q);
                    var no=q.taken?host.FinishQuest(Me,q.id):host.TakeQuest(Me,q.id);
                    Sound(no!=null && !no.StartsWith(HamletServer.Part)?kit.sounds.error:no!=null?kit.sounds.done:q.taken && ready?kit.sounds.coins:kit.sounds.done);
                    // A guest hears the answer from the host.
                    if(no!=null || !host.Visiting) host.Report(no??(ready?$"Дякуємо!  +{coins} монет":"Доручення прийнято"));
                },!q.taken?"Узятися":some && !ready?"Здати частину":"Здати",kit.sounds.click);
                go?.SetEnabled(host.AtMarket && (q.taken?ready || some:trusted && carried<host.farm.quests.hold));
                if(!trusted) side.Text($"Потрібна репутація {host.TrustNeeded(q):0}","note quest-trust");
                // The board is for everybody, only one's own promise can be taken back.
                if(!q.taken && !host.AloneAtBoard) continue;
                float pressed=-10;
                Button drop=null;
                drop=Push(side,"action sell",()=>
                {
                    if(q.taken && Time.unscaledTime-pressed>4) { pressed=Time.unscaledTime; return; }
                    host.DropQuest(Me,q.id);
                },"Відмовитися");
                live.Add(()=>drop.Set(Time.unscaledTime-pressed<4?(q.Board?"Точно? Репутація −"+host.farm.quests.loss:"Точно? Приязнь −"+host.farm.camp.loss):"Відмовитися"));
            }
            if(host.Promises.Count>0) DrawPromises(list);
            DrawDecrees(list);
        }
        void DrawPromises(VisualElement list)
        {
            var rest=list.Box("section quest-others",true);
            rest.Text("Хто за що взявся","subtitle");
            foreach(var x in host.Promises)
            {
                var line=rest.Box("row",true);
                line.Icon(QuestIcon(x.quest),"icon-s");
                line.Text(x.name+":  "+QuestTitle(x.quest),"note dark grow gap");
                line.Text(x.quest.kind==QuestKind.Hunt?$"{x.quest.have} / {x.quest.need}":"×"+x.quest.need,"note");
            }
        }
    }
}
