using UnityEngine;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    public sealed partial class GameHud
    {
        Label questBadge;

        static string QuestTitle(Quest q)=>q.kind==QuestKind.Hunt?(q.Bear?"Уполювати ведмедя":q.Wolf?(q.need>1?"Уполювати вовків":"Уполювати вовка"):q.need>1?"Уполювати кабанів":"Уполювати кабана"):
            "Привезти:  "+(System.Enum.TryParse<Item>(q.target,out var i)?Labels.Name(i):q.target);
        static string QuestCause(Quest q)=>q.kind==QuestKind.Hunt?q.Far?(q.Bear?"Ведмідь не пускає людей до далекого лісу.":q.Wolf?"Зграя тримається біля дороги, подорожні бояться йти.":"Кабани внадилися до поля одного з поселенців."):
            (q.Bear?"Ведмідь оселився за хутором, і ніхто не зважується підійти.":q.Wolf?"Вовки ходять довкола хутора, люди бояться йти до лісу.":"Кабани внадилися до засіяних полів."):
            "У крамниці цього майже не лишилося, а люди питають.";
        Texture2D QuestIcon(Quest q)=>q.kind==QuestKind.Hunt?q.Wolf || q.Bear?kit.Of("a_Guard"):kit.Of(Item.Bow):System.Enum.TryParse<Item>(q.target,out var i)?kit.Of(i):null;
        static string DaysLeft(double seconds)
        {
            int hours=Mathf.Max(1,Mathf.CeilToInt((float)seconds/3600));
            return hours<24?hours+" год":hours/24+" д"+(hours%24>0?$" {hours%24} год":"");
        }
        string QuestGoal(Quest q)=>q.kind==QuestKind.Goods || host.QuestCount(q)<q.need?
            $"{QuestTitle(q)}  {Mathf.Min(host.QuestCount(q),q.need)}/{q.need}"+(q.Far?"  •  "+Whither(q.at,true):""):"Поверніться до Микити по нагороду";
        // A spot by the name of the nearest place, or by the way to it from there.
        string Whither(Vector3 at,bool brief=false)
        {
            var land=host.land;
            if(!land) return "";
            var spot=new Vector2(at.x,at.z);
            Lands.Place best=null;
            float near=float.MaxValue;
            foreach(var p in land.places)
            {
                if(!p.chart || System.Array.Exists(land.lots,l=>l.name==p.name)) continue;
                float d=(p.at-spot).magnitude-p.radius;
                if(d>=near) continue;
                near=d;
                best=p;
            }
            if(best==null) return "";
            var off=spot-best.at;
            return brief || near<15?best.name:$"{best.name}, {Mathf.RoundToInt(off.magnitude/10)*10} м на {Side(off)}";
        }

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
            }
            int carried=0;
            foreach(var q in host.Quests) if(q.taken) carried++;
            foreach(var quest in host.Quests)
            {
                var q=quest;
                bool ready=q.taken && host.QuestCount(q)>=q.need, some=q.taken && q.kind==QuestKind.Goods && host.QuestCount(q)>q.have, trusted=q.taken || q.tier<=host.MostTier;
                var card=page.Box("section row quest"+(q.taken?" taken":""),true);
                card.Icon(QuestIcon(q),"recipe-icon");
                var body=card.Box("grow quest-body",true);
                body.Text(QuestTitle(q)+"  ×"+q.need,"subtitle");
                body.Text(QuestCause(q),"note");
                if(q.Far) body.Text("Де шукати:  "+Whither(q.at),"note dark");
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
                    Sound(no!=null && !no.StartsWith(HamletServer.Part)?kit.sounds.error:no!=null?kit.sounds.done:q.taken && ready?kit.sounds.coins:kit.sounds.done);
                    // A guest hears the answer from the host.
                    if(no!=null || !host.Visiting) host.Report(no??(ready?$"Дякуємо!  +{coins} монет":"Доручення прийнято"));
                },!q.taken?"Узятися":some && !ready?"Здати частину":"Здати",kit.sounds.click);
                go.SetEnabled(host.AtMarket && (q.taken?ready || some:trusted && carried<host.farm.quests.hold));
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
                live.Add(()=>drop.text=Time.unscaledTime-pressed<4?"Точно? Репутація −"+host.farm.quests.loss:"Відмовитися");
            }
            if(host.Promises.Count==0) return;
            var rest=page.Box("section quest-others",true);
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
