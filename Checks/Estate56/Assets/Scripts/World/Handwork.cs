using System;
using UnityEngine;
using Conclusion.AI;

namespace Conclusion.World
{
    // Work with whatever is in the hand: the button is held beside a tree and the axe goes on until it falls.
    public sealed partial class HamletServer
    {
        // The work was begun with the button, so it ends with it. E still starts a work that goes on alone.
        bool hews;
        float hewAgain, hewLeast;
        public bool Hewing=>hews;

        // Hands do not get faster when the calendar runs, so nobody fills a barn in a minute.
        double Hands(double elapsed)=>elapsed*farm.handPace/Math.Max(1,Speed/farm.normal);

        static bool Suits(Item held,WorldSite s)=>s && s.Product!=Item.Count && s.units>0 && held switch
        {
            Item.Axe or Item.SteelAxe=>s.kind is not (SiteKind.Berries or SiteKind.Snare),
            Item.Pick or Item.SteelPick=>Gear.For(s.kind).Length>0 && s.kind is not (SiteKind.Timber or SiteKind.Oak),
            Item.Count=>s.kind is not (SiteKind.Timber or SiteKind.Oak),
            _=>false
        };
        // What the thing in the hand can work on here, or null.
        public WorldSite Handy(Transform near)
        {
            if(Helpless || Airborne || Drawing || InHand!=Item.Count && !Gear.Heavy(InHand)) return null;
            if(near && near.TryGetComponent<WorldSite>(out var s) && Suits(InHand,s)) return s;
            // A neighbour or a heap beside the tree does not stop the axe.
            int id=Gear.Heavy(InHand) && Woods?Woods.Near(player.transform.position,Arm):-1;
            return id>=0 && Suits(InHand,Wild(id))?Wild(id):null;
        }
        // An animal or a robber within a step: the button is a blow then.
        public bool Threatened=>Array.Exists(wild,p=>p.Alive && p.gameObject.activeSelf && MayStrike(Hero,p) && Vector3.Distance(p.transform.position,player.transform.position)<4);

        public bool Hew(string sender,bool on,bool atOnce=false)
        {
            if(!Active || sender!=Owner) return false;
            if(!on)
            {
                // One click is one full blow.
                if(hews && !atOnce && Time.time<hewLeast && !Helpless) return true;
                if(hews) { if(!Visiting) StopWork(); else if(Link.Current) Link.Current.AskHew(""); }
                return hews=false;
            }
            if(Hero.Mace!=null) return hews=false;
            if(Work) return hews;
            if(Bench) return hews=false;
            if(Time.time<hewAgain) return hews;
            var s=Handy(Nearby());
            if(!s) return hews=false;
            hewAgain=Time.time+(Visiting?.6f:.35f);
            if(Lacks(s) is {} lacks) { Report(lacks); hewAgain=Time.time+1.5f; return hews=false; }
            if(!Bag.Fits(Yield(s,Hero),1)) { Report("Наплічник повний"); hewAgain=Time.time+1.5f; return hews=false; }
            if(!hews) hewLeast=Time.time+1.1f;
            if(Visiting)
            {
                if(!Link.Current) return false;
                Link.Current.AskHew(Ticket(s.transform));
                return hews=true;
            }
            if(!s.TryReserve(Owner,Act.Work,out var reason)) { Report(reason); hewAgain=Time.time+1.5f; return hews=false; }
            nursing=null;
            StandUp(Hero);
            Work=s;
            return hews=true;
        }

        internal string ServeHew(Visitor v,string place)
        {
            if(place=="") { if(v.Hews) Halt(v); return null; }
            if(v.Fighter.Helpless) return "Ви поранені";
            if(v.Fighter.Airborne) return null;
            var s=SiteNamed(place);
            if(!Beside(v,s,Late) || !Suits(v.InHand,s) || v.Work==s) return null;
            Halt(v);
            StandUp(v.Fighter);
            v.Nursing=null;
            if(!v.Bag.Fits(Yield(s,v.Fighter),1)) return "Наплічник повний";
            if(Gear.Lacks(s.kind,ToolFor(s,v.Fighter)) is {} lacks) return lacks;
            if(!s.TryReserve(v.Key,Act.Work,out var reason)) return reason;
            v.Work=s;
            v.Hews=true;
            return null;
        }
    }
}
