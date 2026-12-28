using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Conclusion.AI;

namespace Conclusion.World
{
    public sealed partial class GameHud
    {
        VisualElement shade, window, page, ghost;
        Label windowTitle;
        VisualElement windowIcon;
        // Redraw only when what is shown has changed, so hovering and dragging stay calm.
        int drawn;
        readonly List<Action> live=new();

        void BuildPanel()
        {
            shade=root.Box("shade");
            shade.RegisterCallback<PointerDownEvent>(e=>{ if(e.target==shade) Toggle(Shown); });
            window=shade.Box("window");
            var head=window.Box("row head",true);
            windowIcon=head.Icon(null,"icon-l");
            windowTitle=head.Text("","title");
            Push(head,"close",()=>Toggle(Shown),"×",kit.sounds.close);
            page=window.Box("page",true);
            shade.Show(false);
            ghost=root.Box("ghost",true);
            ghost.Show(false);
        }

        void Show(Panel p)
        {
            if(p==Panel.Folk && !facing) p=Panel.None;
            if(p!=Panel.None) CloseMenu(false);
            if(Shown==Panel.Deal && p!=Panel.Deal) host.DealQuit(Me);
            if(Shown==Panel.Folk && p!=Panel.Folk) LeaveFolk();
            DropDrag();
            Shown=p;
            asked=false;
            shade.Show(p!=Panel.None);
            chrome.EnableInClassList("dim",p!=Panel.None);
            live.Clear();
            page.Clear();
            drawn=0;
            if(p==Panel.None) return;
            var tab=Array.Find(tabs,t=>t.panel==p);
            windowIcon.style.backgroundImage=p==Panel.Folk?kit.Of("a_Talk"):kit.Of(p==Panel.Study?"a_Orders":p is Panel.Together or Panel.Deal?"a_Talk":tab.icon);
            windowTitle.Set(p switch { Panel.Folk=>host.HomeOf(facing)?.Rule.place ?? "", Panel.Bag=>"Запаси", Panel.Craft=>"Ремесло", Panel.Orders=>"Родина", Panel.Market=>"Крамниця Микити", Panel.Quests=>"Доручення", Panel.Build=>"Будівництво", Panel.Study=>"Наука в писаря", Panel.Together=>"Спільна гра", Panel.Deal=>"Обмін", Panel.Map=>"Карта околиць", _=>"Меню" });
            window.EnableInClassList("window-small",p is Panel.Settings or Panel.Together);
            window.AddToClassList("folded");
            window.schedule.Execute(()=>window.RemoveFromClassList("folded")).StartingIn(16);
            RefreshPanel();
        }

        void RefreshPanel()
        {
            var sign=new HashCode();
            for(int i=0;i<(int)Item.Count;i++) { sign.Add(host.Store[(Item)i]); sign.Add(host.Bag[(Item)i]); }
            sign.Add(host.InHand); sign.Add(AtChest); sign.Add(host.AtMarket); sign.Add(host.Market.Revision); sign.Add(host.Shop.Busy); sign.Add(host.QuestRevision); sign.Add(host.BuildRevision); sign.Add(host.EstateRevision); sign.Add(host.StudyRevision); sign.Add(Link.Revision);
            if(Shown==Panel.Deal) { var d=host.Dealing; sign.Add(d.revision); sign.Add(d.mine); sign.Add(d.theirs); sign.Add(d.with); }
            sign.Add(host.AtOffice); sign.Add(host.Armoured); sign.Add(Mathf.CeilToInt(host.Hero.ArmourLeft*100)); sign.Add(host.Store.Capacity);
            sign.Add(chosen); sign.Add(chosenInBag); sign.Add(shelf); sign.Add(recipe); sign.Add(amount); sign.Add(warehouse); sign.Add(member); sign.Add(nature); foreach(var r in host.family) { sign.Add(r.Nature.Memories.Count); sign.Add(r.Learns); }
            foreach(var f in host.Fields) sign.Add(f.Plot.Stage);
            sign.Add(Station);
            if(Shown==Panel.Folk) sign.Add(FolkSign());
            if(Shown==Panel.Quests) sign.Add(host.FolkRevision);
            if(Shown==Panel.Study) sign.Add(StudySign());
            if(Shown==Panel.Map) { sign.Add(host.Company.Count); sign.Add(host.Packs.Count); }
            int now=sign.ToHashCode()|1;
            if(now!=drawn && !dragging)
            {
                drawn=now;
                var scroll=page.Q<ScrollView>();
                var kept=scroll?.scrollOffset ?? Vector2.zero;
                live.Clear();
                page.Clear();
                switch(Shown)
                {
                    case Panel.Bag: DrawBag(); break;
                    case Panel.Craft: DrawCraft(); break;
                    case Panel.Orders: DrawFamily(); break;
                    case Panel.Market: DrawMarket(); break;
                    case Panel.Quests: DrawQuests(); break;
                    case Panel.Build: DrawBuild(); break;
                    case Panel.Study: DrawStudy(); break;
                    case Panel.Together: DrawTogether(); break;
                    case Panel.Deal: DrawDeal(); break;
                    case Panel.Map: DrawMap(); break;
                    case Panel.Folk: DrawFolk(); break;
                    case Panel.Settings: DrawSettings(); break;
                }
                var again=page.Q<ScrollView>();
                if(again!=null && kept!=Vector2.zero) again.schedule.Execute(()=>again.scrollOffset=kept);
            }
            foreach(var a in live) a();
        }

