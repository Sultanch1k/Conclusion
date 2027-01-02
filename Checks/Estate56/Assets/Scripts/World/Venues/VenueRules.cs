using System;
using UnityEngine;
using static Conclusion.World.Item;

namespace Conclusion.World
{
    // Ours [ПРОПОЗИЦІЯ]: a shop, a tavern and a school of one's own. People of the settlements come by themselves.
    // What is known about such places in 1648 is in Docs/Research/shops-1648.md. Every number here is a [ТЕСТ].
    [Serializable] public sealed class VenueRules
    {
        [Header("Hours, by place: shop, tavern, school")] public float[] opens={8,16,8}, closes={18,23,13};
        [Header("What each of the three steps gives")] public int[] shelves={4,8,12}, seats={4,8,12}, pupils={5,10,16};
        [Tooltip("Guests in an hour when nobody has heard of the place yet")] public float[] shoppers={1.2f,1.7f,2.2f}, drinkers={2,3,4};
        [Tooltip("On market days and Sundays more people are on the road")] public float holiday=1.5f;
        [Tooltip("Somebody else with the same place near by takes this share of the guests")] public float rival=.3f, rivalNear=130;
        [Tooltip("People do not walk farther than this, metres")] public float reach=165;
        [Header("Fame, 0 to 100")] public float start=10;
        [Tooltip("For a guest who has got what he came for, the same for a low price, for one who left with nothing, for a locked door")] public float served=.6f, cheap=.4f, empty=-.25f, locked=-.35f;
        [Tooltip("A day when nobody was served")] public float forgotten=-1.5f;
        [Tooltip("Twice as many guests come to a place everybody praises")] public float pull=1;
        [Header("Prices")] [Tooltip("People differ by this share")] public float taste=.15f;
        [Tooltip("What fame, the need and one level of trade add to the price they agree to")] public float praise=.15f, need=.25f, skill=.02f;
        [Tooltip("Nobody pays much more than Mykyta asks for the same")] public float merchant=1.08f;
        [Tooltip("A supper at a table is worth more than a loaf in a bag")] public float table=1.6f;
        [Tooltip("Coins a guest has with him: the first step, for each next one, and how they differ")] public int purse=45, richer=60, spread=40;
        [Tooltip("Who keeps a counter goes to bed at night when he is less rested than this")] public float weary=80;
        [Tooltip("Practice in trade for one guest")] public float practice=1.5f;
        [Tooltip("What a good place does for the regard of the family that came")] public float regard=.3f;
        [Tooltip("How many units the owner keeps for himself at first")] public int keep=0;
        [Header("One large order at a time, from the second step on")] public float orderChance=.5f, orderPay=1.35f, orderFame=4;
        public float orderDays=2;
        public Gift[] orders={new(){item=Board,n=20},new(){item=Brick,n=24},new(){item=Nails,n=60},new(){item=Food,n=20},new(){item=Item.Candle,n=12},new(){item=Leather,n=6},new(){item=Lime,n=12},new(){item=Stone,n=30},new(){item=Wood,n=40}};
        public Gift[] feasts={new(){item=Beer,n=16},new(){item=Mead,n=8},new(){item=Food,n=20}};
        [Header("School")] [Tooltip("Coins for a day of lessons that people find fair, and what each next step adds")] public int fee=3, feeStep=2;
        public int feeMost=12;
        [Tooltip("Of the seats, how many fill with no fame at all")] public float willing=.5f;
        [Tooltip("Fame for an hour of one pupil, and of one who is taught for nothing")] public float lesson=.05f, mercy=.09f;
        [Tooltip("Fame for candles that light the lessons, one a day")] public float light=.8f;
        [Tooltip("Days of lessons until a pupil has learned everything here")] public float course=6;
        [Tooltip("Fame for somebody who has finished")] public float graduate=1.5f;
        [Tooltip("How much faster the household itself learns for each step of its school")] public float ownKin=.2f;

        // What people come for besides the needs of their trade, and how often.
        public Gift[] everyday={new(){item=Food,n=10},new(){item=Item.Candle,n=7},new(){item=Nails,n=5},new(){item=Wood,n=5},new(){item=Board,n=4},new(){item=Leather,n=3},new(){item=Seeds,n=3},new(){item=Coal,n=3},
            new(){item=Mead,n=3},new(){item=Beer,n=4},new(){item=Comb,n=3},new(){item=Brick,n=2},new(){item=Lime,n=2},new(){item=Axe,n=1},new(){item=Sickle,n=1},new(){item=Pick,n=1},new(){item=Saw,n=1},new(){item=Arrow,n=2},new(){item=Bow,n=1},new(){item=Hide,n=1}};
        public Gift[] fare={new(){item=Food,n=4},new(){item=Beer,n=6},new(){item=Mead,n=3}};
    }

