using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    // The stable: at a station of the post everything is bought and mended, in the window of holdings one looks after a horse on the road.
    public sealed partial class GameHud
    {
        void HorseButton(VisualElement row,string text,HorseAct what,int station=-1,int n=0,bool strong=false)=>Push(row,strong?"action strong":"action",()=>
        {
            bool ok=host.Stabling(Me,what,station,n);
            Sound(ok?what is HorseAct.Buy or HorseAct.Sell or HorseAct.Redeem?kit.sounds.coins:kit.sounds.done:kit.sounds.error); drawn=0;
        },text);
        // What is given away for good is horseAsk for twice.
        void HorseSure(VisualElement row,string text,HorseAct what,int station,int n)
        {
            float sure=-10; Button b=null;
            b=Push(row,"action",()=>
            {
                if(Time.unscaledTime-sure>4) { sure=Time.unscaledTime; b.Set("Точно?"); return; }
                Sound(host.Stabling(Me,what,station,n)?kit.sounds.coins:kit.sounds.error); drawn=0;
            },text);
        }
        // What makes the open window draw itself again, also when the news comes later from the host.
        int HorseSign()
        {
            // Whoever types a price is not disturbed.
            if(root.panel?.focusController?.focusedElement is TextField) return horseSigned;
            var s=host.Hero.Stable; var sign=new HashCode(); sign.Add(s.licences); sign.Add(s.stalls); sign.Add(s.plus); sign.Add(s.grade); sign.Add(s.letter); sign.Add(s.runs); sign.Add(s.course); sign.Add(s.Tries); sign.Add(s.lesson); sign.Add(stationTab); sign.Add(host.Lots.Length); if(host.Auction is {} au) { sign.Add(au.line); sign.Add(au.price); sign.Add(au.name); }
            foreach(var h in s.horses) { sign.Add(h.name); sign.Add(h.brand); sign.Add(h.trim); sign.Add(h.number); sign.Add(h.saddle); sign.Add(h.bags); sign.Add(h.bells); sign.Add(h.bridle); sign.Add(h.stirrup); sign.Add(h.armour); sign.Add(h.plume); sign.Add(h.gilt); sign.Add(h.cape); sign.Add(h.mane); sign.Add(h.crest); sign.Add(Mathf.RoundToInt(h.water*10)); foreach(int c in h.cargo) sign.Add(c); sign.Add(h.taken); sign.Add(h.stored); sign.Add(Mathf.RoundToInt(h.health*20)); sign.Add(Mathf.RoundToInt(h.breath*5)); sign.Add(Mathf.RoundToInt(h.shoes*20)); sign.Add(Mathf.RoundToInt(h.tack*20)); }
            DealSign(ref sign);
            return horseSigned=sign.ToHashCode();
        }
        int horseSigned;
        static VisualElement Wrapped(VisualElement card) { var row=card.Box("row fields",true); row.style.flexWrap=Wrap.Wrap; return row; }

        void DrawHorse(VisualElement into,int i,int station)
        {
            var rules=host.Horses; var h=host.Hero.Stable.horses[i]; var l=rules.Of(h.line);
            if(l==null) return;
            bool first=h==host.HorseOf(host.Hero);
            var card=into.Box("section",true); card.style.borderLeftWidth=6; card.style.borderLeftColor=l.coat;
            card.Text($"{h.name}{(h.number>0?$"  {Plate59.Word(h.number)}":"")}  •  {l.name}, {HorseRules.tiers[l.tier]}"+(first?"  •  під сідлом":""),"name");
            if(h.stored)
            {
                card.Text("У громадській стайні під охороною: удома немає місця. Корму й податку не просить, з ним нічого не станеться","note");
                if(station<0) { card.Text("Забрати його можна на будь-якій станції","note dark"); return; }
                var guard=Wrapped(card); HorseButton(guard,host.Hero.Stable.horses.Count(x=>x.Here && !x.lent)<host.Hero.Stable.stalls?"Забрати додому":"Поміняти з останнім у стайні",HorseAct.Home,station,i,true);
                HorseSure(guard,$"Продати баришникові за {host.DealerGives(h)}",HorseAct.Sell,station,i); return;
            }
            if(h.Taken)
            {
                card.Text($"На штрафній стайні. Викуп {h.due} монет, лишилося днів: {Mathf.Max(0,rules.kept-(host.FolkDays-h.taken))}","note alert");
                if(station>=0) HorseButton(Wrapped(card),$"Викупити за {h.due}",HorseAct.Redeem,station,i,true);
                return;
            }
            if(h.lent) { card.Text("Позичений у заїзді. Продати чи віддати його не можна, а коли матимете свого, він повернеться сам","note dark"); return; }
            void Line(string what,float left)
            {
                var row=card.Box("row need",true); var name=row.Text(what,"note"); name.style.width=70; name.style.flexShrink=0; row.Bar(left<.25f?"red":"teal").Fill(left);
            }
            Line("Здоровʼя",h.health); Line("Подих",h.breath); Line("Підкови",h.shoes); Line("Збруя",h.tack); Line("Довіра",h.trust); Line("Вода",h.water); Line("Виїздка",h.drill);
            card.Text($"{char.ToUpper(l.trait[0])+l.trait.Substring(1)}.  Зерна на день: {(l.eats==0?"не треба":l.eats.ToString())}.  Проїхали {h.ridden/1000:0.0} км, листів {h.runs}, перемог {h.wins}{Tuned(h)}","note dark");
            card.Text(h.brand==0?$"Без тавра! За {Mathf.Max(0,rules.owe-(host.FolkDays-h.bought))} дн. коня заберуть":$"Тавро: {SideName((Side)(h.brand-1))}.  Податок {(host.Market56?$"{rules.week[l.tier]} монет на тиждень, у касі":$"{rules.tax[(int)l.rank]} монет раз на {rules.month} днів")}",h.brand==0?"note alert":"note");
            card.Text(l.Legend?$"Слава {host.FameOf(h)}.  Легенда, єдиний на світ{Past(l.id)}":$"Слава {host.FameOf(h)}",l.Legend?"note gain":"note");
            DrawTax(card,h); DrawDeed(card,h); if(!h.stored) DrawBags(card,i,h);
            var acts=Wrapped(card);
            if(station<0)
            {
                HorseButton(acts,$"Нагодувати, зерно 1 ({host.Bag[Item.Grain]})",HorseAct.Feed,-1,i);
                if(h.health<.95f) HorseButton(acts,$"Перевʼязати, бинт 1 ({host.Bag[Item.Bandage]})",HorseAct.Bind,-1,i,h.Sick);
                if(h.shoes<.95f) HorseButton(acts,$"Прибити підкови, цвяхи 4 ({host.Bag[Item.Nails]})",HorseAct.Nail,-1,i);
                if(h.tack<.95f) HorseButton(acts,$"Зашити збрую, шкіра 1 ({host.Bag[Item.Leather]})",HorseAct.Patch,-1,i);
                if(!first) HorseButton(acts,"Під сідло",HorseAct.First,-1,i);
                return;
            }
            if(h.breath<=.9f || h.trust<1 || h.water<=.9f) HorseButton(acts,$"Нагодувати тут, {rules.oats}",HorseAct.Feed,station,i);
            if(h.brand==0) HorseButton(acts,$"Поставити тавро, {host.BrandCost(h)}",HorseAct.Register,station,i,true);
            foreach(var (what,text) in new[]{(HorseAct.Heal,"Лікувати"),(HorseAct.Shoe,"Підкувати"),(HorseAct.Tack,"Полагодити збрую")})
                if(host.MendCost(h,what) is >0 and var cost) HorseButton(acts,$"{text}, {cost}",what,station,i,h.Sick && what==HorseAct.Heal);
            var cloths=card.Box("row quick",true); cloths.style.flexWrap=Wrap.Wrap;
            for(int k=0;k<HorseRules.trims.Length;k++) { if(k==8 && h.trim!=8 && !(host.Hero.Stable.sun && host.Wonder.here)) continue; int n=i*16+k; Push(cloths,"chip small"+(h.trim==k?" on":""),()=>{ Sound(host.Stabling(Me,HorseAct.Trim,station,n)?kit.sounds.done:kit.sounds.error); drawn=0; },HorseRules.trims[k]); }
            for(byte part=0;part<Gear59.parts.Length;part++)
            {
                card.Text(Gear59.parts[part],"note dark"); var shelf=card.Box("row quick",true); shelf.style.flexWrap=Wrap.Wrap;
                for(int k=1;k<=Gear59.all.Length;k++)
                {
                    var g=Gear59.all[k-1]; if(g.part!=part || g.price==0 && g.has(h)) continue; int n=i*Gear59.Step+k; bool on=g.has(h);
                    Push(shelf,"chip small"+(on?" on":""),()=>{ if(on) return; Sound(host.Stabling(Me,HorseAct.Tune,station,n)?kit.sounds.done:kit.sounds.error); drawn=0; },
                        char.ToUpper(g.name[0])+g.name.Substring(1)+(on || g.price==0?"":$", {g.price}")+(g.gives==""?"":$": {g.gives}"));
                }
            }
            if(h.brand>0)
            {
                var plate=card.Box("row fields",true); plate.Text("Номер тавра","note dark");
                var field=plate.Add(new TextField{value=horseNumber>0?horseNumber.ToString():"",maxLength=4},"entry"); field.style.width=90;
                Button buy=null; int at=i;
                buy=Push(plate,"action",()=>{ bool ok=horseNumber>0 && host.Stabling(Me,HorseAct.Number,station,at*10000+horseNumber); Sound(ok?kit.sounds.coins:kit.sounds.error); drawn=0; },horseNumber>0?$"Взяти за {host.NumberPrice(horseNumber)}":"Впишіть 1–9999");
                field.RegisterValueChangedCallback(e=>{ horseNumber=int.TryParse(e.newValue,out int v) && v is >0 and <10000?v:0; buy.Set(horseNumber>0?$"Взяти за {host.NumberPrice(horseNumber)}":"Впишіть 1–9999"); });
            }
            if(!l.Legend) HorseButton(Wrapped(card),"Інше імʼя",HorseAct.Name,-1,i);
            var away=Wrapped(card);
            HorseSure(away,$"Продати баришникові за {host.DealerGives(h)}",HorseAct.Sell,station,i);
            HorseSure(away,"Віддати до громадської стайні",HorseAct.Free,station,i);
            if(l.rank==HorseClass.Noble) card.Text($"Позбутися елітного коня означає скандал: репутація −{rules.scandal:0}","note alert");
        }

        // Two rows: what the horse carries and what may be put on it. One press moves one heap.
        void DrawBags(VisualElement card,int i,HorseData h)
        {
            if(!h.bags || h.lent) return;
            var bags=host.CargoOf(h); int load=host.Horses.Of(h.line).load; var no=host.BagsLack(host.Hero,h);
            card.Text($"Сакви: {bags.Used} з {load}"+(no==null?"":$".  {no}"),no==null?"note dark":"note");
            void Row(Stock from,bool into,string word)
            {
                VisualElement row=null;
                for(int k=0;k<(int)Item.Count;k++)
                {
                    var item=(Item)k; int n=from[item]; if(n<1 || !HamletServer.Loads59(item)) continue;
                    if(row==null) { row=card.Box("row quick",true); row.style.flexWrap=Wrap.Wrap; row.Text(word,"note"); }
                    int much=Mathf.Min(n,Stock.Tool(item)?1:host.farm.stack); int code=HamletServer.PackCode(i,item,into,much);
                    var b=Push(row,"chip small",()=>{ Sound(host.Stabling(Me,HorseAct.Pack,-1,code)?kit.sounds.done:kit.sounds.error); drawn=0; },$"{Labels.Name(item)} {n}"); b.SetEnabled(no==null);
                }
            }
            Row(bags,false,"Узяти"); if(no==null) Row(host.Bag,true,"Покласти");
        }

        int stationTab, horseNumber;
        static readonly string[] stationTabs={"Робота","Мої коні","Купити","Торг","Угода","Іподром","Візник і заклад","Королівська"};
        // False: the page of the place itself is not wanted now.
        bool DrawStation(VisualElement into,Firm p)
        {
            var bar=Wrapped(into);
            for(int i=0;i<stationTabs.Length;i++) { int n=i; if(i==7 && !host.Hero.Stable.shop) continue; Push(bar,"chip small"+(stationTab==i?" on":""),()=>{ stationTab=n; drawn=0; },stationTabs[i]); }
            int at=Array.IndexOf(host.Firms.places,p); var s=host.Hero.Stable;
            if(s.letter>0 || s.course>=0 || s.Tries)
            {
                var now=into.Box("section",true);
                now.Text(s.course>=0?"Ви на перегонах":s.letter>0?$"Ви везете лист: {HorseRoads.names[s.letter-1]}, {s.letterPay} монет":$"Пробна їзда: {s.trial.name}. 7 — у сідло","name");
                HorseSure(Wrapped(now),s.course>=0?"Зійти з перегонів":s.letter>0?"Повернути лист":"Віддати коня",HorseAct.Quit,-1,0);
            }
            switch(stationTab)
            {
                case 0: DrawWork(into,at); return false;
                case 1: DrawOwn(into,p,at); return false;
                case 2: DrawSale(into,p,at); return false;
                case 3: DrawLots(into,p,at); return false;
                case 4: DrawDeals(into); return false;
                case 7: DrawRoyal(into); return false;
                case 5: DrawTrack(into); into.Text("Проїхати самому","subtitle spaced"); DrawRace(into,p,at); return false;
            }
            return true;
        }
        VisualElement Card(VisualElement into,HorseLine l,string title)
        {
            var card=into.Box("section",true); card.style.borderLeftWidth=6; card.style.borderLeftColor=l?.coat ?? new Color(.86f,.63f,.16f);
            card.Text(title,"name"); return card;
        }
        void DrawWork(VisualElement into,int at)
        {
            NewHorse(into,at);
            var s=host.Hero.Stable; var h=host.HorseOf(host.Hero); int rank=h==null?-1:(int)host.Horses.Of(h.line).rank, from=HamletServer.CourseOf(host.Firms.places[at]);
            into.Text("Гінець: листи возять тільки верхи","subtitle spaced");
            into.Text("Вчасно — повна плата й репутація, без якої не дадуть ліцензії. Кращий кінь відкриває дорожчу пошту","note");
            for(int k=0;k<HorseRules.kinds.Length && from>=0;k++)
            {
                int to=host.LetterTo(from,k,s); if(to<0) continue;
                int metres=HorseRoads.metres[from][to]; bool can=rank>=HorseRules.needs[k];
                var card=Card(into,null,$"{HorseRules.kinds[k]}: {HorseRoads.names[to]}");
                card.Text($"{Metres(metres)},  час {HamletServer.Minutes(host.LetterTime(metres,k))},  плата {host.LetterPay(metres,k,h==null?null:host.Horses.Of(h.line))} монет"+(k==4?", за повні сакви вашого коня":""),"note gain");
                if(!can) card.Text($"Потрібен {HorseRules.ranks[HorseRules.needs[k]]} кінь","note alert");
                else if(s.letter==0) HorseButton(Wrapped(card),"Повезти",HorseAct.Letter,at,k,true);
            }
            into.Text($"Ви довезли листів: {s.runs}","note");
        }
        void DrawOwn(VisualElement into,Firm p,int at)
        {
            var rules=host.Horses; var s=host.Hero.Stable;
            DrawStalls(into);
            if(s.horses.Length==0) into.Box("section",true).Text("Коней у вас немає","note dark");
            for(int i=0;i<s.horses.Length;i++) DrawHorse(into,i,at);
        }
        static readonly string[] homes58={"хата","садиба","міський дім","маєток","квартира","кімната в заїзді"};
        // One cell for every place, also for the one that is locked.
        void DrawStalls(VisualElement into)
        {
            var rules=host.Horses; var s=host.Hero.Stable; int owned=host.OwnedHorses(host.Hero);
            into.Text($"Ваша стайня, {owned} з {s.stalls}","subtitle spaced");
            var card=into.Box("section",true); var row=Wrapped(card);
            var here=s.horses.Where(h=>!h.lent && !h.stored).ToArray();
            void Cell(string top,string low,Color edge,float fade)
            {
                var c=row.Box("section",true); c.style.width=132; c.style.minHeight=58; c.style.marginRight=6; c.style.borderTopWidth=5; c.style.borderTopColor=edge; c.style.opacity=fade;
                c.Text(top,"name"); c.Text(low,"note dark");
            }
            for(int i=0;i<Mathf.Max(s.stalls,here.Length);i++)
                if(i<here.Length) Cell(here[i].name,here[i].Taken?"на штрафній":here[i].Sick?"поранений":rules.Of(here[i].line)?.name ?? "",rules.Of(here[i].line)?.coat ?? Color.gray,1);
                else Cell("Вільно","чекає на коня",new Color(.35f,.62f,.45f),.85f);
            bool town=s.grade==(int)Grade.TownHouse;
            if(town && !s.plus) Cell("Замкнено","за підпискою",new Color(.55f,.5f,.44f),.6f);
            card.Text(s.grade<0?"Місць вистачає на трьох коней":$"Скільки коней, вирішує дім. Ваш: {homes58[Mathf.Clamp(s.grade,0,5)]}. Хата й садиба тримають двох, міський дім двох, а з підпискою трьох, маєток пʼятьох, квартира й кімната одного","note dark");
            if(town) card.Text(s.plus?"Третє стійло відчинене: тестова підписка":"Третє стійло відкриває лише підписка. Зараз вона тестова й нічого не коштує, за монети місце не продають","note");
            if(s.horses.Any(h=>h.stored)) card.Text("Кому не стало місця вдома, стоїть під охороною. Він не зникне, його можна обміняти, забрати або продати","note gain");
            else if(here.Length>1 && s.grade>=0) card.Text("Якщо місця поменшає, удома лишаться перші в цьому списку. Хто під сідлом, той перший","note");
        }
        void DrawSale(VisualElement into,Firm p,int at)
        {
            var rules=host.Horses; var s=host.Hero.Stable;
            bool papers=(s.licences>>(int)p.side&1)==1;
            var office=into.Box("section",true);
            office.Text(papers?$"Ліцензія на верхових коней ({SideName(p.side)}) у вас є":$"Для верхового й елітного коня потрібна ліцензія: репутація {rules.name:0} або порука керівника з приязню {rules.trust:0}. Репутацію дають вчасні листи й доручення","note dark");
            if(!papers) HorseButton(Wrapped(office),$"Отримати ліцензію, {rules.licence}",HorseAct.Licence,at);
            if(host.OwnedHorses(host.Hero)>=s.stalls) office.Text("Стійла зайняті. Продайте свого коня або візьміть більший дім: "+HamletServer.StallWord(s).ToLower(),"note alert");
            DrawCompare(into);
            // One mail of the best kind for the class tells how soon the price comes back.
            for(int i=0;i<rules.lines.Length;i++)
            {
                var l=rules.lines[i];
                if(!host.Stocked(l,p)) continue;
                var card=Card(into,l,$"{l.name}, {HorseRules.tiers[l.tier]}  •  {l.tie}");
                card.Text($"{char.ToUpper(l.trait[0])+l.trait.Substring(1)}","note dark");
                void Line(string what,float share,string value) { var row=card.Box("row need",true); var name=row.Text(what,"note"); name.style.width=90; name.style.flexShrink=0; row.Bar("teal").Fill(share); var v=row.Text(value,"note"); v.style.width=92; v.style.flexShrink=0; }
                Line("Швидкість",l.kmh/70,$"{l.kmh:0} км/год"); Line("Ривок",l.gain/10.5f,l.gain>=9?"стрімкий":l.gain>=7?"добрий":l.gain>=5?"рівний":"важкий"); Line("Подих",l.breath/3200,$"{l.breath:0} м"); Line("Поворот",l.turn/1.5f,$"×{l.turn:0.00}"); Line("Сумки",l.load/16f,$"{l.load} місць"); Line("Відвага",l.nerve,$"{l.nerve*100:0}%"); Line("Міцність",l.grit/1.35f,$"{l.grit*100:0}%");
                int price=host.PriceFor(host.Hero,l,p.side), kind=l.rank==HorseClass.Work?1:l.rank==HorseClass.Saddle?2:3, pay=host.LetterPay((int)Mathf.Lerp(HorseRules.reach[kind].x,HorseRules.reach[kind].y,.4f),kind,l);
                card.Text($"Зерна на день {l.eats}.  Податок {(host.Market56?$"{rules.week[l.tier]} на тиждень":$"{rules.tax[(int)l.rank]} раз на {rules.month} днів")}.  «{HorseRules.kinds[kind]}» дає близько {pay} монет, поїздок до окупності: {Mathf.CeilToInt(price/(float)pay)}","note");
                card.Text("Доступ: "+l.access,"note");
                var row1=Wrapped(card);
                if(host.InStock(l)) HorseButton(row1,$"Купити, {price}",HorseAct.Buy,at,i,true); else card.Text($"Вже продано. Наступного приведуть за {Eta48(host.NextSeason-host.Seconds)}, або шукайте на торзі","note alert");
                HorseButton(row1,$"Пробна їзда, {rules.tryFee}",HorseAct.Try,at,i); CompareChip(row1,i);
                int brand=Mathf.Max(1,Mathf.CeilToInt(l.price*rules.brand)); card.Text($"Разом із тавром і першим податком: {price+brand+(host.Market56?rules.week[l.tier]:0)}.  Зараз у вас {host.Bag[Item.Coin]}, місць у стайні {host.Hero.Stable.stalls}, зайнято {host.OwnedHorses(host.Hero)}","note dark");
                if(host.Market56 && host.Lends59(l)) { var (first,part,all)=host.LoanOf(l,host.Hero,p.side); card.Text($"Розстрочка: одразу {first}, далі {rules.loanParts} тижні по {part}, разом {all}. До кінця виплат коня не продати. Прострочите на {rules.Lost:0} днів, і коня заберуть","note"); DealSure(Wrapped(card),$"У розстрочку, перший внесок {first}",DealAct.Loan,0,i); }
            }
        }
        int horseAsk=50;
        void DrawLots(VisualElement into,Firm p,int at)
        {
            var rules=host.Horses; var s=host.Hero.Stable;
            DrawAuction(into,at);
            into.Text("Коні гравців і штрафної стайні","subtitle spaced");
            into.Text($"Торг спільний для всіх станцій. Продавець платить {Mathf.RoundToInt(rules.cut*100)}%. Гроші приходять, навіть коли його немає в грі","note");
            if(host.Lots.Length==0) into.Box("section",true).Text("Зараз коней на торзі немає","note dark");
            DrawFilters(into);
            foreach(var lot in Shown59())
            {
                var h=lot.horse; var l=rules.Of(h.line); bool mine=host.Mine(lot);
                if(l==null) continue;
                var card=Card(into,l,$"{h.name}{(h.number>0?$"  {Plate59.Word(h.number)}":"")}  •  {l.name}, {HorseRules.tiers[l.tier]}");
                card.Text($"Здоровʼя {h.health*100:0}%, підкови {h.shoes*100:0}%, збруя {h.tack*100:0}%.  Проїхав {h.ridden/1000:0.0} км, листів {h.runs}, перемог {h.wins}{Tuned(h)}","note dark");
                card.Text(lot.won?mine?"Ви виграли його на великому торзі!":"Виграв "+lot.name:mine?"Ваш кінь":"Продає "+lot.name,"note");
                if(!lot.won || mine) HorseButton(Wrapped(card),mine?lot.won?"Забрати до стайні":"Забрати назад":$"Купити, {lot.price}",HorseAct.Take,at,lot.id,!mine);
                DrawHaggle(card,lot,mine); if(lot.horse.past.Length>0) card.Text("Господарі до того: "+string.Join(";  ",lot.horse.past),"note");
            }
            DrawPlates(into);
            into.Text("Виставити свого коня","subtitle spaced");
            var own=into.Box("section",true);
            var row=own.Box("row fields",true); row.Text("Ціна, монет","note dark");
            var field=row.Add(new TextField{value=horseAsk.ToString(),maxLength=7},"entry"); field.style.width=110;
            field.RegisterValueChangedCallback(e=>{ if(int.TryParse(e.newValue,out int v)) horseAsk=Mathf.Clamp(v,1,rules.dearest); });
            var acts=Wrapped(own);
            for(int i=0;i<s.horses.Length;i++)
            {
                if(!s.horses[i].Here && !s.horses[i].stored || s.horses[i].lent) continue;
                int n=i; var h=s.horses[i];
                Push(acts,"action",()=>{ bool ok=host.Stabling(Me,HorseAct.Offer,at,n*HorseRules.Asks+horseAsk); Sound(ok?kit.sounds.coins:kit.sounds.error); drawn=0; },$"На торг: {h.name}");
            }
            own.Text("Без коня ви підете пішки: продавайте, коли нагледіли іншого","note");
        }
        string Past(string line)=>host.StoryOf(line) is {past:{Length:>0} p}?".  До того мали: "+string.Join(", ",p):"";
        void DrawAuction(VisualElement into,int at)
        {
            into.Text("Великий торг: легендарні коні","subtitle spaced");
            if(host.Auction is {} a && host.Horses.Of(a.line) is {} l)
            {
                bool mine=host.Mine(a); int least=host.LeastBid(a);
                var card=Card(into,l,$"{l.horse}, {l.name}");
                card.Text($"{char.ToUpper(l.trait[0])+l.trait.Substring(1)}. Єдиний на світ: його імʼя всі бачать над вершником{Past(l.id)}","note dark");
                card.Text($"Швидкість {l.kmh:0} км/год, подиху на {l.breath:0} м.  Податок {(host.Market56?$"{host.Horses.week[l.tier]} на тиждень":$"{host.Horses.tax[2]} раз на {host.Horses.month} днів")}, зерна на день {l.eats}","note");
                card.Text((a.name==""?$"Ставок ще немає, початкова ціна {a.price}":mine?$"Ваша ставка найвища: {a.price}":$"Веде {a.name}: {a.price}")+$".  Лишилося {Eta48(a.until-host.Seconds)}",mine?"note gain":"name");
                if(!mine) { var row=Wrapped(card); foreach(int bid in new[]{least,Mathf.CeilToInt(least*1.25f/10)*10,Mathf.CeilToInt(least*1.6f/10)*10}) HorseButton(row,$"Поставити {bid}",HorseAct.Bid,at,bid,bid==least); }
            }
            else into.Box("section",true).Text("Наступного легендарного коня ще ведуть. Про торг сповістять усіх","note dark");
            var known=into.Box("section",true); bool any=false;
            foreach(var x in host.Horses.lines) if(x.Legend && host.StoryOf(x.id) is {owner:not ""} st) { any=true; known.Text($"{x.horse}, {x.name}:  нині має {st.owner}","note dark"); }
            if(!any) known.Text("Жоден легендарний кінь ще не має господаря","note dark");
            if(host.Famous.Length==0) return;
            into.Text("Слава: про яких коней говорять","subtitle spaced");
            var top=into.Box("section",true); int n=0;
            foreach(var x in host.Famous) top.Text($"{++n}.  {x.horse}{(x.number>0?" "+Plate59.Word(x.number):"")}, {host.Horses.Of(x.line).name}  •  {x.owner}  •  {x.fame}",n==1?"name":"note dark");
        }
        // Game seconds in minutes of the player.
        string Eta48(double left)=>$"{Mathf.Max(1,Mathf.CeilToInt((float)(left/host.gameSecondsPerSecond/60)))} хв";
        static string Tuned(HorseData h)=>Gear59.Worn(h);
        void DrawRace(VisualElement into,Firm p,int at)
        {
            var rules=host.Horses; int c=HamletServer.CourseOf(p); if(c<0) return;
            var h=host.HorseOf(host.Hero); int rank=h==null?1:rules.Of(h.line).tier;
            var card=Card(into,null,$"{HorseRoads.courses[c]}, {HorseRoads.lengths[c]} м");
            card.Text($"Ворота треба проїхати по черзі. Ваш клас: {HorseRules.tiers[rank]}. Золото до {HamletServer.Clock(host.Par(c,rank,0))}, срібло до {HamletServer.Clock(host.Par(c,rank,1))}, бронза до {HamletServer.Clock(host.Par(c,rank,2))}","note dark");
            card.Text($"Нагорода раз на день: {rules.entry[rank]*HorseRules.prizes[0]}, {rules.entry[rank]*HorseRules.prizes[1]} або {rules.entry[rank]*HorseRules.prizes[2]} монет. Коли їдете гуртом, перший забирає ще й усі внески","note gain");
            card.Text("Галоп виснажує. На рисі кінь потроху віддихується, а жменя зерна в дорозі повертає пів подиху","note");
            if(host.Hero.Stable.course<0) HorseButton(Wrapped(card),$"На старт, внесок {rules.entry[rank]}",HorseAct.Race,at,0,true);
            into.Text("Дошка чемпіонів","subtitle spaced");
            var board=into.Box("section",true); bool any=false;
            for(int k=0;k<HorseRoads.courses.Length;k++) for(int r=1;r<9;r++)
                if(host.BestOf(k,r) is {} b) { any=true; board.Text($"{HorseRoads.courses[k]}, {HorseRules.tiers[r]}:  {b.who} на коні {b.horse}, {HamletServer.Clock(b.time)}",k==c?"name":"note dark"); }
            if(!any) board.Text("Ще жодного рекорду. Перший запише своє імʼя","note dark");
        }
        void DrawHorses(VisualElement into)
        {
            into.Text("Коні","subtitle spaced");
            var s=host.Hero.Stable;
            var road=into.Box("section",true);
            for(int i=0;i<HamletServer.ridersPath.Length;i++)
                if(i>=s.lesson-1 && i<=s.lesson+1) road.Text((i<s.lesson?"✓  ":i==s.lesson?"→  ":"     ")+HamletServer.ridersPath[i].text+(i<s.lesson?"":$"  (+{HamletServer.ridersPath[i].coins})"),i==s.lesson?"name":"note");
            if(host.NearestStation(host.player.transform.position) is {} near) Push(Wrapped(road),"action",()=>{ GoTo(host.StationSpot(near),near.name); Show(Panel.None); },"До найближчої станції");
            if(s.horses.Length==0) into.Box("section",true).Text("Коней немає. Їх продають, лікують і таврують на поштових станціях","note dark");
            for(int i=0;i<s.horses.Length;i++) DrawHorse(into,i,-1);
            DrawDeals(into);
        }
    }
}