        // ------------------------------------------------------------ supplies
        enum Shelf { All, Raw, Food, Made }
        static readonly string[] shelves={"Усе","Сировина","Їжа й зерно","Вироби"};
        Shelf shelf;
        Item chosen=Item.Count;
        bool chosenInBag=true, dragging, dragFromBag;
        Item dragged;
        int dragCount;
        VisualElement bagZone, storeZone;
        bool AtChest => host.IsPantry(player.Near);

        // Tools, shots and money have places of their own and take no room among the goods.
        static readonly Item[] gear={Item.Axe,Item.Bow,Item.Sabre,Item.Musket,Item.Armour,Item.Arrow,Item.Bullet,Item.Powder};
        static Shelf ShelfOf(Item i)=>i switch
        {
            Item.Food or Item.Grain or Item.Seeds=>Shelf.Food,
            Item.Wood or Item.Stone or Item.Ore or Item.Coal or Item.Hide or Item.Saltpeter or Item.Sulfur=>Shelf.Raw, _=>Shelf.Made
        };
        static bool Kept(Item i)=>HamletServer.Kept(i);
        // At home it is the pantry, on a lot of his own a player has a chest.
        string InStore=>host.Visiting?"у скрині":"у коморі";

        // Moves as many as fit, up to the wanted number.
        int Carry(Item i,bool deposit,int wanted)
        {
            if(!AtChest) { host.Report(host.Visiting?"Підійдіть до своєї скрині":"Для обміну підійдіть до скрині біля комори"); Sound(kit.sounds.error); return 0; }
            var target=deposit?host.Store:host.Bag;
            int n=Mathf.Min(wanted,(deposit?host.Bag:host.Store)[i]);
            while(n>0 && !target.Fits(i,n)) n--;
            if(n>0 && host.Transfer(Me,i,deposit,n)) { Sound(kit.sounds.item); return n; }
            host.Report("Бракує місця");
            Sound(kit.sounds.error);
            return 0;
        }

        void DrawBag()
        {
            var columns=page.Box("row columns",true);
            bagZone=Side(columns,true);
            storeZone=host.Settled?Side(columns,false):null;
            Details(page.Box("details",true));
        }

