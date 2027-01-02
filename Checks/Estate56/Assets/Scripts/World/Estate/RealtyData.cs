using System;
using UnityEngine;

namespace Conclusion.World
{
    public enum Hold : byte { Own, Lease, Use, Trade }
    public enum Stage56 : byte { Held, Warning, Grace, Auction, Review }
    // What a friend may do in somebody's home. Coming in is not the key to the chest.
    [Flags] public enum Leave56 : byte { None=0, Enter=1, Live=2, Store=4, Build=8, Work=16 }
    public enum Effort : byte { Harvest, Craft, Errand, Defence, Building, Common }

    // Numbers of the market are all [ТЕСТ], the rules are [ПРОПОЗИЦІЯ]. Nothing here works in a world without the market.
    [Serializable] public sealed class RealtyRules
    {
        [Tooltip("Seconds of a day of the calendar of property. Only the server and its keeper can make it shorter")] public double day=86400;
        [Tooltip("In the order of the grades: cottage, farmstead, town house, mansion, flat, room, trade, station, field, common")] public int[] price={900,2400,1800,9000,0,0,0,0,0,0};
        public int[] due={40,90,80,300,60,0,0,0,25,0};
        [Tooltip("What a house that already stands adds to the price")] public int house=600;
        [Tooltip("Days between two bills, and how long a bill may wait before it is late")] public double period=7, patience=2;
        public double warn=5, grace=7, limit=10, auction=2;
        [Tooltip("Both faults are needed, or one is enough")] public bool both;
        // The owner's word, 1 January 2027: taxes are paid in person, and whoever does not come loses what he had.
        [Tooltip("Only the unpaid bill counts, nobody pays for the absent. Days after the bill was due: a word, the last days, the hammer")] public bool personal=true;
        // The owner's word, 1 January 2027, evening: coins are added every hour of real time; at a certain debt the yard is lost at once
        // and anybody buys it for the standard price. There is no hammer any more.
        public bool hourly=true;
        [Tooltip("Coins an hour by grade. After so many hours without paying the right is lost: a week and a day to spare; the first and the last word, in hours")] public float[] hour={1,2,2,5,1,0,0,0,.25f,0};
        public int lastHour=200, firstWord=120, lastWord=168;
        public double lateWarn=.01, lateGrace=2, lateLimit=5;
        public double Warn=>hourly?firstWord/24.0:personal?lateWarn:warn; public double Grace=>hourly?lastWord/24.0:personal?lateGrace:grace; public double Limit=>hourly?lastHour/24.0:personal?lateLimit:limit;
        [Tooltip("Points of useful work in one day that count as a day of play")] public int effort=2;
        [Tooltip("The part of the price where bids begin, and the least step")] public float start=.5f, step=.05f;
        [Tooltip("The part of a sale that goes to the treasury")] public float fee=.05f;
        public int yards=1, flats=1;
        [Tooltip("May somebody with a yard keep a flat as well")] public bool flatBesideYard;
        [Tooltip("Seconds a strip of the common field is kept for the one who has begun it")] public double strip=1800;
        [Tooltip("How much of the usual crowd of townspeople comes to a shop that was not on the old map")] public float trade=.4f;
        [Tooltip("Weeks of a lease")] public int weeks=4;
        public static RealtyRules Plain()=>new();
    }