    // What lies on a shelf: the goods stay in the store of the homestead, a shelf only offers them.
    [Serializable] public sealed class Ware { public string item=""; public int price, keep, has; public Item What=>HamletServer.Known(item,out var i)?i:Item.Count; }
    public enum Outcome : byte { Sold, Dear, Missing, Closed }
    // One line in the book of the day.
    [Serializable] public sealed class Entry { public string who="", item=""; public int n, coins; public byte how; public double at; public Outcome How=>(Outcome)how; public Item What=>HamletServer.Known(item,out var i)?i:Item.Count; }
    // Somebody is on his way or already here.
    [Serializable] public sealed class Visit { public string who=""; public double from, at, until, next; public int spot, rounds, got; public bool done; }
    [Serializable] public sealed class Bespoke { public string who="", item=""; public int n, pay; public double until; public Item What=>HamletServer.Known(item,out var i)?i:Item.Count; }

    // Everything about one shop, tavern or school. The same goes into the file and, without its money and its book, to the others.
    [Serializable] public sealed class VenueData
    {
        public string place="";
        public Ware[] shelves={};
        public int till, fee=2, poor, pupils, graduates;
        public float fame=10, part, lessons;
        // Today and yesterday.
        public int day=-1, guests, missed, coins, coinsBefore, guestsBefore;
        public bool lit;
        public Entry[] book={};
        public Bespoke order=new();
        public Visit[] visits={};
        public string keeper="";
        internal bool Good()=>!string.IsNullOrEmpty(place) && shelves!=null && Array.TrueForAll(shelves,s=>s!=null && s.price>=1 && s.price<=9999 && s.keep>=0) && till>=-1 && fee>=0 && fee<=99 && poor>=0 && poor<=99 && pupils>=0 && pupils<=99 && graduates>=0 &&
            Whole(fame) && fame>=0 && fame<=100 && Whole(part) && Whole(lessons) && guests>=0 && missed>=0 && coins>=0 && book!=null && Array.TrueForAll(book,b=>b!=null && b.n>=0 && Whole(b.at)) &&
            order!=null && order.n>=0 && order.pay>=0 && Whole(order.until) && visits!=null && Array.TrueForAll(visits,v=>v!=null && Whole(v.from) && Whole(v.at) && Whole(v.until) && Whole(v.next) && v.spot>=0) && keeper!=null;
        static bool Whole(double v)=>!double.IsNaN(v) && !double.IsInfinity(v);
    }

    public sealed class Venue
    {
        public Building At { get; internal set; }
        public VenueData Data { get; internal set; }=new();
        public SiteKind Kind=>At.Rule.kind;
        public int Lot=>At.Lot;
        public int Level=>At.Level;
        public string Name=>At.Name;
        // Who stands behind the counter now, and how well he trades.
        internal Relative kin;
        internal Fighter master;
        internal int skill;
        public bool Kept=>Data.keeper!="";
        public Ware Of(Item i)=>Array.Find(Data.shelves,s=>s.What==i);
        internal readonly System.Collections.Generic.HashSet<string> today=new();
    }
    public enum Ledger : byte { Put, Drop, Take, Fee, Poor, Deliver, Buy }
}
