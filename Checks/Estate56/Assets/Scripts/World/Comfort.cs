using System;
using System.Collections.Generic;
using UnityEngine;
using Conclusion.AI;

namespace Conclusion.World
{
    // Ours: why a house is worth furnishing. Whoever has rested at home and eaten at a table works faster for a while.
    [Serializable] public sealed class ComfortRules
    {
        [Tooltip("Real seconds on a bench or in a bed before it helps")] public float rest=6;
        [Tooltip("How long it lasts, real seconds: in an empty house and what a full comfort of 100 adds")] public float fresh=300, freshMore=600;
        [Tooltip("How much faster the hands are: in an empty house and what a full comfort adds")] public float gain=.10f, gainMore=.20f;
        [Tooltip("A bed gives this much more time than a bench")] public float bed=1.5f;
        [Tooltip("Food for one dinner, seconds at the table, how long it lasts and what it gives")] public int meal=2;
        public float eating=7, full=600, fullGain=.15f;
        [Tooltip("Health for a second of rest")] public float sitHeal=1, bedHeal=5;
        [Tooltip("Mood of the relatives in a house of full comfort")] public float mood=15;
        [Tooltip("The calendar at night while everybody who plays sleeps")] public float night=24;
        public float dusk=20, dawn=6;
        public HungerRules hunger=new();
    }

    public sealed partial class HamletServer
    {
        ComfortRules Rest=>farm.comfort;
        int cosyAt=-1;
        readonly Dictionary<int,int> cosy=new();

        // From 0 to 100. The second thing of a kind counts half, the rest only stand there.
        public int Comfort(int lot)
        {
            if(cosyAt!=BuildRevision) { cosyAt=BuildRevision; cosy.Clear(); }
            if(cosy.TryGetValue(lot,out int sum)) return sum;
            foreach(var rule in farm.build.list)
            {
                if(rule.comfort<=0) continue;
                int n=buildings.FindAll(b=>b.Lot==lot && b.Ready && b.Rule.id==rule.id && (Lands.IsRoom(lot) || House.Around(b.transform.position))).Count;
                sum+=n==0?0:rule.comfort+(n>1?rule.comfort/2:0);
            }
            foreach(var b in buildings) if(b.Lot==lot && b.Ready && b.House) sum+=b.Cosy;
            return cosy[lot]=Mathf.Min(100,sum);
        }
        public static string ComfortName(int comfort)=>comfort<15?"Порожня хата":comfort<40?"Обжита хата":comfort<70?"Затишна хата":"Багата хата";
        int LotOf(Fighter f)=>f.guest?EstateOf(f.guest)?.Lot ?? Nowhere:Here.lot;
        // At home comfort is one's own, in somebody else's house it is his.
        int ComfortAt(WorldSite s)=>House.Around(s.transform.position) is {} h?Comfort(h.Lot):0;
        public float FreshGain(int comfort)=>Rest.gain+Rest.gainMore*comfort/100;
        internal double Vigour(Fighter f)=>(1+(f.Fresh>0?f.FreshGain:0)+(f.Full>0?Rest.fullGain:0)+(Enjoys(f,Outlay.Crafts)?Fisc.crafts:0)+(Has(f,Boon.Brisk)?Firms.brisk:0))*Strength(f);

        // ------------------------------------------------------------ sitting and lying
        // Food for a dinner is what he has brought to the table.
        Stock Provisions(Fighter f)=>f.Bag[Item.Food]>=Rest.meal?f.Bag:null;
        // What E does on this seat now.
        public bool Dines(WorldSite seat)=>Dines(Hero,seat);
        bool Dines(Fighter f,WorldSite seat)=>seat.TryGetComponent<Building>(out var b) && b.Table && (f.Full<Rest.full*.5f || f.Satiety<100-Hunger.dinner) && Provisions(f)!=null;

        internal string Settle(Fighter f,WorldSite s)
        {
            if(f.Seat==s) { StandUp(f); return "Ви підвелися"; }
            bool bed=s.kind==SiteKind.Bed;
            var act=bed?Act.Sleep:Act.Idle;
            // A relative who only has a rest gives up his place.
            if(!bed && Array.Find(family,r=>r.Seat==s) is {} idle) { idle.Seat=null; s.Release(idle.id,act); }
            if(!s.TryReserve(f.Key,act,out _)) return (Array.Find(family,r=>r.id==s.Occupant) is {} sleeper?"Тут відпочиває "+sleeper.Name:"Тут уже зайнято");
            Quiet(f);
            f.Drawing=false;
            f.Seat=s;
            f.sat=0;
            f.dines=!bed && Dines(f,s);
            Place(f.Body,s.access.position);
            f.At.rotation=Quaternion.LookRotation(Vector3.Scale(s.transform.position-s.access.position,new Vector3(1,0,1)));
            if(bed) return !Dark?"Ви лягаєте відпочити":Alone?"Ви лягаєте спати до ранку":"Ви лягаєте спати  •  за кілька секунд виспитеся, чекати ранку не треба";
            return f.dines?"Смачного!":"Ви сідаєте відпочити";
        }
        internal void StandUp(Fighter f)
        {
            if(!f.Seat) return;
            f.Seat.Release(f.Key,f.Seat.kind==SiteKind.Bed?Act.Sleep:Act.Idle);
            f.Seat=null;
            f.dines=false;
        }

