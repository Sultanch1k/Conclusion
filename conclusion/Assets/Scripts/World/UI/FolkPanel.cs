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
            if(Vector3.Distance(body.position,facing.transform.position)>host.farm.folk.reach+2.5f) { Show(Panel.None); return; }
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
            if(h==null) return;
            float opinion=host.OpinionOf(h), off=host.Discount(opinion);

            var top=page.Box("row market-top",true);
            top.Icon(kit.Of("p_"+n.GetComponent<VillagerPose>().visual.outfit.name),"portrait portrait-big");
            var who=top.Box("grow",true);
            who.Text(n.called+", "+n.craft,"title folk-name");
            var line=who.Box("folk-says",true).Text("","saying-text");
            live.Add(()=>line.Set(answered==""?"…":answered));
            var trust=top.Box("trust folk-trust",true);
            trust.Text(RegardWord(opinion),"name");
            trust.Bar("green").Fill(opinion/100);
            trust.Text(off>0?$"Приязнь {opinion:0}, знижка {Mathf.RoundToInt(off*100)}%":$"Приязнь {opinion:0} зі 100","note dark");
            Purse(top);

            var acts=page.Box("row folk-acts",true);
            Push(acts,"action",()=>host.Speak(Me,Parley.Talk,n),"Поговорити");
            if(h.Rule.news) Push(acts,"action strong",()=>host.Speak(Me,Parley.News,n),"Що чути в околиці?");
            var hours=acts.Text("","note gap");
            live.Add(()=>hours.Set(host.Works(h)?$"Працюють до {h.Rule.closes:0}:00":$"Зараз відпочивають. Працюють з {h.Rule.opens:0}:00 до {h.Rule.closes:0}:00"));

            var scroll=page.Add(new ScrollView(ScrollViewMode.Vertical){horizontalScrollerVisibility=ScrollerVisibility.Hidden},"scroll folk-scroll");
            scroll.Text("Що тут роблять","subtitle spaced");
            var list=scroll.Box("folk-list",true);
            for(int i=0;i<h.Rule.services.Length;i++)
            {
                int at=i;
                var s=h.Rule.services[i];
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
                var go=Push(side,"action strong",()=>
                {
                    bool ok=host.Speak(Me,Parley.Serve,n,at);
                    Sound(ok?s.coins>0?kit.sounds.coins:kit.sounds.done:kit.sounds.error);
                },s.kind==Favour.Teach?"Повчитися":s.kind==Favour.Goods?s.a>0?"Замовити":"Купити":"Попросити");
                var why=side.Text("","note folk-why");
                float again=0;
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

            scroll.Text("Що їм самим потрібно. Платять краще за купця","subtitle spaced");
            var needs=scroll.Box("folk-list",true);
            for(int i=0;i<h.Rule.wants.Length;i++)
            {
                int at=i;
                var w=h.Rule.wants[i];
                int room=host.Room(h,w), mine=host.Bag[w.item], n1=Mathf.Min(room,mine);
                var card=needs.Box("section row folk-card",true);
                card.Icon(kit.Of(w.item),"icon-l");
                var body=card.Box("grow folk-body",true);
                body.Text(Labels.Name(w.item),"name");
                var bar=body.Bar(h.Has(w.item)<w.use?"red":"gold");
                bar.Fill(h.Has(w.item)/(float)w.full);
                body.Text($"У них {h.Has(w.item)} з {w.full}, у вас {mine}","note");
                var pay=card.Box("row folk-pay",true);
                pay.Icon(kit.Of(Item.Coin),"icon-s");
                pay.Text(w.pay+" за штуку","number");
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
                if(n1>1) Give(n1,"action strong",$"Віддати {n1} за {n1*w.pay}");
                Give(1,n1>1?"action":"action strong",room==0?"Досить":$"Віддати 1 за {w.pay}");
            }
        }

        int FolkSign()
        {
            var sign=new HashCode();
            sign.Add(host.FolkRevision);
            if(facing && host.HomeOf(facing) is {} h) { sign.Add(Mathf.RoundToInt(host.OpinionOf(h)*10)); sign.Add(host.Works(h)); sign.Add(h.Rule.id); }
            sign.Add(Mathf.CeilToInt(host.Hero.Health/5)); sign.Add(host.Hero.Keen>0); sign.Add(host.Hero.Full>0);
            return sign.ToHashCode();
        }
    }
}
