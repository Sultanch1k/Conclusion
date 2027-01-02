using System;
using UnityEngine;

namespace Conclusion.World
{
    // What a craftsman can do for a visitor besides selling a thing.
    public enum Favour { Goods, Sharpen, Mend, Supper, Cure, Brew, Teach, Writ, Citizen, Oath, Fix, Dice, Move }

    [Serializable] public sealed class Service
    {
        public string id, name, note, icon;
        public Favour kind;
        public Item gives=Item.Count;
        public int n=1;
        [Tooltip("What the visitor brings himself")] public Item first=Item.Count;
        public int a;
        public Item second=Item.Count;
        public int b;
        [Tooltip("What he teaches and how much practice that is worth")] public Skill skill;
        public float xp;
        [Tooltip("The price of the work before the discount for friends")] public int coins;
        [Tooltip("How many times a day for all visitors together, 0 is no limit")] public int daily;
        [Tooltip("The regard of the family one needs")] public float trust;
        [Tooltip("Without this in the house he cannot do it")] public Item uses=Item.Count;
        // One for the work, but what he sells out of his own store is all gone from it.
        public int Spends=>uses==Item.Count?0:uses==gives?n:1;
    }

    // What the family itself lives and works on. It pays better than the merchant for it.
    [Serializable] public sealed class Want
    {
        public Item item;
        [Tooltip("As much as the house can hold, and what goes in a day")] public int full, use;
        [Tooltip("Coins for one")] public int pay;
        public Want(Item item,int full,int use,int pay) { this.item=item; this.full=full; this.use=use; this.pay=pay; }
    }

    [Serializable] public sealed class Homefolk
    {
        public string id, name, place;
        [Tooltip("Hours of work")] public float opens=7, closes=18;
        [Tooltip("People stop here and tell what they have seen")] public bool news;
        [Tooltip("Lives in the camp of the army, not by the well")] public bool army;
        [Tooltip("Whose land it is")] public Side side;
        public Office office=new();
        public Service[] services={};
        public Want[] wants={};
        [Tooltip("What they say about their own trade")] public string[] talk={};
    }