        VisualElement Side(VisualElement parent,bool bag)
        {
            var stock=bag?host.Bag:host.Store;
            var side=parent.Box(bag?"section bag-side":"section store-side");
            var head=side.Box("row section-head",true);
            head.Text(bag?"Наплічник":host.Visiting?"Ваша скриня":"Комора","subtitle");
            head.Text(stock.Used+" / "+stock.Capacity,"note count");
            var bar=side.Bar(stock.Used>=stock.Capacity?"red":"teal","bar thin");
            bar.Fill(stock.Used/(float)stock.Capacity);
            if(!bag)
            {
                var filters=side.Box("row filters",true);
                for(int i=0;i<shelves.Length;i++)
                {
                    var s=(Shelf)i;
                    Push(filters,shelf==s?"chip on":"chip",()=>shelf=s,shelves[i]);
                }
            }
            if(bag)
            {
                var belt=side.Box("grid gear-row",true);
                foreach(var item in gear)
                {
                    int n=stock[item]-stock.Loose(item);
                    if(n>0) { Slot(belt,item,n,true,"gear"); continue; }
                    var none=belt.Box("slot gear empty",true);
                    none.Icon(kit.Of(item),"slot-icon ghostly");
                    none.tooltip=Labels.Name(item);
                }
                Slot(belt,Item.Coin,stock[Item.Coin],true,"gear money");
            }
            VisualElement grid=bag?side:side.Add(new ScrollView(ScrollViewMode.Vertical){horizontalScrollerVisibility=ScrollerVisibility.Hidden},"scroll");
            grid=grid.Box("grid",true);
            int slots=0;
            for(int i=0;i<(int)Item.Count;i++)
            {
                var item=(Item)i;
                if(!bag && shelf!=Shelf.All && ShelfOf(item)!=shelf) continue;
                for(int left=stock.Loose(item);left>0;)
                {
                    int n=Stock.Tool(item)?1:item==Item.Coin?left:Mathf.Min(left,host.farm.stack);
                    left-=n;
                    Slot(grid,item,n,bag,bag?"goods":"");
                    slots++;
                }
            }
            for(int target=bag?stock.Capacity:Mathf.Max(24,(slots+5)/6*6);slots<target;slots++) grid.Box(bag?"slot goods empty":"slot empty",true);
            if(bag && host.Settled)
            {
                var put=Push(side,"action wide",()=>
                {
                    int moved=0;
                    if(host.Visiting) { Sound(host.Transfer(Me,Item.Count,true,1)?kit.sounds.item:kit.sounds.error); return; }
                    for(int i=0;i<(int)Item.Count;i++)
                        if(!Kept((Item)i) && host.Bag[(Item)i]>0) { int n=Carry((Item)i,true,int.MaxValue); if(n==0) break; moved+=n; }
                    if(moved>0) host.Report("До комори складено: "+moved);
                },host.Visiting?"Скласти здобич до скрині":"Скласти здобич до комори");
                bool any=false;
                for(int i=0;i<(int)Item.Count;i++) any|=!Kept((Item)i) && host.Bag[(Item)i]>0;
                put.SetEnabled(AtChest && any);
            }
            return side;
        }

        void Slot(VisualElement grid,Item item,int count,bool bag,string look="")
        {
            var s=grid.Box("slot "+look+(chosen==item && chosenInBag==bag?" on":"")+(bag && host.InHand==item?" held":""));
            s.Icon(kit.Of(item),"slot-icon");
            if(count>1 || item==Item.Coin) s.Text(count.ToString(),"slot-count");
            s.tooltip=Labels.Name(item);
            if(count==0) return;
            Vector2 from=default;
            bool down=false;
            s.RegisterCallback<PointerEnterEvent>(_=>Sound(kit.sounds.hover,.5f));
            s.RegisterCallback<PointerDownEvent>(e=>
            {
                if(e.button==1) { Carry(item,bag,1); return; }
                if(e.button!=0) return;
                if(e.shiftKey || e.clickCount==2) { Carry(item,bag,count); return; }
                from=e.position;
                down=true;
                s.CapturePointer(e.pointerId);
            });
            s.RegisterCallback<PointerMoveEvent>(e=>
            {
                if(!down) return;
                if(!dragging && (bag || storeZone!=null) && ((Vector2)e.position-from).magnitude>8)
                {
                    dragging=true; dragged=item; dragCount=count; dragFromBag=bag;
                    ghost.style.backgroundImage=kit.Of(item);
                    ghost.Show(true);
                    s.AddToClassList("lifted");
                }
                if(!dragging) return;
                ghost.style.left=e.position.x; ghost.style.top=e.position.y;
                var goal=dragFromBag?storeZone:bagZone;
                goal?.EnableInClassList("target",goal.worldBound.Contains(e.position));
                ghost.EnableInClassList("falls",dragFromBag && !window.worldBound.Contains(e.position));
            });
            s.RegisterCallback<PointerUpEvent>(e=>
            {
                if(!down) return;
                down=false;
                s.ReleasePointer(e.pointerId);
                if(!dragging) { chosen=item; chosenInBag=bag; Sound(kit.sounds.click); return; }
                var zone=dragFromBag?storeZone:bagZone;
                bool onto=zone!=null && zone.worldBound.Contains(e.position), away=dragFromBag && !window.worldBound.Contains(e.position);
                DropDrag();
                if(onto) Carry(dragged,dragFromBag,dragCount);
                else if(away) Throw(dragged,dragCount);
            });
            s.RegisterCallback<PointerCaptureOutEvent>(_=>{ down=false; DropDrag(); });
        }

