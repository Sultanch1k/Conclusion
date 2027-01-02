using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Conclusion.AI;

namespace Conclusion.World
{
    // Screen layer only. Every change goes through HamletServer requests that can be refused.
    public sealed partial class GameHud : MonoBehaviour
    {
        public HamletServer host;
        public PlayerView player;
        // Loaded here and not referenced by the scene: scene objects are built on a loading thread, and there
        // UI Toolkit's static tables race with the main thread. That left some launches of a build with no HUD.
        public UiKit kit { get; private set; }
        public UIDocument Document { get; private set; }
        public AudioSource source;
        public enum Panel { None, Bag, Craft, Orders, Market, Quests, Build, Settings, Study, Together, Deal, Map, Folk, Begin, Venue, Realm, Desk, Estate }
        public Panel Shown { get; private set; }
        public bool Busy => Shown!=Panel.None;
        const string Me=HamletServer.Owner;
        static readonly (Panel panel,string icon,string name,string key)[] tabs={
            (Panel.Bag,"a_Bag","Запаси","I"),(Panel.Craft,"a_Work","Ремесло","C"),(Panel.Orders,"a_Orders","Накази","O"),
            (Panel.Market,"a_Market","Ринок","N"),(Panel.Quests,"a_Quest","Доручення","J"),(Panel.Build,"a_Build","Будова","B"),(Panel.Map,"a_Map","Карта","M"),(Panel.Realm,"a_Flag","Громада","K"),(Panel.Estate,"a_Book","Земля","L"),(Panel.Settings,"a_Gear","Меню","Esc")};

        VisualElement root, world, chrome, prompt, work, workFill, workIcon, toast, craft, craftFill, craftIcon, clockIcon;
        VisualElement healthFill, hunger, foodFill, aim, aimFill, pain, veil;
        Label veilText;
        Label aimText;
        Label promptText, promptKey, workText, toastText, clock, date, load, goal, craftText, waiting;
        readonly Dictionary<Panel,VisualElement> tabButtons=new();
        readonly List<(Relative who,Label state,VisualElement food,VisualElement rest,VisualElement card)> cards=new();
        readonly List<(Item item,Label count)> stores=new();
        readonly VisualElement[] pace=new VisualElement[3];
        readonly List<Label> tags=new();
        Button handSlot;
        VisualElement handIcon;
        // Things that must be at hand, keys 1 to 7. The last four appear once they are owned.
        static readonly Item[] belt={Item.Axe,Item.Bow,Item.Food,Item.Sabre,Item.Musket,Item.Pick,Item.Horse,Item.Rod};
        readonly Button[] beltSlots=new Button[belt.Length];
        readonly VisualElement[] beltIcons=new VisualElement[belt.Length], beltWear=new VisualElement[belt.Length];
        // The better axe takes the place of the plain one, and so does the pick.
        Item OnBelt(int i)
        {
            if(belt[i]==Item.Food)
            {
                if(Meals.Is(host.InHand)) return host.InHand;
                var dish=Meals.Best(host.Bag,host.Hero.Satiety);
                return dish==Item.Count?Item.Food:dish;
            }
            if(!Gear.Heavy(belt[i])) return belt[i];
            var best=Gear.Best(host.Bag,Gear.Axe(belt[i])?SiteKind.Timber:SiteKind.Stone);
            return best==Item.Count?belt[i]:best;
        }
        VisualElement loadFill, armour, loadBar;
        Label quiver, meals, rounds, coins, gained;
        VisualElement purse;
        int coinsSeen=-1;
        float gainedAt=-10;
        Item lastHeld=Item.Axe;
        int alarms;
        string lastNotice;
        float noticeSeen;
        int workshopRuns;
        bool workshopBusy, ready;

        void Update()
        {
            if(!host || !host.Active || !host.Pantry || host.family[0].State==null || host.IsServer && host.family[0].Brain==null) return;
            if(!ready) Build();
            if(host.Choosing && Shown is not (Panel.Begin or Panel.Together)) Show(Panel.Begin);
            RefreshHud();
            RefreshMenu();
            WatchDeal();
            WatchPlace();
            WatchBook();
            Navigate();
            RideShow();
            WatchWar();
            Sport();
            ListenToFolk();
            ShowTalk();
            if(Busy) RefreshPanel();
            RefreshPlan();
            PointAtPeople();
        }

        internal void Sound(AudioClip clip,float volume=1) { if(clip) source.PlayOneShot(clip,volume*Loudness.Get(Mix.Interface)); }

        Button Push(VisualElement parent,string classes,Action act,string text=null,AudioClip clip=null)
        {
            var b=parent.Add(new Button{focusable=false},classes); Tongue.Put(b,text);
            b.clicked+=()=>{ Sound(clip?clip:kit.sounds.click); act(); };
            b.RegisterCallback<PointerEnterEvent>(_=>Sound(kit.sounds.hover,.6f));
            return b;
        }

