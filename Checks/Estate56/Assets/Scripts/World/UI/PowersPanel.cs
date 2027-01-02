using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    // The rulers and what is between them. The same words stand in the window of every ruler.
    public sealed partial class GameHud
    {
        static string LikingWord(float v)=>v<-50?"ворожнеча":v<-15?"холод":v<15?"байдужість":v<45?"приязнь":"дружба";
        void DrawPowers(VisualElement into)
        {
            var mine=host.MySide;
            into.Text("Правителі самі шлють посольства, торгують, вимагають данини й воюють. Війна подвоює мито на чужих брамах, договір зменшує його вдвічі, у союзників мита немає.","note");
            foreach(var s in HamletServer.States5)
            {
                var p=host.PowerOf(s);
                var card=into.Box("section power",true);
                var top=card.Box("row",true);
                top.Icon(kit.Of("a_Flag"),"icon-l");
                var body=top.Box("grow folk-body",true);
                body.Text(HamletServer.Realm(s)+(s==mine?"  •  ваша держава":""),"subtitle");
                foreach(var o in HamletServer.States5)
                    if(o!=s && host.Between(s,o) is {} pair)
                        body.Text($"{HamletServer.Realm(o)}:  {HamletServer.NameOf(pair.pact)}, {LikingWord(pair.liking)} {Signed(pair.liking)}",pair.pact==Pact.War?"note alert":pair.pact is Pact.Alliance or Pact.Trade?"note gain":"note dark");
                var side=top.Box("power-side",true);
                side.Text($"Військо {p.force:0}","note"); side.Bar("red").Fill(p.force/100);
                side.Text($"Казна {p.gold:0}","note"); side.Bar("gold").Fill(p.gold/150);
            }
            if(host.Embassy is {} e) into.Text(e.answered?$"Ваше посольство: {e.outcome}. Поверніться до свого правителя":$"Ваше посольство: {HamletServer.Realm(e.to)}. Лишилося {host.Eta(e.until-host.Seconds)}","name spaced");
            into.Text("Вісті держав","subtitle spaced");
            foreach(var n in host.World.news) into.Text(n,"note dark");
            if(host.World.news.Length==0) into.Text("Поки що тихо","note");
        }

        Pact advised=Pact.Truce;
        void DrawEnvoy(VisualElement into,Neighbour n,FolkHouse h)
        {
            if(!HamletServer.Reigns(h)) return;
            var side=h.Rule.side;
            var e=host.Embassy;
            void Act(VisualElement box,Parley act,string text,int index,int count=0,bool can=true)=>Push(box,"action",()=>Sound(host.Speak(Me,act,n,index,count)?kit.sounds.done:kit.sounds.error),text).SetEnabled(can);
            if(e!=null && !e.answered && e.to==side)
            {
                into.Text("Ваше посольство","subtitle spaced");
                var card=into.Box("section",true);
                if(e.round==0)
                {
                    card.Text("Спершу дар. Кожен правитель має улюблений, і вгаданий важить більше","note");
                    var row=card.Box("row fields",true);
                    for(int i=0;i<PowerRules.gifts.Length;i++) { var g=PowerRules.gifts[i]; Act(row,Parley.Speech,Labels.Name(g.item)+(g.n>1?" ×"+g.n:""),i,0,host.Bag[g.item]>=g.n); }
                    return;
                }
                card.Text($"Розмова, {e.round} з 3","note");
                card.Text("«"+HamletServer.Hint(e)+"»","name");
                var tones=card.Box("row fields",true);
                Act(tones,Parley.Speech,"Відповісти твердо",(int)Tone.Firm); Act(tones,Parley.Speech,"Відповісти приязно",(int)Tone.Kind); Act(tones,Parley.Speech,"Відповісти хитро",(int)Tone.Sly);
                return;
            }
            // A foreign throne may be taken from its ruler, but only at the end of a long road.
            if(Array.Find(host.Wilds.places,l=>l.throne && l.seat==side) is {} seat && host.MyFlag!=side)
            {
                into.Text("Престол","subtitle spaced");
                var card=into.Box("section",true);
                var no=host.Refuses(seat);
                card.Text($"Переможіть поборника. Нагорода: {host.Wilds.prize} монет, данина {seat.perDay} на день і назавжди {HamletServer.GiftOf(side)}","note dark");
                if(no!=null) card.Text(no,"note alert");
                Push(card,"action",()=>{ bool on=host.Holding(Me,1,seat); Sound(on?kit.sounds.done:kit.sounds.error); if(on) Show(Panel.None); },"Кинути виклик за трон").SetEnabled(no==null);
            }
            if(side!=host.MySide) return;
            into.Text("Чужі держави","subtitle spaced");
            var own=into.Box("section",true);
            if(e!=null && e.answered) { own.Text(e.outcome,"name"); Act(own,Parley.Envoy,"Розповісти про посольство"+(e.pay>0?$"  +{e.pay}":""),0); }
            else if(e!=null) own.Text($"Лист чекає на вас у державі {HamletServer.Realm(e.to)}. Лишилося {host.Eta(e.until-host.Seconds)}","note dark");
            else
            {
                string no=null; bool any=false;
                own.Text("Повезти листа до іншого правителя. Візьміть дар і слухайте, якого слова він чекає","note");
                var row=own.Box("row fields",true);
                foreach(var s in HamletServer.States5) if(s!=side) { var why=host.EnvoyRefuses(s); no??=why; any|=why==null; Act(row,Parley.Envoy,HamletServer.Realm(s),(int)s,0,why==null); }
                if(!any && no!=null) own.Text(no,"note alert");
            }
            var rules=host.farm.powers;
            float o=host.OpinionOf(h);
            own.Text(o<rules.listens?$"Порадити щось у раді можна з приязні {rules.listens:0}, зараз {o:0}":host.Counselled?.day==host.FolkDays?"Сьогодні ви вже радили":"Порадити правителю, раз на день:",o<rules.listens?"note":"note dark");
            if(o<rules.listens || host.Counselled?.day==host.FolkDays) return;
            var what=own.Box("row tabs",true);
            foreach(var p in new[]{Pact.Truce,Pact.Trade,Pact.Alliance,Pact.War}) { var it=p; Push(what,"chip"+(advised==p?" on":""),()=>{ advised=it; drawn=0; },HamletServer.NameOf(p)); }
            var to=own.Box("row fields",true);
            foreach(var s in HamletServer.States5)
            {
                if(s==side || host.Between(side,s) is not {} pair) continue;
                bool can=host.Unwise(pair,advised)==null;
                Act(to,Parley.Counsel,HamletServer.Realm(s)+(can?$"  {Mathf.RoundToInt(host.ChanceOf(o,host.Passed(Course.Diplomacy),pair,advised)*100)}%":""),(int)s,(int)advised,can);
            }
        }
    }
}
