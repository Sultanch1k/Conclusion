using System;
using UnityEngine;

namespace Conclusion.World
{
    // How far a community has come: people who stand together, a settlement with liberties under a ruler, a land of its own.
    public enum Bond : byte { Band, Liberty, Free }
    // Who helps the founder. A family that has joined can lend a man until a player takes the place.
    public enum Trustee : byte { Treasurer, Captain, Clerk }
    public enum RealmAct : byte { Found, Ask, Withdraw, Admit, Deny, Leave, Expel, Levy, Put, Take, Hire, Dismiss, Feast, Appoint, March, Join, Proclaim }
    // What a family wants to see before it believes in a community.
    public enum Longing : byte { Coal, Watch, Shop, Light, School, Rich, Strong }

    [Serializable] public sealed class Folkway { public string home=""; public Longing wants; [Tooltip("What they say about it")] public string words=""; }
    [Serializable] public sealed class Temper { public string name="", note=""; public float liberty, free; }

    // Ours [ПРОПОЗИЦІЯ]. LOGIC 9 names what independence depends on: support, land, goods, treasury, force, local leaders, order, allies.
    // Every number is a [ТЕСТ]. What the sources say about free settlements is in Docs/Research/communities-1648.md.
    [Serializable] public sealed class RealmRules
    {
        [Header("The beginning")] [Tooltip("Only the wealthy break away. The coins are spent for good")] public int price=1500;
        [Tooltip("The level of the house of the founder, when he lives on a lot of his own")] public int house=3;
        public int members=8, name=24, most=4;
        [Tooltip("Colours of the banner")] public Color[] colors={new(.16f,.36f,.55f),new(.66f,.17f,.15f),new(.20f,.42f,.22f),new(.80f,.58f,.16f),new(.40f,.20f,.42f),new(.13f,.45f,.47f),new(.76f,.36f,.14f),new(.24f,.24f,.30f)};
        [Tooltip("Where the banner of the old yard stands")] public Vector2 yard=new(-13,-13);

        [Header("Support of a family, 0 to 100")] [Tooltip("The share of its regard for the member it likes best")] public float regard=.5f;
        public float plea=25, fame=.1f, fameMost=10;
        [Tooltip("What people think of the contributions: none, small, usual, large")] public float[] mood={6,0,-8,-18};
        public float perPost=3, perGuard=1.5f, safeMost=9, feast=8;
        [Tooltip("They join from here on, and leave below that after a day of doubt")] public float joins=55, leaves=40;
        public Folkway[] families=
        {
            new(){home="Smith",wants=Longing.Coal,words="Горно має горіти. Хай у кузні буде 6 вугілля й 4 руди"},
            new(){home="Keeper",wants=Longing.Watch,words="Люди їздять, коли дорога спокійна. Тримайте хоч двох вартових"},
            new(){home="Tanner",wants=Longing.Shop,words="Нам треба, де продавати. Відкрийте свою крамницю"},
            new(){home="Miller",wants=Longing.Light,words="Великих внесків не потягнемо. Беріть небагато"},
            new(){home="Healer",wants=Longing.School,words="Дітей треба вчити. Поставте школу"},
            new(){home="Stall",wants=Longing.Rich,words="З ким торгувати, як каса порожня? Хай буде 250 монет"},
            new(){home="Gunsmith",wants=Longing.Strong,words="Кому кувати, як варти нема? Візьміть чотирьох"}
        };
        public int coal=6, ore=4, watch=2, strong=4, rich=250;

        [Header("The treasury")] [Tooltip("Coins a day from one family")] public int[] tax={0,4,8,14};
        public int hire=25, wage=6, takeMost=100, book=14;
        [Tooltip("Guards at each stage")] public int[] guards={2,4,6};
        public int party=70, partyRest=3, partyLasts=2;
        [Tooltip("What a helper adds: to the income, off the wages, to the word before a ruler. A player with a certificate adds twice as much")] public float income=.15f, thrift=.15f, word=3;
        [Tooltip("What the whole of Krynychne gives when it lives under the banner")] public int village=20;
        [Tooltip("How many of its families that takes")] public int majority=4;
        [Tooltip("Members pay less there")] public float discount=.1f;

        [Header("The weight of a community")] public float perFamily=5, perPlayer=3, playersMost=9;
        public float perLot=2, lotsMost=6, perFort=5, fortsMost=15;
        public float perVenue=2, venueFame=.03f, tradeMost=12;
        public float coinsPerPoint=50, coinsMost=12, perMan=2.5f;
        public float leaders=.2f, orderFrom=40, order=.25f, orderMost=10, ally=10, allyFrom=60;

        [Header("Before a ruler")] public float needLiberty=36, needFree=68;
        [Tooltip("So much more, and he asks for less")] public float ample=12;
        [Tooltip("So much less, and he is only sorry")] public float close=12;
        [Tooltip("Chance never weighs more than this")] public float chance=3;
        [Tooltip("Coins a day for the liberties, and once for the land")] public int tribute=14, tributeLow=7, ransom=1200, ransomLow=600;
        public float offence=3;
        public int patience=2;
        public Temper[] tempers=
        {
            new(){name="обачний",note="зважує кожне слово й не поспішає",liberty=-2,free=-5},
            new(){name="гордий",note="не любить, коли від нього відходять",liberty=0,free=-7},
            new(){name="розважливий",note="радше матиме доброго сусіда, ніж ворога",liberty=4,free=3},
            new(){name="щедрий",note="пам’ятає добре й дає вільно дихати",liberty=6,free=0}
        };

        [Header("Without his consent")] public int bold=3;
        public int boldGuards=3;
        [Tooltip("What the leaders he leaves think of it")] public float breach=25;
        [Tooltip("So many campaigns beaten off, and they make peace")] public int stands=2;
        [Tooltip("What is taken when the banner falls")] public float loss=.5f;
        [Tooltip("Volunteers beside the guards when the banner is attacked")] public int volunteers=2;
        public int marchFrom=3;
    }