        void DropDrag()
        {
            if(!dragging) return;
            dragging=false;
            ghost.Show(false);
            drawn=0;
        }

        // Out of the backpack and onto the ground.
        void Throw(Item i,int n)
        {
            if(!host.Drop(Me,i,n)) { Sound(kit.sounds.error); return; }
            Sound(kit.sounds.item);
            if(!host.Visiting) host.Report("Викинуто:  "+Labels.Name(i)+(n>1?" ×"+n:""));
        }

        // What a thing is good for, so that nobody wonders where to put a hundred logs.
        string Uses(Item i)
        {
            var list=new List<string>();
            foreach(var r in host.farm.recipes)
                if(r.first==i && r.a>0 || r.second==i && r.b>0 || r.product==Item.Powder && i==Item.Sulfur) list.Add(r.product==Item.Food?"хліб":Labels.Name(r.product).ToLower());
            foreach(var b in host.farm.build.list)
                if(!b.gift && host.Offers(b) && (b.first==i && b.a>0 || b.second==i && b.b>0)) list.Add(b.name.ToLower());
            return list.Count==0?"":"Йде на:  "+string.Join(", ",list.Distinct());
        }

        void Dress(bool on)
        {
            if(!host.Wear(Me,on)) { Sound(kit.sounds.error); return; }
            Sound(kit.sounds.item);
            host.Report(on?"Броню одягнуто":"Броню знято");
        }

        void Details(VisualElement box)
        {
            var stock=chosenInBag?host.Bag:host.Store;
            if(chosen==Item.Count || stock[chosen]==0)
            {
                box.Text(!host.Settled?"Виберіть річ, щоб узяти її в руки. Ваші речі чекатимуть у цьому світі, коли ви повернетеся.":host.Visiting && !AtChest?"Перегляд доступний звідусіль. Щоб переносити речі, підійдіть до своєї скрині.":host.Visiting?"Перетягніть предмет між наплічником і скринею. Подвійне натискання переносить увесь стос, права кнопка миші лише одну одиницю.":AtChest?"Перетягніть предмет між наплічником і коморою. Подвійне натискання переносить увесь стос, права кнопка миші лише одну одиницю."
                    :"Перегляд доступний звідусіль. Щоб переносити речі, підійдіть до скрині біля комори.","note details-hint");
                return;
            }
            box.Icon(kit.Of(chosen),"icon-xl");
            var text=box.Box("grow",true);
            var acts=box.Box("details-acts",true);
            text.Text(Labels.Name(chosen),"subtitle");
            text.Text(Labels.Note(chosen),"note");
            var uses=Uses(chosen);
            if(uses!="") text.Text(uses,"note uses");
            text.Text(!host.Settled?"У наплічнику "+host.Bag[chosen]:$"У наплічнику {host.Bag[chosen]}, {InStore} {host.Store[chosen]}","note");
            if(chosen==Item.Armour && chosenInBag && host.Hero.ArmourLeft<1) text.Text("Міцність броні "+Mathf.CeilToInt(host.Hero.ArmourLeft*100)+"%","note");
            if(chosenInBag)
            {
                if(chosen==Item.Armour) Push(acts,"action strong",()=>Dress(!host.Armoured),host.Armoured?"Зняти":"Одягнути");
                bool held=host.InHand==chosen;
                Push(acts,"action"+(held?"":" strong"),()=>Take(held?Item.Count:chosen),held?"Прибрати з рук":"Узяти в руки");
            }
            if(chosenInBag)
            {
                int n=host.Bag[chosen];
                Push(acts,"action sell",()=>Throw(chosen,1),n>1?"Викинути ×1":"Викинути");
                if(n>1) Push(acts,"action sell",()=>Throw(chosen,n),"Викинути ×"+n);
            }
            if(!host.Settled) return;
            string verb=!chosenInBag?"До наплічника":host.Visiting?"До скрині":"До комори";
            int all=stock[chosen];
            var one=Push(acts,"action",()=>Carry(chosen,chosenInBag,1),verb+" ×1");
            var many=Push(acts,chosenInBag?"action":"action strong",()=>Carry(chosen,chosenInBag,all),verb+" ×"+all);
            one.SetEnabled(AtChest); many.SetEnabled(AtChest);
            many.Show(all>1);
        }

