using UnityEngine;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    // The eight great things: what is told, where the trail leads, who has them now.
    public sealed partial class GameHud
    {
        bool relicWhole;
        void DrawRelics(VisualElement into)
        {
            DrawLegends69(into);
            var card=into.Box("section",true);
            int mine=0, open=0; for(int i=0;i<HamletServer.relics.Length;i++) { var d=host.Relic(i); if(host.Mine(d)) mine++; else if(d.name=="") open++; }
            card.Text("Легендарні речі","subtitle");
            var what=card.Text($"Кожна одна на весь світ. Ще не знайдено: {open} з {HamletServer.relics.Length}"+(mine>0?$"  •  ваших {mine}":""),"note dark"); what.style.whiteSpace=WhiteSpace.Normal;
            for(int at=0;at<HamletServer.relics.Length;at++)
            {
                int i=at; var r=HamletServer.relics[i]; var d=host.Relic(i); int t=host.Trail(host.Hero,i); bool my=host.Mine(d);
                if(!relicWhole && !my && (t==0 || d.name!="")) continue;
                var row=card.Box("",true); row.style.marginTop=10;
                row.Text(r.name,"name");
                string now=my?"Ваша річ. Її бачать усі, хто вас зустріне":d.name!=""?"Зараз має: "+d.name:t==0?$"Розпитайте: {r.teller}":t==1?$"Знайдіть: {r.knower}. Просить {Labels.Name(r.asks).ToLowerInvariant()} ×{r.n}, у вас {host.Bag[r.asks]}":$"Шукайте: {host.RelicWhere(i)}. Поблизу загориться синій вогонь, потрібне кайло";
                var say=row.Text(now,"note dark"); say.style.whiteSpace=WhiteSpace.Normal;
                if(t>0 || my) { var story=row.Text("«"+(t==1?r.tale:r.word)+"»","note"); story.style.whiteSpace=WhiteSpace.Normal; }
                if(d.past.Length>0) row.Text("Мали раніше: "+string.Join(", ",d.past),"note");
                var acts=Wrapped(row);
                if(host.RelicPlace(i) is {} spot) Push(acts,"action"+(t>0?" strong":""),()=>{ GoTo(spot,r.name); Show(Panel.None); },"Показати дорогу");
                if(!my) continue;
                if(host.Horses.Of(r.horse) is {} l && !System.Array.Exists(host.Hero.Stable.horses,h=>h.line==l.id)) HorseButton(acts,$"Забрати коня на станції: {l.horse}, {host.RelicHorse(l)} монет",HorseAct.Relic,i,2,true);
                float sure=-10; Button back=null;
                back=Push(acts,"action sell",()=>
                {
                    if(Time.unscaledTime-sure>4) { sure=Time.unscaledTime; return; }
                    Sound(host.Stabling(Me,HorseAct.Relic,i,1)?kit.sounds.done:kit.sounds.error); drawn=0;
                },"Повернути землі");
                live.Add(()=>back.Set(Time.unscaledTime-sure<4?"Точно? Річ зникне":"Повернути землі"));
            }
            Push(Wrapped(card),"action",()=>{ relicWhole=!relicWhole; drawn=0; },relicWhole?"Згорнути":"Усі вісім легенд");
        }
        int RelicSign()
        {
            int s=host.FolkRevision; for(int i=0;i<HamletServer.relics.Length;i++) s=s*31+host.Trail(host.Hero,i); return s;
        }
        // What a teller says when one stands before him.
        void DrawRelicTalk(VisualElement into,Neighbour n)
        {
            DrawCaseTalk(into,n);
            foreach(var (at,step) in host.RelicTalk(n))
            {
                int i=at; var r=HamletServer.relics[i]; var d=host.Relic(i); int t=host.Trail(host.Hero,i);
                var card=into.Box("section",true); card.style.flexShrink=0;
                card.Text("Легенда: "+r.name,"subtitle");
                if(d.name!="") { card.Text(host.Mine(d)?"Бачу, вона у вас. Бережіть":"Її вже знайшли. Тепер має: "+d.name,"note dark"); continue; }
                if(t>step) { var said=card.Text($"«{(step==0?r.tale:r.word)}»","note dark"); said.style.whiteSpace=WhiteSpace.Normal; }
                if(t>step && host.RelicPlace(i) is {} spot) { Push(Wrapped(card),"action strong",()=>{ GoTo(spot,r.name); Show(Panel.None); },"Далі: "+(t==1?r.knower:host.RelicWhere(i))); continue; }
                if(t!=step) continue;
                if(step==1) card.Text($"Просить за розповідь: {Labels.Name(r.asks).ToLowerInvariant()} ×{r.n}. У вас {host.Bag[r.asks]}","note dark");
                HorseButton(Wrapped(card),step==0?"Розпитати":"Віддати й послухати",HorseAct.Relic,i,0,true);
            }
        }
    }
}
