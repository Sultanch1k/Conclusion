using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    // Campaigns: what the first man of a side offers, the strip above the fight, the orders of a commander and the three posts on the map.
    public sealed partial class GameHud
    {
        VisualElement front, frontBar;
        Label frontTitle, frontNote, frontOrder;

        static string ArmyOf(Side side)=>side==Side.Free?"вільна громада":side==Side.Crown?"Річ Посполита":"Військо Запорозьке";
        static string OrderWord(WarOrder o)=>o switch { WarOrder.Attack=>"уперед", WarOrder.Hold=>"тримати стрій", _=>"відхід" };

        // In the window of the hetman and of the steward of the castle.
        void DrawMarch(VisualElement into,Neighbour n,FolkHouse h)
        {
            if(host.RankOf(h) is not {decree:Decree.Watch} && h.Rule.id!="Quarter") return;
            var w=host.Campaign;
            var rules=host.farm.war;
            var side=h.Rule.side;
            bool ours=side==host.MyFlag;
            into.Text("Похід","subtitle spaced");
            var card=into.Box("section",true);
            var top=card.Box("row",true);
            top.Icon(kit.Of("a_Guard"),"icon-l");
            var body=top.Box("grow folk-body",true);
            var right=top.Box("folk-side",true);
            if(!ours)
            {
                body.Text(host.MyFlag==Side.Free?"Ваша земля вільна":"У похід беруть лише своїх","name");
                body.Text(host.MyFlag==Side.Free?"Свій загін збирайте у вікні громади, клавіша ‹K›":"Присягніть цій стороні, і вас покличуть","note");
            }
            else if(w.stage==March.Peace)
            {
                body.Text("Зараз спокійно","name");
                var wait=body.Text("","note");
                live.Add(()=>wait.Set(host.Seconds<w.next?$"Наступного разу покличуть за {RealTime(w.next-host.Seconds)}":"Покличуть, щойно настане день"));
            }
            else
            {
                var goal=host.Goal;
                bool mine=w.side==side;
                body.Text((mine?"Похід на ":"Чужі йдуть на ")+GoalInto(goal),"name");
                if(w.stage==March.Called)
                {
                    var time=body.Text("","note dark");
                    live.Add(()=>time.Set($"Збір коло прапора о {HamletServer.ClockOf(w.at)}, це за {RealTime(System.Math.Max(0,w.at-host.Seconds))}"));
                    if(mine)
                    {
                        body.Text($"Іде {rules.squad} вояків{(w.players>0?$", гравців: {w.players}":"")}. Бій за місце на шляху: повалених підіймають, ніхто не гине назавжди. Рідні лишаються вдома","note");
                        body.Text($"За перемогу {rules.pay} монет і по {rules.perDeed} за кожну справу в бою","note");
                        Push(right,w.joined?"action":"action strong",()=>Sound(host.Speak(Me,Parley.Enlist,n)?kit.sounds.done:kit.sounds.error),w.joined?"Лишитися":"Піти в похід");
                    }
                    else body.Text("Хочете боронити, будьте там зі зброєю","note");
                }
                else body.Text(w.stage==March.Way?"Загін уже в дорозі":"Там зараз б’ються","note dark");
            }

            var list=card.Box("row rank-sum",true);
            for(int i=0;i<rules.posts.Length;i++)
            {
                int at=i;
                var p=rules.posts[i];
                var holder=i<w.posts.Length?w.posts[i]:p.side;
                var part=list.Box("rank-part wide",true);
                part.Text(p.name,"name");
                part.Text("тримає "+ArmyOf(holder),holder==side?"note gain":"note alert");
                Push(part,"chip small",()=>GoTo(host.SpotOf(p),p.name),"Показати шлях");
                if(ours && w.stage==March.Peace && holder!=side && w.calls) Push(part,"action strong",()=>Sound(host.Speak(Me,Parley.Lead,n,at)?kit.sounds.done:kit.sounds.error),"Повести загін");
            }
            int held=host.Held(side);
            card.Text($"Ваша сторона тримає {held} з {rules.posts.Length}: на садиби нападають на {Mathf.RoundToInt(held*rules.calm*100)}% рідше, доручення керівників дорожчі на {Mathf.RoundToInt(held*rules.errands*100)}%".Replace("Ваша сторона",ours?"Ваша сторона":ArmyOf(side)),"note");
            if(ours && !w.calls) card.Text($"Самому повести загін можна з довірою {rules.leads:0} або з військовою посадою","note");
        }

        // ------------------------------------------------------------ over the fight
        void WatchWar()
        {
            var w=host.Campaign;
            bool own=w.joined || host.Company.Count==0 && w.side!=host.MyFlag;
            var goal=host.Goal;
            music??=WarMusic.Make(host.transform);
            music.Tick(host,w,goal!=null && Vector3.Distance(host.player.transform.position,host.SpotOf(goal))<95,Time.deltaTime);
            bool near=goal!=null && w.stage!=March.Called && Vector3.Distance(host.player.transform.position,host.SpotOf(goal))<90;
            bool on=goal!=null && !Busy && (w.stage==March.Called?w.joined:w.joined && w.stage!=March.Peace || near);
            if(front==null)
            {
                if(!on) return;
                front=chrome.Box("front",true);
                frontTitle=front.Text("","front-title");
                frontNote=front.Text("","front-note");
                frontBar=front.Bar("gold");
                frontOrder=front.Text("","front-order");
            }
            front.Show(on);
            if(!on) return;
            front.EnableInClassList("foe",w.side!=host.MyFlag);
            frontTitle.Set(w.stage switch
            {
                March.Called=>$"Похід на {GoalInto(goal)}", March.Way=>w.side==host.MyFlag?$"Загін іде:  «{goal.name}»":$"Чужий загін іде:  «{goal.name}»",
                _=>w.side==host.MyFlag?$"Бій за {GoalInto(goal)}":$"Обороняємо «{goal.name}»"
            });
            if(w.relief && !hornHeard) Sound(kit.sounds.alarm);
            hornHeard=w.relief;
            bool mine=w.side==host.MyFlag;
            frontNote.Set(w.stage switch
            {
                March.Called=>$"Збір о {HamletServer.ClockOf(w.at)}  •  ще {RealTime(System.Math.Max(0,w.at-host.Seconds))}",
                March.Way=>w.captain!=""?$"Веде {w.captain}":w.side==host.MyFlag?"Тримайтеся загону":goal.side==Side.Free?"Станьте коло прапора зі зброєю":"Хочете боронити, ставайте зі зброєю",
                _=>$"Наших {(mine?w.ours:w.theirs)}  •  чужих {(mine?w.theirs:w.ours)}"+(w.taken>0?mine?"  •  прапор опускають":"  •  вони коло прапора!":"")+(w.relief?mine?"  •  до них біжить підмога!":"  •  до нас біжить підмога":"")
            });
            frontBar.parent.Show(w.stage==March.Fight && w.court!=2);
            frontBar.Fill(w.court>=3?w.king:w.taken);
            if(w.stage==March.Fight && w.court>=2)
            {
                frontTitle.Set(w.court switch { 2=>"Двір короля", 3=>w.leads?"Двобій з королем":$"Двобій:  {w.captain} проти короля", _=>"Бій з королем" });
                frontNote.Set(w.sweep?"Король заносить шаблю!  Відскочте!":w.court switch
                {
                    2=>w.leads?"Підійдіть до короля й натисніть ‹E›, щоб викликати його  •  ‹G› загальний штурм":"Ватажок вирішує: двобій чи загальний штурм",
                    3=>w.leads?"Не виходьте з кола":"Не втручайтеся, доки вони б’ються",
                    _=>$"Наших {(mine?w.ours:w.theirs)}  •  гвардії {(mine?w.theirs:w.ours)}"
                });
            }
            frontOrder.Show(w.leads && w.stage!=March.Called);
            if(w.leads) frontOrder.Set($"Наказ: {OrderWord(w.order)}  •  ‹G› {(w.order==WarOrder.Attack?"стій":"уперед")}, Shift+‹G› відхід");
        }
        bool hornHeard;
        WarMusic music;
        void WarKeys(Keyboard k)
        {
            if(!Preferences.Down(k,KeyAct.Order) || !host.Campaign.leads) return;
            Sound(kit.sounds.done);
            host.Command(Me,k.shiftKey.isPressed?WarOrder.Retreat:host.Campaign.order==WarOrder.Attack?WarOrder.Hold:WarOrder.Attack);
        }

        // Whose man it is, how he is and what he says.
        void TagSoldier(Trooper t,Vector3 eye,System.Action<Vector3,string,string> Put)
        {
            if(!t.gameObject.activeSelf) return;
            float far=Vector3.Distance(t.transform.position,eye);
            if(far>40) return;
            bool ally=host.Ally(t);
            bool up=t.Horsed; var head=t.transform.position+Vector3.up*(up?3f:2.1f);
            if(!t.Alive) { if(ally && far<20) Put(t.transform.position+Vector3.up*.8f,host.CanRaise(t)?"Поранений  •  підніміть":"Поранений",host.CanRaise(t)?"goal":""); return; }
            var words=host.WordsOf(t);
            if(!string.IsNullOrEmpty(words)) { Put(head,words,ally?"":"goal"); return; }
            bool fight=host.Campaign.stage==March.Fight;
            if(t is Carter) { Put(head,"Торговий віз",""); return; }
            if(t is Rover r) { Put(head,(r.lawless?r.first?"Отаман ватаги":up?"Верховий розбійник":"Розбійник":r.first?"Поборник":up?"Кінний роз’їзд":"Варта трону")+(t.Hits>0?"  "+Mathf.CeilToInt(t.Health):""),"goal"); return; }
            if(!fight && far>15) return;
            if(t is King) { Put(head+Vector3.up*.25f,"Король",host.Campaign.court>=2?"goal":""); return; }
            Put(head,(ally?t.called:"Чужий  •  "+t.called.ToLower())+(t.Hits>0?"  "+Mathf.CeilToInt(t.Health):""),ally || !fight?"":"goal");
        }
        bool WarGuide(out Vector3 at,out string name)
        {
            at=default; name="";
            var w=host.Campaign;
            if(!w.joined || host.Goal is not {} goal) return false;
            at=w.stage==March.Called?host.MusterOf(w.side):host.SpotOf(goal);
            name=w.stage==March.Called?"Збір загону":goal.name;
            return true;
        }
    }
}
