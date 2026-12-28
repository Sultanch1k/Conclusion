using System;
using UnityEngine;

namespace Conclusion.World
{
    // A small game for whoever breaks stone and ore: a mark runs over a bar, and a click inside the golden part is a clean blow.
    // Clean blows one after another make the work faster. Whoever does not play works at the usual pace and loses nothing.
    public sealed class Rhythm
    {
        // [ТЕСТ] Seconds for one way of the mark, clean blows up to the full speed, how much faster it is then.
        public const float Span=1.35f, Gain=1;
        public const int Best=8;
        internal WorldSite at;
        internal float since;
        // The last way that has had its click.
        internal int last=-1;
        int seed;
        public int Streak { get; internal set; }
        public int Chain { get; internal set; }
        public int Hits { get; internal set; }
        public int Misses { get; internal set; }
        public float Pace=>1+Gain*Streak/Best;
        public float Age=>Time.time-since;
        public static int Way(float age)=>Mathf.FloorToInt(age/Span);
        // There and back.
        public static float Place(float age) { float k=age/Span; int n=Mathf.FloorToInt(k); k-=n; return (n&1)==0?k:1-k; }
        // The golden part jumps, but every computer knows where.
        public float Middle(int way)
        {
            unchecked
            {
                uint h=(uint)(seed*73856093^way*19349663);
                h^=h>>13; h*=0x5bd1e995; h^=h>>15;
                float k=Mathf.Lerp(.34f,.86f,h%1000/999f);
                return (way&1)==0?k:1-k;
            }
        }
        // It becomes narrower while it goes well.
        public float Half=>Mathf.Lerp(.135f,.08f,Streak/(float)Best);
        internal void Begin(WorldSite s)
        {
            at=s; since=Time.time; last=-1; Streak=Chain=0; seed=17;
            if(s) foreach(char c in s.name) seed=unchecked(seed*31+c);
        }
    }

    public sealed partial class HamletServer
    {
        // Everything that is broken with a pick.
        static bool Rocky(WorldSite s)=>s && s.Plot==null && Array.IndexOf(Gear.For(s.kind),Item.Pick)>=0;
        static Rhythm RhythmOf(Fighter f)=>f.Rhythm.at && f.Rhythm.at==f.Work && Rocky(f.Work)?f.Rhythm:null;
        public Rhythm Rhythm=>RhythmOf(Hero);
        internal static double Tempo(Fighter f)=>RhythmOf(f)?.Pace ?? 1;

        // A click while the pick is at work. Returns whether there was something to click for.
        public bool Tap(string sender)
        {
            var b=Rhythm;
            if(!Active || sender!=Owner || b==null) return false;
            // Whoever clicks in time need not hold the button.
            if(hews) hewLeast=Time.time+Rhythm.Span*2+.2f;
            int way=Rhythm.Way(b.Age);
            if(way<=b.last) return true;
            float place=Rhythm.Place(b.Age);
            if(Visiting && Link.Current) Link.Current.AskTap(way,place);
            Tap(Hero,way,place,0);
            return true;
        }
        internal string ServeTap(Visitor v,int way,float place)
        {
            var b=RhythmOf(v.Fighter);
            // His click comes a little late, but not from another time.
            if(b==null || way<=b.last || Mathf.Abs(way-Rhythm.Way(b.Age))>1 || !(place>=0 && place<=1)) return null;
            Tap(v.Fighter,way,place,.02f);
            return null;
        }
        void Tap(Fighter f,int way,float place,float spare)
        {
            var b=f.Rhythm;
            b.last=way;
            if(Mathf.Abs(place-b.Middle(way))>b.Half+spare) { b.Streak/=2; b.Chain=0; b.Misses++; return; }
            b.Streak=Mathf.Min(Rhythm.Best,b.Streak+1);
            b.Chain++;
            b.Hits++;
            if(b.Chain%Rhythm.Best!=0 || !IsServer) return;
            // The seam gives way: one piece more.
            var gives=Yield(f.Work,f);
            if(f.Work.units<2 || !f.Bag.Fits(gives,1) || !f.Work.Extract(f.Key,f.Bag,gives)) return;
            Say(f,"Жила подалася  •  ще +1 "+Labels.Name(gives).ToLower());
        }
        void RhythmTick()
        {
            foreach(var f in Fighters)
            {
                var b=f.Rhythm;
                if(b.at!=f.Work) b.Begin(f.Work);
                if(!f.Work || b.Streak==0) continue;
                // Two ways without a click, and the pace begins to fall.
                int now=Rhythm.Way(b.Age);
                if(now-b.last>2) { b.Streak--; b.Chain=0; b.last=now-2; }
            }
        }
    }
}
