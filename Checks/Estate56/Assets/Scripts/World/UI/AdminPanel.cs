using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    // Talk between players, and the window where order is kept.
    public sealed partial class GameHud
    {
        // ------------------------------------------------------------ talk
        VisualElement talk, talkLines, talkRow;
        TextField talkField;
        Button talkTo;
        bool talkAll;
        int wordsSeen=-1;
        float talkClosed=-10;
        public bool Talking { get; private set; }
        void BuildTalk()
        {
            talk=chrome.Box("talk",true);
            talkLines=talk.Box("talk-lines",true);
            talkRow=talk.Box("row talk-row",true);
            talkTo=Push(talkRow,"chip",()=>{ talkAll=!talkAll; TalkTo(); talkField.Focus(); });
            talkField=talkRow.Add(new TextField{maxLength=160},"entry");
            talkField.RegisterCallback<KeyDownEvent>(e=>
            {
                if(e.keyCode is KeyCode.Return or KeyCode.KeypadEnter) { e.StopPropagation(); Utter(); }
                else if(e.keyCode==KeyCode.Tab) { e.StopPropagation(); talkField.focusController?.IgnoreEvent(e); talkAll=!talkAll; TalkTo(); }
            },TrickleDown.TrickleDown);
            TalkTo();
            talkRow.Show(false);
        }
        void TalkTo()=>talkTo.Set(talkAll?"Усім":"Поруч");
        void OpenTalk() { Talking=true; talkRow.Show(true); talkField.value=""; talkField.schedule.Execute(()=>talkField.Focus()).StartingIn(20); wordsSeen=-1; }
        void CloseTalk() { Talking=false; talkClosed=Time.unscaledTime; talkRow.Show(false); talkField.Blur(); wordsSeen=-1; }
        void Utter()
        {
            if(!Talking) return;
            if(Link.Current && Link.Current.Speak(talkField.value,talkAll) is {} no) host.Report(no);
            CloseTalk();
        }
        bool InCompany=>Link.State is Link.Stage.Hosting or Link.Stage.Visiting;
        float wordsUntil;
        void ShowTalk()
        {
            if(Talking && (Busy || !InCompany)) CloseTalk();
            talk.Show(InCompany && !Busy);
            if(!InCompany) return;
            if(wordsSeen==Link.WordRevision && (wordsUntil==0 || Time.unscaledTime<wordsUntil)) return;
            wordsSeen=Link.WordRevision;
            talkLines.Clear();
            // Old words fade from the screen and come back when the line is open.
            var shown=Link.Talk.Where(w=>Talking || Time.unscaledTime-w.at<14).ToArray();
            wordsUntil=shown.Length==0 || Talking?0:shown.Min(w=>w.at)+14;
            foreach(var w in shown.Skip(Math.Max(0,shown.Length-(Talking?9:5))))
            {
                var l=talkLines.Text(w.news?w.text:Tongue.AsIs+(w.all?Tongue.Say("[усім]")+" ":"")+w.name+": "+w.text,"talk-line"+(w.news?" news":w.mine?" mine":""));
                l.enableRichText=false;
            }
        }
        // True while letters belong to the line.
        bool TalkKeys(Keyboard k)
        {
            if(Talking) { if(k.escapeKey.wasPressedThisFrame) CloseTalk(); return true; }
            if(!Busy && InCompany && !MenuOpen && Time.unscaledTime-talkClosed>.2f && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)) { OpenTalk(); return true; }
            return false;
        }

        // ------------------------------------------------------------ order
        int deskTab, deskMan=-1, deskMany=10, deskHours=24, deskMinutes=10;
        Item deskItem=Item.Coin;
        string deskSay="", deskWhy="", deskCode="", deskWord="", complaint="", complaintAbout="", deskBack;
        float deskSure=-10;
        static readonly string[] deskTabs={"Гравці","Сервер","Звернення","Заборони","Журнал"};
        bool Keeper=>Link.Current && Link.Current.Desk is {power:>0};
        int DeskSign()
        {
            if(Link.Current) Link.Current.LookAtDesk();
            var h=new HashCode();
            h.Add(Link.State); h.Add(deskTab); h.Add(deskMan); h.Add(deskMany); h.Add(deskHours); h.Add(deskMinutes); h.Add(deskItem); h.Add(complaintAbout); h.Add(Link.Deaf.Count); h.Add(host.Company.Count); h.Add(deskBack);
            if(Link.Current && Link.Current.Desk is {} d)
            {
                h.Add(d.power); h.Add(d.closed); h.Add(d.locked); h.Add(d.complaints.Length); h.Add(d.bans.Length); h.Add(d.marks.Length); h.Add(d.log.Length>0?d.log[0]:"");
                foreach(var m in d.men) { h.Add(m.slot); h.Add(m.muted); h.Add(m.down); h.Add(m.power); }
            }
            // Nobody takes the field away while it is being written in.
            return Typing?deskHeld:deskHeld=h.ToHashCode();
        }
        int deskHeld;
        void Rule(string line) { Link.Current?.Rule(line); Sound(kit.sounds.done); deskMan=deskMan<0?-1:deskMan; }
        TextField Write(VisualElement row,string value,int most,Action<string> keep)
        {
            var f=row.Add(new TextField{value=value,maxLength=most},"entry");
            f.RegisterValueChangedCallback(e=>keep(e.newValue));
            return f;
        }
        void Steps(VisualElement row,int value,int[] by,int least,int most,Action<int> set) { foreach(int d in by) Push(row,"chip small",()=>set(Mathf.Clamp(value+d,least,most)),d>0?"+"+d:d.ToString()); }
        // A step that cannot be taken back is asked about twice.
        void Sure(VisualElement row,string classes,string text,Action act)
        {
            float asked=-10; Button b=null;
            b=Push(row,classes,()=>{ if(Time.unscaledTime-asked<4) { asked=-10; act(); } else asked=Time.unscaledTime; },text);
            live.Add(()=>b.Set(Time.unscaledTime-asked<4?"Точно?":text));
        }

        void DrawDesk()
        {
            if(!Link.Current || !InCompany) { page.Text("Це вікно для спільної гри. Відкрийте гру друзям або зайдіть на сервер.","note"); Push(page,"action strong big",()=>Show(Panel.Together),"Спільна гра"); return; }
            var d=Link.Current.Desk;
            if(!Keeper) { DrawPlea(); return; }
            var top=page.Box("row tabs",true);
            for(int i=0;i<deskTabs.Length;i++) { int n=i; int many=i==2?d.complaints.Length:i==3?d.bans.Length:0; Push(top,"action tab"+(deskTab==i?" on":""),()=>deskTab=n,deskTabs[i]+(many>0?" "+many:"")); }
            var list=page.Add(new ScrollView(ScrollViewMode.Vertical){horizontalScrollerVisibility=ScrollerVisibility.Hidden},"scroll trade");
            switch(deskTab) { case 0: DeskMen(list,d); break; case 1: DeskServer(list,d); break; case 2: DeskPleas(list,d); break; case 3: DeskBans(list,d); break; default: foreach(var l in d.log) list.Text(l,"note").enableRichText=false; if(d.log.Length==0) list.Text("Ще нічого не сталося","note"); break; }
        }
        void DeskMen(VisualElement list,DeskData d)
        {
            bool full=d.power==(int)Power.Admin;
            if(d.men.Length==0) list.Text("Зараз у грі немає гостей","note");
            foreach(var x in d.men)
            {
                var m=x;
                var row=Push(list,"row good desk-man"+(deskMan==m.slot?" on":""),()=>deskMan=deskMan==m.slot?-1:m.slot);
                var words=row.Box("grow",true);
                words.Text(m.name+(m.power==2?"  •  адміністратор":m.power==1?"  •  модератор":"")+(m.muted?"  •  мовчить":"")+(m.down?"  •  поранений":""),"name");
                var note=words.Text("","note");
                live.Add(()=>{ var now=Array.Find(Link.Current?.Desk?.men ?? Array.Empty<DeskData.Man>(),y=>y.slot==m.slot); if(now!=null) note.Set($"{now.side}  •  {now.coins} монет  •  у грі {now.minutes} хв  •  затримка {now.ping} мс  •  місце {now.place}"); });
                if(deskMan!=m.slot) continue;
                var box=list.Box("section desk-acts",true);
                var go=box.Box("row choice",true);
                Push(go,"chip",()=>Rule("goto "+m.slot),"Перейти до гравця");
                Push(go,"chip",()=>Rule("bring "+m.slot),"Покликати до себе");
                Push(go,"chip",()=>Rule("home "+m.slot),"Визволити, якщо застряг");
                if(full) { Push(go,"chip",()=>Rule("heal "+m.slot),"Зцілити"); if(m.power<2) Push(go,"chip",()=>Rule($"trust {m.slot} {(m.power==1?0:1)}"),m.power==1?"Забрати права модератора":"Зробити модератором"); }
                if(full) DeskGive(box,m.slot);
                var why=box.Box("row setting",true); why.Text("Причина","name setting-name"); Write(why,deskWhy,120,v=>deskWhy=v);
                var hush=box.Box("row choice",true);
                Push(hush,"chip",()=>Rule($"mute {m.slot} {(m.muted?0:deskMinutes)}"),m.muted?"Дозволити писати":$"Заборонити писати на {deskMinutes} хв"); if(!m.muted) Steps(hush,deskMinutes,new[]{-10,10,60},10,1440,v=>deskMinutes=v);
                var shut=box.Box("row choice",true);
                Sure(shut,"chip","Вигнати",()=>{ Rule($"kick {m.slot} {deskWhy}"); deskMan=-1; });
                Sure(shut,"chip",deskHours==0?"Заборонити вхід назавжди":$"Заборонити вхід на {deskHours} год",()=>{ Rule($"ban {m.slot} {deskHours} {deskWhy}"); deskMan=-1; });
                foreach(int h in full?new[]{1,24,72,720,0}:new[]{1,24,72}) { int hours=h; Push(shut,"chip small"+(deskHours==h?" on":""),()=>deskHours=hours,h==0?"назавжди":h>=720?"місяць":h>=24?h/24+" дн":h+" год"); }
            }
        }
        void DeskGive(VisualElement box,int slot)
        {
            var pick=box.Box("row choice",true);
            foreach(var g in new[]{Item.Coin}.Concat(host.marketConfig.goods.Select(g=>g.item)).Distinct()) { var i=g; var b=Push(pick,"chip small"+(deskItem==i?" on":""),()=>deskItem=i); b.Icon(kit.Of(i),"icon-s"); b.tooltip=Tongue.Say(Labels.Name(i)); }
            var row=box.Box("row choice",true);
            Push(row,"action strong",()=>Rule($"give {slot} {deskItem} {deskMany}"),$"Видати {Labels.Name(deskItem)} ×{deskMany}");
            Steps(row,deskMany,new[]{-100,-10,-1,1,10,100},1,5000,v=>deskMany=v);
        }
        void DeskServer(VisualElement list,DeskData d)
        {
            var state=list.Text("","name"); var state2=list.Text("","note");
            live.Add(()=>
            {
                if(Link.Current?.Desk is not {} n) return;
                state.Set($"Гравців {n.men.Length+(n.alone?1:0)} з {n.seats}  •  день {n.day}, {(int)n.hours:00}:{(int)(n.hours%1*60):00}  •  {n.fps} кадрів за секунду");
                state2.Set($"Пам’ять {n.memory} МБ  •  монет у гравців {n.money}  •  помилок {n.faults}  •  "+(n.saved==""?"ще не збережено":"збережено о "+n.saved));
            });
            var say=list.Box("row setting",true); say.Text("Оголошення","name setting-name"); Write(say,deskSay,160,v=>deskSay=v);
            Push(say,"action strong",()=>{ if(deskSay.Trim()=="") return; Rule("say "+deskSay); deskSay=""; drawn=0; },"Сказати всім");
            if(d.power<2) return;
            var gate=list.Box("row choice",true);
            Push(gate,"chip"+(d.closed?" on":""),()=>Rule("close "+(d.closed?0:1)),d.closed?"Відкрити вхід":"Закрити вхід для нових");
            Push(gate,"chip",()=>Rule("save"),"Зберегти світ"); Push(gate,"chip",()=>Rule("mark"),"Зробити копію світу");
            if(!d.alone) { Sure(gate,"chip","Зупинити за 5 хв",()=>Rule("stop 5")); Push(gate,"chip",()=>Rule("stay"),"Скасувати зупинку"); }
            var word=list.Box("row setting",true); word.Text(d.locked?"Новий пароль":"Пароль для входу","name setting-name"); Write(word,deskWord,40,v=>deskWord=v);
            Push(word,"action",()=>{ Rule("word "+deskWord); deskWord=""; drawn=0; },deskWord==""&&d.locked?"Зняти чи змінити":"Поставити");
            if(host.Hosted && !host.Visiting) { list.Text("Видати собі","subtitle spaced"); DeskGive(list,0); }
            list.Text("Копії світу","subtitle spaced");
            list.Text("Щодня одна робиться сама. Повернення відкладає нинішній світ у теку Previous, його не буде втрачено.","note");
            foreach(var x in d.marks) { var name=x; var row=list.Box("row good",true); row.Text(name,"name grow"); Sure(row,"action sell","Повернутися",()=>Rule("back "+name)); }
            if(d.marks.Length==0) list.Text("Копій ще немає","note");
        }
        void DeskPleas(VisualElement list,DeskData d)
        {
            if(d.complaints.Length==0) list.Text("Звернень немає","note");
            foreach(var x in d.complaints.Reverse())
            {
                var c=x; var row=list.Box("row good",true); var words=row.Box("grow",true);
                words.Text(c.from+(c.about==""?"":"  •  про гравця "+c.about)+"  •  "+c.at,"name").enableRichText=false; var t=words.Text(c.text,"note"); t.enableRichText=false; t.style.whiteSpace=WhiteSpace.Normal;
                Push(row,"action",()=>Rule("done "+c.id),"Розглянуто");
            }
        }
        void DeskBans(VisualElement list,DeskData d)
        {
            if(d.bans.Length==0) list.Text("Нікому не заборонено","note");
            foreach(var x in d.bans)
            {
                var b=x; var row=list.Box("row good",true); var words=row.Box("grow",true);
                words.Text(b.name+"  •  "+Peace.Until(b),"name"); words.Text((b.why==""?"без причини":b.why)+"  •  "+b.by,"note").enableRichText=false;
                Push(row,"action",()=>Rule("unban "+b.id),"Дозволити вхід");
            }
        }
        // What an ordinary player can do about order.
        void DrawPlea()
        {
            page.Text("Напишіть тому, хто пильнує ладу на сервері: про гравця, який заважає, або про те, що зламалося.","note");
            var about=page.Box("row choice",true);
            Push(about,"chip"+(complaintAbout==""?" on":""),()=>complaintAbout="","Про гру");
            foreach(var c in host.Company) { var name=c.name; Push(about,"chip"+(complaintAbout==name?" on":""),()=>complaintAbout=name,name); }
            var row=page.Box("row setting",true); Write(row,complaint,300,v=>complaint=v);
            Push(row,"action strong",()=>{ if(complaint.Trim()=="") return; Link.Current.Complain(complaintAbout,complaint); complaint=""; drawn=0; },"Надіслати");
            if(host.Company.Count>0) page.Text("Кого не чути","subtitle spaced");
            var deaf=page.Box("row choice",true);
            foreach(var c in host.Company) { var name=c.name; Push(deaf,"chip"+(Link.Deaf.Contains(name)?" on":""),()=>{ if(!Link.Deaf.Remove(name)) Link.Deaf.Add(name); },name); }
            page.Box("grow",true);
            page.Text("Код управителя лежить у теці збережень сервера, у файлі admin-code.txt.","note");
            var key=page.Box("row setting",true); key.Text("Код управителя","name setting-name"); var f=Write(key,deskCode,40,v=>deskCode=v); f.isPasswordField=true;
            Push(key,"action",()=>{ Link.Current.EnterCode(deskCode); deskCode=""; drawn=0; },"Увійти");
        }
    }
}
