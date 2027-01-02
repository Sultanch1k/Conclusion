using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Conclusion.World
{
    // Whose subject somebody is. Older worlds know only the first one. Free represents the Sich lots and the free community.
    // World48J has plots for all five sides.
    public enum Side : byte { Host, Crown, Free, Tsar, Khan }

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
                    new(){id="Oath",name="Присягнути Речі Посполитій",note="Ви станете підданим цієї держави. Посади в таборі закриються, а там це запам’ятають надовго",kind=Favour.Oath,icon="a_Guard",trust=50},
                    new(){id="Move",name="Переїхати на цю землю",note="Дім, люди й речі їдуть із вами на вільну ділянку в Речі Посполитій. Ви станете її підданим",kind=Favour.Move,icon="a_Build",coins=2500,trust=55}
                },
                wants=new[]{new Want(Item.BigFish,3,1,55),new Want(Item.Borscht,16,4,12)},
                talk=new[]{"Війна війною, а люди торгують. Дай Боже, щоб швидше мир.","Пан далеко, а відповідати за все мені.","Замок малий, але брама міцна.","Хто платить мито й не шумить, той нам добрий гість."}},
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
                    new(){id="Trade",name="Урок виживання в дорозі",note="Розкаже, як ночувати в полі й не лишитися без воза. Досвід у виживанні",kind=Favour.Teach,icon="a_Berries",skill=Skill.Survival,xp=15,coins=20,daily=1,trust=30},
                    new(){id="Beet",name="Буряк на посадку",note="Солодкий, темний. Садять по три",gives=Item.Beet,n=3,coins=36,daily=3}
                },
                wants=new[]{new Want(Item.Leather,12,3,29),new Want(Item.Saltpeter,12,3,9),new Want(Item.Cabbage,30,8,6),new Want(Item.Beet,30,8,5),new Want(Item.FriedFish,16,5,8)},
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
                talk=new[]{"Проходьте. У місті шаблі не виймати.","Уночі брами зачинені, але своїх пускаємо.","На валу вітер. Краще вже на торзі стояти.","Служба як служба. Платили б вчасно."}},
            // ------------------------------------------------ the Tsardom of Muscovy: a border fortress. Docs/Research/neighbours-1648.md
            new(){id="Voivode",name="Царський двір",place="Царський двір",side=Side.Tsar,opens=8,closes=20,office=new Office{to="царя",trust=30,goods=new[]{Item.Grain,Item.Food},beasts=true,bands=true},
                services=new Service[]
                {
                    new(){id="Pishchal",name="Пищаль",note="Важча за мушкет, зате стволи тут рівні. З царського дозволу",gives=Item.Musket,coins=150,daily=1,trust=45},
                    new(){id="Zelie",name="Порох із льоху",note="Під розписку в книзі",gives=Item.Powder,n=6,coins=40,daily=3,trust=25},
                    new(){id="Move",name="Переїхати на цю землю",note="Дім, люди й речі їдуть із вами на вільну ділянку під Путивлем. Ви станете підданим царя",kind=Favour.Move,icon="a_Build",coins=2500,trust=55}
                },
                wants=new[]{new Want(Item.Armour,3,1,70),new Want(Item.BigFish,3,1,58),new Want(Item.Borscht,16,4,13)},
                talk=new[]{"Хто йде через кордон із товаром, той нам гість. Хто з вогнем, той ні.","Двір мій нині тут, на межі. Звідси видно і степ, і Дніпро.","Слово, дане цареві, важить більше за золото. Золото теж беремо."}},
            new(){id="Prikaz",name="Приказна ізба",place="Приказна ізба",side=Side.Tsar,opens=8,closes=19,news=true,office=new Office{to="піддячого",letters=true},
                services=new Service[]
                {
                    new(){id="Pass",name="Проїзна грамота",note="Із печаткою. Мита в острозі більше не платитимете",kind=Favour.Citizen,icon="a_Orders",trust=30,coins=110},
                    new(){id="Count",name="Урок лічби",note="Піддячий навчить рахувати товар і гроші. Досвід у торгівлі",kind=Favour.Teach,icon="a_Market",skill=Skill.Trade,xp=9,coins=24,daily=2}
                },
                wants=new[]{new Want(Item.Glass,8,2,15),new Want(Item.Leather,10,2,30)},
                talk=new[]{"Без паперу ніхто не проїде. З папером проїде кожен.","Пишемо до ночі. Свічок завжди бракує.","Ім’я? Звідки? З чим? Так і запишемо."}},
            new(){id="Streltsy",name="Стрільці",place="Стрілецька сторожа",side=Side.Tsar,opens=0,closes=24,office=new Office{to="стрілецького сотника",goods=new[]{Item.Food,Item.Bullet,Item.Leather},bands=true},
                services=new Service[]
                {
                    new(){id="Aim",name="Урок стрільби",note="Упритул не бійся, здалеку не поспішай. Досвід у стрільбі",kind=Favour.Teach,icon="a_Guard",skill=Skill.Shooting,xp=9,coins=26,daily=2},
                    new(){id="Lead",name="Кулі",note="Відлиті взимку, коли не було чого робити",gives=Item.Bullet,n=15,coins=26,daily=3}
                },
                talk=new[]{"Удень на стіні спека, уночі холод. Служба.","Бердиш і ратище, і опора для пищалі. Зручна річ.","Козаки люди гарячі, але слово тримають."}},
            new(){id="Merchant",name="Торговий гість",place="Торгова комора",side=Side.Tsar,opens=7,closes=19,
                services=new Service[]
                {
                    new(){id="Furs",name="В’язка хутра",note="Лисиця й бобер із північних лісів",gives=Item.Hide,n=6,coins=96,daily=2},
                    new(){id="Bar",name="Сталевий брусок",note="З тульських печей",gives=Item.Steel,n=2,coins=92,daily=3},
                    new(){id="Tacks",name="Мішечок цвяхів",note="Кувала вся слобода",gives=Item.Nails,n=20,coins=34,daily=3},
                    new(){id="Wax",name="Віск і свічки",note="Рівні, з доброго воску",gives=Item.Candle,n=8,coins=40,daily=3}
                },
                wants=new[]{new Want(Item.Grain,120,30,4),new Want(Item.Mead,16,4,14),new Want(Item.Beer,16,5,6),new Want(Item.Fish,20,5,5)},
                talk=new[]{"Хліб із вашого краю в нас беруть, не торгуючись.","Дорога довга, товар легкий, а ціна важка.","Приходьте з медом, підете з хутром."}},
            new(){id="Armourer",name="Зброярі острогу",place="Острожна кузня",side=Side.Tsar,opens=7,closes=18,
                services=new Service[]
                {
                    new(){id="Hew",name="Сталеве кайло",note="Під рудню за лісом тільки таке й бере",gives=Item.SteelPick,coins=145,daily=1,trust=25},
                    new(){id="Rivet",name="Підкувати броню",note="Нові заклепки, старі ремені",kind=Favour.Mend,icon="Armour",first=Item.Ingot,a=1,coins=8},
                    new(){id="Mend",name="Полагодити інструмент",note="Поки ви грієтеся, він уже готовий",kind=Favour.Fix,icon="Pick",coins=9}
                },
                wants=new[]{new Want(Item.Ore,24,6,12),new Want(Item.Coal,24,6,7)},
                talk=new[]{"Руда за лісом добра, та везти далеко.","Бердиш кувати не те саме, що сокиру.","Гори, вогнику, не гасни."}},
            // ------------------------------------------------ the Crimean Khanate: the gate of the peninsula
            new(){id="OrBey",name="Ханський двір",place="Ханський двір",side=Side.Khan,opens=8,closes=21,office=new Office{to="хана",trust=30,goods=new[]{Item.Food,Item.Armour},bands=true},
                services=new Service[]
                {
                    new(){id="Kilij",name="Крива шабля",note="Легка, з доброї сталі. З ханських рук її беруть із пошаною",gives=Item.Sabre,coins=88,daily=1,trust=45},
                    new(){id="Mount",name="Кінь із ханської стайні",note="Степовий, витривалий. Іде за голосом",gives=Item.Horse,coins=640,daily=1,trust=35},
                    new(){id="Move",name="Переїхати на цю землю",note="Дім, люди й речі їдуть із вами на вільну ділянку біля Ор-Капи. Ви станете підданим хана",kind=Favour.Move,icon="a_Build",coins=2500,trust=55}
                },
                wants=new[]{new Want(Item.Sabre,4,1,34),new Want(Item.BigFish,3,1,58),new Want(Item.FriedFish,20,5,9)},
                talk=new[]{"Брама ця стоїть, щоб її минали з миром.","Степ бачить усіх. І тих, хто ховається, теж.","Гість посланий Богом. А торг посилає митник."}},
            new(){id="Customs",name="Митниця",place="Митниця",side=Side.Khan,opens=7,closes=19,news=true,office=new Office{to="митника",goods=new[]{Item.Board,Item.Grain,Item.Hide},letters=true},
                services=new Service[]
                {
                    new(){id="Yarlyk",name="Ярлик на торг",note="Із ним мита за брамою більше не беруть",kind=Favour.Citizen,icon="a_Orders",trust=30,coins=110}
                },
                wants=new[]{new Want(Item.Wood,80,20,4),new Want(Item.Board,40,10,7),new Want(Item.Candle,16,4,6)},
                talk=new[]{"Віз солі, віз риби, віз скарг. Так минає день.","У степу дерево дорожче за шкіру.","Рахую швидко, але двічі."}},
            new(){id="Garrison",name="Варта брами",place="Вартовий дім",side=Side.Khan,opens=0,closes=24,office=new Office{to="старшини варти",goods=new[]{Item.Arrow,Item.Food},bands=true},
                services=new Service[]
                {
                    new(){id="Bowman",name="Урок стрільби з лука",note="Вдих, тятива, вітер. Досвід у стрільбі",kind=Favour.Teach,icon="a_Guard",skill=Skill.Shooting,xp=9,coins=24,daily=2},
                    new(){id="Quiver",name="Сагайдак стріл",note="Очерет із лиману, легкий і рівний",gives=Item.Arrow,n=20,coins=50,daily=3},
                    new(){id="Reflex",name="Степовий лук",note="Короткий, склеєний із рогу й дерева",gives=Item.Bow,coins=40,daily=1}
                },
                talk=new[]{"Брама зачиняється з останньою молитвою. Подорожніх пускаємо й тоді.","З вежі видно пил за пів дня їзди.","Тихий день, добрий день."}},
            new(){id="Herdsman",name="Табунники",place="Конюшні",side=Side.Khan,opens=6,closes=19,
                services=new Service[]
                {
                    new(){id="Steed",name="Степовий кінь",note="З табуна, уже обʼїжджений",gives=Item.Horse,coins=620,daily=2},
                    new(){id="Rawhide",name="Сирі шкури",note="Просто з табору, без торгу",gives=Item.Hide,n=4,coins=54,daily=3}
                },
                wants=new[]{new Want(Item.Grain,80,20,4),new Want(Item.Seeds,40,8,2)},
                talk=new[]{"Кінь пам’ятає добре слово довше за людину.","Трава вища за коліно, рік буде ситий.","Не підходь ззаду. Ні до коня, ні до вовка."}},
            new(){id="Bazaar",name="Базар",place="Базар Ор-Капи",side=Side.Khan,opens=7,closes=20,
                services=new Service[]
                {
                    new(){id="Brimstone",name="Сірка",note="Жовта, чиста, з-за моря",gives=Item.Sulfur,n=6,coins=42,daily=3},
                    new(){id="Nitre",name="Селітра",note="Зі старих могил у степу",gives=Item.Saltpeter,n=6,coins=48,daily=3},
                    new(){id="Mutton",name="Солона баранина",note="Сіль тут своя, просто з озер",gives=Item.Food,n=14,coins=42,daily=4},
                    new(){id="Coffee",name="Чашка кави",note="Гірка, як правда, і так само бадьорить",kind=Favour.Brew,icon="a_Berries",coins=9,daily=6},
                    new(){id="Morocco",name="Сап’ян",note="Тонка вичинена шкіра, м’яка й міцна",gives=Item.Leather,n=3,coins=78,daily=2}
                },
                wants=new[]{new Want(Item.Oak,20,5,14),new Want(Item.Glass,10,2,15),new Want(Item.Comb,16,4,8),new Want(Item.Nails,40,10,2)},
                talk=new[]{"Дивися, торкай, питай. Дивитися нічого не коштує.","Сіль біла, а гроші за неї срібні.","Усі дороги з півдня йдуть повз мою ятку."}},
            // ------------------------------------------------ the free men of the Sich and a cloister. They have no toll and no tax
            new(){id="Kosh",name="Двір кошового",place="Двір кошового отамана",side=Side.Free,army=true,opens=7,closes=21,news=true,office=new Office{to="кошового",goods=new[]{Item.Food,Item.Powder,Item.Arrow},beasts=true,bands=true},
                services=new Service[]
                {
                    new(){id="Hop",name="Урок шаблі",note="Козацький бій: крок убік і вниз. Досвід у ближньому бою",kind=Favour.Teach,icon="a_Guard",skill=Skill.Melee,xp=9,coins=22,daily=2},
                    new(){id="Move",name="Переїхати на цю землю",note="Дім, люди й речі їдуть із вами на вільну ділянку біля Січі. Тут не платять податку",kind=Favour.Move,icon="a_Build",coins=2500,trust=55},
                    new(){id="Hemp",name="Конопляне насіння",note="Із нього на Січі в’ють линви. Дають своїм",gives=Item.Hemp,n=3,coins=44,daily=1,trust=20}
                },
                wants=new[]{new Want(Item.Food,40,10,3),new Want(Item.Beer,20,6,6),new Want(Item.BigFish,3,1,50),new Want(Item.Soup,24,6,12),new Want(Item.Hemp,24,6,5)},
                talk=new[]{"Тут ні пана, ні хлопа. Є товариство.","Хто прийшов із миром, тому місце біля казана є.","Кошового обирають, кошового й знімають. Так і живемо."}},
            new(){id="Kurin",name="Товариство куреня",place="Курінь",side=Side.Free,army=true,opens=6,closes=22,
                services=new Service[]
                {
                    new(){id="Catch",name="Улов із плавнів",note="Ще вранці плавало",gives=Item.Fish,n=5,coins=26,daily=4},
                    new(){id="Rods",name="Вудка",note="Ліщина, волосінь із кінського хвоста",gives=Item.Rod,coins=16,daily=2},
                    new(){id="Bones",name="Зіграти в кості",note="Ставка 20 монет. Кому випаде більше, той і забирає",kind=Favour.Dice,icon="a_Market",coins=20,daily=6}
                },
                talk=new[]{"Каша є, риба є, то й горя немає.","Чайки смолимо до весни.","Розкажи, що в світі. А ми тобі, що в плавнях."}},
            new(){id="Forge",name="Січовий коваль",place="Січова кузня",side=Side.Free,army=true,opens=7,closes=18,
                services=new Service[]
                {
                    new(){id="Whet",name="Нагострити інструмент",note="Рубати й добувати на чверть швидше, цього вистачає на 20 хвилин",kind=Favour.Sharpen,icon="Axe",coins=8},
                    new(){id="Repair",name="Полагодити інструмент",note="Тримай міцно, далі я сам",kind=Favour.Fix,icon="Pick",coins=8},
                    new(){id="Patch",name="Полагодити броню",note="Не нова, зате ціла",kind=Favour.Mend,icon="Armour",first=Item.Leather,a=1,coins=8}
                },
                wants=new[]{new Want(Item.Coal,20,5,7),new Want(Item.Ingot,14,3,19)},
                talk=new[]{"Шабля любить воду й вогонь, а козак тільки вогонь.","Гармату перелити? Можна. Було б із чого.","Підкови кінчаються першими."}},
            new(){id="Abbot",name="В ігумена",place="Келія ігумена",side=Side.Free,opens=7,closes=20,news=true,
                services=new Service[]
                {
                    new(){id="Honey",name="Монастирський мед",note="З пасіки під скелею",gives=Item.Mead,n=2,coins=22,daily=3},
                    new(){id="Lore",name="Урок травника",note="Яка трава до рани, яка до сну. Досвід у виживанні",kind=Favour.Teach,icon="a_Berries",skill=Skill.Survival,xp=9,coins=18,daily=2},
                    new(){id="Cabbage",name="Капустяна розсада",note="З монастирського городу. Садять по три",gives=Item.Cabbage,n=3,coins=44,daily=3}
                },
                wants=new[]{new Want(Item.Candle,40,10,7),new Want(Item.Grain,50,12,4),new Want(Item.Lime,30,6,10),new Want(Item.FriedFish,30,8,8),new Want(Item.Cabbage,24,6,6),new Want(Item.Onion,24,6,5)},
                talk=new[]{"Під горою печери старші за саму обитель.","Дзвін чути аж за річкою, коли вітер зі сходу.","Мир тобі, подорожній. Сідай, відпочинь."}},
            new(){id="Hospice",name="Шпиталь",place="Монастирський шпиталь",side=Side.Free,opens=0,closes=24,
                services=new Service[]
                {
                    new(){id="Heal",name="Перев’язати рани",note="Лікують усіх, не питаючи, чий ви",kind=Favour.Cure,icon="a_Berries"},
                    new(){id="Broth",name="Гаряча юшка",note="Проста їжа після дороги",kind=Favour.Supper,icon="Food",coins=6,daily=8}
                },
                wants=new[]{new Want(Item.Bandage,20,5,14),new Want(Item.Soup,16,5,11)},
                talk=new[]{"Тихше, там сплять.","Рана любить чисте полотно й терпіння.","Хто б ти не був, лягай і мовчи."}}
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
        [Tooltip("The same for the places beyond")] public Rect[] havens=Array.Empty<Rect>();
        bool InHaven(Vector2 p) { foreach(var r in havens) if(r.Contains(p)) return true; return false; }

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
        public int Abode=>Visiting?MyHome:HomeLot;
        // The store of this player is a chest, not the old pantry.
        public bool HasChest=>Visiting || HomeLot>=0;
        // What lies in the old yard. It is the same as Store while the host lives there.
        Stock common;

        public bool Begin(string sender,Side side,int lot)
        {
            if(!Choosing || Link.Current || sender!=Owner || lot<-1 || side>Side.Khan) return false;
            if(Market56) { Choosing=false; Hero.Side=side; Lodge(Owner,Link.PlayerName,side); Place(Outside(registry.DoorOf(registry.ByKey(Owner)))); WriteNow(); return true; }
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
                var made=Put(rule,rule.id+"-"+(++built),Footing(rule,place.at,place.turn),place.turn,Seconds,Seconds,b.lot);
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
        public Side SideOf(int lot)=>!land || lot<0?Side.Host:lot<land.lots.Length?land.lots[lot].side:Lands.IsInnRoom(lot)?Visiting?MySide:(Side)(registry?.Keeper(lot)?.side ?? 0):land.At(lot)?.side ?? Side.Host;
        public Side SideOf(Quest q)=>HouseNamed(q.by)?.Rule.side ?? Side.Host;
        // Everybody settles in his own country while it has room.
        public bool Allows(Side side,int lot)
        {
            if(Market56 || !land || (uint)lot>=(uint)land.lots.Length || Taken(lot) || side>Side.Khan) return false;
            if(land.lots[lot].side==side) return true;
            for(int i=0;i<land.lots.Length;i++) if(land.lots[i].side==side && !Taken(i)) return false;
            return true;
        }

        // ------------------------------------------------------------ the town
        public int Weekday=>Days%7;
        public bool Fair=>Array.IndexOf(Border.fairs,Weekday)>=0;
        // The stalls stand on the square now. A guest hears it from the host.
        public bool FairOpen { get; internal set; }
        public bool MetTown { get { foreach(var h in houses) if(h.Rule.side==Side.Crown && ties.regards.ContainsKey(h.Rule.id)) return true; return false; } }
        // Whoever has bought the paper of a country pays no toll there.
        static string Desk(Side s)=>s==Side.Tsar?"Prikaz":s==Side.Khan?"Customs":"Reeve";
        static bool Citizen(Ties t,Side s=Side.Crown)=>t.regards.TryGetValue(Desk(s),out var r) && r.writ;
        public bool IsCitizen=>Citizen(ties);
        public bool HasPaper(Side s)=>Citizen(ties,s);
        static bool Abroad(Side s)=>s is Side.Tsar or Side.Khan;
        // The share a stranger leaves at the gate of the town with every deal.
        // Who belongs to the community that governs Krynychne pays less there.
        float Toll(Fighter f,Ties t,FolkHouse h)=>h.Rule.side==Side.Host && !h.Rule.army?Ruled(f)?-Commune.discount:0:Abroad(h.Rule.side)?f.Side==h.Rule.side || Citizen(t,h.Rule.side)?0:Border.toll*Gate(f.Side,h.Rule.side):h.Rule.side!=Side.Crown || f.Side==Side.Crown || Citizen(t)?0:TollNow*(PactOf(f.Side,Side.Crown)==Pact.War?1:Gate(f.Side,Side.Crown));
        public float Toll(FolkHouse h)=>Toll(Hero,ties,h);
        public float TollNow=>Pick(Decree.Toll,Side.Crown) switch { Free=>0, Heavy=>Border.toll*Border.heavy, _=>Border.toll };
        static bool Tolled(Service s)=>s.kind is not (Favour.Dice or Favour.Writ or Favour.Citizen or Favour.Oath or Favour.Move);
        // The councillor has his part of what the strangers pay.
        void Levy(float coins)
        {
            if(coins<=0 || Array.Find(Duty.list,k=>k.decree==Decree.Toll) is not {} k || Now(k) is not {} d || d.holder=="") return;
            d.till+=coins*Border.share;
        }

        // ------------------------------------------------------------ moving to another country
        // The house, the people and the store go along. What stands on the other fields has to be brought home before.
        internal int HomeOf(Fighter f)=>f==Hero?Here.lot:EstateOf(f.guest)?.Lot ?? Nowhere;
        int FreeLot(Side side)=>land?Array.FindIndex(land.lots,l=>l.side==side && !Taken(Array.IndexOf(land.lots,l))):-1;
        internal string MoveRefuses(Fighter f,Side side)
        {
            int home=HomeOf(f);
            if(home==Nowhere) return "Спершу оселіться десь";
            if(Market56) return "Тут переїжджають через земельну книгу: здайте чи продайте двір і оберіть заїзд в іншій країні";
            if(SideOf(home)==side) return "Ви вже живете на цій землі";
            if(f==Hero?MyRealm!=null:RealmOf(f.Key)!=null) return "Спершу вийдіть зі своєї громади";
            if(FreeLot(side)<0) return "Вільних ділянок тут немає";
            if(Raiding && RaidLot==home) return "Спершу відбийте напад";
            foreach(var b in buildings) if(b.Lot==home && b.Rule!=null && Array.Exists(LandsOf(home),i=>land.lots[i].Holds(b.transform.position))) return "Приберіть споруди з додаткових ділянок";
            foreach(var b in buildings) if(b.Lot==home && b.Improving && home>=0) return "Дочекайтеся кінця перебудови";
            if(home<0 && !Visiting)
            {
                int room=farm.build.estate.chest+StageSlots(StageOf(-1));
                foreach(var b in buildings) if(Barn(b) || b.Lot==-1 && b.Ready && b.House) room+=b.Slots;
                if(Store.Used>room) return $"У новій скрині {room} місць, а речей на {Store.Used}. Спершу продайте зайве";
            }
            return null;
        }
        static bool Barn(Building b)=>b.Lot==-1 && b.Ready && b.Slots>0 && !b.House && !b.Rule.gift;
        internal string Relocate(Fighter f,Ties t,Side side)
        {
            int old=HomeOf(f), lot=FreeLot(side);
            var e=EstateAt(old);
            if(old>=0)
            {
                var d=new SaveData();
                CaptureBuildings(d);
                var plots=CapturePlots();
                var mine=buildings.FindAll(b=>b.Lot==old);
                var open=venues.FindAll(v=>v.At && v.At.Lot==old);
                var places=open.ConvertAll(v=>v.At.name);
                var crafts=Array.FindAll(d.crafts,c=>Array.Exists(sites,s=>s.Lot==old && s.name==c.place));
                foreach(var b in mine) Remove(b);
                Physics.SyncTransforms();
                e.Lot=lot;
                e.Fields=Array.Empty<int>();
                Lands.Lot a=land.lots[old], z=land.lots[lot];
                float turn=Vector2.Dot(a.inward,z.inward)<-.5f?180:0;
                restoring=true;
                foreach(var x in d.buildings)
                {
                    if(x.estate!=old+1) continue;
                    var y=x;
                    var off=Quaternion.Euler(0,turn,0)*(x.at-new Vector3(a.at.x,x.at.y,a.at.y));
                    y.at=new Vector3(z.at.x+off.x,x.at.y,z.at.y+off.z);
                    y.turn=x.turn+turn;
                    y.estate=lot+1;
                    Reraise(y);
                }
                restoring=false;
                OutfitAll();
                Physics.SyncTransforms();
                RestorePlots(Array.FindAll(plots,p=>mine.Exists(b=>b.name==p.id)));
                if(crafts.Length>0) RestoreCrafts(new SaveData{crafts=crafts});
                for(int i=0;i<open.Count;i++) open[i].At=buildings.Find(b=>b.name==places[i]);
                VenueRevision++;
                if(f==Hero) HomeLot=lot;
            }
            else
            {
                // The old yard stays with the people who live there. The hero takes what is in its store.
                int level=HouseLevel(-1)-1;
                outland=Array.Empty<int>();
                var goods=Store;
                HomeLot=lot;
                e=Found(lot,Owner,Link.PlayerName);
                e.Raid.last=Days;
                e.Rungs=yardRungs;
                e.Store.Grow(StageSlots(StageOf(e.Rungs)));
                PlaceChest(lot);
                var rule=Array.Find(farm.build.list,x=>x.id==HouseId);
                if(rule!=null && Room(lot,rule) is {} place) { var made=Put(rule,rule.id+"-"+(++built),Footing(rule,place.at,place.turn),place.turn,Seconds,Seconds,lot,Mathf.Max(0,level)); restoring=true; Open(made); restoring=false; Physics.SyncTransforms(); Furnish(made.House,lot); Outfit(made); }
                // The barns he has built come along, so there is room for everything.
                foreach(var b in buildings.FindAll(Barn))
                {
                    var kind=b.Rule; int step=b.Level;
                    if(Room(lot,kind) is not {} spot) continue;
                    Remove(b);
                    Open(Put(kind,kind.id+"-"+(++built),spot.at,spot.turn,Seconds,Seconds,lot,step));
                    Physics.SyncTransforms();
                }
                Store=e.Store;
                for(var i=(Item)0;i<Item.Count;i++) { int n=goods[i]; while(n>0 && !Store.Fits(i,n)) n--; if(n>0) goods.MoveTo(Store,i,n); }
            }
            var l=land.lots[lot];
            foreach(var r in family)
            {
                if(old<0 || r.Lot!=old) continue;
                r.Lot=lot;
                r.Household=HouseholdOf(lot);
                r.Brain?.Orders.ConditionsChanged();
                if(UnityEngine.AI.NavMesh.SamplePosition(land.Rest(new Vector3(l.gate.x+l.inward.x*4,0,l.gate.y+l.inward.y*4)),out var ground,5,UnityEngine.AI.NavMesh.AllAreas)) r.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(ground.position);
            }
            MoveIn(lot);
            if(f.Side!=side) Swear(f,t,side);
            EstateRevision++; BuildRevision++; KinRevision++;
            SaveSoon();
            return $"Переїзд завершено  •  {l.name}, {Labels.Name(side)}. Дім, люди й речі вже там";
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

