using System;
using UnityEngine;

namespace Conclusion.World
{
    public enum HorseClass : byte { Work, Saddle, Noble }
    public enum HorseAct : byte { Buy, Register, Licence, Heal, Shoe, Tack, Stall, Redeem, Sell, Free, First, Trim, Feed, Nail, Patch, Bind, Letter, Quit, Race, Try, Offer, Take, Tune, Number, Name, Bid, Tale, Nag, Relic, Home, Pack, Deal, Meet, Case, Dye, Attire, Mace, Wonder }

    // A line is a fixed name of this world. Nobody breeds new ones.
    [Serializable] public sealed class HorseLine
    {
        public string id="", name="", tie="", trait="", access="";
        [Tooltip("The name of a horse that is one in the world")] public string horse="";
        public bool Legend=>horse!="";
        public Color cloth;
        public HorseClass rank;
        public Side side;
        [Tooltip("Coins")] public int price;
        // The owner's eight classes of 1 January 2027. The licence and the service still go by the old three ranks above.
        [Tooltip("1 to 8")] public int tier=1;
        [Tooltip("Sold at every station, not only at home")] public bool common;
        [Tooltip("Only from the royal stable")] public bool royal;
        [Tooltip("Kilometres an hour at a gallop, metres a second it gains every second, metres of gallop it has in it")] public float kmh=35, gain=5, breath=950;
        // So many times faster than a man who runs.
        public float speed=>kmh/3.6f/Foot; public const float Foot=6.4f;
        [Tooltip("Degrees it turns, 1 as usual. The part of a wound it takes less. How little it is afraid, 0 to 1. Its health, 1 as usual")] public float turn=1, calm, nerve=.5f, grit=1;
        [Tooltip("Slots in full bags. Grain a day, water for a day of road")] public int load=6, eats; public float drinks=1;
        [Tooltip("Where such horses come from, and the blood")] public string from="", blood="";
        public Color coat=Color.white;
        public float size=1;
    }
    // The idea and the prices are the owner's, 31 December. Every other number here is a [ТЕСТ].
    [Serializable] public sealed class HorseRules
    {
        public HorseLine[] lines=
        {
            new(){id="Village",name="Селянська",tie="Села",rank=HorseClass.Work,tier=1,common=true,price=150,kmh=35,gain=4.5f,breath=950,turn=1,calm=0,nerve=.5f,grit=1,load=8,eats=0,drinks=.8f,trait="пасеться сама, зерна не просить",access="кожен",coat=new(.54f,.32f,.19f),size=.93f,from="Села всіх країв",blood="місцевий, без записів"},
            new(){id="Town",name="Міщанська",tie="Міста",rank=HorseClass.Work,tier=2,common=true,price=600,kmh=41,gain=6,breath=1200,turn=1.25f,calm=0,nerve=.55f,grit=1,load=8,eats=1,drinks=.9f,trait="спритна у вузьких вулицях",access="кожен",coat=new(.42f,.33f,.27f),size=.95f,from="Міські стайні",blood="міський, два покоління в книзі"},
            new(){id="Sich",name="Січова",tie="Запорозька Січ",rank=HorseClass.Saddle,tier=3,side=Side.Free,price=2000,kmh=48,gain=7.5f,breath=2100,turn=1.3f,calm=.1f,nerve=.75f,grit=1.1f,load=8,eats=1,drinks=.8f,trait="розвертається в бою, мало їсть",access="ліцензія",coat=new(.30f,.21f,.17f),size=1,from="Дніпрові плавні",blood="степовий із козацьким"},
            new(){id="Gentry",name="Шляхетська",tie="Дрібна шляхта",rank=HorseClass.Saddle,tier=5,side=Side.Crown,price=15000,kmh=57,gain=8,breath=2000,turn=1.1f,calm=.15f,nerve=.7f,grit=1.05f,load=8,eats=2,drinks=1.1f,trait="швидка й показна",access="ліцензія",coat=new(.70f,.47f,.26f),size=1.03f,from="Панські стайні над Віслою",blood="польський, п’ять поколінь у книзі"},
            new(){id="Royal",name="Королівська",tie="Річ Посполита",rank=HorseClass.Noble,tier=6,side=Side.Crown,price=42000,kmh=61,gain=8,breath=2300,turn=1.05f,calm=.4f,nerve=.9f,grit=1.2f,load=8,eats=3,drinks=1.2f,trait="не боїться бою, менше страждає від ран",access="служба королю",coat=new(.80f,.78f,.74f),size=1.08f,from="Королівська стайня",blood="польський з іспанським"},
            new(){id="Hetman",name="Гетьманська",tie="Козацька старшина",rank=HorseClass.Noble,tier=6,side=Side.Host,price=40000,kmh=61.5f,gain=10,breath=2300,turn=1.5f,calm=.2f,nerve=.85f,grit=1.1f,load=8,eats=3,drinks=1,trait="розвертається на місці",access="служба Війську",coat=new(.20f,.16f,.15f),size=1.06f,from="Стайня старшини",blood="козацький зі східним"},
            new(){id="Khan",name="Ханський аргамак",tie="Крим",rank=HorseClass.Noble,tier=6,side=Side.Khan,price=41000,kmh=63.5f,gain=9,breath=3000,turn=1.1f,calm=.05f,nerve=.6f,grit=.95f,load=5,eats=2,drinks=.7f,trait="найшвидший і найвитриваліший у своєму класі",access="служба ханові",coat=new(.78f,.58f,.34f),size=1.04f,from="Ханські табуни",blood="аргамак, родовід за батьком"},
            new(){id="Sultan",name="Султанський",tie="Османи",rank=HorseClass.Noble,tier=7,side=Side.Khan,price=110000,kmh=68,gain=9.5f,breath=2600,turn=1.2f,calm=.1f,nerve=.8f,grit=1.05f,load=6,eats=3,drinks=1,trait="найрідкісніший у продажу: одного приводять раз на 72 дні",access="служба ханові й добре імʼя",coat=new(.90f,.88f,.84f),size=1.06f,from="Стайні за морем",blood="арабський, дев’ять поколінь"},
            new(){id="Tsar",name="Царська",tie="Москва",rank=HorseClass.Noble,tier=5,side=Side.Tsar,price=15000,kmh=54,gain=6.5f,breath=2400,turn=.95f,calm=.35f,nerve=.85f,grit=1.35f,load=14,eats=3,drinks=1.2f,trait="велика й міцна, везе багато",access="служба цареві",coat=new(.36f,.24f,.18f),size=1.1f,from="Царська стайня",blood="служилий зі східним"},
            // Block 49C. One of each in the world. The horses and their names are our own legend.
            new(){id="Khmel",name="кінь Богдана Хмельницького",horse="Буревій",tie="Легенда",rank=HorseClass.Noble,tier=7,side=Side.Host,price=140000,kmh=67,gain=9,breath=2600,turn=1.25f,calm=.4f,nerve=.95f,grit=1.2f,load=8,eats=3,drinks=1,trait="білий, і впізнають його здалеку",access="великий торг, ліцензія",coat=new(.95f,.94f,.91f),cloth=new(.70f,.10f,.14f),size=1.1f,from="Суботів",blood="легенда цього світу"},
            new(){id="Bohun",name="кінь Івана Богуна",horse="Чорний Лис",tie="Легенда",rank=HorseClass.Noble,tier=7,side=Side.Host,price=110000,kmh=67.5f,gain=10.5f,breath=2400,turn=1.5f,calm=.2f,nerve=.9f,grit=1.1f,load=8,eats=3,drinks=1,trait="чорний як ніч, крутиться на місці",access="великий торг, ліцензія",coat=new(.07f,.07f,.09f),cloth=new(.80f,.62f,.20f),size=1.06f,from="Вінниця",blood="легенда цього світу"},
            new(){id="Sirko",name="кінь Івана Сірка",horse="Перевертень",tie="Легенда",rank=HorseClass.Noble,tier=7,side=Side.Free,price=110000,kmh=67,gain=9,breath=3200,turn=1.25f,calm=.2f,nerve=.95f,grit=1.15f,load=8,eats=3,drinks=.8f,trait="сірий мов вовк, біжить і тоді, коли інші впали",access="великий торг, ліцензія",coat=new(.47f,.49f,.53f),cloth=new(.12f,.13f,.16f),size=1.04f,from="Мерефа",blood="легенда цього світу"},
            new(){id="Yarema",name="кінь Яреми Вишневецького",horse="Лицар",tie="Легенда",rank=HorseClass.Noble,tier=7,side=Side.Crown,price=125000,kmh=66,gain=8.5f,breath=2400,turn=1,calm=.5f,nerve=.95f,grit=1.3f,load=10,eats=3,drinks=1.2f,trait="золотавий велетень, не боїться бою",access="великий торг, ліцензія",coat=new(.78f,.40f,.16f),cloth=new(.10f,.18f,.46f),size=1.12f,from="Лубни",blood="легенда цього світу"},
            new(){id="Giray",name="кінь Іслама Гірея",horse="Алмаз",tie="Легенда",rank=HorseClass.Noble,tier=7,side=Side.Khan,price=125000,kmh=68,gain=9.5f,breath=3000,turn=1.25f,calm=.1f,nerve=.8f,grit=1.05f,load=6,eats=3,drinks=.8f,trait="золотий аргамак ханської крові",access="великий торг, ліцензія",coat=new(.90f,.72f,.42f),cloth=new(.08f,.42f,.36f),size=1.06f,from="Бахчисарай",blood="легенда цього світу"},
            new(){id="Tugay",name="кінь Тугай-бея",horse="Степовий Вогонь",tie="Легенда",rank=HorseClass.Noble,tier=7,side=Side.Khan,price=110000,kmh=68,gain=9,breath=2900,turn=1.25f,calm=.1f,nerve=.85f,grit=1.05f,load=6,eats=3,drinks=.8f,trait="рудий, мов степова пожежа",access="великий торг, ліцензія",coat=new(.66f,.22f,.10f),cloth=new(.90f,.86f,.76f),size=1.04f,from="Перекоп",blood="легенда цього світу"},
            // Block 59. Every country has a horse for work, for the road and for war.
            new(){id="Draft",name="Тяглова",tie="Московські обози",rank=HorseClass.Work,tier=1,side=Side.Tsar,price=260,kmh=31,gain=3.5f,breath=1100,turn=.8f,calm=0,nerve=.65f,grit=1.3f,load=16,eats=1,drinks=1.3f,trait="найповільніша, зате везе вдвічі більше",access="кожен",coat=new(.47f,.36f,.25f),size=1.07f,from="Північні села",blood="тягловий, місцевий"},
            new(){id="Steppe",name="Степова",tie="Степ",rank=HorseClass.Work,tier=2,side=Side.Khan,price=600,kmh=43,gain=6.5f,breath=1700,turn=1.1f,calm=0,nerve=.45f,grit=1,load=6,eats=0,drinks=.5f,trait="годується травою, довго без води",access="кожен",coat=new(.72f,.56f,.36f),size=.94f,from="Степ за Перекопом",blood="степовий, без записів"},
            new(){id="Post",name="Поштова",tie="Поштовий шлях",rank=HorseClass.Work,tier=2,side=Side.Host,price=700,kmh=42,gain=6,breath=1900,turn=1,calm=0,nerve=.6f,grit=1.05f,load=8,eats=1,drinks=.9f,trait="біжить від станції до станції й не втомлюється",access="кожен",coat=new(.60f,.38f,.22f),size=.98f,from="Поштові стайні",blood="дорожній, три покоління в книзі"},
            new(){id="Cossack",name="Козацька",tie="Козацькі сотні",rank=HorseClass.Saddle,tier=3,side=Side.Host,price=2000,kmh=48,gain=7,breath=2400,turn=1.1f,calm=.1f,nerve=.7f,grit=1.1f,load=10,eats=1,drinks=.9f,trait="рівна в усьому: дорога, вантаж і бій",access="ліцензія",coat=new(.45f,.26f,.15f),size=1.01f,from="Сотенні табуни",blood="козацький, чотири покоління"},
            new(){id="Reiter",name="Рейтарська",tie="Кінні полки",rank=HorseClass.Saddle,tier=4,side=Side.Crown,price=6000,kmh=52,gain=6.5f,breath=1700,turn=.95f,calm=.35f,nerve=.9f,grit=1.3f,load=10,eats=2,drinks=1.2f,trait="іде на постріл, не здригнеться",access="ліцензія",coat=new(.25f,.17f,.13f),size=1.08f,from="Полкові стайні",blood="бойовий, німецька кров"},
            new(){id="Service",name="Служила",tie="Служилі люди",rank=HorseClass.Saddle,tier=4,side=Side.Tsar,price=5500,kmh=50,gain=6,breath=2000,turn=.95f,calm=.3f,nerve=.85f,grit=1.35f,load=13,eats=2,drinks=1.1f,trait="бойова, а везе як обозна",access="ліцензія",coat=new(.52f,.40f,.30f),size=1.06f,from="Порубіжні городи",blood="служилий, чотири покоління"},
            new(){id="Nogai",name="Ногайська",tie="Ногайські улуси",rank=HorseClass.Saddle,tier=4,side=Side.Khan,price=6000,kmh=53,gain=8,breath=2800,turn=1.15f,calm=.1f,nerve=.7f,grit=1,load=6,eats=0,drinks=.5f,trait="скаче день без корму",access="ліцензія",coat=new(.58f,.44f,.28f),size=.97f,from="Ногайський степ",blood="степовий зі східним"},
            new(){id="Raider",name="Похідна",tie="Січовий похід",rank=HorseClass.Saddle,tier=4,side=Side.Free,price=6200,kmh=52.5f,gain=9,breath=2000,turn=1.4f,calm=.2f,nerve=.9f,grit=1.1f,load=7,eats=1,drinks=.9f,trait="рвонути й розвернутися вміє краще за всіх у класі",access="ліцензія",coat=new(.17f,.14f,.13f),size=1.02f,from="Дніпрові плавні",blood="січовий зі східним"},
            // The royal stable: only the test shop has them. None outruns the best horse that is earned.
            new(){id="Dawn",name="Королівський ізабеловий",tie="Королівська стайня",rank=HorseClass.Noble,tier=8,side=Side.Crown,royal=true,price=90000,kmh=65,gain=9,breath=2300,turn=1.15f,calm=.2f,nerve=.8f,grit=1.1f,load=8,eats=2,drinks=1,trait="світиться на сонці, мов мідь",access="Королівська стайня",coat=new(.93f,.80f,.58f),cloth=new(.42f,.08f,.20f),size=1.06f,from="Королівська стайня",blood="колекційна лінія"},
            new(){id="Onyx",name="Чорний оксамит",tie="Королівська стайня",rank=HorseClass.Noble,tier=8,side=Side.Crown,royal=true,price=100000,kmh=66.5f,gain=9,breath=2300,turn=1.2f,calm=.2f,nerve=.85f,grit=1.1f,load=8,eats=2,drinks=1,trait="вороний без жодної плями",access="Королівська стайня",coat=new(.05f,.05f,.06f),cloth=new(.72f,.72f,.76f),size=1.08f,from="Королівська стайня",blood="колекційна лінія"},
            new(){id="Frost",name="Срібний іній",tie="Королівська стайня",rank=HorseClass.Noble,tier=8,side=Side.Crown,royal=true,price=120000,kmh=67.5f,gain=9.2f,breath=2400,turn=1.2f,calm=.15f,nerve=.85f,grit=1.05f,load=8,eats=2,drinks=1,trait="сріблястий, таких виводять раз на покоління",access="Королівська стайня",coat=new(.76f,.80f,.86f),cloth=new(.15f,.22f,.40f),size=1.07f,from="Королівська стайня",blood="обмежена серія"},
        };
        public static readonly string[] names={"Гнідко","Буян","Вітер","Орлик","Сивко","Стріла","Хмара","Зірка","Вихор","Барвінок","Ворон","Лиска","Сокіл","Рута","Яструб","Іскра","Чайка","Грім","Мальва","Булат","Козак","Хуртовина","Беркут","Полин","Жайвір","Перун","Калина","Лелека","Туман","Характерник","Зоря","Степ"};
        public static readonly string[] tiers={"","I робочий","II дорожній","III верховий","IV військовий","V шляхетний","VI елітний","VII легендарний","VIII колекційний"};
        public static readonly string[] ranks={"робочий","верховий","елітний"}, trims={"проста збруя","червона попона","синя попона","зелена попона","чорна попона","біла попона","малинова попона","золота парча", "попона із сонцем"};
        // Letters: how far, how much dearer, how fast the horse has to be, seconds to spare, which class carries them.
        // The gallop that counts as usual for a class, kilometres an hour.
        public static readonly float[] classes={0,35,42,48,52,57,62,68,68};
        public static readonly string[] kinds={"Лист","Пакунок","Термінова пошта","Державна грамота","Чумацький вантаж"};
        public static readonly Vector2[] reach={new(250,650),new(600,1250),new(900,1800),new(1200,3000),new(600,2200)};
        public static readonly float[] worth={1,1.1f,1.9f,3.2f,1.5f}, haste={1.1f,1.15f,1.65f,1.85f,.72f}, spare={45,45,35,35,60}, medals={1.15f,1.35f,1.7f};
        // Dearer letters are given to one who rides a better horse: its keep grows too.
        public static readonly float[] trusted={1,1,1,1,1.12f,1.3f,1,1.1f,1.1f};
        public static readonly int[] needs={0,0,1,2,0}, prizes={6,4,2};
        [Tooltip("In a foreign country it costs so much more")] public float foreign=1.4f;
        [Tooltip("Every newcomer has one")] public bool gift=true;
        [Tooltip("Days between taxes, how long one may owe, how long a taken horse is kept")] public int month=5, owe=3, kept=10;
        public int[] tax={2,12,60};
        // Where there is a land book, the horse is paid for at the same desk and by the same week. [ТЕСТ]
        [Tooltip("Coins a week by class, and the days after the bill: without a word, until it is taken away")] public int[] week={0,5,12,30,70,150,350,700,500}; public double free=2, lost=5; public double Lost=>free+lost;
        [Tooltip("The horse an inn lends: coins after the first one, and how much slower it is")] public int nag=2; public float nagPace=.85f;
        [Tooltip("The licence, the good name it asks for, the regard of a leader that does instead")] public int licence=60; public float name=40, trust=45, best=65;
        [Tooltip("The part of the price: the brand, the fine, what a dealer gives")] public float brand=.05f, fine=.15f, dealer=.3f; [Tooltip("The fine is never more than so many weeks of the tax")] public int fineWeeks=6;
        [Tooltip("The most a full repair costs")] public float heal=.20f, shoe=.10f, tack=.10f;
        [Tooltip("What a stall once cost: it is paid back")] public int stall=400;
        // The owner's word, 1 January 2027. In the order of the grades: cottage, farmstead, town house, mansion, flat, room.
        [Tooltip("Stalls by the grade of the home, what the subscription adds, a world without a land book")] public int[] stalls={2,2,2,5,1,1}; public int plus=1, plain=3;
        // Only the town house gets one more.
        public int StallsAt(Grade g,bool subscribed)=>((uint)g<(uint)stalls.Length?stalls[(int)g]:1)+(g==Grade.TownHouse && subscribed?plus:0);
        [Tooltip("Metres of a set of shoes and of a harness")] public float shoes=14000, harness=30000;
        [Tooltip("Seconds to get the breath back, when it runs again, when it limps")] public float rest=62, again=.25f, limps=.2f, limp=.7f, worn=.85f;
        [Tooltip("The part of a wound that goes to the horse")] public float shield=.35f;
        [Tooltip("Days a wounded one waits for help")] public int waits=3;
        [Tooltip("Days of a season. One horse of every noble line comes in it")] public int season=72;
        [Tooltip("What a scandal costs")] public float scandal=10;
        public int trim=25; [Tooltip("A handful of corn from the keeper")] public int oats=1;
        [Tooltip("Coins for a metre of a letter")] public float mail=.035f;
        [Tooltip("Metres to the gate and to the one who waits for the letter")] public float gate=11, hand=20;
        [Tooltip("The fee of a race by class, seconds before the start")] public int[] entry={0,3,6,10,16,24,36,50,50}; public float wait=15;
        [Tooltip("A trial ride")] public int tryFee=2; public float trySeconds=60, tryFar=260;
        [Tooltip("The stand: places, the dearest price, the part of the state, what a seized horse costs there")] public int lots=30, dearest=9999999; public float cut=.05f, seized=.6f;
        [Tooltip("Days: the auction of a legend, the pause after it, the first one. The least step of a bid")] public float auction=1, pause=2, firstLegend=.4f, step=.08f;
        public float saddlePace=.02f, saddleBreath=.12f;
        [Tooltip("Gear: how much better it turns, how much less the rider is hurt, what the harness takes of a wound and of the pace")] public float bridle=.1f, stirrup=.1f; public float[] guard={0,.2f,.35f}, heavy={0,.03f,.06f};
        [Tooltip("Metres of riding for a full school, and what it gives: breath and turn")] public float school=60000, drillBreath=.15f, drillTurn=.1f;
        [Tooltip("Metres for a full drink, and how much slower it gets its breath back when it is thirsty")] public float drink=14000, thirst=.5f;
        [Tooltip("The part of the pace that full bags take")] public float laden=.12f;
        public int[] numbers={25,1500,6000,20000};
        [Tooltip("Numbers in a drawer, days an offer waits, the longest lease in days")] public int drawer=12, haggle=3, rentDays=14;
        [Tooltip("Paying by parts, a proposal: on or off, how much dearer, the first part, how many weeks after it")] public bool loans=true; public float loanMore=.1f, loanFirst=.4f; public int loanParts=4;
        // What the care of it costs grows slower than its price: nobody sells a horse because it has lost a shoe.
        public float Care(HorseLine l)=>Mathf.Sqrt(l.price)*6;
        [Tooltip("The trot, a part of the gallop")] public float trot=.66f;
        [Tooltip("All that gear and training add together")] public float mostPace=.08f, mostBreath=.6f;
        public const int Asks=10000000;
        public HorseLine Of(string id)=>Array.Find(lines,l=>l.id==id) ?? (id==Bucephalus.id?Bucephalus:null);
        // Outside the list of lines: nothing that is sold, drawn or given looks here. See Horses/Wonder69.
        public static readonly HorseLine Bucephalus=new(){id="Bucephalus",name="Буцефал",tie="Диво світу",rank=HorseClass.Noble,tier=7,price=0,kmh=60,gain=7,breath=9000,turn=1.15f,calm=.3f,nerve=.9f,grit=1.2f,load=0,eats=0,drinks=0,trait="боїться лише власної тіні",access="належить світові",coat=new(.085f,.075f,.085f),cloth=new(.48f,.09f,.19f),size=1.07f};
    }