        void Build()
        {
            ready=true;
            kit=Resources.Load<UiKit>("UiKit");
            var screen=new GameObject("Screen");
            screen.SetActive(false);
            screen.transform.SetParent(transform,false);
            Document=screen.AddComponent<UIDocument>();
            Document.panelSettings=Instantiate(kit.panel);
            Preferences.Size(Document.panelSettings);
            screen.SetActive(true);
            root=Document.rootVisualElement;
            root.styleSheets.Add(kit.style);
            root.pickingMode=PickingMode.Ignore;
            root.AddToClassList("root");
            world=root.Box("layer",true);
            chrome=root.Box("layer",true);

            pain=root.Box("pain",true);
            pain.SendToBack();
            veil=root.Box("veil",true);
            veilText=veil.Text("Вас несуть додому…","veil-text");
            aim=chrome.Box("aim",true);
            aimFill=aim.Box("aim-ring",true);
            aim.Box("aim-dot",true);
            aimText=aim.Text("","aim-text");
            people=chrome.Box("family",true);
            Cards();

            var nav=chrome.Box("nav",true);
            foreach(var t in tabs)
            {
                var b=Push(nav,"nav-button",()=>Toggle(t.panel),null,kit.sounds.open);
                b.Icon(kit.Of(t.icon),"nav-icon");
                b.Text(t.name,"nav-name");
                tabKeys[t.panel]=b.Text(ActOf(t.panel) is {} act?Preferences.Sign(act):t.key,"key nav-key");
                if(t.panel==Panel.Quests) questBadge=b.Text("","badge");
                if(t.panel==Panel.Estate) { bookBadge=b.Text("","badge"); bookBadge.Show(false); }
                tabButtons[t.panel]=b;
                b.Show(Has(t.panel));
            }

            // What a rest at home and a good dinner give, as long as it lasts.
            var gains=chrome.Box("boons",true);
            fresh=gains.Box("boon",true); fresh.Icon(kit.Of("a_Sleep"),"icon-s"); freshText=fresh.Text("","boon-text");
            full=gains.Box("boon",true); full.Icon(kit.Of(Item.Food),"icon-s"); fullText=full.Text("","boon-text");
            keen=gains.Box("boon",true); keen.Icon(kit.Of(Item.Axe),"icon-s"); keenText=keen.Text("","boon-text");
            var strap=chrome.Box("belt",true);
            for(int i=0;i<belt.Length;i++)
            {
                int at=i;
                var slot=beltSlots[i]=Push(strap,"hand belt-slot",()=>Quick(at));
                beltIcons[i]=slot.Icon(kit.Of(belt[i]),"hand-icon");
                if(Gear.Heavy(belt[i])) beltWear[i]=slot.Bar("","bar belt-wear");
                slot.Text((i+1).ToString(),"key nav-key");
                if(belt[i]==Item.Bow) quiver=slot.Text("","belt-count");
                if(belt[i]==Item.Food) meals=slot.Text("","belt-count");
                if(belt[i]==Item.Musket) { loadFill=slot.Bar("","bar belt-load"); rounds=slot.Text("","belt-count"); }
            }
            // Money has a place of its own beside the things at hand.
            purse=strap.Box("hand belt-slot belt-coin",true);
            purse.Icon(kit.Of(Item.Coin),"hand-icon");
            coins=purse.Text("","belt-count");
            gained=purse.Text("","belt-gain");
            var me=chrome.Box("card hero",true);
            var face=kit.Of("p_"+player.GetComponent<VillagerPose>().visual.outfit.name.Split('_')[0]);
            me.Icon(face?face:kit.Of("p_Hero"),"portrait portrait-big");
            var info=me.Box("grow",true);
            var life=info.Box("row need life",true); life.Icon(kit.Of("a_Heart"),"icon-xs"); healthFill=life.Bar("red"); armour=life.Icon(kit.Of(Item.Armour),"icon-xs");
            hunger=info.Box("row need life",true); hunger.Icon(kit.Of(Item.Food),"icon-xs"); foodFill=hunger.Bar("gold");
            steed=info.Box("row need life",true); steed.Icon(kit.Of(Item.Horse),"icon-xs"); breathFill=steed.Bar("teal");
            var pack=info.Box("row pack",true);
            pack.Icon(kit.Of("a_Bag"),"icon-xs"); loadBar=pack.Bar("teal"); load=pack.Text("","note");
            goal=info.Text("","note goal");
            handSlot=Push(me,"hand",SwapHand);
            handIcon=handSlot.Icon(null,"hand-icon");
            handKey=handSlot.Text("‹Q›","key nav-key");

            var time=chrome.Box("time",true);
            clockIcon=time.Icon(kit.Of("a_Sun"),"icon-m");
            var when=time.Box("when",true);
            clock=when.Text("","clock"); date=when.Text("","note light");
            for(int i=0;i<3;i++)
            {
                int step=i;
                pace[i]=Push(time,"pace",()=>host.SetPace(Me,step));
                pace[i].Add(new PaceMark(i+1));
            }
            waiting=time.Text("","note light wait");

            var side=chrome.Box("side",true);
            craft=side.Box("card craft",true);
            craftIcon=craft.Icon(null,"icon-m");
            var made=craft.Box("grow",true); craftText=made.Text("","note"); craftFill=made.Bar("gold");
            var stock=side.Box("card stores",true);
            foreach(var i in new[]{Item.Food,Item.Grain,Item.Seeds,Item.Wood,Item.Stone})
            {
                var cell=stock.Box("store",true);
                cell.Icon(kit.Of(i),"icon-s");
                stores.Add((i,cell.Text("","number")));
            }

            var centre=chrome.Box("centre",true);
            BuildSport(centre);
            work=centre.Box("work",true);
            workIcon=work.Icon(null,"icon-m");
            var w=work.Box("grow",true); workText=w.Text("","name light-ink"); workFill=w.Bar("gold");
            prompt=Push(centre,"prompt",()=>player.Use());
            promptKey=prompt.Text("‹E›","key"); promptText=prompt.Text("","prompt-text");

            BuildTalk();
            guestNote=chrome.Text("","guest-note");
            chrome.EnableInClassList("guest",host.Visiting);
            BuildMenu();
            BuildPanel();
            BuildFingers();
            toast=root.Box("toast",true);
            toastText=toast.Text("","toast-text");
            veil.BringToFront();
        }

        VisualElement fresh, full, keen;
        Label freshText, fullText, keenText;
        void Boons()
        {
            static string Left(float s)=>$"{(int)s/60}:{(int)s%60:00}";
            var f=host.Hero;
            fresh.Show(f.Fresh>0);
            if(f.Fresh>0) freshText.Set($"+{Mathf.RoundToInt(f.FreshGain*100)}%  {Left(f.Fresh)}");
            full.Show(f.Full>0);
            if(f.Full>0) fullText.Set($"+{Mathf.RoundToInt(host.farm.comfort.fullGain*100)}%  {Left(f.Full)}");
            keen.Show(f.Keen>0);
            if(f.Keen>0) keenText.Set($"+{Mathf.RoundToInt(host.farm.folk.edgeGain*100)}%  {Left(f.Keen)}");
        }

        VisualElement people;
        Relative[] shownKin;
        // One card for each relative of this player. A guest gets them when his family moves in.
        void Cards()
        {
            shownKin=host.Household;
            people.Clear();
            cards.Clear();
            foreach(var r in shownKin)
            {
                var card=Push(people,"card member",()=>OpenMenu(r));
                card.Icon(Face(r),"portrait");
                var body=card.Box("grow",true);
                body.Text(r.Name,"name");
                var state=body.Text("","note");
                var a=body.Box("row need",true); a.Icon(kit.Of(Item.Food),"icon-xs"); var food=a.Bar("gold");
                var b=body.Box("row need",true); b.Icon(kit.Of("a_Sleep"),"icon-xs"); var rest=b.Bar("teal");
                cards.Add((r,state,food,rest,card));
            }
        }
        Texture2D Face(Relative r)=>kit.Of("p_"+r.GetComponent<VillagerPose>().visual.outfit.name);