        // The only player of this world. A guest never is.
        public bool Alone=>Hosted && !Visiting && Visitors.Count==0;
        internal float Hour=>(float)((Seconds/3600+8)%24);
        bool Dark=>Hour>=Rest.dusk || Hour<Rest.dawn;
        // The night passes quickly as soon as everybody who is here sleeps. Whoever is up and about never feels it when somebody else lies down.
        public bool Slumbers { get; private set; }
        // How many of the players lie in bed at night, and how many there are.
        public int Abed { get; private set; }
        public int Playing { get; private set; }=1;
        internal void Nightfall(int abed,int present,bool slumbers) { Abed=abed; Playing=present; Slumbers=slumbers; }

        void RestTick(Fighter f,float dt)
        {
            f.Fresh=Mathf.Max(0,f.Fresh-dt);
            if(f.Fresh<=0) f.FreshGain=0;
            f.Full=Mathf.Max(0,f.Full-dt);
            f.Keen=Mathf.Max(0,f.Keen-dt);
            HungerTick(f,dt);
            var s=f.Seat;
            if(!s) return;
            bool bed=s.kind==SiteKind.Bed;
            if(f.Helpless || f.Airborne || f.Work || !s.Holds(f.Key,bed?Act.Sleep:Act.Idle) || Vector3.Distance(f.Place,s.access.position)>1.3f) { StandUp(f); return; }
            float before=f.sat;
            f.sat+=dt;
            f.Health=Mathf.Min(hunt.health,f.Health+(bed?Rest.bedHeal:Rest.sitHeal)*dt);
            if(f.dines && f.sat>=Rest.eating)
            {
                f.dines=false;
                if(Provisions(f) is {} food && food.Take(Item.Food,Rest.meal))
                {
                    f.Full=Rest.full;
                    Feed(f,Hunger.dinner);
                    f.Health=Mathf.Min(hunt.health,f.Health+hunt.mealHealth);
                    Say(f,$"Ви пообідали  •  праця +{Mathf.RoundToInt(Rest.fullGain*100)}% на {Mathf.RoundToInt(Rest.full/60)} хв");
                    SaveSoon();
                }
            }
            if(f.sat<Rest.rest) return;
            int comfort=ComfortAt(s);
            float most=(Rest.fresh+Rest.freshMore*comfort/100)*(bed?Rest.bed:1), gain=FreshGain(comfort);
            // A poor bench far from home does not spoil what a good house has given.
            if(f.Fresh>0 && gain<f.FreshGain) return;
            bool news=before<Rest.rest && (f.Fresh<most-20 || f.FreshGain<gain);
            // A better rest takes the place of the worse one with a time of its own.
            f.Fresh=gain>f.FreshGain?most:Mathf.Max(f.Fresh,most);
            f.FreshGain=gain;
            if(news) Say(f,$"{(bed && Dark && !Alone?"Ви виспалися, можна вставати":"Ви відпочили")}  •  праця +{Mathf.RoundToInt(gain*100)}% на {Mathf.RoundToInt(most/60)} хв");
        }

        void NightTick()
        {
            int abed=0, present=0;
            bool dark=Dark;
            foreach(var f in Fighters)
            {
                if(f.Gone) continue;
                present++;
                if(dark && f.Seat && f.Seat.kind==SiteKind.Bed && f.sat>2) abed++;
            }
            // The first one to lie down is a sign for the others.
            if(abed>Abed && abed<present) foreach(var f in Fighters) if(!f.Gone) Say(f,$"Спить {abed} з {present}  •  ляжуть усі, і ніч мине швидко");
            if(present!=Playing) { Waiting=false; if(present>1) multiplier=farm.normal; ApplyPace(); }
            Abed=abed; Playing=present;
            bool sleeps=present>0 && abed==present && !Raiding && (!Marching || ghost);
            if(sleeps==Slumbers) return;
            Slumbers=sleeps;
            ApplyPace();
            if(sleeps || Dark) return;
            foreach(var f in Fighters) if(!f.Gone && f.Seat) Say(f,"Світає  •  день "+(Mathf.FloorToInt((float)((Seconds/3600+8)/24))+1));
            SaveSoon();
        }

        // ------------------------------------------------------------ the first furniture
        bool furnished;
        // Two beds of the relatives, one for the hero and a table with a bench. Everything else is his work.
        static readonly (string id,float x,float z,float turn)[] first=
        {
            ("Bed",2.65f,1.94f,0), ("Bed",2.65f,-1.94f,180), ("Bed",-2.65f,-1.94f,180), ("Table",-.15f,1.75f,0), ("Seat",-.15f,.92f,0)
        };
        void Furnish()
        {
            if(furnished) return;
            furnished=true;
            foreach(var h in House.All) if(h.Lot==-1) { Furnish(h,-1); break; }
        }
        void Furnish(House home,int lot)
        {
            foreach(var (id,x,z,turn) in first)
            {
                var rule=Array.Find(farm.build.list,b=>b.id==id);
                if(rule==null || !rule.look) continue;
                Open(Put(rule,rule.id+"-"+(++built),home.transform.TransformPoint(new Vector3(x,0,z)),home.transform.eulerAngles.y+turn,Seconds,Seconds,lot));
            }
            Physics.SyncTransforms();
        }
    }
}
