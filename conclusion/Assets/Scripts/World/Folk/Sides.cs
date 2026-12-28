using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Conclusion.World
{
    // Whose subject somebody is. Older worlds know only the first one. Nobody is born under the third: it is the banner of a free community in a campaign.
    public enum Side : byte { Host, Crown, Free }

    // What a new world begins with: the country, and the lot of the host or -1 for the ready homestead.
    public sealed class Beginning { public Side side; public int lot=-1; }

    // Ours [ПРОПОЗИЦІЯ]: a small private town over the river. What the sources say is in Docs/Research/commonwealth-1648.md, every number is a [ТЕСТ].
    [Serializable] public sealed class SideRules
    {
        [Header("The toll of the town for strangers")] [Tooltip("The share of every deal")] public float toll=.15f;
        [Tooltip("A decree can make it so many times more")] public float heavy=2;
        [Tooltip("What the councillor has from it")] public float share=.2f;
        [Header("Market days")] [Tooltip("Monday is 0")] public int[] fairs={1,5};
        [Tooltip("On such a day the town pays and takes so many times more")] public float dear=1.2f, more=1.5f;
        [Header("The road over the bridge")] [Tooltip("The chance that a household of the town gets something itself. On a guarded road it always does")] public float supply=.35f;
        [Header("An oath to the other side")] [Tooltip("What the leaders he has left think of him then")] public float breach=30;
        [Header("The first homestead of a host who does not take the ready one")] public Gift[] gifts=
        {
            new(){item=Item.Food,n=14}, new(){item=Item.Wood,n=16}, new(){item=Item.Seeds,n=10}, new(){item=Item.Board,n=6}, new(){item=Item.Bow,n=1}, new(){item=Item.Arrow,n=20}
        };

        public Homefolk[] homes=
        {
            new(){id="Castle",name="В урядника",place="Замок",side=Side.Crown,opens=8,closes=21,office=new Office{to="урядника",trust=35,goods=new[]{Item.Food,Item.Powder},beasts=true,bands=true},
                services=new Service[]
                {
                    new(){id="Letter",name="Захисний лист",note="Лист із печаткою пана. Розбійники вдвічі рідше йдуть до вашого двору",kind=Favour.Writ,icon="a_Orders",trust=60},
                    new(){id="Oath",name="Присягнути Речі Посполитій",note="Ви станете підданим цієї держави. Посади в таборі закриються, а там це запам’ятають надовго",kind=Favour.Oath,icon="a_Guard",trust=50}
                },
                talk=new[]{"Поки перемир’я тримається, люди торгують. Дай Боже, щоб довго.","Пан далеко, а відповідати за все мені.","Замок малий, але брама міцна.","Хто платить мито й не шумить, той нам добрий гість."}},
            new(){id="Reeve",name="У війта",place="Ратуша",side=Side.Crown,opens=8,closes=19,news=true,office=new Office{to="війта",letters=true},
                services=new Service[]
                {
                    new(){id="Citizen",name="Міське право",note="Вас впишуть до міської книги. Мита в містечку більше не платитимете",kind=Favour.Citizen,icon="a_Orders",trust=45,coins=90}
                },
                wants=new[]{new Want(Item.Wood,60,16,3),new Want(Item.Board,24,6,6),new Want(Item.Brick,80,20,6),new Want(Item.Lime,30,8,9)},
                talk=new[]{"У вівторок і суботу торг. Тоді містечко не впізнати.","Кожному своє право, і кожне записане в книгу.","Мито йде на міст, на вал і на сторожу.","Воду й драбини тримаємо напоготові. Дерево горить швидко."}},
            new(){id="Stores",name="У шафаря",place="Замкова комора",side=Side.Crown,opens=7,closes=20,
                office=new Office{to="шафаря",goods=new[]{Item.Food,Item.Grain,Item.Board,Item.Leather,Item.Stone,Item.Ingot,Item.Arrow},beasts=true},
                services=new Service[]
                {
                    new(){id="Planks",name="Розпиляти дерево",note="Панський тартак робить це рівніше й швидше, ніж пилка вдома",gives=Item.Board,n=6,first=Item.Wood,a=8,coins=10,daily=3},
                    new(){id="Powder",name="Порох із замку",note="Відміряє сам і записує кожну мірку",gives=Item.Powder,n=5,coins=36,daily=3,trust=30},
                    new(){id="Arrows",name="В’язка стріл",note="Зі старих замкових запасів",gives=Item.Arrow,n=15,coins=48,daily=2,trust=30}
                },
                wants=new[]{new Want(Item.Grain,60,16,3),new Want(Item.Hide,10,3,24),new Want(Item.Stone,40,10,5),new Want(Item.Oak,20,5,13),new Want(Item.Nails,60,12,2)},
                talk=new[]{"Що записано, те є. Чого не записано, того й не було.","Вал осипається щороку. Каменю ніколи не досить.","Гайдуки їдять за двох, а просять за трьох.","Ключ від комори сплю з ним під подушкою."}},
            new(){id="Stall",name="Крамарі",place="Крамна комора",side=Side.Crown,opens=7,closes=19,
                services=new Service[]
                {
                    new(){id="Basket",name="Кошик харчів",note="Хліб, сир і в’ялена риба",gives=Item.Food,n=8,coins=28,daily=4},
                    new(){id="Seed",name="Насіння з ярмарку",note="Привезене здалеку, чисте",gives=Item.Seeds,n=10,coins=19,daily=3},
                    new(){id="Bow",name="Лук",note="Прийшов із товаром з Поділля",gives=Item.Bow,coins=36,daily=1},
                    new(){id="Glass",name="Віконне скло",note="З гути, перекладене соломою. Без нього кам’яниці не буде",gives=Item.Glass,n=2,coins=34,daily=3},
                    new(){id="Trade",name="Урок виживання в дорозі",note="Розкаже, як ночувати в полі й не лишитися без воза. Досвід у виживанні",kind=Favour.Teach,icon="a_Berries",skill=Skill.Survival,xp=15,coins=20,daily=1,trust=30}
                },
                wants=new[]{new Want(Item.Leather,12,3,29),new Want(Item.Saltpeter,12,3,9)},
                talk=new[]{"Добрий товар сам себе хвалить, але я допоможу.","На торг їдуть аж із-за трьох річок.","Мито платять усі чужі. Я теж колись платив.","Шкіру беремо завжди. Чоботи зношуються й у мирний час."}},
            new(){id="Gunsmith",name="Зброярі",place="Зброярня",side=Side.Crown,opens=7,closes=18,
                services=new Service[]
                {
                    new(){id="Shot",name="Відлити кулі",note="Удвічі більше, ніж удома з того самого заліза",gives=Item.Bullet,n=20,first=Item.Ingot,a=1,coins=6,daily=4},
                    new(){id="Mend",name="Полагодити броню",note="Знову ціла, як нова",kind=Favour.Mend,icon="Armour",first=Item.Leather,a=1,coins=10},
                    new(){id="Edge",name="Нагострити сокиру",note="Рубати й добувати на чверть швидше, цього вистачає на 20 хвилин",kind=Favour.Sharpen,icon="Axe",coins=8},
                    new(){id="Fix",name="Полагодити інструмент",note="Береться за те, що ось-ось зламається",kind=Favour.Fix,icon="Pick",coins=10},
                    new(){id="Sabre",name="Шабля",note="З вашого заліза, його робота",gives=Item.Sabre,first=Item.Ingot,a=2,coins=50,daily=1,trust=45,uses=Item.Coal},
                    new(){id="Musket",name="Мушкет",note="Із печаткою майстра на стволі",gives=Item.Musket,coins=165,daily=1,trust=40,uses=Item.Ingot}
                },
                wants=new[]{new Want(Item.Ingot,12,3,18),new Want(Item.Coal,16,5,6),new Want(Item.Ore,10,3,11),new Want(Item.Steel,8,2,52)},
                talk=new[]{"Ствол має бути рівний, як слово честі.","Замок у мушкеті примхливіший за коня.","Учень уже сам гартує. Я лише бурчу поруч.","Кулі ллю щодня, а сплю спокійно, коли їх не купують."}},
            // They come for the market days only, and each of them brings his own goods.
            new(){id="Potter",name="Гончарі",place="Ятка гончаря",side=Side.Crown,opens=5,closes=20,
                services=new Service[]
                {
                    new(){id="Bricks",name="Обміняти глину на цеглу",note="Його цегла вже випалена, лишається довезти додому",gives=Item.Brick,n=8,first=Item.Clay,a=8,coins=16,daily=4},
                    new(){id="Lime",name="Обміняти камінь на вапно",note="Випалює в тій самій печі, що й горщики",gives=Item.Lime,n=5,first=Item.Stone,a=6,coins=14,daily=3},
                    new(){id="Clay",name="Кіш глини",note="Жирна, без камінців, просто з кручі",gives=Item.Clay,n=12,coins=34,daily=3},
                    new(){id="Hands",name="Урок гончаря",note="Покаже, як руками відчувати глину. Досвід у ремеслі",kind=Favour.Teach,icon="a_Work",skill=Skill.Crafting,xp=15,coins=20,daily=1,trust=30}
                },
                wants=new[]{new Want(Item.Wood,30,8,3),new Want(Item.Coal,16,5,6)},
                talk=new[]{"Горщик мовчить, поки цілий.","Глину треба слухати, а не бити.","До Мостища везу сорок, а довожу тридцять вісім.","Добра цегла дзвенить, як дзвін."}},
            new(){id="Beekeeper",name="Пасічники",place="Ятка пасічника",side=Side.Crown,opens=5,closes=20,
                services=new Service[]
                {
                    new(){id="Mead",name="Глечик питного меду",note="Торішній, з липового меду",gives=Item.Mead,n=2,coins=24,daily=4},
                    new(){id="Comb",name="Стільники",note="Запечатані, просто з вулика",gives=Item.Comb,n=4,coins=32,daily=4},
                    new(){id="Candles",name="Воскові свічки",note="Горять рівно й не коптять. Школі без них узимку ніяк",gives=Item.Candle,n=8,coins=42,daily=3},
                    new(){id="Tea",name="Медова настоянка",note="Знімає втому краще за годину сну",kind=Favour.Brew,icon="a_Berries",coins=8,daily=5}
                },
                wants=new[]{new Want(Item.Board,12,3,6),new Want(Item.Oak,10,3,12)},
                talk=new[]{"Бджола не питає, чия квітка. А мед питають, чий.","Бджоли люблять тихих людей.","Липа цвіла пізно, зате щедро.","Віск беруть на церкву, мед на весілля."}},
            new(){id="Weaver",name="Ткалі",place="Ятка ткалі",side=Side.Crown,opens=5,closes=20,
                services=new Service[]
                {
                    new(){id="Quilt",name="Стьобаний каптан зі шкірою",note="Кілька шарів полотна, зверху обшиті вашою шкірою. Береже в бою",gives=Item.Armour,first=Item.Leather,a=3,coins=44,daily=1},
                    new(){id="Darn",name="Залатати броню",note="Міцна нитка тримає краще за ремінь",kind=Favour.Mend,icon="Armour",coins=20,daily=3},
                    new(){id="Tan",name="Обміняти шкуру на вичинену",note="Вичинена шкура вже готова, вашу ткаля забере додому",gives=Item.Leather,first=Item.Hide,a=1,coins=3,daily=6},
                    new(){id="Flax",name="Насіння з домішкою льону",note="Дешевше, ніж у крамарів, зате перебирати самим",gives=Item.Seeds,n=14,coins=24,daily=2}
                },
                wants=new[]{new Want(Item.Hide,8,2,24)},
                talk=new[]{"Полотно білять роса й сонце, а не вода.","Кожен узор щось каже, тільки питають рідко.","За зиму наткала сорок ліктів. За день продам.","Нитка рветься там, де поспішають."}},
            new(){id="Carter",name="Чумаки",place="Чумацький віз",side=Side.Crown,opens=5,closes=20,news=true,
                services=new Service[]
                {
                    new(){id="Fish",name="В’ялена риба з лиману",note="Солона, у дорозі не псується",gives=Item.Food,n=12,coins=38,daily=4},
                    new(){id="Sulfur",name="Сірка з півдня",note="Для пороху. Вдома її довго шукати",gives=Item.Sulfur,n=5,coins=38,daily=3},
                    new(){id="Saw",name="Пилка",note="Привезена здалеку, зуб до зуба",gives=Item.Saw,coins=52,daily=1},
                    new(){id="Sickle",name="Серп",note="Легкий, жнива йдуть швидше",gives=Item.Sickle,coins=30,daily=2},
                    new(){id="SteelAxe",name="Сталева сокира",note="Бере навіть старий дуб",gives=Item.SteelAxe,coins=150,daily=1,trust=35}
                },
                wants=new[]{new Want(Item.Grain,40,10,3),new Want(Item.Beer,12,4,5),new Want(Item.Nails,30,8,2)},
                talk=new[]{"Воли знають дорогу краще за мене.","До лиману три тижні, якщо дощ не застане.","У степу зорі такі, що хоч рахуй.","Хто їде гуртом, той довозить сіль."}},
            new(){id="Haiduks",name="Гайдуки",place="Замкова сторожа",side=Side.Crown,opens=0,closes=24,
                services=new Service[]
                {
                    new(){id="Blade",name="Урок шаблі",note="Покажуть, як тримати удар і куди ступати. Досвід у ближньому бою",kind=Favour.Teach,icon="Sabre",skill=Skill.Melee,xp=15,coins=20,daily=1,trust=30}
                },
                talk=new[]{"Проходьте. У місті шаблі не виймати.","Уночі брами зачинені, але своїх пускаємо.","На валу вітер. Краще вже на торзі стояти.","Служба як служба. Платили б вчасно."}}
        };
    }

    // Two countries in one land, and where the host of a world lives. The same rules for the hero, for a guest and on a dedicated server.
    public sealed partial class HamletServer
    {
        public const string Bridge="bridge", Free="free", Usual="usual", Heavy="heavy";
        // Nobody who plays leads the people of the old yard while the host lives on a lot.
        internal const string Commons="yard";
        SideRules Border=>farm.sides;
        public Side MySide=>Hero.Side;
        [Header("The town over the river")] [Tooltip("Newcomers of that side arrive here")] public Transform square;
        [Tooltip("Nobody is hunted there")] public Rect town;

        // ------------------------------------------------------------ the beginning
        // Tests, tours and servers begin at once.
        internal static bool Asks { get=>asks ??= !Application.isBatchMode && Array.IndexOf(Environment.GetCommandLineArgs(),"-server")<0; set=>asks=value; }
        static bool? asks;
        // Taken by the next world that starts without a file.
        internal static Beginning Chosen;
        // A new world waits until its host has chosen the country and the place. Nothing is saved before that.
        public bool Choosing { get; private set; }
        // Where the host lives. -1 is the old yard.
        public int HomeLot { get; private set; }=-1;
        // The home of the player at this computer. -1 is the old yard, or a guest without land.
        public int Abode=>Visiting?MyLot:HomeLot;
        // The store of this player is a chest, not the old pantry.
        public bool HasChest=>Visiting || HomeLot>=0;
        // What lies in the old yard. It is the same as Store while the host lives there.
        Stock common;

        public bool Begin(string sender,Side side,int lot)
        {
            if(!Choosing || Link.Current || sender!=Owner || lot<-1 || side>Side.Crown) return false;
            if(lot<0?side!=Side.Host:!land || lot>=land.lots.Length || land.lots[lot].side!=side) return false;
            if(lot<0) { Choosing=false; WriteNow(); return true; }
            // Everything is made anew, so that no trace of the other beginning is left.
            Chosen=new Beginning{side=side,lot=lot};
            leaving=true;
            SceneManager.LoadScene(gameObject.scene.name);
            return true;
        }
        // The host gets what every settler gets, a house and a field, because he has no neighbours to ask yet.
        void Arrive(Beginning b)
        {
            Hero.Side=b.side;
            if(b.lot<0 || !land || b.lot>=land.lots.Length) return;
            HomeLot=b.lot;
            var e=Found(b.lot,Owner,Link.PlayerName);
            Store=e.Store;
            e.Raid.last=Days;
            PlaceChest(b.lot);
            foreach(var g in Border.gifts) e.Store.Add(g.item,g.n);
            Building Raise(string id)
            {
                var rule=Array.Find(farm.build.list,x=>x.id==id);
                if(rule==null || !rule.look || Room(b.lot,rule) is not {} place) return null;
                var made=Put(rule,rule.id+"-"+(++built),place.at,place.turn,Seconds,Seconds,b.lot);
                Open(made);
                Physics.SyncTransforms();
                return made;
            }
            if(Raise("House") is {House:{} home}) Furnish(home,b.lot);
            Raise("Field");
            var gate=land.lots[b.lot];
            var way=new Vector3(gate.inward.x,0,gate.inward.y);
            Place(land.Rest(new Vector3(gate.gate.x,0,gate.gate.y)+way*3));
            player.transform.rotation=way==Vector3.zero?Quaternion.identity:Quaternion.LookRotation(way);
            if(player.TryGetComponent<PlayerView>(out var view)) view.yaw=player.transform.eulerAngles.y;
        }

        // ------------------------------------------------------------ whose land
        public Side SideOf(int lot)=>land && (uint)lot<(uint)land.lots.Length?land.lots[lot].side:Side.Host;
        public Side SideOf(Quest q)=>HouseNamed(q.by)?.Rule.side ?? Side.Host;
        // Everybody settles in his own country while it has room.
        public bool Allows(Side side,int lot)
        {
            if(!land || (uint)lot>=(uint)land.lots.Length || EstateAt(lot)!=null || side>Side.Crown) return false;
            if(land.lots[lot].side==side) return true;
            for(int i=0;i<land.lots.Length;i++) if(land.lots[i].side==side && EstateAt(i)==null) return false;
            return true;
        }

        // ------------------------------------------------------------ the town
        public int Weekday=>Days%7;
        public bool Fair=>Array.IndexOf(Border.fairs,Weekday)>=0;
        // The stalls stand on the square now. A guest hears it from the host.
        public bool FairOpen { get; internal set; }
        public bool MetTown { get { foreach(var h in houses) if(h.Rule.side==Side.Crown && ties.regards.ContainsKey(h.Rule.id)) return true; return false; } }
        static bool Citizen(Ties t)=>t.regards.TryGetValue("Reeve",out var r) && r.writ;
        public bool IsCitizen=>Citizen(ties);
        // The share a stranger leaves at the gate of the town with every deal.
        // Who belongs to the community that governs Krynychne pays less there.
        float Toll(Fighter f,Ties t,FolkHouse h)=>h.Rule.side==Side.Host && !h.Rule.army?Ruled(f)?-Commune.discount:0:h.Rule.side!=Side.Crown || f.Side==Side.Crown || Citizen(t)?0:TollNow;
        public float Toll(FolkHouse h)=>Toll(Hero,ties,h);
        public float TollNow=>Pick(Decree.Toll,Side.Crown) switch { Free=>0, Heavy=>Border.toll*Border.heavy, _=>Border.toll };
        static bool Tolled(Service s)=>s.kind is not (Favour.Dice or Favour.Writ or Favour.Citizen or Favour.Oath);
        // The councillor has his part of what the strangers pay.
        void Levy(float coins)
        {
            if(coins<=0 || Array.Find(Duty.list,k=>k.decree==Decree.Toll) is not {} k || Now(k) is not {} d || d.holder=="") return;
            d.till+=coins*Border.share;
        }

        // The oath to the other side. Ranks and letters of the old one are over, its leaders do not forget it.
        void Swear(Fighter f,Ties t,Side side)
        {
            var old=f.Side;
            foreach(var x in ranks) if(SideOf(Named(x.id))==old) x.pleas=Array.FindAll(x.pleas,p=>p.who!=f.Key);
            if(Held(f) is {} d && SideOf(Named(d.id))==old) Resign(f,Named(d.id),out _);
            foreach(var h in houses)
            {
                if(h.Rule.side!=old || !Leads(h)) continue;
                var r=RegardOf(t,h.Rule.id);
                Warm(r,-Border.breach);
                if(Array.Exists(h.Rule.services,s=>s.kind==Favour.Writ)) r.writ=false;
                t.offers.Remove(h.Rule.id);
            }
            f.Side=side;
            FolkRevision++;
            Proclaim(f.Key,$"{CallName(f)}  •  присягає: {Labels.Name(side)}");
        }
    }
}