        // Visitors have fewer windows. A homestead of their own brings its work and its building.
        bool Has(Panel p)=>p==Panel.Estate?host.Market56:!host.Visiting || p is Panel.Bag or Panel.Market or Panel.Map or Panel.Realm or Panel.Quests or Panel.Craft || host.Settled && p==Panel.Build || p==Panel.Orders && host.Household.Length>0;
        int estatesSeen=-1;
        void WatchEstate()
        {
            if(shownKin==host.Household && estatesSeen==host.EstateRevision) return;
            estatesSeen=host.EstateRevision;
            if(shownKin!=host.Household) { CloseMenu(false); Cards(); }
            chrome.EnableInClassList("settled",host.Visiting && host.Settled);
            foreach(var t in tabButtons) t.Value.Show(Has(t.Key));
        }
        // Land is taken once and for good, so the question is asked twice.
        float landAsked=-10;
        public void OfferLand()
        {
            if(Time.unscaledTime-landAsked>5)
            {
                landAsked=Time.unscaledTime;
                Sound(kit.sounds.click);
                host.Report("Натисніть ‹E› ще раз, щоб оселитися. Ця земля стане вашою");
                return;
            }
            landAsked=-10;
            var no=host.Settle(Me);
            Sound(no==null?kit.sounds.craft:kit.sounds.error);
            if(no!=null) host.Report(no);
        }

        // ------------------------------------------------------------ status text
        string Hint(Transform t)
        {
            if(host.IsFallen(t))
            {
                if(host.Nursed==t) return "Припинити допомогу";
                foreach(var c in host.Company) if(c.who==t) return "Допомогти підвестися:  "+c.name;
                return "Допомогти підвестися:  "+(t.TryGetComponent<Relative>(out var hurt)?hurt.Name:"");
            }
            if(t.TryGetComponent<Building>(out var plan) && plan.Waits && (plan.Planned || plan.House))
            {
                foreach(var p in plan.Owed) if(host.Bag[p.item]>0) return "Покласти матеріали:  "+(plan.Planned?plan.Rule.name:plan.Next.name);
                return (plan.Planned?plan.Rule.name:plan.Next.name)+":  ще треба "+HamletServer.Needed(plan);
            }
            if(t.TryGetComponent<RoomDoor>(out var leaf)) return DoorHint(leaf);
            if(t.TryGetComponent<TaxDesk>(out _)) return DeskHint();
            if(t.TryGetComponent<NagPost>(out _)) return NagHint();
            if(t.TryGetComponent<Traveller>(out var met)) return MeetHint(met);
            if(t.TryGetComponent<CaseMark>(out var old)) return CaseHint60(old);
            if(t.TryGetComponent<DyeTable>(out _)) return "Стіл барвника";
            if(t.TryGetComponent<MaceStand>(out _)) return MaceHint(); if(t.TryGetComponent<WonderPost>(out _)) return WonderHint();
            if(t.TryGetComponent<TailorStand>(out _)) return "Кравець і золотар: приміряти";
            if(t.TryGetComponent<Belongings>(out var heap)) return heap.Buried?host.Hero.Dig==heap?"Припинити копати":host.HasPick?"Копати скарб":"Скарб закопано глибоко, потрібне кайло":heap.Hoard?"Забрати скарб:  "+HamletServer.Contents(heap):heap.Free?"Підібрати:  "+HamletServer.Contents(heap):"Забрати свої речі";
            if(t.TryGetComponent<Prey>(out var game)) return game is King?host.Campaign.court==2?host.Campaign.leads?"Викликати короля на двобій":"Король чекає на вашого ватажка":"Говорити з королем":game is Trooper man && host.Ally(man)?"Підняти товариша":game is Bandit?"Обшукати":"Забрати здобич:  "+game.Kind.name;
            foreach(var c in host.Company) if(c.who==t) return "Обмінятися:  "+c.name;
            if(t.TryGetComponent<Neighbour>(out var n)) return n.Asleep?n.called+" спить":$"{n.called}, {n.craft}:  говорити";
            if(!t.TryGetComponent<WorldSite>(out var s)) return t.TryGetComponent<Relative>(out var r) ? "Говорити:  "+r.Name : "";
            if(s==host.Work) return "Зупинити";
            if(s.Product!=Item.Count && s.units==0) return s.kind==SiteKind.Timber?"Пеньок. Дерево виросте згодом":Labels.Resource(s)+":  порожньо, відновиться згодом";
            if(host.Lacks(s) is {} lacks) return lacks;
            if(s.Product!=Item.Count) return Labels.Resource(s)+"  ("+s.units+")";
            return s.kind switch
            {
                SiteKind.Merchant=>"Торгувати", SiteKind.Office=>"Говорити з писарем", SiteKind.Shop or SiteKind.Tavern or SiteKind.School=>Welcome(s), SiteKind.Pantry=>s.Lot>=0?"Відкрити скриню":"Відкрити комору", SiteKind.Bed=>host.Hero.Seat==s?"Підвестися":"Лягти відпочити", SiteKind.Seat=>host.Hero.Seat==s?"Підвестися":host.Dines(s)?"Пообідати за столом":"Сісти відпочити", SiteKind.Bench=>"Майструвати", SiteKind.Oven=>"Пекти хліб", SiteKind.Forge=>"Кувати й лагодити", SiteKind.Kiln=>"Випалювати цеглу, вапно й вугілля", SiteKind.Trestle=>"Розпилювати колоди",
                SiteKind.Field when HamletServer.IsShared(s.Lot) && host.Busy56(s)=>"Сірий прапорець: смуга іншої родини, її жнива її. Шукайте смугу без прапорця",
                SiteKind.Field when HamletServer.IsShared(s.Lot) && s.Plot.Stage==Phase.Empty=>s.Plot.Pick(host.Bag)!=null?"Вільна смуга:  засіяти":"Вільна смуга. Візьміть у скрині насіння: на жито треба 5",
                SiteKind.Field when HamletServer.IsShared(s.Lot) && s.Plot.Stage==Phase.Growing && host.StripOf(s)==HamletServer.StripKind.Mine=>"Ваша смуга, "+Labels.Name(s.Plot.Crop).ToLower()+"  •  достигне за "+host.Eta(s.Plot.RipeAt-host.Seconds)+". Можна йти у справах, вас покличуть",
                SiteKind.Field=>s.Plot.Stage switch
                {
                    Phase.Empty=>"Обрати, що садити", Phase.Sowing=>"Сіяти:  "+Labels.Name(s.Plot.Crop).ToLower(), Phase.Growing=>Labels.Name(s.Plot.Crop)+"  •  достигне за "+host.Eta(s.Plot.RipeAt-host.Seconds), _=>"Зібрати:  "+Labels.Name(s.Plot.Crop).ToLower()
                },
                _=>"Оглянути"
            };
        }

