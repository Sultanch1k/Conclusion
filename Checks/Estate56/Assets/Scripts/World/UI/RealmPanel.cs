using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    // The community of the player: who stands with it, what it owns, who helps, what the ruler says. And the same matters in the windows of the families and of the two rulers.
    public sealed partial class GameHud
    {
        string realmName; int realmTry;
        int realmColor, realmTab, helping=-1;
        static readonly string[] realmTabs={"Родини","Казна й варта","Вага і воля","Люди та книга"};

        bool Rule(RealmAct act,string text="",int a=0,int b=0,AudioClip good=null)
        {
            bool ok=host.Govern(Me,act,text,a,b);
            Sound(ok?good?good:kit.sounds.done:kit.sounds.error);
            return ok;
        }
        // Whatever cannot be taken back is pressed twice.
        Button Twice(VisualElement parent,string classes,string text,string sure,Action act)
        {
            float pressed=-10;
            var b=Push(parent,classes,()=>
            {
                if(Time.unscaledTime-pressed>4) { pressed=Time.unscaledTime; return; }
                pressed=-10;
                act();
            },text);
            live.Add(()=>b.Set(Time.unscaledTime-pressed<4?sure:text));
            return b;
        }
        VisualElement Swatch(VisualElement into,Color c,string classes="swatch") { var e=into.Box(classes,true); e.style.backgroundColor=c; return e; }
        VisualElement Figure(VisualElement sum,string number,string name,string note,string tone="",bool wide=false)
        {
            var p=sum.Box("rank-part"+(wide?" wide":""),true);
            p.Text(number,"number"+(tone==""?"":" "+tone));
            p.Text(name,"name");
            p.Text(note,"note");
            return p;
        }
        static string FamilyIcon(string home)=>home switch { "Smith"=>"a_Work", "Keeper"=>"a_Talk", "Tanner"=>"a_Bag", "Miller"=>"a_Field", "Healer"=>"a_Heart", "Stall"=>"a_Market", _=>"a_Guard" };
        Neighbour HeadOf(string home)=>Array.Find(host.folk,n=>n && n.home==home);
        FolkHouse HouseOf(string home)=>HeadOf(home) is {} n?host.HomeOf(n):null;

        void DrawRealm()
        {
            var mine=host.MyRealm;
            if(mine==null) DrawNoRealm(); else DrawMine(mine);
        }

        // ------------------------------------------------------------ before there is one
        void DrawNoRealm()
        {
            var rules=host.farm.realm;
            var scroll=page.Add(new ScrollView(ScrollViewMode.Vertical){horizontalScrollerVisibility=ScrollerVisibility.Hidden},"scroll");
            var card=scroll.Box("section rank");
            card.Text("Заснувати громаду","subtitle");
            card.Text("Зберіть довкола себе родини, наповніть казну, візьміть варту. Відколотися під силу лише заможному двору. Далі просіть у правителя вольностей, а згодом і вільної землі.","note");
            var row=card.Box("row setting",true);
            row.Text("Назва","name setting-name");
            realmName??=Tongue.Say(RealmTalk.Names[realmTry=UnityEngine.Random.Range(0,RealmTalk.Names.Length)]);
            var field=row.Add(new TextField{value=realmName,maxLength=rules.name},"entry");
            field.RegisterValueChangedCallback(e=>realmName=e.newValue);
            Push(row,"action",()=>{ realmName=Tongue.Say(RealmTalk.Names[realmTry=(realmTry+1)%RealmTalk.Names.Length]); field.value=realmName; },"Інша");
            var hues=card.Box("row setting",true);
            hues.Text("Прапор","name setting-name");
            for(int i=0;i<rules.colors.Length;i++)
            {
                int at=i;
                var b=Push(hues,"swatch pick"+(i==realmColor?" on":""),()=>{ realmColor=at; drawn=0; });
                b.style.backgroundColor=rules.colors[i];
            }
            var act=card.Box("row",true);
            var go=Push(act,"action strong",()=>Rule(RealmAct.Found,realmName,realmColor),$"Заснувати за {rules.price} монет");
            bool home=host.HomeLot>=0 || host.Settled || !host.Visiting;
            string poor=home?host.FoundLock:null;
            go.SetEnabled(home && poor==null && host.Bag[Item.Coin]>=rules.price);
            act.Text(!home?"Спершу оселіться на своїй землі":poor!=null?poor:host.Bag[Item.Coin]<rules.price?$"У вас {host.Bag[Item.Coin]} монет":"Прапор стане коло вашої брами","note gap");

            if(host.Realms.Length>0) scroll.Text("Громади краю","subtitle spaced");
            foreach(var r in host.Realms) DrawOther(scroll,r);
            scroll.Text("Як це росте","subtitle spaced");
            var steps=scroll.Box("row rank-sum",true);
            Figure(steps,"1","Громада",$"родини платять внески, до {rules.guards[0]} вартових","",true);
            Figure(steps,"2","Громада з вольностями",$"данина правителю, до {rules.guards[1]} вартових","",true);
            Figure(steps,"3","Вільна земля",$"своя варта на шляхах, свої походи, до {rules.guards[2]} вартових","",true);
            // Whom one could gather: worth knowing long before there are coins for a flag.
            scroll.Text("Кого можна зібрати","subtitle spaced");
            scroll.Text("Ці родини пристануть до громади, якщо виконати їхнє прохання й заслужити приязнь. Познайомитися можна вже зараз.","note");
            var list=scroll.Box("folk-list",true);
            foreach(var way in rules.families)
            {
                if(HeadOf(way.home) is not {} n) continue;
                var one=list.Box("section row folk-card",true);
                one.Icon(kit.Of(FamilyIcon(way.home)),"icon-l");
                var body=one.Box("grow folk-body",true);
                body.Text(HouseOf(way.home)?.Rule.name ?? way.home,"name");
                body.Text(way.words,"note dark");
                Push(one.Box("folk-side",true),"action",()=>GoTo(n.transform.position,n.called),"Показати шлях");
            }
        }
        void DrawOther(VisualElement into,RealmNews r)
        {
            var card=into.Box("section row rank",true);
            Swatch(card,host.ColorOf(r),"swatch banner");
            var body=card.Box("grow folk-body",true);
            body.Text(r.name,"name");
            body.Text($"{Labels.Name(r.stage)}{(r.wrath?", ще не визнана":"")}  •  веде {r.head}  •  людей {r.mates.Length}, родин {r.families}","note");
            var side=card.Box("folk-side",true);
            if(r.mine) return;
            if(r.asked) Push(side,"action",()=>Rule(RealmAct.Withdraw),"Забрати прохання");
            else if(host.MyRealm is null or {leads:true,stage:Bond.Band}) Push(side,"action strong",()=>Rule(RealmAct.Ask,r.id),host.MyRealm==null?"Проситися":"Об’єднатися");
            if(r.asked) side.Text("Чекає на відповідь","note folk-why");
        }

        // ------------------------------------------------------------ one's own
        void DrawMine(RealmNews r)
        {
            var rules=host.farm.realm;
            var top=page.Box("row market-top",true);
            Swatch(top,host.ColorOf(r),"swatch banner");
            var who=top.Box("grow folk-body",true);
            who.Text(r.name,"title folk-name");
            who.Text($"{Labels.Name(r.stage)}{(r.wrath?$"  •  {Labels.Name(r.side)} не визнає, відбито походів {r.repelled} з {rules.stands}":r.stage==Bond.Free?"  •  визнана":"  •  на землі: "+Labels.Name(r.side))}{(r.village?"  •  Криничне під вашим прапором":"")}",r.wrath?"note alert":"note dark");
            var box=top.Box("purse",true);
            box.Icon(kit.Of(Item.Coin),"purse-icon");
            var words=box.Box("",true);
            words.Text("Казна громади","note purse-note");
            words.Text(r.coins.ToString(),"purse-number");

            var bar=page.Box("row tabs",true);
            for(int i=0;i<realmTabs.Length;i++) { int at=i; Push(bar,"action tab"+(i==realmTab?" on":""),()=>{ realmTab=at; helping=-1; drawn=0; },realmTabs[i]+(i==3 && r.leads && r.asks.Length>0?$"  •  {r.asks.Length}":"")); }
            var scroll=page.Add(new ScrollView(ScrollViewMode.Vertical){horizontalScrollerVisibility=ScrollerVisibility.Hidden},"scroll");
            switch(realmTab) { case 0: DrawFamilies(scroll,r); break; case 1: DrawTreasury(scroll,r); break; case 2: DrawWeight(scroll,r); break; default: DrawPeople(scroll,r); break; }
        }
        void DrawFamilies(VisualElement into,RealmNews r)
        {
            var rules=host.farm.realm;
            into.Text($"Родина пристає, коли підтримка сягає {rules.joins:0}. Прийдіть до них і запросіть. Нижче {rules.leaves:0} вона вагається, а за день іде.","note");
            var list=into.Box("folk-list",true);
            foreach(var way in rules.families)
            {
                if(Array.Find(r.folk,l=>l.home==way.home) is not {} l) continue;
                var h=HouseOf(way.home);
                var card=list.Box("section row folk-card"+(l.joined?" taken":""),true);
                card.Icon(kit.Of(FamilyIcon(way.home)),"icon-l");
                var body=card.Box("grow folk-body",true);
                body.Text(h?.Rule.name ?? way.home,"name");
                body.Bar(l.joined?l.uneasy?"red":"green":l.Total>=rules.joins?"teal":"gold").Fill(l.Total/100);
                body.Text(LeanText(l),"note");
                body.Text(l.plea>0?"Прохання виконано":way.words,l.plea>0?"note gain":"note dark");
                var side=card.Box("folk-side",true);
                side.Text(l.joined?l.uneasy?"Вагається":"З вами":l.other!=""?"У громаді «"+l.other+"»":l.Total>=rules.joins?"Готові пристати":$"{l.Total:0} з {rules.joins:0}",l.joined && !l.uneasy?"name gain":l.uneasy?"name alert":"name");
                if(HeadOf(way.home) is {} n) Push(side,"action",()=>GoTo(n.transform.position,n.called),"Показати шлях");
            }
        }
        static string LeanText(Leaning l)
        {
            string s="приязнь "+Signed(l.regard);
            void Add(string name,float v) { if(Mathf.RoundToInt(v)!=0) s+=$", {name} {Signed(v)}"; }
            Add("прохання",l.plea); Add("слава",l.fame); Add("внески",l.tax); Add("безпека",l.safe); Add("гостина",l.feast);
            return s;
        }

        void DrawTreasury(VisualElement into,RealmNews r)
        {
            var rules=host.farm.realm;
            var card=into.Box("section rank",true);
            card.Text("Казна","subtitle");
            var sum=card.Box("row rank-sum",true);
            Figure(sum,"+"+r.income,"Внески за день",$"родин {r.families}"+(r.village?$", Криничне {rules.village}":""));
            Figure(sum,"−"+r.wages,"Платня варті",$"вартових {r.guards}",r.wages>0?"alert":"");
            if(r.tribute>0) Figure(sum,"−"+r.tribute,"Данина",r.debt>0?"учора не сплачено!":Labels.Name(r.side),"alert");
            int net=r.income-r.wages-r.tribute;
            Figure(sum,Signed(net),"Разом за день",net<0 && r.coins+net*3<0?"скоро забракне":"рахують на світанку",net<0?"alert":"");
            var levy=card.Box("row rank-choices",true);
            levy.Text("Внесок із родини","name setting-name");
            string[] names={"немає","малий","звичайний","великий"};
            for(int i=0;i<rules.tax.Length;i++) { int at=i; Push(levy,"chip"+(r.tax==i?" on":""),()=>{ if(at!=r.tax) Rule(RealmAct.Levy,"",at); },$"{names[i]} {rules.tax[i]}").SetEnabled(r.keeps); }
            var money=card.Box("row rank-choices",true);
            foreach(int n in new[]{10,50}) { int k=n; Push(money,"action",()=>Rule(RealmAct.Put,"",k,0,kit.sounds.coins),"Дати "+n).SetEnabled(host.Bag[Item.Coin]>0); }
            foreach(int n in new[]{10,50}) { int k=n; Push(money,"action sell",()=>Rule(RealmAct.Take,"",k,0,kit.sounds.coins),"Узяти "+n).SetEnabled(r.keeps && r.left>0); }
            money.Text(r.keeps?$"сьогодні можна взяти ще {r.left}. Усі бачать у книзі, хто бере":"беруть лише засновник і скарбник","note gap");

            var men=into.Box("section rank",true);
            men.Text($"Варта  {r.guards} з {rules.guards[(int)r.stage]}","subtitle");
            men.Text("Стереже ваш прапор, додає ваги перед правителем і спокою родинам. Вільна громада водить її в походи.","note");
            var acts=men.Box("row rank-choices",true);
            Push(acts,"action strong",()=>Rule(RealmAct.Hire),$"Найняти за {rules.hire}").SetEnabled(r.commands && r.guards<rules.guards[(int)r.stage] && r.coins>=rules.hire);
            Push(acts,"action",()=>Rule(RealmAct.Dismiss),"Відпустити").SetEnabled(r.commands && r.guards>0);
            acts.Text($"платня {rules.wage} на день кожному","note gap");
            Push(acts,"action",()=>Rule(RealmAct.Feast),$"Гостина для родин за {rules.party}").SetEnabled(r.leads && r.coins>=rules.party && host.FolkDays-r.feast>=rules.partyRest);
            acts.Text($"підтримка +{rules.feast:0} на {rules.partyLasts} дні","note gap");

            into.Text("Помічники","subtitle spaced");
            string[] use={$"внески +{rules.income*100:0}%",$"платня −{rules.thrift*100:0}%",$"слово перед правителем +{rules.word:0}"};
            for(int i=0;i<3;i++)
            {
                int post=i;
                var line=into.Box("section rank",true);
                var row=line.Box("row",true);
                row.Icon(kit.Of(i==0?"a_Market":i==1?"a_Guard":"a_Book"),"icon-l");
                var body=row.Box("grow folk-body",true);
                body.Text(Labels.Name((Trustee)i),"name");
                body.Text($"{use[i]}, гравець зі свідоцтвом дає вдвічі більше","note");
                body.Text(r.staff[i]==""?"нікого":r.staff[i],r.staff[i]==""?"note alert":"note dark");
                if(!r.leads) continue;
                Push(row,"action",()=>{ helping=helping==post?-1:post; drawn=0; },helping==i?"Згорнути":"Призначити");
                if(helping!=i) continue;
                var picks=line.Box("row rank-choices",true);
                var names2=host.HelpersFor(r);
                for(int k=0;k<names2.Length;k++) { int one=k; Push(picks,"chip rank-choice"+(names2[k]==r.staff[i]?" on":""),()=>{ helping=-1; Rule(RealmAct.Appoint,"",post,one); },names2[k]); }
                if(r.staff[i]!="") Push(picks,"chip rank-choice",()=>{ helping=-1; Rule(RealmAct.Appoint,"",post,-1); },"нікого");
            }
        }

        void WeightParts(VisualElement card,RealmNews r)
        {
            var w=r.weight;
            var sum=card.Box("row rank-sum",true);
            Figure(sum,Signed(w.people),"Люди",$"родини й гравці");
            Figure(sum,Signed(w.land),"Земля","садиби й застави");
            Figure(sum,Signed(w.trade),"Торг","крамниці, шинки, школи");
            Figure(sum,Signed(w.coins),"Казна",r.coins+" монет");
            Figure(sum,Signed(w.force),"Військо",$"вартових {r.guards}");
            var more=card.Box("row rank-sum",true);
            Figure(more,Signed(w.leaders),"Керівники","їхня приязнь до вас");
            Figure(more,Signed(w.order),"Лад","згода родин");
            Figure(more,Signed(w.ally),"Союзник",w.ally>0?"правитель по той бік":$"приязнь {host.farm.realm.allyFrom:0} по той бік");
            Figure(more,Signed(w.word),"Слово","писар громади");
        }
        void Scales(VisualElement card,RealmNews r)
        {
            if(r.stage==Bond.Free && !r.wrath) return;
            var wish=r.stage==Bond.Band?Bond.Liberty:Bond.Free;
            float need=host.NeedFor(wish), most=Mathf.Max(100,r.weight.Total);
            var duel=card.Box("row rank-duel",true);
            void Side(string name,float v,string tone) { var s=duel.Box("grow rank-side",true); s.Text($"{name}:  {v:0}","note dark"); s.Bar(tone).Fill(v/most); }
            Side("Ваша вага",r.weight.Total,r.weight.Total>=need?"green":"gold");
            Side(wish==Bond.Free?"Для вільної землі":"Для вольностей",need,"teal");
        }
        void DrawWeight(VisualElement into,RealmNews r)
        {
            var rules=host.farm.realm;
            var card=into.Box("section rank",true);
            card.Text($"Вага громади  {r.weight.Total:0}","subtitle");
            WeightParts(card,r);
            Scales(card,r);
            var chief=HeadOf(HamletServer.RulerOf(r.side));
            if(r.stage!=Bond.Free || r.wrath)
            {
                var row=card.Box("row rank-choices",true);
                var mood=host.TemperOf(r.side);
                row.Text($"Вирішує {chief?.called ?? Labels.Name(r.side)}. Вдача: {mood.name}, {mood.note}.","note grow");
                if(chief) Push(row,"action strong",()=>GoTo(chief.transform.position,chief.called),"Поїхати на розмову");
            }
            if(r.stage!=Bond.Free)
            {
                var bold=into.Box("section rank",true);
                bold.Text("Проголосити без згоди","subtitle");
                bold.Text($"Земля стане вільною одразу, та правитель пришле загін до вашого прапора. Відбийте {rules.stands} походи, і він визнає вас. Програєте, і прапор спустять, варта розійдеться, а половину казни заберуть. Приязнь керівників упаде на {rules.breach:0}.","note");
                var act=bold.Box("row rank-choices",true);
                bool ready=r.leads && r.families>=rules.bold && r.guards>=rules.boldGuards;
                Twice(act,"action sell","Проголосити волю","Точно проголосити?",()=>Rule(RealmAct.Proclaim)).SetEnabled(ready);
                act.Text(ready?"Чужі йдуть, лише коли хтось із ваших у грі":!r.leads?"Це вирішує засновник":$"Треба {rules.bold} родини й {rules.boldGuards} вартових, у вас {r.families} і {r.guards}","note gap");
                return;
            }
            DrawFreeMarch(into,r);
        }
        void DrawFreeMarch(VisualElement into,RealmNews r)
        {
            var w=host.Campaign;
            var war=host.farm.war;
            var card=into.Box("section rank",true);
            card.Text("Походи громади","subtitle");
            if(w.stage!=March.Peace && host.Goal is {} goal)
            {
                bool ours=w.side==Side.Free && w.realm==r.id;
                card.Text(ours?$"Ваш загін: {GoalName(goal)}":w.goal=="seat:"+r.id?"Чужий загін іде до вашого прапора!":$"Зараз похід: {GoalName(goal)}",ours?"name":"name alert");
                if(w.stage==March.Called)
                {
                    var time=card.Text("","note dark");
                    live.Add(()=>time.Set($"Збір о {HamletServer.ClockOf(w.at)}, це за {RealTime(Math.Max(0,w.at-host.Seconds))}"));
                    if(ours) { var row=card.Box("row rank-choices",true); Push(row,"action"+(w.joined?"":" strong"),()=>Rule(RealmAct.Join),w.joined?"Лишитися":"Піти в похід"); }
                }
            }
            else card.Text(host.Seconds<w.next?$"Зібратися можна будь-якого дня. Чужі походи чекайте за {RealTime(w.next-host.Seconds)}":"Чужий похід можуть скликати щодня","note");
            var list=card.Box("row rank-sum",true);
            for(int i=0;i<war.posts.Length;i++)
            {
                int at=i;
                var p=war.posts[i];
                var holder=host.HolderOf(p);
                bool own=holder==Side.Free && host.RealmHolding(p)==r.id;
                var part=list.Box("rank-part wide",true);
                part.Text(p.name,"name");
                part.Text(own?"тримає ваша варта":holder==Side.Free?"тримає "+(host.RealmNamed(host.RealmHolding(p))?.name ?? "інша громада"):"тримає "+ArmyOf(holder),own?"note gain":"note alert");
                if(!own && w.stage==March.Peace) Push(part,"action strong",()=>Rule(RealmAct.March,"",at),"Повести загін").SetEnabled(r.commands && r.guards>=host.farm.realm.marchFrom);
            }
            card.Text($"Іде вся варта, не менше {host.farm.realm.marchFrom} людей. Кожна застава додає ваги й спокою садибам громади","note");
        }

        void DrawPeople(VisualElement into,RealmNews r)
        {
            if(r.asks.Length>0)
            {
                into.Text("Просяться до вас","subtitle");
                for(int i=0;i<r.asks.Length;i++)
                {
                    int at=i;
                    var line=into.Box("section row rank",true);
                    line.Text(r.asks[i],"name grow");
                    if(!r.leads) continue;
                    Push(line,"action strong",()=>Rule(RealmAct.Admit,"",at),"Прийняти");
                    Push(line,"action",()=>Rule(RealmAct.Deny,"",at),"Відмовити");
                }
            }
            into.Text($"Люди громади  {r.mates.Length} з {host.farm.realm.members}","subtitle spaced");
            for(int i=0;i<r.mates.Length;i++)
            {
                int at=i;
                var line=into.Box("section row rank",true);
                line.Text(r.mates[i],"name grow");
                line.Text((i==0?"засновник":"учасник")+(i<r.real.Length && r.real[i]?", у грі":""),"note");
                if(r.leads && i>0) Twice(line,"action sell","Попросити піти","Точно?",()=>Rule(RealmAct.Expel,"",at));
            }
            var end=into.Box("row rank-choices",true);
            Twice(end,"action sell",r.mates.Length==1?"Розпустити громаду":"Піти з громади","Точно?",()=>Rule(RealmAct.Leave));
            end.Text(r.mates.Length==1?"казну ви заберете з собою":r.leads?"громаду поведе наступний":"","note gap");

            into.Text("Книга громади","subtitle spaced");
            var book=into.Box("section rank",true);
            foreach(var b in r.book)
            {
                var line=book.Box("row",true);
                line.Text($"день {b.day+1}","note setting-name");
                line.Text(b.text,"note dark grow");
                if(b.coins!=0) line.Text(Signed(b.coins),b.coins<0?"number alert":"number");
            }
            bool any=false;
            foreach(var o in host.Realms)
            {
                if(o.mine) continue;
                if(!any) into.Text("Інші громади","subtitle spaced");
                any=true;
                DrawOther(into,o);
            }
        }

        // ------------------------------------------------------------ in the window of a family
        void DrawSway(VisualElement into,Neighbour n,FolkHouse h)
        {
            var way=Array.Find(host.farm.realm.families,w=>w.home==h.Rule.id);
            if(way==null) return;
            var r=host.MyRealm;
            into.Text("Громада","subtitle spaced");
            var card=into.Box("section row rank",true);
            if(r==null)
            {
                card.Icon(kit.Of(FamilyIcon(way.home)),"icon-l");
                var tell=card.Box("grow folk-body",true);
                tell.Text("Ця родина може пристати до вашої громади","name");
                tell.Text($"Їхнє прохання: {way.words}. Громаду засновують у вікні «Громада», клавіша ‹K›","note");
                return;
            }
            if(Array.Find(r.folk,x=>x.home==way.home) is not {} l) return;
            Swatch(card,host.ColorOf(r),"swatch banner");
            var body=card.Box("grow folk-body",true);
            body.Text(l.joined?$"Стоять за «{r.name}»":$"Підтримка {l.Total:0}, потрібно {host.farm.realm.joins:0}","name");
            body.Bar(l.joined?"green":l.Total>=host.farm.realm.joins?"teal":"gold").Fill(l.Total/100);
            body.Text(LeanText(l),"note");
            body.Text(l.plea>0?"Прохання виконано":way.words,l.plea>0?"note gain":"note dark");
            var side=card.Box("folk-side",true);
            if(l.joined) side.Text(l.uneasy?"Вагаються":"З вами",l.uneasy?"name alert":"name gain");
            else if(l.other!="") side.Text($"У громаді «{l.other}»","note folk-why");
            else Push(side,"action strong",()=>Sound(host.Speak(Me,Parley.Sway,n)?kit.sounds.done:kit.sounds.error),"Запросити");
        }

        // ------------------------------------------------------------ in the window of a ruler
        void DrawLiberty(VisualElement into,Neighbour n,FolkHouse h)
        {
            if(h.Rule.id!=HamletServer.RulerOf(h.Rule.side) || host.MyRealm is not {} r || r.side!=h.Rule.side) return;
            into.Text("Ваша громада","subtitle spaced");
            var card=into.Box("section rank",true);
            var row=card.Box("row",true);
            Swatch(row,host.ColorOf(r),"swatch banner");
            var body=row.Box("grow folk-body",true);
            body.Text($"{r.name}  •  {Labels.Name(r.stage)}","name");
            var side=row.Box("folk-side",true);
            if(r.stage==Bond.Free && !r.wrath) { body.Text("Вашу землю визнано вільною. Данини ви не платите","note"); return; }
            var mood=host.TemperOf(r.side);
            body.Text($"Він {mood.name}: {mood.note}","note");
            if(r.price>=0)
            {
                body.Text(r.offered==Bond.Free?$"Пропонує: вільна земля за {r.price} монет із казни":$"Пропонує: вольності, данина {r.price} на день","note gain");
                Push(side,"action strong",()=>Sound(host.Speak(Me,Parley.Agree,n,1)?kit.sounds.done:kit.sounds.error),"Погодитися").SetEnabled(r.offered!=Bond.Free || r.coins>=r.price);
                Push(side,"action",()=>Sound(host.Speak(Me,Parley.Agree,n)?kit.sounds.click:kit.sounds.error),"Відмовитися");
            }
            else
            {
                body.Text(r.talked>0?"Сьогодні вже говорили. Приходьте завтра":r.stage==Bond.Band?"Просити можна раз на день. Вольності дають більше варти":"Просити можна раз на день. Вільна земля не платить данини","note");
                Push(side,"action strong",()=>Sound(host.Speak(Me,Parley.Treat,n)?kit.sounds.done:kit.sounds.error),r.stage==Bond.Band?"Просити вольностей":r.wrath?"Просити миру":"Просити волі").SetEnabled(r.talked==0);
            }
            WeightParts(card,r);
            Scales(card,r);
        }
        int RealmSign()
        {
            var sign=new HashCode();
            sign.Add(host.RealmRevision); sign.Add(host.FolkRevision); sign.Add(host.VenueRevision); sign.Add(host.Campaign.stage); sign.Add(host.Campaign.joined); sign.Add(host.Campaign.goal);
            foreach(var r in host.Realms) { sign.Add(r.id); sign.Add(r.coins); sign.Add(r.guards); sign.Add(r.families); sign.Add(Mathf.RoundToInt(r.weight.Total)); sign.Add(r.asked); sign.Add(r.mates.Length); }
            return sign.ToHashCode();
        }
        // A post on a road or somebody's banner.
        static string GoalName(Outpost p)=>p.side==Side.Free?$"двір громади «{p.name}»":$"застава «{p.name}»";
        static string GoalInto(Outpost p)=>p.side==Side.Free?$"двір громади «{p.name}»":$"заставу «{p.name}»";
    }
}
