using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    // One window for every craftsman of the settlement: what he says, what he can do and what his house needs.
    public sealed partial class GameHud
    {
        Neighbour facing;
        float greetAgain;
        int heard;
        string answered="";

        static string RegardWord(float v)=>v<15?"Вас тут ще не знають":v<35?"До вас придивляються":v<55?"Вам тут раді":v<75?"Ви тут добрий знайомий":"Ви тут як рідні";

        void OpenFolk(Neighbour n)
        {
            if(host.Helpless) return;
            if(n.Asleep)
            {
                Sound(kit.sounds.error);
                host.Report(n.Name+" спить. Приходьте зранку");
                return;
            }
            facing=n;
            greetAgain=Time.time+20;
            answered="";
            heard=host.Ties.Spoken;
            Show(Panel.Folk);
            Sound(kit.sounds.open);
            host.Speak(Me,Parley.Greet,n);
            host.Speak(Me,Parley.Talk,n);
        }
        void LeaveFolk()
        {
            if(facing) host.Speak(Me,Parley.Leave,facing);
            facing=null;
        }

        // Runs while the window is open.
        void ListenToFolk()
        {
            if(!facing) return;
            var body=host.player.transform;
            if(!facing.isActiveAndEnabled || Vector3.Distance(body.position,facing.transform.position)>host.farm.folk.reach+2.5f) { Show(Panel.None); return; }
            facing.Attend(body);
            // The host lets him go when he hears nothing for a minute.
            if(host.Visiting && Time.time>greetAgain) { greetAgain=Time.time+20; host.Speak(Me,Parley.Greet,facing); }
            if(host.Ties.Spoken==heard) return;
            heard=host.Ties.Spoken;
            if(host.Ties.Speaker!=facing.called) return;
            answered=host.Ties.Words;
            facing.SpeakUntil=Time.time+Mathf.Clamp(answered.Length*.055f,1.6f,5);
            Sound(kit.sounds.talk);
        }

        void DrawFolk()
        {
            var n=facing;
            var h=host.HomeOf(n);
            // Never an empty sheet, whoever he is.
            if(h==null) { page.Text(n.called+", "+n.craft,"title folk-name"); var plain=page.Text("","saying-text"); live.Add(()=>plain.Set(answered==""?"…":answered)); DrawRelicTalk(page,n); return; }
            float opinion=host.OpinionOf(h), off=host.Discount(opinion);

            var top=page.Box("row market-top",true);
            top.Icon(kit.Of("p_"+n.GetComponent<VillagerPose>().visual.outfit.name) ?? kit.Of("p_Folk_"+(n.called switch{"Тугай-бей"=>"OrBey","Мурад"=>"Garrison1","Борис"=>"Voivode","Іларіон"=>"Clerk",_=>n.feminine?"TraderWife":"Trader"})),"portrait portrait-big");
            var who=top.Box("grow",true);
            who.Text(n.called+", "+n.craft,"title folk-name");
            var line=who.Box("folk-says",true).Text("","saying-text");
            live.Add(()=>line.Set(answered==""?"…":answered));
            var trust=top.Box("trust folk-trust",true);
            trust.Text(RegardWord(opinion),"name");
            trust.Bar("green").Fill(opinion/100);
            if(HamletServer.Leads(h)) trust.Text($"Довіра {Whose(h)} {host.CreditOf(h.Rule.side):0}","note dark");
            trust.Text(off>0?$"Приязнь {opinion:0}, знижка {Mathf.RoundToInt(off*100)}%":$"Приязнь {opinion:0} зі 100","note dark");
            Purse(top);

            var acts=page.Box("row folk-acts",true);
            Push(acts,"action",()=>host.Speak(Me,Parley.Talk,n),"Поговорити");
            if(h.Rule.news) Push(acts,"action strong",()=>host.Speak(Me,Parley.News,n),"Що чути в околиці?");
            var hours=acts.Text("","note gap");
            hours.Show(h.Rule.services.Length>0 && host.FirmOf(n)==null);
            live.Add(()=>hours.Set(h.Rule.army || HamletServer.Leads(h)?host.Works(h)?$"Приймає до {h.Rule.closes%24:0}:00":$"Приймає з {h.Rule.opens:0}:00 до {h.Rule.closes%24:0}:00":host.Works(h)?$"Працюють до {h.Rule.closes%24:0}:00":$"Зараз відпочивають. Працюють з {h.Rule.opens:0}:00 до {h.Rule.closes%24:0}:00"));

            if(host.FirmOf(n)==null && (Town(h) || h.Rule.side is Side.Tsar or Side.Khan))
            {
                float toll=host.Toll(h);
                string gate=toll>0?$"Мито для чужих {Mathf.RoundToInt(toll*100)}%, його вже враховано":h.Rule.side!=Side.Crown?"Ваш папір дійсний, мита немає":host.MySide==Side.Crown?"Ви підданий цієї держави, мита немає":host.IsCitizen?"Ви в міській книзі, мита немає":"Сьогодні вільний торг, мита немає";
                acts.Text((host.Fair && Town(h)?"Сьогодні торг, платять краще.  ":"")+gate,toll>0?"note gap alert":"note gap gain");
            }

            var scroll=page.Add(new ScrollView(ScrollViewMode.Vertical){horizontalScrollerVisibility=ScrollerVisibility.Hidden},"scroll folk-scroll");
            DrawRelicTalk(scroll,n);
            if(host.FirmOf(n) is {} firm) { DrawFirm(scroll,firm); return; }
            if(HamletServer.Leads(h)) { DrawMarch(scroll,n,h); DrawLiberty(scroll,n,h); DrawCharge(scroll,n,h); DrawRank(scroll,n,h); }
            if(host.Gambles(n)) DrawTable(scroll,n);
            DrawEnvoy(scroll,n,h);
            DrawSway(scroll,n,h);
            if(h.Rule.services.Length>0) scroll.Text(h.Rule.army || HamletServer.Leads(h)?"Що тут можна отримати":"Що тут роблять","subtitle spaced");
            var list=scroll.Box("folk-list",true);
            for(int i=0;i<h.Rule.services.Length;i++)
            {
                int at=i;
                var s=h.Rule.services[i];
                if(s.kind==Favour.Dice) continue;
                var card=list.Box("section row folk-card",true);
                var look=string.IsNullOrEmpty(s.icon)?kit.Of(s.gives):kit.Of(s.icon)??(Enum.TryParse<Item>(s.icon,out var item)?kit.Of(item):null);
                var icon=card.Icon(look,"icon-l");
                if(s.gives!=Item.Count && s.n>1) icon.Text("×"+s.n,"slot-count");
                var body=card.Box("grow folk-body",true);
                body.Text(s.name,"name");
                body.Text(s.note,"note");
                var cost=body.Box("row folk-cost",true);
                void Part(Item what,int need)
                {
                    if(need<=0) return;
                    cost.Icon(kit.Of(what),"icon-s");
                    int have=host.Bag[what];
                    cost.Text(what==Item.Coin?need.ToString():$"{have}/{need}",have<need?"number alert":"number");
                }
                Part(s.first,s.a);
                Part(s.second,s.b);
                Part(Item.Coin,host.PriceOf(h,s));
                if(s.daily>0) cost.Text($"сьогодні ще {Mathf.Max(0,s.daily-h.Sold(i))}","note gap");
                var side=card.Box("folk-side",true);
                float sworn=-10;
                bool oath=s.kind is Favour.Oath or Favour.Move;
                string word=s.kind==Favour.Move?"Переїхати":"Присягнути";
                // An oath is asked for twice.
                var go=Push(side,"action strong",()=>
                {
                    if(oath && Time.unscaledTime-sworn>4) { sworn=Time.unscaledTime; return; }
                    bool ok=host.Speak(Me,Parley.Serve,n,at);
                    Sound(ok?s.coins>0?kit.sounds.coins:kit.sounds.done:kit.sounds.error);
                },oath?word:s.kind==Favour.Citizen?"Записатися":s.kind==Favour.Writ?"Отримати":s.kind==Favour.Teach?"Повчитися":s.kind==Favour.Dice?"Кинути":s.kind==Favour.Goods?s.a>0?"Замовити":"Купити":"Попросити");
                var why=side.Text("","note folk-why");
                float again=0;
                if(oath) live.Add(()=>go.Set(Time.unscaledTime-sworn<4?"Точно?":word));
                live.Add(()=>
                {
                    if(Time.unscaledTime<again) return;
                    again=Time.unscaledTime+.2f;
                    var no=host.Refuses(h,at);
                    go.SetEnabled(no==null);
                    why.Set(no??"");
                    why.Show(no!=null);
                });
            }

            if(h.Rule.wants.Length>0) scroll.Text(Town(h) && HamletServer.Leads(h)?"Що купує замок":h.Rule.army?"Що купує військо":"Що їм самим потрібно. Платять краще за купця","subtitle spaced");
            var needs=scroll.Box("folk-list",true);
            for(int i=0;i<h.Rule.wants.Length;i++)
            {
                int at=i;
                var w=h.Rule.wants[i];
                int room=host.Room(h,w), mine=host.Bag[w.item], n1=Mathf.Min(room,mine);
                // A rare fish is taken even when there is enough of the others.
                if(w.item==Item.BigFish && mine>0) n1=Mathf.Max(1,n1);
                var card=needs.Box("section row folk-card",true);
                card.Icon(kit.Of(w.item),"icon-l");
                var body=card.Box("grow folk-body",true);
                int price=host.PayFor(h,w);
                var pay=body.Box("row",true);
                pay.Text(Labels.Name(w.item),"name grow");
                pay.Icon(kit.Of(Item.Coin),"icon-s");
                pay.Text(price+" за штуку","number");
                var bar=body.Bar(h.Has(w.item)<w.use?"red":"gold");
                bar.Fill(h.Has(w.item)/(float)host.Hold(h,w));
                body.Text($"У них {h.Has(w.item)} з {host.Hold(h,w)}, у вас {mine}"+(w.item==Item.BigFish?"  •  за рідкісну рибу платять окремо, за вагою":""),"note");
                var side=card.Box("folk-side",true);
                void Give(int count,string classes,string text)
                {
                    var b=Push(side,classes,()=>
                    {
                        bool ok=host.Speak(Me,Parley.Give,n,at,count);
                        Sound(ok?kit.sounds.coins:kit.sounds.error);
                    },text);
                    b.SetEnabled(n1>0);
                }
                if(n1>1) Give(n1,"action strong",$"Віддати {n1} за {host.EarnedFor(h,w,n1)}");
                Give(1,n1>1?"action":"action strong",room==0 && n1==0?"Досить":$"Віддати 1 за {host.EarnedFor(h,w,1)}");
                if(price>w.pay) side.Text("сьогодні дорожче","note folk-why gain");
            }
        }

        // What a leader asks for, or how far his errand is.
        void DrawCharge(VisualElement into,Neighbour n,FolkHouse h)
        {
            into.Text("Доручення","subtitle spaced");
            var mine=host.ChargeOf(h);
            var q=mine ?? host.OfferOf(h);
            var card=into.Box("section row folk-card charge"+(mine!=null?" taken":""),true);
            if(q==null)
            {
                card.Icon(kit.Of("a_Quest"),"icon-l");
                float word=host.WordFor(h), need=h.Rule.office.trust;
                card.Box("grow folk-body",true).Text(word<need?$"Дає справи лише тим, кому вірять {h.Rule.side switch{Side.Crown=>"війт і шафар",Side.Tsar=>"піддячий і сотник",Side.Khan=>"митник і старшина варти",Side.Free=>"товариші",_=>"писар і обозний"}}. Їхня довіра до вас {word:0} з {need:0}":"Зараз нічого не просить. Загляньте пізніше","note");
                return;
            }
            int have=Mathf.Min(host.QuestCount(q),q.need);
            bool ready=mine!=null && have>=q.need, some=mine!=null && q.kind==QuestKind.Goods && have>q.have;
            card.Icon(QuestIcon(q),"icon-l");
            var body=card.Box("grow folk-body",true);
            body.Text(QuestTitle(q)+(q.kind==QuestKind.Letter?"":"  ×"+q.need),"name");
            body.Text(QuestCause(q),"note");
            if(q.Placed && !ready) body.Text("Де:  "+Whither(host.Whereto(q) ?? q.at),"note dark");
            var pay=body.Box("row folk-cost",true);
            pay.Icon(kit.Of(Item.Coin),"icon-s");
            pay.Text(host.RewardFor(q).ToString(),"number");
            pay.Text($"приязнь +{host.TrustBy(q):0}","note gap");
            var time=pay.Text("","note gap");
            live.Add(()=>time.Set(mine!=null?"лишилося "+DaysLeft(q.until-host.Seconds):$"строк {host.DaysBy(q)} д"));
            if(mine!=null && q.kind!=QuestKind.Letter) body.Bar(ready?"green":"gold").Fill((float)have/q.need);
            var side=card.Box("folk-side",true);
            void Act(Parley act,string classes,string text,bool on,AudioClip good)
            {
                var b=Push(side,classes,()=>Sound(host.Speak(Me,act,n)?good:kit.sounds.error),text);
                b.SetEnabled(on);
            }
            if(mine==null)
            {
                Act(Parley.Accept,"action strong","Узятися",true,kit.sounds.done);
                Act(Parley.Decline,"action","Не зараз",true,kit.sounds.click);
                // Whoever serves here may send somebody else.
                if(host.NewsOf(host.RankOf(h)) is {mine:true} rank && host.Company.Count>0) Act(Parley.PassOn,"action",rank.posted?"Наряд уже чекає":"Передати іншому",!rank.posted,kit.sounds.done);
                return;
            }
            if(q.need>1) side.Text($"{have} / {q.need}","number quest-count");
            Act(Parley.Account,"action strong",some && !ready?"Здати частину":"Доповісти",ready || some,ready?kit.sounds.coins:kit.sounds.done);
        }

        static bool Town(FolkHouse h)=>h.Rule.side==Side.Crown;
        static string Whose(FolkHouse h)=>h.Rule.side switch{Side.Crown=>"Мостища",Side.Tsar=>"Путивля",Side.Khan=>"Ор-Капи",Side.Free=>"Січі",_=>"війська"};

        int FolkSign()
        {
            var sign=new HashCode();
            sign.Add(host.FolkRevision); sign.Add(HorseSign()); sign.Add(GameSign());
            sign.Add(host.RealmRevision);
            var war=host.Campaign;
            sign.Add(war.stage); sign.Add(war.goal); sign.Add(war.joined); sign.Add(war.calls); sign.Add(war.players);
            if(facing && host.HomeOf(facing) is {} h) { sign.Add(Mathf.RoundToInt(host.OpinionOf(h)*10)); sign.Add(host.Works(h)); sign.Add(h.Rule.id); sign.Add(host.OfferOf(h)?.id); sign.Add(host.ChargeOf(h)?.id); sign.Add(Mathf.RoundToInt(host.WordFor(h))); sign.Add(host.HasWrit); sign.Add(host.Toll(h)); sign.Add(host.Fair); sign.Add(host.MySide); sign.Add(host.IsCitizen); }
            sign.Add(Mathf.CeilToInt(host.Hero.Health/5)); sign.Add(host.Hero.Keen>0); sign.Add(host.Hero.Full>0);
            return sign.ToHashCode();
        }
    }
}