    [Serializable] public sealed class Mate { public string who="", name=""; }
    // A family that stands with the community.
    [Serializable] public sealed class Fold { public string home=""; public bool uneasy; public int day; }
    [Serializable] public sealed class Line { public int day; public string text=""; public int coins; }

    // What stays in the file. The first of the members is the head.
    [Serializable] public sealed class RealmData
    {
        public string id="", name="";
        public int color, lot=-1, coins, tax=1, guards, tribute, debt, repelled, founded, talked=-1, feast=-100, takenDay=-1, taken;
        public Bond stage;
        public Side side;
        // A free land that its ruler has not agreed to.
        public bool wrath;
        // What the ruler has offered: the stage and the price. A price below zero is no offer.
        public Bond offered;
        public int price=-1;
        public Mate[] mates={}, asks={};
        public Fold[] folds={};
        // The key of a player, "npc:" and a household, or nobody.
        public string[] staff={"","",""};
        public Line[] book={};
        internal string Head=>mates.Length==0?"":mates[0].who;
        internal bool Good()=>!string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(name) && name.Length<=40 && color>=0 && color<64 && lot>=-1 && coins>=0 && tax>=0 && tax<4 && guards>=0 && guards<100 && tribute>=0 && debt>=0 && repelled>=0 && taken>=0 &&
            Enum.IsDefined(typeof(Bond),stage) && Enum.IsDefined(typeof(Bond),offered) && side<=Side.Crown && mates!=null && mates.Length>0 && Array.TrueForAll(mates,m=>m!=null && !string.IsNullOrEmpty(m.who) && m.name!=null) &&
            asks!=null && Array.TrueForAll(asks,m=>m!=null && !string.IsNullOrEmpty(m.who) && m.name!=null) && folds!=null && Array.TrueForAll(folds,f=>f!=null && f.home!=null) &&
            staff!=null && staff.Length==3 && Array.TrueForAll(staff,s=>s!=null) && book!=null && Array.TrueForAll(book,b=>b!=null && b.text!=null);
    }

    // Why a family stands where it stands.
    [Serializable] public sealed class Leaning
    {
        public string home="";
        public float regard, plea, fame, tax, safe, feast;
        public bool met, joined, uneasy;
        // It stands with somebody else.
        public string other="";
        public float Total=>Mathf.Clamp(regard+plea+fame+tax+safe+feast,0,100);
    }
    [Serializable] public sealed class Weight
    {
        public float people, land, trade, coins, force, leaders, order, ally, word;
        public float Total=>people+land+trade+coins+force+leaders+order+ally+word;
    }

    // A community for the eyes of one player, without anybody's identity.
    [Serializable] public sealed class RealmNews
    {
        public string id="", name="", head="";
        public int color, lot=-1, families, repelled;
        public Bond stage;
        public Side side;
        public bool mine, leads, asked, wrath, village;
        public string[] mates={};
        public int[] lots={};
        // Only for its own people from here on.
        public string[] asks={}, staff={};
        public bool[] real={};
        public bool keeps, commands;
        public int coins, tax, guards, tribute, debt, price=-1, income, wages, talked=-1, feast=-100, left;
        public Bond offered;
        public Leaning[] folk={};
        public Weight weight=new();
        public Line[] book={};
    }
}