    // Ours [ПРОПОЗИЦІЯ]: five families of craftsmen who live by the well. Every number here is a [ТЕСТ].
    [Serializable] public sealed class FolkRules
    {
        [Header("How a family regards a visitor, 0 to 100")] public float start=20;
        [Tooltip("For the first talk of the day, for every deal, for every coin paid for what they needed")] public float talk=3, deal=1, perCoin=.2f;
        [Tooltip("The most one day can give for deals and for goods")] public float dealMost=4, goodsMost=12;
        [Tooltip("From here on friends pay less, and how much less at 100")] public float cheapFrom=50, cheapMost=.25f;
        [Header("What the services give")] [Tooltip("A sharp axe, real seconds and how much faster it works")] public float edge=1200;
        public float edgeGain=.25f;
        [Tooltip("A hot supper: how long it lasts and the health it gives")] public float supper=900, supperHealth=40;
        [Tooltip("A brew of herbs: how long it lasts and what it gives")] public float brew=600, brewGain=.2f;
        [Tooltip("Craftsmen teach up to this level of a skill")] public int teaches=4;
        [Tooltip("Health for one coin")] public float curePerCoin=10;
        [Header("Their household")] [Tooltip("The hour when a new day begins for them")] public float dawn=6;
        [Tooltip("The chance that they get something themselves, once or twice of what a day takes")] public float supply=.5f;
        [Header("Evenings at the inn")] [Tooltip("The share of its guests who stay after the others have gone to bed, and for how many hours")] public float owls=.5f, late=3;
        [Tooltip("Dice: a win pays the stake so many times over. The first hour of the game")] public int dice=2, diceFrom=18;
        [Header("Life")] [Tooltip("Farther than this from every player they do not walk, they are simply where they should be")] public float seen=110;
        public float walk=1.7f;
        [Tooltip("How near a visitor has to be, and what the host forgives him, because everybody sees the walkers a little differently")] public float reach=3.4f, slack=12;

        public Homefolk[] homes=
        {
            new(){id="Smith",name="Ковалі",place="Кузня",opens=7,closes=18,
                services=new Service[]
                {
                    new(){id="Edge",name="Нагострити сокиру",note="Рубати й добувати на чверть швидше, цього вистачає на 20 хвилин",kind=Favour.Sharpen,icon="Axe",coins=8},
                    new(){id="Mend",name="Полагодити броню",note="Знову ціла, як нова",kind=Favour.Mend,icon="Armour",first=Item.Leather,a=1,coins=12},
                    new(){id="Fix",name="Полагодити інструмент",note="Береться за те, що ось-ось зламається",kind=Favour.Fix,icon="Pick",coins=9},
                    new(){id="Smelt",name="Виплавити залізо",note="Удвічі менше вугілля, ніж удома",gives=Item.Ingot,n=2,first=Item.Ore,a=2,second=Item.Coal,b=1,coins=3,daily=6,uses=Item.Coal},
                    new(){id="Arrows",name="Стріли з кованим вістрям",note="Ваша деревина, його залізо",gives=Item.Arrow,n=10,first=Item.Wood,a=2,coins=22,daily=4,uses=Item.Ore},
                    new(){id="Axe",name="Сокира",note="Викувана на замовлення",gives=Item.Axe,coins=38,daily=2,uses=Item.Coal},
                    new(){id="Pick",name="Кайло",note="Для каменю, глини й руди. З ним удвічі легше",gives=Item.Pick,coins=44,daily=2,uses=Item.Coal},
                    new(){id="Nails",name="Цвяхи",note="Жменя добрих кованих цвяхів",gives=Item.Nails,n=10,coins=24,daily=3,uses=Item.Ore},
                    new(){id="Sabre",name="Шабля",note="Таку кує лише для своїх",gives=Item.Sabre,first=Item.Ingot,a=2,coins=60,daily=1,trust=55,uses=Item.Coal},
                    new(){id="Craft",name="Урок біля горна",note="Покаже, як тримати метал. Досвід у ремеслі",kind=Favour.Teach,icon="a_Work",skill=Skill.Crafting,xp=15,coins=20,daily=1,trust=30}
                },
                wants=new[]{new Want(Item.Coal,12,4,6),new Want(Item.Ore,8,3,12),new Want(Item.Brick,24,4,6)},
                talk=new[]{"Залізо не любить лінивих. Поки гаряче, треба бити.","Добра сокира годує цілу родину.","Дим від горна видно аж на хуторі.","Колись кував і панам. Тепер більше сокири та лемеші."}},
            new(){id="Keeper",name="Шинкарі",place="Шинок",opens=10,closes=25,news=true,
                services=new Service[]
                {
                    new(){id="Supper",name="Гаряча вечеря",note="Ситі працюють швидше ще чверть години, і рани гояться",kind=Favour.Supper,icon="Food",coins=6,uses=Item.Food},
                    new(){id="Road",name="Харчі в дорогу",note="Хліб, сало й сир на кілька днів",gives=Item.Food,n=5,coins=20,daily=4,uses=Item.Food},
                    new(){id="Dice",name="Зіграти в кості",note="Двома кубиками, з 18:00 до першої ночі. Більше очок, ніж у шинкаря, і забираєте 20 монет",kind=Favour.Dice,icon="Coin",coins=10,daily=30},
                    new(){id="Hops",name="Хміль на посадку",note="Два кореневища з власного тину. Не кожному дає",gives=Item.Hops,n=2,coins=30,daily=1,trust=25}
                },
                wants=new[]{new Want(Item.Food,24,8,3),new Want(Item.Wood,16,5,3),new Want(Item.Lime,10,2,9),new Want(Item.Hops,16,4,9),new Want(Item.Onion,16,5,5),new Want(Item.Fish,16,5,6)},
                talk=new[]{"Хто голодний, той і сердитий. Сідайте до столу.","За цим столом мирилися й старшина, і чумаки.","Увечері тут збирається вся слобода.","Дров на піч іде більше, ніж борошна на хліб."}},
            new(){id="Tanner",name="Кушніри",place="Двір кушніра",opens=7,closes=18,
                services=new Service[]
                {
                    new(){id="Tan",name="Вичинити шкуру",note="Без дров і без вашої праці",gives=Item.Leather,first=Item.Hide,a=1,coins=2,daily=8},
                    new(){id="Coat",name="Шкіряна броня",note="Пошиє на вас, береже половину здоров’я в бою",gives=Item.Armour,first=Item.Leather,a=4,coins=15,daily=1,trust=40},
                    new(){id="String",name="Лук із міцною тятивою",note="Тятива з жили, плечі з ясена",gives=Item.Bow,first=Item.Hide,a=1,coins=22,daily=1,uses=Item.Hide},
                    new(){id="Shoot",name="Урок стрільця",note="Навчить влучати, не псуючи шкури. Досвід у стрільбі",kind=Favour.Teach,icon="Bow",skill=Skill.Shooting,xp=15,coins=20,daily=1,trust=30}
                },
                wants=new[]{new Want(Item.Hide,6,2,26),new Want(Item.Wood,12,3,3),new Want(Item.Lime,12,3,9)},
                talk=new[]{"До запаху звикаєш за рік. Гості звикають довше.","Шкура козулі м’яка, кабаняча тримає удар.","Кора дуба, вода й терпіння. Ото й уся наука.","Зимою кожух дорожчий за коня."}},
            new(){id="Miller",name="Мірошники",place="Двір мірошника",opens=7,closes=18,
                services=new Service[]
                {
                    new(){id="Bread",name="Змолоти й спекти",note="З вашого зерна, хліба виходить більше, ніж удома",gives=Item.Food,n=6,first=Item.Grain,a=10,coins=2,daily=8},
                    new(){id="Seed",name="Добірне насіння",note="Перебирає зерно по одному",gives=Item.Seeds,n=5,first=Item.Grain,a=6,daily=6},
                    new(){id="Grain",name="Мішок зерна",note="З його комори",gives=Item.Grain,n=10,coins=27,daily=3,uses=Item.Grain},
                    new(){id="Sow",name="Урок сівача",note="Розкаже, коли сіяти й коли чекати. Досвід у землеробстві",kind=Favour.Teach,icon="Grain",skill=Skill.Farming,xp=15,coins=20,daily=1,trust=30},
                    new(){id="Onion",name="Цибуля на посадку",note="Гостра, лежить до весни. Садять по три",gives=Item.Onion,n=3,coins=24,daily=3}
                },
                wants=new[]{new Want(Item.Grain,40,12,2),new Want(Item.Board,8,2,8),new Want(Item.Oak,6,1,14),new Want(Item.Compost,12,4,5)},
                talk=new[]{"Поки вітер дме, жорна не стоять.","Мірошник бачить, хто як сіяв.","Крила скриплять на дощ. Прислухайтеся.","Зерно любить сухе місце й чесну міру."}},
            new(){id="Healer",name="Знахарки",place="Хата знахарки",opens=6,closes=20,
                services=new Service[]
                {
                    new(){id="Cure",name="Загоїти рани",note="Монета за кожні десять здоров’я",kind=Favour.Cure,icon="a_Heart",uses=Item.Sulfur},
                    new(){id="Brew",name="Відвар від утоми",note="Бадьорить, наче добрий сон удома",kind=Favour.Brew,icon="a_Berries",coins=7,daily=6},
                    new(){id="Herbs",name="Урок трав",note="Покаже, що збирати й коли. Досвід у виживанні",kind=Favour.Teach,icon="a_Berries",skill=Skill.Survival,xp=15,coins=20,daily=1,trust=30}
                },
                wants=new[]{new Want(Item.Sulfur,4,1,10),new Want(Item.Food,8,3,4),new Want(Item.Bandage,12,3,12),new Want(Item.Hemp,10,3,8)},
                talk=new[]{"Звіробій від смутку, деревій від крові.","Рану треба спершу промити, а тоді вже шепотіти.","Онука вже знає сорок трав. Я в її роки знала десять.","Не ходіть до лісу голодні. Ліс таке чує."}}
        };
    }
}
