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
        VisualElement windowIcon, windowClose;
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
            windowClose=Push(head,"close",()=>Toggle(Shown),"×",kit.sounds.close);
            page=window.Box("page",true);
            shade.Show(false);
            ghost=root.Box("ghost",true);
            ghost.Show(false);
        }

        void Show(Panel p)
        {
            if(p==Panel.Folk && !facing || p==Panel.Venue && counterName==null) p=Panel.None;
            // Nothing else happens before the first question is answered.
            if(host.Choosing && p!=Panel.Together) p=Panel.Begin;
            // Whoever goes back to the choice does not want to be led away by a late answer.
            if(p==Panel.Begin && Link.State==Link.Stage.Joining) Link.Close();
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
            if(p==Panel.Craft) At(Array.Exists(host.farm.recipes,r=>r.station==Station)?Station:Owns(craftAt)?craftAt:SiteKind.Hands);
            if(p==Panel.None) return;
            var tab=Array.Find(tabs,t=>t.panel==p);
            windowIcon.style.backgroundImage=p==Panel.Venue?kit.Of("a_Market"):p==Panel.Folk?kit.Of("a_Talk"):kit.Of(p==Panel.Begin?"a_Map":p==Panel.Study?"a_Orders":p is Panel.Together or Panel.Deal?"a_Talk":tab.icon);
            windowTitle.Set(p switch { Panel.Venue=>Venue?.Name ?? "Заклад", Panel.Folk=>host.FirmOf(facing)?.name ?? host.HomeOf(facing)?.Rule.place ?? "", Panel.Bag=>"Запаси", Panel.Craft=>"Ремесло", Panel.Orders=>"Родина", Panel.Market=>"Крамниця Микити", Panel.Quests=>"Доручення", Panel.Build=>"Будівництво", Panel.Study=>"Наука в писаря", Panel.Together=>"Спільна гра", Panel.Deal=>"Обмін", Panel.Map=>"Карта околиць", Panel.Realm=>"Громада", Panel.Begin=>"Осінь 1648 року. Де ваш дім?", _=>"Меню" });
            windowClose.Show(p!=Panel.Begin);
            window.EnableInClassList("window-small",p is Panel.Settings or Panel.Together);
            window.AddToClassList("folded");
            window.schedule.Execute(()=>window.RemoveFromClassList("folded")).StartingIn(16);
            RefreshPanel();
        }

        void RefreshPanel()
        {
            var sign=new HashCode();
            for(int i=0;i<(int)Item.Count;i++) { sign.Add(host.Store[(Item)i]); sign.Add(host.Bag[(Item)i]); }
            sign.Add(host.InHand); sign.Add(AtChest); sign.Add(host.AtMarket); sign.Add(host.Market.Revision); sign.Add(host.Shop.Busy); sign.Add(host.ShopFor(craftAt).Busy); sign.Add(host.ShopFor(craftAt).Left); sign.Add(host.QuestRevision); sign.Add(host.BuildRevision); sign.Add(host.EstateRevision); sign.Add(host.StudyRevision); sign.Add(Link.Revision);
            if(Shown==Panel.Deal) { var d=host.Dealing; sign.Add(d.revision); sign.Add(d.mine); sign.Add(d.theirs); sign.Add(d.with); }
            sign.Add(host.AtOffice); sign.Add(host.Armoured); sign.Add(Mathf.CeilToInt(host.Hero.ArmourLeft*100)); sign.Add(host.Store.Capacity);
            sign.Add(chosen); sign.Add(chosenInBag); sign.Add(shelf); sign.Add(stall); sign.Add(ownOnly); sign.Add(recipe); sign.Add(amount); sign.Add(member); sign.Add(nature); foreach(var r in host.family) { sign.Add(r.Nature.Memories.Count); sign.Add(r.Learns); }
            foreach(var f in host.Fields) sign.Add(f.Plot.Stage);
            sign.Add(Station); sign.Add(craftAt); sign.Add(host.RungCount); sign.Add(host.AtForge); sign.Add(House.Within); sign.Add(host.StationFor(craftAt)); sign.Add(host.Making?.left ?? 0);
            foreach(var i in Gear.Worn) sign.Add(Mathf.CeilToInt(host.Hero.ToolLeft(i)*25));
            if(Shown==Panel.Folk) sign.Add(FolkSign());
            if(Shown==Panel.Venue) sign.Add(VenueSign());
            if(Shown==Panel.Realm) { sign.Add(RealmSign()); sign.Add(TaxSign()); }
            if(Shown is Panel.Market or Panel.Venue) sign.Add(TaxSign());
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
                    case Panel.Venue: DrawVenue(); break;
                    case Panel.Realm: DrawCountry(); break;
                    case Panel.Settings: DrawSettings(); break;
                    case Panel.Begin: DrawBegin(); break;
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
        static readonly Item[] gear={Item.Axe,Item.SteelAxe,Item.Pick,Item.SteelPick,Item.Sickle,Item.Saw,Item.Bow,Item.Sabre,Item.Musket,Item.Armour,Item.Arrow,Item.Bullet,Item.Powder};
        static Shelf ShelfOf(Item i)=>i switch
        {
            Item.Food or Item.Grain or Item.Seeds or Item.Fish or Item.Crumbs or (>=Item.BigFish and <=Item.Beet)=>Shelf.Food,
            Item.Wood or Item.Stone or Item.Ore or Item.Coal or Item.Hide or Item.Saltpeter or Item.Sulfur or Item.Clay or Item.Oak or Item.Hops or Item.Hemp or Item.Compost=>Shelf.Raw, _=>Shelf.Made
        };
        static bool Kept(Item i)=>HamletServer.Kept(i);
        // At home it is the pantry, on a lot of his own a player has a chest.
        string InStore=>host.HasChest?"у скрині":"у коморі";

        // Moves as many as fit, up to the wanted number.
        int Carry(Item i,bool deposit,int wanted)
        {
            if(!AtChest) { host.Report(host.HasChest?"Підійдіть до своєї скрині":"Для обміну підійдіть до скрині біля комори"); Sound(kit.sounds.error); return 0; }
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
            bagZone=Half(columns,true);
            storeZone=host.Settled?Half(columns,false):null;
            Details(page.Box("details",true));
        }

        VisualElement Half(VisualElement parent,bool bag)
        {
            var stock=bag?host.Bag:host.Store;
            var side=parent.Box(bag?"section bag-side":"section store-side");
            var head=side.Box("row section-head",true);
            head.Text(bag?"Наплічник":host.HasChest?"Ваша скриня":"Комора","subtitle");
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
                    // What he has never had is not missed.
                    if(item is Item.SteelAxe or Item.SteelPick or Item.Sickle or Item.Saw || item==Item.Axe && stock[Item.SteelAxe]>0 || item==Item.Pick && stock[Item.SteelPick]>0) continue;
                    var none=belt.Box("slot gear empty",true);
                    none.Icon(kit.Of(item),"slot-icon ghostly");
                    none.tooltip=Labels.Name(item);
                }
                Slot(belt,Item.Coin,stock[Item.Coin],true,"gear money");
            }
            VisualElement grid=side.Add(new ScrollView(ScrollViewMode.Vertical){horizontalScrollerVisibility=ScrollerVisibility.Hidden},"scroll");
            grid=grid.Box("grid",true);
            int slots=0;
            for(int i=0;i<(int)Item.Count;i++)
            {
                var item=(Item)i;
                if(!bag && shelf!=Shelf.All && ShelfOf(item)!=shelf) continue;
                for(int left=stock.Loose(item);left>0;)
                {
                    int n=Stock.Tool(item)?1:item==Item.Coin?left:Mathf.Min(left,Stock.Sack(item,host.farm.stack));
                    left-=n;
                    Slot(grid,item,n,bag,bag?"goods":"");
                    slots++;
                }
            }
            for(int target=bag?stock.Capacity:Mathf.Max(24,(slots+5)/6*6);slots<target;slots++) grid.Box(bag?"slot goods empty":"slot empty",true);
            if(bag && chosenInBag && host.Bag[chosen]>0 && (Meals.Is(chosen) || chosen==Item.Bandage))
                Push(side,"action wide",()=>Sound(host.Consume(Me,chosen)?kit.sounds.item:kit.sounds.error),chosen==Item.Bandage?"Перев’язати рани":"З’їсти:  "+Labels.Name(chosen).ToLower());
            if(bag && host.Settled)
            {
                var put=Push(side,"action wide",()=>
                {
                    int moved=0;
                    if(host.Visiting) { Sound(host.Transfer(Me,Item.Count,true,1)?kit.sounds.item:kit.sounds.error); return; }
                    for(int i=0;i<(int)Item.Count;i++)
                        if(!Kept((Item)i) && host.Bag[(Item)i]>0) { int n=Carry((Item)i,true,int.MaxValue); if(n==0) break; moved+=n; }
                    if(moved>0) host.Report("До комори складено: "+moved);
                },host.HasChest?"Скласти здобич до скрині":"Скласти здобич до комори");
                if(host.Pending().Count>0 && AtChest)
                {
                    var take=Push(side,"action wide",()=>
                    {
                        int n=host.TakeForBuilding(Me);
                        Sound(n>0?kit.sounds.item:kit.sounds.error);
                        host.Report(n>0?"Узято на будову: "+n:"У скрині немає того, що треба, або наплічник повний");
                    },"Узяти, що треба на будову");
                    take.tooltip="Тільки те, чого бракує розміченим спорудам";
                }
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
            if(bag && look=="gear" && Gear.Heavy(item) && host.Hero.ToolLeft(item)<.995f) Wear(s,item);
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
                if(FarmConfig.CostOf(r).Any(p=>p.item==i)) list.Add(r.product==Item.Food?"хліб":Labels.Name(r.product).ToLower());
            foreach(var b in host.farm.build.list)
            {
                foreach(var s in b.steps) if(Array.Exists(s.cost,p=>p.item==i)) list.Insert(0,s.name.ToLower());
                if(!b.gift && host.Offers(b) && b.Cost.Any(p=>p.item==i)) list.Add(b.name.ToLower());
            }
            var all=list.Distinct().ToArray();
            return all.Length==0?"":"Йде на:  "+string.Join(", ",all.Take(7))+(all.Length>7?" та інше":"");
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
                box.Text(!host.Settled?"Виберіть річ, щоб узяти її в руки. Ваші речі чекатимуть у цьому світі, коли ви повернетеся.":host.HasChest && !AtChest?"Перегляд доступний звідусіль. Щоб переносити речі, підійдіть до своєї скрині.":host.HasChest?"Перетягніть предмет між наплічником і скринею. Подвійне натискання переносить увесь стос, права кнопка миші лише одну одиницю.":AtChest?"Перетягніть предмет між наплічником і коморою. Подвійне натискання переносить увесь стос, права кнопка миші лише одну одиницю."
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
            if(Gear.Heavy(chosen) && chosenInBag) text.Text($"Служитиме ще {Mathf.CeilToInt(host.Hero.ToolLeft(chosen)*100)}%.  Лагодять у кузні","note");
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
            string verb=!chosenInBag?"До наплічника":host.HasChest?"До скрині":"До комори";
            int all=stock[chosen];
            var one=Push(acts,"action",()=>Carry(chosen,chosenInBag,1),verb+" ×1");
            var many=Push(acts,chosenInBag?"action":"action strong",()=>Carry(chosen,chosenInBag,all),verb+" ×"+all);
            one.SetEnabled(AtChest); many.SetEnabled(AtChest);
            many.Show(all>1);
        }

        // ------------------------------------------------------------ crafting
        int recipe;
        // The workshop whose work is shown.
        SiteKind craftAt=SiteKind.Bench;
        static readonly (SiteKind kind,string icon)[] workshops={(SiteKind.Hands,"a_Work"),(SiteKind.Bench,"b_Bench"),(SiteKind.Oven,"b_Oven"),(SiteKind.Forge,"b_Forge"),(SiteKind.Trestle,"b_Trestle"),(SiteKind.Kiln,"b_Kiln"),(SiteKind.Brew,"b_Brew")};
        SiteKind Station => player.Near && player.Near.TryGetComponent<WorldSite>(out var s) ? s.kind : SiteKind.Bed;
        bool Owns(SiteKind kind)=>kind==SiteKind.Hands || Array.Exists(host.sites,s=>s.kind==kind && host.Ours(s.Lot));
        void At(SiteKind kind)
        {
            craftAt=kind;
            if(host.farm.recipes[recipe].station!=kind) recipe=Array.FindIndex(host.farm.recipes,r=>r.station==kind);
        }
        // How much of a tool is left.
        void Wear(VisualElement on,Item tool)
        {
            float left=host.Hero.ToolLeft(tool);
            on.Bar(left<host.farm.tools.warn?"red":left<.45f?"gold":"green","bar wear").Fill(left);
        }

        // Work without a workshop goes on wherever the hero walks, so the window may be closed.
        void ByHand(VisualElement info,Label status,VisualElement bar,Recipe c)
        {
            var row=info.Box("row hand-row",true);
            int most=host.Enough(c);
            foreach(int n in new[]{1,5,HamletServer.MostByHand})
            {
                int k=n;
                var b=Push(row,"action strong big grow",()=>
                {
                    var no=host.MakeByHand(Me,recipe,k);
                    if(no==null) host.Report("Роботу розпочато, можна йти далі");
                    else { host.Report(no); Sound(kit.sounds.error); }
                },k==HamletServer.MostByHand?"Усе":k==1?"Зробити ×"+c.count:"×"+k*c.count);
                b.SetEnabled(most>=(k==5?5:1));
                b.Show(host.Making==null);
            }
            var stop=Push(row,"action big",host.QuitHandwork,"Досить, це остання");
            stop.Show(host.Making!=null);
            stop.SetEnabled(host.Making!=null && host.Making.left>1);
            live.Add(()=>
            {
                var m=host.Making;
                bar.parent.Show(m!=null);
                if(m!=null)
                {
                    bar.Fill((float)((host.Seconds-m.started)/(m.finish-m.started)));
                    status.Set("Робиться:  "+Labels.Name(m.recipe.product)+(m.left>1?", лишилося "+m.left:"")+"  "+host.Eta(m.finish-host.Seconds));
                }
                else status.Set(most>0?$"Матеріалу на {most} р.  •  готове лягає в наплічник":"Бракує матеріалів");
            });
        }

        void DrawCraft()
        {
            var tabsRow=page.Box("row tabs",true);
            foreach(var (kind,icon) in workshops)
            {
                var k=kind;
                var b=Push(tabsRow,"action tab shop-tab"+(craftAt==k?" on":"")+(Owns(k)?"":" absent"),()=>At(k));
                b.Icon(kit.Of(icon),"icon-s");
                b.Text(Labels.Station(k),"");
            }
            bool owned=Owns(craftAt), here=craftAt==SiteKind.Hands || host.StationFor(craftAt);
            var columns=page.Box("row columns",true);
            var left=columns.Box("recipe-side",true);
            var list=left.Box("section recipe-list",true).Box("grid",true);
            int count=host.farm.recipes.Count(r=>r.station==craftAt);
            for(int i=0;i<host.farm.recipes.Length;i++)
            {
                int n=i;
                var r=host.farm.recipes[i];
                if(r.station!=craftAt) continue;
                var b=Push(list,"recipe"+(count>9?" small":"")+(recipe==i?" on":"")+(host.Bag.CanMake(r)?"":" lacking"),()=>recipe=n);
                b.Icon(kit.Of(r.product),"recipe-icon");
                b.Text((r.product==Item.Food?"Хліб":r.first==Item.BigFish?"З великої риби":r.second==Item.Hops?"Хмільне пиво":Labels.Name(r.product))+(r.count>1?" ×"+r.count:""),"recipe-name");
            }
            if(craftAt==SiteKind.Forge) Repairs(left);
            var c=host.farm.recipes[recipe];
            bool bread=c.product==Item.Food;
            int level=host.LevelOf(null,Skill.Crafting);
            bool able=level>=c.level;
            var info=columns.Box("section recipe-info",true);
            var top=info.Box("row",true);
            top.Icon(kit.Of(c.product),"icon-xxl");
            var words=top.Box("grow",true);
            words.Text((bread?"Хліб":Labels.Name(c.product))+(c.count>1?"  ×"+c.count:""),"title");
            words.Text(Labels.Note(c.product),"note");
            bool bare=craftAt==SiteKind.Hands;
            words.Text("Час:  "+host.Eta(c.hours*3600/(bare?host.farm.workPace:host.CraftPace)),"note");
            if(c.level>0) words.Text($"Ремесло рівня {c.level}, у вас {level}",able?"note":"note alert");
            info.Text("Потрібно з наплічника","subtitle spaced");
            var needs=info.Box("row needs",true);
            string missing="";
            bool stored=false;
            foreach(var p in FarmConfig.CostOf(c))
            {
                int got=host.Bag[p.item];
                bool has=got>=p.n;
                var e=needs.Box("ingredient"+(has?"":" missing"),true);
                e.Icon(kit.Of(p.item),"icon-l");
                e.Text(Labels.Name(p.item),"note dark");
                e.Text(got+" / "+p.n,"number");
                if(host.Settled || !host.Visiting) { int kept=host.Store[p.item]; if(kept>0) e.Text(InStore+" "+kept,"note"); stored|=kept>0 && got<p.n*5; }
                if(!has) missing+=(missing==""?"":"\n")+Labels.Name(p.item)+":  "+Labels.From(p.item);
            }
            if(missing!="") info.Text(missing,"note where");
            var uses=Uses(c.product);
            if(uses!="") info.Text(uses,"note uses spaced");
            if(stored)
            {
                var fetch=Push(info,"action",()=>
                {
                    int n=host.TakeForCraft(Me,c,5);
                    Sound(n>0?kit.sounds.item:kit.sounds.error);
                    host.Report(n>0?"Узято матеріалу: "+n:"Наплічник повний");
                },AtChest?"Узяти матеріал на п’ять разів":"Матеріал лежить "+InStore+", підійдіть і візьміть");
                fetch.SetEnabled(AtChest);
            }
            info.Box("grow",true);
            var status=info.Text("","note status");
            var bar=info.Bar("gold");
            if(bare) { ByHand(info,status,bar,c); return; }
            if(!owned)
            {
                status.Set("Такої майстерні у вас ще немає");
                bar.parent.Show(false);
                var plot=Array.Find(host.farm.build.list,x=>x.station && x.kind==craftAt && host.Offers(x));
                if(plot!=null) Push(info,"action strong big",()=>PlanFor(plot.id),"Збудувати:  "+plot.name);
                return;
            }
            var orders=info.Box("row hand-row",true);
            int most=host.Portions(c);
            foreach(int n in new[]{1,5,HamletServer.MostAtOnce})
            {
                int k=n;
                bool all=k==HamletServer.MostAtOnce;
                var make=Push(orders,"action strong big grow",()=>
                {
                    if(host.Craft(Me,recipe,k)) host.Report("Роботу розпочато");
                    else { host.Report("Зараз не вдалося почати"); Sound(kit.sounds.error); }
                },all?"Усе"+(most>1?" ×"+most*c.count:""):k==1?"Створити ×"+c.count:"×"+k*c.count);
                make.SetEnabled(here && able && most>=(k==5?5:1));
                make.Show(!host.ShopFor(craftAt).Busy);
            }
            var quit=Push(orders,"action big",()=>host.QuitCraft(Me,craftAt),"Досить, це остання");
            quit.Show(host.ShopFor(craftAt).Busy);
            quit.SetEnabled(here && host.ShopFor(craftAt).Left>1);
            live.Add(()=>
            {
                var shop=host.ShopFor(craftAt);
                bar.parent.Show(shop.Busy);
                if(shop.Busy)
                {
                    bar.Fill((float)((host.Seconds-shop.Started)/(shop.Finish-shop.Started)));
                    status.Set(host.Seconds>=shop.Finish?"Готово":"Готується: "+Labels.Name(shop.Current.product)+(shop.Left>1?", лишилося "+shop.Left:"")+"  "+host.Eta(shop.Finish-host.Seconds));
                }
                else status.Set(!here?"Підійдіть ближче, щоб працювати:  "+Labels.Station(craftAt).ToLower():!able?"Навички ще замало. Вона росте від будь-якої праці руками":shop.Waiting>0?$"Готове чекає тут: {shop.Waiting}. Звільніть місце в наплічнику":host.Bag.CanMake(c)?"Усе готово до роботи. Готове саме ляже в наплічник":"У наплічнику бракує матеріалів");
            });
        }

        // The own forge makes an old tool new again.
        void Repairs(VisualElement parent)
        {
            var worn=Array.FindAll(Gear.Worn,i=>host.Bag[i]>0);
            if(worn.Length==0) return;
            var box=parent.Box("section repairs",true);
            box.Text("Полагодити інструмент","subtitle");
            foreach(var one in worn)
            {
                var tool=one;
                var row=box.Box("row repair",true);
                row.Icon(kit.Of(tool),"icon-m");
                var body=row.Box("grow",true);
                body.Text($"{Labels.Name(tool)}  •  {Mathf.CeilToInt(host.Hero.ToolLeft(tool)*100)}%","note dark");
                Wear(body,tool);
                var metal=Gear.Metal(tool);
                int n=host.farm.tools.metal;
                var go=Push(row,"action",()=>
                {
                    var no=host.Fix(Me,tool);
                    Sound(no==null?kit.sounds.craft:kit.sounds.error);
                    if(no!=null) host.Report(no);
                },"");
                go.Text("Полагодити","");
                go.Icon(kit.Of(metal),"icon-s");
                go.Text(n.ToString(),host.Bag[metal]>=n?"number":"number alert");
                go.SetEnabled(host.AtForge && host.Dull(tool) && host.Bag[metal]>=n);
            }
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
            Job(jobs,kit.Of(Item.Clay),"Глина","Clay",()=>r.job==SiteKind.Clay);
            Job(jobs,kit.Of("a_Snare"),"Сильця","Snare",()=>r.job==SiteKind.Snare);
            if(host.Owns(SiteKind.Hive)) Job(jobs,kit.Of(Item.Comb),"Пасіка","Hive",()=>r.job==SiteKind.Hive);
            foreach(var k in new[]{SiteKind.Shop,SiteKind.Tavern,SiteKind.School})
                if(host.Owns(k)) { var kind=k; Job(jobs,VenueIcon(kit,k),Labels.Station(k),k.ToString(),()=>r.job==kind); }
            Job(jobs,kit.Of(Item.Bow),"Полювання","Hunt",()=>r.job==SiteKind.Hunt,host.Store[Item.Bow]>0 && host.Store[Item.Arrow]>0);
            if(host.Pending(r.Lot).Count>0 || r.job==SiteKind.Supply) Job(jobs,kit.Of("a_Build"),"Будова","Supply",()=>r.job==SiteKind.Supply);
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
                f.Icon(plot.Stage is Phase.Ready or Phase.Harvesting?kit.Of(plot.Crop):kit.Of("a_Field"),"icon-l");
                var t=f.Box("grow",true);
                t.Text("Поле "+(i+1),"name");
                var state=t.Text("","note");
                var bar=t.Bar("green");
                live.Add(()=>
                {
                    bool grows=plot.Stage==Phase.Growing;
                    state.Set((plot.Stage==Phase.Empty?"":Labels.Name(plot.Crop)+"  •  ")+(plot.Fed?"вгноєно  •  ":"")+Labels.PhaseName(plot.Stage)+(grows?"  "+host.Eta(plot.RipeAt-host.Seconds):""));
                    bar.Fill(grows?1-(float)((plot.RipeAt-host.Seconds)/plot.Grows):plot.Stage is Phase.Ready or Phase.Harvesting?1:(float)(plot.Labour/plot.Duration));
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
        // Fifty goods in one list were too many: they lie on shelves of their own.
        static readonly (string name,Item icon,Func<Item,bool> holds)[] stalls=
        {
            ("Усе",Item.Count,_=>true),
            ("Їжа",Item.Food,i=>i is Item.Food or Item.Fish or Item.BigFish or Item.Crumbs or Item.Beer or Item.Mead || Meals.Is(i)),
            ("Поле й город",Item.Grain,i=>i is Item.Grain or Item.Seeds or Item.Onion or Item.Cabbage or Item.Beet or Item.Hops or Item.Hemp or Item.Compost),
            ("Сировина",Item.Wood,i=>i is Item.Wood or Item.Oak or Item.Stone or Item.Ore or Item.Coal or Item.Clay or Item.Hide or Item.Saltpeter or Item.Sulfur or Item.Comb),
            ("Для будови",Item.Board,i=>i is Item.Board or Item.Brick or Item.Lime or Item.Nails or Item.Glass or Item.Ingot or Item.Steel),
            ("Зброя",Item.Sabre,i=>i is Item.Bow or Item.Arrow or Item.Sabre or Item.Musket or Item.Bullet or Item.Powder or Item.Armour),
            ("Вироби",Item.Pick,null)
        };
        static int StallOf(Item i) { for(int k=1;k<stalls.Length-1;k++) if(stalls[k].holds(i)) return k; return stalls.Length-1; }
        int stall;
        bool ownOnly;
        void DrawMarket()
        {
            var market=host.Market;
            var stock=host.Bag;
            var top=page.Box("row market-top",true);
            top.Icon(kit.Of("p_Mykyta"),"portrait");
            Purse(top);
            var purse=top.Box("grow",true);
            purse.Text($"У купця {market.Cash} монет, ваша навичка торгівлі {market.Skill} із 5","note");
            purse.Text(Business(market),"note");
            if(host.Quests.Count>0) Push(top,"chip",()=>Show(Panel.Quests),"Доручення "+host.Quests.Count);
            foreach(int n in new[]{1,5,10,50}) Push(top,"chip small"+(amount==n?" on":""),()=>amount=n,"×"+n);

            var tabs=page.Box("row stalls",true);
            for(int k=0;k<stalls.Length;k++)
            {
                int at=k;
                if(k>0 && !Array.Exists(host.marketConfig.goods,g=>StallOf(g.item)==at)) continue;
                var tab=Push(tabs,"chip stall"+(stall==k?" on":""),()=>stall=at);
                if(stalls[k].icon!=Item.Count) tab.Icon(kit.Of(stalls[k].icon),"icon-s");
                tab.Text(stalls[k].name,"stall-word");
            }
            Push(tabs,"chip stall own"+(ownOnly?" on":""),()=>ownOnly=!ownOnly,"Що можу продати").tooltip="Лише те, що лежить у вашому наплічнику";

            var head=page.Box("row trade-head",true);
            head.Text("Товар","note col-name"); head.Text("У вас","note col-n"); head.Text("У лавці","note col-n");
            head.Text("Купити","note col-b"); head.Text("Продати","note col-b");
            var list=page.Add(new ScrollView(ScrollViewMode.Vertical){horizontalScrollerVisibility=ScrollerVisibility.Hidden},"scroll trade");
            var goods=host.marketConfig.goods;
            // The same kinds lie together also when everything is shown.
            int last=-1, shown=0;
            foreach(int i in Enumerable.Range(0,goods.Length).OrderBy(i=>StallOf(goods[i].item)))
            {
                int n=i, kind=StallOf(goods[i].item);
                var item=goods[i].item;
                if(stall>0 && kind!=stall || ownOnly && stock[item]==0) continue;
                shown++;
                if(stall==0 && kind!=last) { last=kind; list.Text(stalls[kind].name,"stall-name"); }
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
                    if(buy) sum+=host.TaxOn(sum,host.WellState);
                    var b=Push(row.Box("col-b",true),"action trade-button"+(buy?"":" sell"),()=>Exchange(n,buy,sum),sum>0?sum.ToString():"немає",kit.sounds.click);
                    if(sum>0) b.Icon(kit.Of(Item.Coin),"icon-xs coin");
                    b.SetEnabled(host.AtMarket && sum>0 && (buy?host.Bag[Item.Coin]>=sum:stock[item]>=amount && market.Cash>=sum));
                    b.EnableInClassList("dear",buy && sum>host.Bag[Item.Coin]);
                    b.tooltip="Залишок на день: "+market.Remaining(i,buy);
                }
            }
            if(shown==0) list.Text(ownOnly?"У наплічнику нічого з цієї полиці немає":"Тут порожньо","note");
            page.Text(host.AtMarket?"Ціна вказана за обрану кількість. Товар і монети беруться з наплічника."+TaxNote(host.WellState):"Ціни видно звідусіль. Щоб торгувати, підійдіть до прилавка.","note foot");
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
            var reason=host.Trade(Me,index,buy,amount,host.Market.Revision);
            // The host answers a guest himself.
            if(host.Visiting && reason==null) return;
            Sound(reason==null?kit.sounds.coins:kit.sounds.error);
            host.Report(reason??$"{Labels.Name(host.marketConfig.goods[index].item)} ×{amount}:  {(buy?"−":"+")}{total} монет");
        }

        // ------------------------------------------------------------ menu
        internal static Action Quits=Application.Quit;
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
                ("Коліщатко","Наближення"),("Q  E, коліщатко","Повернути споруду"),("1  2  3  6","Сокира, лук, їжа, кайло"),("7","Сісти на коня, злізти"),("F1  F2","Оксана, Остап"),("Q","Узяти чи прибрати з рук"),("Tab","Назви місць"),("I","Запаси, викинути річ"),("T","Темп часу"),("J","Доручення"),("B","Будівництво"),("M","Карта, навігатор"),("N","Ринок"),("C","Ремесло, робота руками"),("H","Швидке очікування"),("Esc","Закрити")})
            {
                var row=keys.Box("row key-row",true);
                row.Text(key,"key");
                row.Text(what,"note dark");
            }
            Push(page,"action big",()=>Show(Panel.Together),"Спільна гра");
            Push(page,"action strong big",()=>Toggle(Panel.Settings),"Продовжити гру");
            float leaving=-10;
            bool unsaved=false;
            Button quit=null;
            quit=Push(page,"action sell big",()=>
            {
                if(Time.unscaledTime-leaving>=5) { leaving=Time.unscaledTime; unsaved=false; return; }
                // The world is written first. Nobody loses a day because of a full disk without knowing it.
                if(!unsaved && host.CanSave && !host.Save(Me)) { unsaved=true; leaving=Time.unscaledTime; host.Report(host.SaveProblem??"Зараз зберегти не можна"); return; }
                Quits();
            },"Вийти з гри");
            live.Add(()=>quit.text=Time.unscaledTime-leaving>=5?"Вийти з гри":unsaved?"Не збережено. Усе одно вийти?":host.Company.Count>0 && !host.Visiting?"Точно вийти? Друзі теж вийдуть":"Точно вийти?");
        }
    }
}