    [Serializable] public sealed class Household56
    {
        public string id="", key="", name="";
        // The country and the inn he has chosen. His room there is his for ever.
        public byte side; public string inn=""; public int room;
        // Coins that wait for him at the office: what was sold, and bids that did not win.
        public int coins;
        // When he last did a day of real work, on the clock of the server.
        public double active; public int today, points; public string[] lately={};
        public bool kit, auto, known;
        // Things for which there was no room after a move. They are given out once.
        public Amount[] locker={};
        public string[] wants={};
        public int tally;
    }
    [Serializable] public sealed class Permit56 { public string who=""; public byte rights; public int rent; public double until, paid; public int period; }
    [Serializable] public sealed class Title56
    {
        public string id="", address="", who=""; public int unit=-1; public Hold hold; public int version=1;
        public double since, until; public int rent, period;
        // The operation that holds it now. Nothing else may touch it.
        public string busy="", review="";
        public bool paused; public byte told; public double notified;
        public Permit56[] friends={};
        // When the next hour is counted, for whom, and how many there have been.
        public double meter; public string meterFor=""; public int hours;
        // He has been told that the lease is about to end.
        public bool ending;
    }
    [Serializable] public sealed class Bill56 { public string id="", title="", who="", basis=""; public int period, sum, left; public double made, due; public string to=""; public string paidTo=""; }
    [Serializable] public sealed class Offer56 { public string id="", title="", by=""; public int version, price, works; public double at; }
    [Serializable] public sealed class Bid56 { public string who=""; public int sum, held, number; public double at; }
    [Serializable] public sealed class Auction56 { public string id="", title="", archive=""; public int version, start, step; public double opened, ends; public string[] goods={}; public Bid56[] bids={}; public bool closed; public string end=""; }
    [Serializable] public sealed class Notice56 { public int n; public string who="", text="", title=""; public double at; public bool seen; }
    [Serializable] public sealed class Entry56 { public int n; public double at; public string when="", what="", who="", title="", text=""; public int sum; }
    // A deal goes through its steps one by one, and after every step the file knows where it stopped.
    [Serializable] public sealed class Operation56 { public string id="", kind="", title="", from="", to="", note=""; public int phase, sum, held, paid; public double at; public bool bare; }
    [Serializable] public sealed class Answer56 { public string who="", text=""; public long nonce; public bool ok; }
    // What a yard looked like before it went under the hammer.
    [Serializable] public sealed class Archive56 { public string id="", title="", who="", hash="", text=""; public double at; }
    [Serializable] public sealed class Strip56 { public string id="", who=""; public double until; public int done; }

    [Serializable] public sealed class RealtyData
    {
        public int format=1;
        // Yards that do not show their picture of a homestead any more: real walls stand there, or nothing.
        public int[] bare={};
        public bool market;
        // Seconds the world has been open to players. It stands still while the server is off.
        public double clock;
        public double day=86400;
        public int next=1, rooms;
        public Household56[] homes={}; public Title56[] titles={}; public Bill56[] bills={}; public Offer56[] offers={}; public Auction56[] auctions={};
        public Notice56[] notices={}; public Entry56[] journal={}; public Operation56[] works={}; public Answer56[] answers={}; public Archive56[] archives={}; public Strip56[] strips={};
        public Moved56[] moved={}; public Subscription58[] plus={};
        public int paidIn, paidOut, toStates;
        static bool Good(double v)=>!double.IsNaN(v) && !double.IsInfinity(v) && v>=0;
        // A moment of the clock. After a change of the length of the day the past may lie before its beginning.
        static bool Moment(double v)=>!double.IsNaN(v) && !double.IsInfinity(v);
        // Checked before anything of it is believed.
        public bool Sound()=>format==1 && Good(clock) && day>0 && Good(day) && bare!=null && homes!=null && titles!=null && bills!=null && offers!=null && auctions!=null && notices!=null && journal!=null && works!=null && answers!=null && archives!=null && strips!=null && moved!=null && plus!=null && Array.TrueForAll(plus,p=>p!=null && p.who!=null && p.until>=0) &&
            Array.TrueForAll(homes,h=>h!=null && h.coins>=0 && Moment(h.active) && h.room>=0 && h.room<2000 && h.locker!=null && Array.TrueForAll(h.locker,a=>Good(a.n) && a.n<1e7) && h.wants!=null && h.lately!=null) &&
            Array.TrueForAll(titles,t=>t!=null && Moment(t.since) && Moment(t.until) && t.friends!=null && t.period>=0) && Array.TrueForAll(bills,b=>b!=null && b.sum>=0 && b.left>=0 && b.left<=b.sum && Moment(b.due)) &&
            Array.TrueForAll(auctions,a=>a!=null && a.bids!=null && Moment(a.ends) && a.step>0 && Array.TrueForAll(a.bids,b=>b!=null && b.held>=0 && b.sum>0)) && Array.TrueForAll(works,o=>o!=null && o.phase>=0 && o.phase<=4 && o.held>=0 && o.sum>=0) && Array.TrueForAll(offers,o=>o!=null && o.price>0);
    }
    // Which old number became which title when an older world was opened.
    [Serializable] public sealed class Moved56 { public int lot; public string owner="", name="", address="", title="", state=""; public int[] fields={}; }
}