        string Welcome(WorldSite s)
        {
            var v=host.VenueAt(s);
            if(v==null) return Labels.Station(s.kind);
            return v.Name+(host.Ours(s.Lot)?v.Data.till>0?$":  виторг {v.Data.till}":":  господарювати":"  •  "+host.OwnerOf(s.Lot));
        }

        string Goal()
        {
            if(host.Abode>=0 && host.RaidOn(host.Abode))
            {
                float way=host.Gap(host.Hearth(host.Abode).access.position,host.player.transform.position);
                return way<25?"Захистіть свою скриню від розбійників":$"На вашу садибу напали. До неї {Mathf.RoundToInt(way/5)*5} м";
            }
            if(host.Packs.Exists(host.Mine)) return "Поверніться по речі на місце поразки";
            if(host.Hungry) return Meals.Count(host.Bag)>0?"Ви голодні: їжу у руки (3) і клацніть":host.Store[Item.Food]>0?"Ви голодні: візьміть хліб "+InStore:"Ви голодні: спечіть або купіть хліб";
            if(RideGoal() is {} ride) return ride;
            // The story has a card of its own.
            if((!host.Visiting || host.Settled) && TaleGoal()!=null) return "";
            if(host.Visiting && host.ReadyForExam) return "Складіть іспит у писаря Луки";
            if(host.Visiting) foreach(var q in host.Quests) if(q.taken) return QuestGoal(q);
            if(host.Visiting && host.Studying is {} course) return host.Learned<1 && host.Deeds<host.DeedsOf(course)?$"Наука: {Labels.Deed(course)}, {host.Deeds} з {host.DeedsOf(course)}":"Послухайте урок у писаря Луки";
            if(host.Settled) foreach(var b in host.Pending()) return $"Принесіть на будову «{(b.Planned?b.Rule.name:b.Next.name)}»:  {HamletServer.Needed(b,2)}";
            bool crown=host.MySide==Side.Crown && host.town.width>0;
            if(host.Visiting && !host.Settled) return FreeLot()?"Знайдіть вільну ділянку на карті й оселіться":"Збирайте, торгуйте, допомагайте друзям";
            if(host.Visiting) return host.CountOf("Field")==0?"Розорайте поле на своїй землі":host.CountOf("House")==0?"Збудуйте хату на своїй землі":!Owns(SiteKind.Bench)?BenchGoal():host.HasSold?Step() ?? "Ваша садиба росте. Будуйте, сійте, майструйте":"Зберіть щось у лісі й продайте Микиті";
            if(host.HomeLot<0 && host.RaidOn(-1)) return "Захистіть комору від розбійників";
            if(host.ReadyForExam) return "Складіть іспит у писаря Луки";
            foreach(var q in host.Quests) if(q.taken) return QuestGoal(q);
            if(host.Studying is {} science) return host.Learned<1 && host.Deeds<host.DeedsOf(science)?$"Наука: {Labels.Deed(science)}, {host.Deeds} з {host.DeedsOf(science)}":"Послухайте урок у писаря Луки";
            var fields=host.FieldsOf(host.HomeLot);
            if(host.HomeLot<0 && !host.HasSold) return "Продайте деревину купцеві Микиті";
            if(!host.HasGathered) return "Зберіть будь-який ресурс самі";
            if(fields.Length>0 && Array.TrueForAll(fields,f=>f.Plot.Stage==Phase.Empty)) return host.HomeLot<0?"Засійте своє поле":host.Bag[Item.Seeds]==0 && host.Store[Item.Seeds]>0?"Візьміть насіння зі скрині й засійте своє поле":"Засійте своє поле";
            if(crown && !host.MetTown) return "Поговоріть із людьми своєї землі: у них торг і служба";
            if(Array.Exists(fields,f=>f.Plot.Stage is Phase.Ready or Phase.Harvesting)) return "Урожай достиг, час збирати";
            if(!crown && host.folk.Length>0 && !host.MetFolk) return "Завітайте до слободи: там живуть майстри";
            if(!crown && host.folk.Length>0 && !host.MetArmy) return "Поговоріть із військовим писарем: у війська є служба";
            if(host.hunt && !host.HasHunted) return "Візьміть лук у руки й уполюйте козулю чи кабана";
            if(RideLater() is {} later) return later;
            if(host.Hero.Fresh<=0) return "Відпочиньте вдома: праця піде швидше";
            if(host.HomeLot>=0 && !Owns(SiteKind.Bench)) return BenchGoal();
            if(WayGoal() is {} road) return road;
            if(host.MyPath.step>0 && Onward() is {} far) return far;
            if(host.Comfort(host.Abode)<40) return "Обставте хату:  ‹B›, вкладка «У хаті»";
            return Onward() ?? Step() ?? "Садиба живе. Розвивайте господарство";
        }
        // The first workshop. Its boards are sawn by hand.
        string BenchGoal()
        {
            var plan=Array.Find(host.farm.build.list,b=>b.id=="Bench");
            foreach(var p in plan.Cost) if(p.item==Item.Board && host.Store[p.item]+host.Bag[p.item]<p.n) return $"Зробіть дошки руками (‹C›), {host.Store[p.item]+host.Bag[p.item]} з {p.n}, буде верстат";
            return "Поставте верстат на своїй землі (‹B›)";
        }
        // The next thing the homestead grows by.
        string Step()=>host.NextRung is {} r?$"{host.Stages[host.MyStage].name}, далі:  {r.name.ToLower()}  (‹B›)":null;

        bool FreeLot()
        {
            if(host.land) for(int i=0;i<host.land.lots.Length;i++) if(host.Allows(host.MySide,i)) return true;
            return false;
        }