    [Serializable] public sealed class HorseData
    {
        public string line="", name="";
        // From 1, sound, to 0. A horse without health lies in the stall until it is healed.
        public float health=1, breath=1, shoes=1, tack=1, trust;
        // The country in whose book it stands plus one. Zero: nobody's.
        public int brand, trim, bought, paid, sick=-1, taken=-1, due;
        public float ridden;
        public bool tired, bags, bells, bridle, stirrup, gilt, cape;
        // See Horses/Gear59: war harness, plume, mane, the arms of a country counted from 1. How thirsty it is not, and how well it is ridden in.
        public int armour, plume, mane, crest; public float water=1, drill;
        // The saddle bags: the thing, how many, the next thing. See Horses/Cargo59.
        public int[] cargo=Array.Empty<int>();
        // See Horses/Deals59: the lease it is in, what is still to be paid, whose it was, medals, the test shop.
        public int rent, loan, loanPart, serial; public double loanDue; public bool test; public string[] past=Array.Empty<string>(); public int[] cups=new int[3]; [NonSerialized] public bool parched;
        // Lent by an inn. Until when it is paid for, on the clock of the land book.
        public bool lent; public double until;
        public int saddle, number, runs, wins;
        // What was paid for it. A dealer never gives more than a part of that.
        public int cost;
        // Its own number for ever. It waits in the guarded stable of the town when there is no place at home: since when, and what was left of the paid week.
        public int id, wait; public bool stored; public double left;
        public bool Taken=>taken>=0;
        public bool Here=>taken<0 && !stored;
        public bool Sick=>health<=0;
    }
    [Serializable] public sealed class StableData
    {
        public HorseData[] horses=Array.Empty<HorseData>();
        public int day=-1;
        // Counted by the server from the home and the subscription, never read from a client. The grade is -1 where there is no land book.
        public int stalls=1, grade=-1; public bool plus, settled, shop;
        // One bit for every country.
        public int licences;
        public bool given, fed, gifted;
        // The way to the first horse of his own: coins, purchase, brand, tax, care. 5 is done.
        public int own;
        // A letter on the way, a race, a borrowed horse, the first steps.
        // Whom he has met on the road today, one bit for every company.
        public int metDay=-1, met;
        public int letter, letterPay, runs, course=-1, gate, rank, raced, racedDay=-1, races, lesson;
        public float letterLeft, letterRode, letterNeed, letterGain, clock, trialLeft;
        public bool letterLate, haul;
        public HorseData trial=new(); public Vector3 trialAt;
        // The gambling table. See Folk/Gambling.
        public LuckData luck=new();
        // The story he comes in with. See Folk/Tale.
        public TaleData tale=new();
        // What he knows of the great things: ten times the round and the step. See Folk/Relics.
        public int[] trail=new int[8];
        // The thing of three owners he looks into, and all he has brought to an end. See Folk/Cases60.
        public CaseData cases=new(); public DyeData dyes=new();
        // Clothes and jewellery he has bought and what of them is on him. See Folk/Attire63.
        public AttireData attire=new();
        // His best blow at the anvil, how many there were, who calls him out now. Whether Bucephalus has let him turn it to the light. See Folk/Mace69, Horses/Wonder69.
        public int mace, blows; public string dare=""; public bool sun;
        public bool Tries=>trialLeft>0 && trial!=null && trial.line!="";
        // Neither a race nor a borrowed horse outlives the game it was begun in.
        internal StableData Woken() { dare=""; course=-1; trialLeft=0; trial=new HorseData(); return this; }
        internal StableData Sound(HorseRules rules)
        {
            mace=Mathf.Clamp(mace,0,100); blows=Mathf.Max(0,blows); dare??="";
            static float Part(float v)=>float.IsNaN(v)?0:Mathf.Clamp01(v);
            if(trail?.Length!=8) Array.Resize(ref trail,8);
            horses=Array.FindAll(horses ?? Array.Empty<HorseData>(),h=>h!=null && rules.Of(h.line)!=null && h.line!=HorseRules.Bucephalus.id);
            foreach(var h in horses)
            {
                h.name??=""; h.health=Part(h.health); h.breath=Part(h.breath); h.shoes=Part(h.shoes); h.tack=Part(h.tack); h.trust=Part(h.trust); h.water=Part(h.water); h.drill=Part(h.drill); h.armour=Mathf.Clamp(h.armour,0,2); h.plume=Mathf.Clamp(h.plume,0,2); h.mane=Mathf.Clamp(h.mane,0,3); h.crest=Mathf.Clamp(h.crest,0,5); h.cargo??=Array.Empty<int>(); h.past??=Array.Empty<string>(); if(h.cups?.Length!=3) h.cups=new int[3]; h.loan=Mathf.Max(0,h.loan); h.loanPart=Mathf.Max(0,h.loanPart); if(h.loan>0 && h.loanPart==0) h.loanPart=h.loan;
                h.brand=Mathf.Clamp(h.brand,0,5); h.trim=Mathf.Clamp(h.trim,0,HorseRules.trims.Length-1); h.due=Mathf.Max(0,h.due); h.saddle=Mathf.Clamp(h.saddle,0,2); h.number=Mathf.Clamp(h.number,0,Plate59.Royal+99);
                if(float.IsNaN(h.ridden) || h.ridden<0) h.ridden=0;
            }
            stalls=Mathf.Clamp(stalls,1,6); lesson=Mathf.Max(0,lesson); luck=(luck ?? new LuckData()).Sound(); tale=(tale ?? new TaleData()).Sound(); cases=(cases ?? new CaseData()).Sound(); dyes=(dyes ?? new DyeData()).Sound(); attire=(attire ?? new AttireData()).Sound();
            if(letter<0 || letter>HorseRoads.names.Length || float.IsNaN(letterLeft+letterRode+letterNeed+letterGain)) letter=0;
            if(course<-1 || course>=HorseRoads.courses.Length || course>=0 && (uint)gate>=(uint)HorseRoads.gates[course].Length) course=-1;
            if(trial==null || trial.line!="" && rules.Of(trial.line)==null) { trial=new HorseData(); trialLeft=0; }
            return this;
        }
        internal StableData Copy()=>JsonUtility.FromJson<StableData>(JsonUtility.ToJson(this));
    }
    [Serializable] public sealed class HorseSale { public string line=""; public int season; }
}