        // ------------------------------------------------------------ crafting
        int recipe;
        SiteKind Station => player.Near && player.Near.TryGetComponent<WorldSite>(out var s) ? s.kind : SiteKind.Bed;

        void DrawCraft()
        {
            var columns=page.Box("row columns",true);
            var list=columns.Box("section recipe-list",true).Box("grid",true);
            for(int i=0;i<host.farm.recipes.Length;i++)
            {
                int n=i;
                var r=host.farm.recipes[i];
                var b=Push(list,"recipe"+(recipe==i?" on":"")+(host.Store.CanMake(r)?"":" lacking"),()=>recipe=n);
                b.Icon(kit.Of(r.product),"recipe-icon");
                b.Text(r.product==Item.Food?"Хліб":Labels.Name(r.product),"recipe-name");
            }
            var c=host.farm.recipes[recipe];
            bool bread=c.product==Item.Food;
            var info=columns.Box("section recipe-info",true);
            var top=info.Box("row",true);
            top.Icon(kit.Of(c.product),"icon-xxl");
            var words=top.Box("grow",true);
            words.Text((bread?"Хліб":Labels.Name(c.product))+(c.count>1?"  ×"+c.count:""),"title");
            words.Text(Labels.Note(c.product),"note");
            words.Text("Час:  "+host.Eta(c.hours*3600/host.CraftPace),"note");
            info.Text(host.Visiting?"Потрібно зі скрині":"Потрібно з комори","subtitle spaced");
            var needs=info.Box("row needs",true);
            void Need(Item i,int n)
            {
                var e=needs.Box("ingredient"+(host.Store[i]>=n?"":" missing"),true);
                e.Icon(kit.Of(i),"icon-l");
                e.Text(Labels.Name(i),"note dark");
                e.Text(host.Store[i]+" / "+n,"number");
            }
            Need(c.first,c.a);
            if(c.b>0) Need(c.second,c.b);
            if(c.product==Item.Powder) Need(Item.Sulfur,1);
            info.Box("grow",true);
            bool here=Station==(bread?SiteKind.Oven:SiteKind.Bench);
            var status=info.Text("","note status");
            var bar=info.Bar("gold");
            var make=Push(info,"action strong big",()=>
            {
                if(host.Craft(Me,recipe)) host.Report("Виробництво розпочато");
                else { host.Report("Зараз не вдалося почати"); Sound(kit.sounds.error); }
            },"Створити");
            make.SetEnabled(here && !host.Shop.Busy && host.Store.CanMake(c));
            live.Add(()=>
            {
                var shop=host.Shop;
                bar.parent.Show(shop.Busy);
                if(shop.Busy)
                {
                    bar.Fill((float)((host.Seconds-shop.Started)/(shop.Finish-shop.Started)));
                    status.Set(host.Seconds>=shop.Finish?"Звільніть місце "+InStore:"Готується: "+Labels.Name(shop.Current.product)+"  "+host.Eta(shop.Finish-host.Seconds));
                }
                else status.Set(!here?(bread?"Підійдіть до печі, щоб пекти":"Підійдіть до верстата, щоб майструвати"):host.Store.CanMake(c)?"Усе готово до роботи":(host.Visiting?"У скрині":"У коморі")+" бракує матеріалів");
            });
        }