        void RefreshHud()
        {
            WatchEstate();
            int minutes=(int)(host.Seconds/60)+480, hour=minutes/60%24;
            clock.Set($"{hour:00}:{minutes%60:00}");
            date.Set("День "+(minutes/1440+1)+", "+Labels.Weekday(host.Weekday));
            bool night=hour<5 || hour>=21;
            clockIcon.style.backgroundImage=kit.Of(night?"a_Sleep":"a_Sun");
            float[] speeds={host.farm.normal,host.farm.fast,host.farm.faster};
            for(int i=0;i<3;i++) { pace[i].Show(host.Alone); pace[i].EnableInClassList("on",!host.Waiting && !host.Slumbers && host.multiplier==speeds[i]); }
            waiting.Set(host.Slumbers?"Ніч минає":!host.Alone?host.Abed>0?$"Спить {host.Abed} з {host.Playing}":"Час спільний":host.Waiting?"×"+host.farm.wait:"‹H›  чекати");
            foreach(var c in cards)
            {
                c.state.Set(host.StateOf(c.who));
                c.food.Fill(c.who.State.Satiety/100); c.rest.Fill(c.who.State.Energy/100);
                c.food.EnableInClassList("low",c.who.State.Satiety<host.needsConfig.Thresholds.SatietyUrgent);
                c.rest.EnableInClassList("low",c.who.State.Energy<host.needsConfig.Thresholds.EnergyUrgent);
                c.card.EnableInClassList("on",talking==c.who);
            }
            Money();
            Boons();
            loadBar.Fill(host.Bag.Used/(float)host.Bag.Capacity);
            loadBar.EnableInClassList("full",host.Bag.Used>=host.Bag.Capacity);
            load.Set(host.Bag.Used+" / "+host.Bag.Capacity);
            load.EnableInClassList("alert",host.Bag.Used>=host.Bag.Capacity);
            goal.Set(Goal());
            guestNote.Show(host.Visiting);
            if(host.Visiting && Link.Current) guestNote.Set(Link.Current.Whereabouts+"  •  Esc");
            int offers=0;
            foreach(var q in host.Quests) if(!q.taken && q.tier<=host.MostTier) offers++;
            questBadge.Set(offers.ToString());
            questBadge.Show(offers>0);
            var held=host.InHand;
            if(held!=Item.Count) lastHeld=held;
            handIcon.style.backgroundImage=kit.Of(held);
            for(int i=0;i<belt.Length;i++)
            {
                var thing=OnBelt(i);
                beltSlots[i].EnableInClassList("on",held==thing || thing!=Item.Count && host.SaddleArm==thing);
                beltSlots[i].EnableInClassList("none",host.Bag[thing]==0);
                if(i>2) beltSlots[i].Show(host.Bag[thing]>0);
                if(belt[i]==Item.Food) beltIcons[i].style.backgroundImage=kit.Of(thing);
                if(beltWear[i]==null) continue;
                beltIcons[i].style.backgroundImage=kit.Of(thing);
                float left=host.Hero.ToolLeft(thing);
                beltWear[i].parent.Show(host.Bag[thing]>0 && left<.995f);
                beltWear[i].Fill(left);
                beltWear[i].EnableInClassList("low",left<host.farm.tools.warn);
            }
            quiver.Set(host.Bag[Item.Arrow].ToString());
            meals.Set(Meals.Count(host.Bag).ToString());
            rounds.Set(Mathf.Min(host.Bag[Item.Bullet],host.Bag[Item.Powder]).ToString());
            loadFill.Fill(host.Load);
            loadFill.parent.Show(host.Load<1);
            armour.Show(host.Armoured);
            armour.style.opacity=.35f+.65f*host.Hero.ArmourLeft;
            handSlot.EnableInClassList("on",held!=Item.Count);
            foreach(var s in stores) s.count.Set(host.Store[s.item].ToString());

            var shop=host.Shop;
            craft.Show(shop.Busy);
            if(shop.Busy)
            {
                craftIcon.style.backgroundImage=kit.Of(shop.Current.product);
                craftText.Set(host.Seconds>=shop.Finish?"Готово":Labels.Name(shop.Current.product)+"  "+host.Eta(shop.Finish-host.Seconds));
                craftFill.Fill((float)((host.Seconds-shop.Started)/(shop.Finish-shop.Started)));
            }
            else if(host.Making is {} hand)
            {
                craft.Show(true);
                craftIcon.style.backgroundImage=kit.Of(hand.recipe.product);
                craftText.Set(Labels.Name(hand.recipe.product)+(hand.left>1?" ×"+hand.left:"")+"  "+host.Eta(hand.finish-host.Seconds));
                craftFill.Fill((float)((host.Seconds-hand.started)/(hand.finish-hand.started)));
            }
            if(workshopBusy && !shop.Busy) Sound(kit.sounds.done);
            if(!workshopBusy && shop.Busy) Sound(kit.sounds.craft);
            workshopBusy=shop.Busy;

            foreach(var t in tabButtons) t.Value.EnableInClassList("on",Shown==t.Key);
            if(alarms!=host.Alarms) { alarms=host.Alarms; Sound(kit.sounds.alarm); }
            Life();
            work.Show((host.Work || host.Downed || host.Lifting!=null) && !Busy);
            if(host.Work)
            {
                workIcon.style.backgroundImage=host.Work.kind==SiteKind.Berries?kit.Of("a_Berries"):host.Work.Plot==null?kit.Of(host.Work.Product):kit.Of("a_Field");
                workText.Set(host.Doing(host.Work));
                workFill.Fill(host.ProgressOf(host.Work));
            }
            else if(host.Lifting is {} lift)
            {
                workIcon.style.backgroundImage=kit.Of("a_Heart");
                workText.Set("Допомагаєте:  "+lift.name);
                workFill.Fill(lift.share);
            }
            var near=player.Near;
            int free=near?-1:host.Offered;
            var stands=near || host.Lifting!=null?null:host.Here56(); if(stands!=null && Array.Exists(host.Realty?.rights ?? Array.Empty<Right56>(),t=>t.address==stands.id)) stands=null;
            var roof=near?null:Indoors();
            // With the axe in the hand the tree is a matter of the left button.
            var handy=host.Handy(near);
            if(handy==host.Work) handy=null;
            prompt.Show((near || handy || stands!=null || free>=0 || roof!=null) && !Busy && !MenuOpen && !Placing && !host.Drawing && !host.Helpless);
            promptKey.Set(handy?"Ліва кнопка":Preferences.Sign(roof!=null && free<0?KeyAct.Craft:KeyAct.Use));
            if(handy) promptText.Set((handy.kind is SiteKind.Timber or SiteKind.Oak?"Тримайте, щоб рубати:  ":handy.kind==SiteKind.Clay?"Тримайте, щоб копати:  ":"Тримайте, щоб добувати:  ")+Labels.Resource(handy)+"  ("+handy.units+")");
            else if(near) promptText.Set(Hint(near)+Next66(near));
            else if(free>=0) promptText.Set((host.Settled?"Взяти ще ділянку:  ":"Оселитися:  ")+host.land.lots[free].name);
            else if(stands!=null) promptText.Set("Картка місця:  "+stands.name);
            else if(roof!=null) promptText.Set("Майструвати вдома:  "+roof);

            if(host.Notice!=lastNotice || host.NoticeUntil>noticeSeen+.5f)
            {
                lastNotice=host.Notice;
                if(!string.IsNullOrEmpty(host.Notice))
                {
                    toastText.Set(host.Notice);
                    if(host.Notice.StartsWith("+1")) Sound(kit.sounds.item);
                }
            }
            noticeSeen=host.NoticeUntil;
            toast.EnableInClassList("shown",Time.unscaledTime<host.NoticeUntil); toast.EnableInClassList("beneath",Busy);
            Tags();
        }

