using System;
using UnityEngine;

namespace Conclusion.World
{
    // Peace, the call of a leader, the way there, the fight, the way back.
    public enum March : byte { Peace, Called, Way, Fight }
    public enum WarOrder : byte { Attack, Hold, Retreat }

    // A guarded place on a road that both sides want.
    [Serializable] public sealed class Outpost
    {
        public string id="", name="";
        public Vector2 at;
        [Tooltip("Where its open side looks, degrees")] public float turn;
        [Tooltip("Who holds it in a new world")] public Side side;
    }

    // Ours [ПРОПОЗИЦІЯ]. The sources about small parties of 1648 say little, see Docs/Research/campaigns-1648.md. Every number is a [ТЕСТ].
    // Only skirmishes for a place on the road: nobody dies, relatives stay at home. Campaigns with a risk for good are another matter, LOGIC P2.
    [Serializable] public sealed class WarRules
    {
        public Outpost[] posts=
        {
            new(){id="Ford",name="Лозовий Брід",at=new(76,-88),turn=270,side=Side.Crown},
            new(){id="Hill",name="Лиса Гірка",at=new(82,99),turn=180,side=Side.Host},
            new(){id="Fork",name="Вільховий Горб",at=new(134,-129),turn=0,side=Side.Crown},
            // The last one. Nobody comes here before he has the other three.
            new(){id="Court",name="Королівський двір",at=new(-295,6),turn=90,side=Side.Crown}
        };
        [Header("The call")] [Tooltip("Where a party gathers: the army, the town")] public Vector2[] muster={new(17,-73),new(146,15)};
        [Tooltip("The last campaign gathers in the west, by the road to the king")] public Vector2 royal=new(-190,10);
        [Tooltip("Days of the world between two campaigns")] public float every=1.5f;
        [Tooltip("The first one comes on this day")] public int firstDay=1;
        [Tooltip("Game hours from the call to the start. An hour is fifty real seconds")] public float notice=3;
        public float hourFrom=8, hourTo=16;
        [Tooltip("Whoever has given his word is taken along from this near, metres")] public float near=26;
        [Header("The party")] public int squad=5;
        public int guard=5;
        [Header("When players come")] [Tooltip("For every player after the first one more guard stands by the flag")] public int perPlayer=1;
        [Tooltip("With every player the guards are harder to fell and strike harder, up to the limits")] public float stout=.15f, blow=.1f, stoutest=1.7f, hardest=1.5f;
        [Tooltip("Their sergeant")] public float elder=1.6f, elderFell=22;
        [Tooltip("The second wave: men besides one for every player, real seconds after the horn, metres from the flag")] public int second=2;
        public float relief=12, reliefFrom=45, reliefRuns=20;
        public float health=70, walk=3.1f, run=4.7f;
        public int skill=1;
        [Tooltip("The first man waits for the players behind him: metres, and real seconds in all")] public float gap=20, patience=40;
        [Tooltip("This far from the post the party stops and forms up")] public float edge=28;
        [Header("The fight, real seconds")] [Tooltip("A commander has so long to give his order")] public float ponder=25;
        public float longest=420;
        [Tooltip("So long the flag has to be held without an enemy by it")] public float take=20;
        public float flag=6, notices=24, leash=30;
        [Tooltip("Below this share the party goes back by itself")] public float breaks=.2f;
        [Tooltip("A lifted man has this share of his health")] public float lifted=.5f;
        [Header("When nobody who plays is about")] [Tooltip("The chance of the party without help, and what a post more or less changes")] public float odds=.5f;
        public float balance=.12f;
        [Header("What it brings")] public int pay=100;
        public int perDeed=8, mostDeeds=10, consolation=20, loot=6;
        [Header("The court of the king")] [Tooltip("Metres from the banner back to the gate")] public float gateBehind=11;
        [Tooltip("Men of the party that goes there, and of the guard before the gate")] public int courtSquad=9, courtGuard=7;
        public float kingHealth=420, kingPer=.35f, kingBlow=1.25f, royalStout=1.5f;
        [Tooltip("Alone against one man he measures his blows: there is time to answer them, the great blow is what kills")] public float duelBlow=.3f;
        public int kingGrade=3, rally=3;
        [Tooltip("Real seconds: how long he waits for a word, and how long a duel may last")] public float courtWait=45, duelLongest=150;
        public float duelRing=9;
        [Tooltip("The great blow: every so many seconds, how long the sabre is up, how far and how hard it is felt")] public float sweepEvery=8, sweepWarn=1.25f, sweepReach=3.6f, sweepHit=30;
        public int courtPay=500;
        [Tooltip("Days until the king is back")] public float kingBack=4;
        public float regard=6, regardLost=2;
        public int xp=6;
        [Tooltip("The trust with which a man leads without a rank")] public float leads=60;
        [Tooltip("For every post its side holds: fewer raids on its homesteads, dearer errands of its leaders")] public float calm=.12f, errands=.07f;
        [Tooltip("People see the guards from this near, metres")] public float wake=95, sleep=125;
    }

    [Serializable] public sealed class PostData { public string id=""; public Side side;
        // Which community holds it under the third banner.
        public string realm=""; }
    // What stays in the file. A party that was on its way gathers anew after a load.
    [Serializable] public sealed class WarData
    {
        public PostData[] posts={};
        public March stage;
        public string goal="";
        public Side side;
        // When it starts, and when the next one may be called.
        public double at, next=-1;
        // When the court of the king was taken.
        public double freed;
        public string[] joined={};
        // The one who has called it himself.
        public string leader="", realm="";
        public int count;
        internal bool Good()=>posts!=null && Array.TrueForAll(posts,p=>p!=null && p.id!=null && p.realm!=null && Enum.IsDefined(typeof(Side),p.side)) && Enum.IsDefined(typeof(March),stage) && Enum.IsDefined(typeof(Side),side) &&
            goal!=null && realm!=null && leader!=null && joined!=null && Array.TrueForAll(joined,j=>j!=null) && !double.IsNaN(at+next) && !double.IsInfinity(at+next) && count>=0;
    }
    // The same for the eyes of one player, without anybody's identity.
    [Serializable] public sealed class WarNews
    {
        public Side[] posts={};
        // Which community holds a post, and which one is on the march.
        public string[] realms={};
        public March stage;
        public string goal="", captain="", realm="";
        public Side side;
        public double at, next;
        public bool joined, leads, calls;
        public WarOrder order;
        public int ours, theirs, players;
        // How far the flag has come down.
        public float taken;
        // The horn has called: more men are on their way to the flag.
        public bool relief;
        // At the court of the king: 1 the banner, 2 the yard, 3 the duel, 4 the storm. What strength the king has left, and whether his sabre is up.
        public byte court;
        public float king=1;
        public bool sweep;
    }
}