        // ------------------------------------------------------------ family
        int member;
        // A guest hears from the host when something cannot be done, so nothing is promised here.
        void Heard(Relative r,bool ok) { if(!ok) host.Report("Зараз це неможливо"); else host.Report(r.Name+(host.Visiting?": наказ передано":": наказ прийнято")); }
        void DrawFamily()
        {
            var tabsRow=page.Box("row member-tabs",true);
            var kin=host.Household;
            member=Mathf.Clamp(member,0,kin.Length);
            for(int i=0;i<kin.Length;i++)
            {
                int n=i;
                var who=kin[i];
                var b=Push(tabsRow,"member-tab"+(member==i?" on":""),()=>member=n);
                b.Icon(Face(who),"portrait");
                var t=b.Box("grow",true);
                t.Text(who.Name,"name");
                var state=t.Text("","note");
                live.Add(()=>state.Set(host.StateOf(who)));
            }
            var you=Push(tabsRow,"member-tab small"+(member==kin.Length?" on":""),()=>member=kin.Length);
            you.Icon(kit.Of("p_Hero"),"portrait");
            you.Text("Ви","name");
            tabsRow.Box("gap",true);
            if(member==kin.Length) { DrawNature(null); return; }
            Push(tabsRow,nature?"chip":"chip on",()=>nature=false,"Накази");
            Push(tabsRow,nature?"chip on":"chip",()=>nature=true,"Характер");
            var r=kin[member];
            var needs=page.Box("section row needs-row",true);
            void Need(string name,string icon,string tone,Func<float> value)
            {
                var e=needs.Box("need-cell",true);
                e.Icon(kit.Of(icon)??kit.Of(Item.Food),"icon-m");
                var t=e.Box("grow",true);
                t.Text(name,"note dark");
                var bar=t.Bar(tone);
                live.Add(()=>bar.Fill(value()/100));
            }
            Need("Ситість","Food","gold",()=>r.State.Satiety);
            Need("Бадьорість","a_Sleep","teal",()=>r.State.Energy);
            Need("Здоров’я","a_Heart","red",()=>r.State.Health);
            Need("Спілкування","a_Talk","green",()=>r.State.SocialNeed);

            if(nature) { DrawNature(r); return; }
            page.Text("Постійна робота","subtitle spaced");
            var jobs=page.Box("row jobs",true);
            void Job(VisualElement row,Texture2D icon,string name,string key,Func<bool> on,bool can=true)
            {
                var b=Push(row,"job",()=>
                {
                    bool ok=host.Command(Me,r,key);
                    Heard(r,ok);
                    if(!ok) Sound(kit.sounds.error);
                });
                b.Icon(icon,"icon-l");
                b.Text(name,"recipe-name");
                b.SetEnabled(can);
                if(on!=null) live.Add(()=>b.EnableInClassList("on",on()));
            }
            Job(jobs,kit.Of(Item.Wood),"Деревина","Timber",()=>r.job==SiteKind.Timber);
            Job(jobs,kit.Of("a_Berries"),"Ягоди","Berries",()=>r.job==SiteKind.Berries);
            Job(jobs,kit.Of(Item.Stone),"Камінь","Stone",()=>r.job==SiteKind.Stone);
            Job(jobs,kit.Of(Item.Ore),"Руда","Ore",()=>r.job==SiteKind.Ore);
            Job(jobs,kit.Of("a_Snare"),"Сильця","Snare",()=>r.job==SiteKind.Snare);
            Job(jobs,kit.Of(Item.Bow),"Полювання","Hunt",()=>r.job==SiteKind.Hunt,host.Store[Item.Bow]>0 && host.Store[Item.Arrow]>0);
            // Books are given on the other page, here he only goes on with one.
            if(r.Learns!=null) Job(jobs,kit.Of("a_Book"),"Читання","Learn",()=>r.job==SiteKind.Learn);

            page.Text("Зараз","subtitle spaced");
            var now=page.Box("row jobs",true);
            Job(now,kit.Of("a_Follow"),"За мною","Follow",()=>r.Does==Act.Escort);
            Job(now,kit.Of("a_Guard"),"Охорона","Guard",()=>r.Does==Act.Guard);
            Job(now,kit.Of("a_Sleep"),"Відпочинок","Sleep",()=>r.State.ActivityMode==NPCActivityMode.Sleeping);
            Job(now,kit.Of("a_Retreat"),"Додому","Retreat",()=>r.Does==Act.Retreat);
            Job(now,kit.Of("a_Orders"),"До роботи","Resume",null);

            var fields=page.Box("row fields",true);
            var crops=host.FieldsOf(r.Lot);
            if(crops.Length==0) fields.Text("Поля ще немає. Розорайте його в будівництві, тоді родина сіятиме й жатиме","note");
            for(int i=0;i<crops.Length;i++)
            {
                int n=i;
                var plot=crops[i].Plot;
                var f=fields.Box("section field",true);
                f.Icon(plot.Stage is Phase.Ready or Phase.Harvesting?kit.Of(Item.Grain):kit.Of("a_Field"),"icon-l");
                var t=f.Box("grow",true);
                t.Text("Поле "+(i+1),"name");
                var state=t.Text("","note");
                var bar=t.Bar("green");
                live.Add(()=>
                {
                    bool grows=plot.Stage==Phase.Growing;
                    state.Set(Labels.PhaseName(plot.Stage)+(grows?"  "+host.Eta(plot.RipeAt-host.Seconds):""));
                    bar.Fill(grows?1-(float)((plot.RipeAt-host.Seconds)/(host.farm.growHours*3600)):plot.Stage is Phase.Ready or Phase.Harvesting?1:(float)(plot.Labour/plot.Duration));
                });
                bool reap=plot.Stage is Phase.Ready or Phase.Harvesting;
                var go=Push(f,"action",()=>
                {
                    Heard(r,host.Command(Me,r,(reap?"Reap":"Sow")+n));
                },reap?"Жати":"Сіяти");
                go.SetEnabled(plot.CanWork(!reap,host.Store));
            }
        }

