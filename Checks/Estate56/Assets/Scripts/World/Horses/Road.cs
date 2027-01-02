using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    // Every number is a [ТЕСТ].
    [Serializable] public sealed class RoadRules
    {
        [Tooltip("How likely robbers wait for a letter of each kind, how many, how strong")] public float[] waits={.15f,.2f,.4f,.6f,.3f}; public int[] men={2,2,2,3,2}; public float[] edge={.6f,.6f,.75f,.9f,.6f};
        [Tooltip("At night so much likelier")] public float night=1.5f;
        [Tooltip("Metres: where they come out, how far one must be to be safe")] public float ahead=42, safe=75;
        [Tooltip("Parts of a man's gallop: slower than a saddle horse, faster than a work horse")] public float robber=1.7f, guard=1.8f;
        [Tooltip("Seconds till they give up")] public float robs=75, seeks=45;
        [Tooltip("What is added to the pay of a letter that was fought for")] public float danger=.3f;
        [Tooltip("How much harder a blow falls from a gallop, how far a sabre reaches from the saddle")] public float charge=.6f, reach=3.2f;
        [Tooltip("The good name lost by running from the guard")] public float shame=3;
        [Tooltip("The lessons after which a newcomer may be waylaid")] public int learned=6;
    }

    // The road is not empty: riders hunt a courier for his letter, a guard rides after a horse without a brand.
    public sealed partial class HamletServer
    {
        public RoadRules Roads=>farm.road;
        sealed class Chase { public Fighter prey; public readonly List<Rover> men=new(); public bool guard, over; public float until; public Firm at; }
        readonly List<Chase> chases=new();
        float roadLook;
        bool Hunts(Rover r)=>chases.Exists(c=>c.men.Contains(r));
        bool Patrols(Rover r)=>chases.Exists(c=>c.guard && c.men.Contains(r));
        List<Rover> Idle(Func<Rover,bool> which)=>rovers.Where(r=>!r.first && !r.Stands && !Busy(r) && which(r)).ToList();

        // Decided when the letter is taken, so that turning back does not help.
        void Waylay(Fighter f,int kind,int metres)
        {
            f.waylay=0;
            if(f.Stable.lesson<Roads.learned || metres<450) return;
            if(luck()<Roads.waits[kind]*(Night?Roads.night:1)) { f.waylay=metres*Mathf.Lerp(.3f,.6f,(float)luck()); f.waylayKind=kind; }
        }
        // A place on the road before him from which one can really ride to him.
        bool Hideout(Fighter f,float far,out Vector3 at)
        {
            var path=new NavMeshPath(); var way=Flatten(f.Body.velocity.sqrMagnitude>1?f.Body.velocity:f.At.forward);
            foreach(int turn in new[]{0,30,-30,60,-60,100,-100,150,-150})
            {
                at=f.Place+Quaternion.Euler(0,turn,0)*way*far;
                if(!NavMesh.SamplePosition(at,out var g,6,NavMesh.AllAreas) || !NavMesh.SamplePosition(f.Place,out var h,4,NavMesh.AllAreas) || !NavMesh.CalculatePath(g.position,h.position,NavMesh.AllAreas,path) || path.status!=NavMeshPathStatus.PathComplete) continue;
                float length=0; for(int i=1;i<path.corners.Length;i++) length+=Vector3.Distance(path.corners[i-1],path.corners[i]);
                if(length>far*1.7f) continue;
                at=g.position; return true;
            }
            at=default; return false;
        }
        Chase Ride(Fighter f,List<Rover> men,Vector3 from,float edge,float pace,float seconds)
        {
            var c=new Chase{prey=f,until=Time.time+seconds};
            for(int i=0;i<men.Count;i++)
            {
                var r=men[i]; r.Grade=0;
                r.Post(Spread(from+new Vector3(i*2.2f,0,i%2*2)),f.Place,false,edge);
                r.Fresh(); r.Saddle(sprint*pace); r.Station(f.Place,f.Place,true,200,400);
                c.men.Add(r);
            }
            chases.Add(c); return c;
        }
        internal bool Ambush(Fighter f)
        {
            int kind=Mathf.Clamp(f.waylayKind,0,3);
            var men=Idle(r=>r.lawless).Take(Roads.men[kind]).ToList();
            if(men.Count==0 || !Hideout(f,Roads.ahead,out var at)) return false;
            f.waylay=0;
            Ride(f,men,at,Roads.edge[kind],Roads.robber,Roads.robs);
            Speak(men[0],"Стій! Віддавай листа!");
            Say(f,"Засідка на гінця! Тікайте галопом (‹Shift›) або бийтеся з сідла: 4 — шабля, 2 — лук");
            return true;
        }
        internal bool Pursue(Fighter f,Firm p)
        {
            var men=Idle(r=>!r.lawless && r.side==p.side); if(men.Count==0) men=Idle(r=>!r.lawless && r.side==Side.Free);
            if(men.Count==0 || !Hideout(f,34,out var at)) return false;
            f.checkedDay=FolkDays;
            var c=Ride(f,men.Take(1).ToList(),at,1,Roads.guard,Roads.seeks); c.guard=true; c.at=p;
            Speak(men[0],"Стій! Де тавро на коні?");
            Say(f,"Варта питає про тавро. Зупиніться й заплатіть, або тікайте");
            return true;
        }
        void RoadTick()
        {
            if(Time.time<roadLook) return;
            roadLook=Time.time+.4f;
            foreach(var f in Fighters)
            {
                if(f.Gone || !f.Rides || f.Stable.Tries || chases.Exists(c=>c.prey==f)) continue;
                var s=f.Stable;
                if(f.waylay>0)
                {
                    if(s.letter==0) f.waylay=0;
                    // Too near the end nobody dares.
                    else if(s.letterRode>=f.waylay && Flat(f.Place,HorseRoads.spots[s.letter-1])>110) { if(Ambush(f)) continue; f.waylay+=25; }
                }
                if(HorseOf(f) is {brand:0} h && FolkDays-h.bought>=1 && f.checkedDay!=FolkDays && NearestStation(f.Place) is {} p && Vector3.Distance(f.Place,StationSpot(p)) is >25 and <90) Pursue(f,p);
            }
            foreach(var c in chases.ToArray()) if(c.over) { if(Time.time>c.until) { foreach(var r in c.men) if(r.Stands || r.Alive && r.gameObject.activeSelf) r.Vanish(); chases.Remove(c); } } else if(c.guard) Halt(c); else Rob(c);
        }
        void EndChase(Chase c)
        {
            c.over=true; c.until=Time.time+12;
            foreach(var r in c.men) r.Leave(Spread(r.transform.position+Flatten(c.prey.Gone?r.transform.forward:r.transform.position-c.prey.Place)*70));
        }
        float NearestOf(Chase c) { float d=float.MaxValue; foreach(var r in c.men) if(r.Stands) d=Mathf.Min(d,Vector3.Distance(r.transform.position,c.prey.Place)); return d; }
        void Rob(Chase c)
        {
            var f=c.prey;
            if(f.Gone) { EndChase(c); return; }
            var s=f.Stable; float near=NearestOf(c);
            if(f.Helpless)
            {
                if(s.letter>0) { s.letter=0; Say(f,"Розбійники забрали листа"); SaveSoon(); }
                EndChase(c); return;
            }
            foreach(var r in c.men) if(r.Stands) r.Station(f.Place,f.Place,true,200,400);
            bool beaten=!c.men.Exists(r=>r.Stands);
            if(!beaten && near<Roads.safe && Time.time<c.until && s.letter>0) return;
            if(s.letter>0)
            {
                int more=Mathf.Max(2,Mathf.RoundToInt(s.letterPay*Roads.danger)); s.letterPay+=more;
                Say(f,(beaten?"Засідку розбито!":near<Roads.safe?"Розбійники втомилися й відступили.":"Ви відірвалися від погоні!")+$" За небезпеку додадуть {more} монет");
            }
            EndChase(c);
        }
        void Halt(Chase c)
        {
            var f=c.prey;
            if(f.Gone || f.Helpless || !f.Rides || HorseOf(f) is not {brand:0} h)
            {
                // On foot he is as easy to ask, unless the horse was branded meanwhile.
                if(f.Gone || f.Helpless || HorseOf(f) is not {brand:0} g) { EndChase(c); return; }
                h=g;
            }
            var r=c.men[0]; float d=NearestOf(c);
            if(!r.Stands) { EndChase(c); return; }
            if(d<4.5f)
            {
                int fine=FineOf(h);
                if(f.Bag.Take(Item.Coin,fine))
                {
                    Collect(StateOf(c.at.side),fine); h.brand=(int)c.at.side+1; h.paid=FolkDays; if(h.number==0) Numbered(h,FreeNumber());
                    Say(f,$"Штраф {fine} монет, і {h.name} тепер має тавро № {h.number}"); FolkRevision++;
                }
                else Seize(f,h,"без тавра, а штраф нічим сплатити");
                SaveSoon(); EndChase(c); return;
            }
            if(d>Roads.safe || Time.time>c.until) { ErrandsOf48(f).Trust(-Roads.shame); Say(f,$"Ви втекли від варти. Репутація −{Roads.shame:0}"); SaveSoon(); EndChase(c); return; }
            r.Station(f.Place,f.Place,true,0,0);
        }
        // The one a rider hunts, or null when he only asks.
        Transform Hunted(Rover me)
        {
            foreach(var c in chases) if(c.men.Contains(me)) return c.guard || c.over || c.prey.Gone || c.prey.Spared?null:c.prey.At;
            return null;
        }

        // ------------------------------------------------------------ the arms of a rider
        // What the left button does in the saddle. Only this computer needs to know.
        Item saddleArm=Item.Count;
        public Item SaddleArm=>!Hero.Rides?Item.Count:Bag[saddleArm=saddleArm is Item.Sabre or Item.Bow?saddleArm:Item.Sabre]>0?saddleArm:Bag[Item.Sabre]>0?Item.Sabre:Bag[Item.Bow]>0?Item.Bow:Item.Count;
        public bool TakeInSaddle(Item i)
        {
            if(!Hero.Rides || i is not (Item.Sabre or Item.Bow) || Bag[i]==0) return false;
            if(Drawing) Draw(Owner,false);
            saddleArm=i; return true;
        }
    }
}