        // What can be made under this roof, or null.
        string Indoors()
        {
            if(!House.Within) return null;
            var list=host.Indoors();
            if(list.Count==0) return null;
            var text="";
            foreach(var s in list) text+=(text==""?"":", ")+Labels.Station(s.kind).ToLower();
            return text;
        }

        // The purse shines for a moment whenever something comes in or goes out.
        void Money()
        {
            int now=host.Bag[Item.Coin];
            coins.Set(now.ToString());
            if(coinsSeen>=0 && now!=coinsSeen)
            {
                int step=now-coinsSeen+(Time.unscaledTime-gainedAt<1.2f?change:0);
                change=step;
                gainedAt=Time.unscaledTime;
                gained.Set((step>0?"+":"−")+Mathf.Abs(step));
                gained.EnableInClassList("spent",step<0);
            }
            coinsSeen=now;
            bool fresh=Time.unscaledTime-gainedAt<1.8f;
            gained.Show(fresh && change!=0);
            purse.EnableInClassList("fresh",fresh);
        }
        int change;

        float doze;
        VisualElement steed, breathFill;
        void Life()
        {
            healthFill.Fill(host.HealthShare);
            foodFill.Fill(host.Hero.Satiety/100);
            foodFill.EnableInClassList("low",host.Hungry);
            var mounted=host.Hero.Rides?host.Under(host.Hero):null;
            steed.Show(mounted!=null);
            if(mounted!=null) { breathFill.Fill(mounted.breath); breathFill.EnableInClassList("low",mounted.tired); }
            pain.style.opacity=host.Downed?1:Mathf.Clamp01((.45f-host.HealthShare)*1.8f);
            doze=Mathf.MoveTowards(doze,host.Slumbers?.72f:0,Time.unscaledDeltaTime*.8f);
            float dark=Mathf.Max(host.Veil,doze);
            veil.style.opacity=dark;
            veil.Show(dark>0);
            veilText.style.opacity=host.Veil>=1?1:0;
            if(host.Helpless) { if(Busy) Show(Panel.None); CloseMenu(false); }
            if(host.Downed)
            {
                workIcon.style.backgroundImage=kit.Of("a_Heart");
                workText.Set(host.Rescue>0?"Вас піднімають":host.Fainting?"Сили полишають вас":"Чекайте на допомогу");
                workFill.Fill(host.Rescue>0?host.Rescue/host.hunt.reviveSeconds:host.DownFor/host.hunt.aloneSeconds);
            }
            aim.Show(host.Drawing);
            if(!host.Drawing) return;
            var target=host.Sight(out float chance,out float cover);
            float share=host.DrawShare;
            aimFill.style.scale=new Scale(Vector3.one*Mathf.Lerp(1.9f,1,share));
            aimFill.style.opacity=.35f+.65f*share;
            aim.EnableInClassList("on",target && share>=1);
            aimText.Set(target?$"{target.Kind.name}  {Mathf.RoundToInt(chance*100)}%{(cover>0?"  •  за укриттям":"")}":"");
        }

        // ------------------------------------------------------------ names over the world
        bool Project(Vector3 point,out Vector2 at)
        {
            at=default;
            var v=player.view.WorldToViewportPoint(point);
            if(v.z<.2f) return false;
            at=RuntimePanelUtils.CameraTransformWorldToPanel(root.panel,point,player.view);
            return v.x>-.05f && v.x<1.05f && v.y>-.05f && v.y<1.05f;
        }