        // ------------------------------------------------------------ market
        int amount=1;
        bool warehouse=true;
        void DrawMarket()
        {
            var market=host.Market;
            warehouse&=!host.Visiting;
            var stock=warehouse?host.Store:host.Bag;
            var top=page.Box("row market-top",true);
            top.Icon(kit.Of("p_Mykyta"),"portrait");
            Purse(top);
            var purse=top.Box("grow",true);
            purse.Text($"У купця {market.Cash} монет, ваша навичка торгівлі {market.Skill} із 5","note");
            purse.Text(Business(market),"note");
            if(!host.Visiting)
            {
                Push(top,"chip"+(warehouse?"":" on"),()=>warehouse=false,"Наплічник");
                Push(top,"chip"+(warehouse?" on":""),()=>warehouse=true,"Комора");
            }
            if(host.Quests.Count>0) Push(top,"chip",()=>Show(Panel.Quests),"Доручення "+host.Quests.Count);
            foreach(int n in new[]{1,5,10}) Push(top,"chip small"+(amount==n?" on":""),()=>amount=n,"×"+n);

            var head=page.Box("row trade-head",true);
            head.Text("Товар","note col-name"); head.Text("У вас","note col-n"); head.Text("У лавці","note col-n");
            head.Text("Купити","note col-b"); head.Text("Продати","note col-b");
            var list=page.Add(new ScrollView(ScrollViewMode.Vertical){horizontalScrollerVisibility=ScrollerVisibility.Hidden},"scroll trade");
            var goods=host.marketConfig.goods;
            for(int i=0;i<goods.Length;i++)
            {
                int n=i;
                var item=goods[i].item;
                var row=list.Box("row good",true);
                var name=row.Box("row col-name",true);
                name.Icon(kit.Of(item),"icon-m");
                name.Text(Labels.Name(item),"name");
                row.Text(stock[item].ToString(),stock[item]>0?"number col-n":"number faint col-n");
                var shelf=row.Text(market.Goods[item].ToString(),"number col-n"+(market.Plenty(i)<Scarce?" scarce":""));
                shelf.tooltip=market.Plenty(i)<Scarce?"Микиті цього бракує, за це він платить більше":market.Plenty(i)>1?"У Микити цього вдосталь":"";
                for(int d=0;d<2;d++)
                {
                    bool buy=d==0;
                    int sum=market.Quote(i,buy,amount);
                    var b=Push(row.Box("col-b",true),"action trade-button"+(buy?"":" sell"),()=>Exchange(n,buy,sum),sum>0?sum.ToString():"немає",kit.sounds.click);
                    if(sum>0) b.Icon(kit.Of(Item.Coin),"icon-xs coin");
                    b.SetEnabled(host.AtMarket && sum>0 && (buy?host.Bag[Item.Coin]>=sum:stock[item]>=amount && market.Cash>=sum));
                    b.EnableInClassList("dear",buy && sum>host.Bag[Item.Coin]);
                    b.tooltip="Залишок на день: "+market.Remaining(i,buy);
                }
            }
            page.Text(host.AtMarket?"Ціна вказана за обрану кількість. Монети беруться з наплічника.":"Ціни видно звідусіль. Щоб торгувати, підійдіть до прилавка.","note foot");
        }

        // The money of the player, large and golden, wherever it is spent.
        void Purse(VisualElement parent)
        {
            var box=parent.Box("purse",true);
            box.Icon(kit.Of(Item.Coin),"purse-icon");
            var words=box.Box("",true);
            words.Text("Ваші монети","note purse-note");
            words.Text(host.Bag[Item.Coin].ToString(),"purse-number");
            box.EnableInClassList("fresh",Time.unscaledTime-gainedAt<1);
        }