        readonly List<Neighbour> folkSeen=new();
        readonly List<Vector2> folkTags=new();
        void Tags()
        {
            SignTag();
            int n=0;
            void Put(Vector3 p,string text,string tone)
            {
                if(!Project(p,out var at)) return;
                if(n==tags.Count) tags.Add(world.Text("","tag"));
                var l=tags[n++];
                l.Show(true);
                l.Set(text);
                l.EnableInClassList("tag-place",tone=="place");
                l.EnableInClassList("tag-goal",tone=="goal");
                l.style.left=at.x; l.style.top=at.y;
            }
            if(!Busy)
            {
                RideTags(Put);
                if(host.OwnDoorSign() is {} own67) Put(own67.at,own67.text,"goal");
                foreach(var (who,name,slot) in host.Company) if(who) { bool lies=host.IsFallen(who); Put(who.position+Vector3.up*(lies?1:2.15f),lies?name+"  •  потребує допомоги":host.TitleOf(slot) is {} title?name+"  •  "+title:name,lies?"goal":"place"); if(!lies && host.LegendUnder(who) is {} fame) Put(who.position+Vector3.up*3.1f,fame,"goal"); else if(!lies && host.RelicUnder(name) is {} great && Vector3.Distance(who.position,host.player.transform.position)<25) Put(who.position+Vector3.up*2.5f,great,"goal"); }
                if(!Telling && host.TaleNow is {} told && (!host.Visiting || host.Settled) && host.TaleSpot() is {} goalIn && host.Through(goalIn) is var goalAt && host.player) Put(goalAt+Vector3.up*2.7f,$"▼  {HamletServer.taleParts[told.part].seal}  {Metres(Way67(goalAt))}","goal");
                foreach(var t in host.Tailors) if(Vector3.Distance(t.transform.position,host.player.transform.position)<16) Put(t.transform.position+Vector3.up*2.35f,"Кравець і золотар","place");
                foreach(var t in host.Tables61) if(Vector3.Distance(t.transform.position,host.player.transform.position)<14) Put(t.transform.position+Vector3.up*1.7f,"Стіл барвника","place");
                foreach(var old in host.Marks60) if(old.mark<0 && Vector3.Distance(old.transform.position,host.player.transform.position)<14) Put(old.transform.position+Vector3.up*(old.thing?.65f:1.35f),old.thing?"Річ без імені":"Полиця знахідок",old.thing?"goal":"place");
                foreach(var b in host.Packs) if(host.Mine(b)) Put(b.transform.position+Vector3.up*.95f,"Ваші речі  "+Mathf.RoundToInt(Vector3.Distance(b.transform.position,host.player.transform.position))+" м","goal");
                foreach(var b in host.Packs) if(b.Free && Vector3.Distance(b.transform.position,host.player.transform.position)<7) Put(b.transform.position+Vector3.up*.8f,HamletServer.Contents(b),"place");
                var eye=player.view.transform.position;
                foreach(var r in host.family)
                {
                    if(!r.gameObject.activeSelf) continue;
                    var head=r.transform.position+Vector3.up*2.05f;
                    if(host.IsFallen(r.transform)) { Put(r.transform.position+Vector3.up,r.Name+"  •  потребує допомоги","goal"); continue; }
                    if(talking==r || Vector3.Distance(head,eye)>17 || Physics.Linecast(eye,r.transform.position+Vector3.up*1.6f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) continue;
                    Put(head,r.Name,"");
                }
                // The nearest first. At a full table only as many names as can be read.
                folkSeen.Clear();
                folkTags.Clear();
                foreach(var n1 in host.folk) if(n1 && n1.Seen && !n1.Asleep && Vector3.Distance(n1.transform.position,eye)<15) folkSeen.Add(n1);
                folkSeen.Sort((a,b)=>(a.transform.position-eye).sqrMagnitude.CompareTo((b.transform.position-eye).sqrMagnitude));
                foreach(var n1 in folkSeen)
                {
                    var head=n1.transform.position+Vector3.up*(n1.At && n1.At.act is Doing.Sit or Doing.Dine or Doing.Read?1.65f:2.05f);
                    if(!Project(head,out var spot) || folkTags.Exists(o=>Mathf.Abs(o.x-spot.x)<190 && Mathf.Abs(o.y-spot.y)<30)) continue;
                    if(Physics.Linecast(eye,n1.transform.position+Vector3.up*1.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) continue;
                    folkTags.Add(spot);
                    Put(head,n1.called+", "+(host.TitleOf(n1)?.ToLower()??n1.craft),"");
                }
                foreach(var p in host.wild)
                    if(p is Trooper soldier) TagSoldier(soldier,eye,Put);
                    else if(p is Bandit thief)
                    {
                        if(!p.Alive || !p.gameObject.activeSelf) continue;
                        float off=Vector3.Distance(p.transform.position,host.player.transform.position);
                        string who=thief.chief?"Ватажок":"Розбійник";
                        Put(p.transform.position+Vector3.up*2.1f,thief.Doing==Bandit.Plan.Leave?(thief.Carried>0?"Тікає зі здобиччю":"Тікає"):p.Hits>0?$"{who}  {Mathf.CeilToInt(p.Health)}{(thief.Spirit.Wavers?"  •  вагається":"")}":off<8?who:$"{who}  {Mathf.RoundToInt(off)} м","goal");
                    }
                    else if(p.Alive && p.gameObject.activeSelf && p.Hits>0 && p.Health<p.Kind.health && Vector3.Distance(p.Heart,eye)<24) Put(p.Heart+Vector3.up*.75f,$"{p.Kind.name}  {Mathf.CeilToInt(p.Health)}","");
                if(host.trader && !host.HasSold && Vector3.Distance(host.player.transform.position,host.trader.access.position)>3)
                    Put(host.trader.access.position+Vector3.up*3.1f,"Ринок  "+Mathf.RoundToInt(Vector3.Distance(host.player.transform.position,host.trader.access.position))+" м","goal");
                if(host.land)
                    for(int i=0;i<host.land.lots.Length;i++)
                    {
                        var gate=host.land.Rest(new Vector3(host.land.lots[i].gate.x,0,host.land.lots[i].gate.y));
                        var e=host.EstateAt(i);
                        float to=Vector3.Distance(gate,host.player.transform.position);
                        if(e!=null && host.RaidOn(i) && to<160) { Put(gate+Vector3.up*2.5f,$"Напад  •  {(host.Ours(i)?"ваша садиба":e.Name)}  {Mathf.RoundToInt(to)} м","goal"); continue; }
                        if(to>(host.Market56?15:45)) continue;
                        if(e!=null) Put(gate+Vector3.up*2.5f,host.Ours(i)?"Ваша садиба":"Садиба  •  "+e.Name,"place");
                        else if(host.HolderOf(i) is var whose && host.Taken(i)) Put(gate+Vector3.up*2.5f,host.Ours(whose)?"Ваше поле":"Поле  •  "+(host.EstateAt(whose)?.Name ?? "Хутір"),"place");
                        else if(host.Settled) Put(gate+Vector3.up*2.5f,"Вільна ділянка  •  "+(host.SideOf(i)!=host.SideOf(host.Abode)?"переїзд дозволяє правитель":host.FieldRefuses(host.Abode,i) ?? host.land.lots[i].name),"place");
                        else if(host.Visiting && !host.Settled) Put(gate+Vector3.up*2.5f,host.Allows(host.MySide,i)?"Вільна ділянка  •  "+host.land.lots[i].name:"Земля для підданих:  "+Labels.Name(host.SideOf(i)),host.Allows(host.MySide,i)?"goal":"place");
                    }
                foreach(var b in host.Buildings)
                    if(b.Waits && (b.Planned || b.House) && host.Ours(b.Lot) && Vector3.Distance(b.Closest(host.player.transform.position),host.player.transform.position)<9)
                        Put(b.transform.position+Vector3.up*(b.Planned?1.5f:3.1f),(b.Planned?b.Rule.name:b.Next.name)+"  •  "+(b.Owed.Count==0?"усе на місці":HamletServer.Needed(b)),"place");
                if(Keyboard.current?.tabKey.isPressed==true)
                    foreach(var s in host.sites)
                    {
                        if(s.Lot>=0 && !host.Ours(s.Lot)) continue;
                        float d=Vector3.Distance(s.access.position,host.player.transform.position);
                        if(s.kind is SiteKind.Bed or SiteKind.Seat || s.Product!=Item.Count && s.units<=0 || d>40 || s.kind is SiteKind.Berries or SiteKind.Timber && d>9) continue;
                        Put(s.access.position+Vector3.up*1.35f,s.kind switch
                        {
                            SiteKind.Merchant=>"Купець", SiteKind.Office=>"Писар", SiteKind.Pantry=>s.Lot>=0?"Скриня":"Комора", SiteKind.Oven or SiteKind.Bench or SiteKind.Forge or SiteKind.Kiln or SiteKind.Trestle or SiteKind.Brew=>Labels.Station(s.kind), SiteKind.Shop or SiteKind.Tavern or SiteKind.School=>host.VenueAt(s)?.Name ?? Labels.Station(s.kind),
                            SiteKind.Field=>s==host.Fields[0]?"Поле 1":s==host.Fields[1]?"Поле 2":"Поле", _=>Labels.Resource(s)
                        },"place");
                    }
            }
            Spread66(n);
            for(int i=n;i<tags.Count;i++) tags[i].Show(false);
        }

        // ------------------------------------------------------------ input
        public void Keys(Keyboard k)
        {
            if(Rebind(k)) return;
            if(ready && host.Choosing && Shown==Panel.Together && k.escapeKey.wasPressedThisFrame) Show(Panel.Begin);
            if(!ready || host.Choosing || PlanKeys(k)) return;
            if(TaleKeys(k) || TalkKeys(k)) return;
            if(Typing && !k.escapeKey.wasPressedThisFrame) return;
            if(k.f8Key.wasPressedThisFrame) { Toggle(Panel.Desk); return; }
            if(Preferences.Down(k,KeyAct.Bag)) Toggle(Panel.Bag);
            if(Preferences.Down(k,KeyAct.Map)) Toggle(Panel.Map);
            if(Preferences.Down(k,KeyAct.Market)) Toggle(Panel.Market);
            if(Preferences.Down(k,KeyAct.Realm)) Toggle(Panel.Realm);
            if(host.Market56 && Preferences.Down(k,KeyAct.Estate)) Toggle(Panel.Estate);
            if(Preferences.Down(k,KeyAct.Craft)) Toggle(Panel.Craft);
            // The rest is the household of the host.
            if(host.Settled)
            {
                if(Preferences.Down(k,KeyAct.Build)) Toggle(Panel.Build);
            }
            if(Preferences.Down(k,KeyAct.Quests)) Toggle(Panel.Quests);
            var kin=host.Household;
            if(kin.Length>0 && Preferences.Down(k,KeyAct.Orders)) Toggle(Panel.Orders);
            if(kin.Length>0 && k.f1Key.wasPressedThisFrame) OpenMenu(kin[0]);
            if(kin.Length>1 && k.f2Key.wasPressedThisFrame) OpenMenu(kin[1]);
            WarKeys(k);
            HandKey66(k);
            if(k.rKey.wasPressedThisFrame) { if(host.InHand==Item.Rod) host.Chum(Me); else if(!Busy && !Placing && host.Pass66()) { otherAsk=0; Sound(kit.sounds.click); } }
            if(k.digit1Key.wasPressedThisFrame) Quick(0);
            if(k.digit2Key.wasPressedThisFrame) Quick(1);
            if(k.digit3Key.wasPressedThisFrame) Quick(2);
            if(k.digit4Key.wasPressedThisFrame) Quick(3);
            if(k.digit5Key.wasPressedThisFrame) Quick(4);
            if(k.digit6Key.wasPressedThisFrame) Quick(5);
            if(k.digit7Key.wasPressedThisFrame) Quick(6);
            if(k.digit8Key.wasPressedThisFrame) Quick(7);
            if(!k.escapeKey.wasPressedThisFrame) return;
            if(wearBox!=null) { CloseAttire(); return; } if(dyeBox!=null) { CloseDyes(); return; } if(caseBox!=null) { CloseCase(); return; } if(deskBox!=null) { CloseDesk(); return; }
            if(MenuOpen) CloseMenu();
            else Toggle(Busy?Shown:host.Visiting?Panel.Together:Panel.Settings);
        }

        // Puts the thing away, or takes the last one out again.
        void SwapHand()
        {
            if(host.InHand!=Item.Count) Take(Item.Count);
            else if(host.Bag[lastHeld]>0) Take(lastHeld);
            else host.Report("Виберіть предмет у наплічнику");
        }
        // One key, one thing. The same key again frees the hands.
        void Quick(int slot)
        {
            var i=OnBelt(slot);
            if(host.TakeInSaddle(i)) { Sound(kit.sounds.item); host.Report(i==Item.Bow?"Лук у руках: тримайте кнопку миші й відпустіть":"Шабля напоготові: з галопу удар сильніший"); return; }
            if(host.InHand==i) Take(Item.Count);
            else if(host.Bag[i]>0) Take(i);
            else { Sound(kit.sounds.error); host.Report("Немає в наплічнику:  "+Labels.Name(i)); }
        }
        void Take(Item i)
        {
            bool rode=host.InHand==Item.Horse;
            if(!host.Equip(Me,i)) { Sound(kit.sounds.error); return; }
            Sound(kit.sounds.item);
            host.Report(i==Item.Horse?"Ви в сідлі  •  7 злізти, 4 шабля, 2 лук":rode && i==Item.Count?"Ви злізли з коня":i==Item.Count?"Руки вільні":"У руках:  "+Labels.Name(i));
        }

        // True when the thing has a screen of its own.
        public bool Open(Transform t)
        {
            if(!t || !ready) return false;
            if(host.IsPlayer(t)) { OpenDeal(t); return true; }
            if(t.TryGetComponent<Relative>(out var r)) { OpenMenu(r); return true; }
            if(t.TryGetComponent<Neighbour>(out var n)) { OpenFolk(n); return true; }
            if(t.TryGetComponent<RoomDoor>(out var door)) { OpenDoor56(door); return true; }
            if(t.TryGetComponent<TaxDesk>(out _)) { OpenDesk56(); return true; }
            if(t.TryGetComponent<NagPost>(out _)) { TakeNag(); return true; }
            if(t.TryGetComponent<CaseMark>(out var old)) { OpenMark60(old); return true; }
            if(t.TryGetComponent<DyeTable>(out _)) { OpenDyes(); return true; }
            if(t.TryGetComponent<TailorStand>(out _)) { OpenAttire(); return true; }
            if(t.TryGetComponent<MaceStand>(out _)) { UseMace(); return true; } if(t.TryGetComponent<WonderPost>(out _)) { UseWonder(); return true; }
            if(t.TryGetComponent<Traveller>(out var met)) { Sound(host.Stabling(Me,HorseAct.Meet,-1,met.party+(met.stray?100:0))?kit.sounds.done:kit.sounds.click); return true; }
            if(!t.TryGetComponent<WorldSite>(out var s)) return false;
            if(s.Plot!=null) return OpenField(s);
            var p=s.kind switch
            {
                SiteKind.Merchant=>Panel.Market, SiteKind.Office=>Panel.Study, SiteKind.Pantry=>Panel.Bag, SiteKind.Shop or SiteKind.Tavern or SiteKind.School=>Panel.Venue, _ when s.Shop!=null=>Panel.Craft, _=>Panel.None
            };
            if(p==Panel.None) return false;
            if(p==Panel.Venue) { OpenVenue(s); Sound(kit.sounds.open); return true; }
            if(p==Panel.Study) { OpenStudy(); Sound(kit.sounds.open); return true; }
            Show(p);
            Sound(kit.sounds.open);
            return true;
        }

        public void Toggle(Panel p)
        {
            bool open=Shown!=p;
            Show(open?p:Panel.None);
            Sound(open?kit.sounds.open:kit.sounds.close);
        }
    }
}