        const float Scarce=.4f;
        // What he lacks and where his cart is, in his own words.
        string Business(LocalMarket market)
        {
            var goods=host.marketConfig.goods;
            var lacks=Enumerable.Range(0,goods.Length).Where(i=>market.Plenty(i)<Scarce).OrderBy(market.Plenty).ThenByDescending(i=>goods[i].price).Take(3).Select(i=>Labels.Name(goods[i].item).ToLower()).ToArray();
            string cart="Воза до міста шле зранку, якщо поїздка окупиться.";
            if(market.Away) { int m=(int)(market.Trip.back/60+8*60)%(24*60); cart=$"Віз у місті, повернеться о {m/60:00}:{m%60:00}."; }
            return (lacks.Length>0?"Найбільше бракує: "+string.Join(", ",lacks)+".  ":"")+cart;
        }

        void Exchange(int index,bool buy,int total)
        {
            var reason=host.Trade(Me,index,buy,amount,warehouse,host.Market.Revision);
            // The host answers a guest himself.
            if(host.Visiting && reason==null) return;
            Sound(reason==null?kit.sounds.coins:kit.sounds.error);
            host.Report(reason??$"{Labels.Name(host.marketConfig.goods[index].item)} ×{amount}:  {(buy?"−":"+")}{total} монет");
        }

        // ------------------------------------------------------------ menu
        void DrawSettings()
        {
            void Level(string name,Mix mix)
            {
                var row=page.Box("row setting",true);
                row.Text(name,"name setting-name");
                var s=row.Add(new Slider(0,1){focusable=false,value=Loudness.Get(mix)},"slider");
                s.RegisterValueChangedCallback(e=>Loudness.Set(mix,e.newValue));
            }
            page.Text("Гра","subtitle");
            var game=page.Box("row setting",true);
            var kept=game.Text("","note grow");
            live.Add(()=>kept.Set(!host.CanSave?host.SaveProblem??"Збереження вимкнено":host.SaveProblem??
                (host.SavedAt is {} t?$"Збережено о {t:HH:mm}. Далі гра зберігається сама":host.Restored?"Гру відновлено. Далі гра зберігається сама":"Гра зберігається сама")));
            var keep=Push(game,"action",()=>host.Report(host.Save(Me)?"Гру збережено":host.SaveProblem??"Зараз зберегти не можна"),"Зберегти");
            keep.SetEnabled(host.CanSave);
            float asked=-10;
            Button again=null;
            again=Push(game,"action sell",()=>
            {
                if(Time.unscaledTime-asked<4) { host.NewGame(Me); return; }
                asked=Time.unscaledTime;
            },"Нова гра");
            live.Add(()=>again.text=Time.unscaledTime-asked<4?"Почати спочатку?":"Нова гра");
            page.Text("Гучність","subtitle spaced");
            Level("Дії та кроки",Mix.Effects);
            Level("Природа",Mix.Nature);
            Level("Інтерфейс",Mix.Interface);
            page.Text("Керування","subtitle spaced");
            var keys=page.Add(new ScrollView(ScrollViewMode.Vertical){horizontalScrollerVisibility=ScrollerVisibility.Hidden},"scroll").Box("keys",true);
            foreach(var (key,what) in new[]{("WASD","Рух"),("Shift","Біг"),("Пробіл","Стрибок"),("E","Дія поруч"),("Ліва кнопка","Дія предметом"),("Тримати її","Рубати, добувати, бити"),("Тримати й відпустити","Постріл із лука"),("Права кнопка","Поворот камери"),
                ("Коліщатко","Наближення"),("Q  E, коліщатко","Повернути споруду"),("1  2  3","Сокира, лук, їжа"),("F1  F2","Оксана, Остап"),("Q","Узяти чи прибрати з рук"),("Tab","Назви місць"),("I","Запаси, викинути річ"),("T","Темп часу"),("J","Доручення"),("B","Будівництво"),("N","Карта"),("H","Швидке очікування"),("Esc","Закрити")})
            {
                var row=keys.Box("row key-row",true);
                row.Text(key,"key");
                row.Text(what,"note dark");
            }
            Push(page,"action big",()=>Show(Panel.Together),"Спільна гра");
            Push(page,"action strong big",()=>Toggle(Panel.Settings),"Продовжити гру");
        }
    }
}
