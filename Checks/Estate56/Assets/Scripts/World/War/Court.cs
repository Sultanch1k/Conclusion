using System;
using UnityEngine;

namespace Conclusion.World
{
    // The last campaign: the court of the king. First the banner before the gate, then the yard. There the one who leads calls the king out, or the party storms.
    // The phases are kept by CapitalAssault, here they become men, words and blows. Everything is on the host. [ПРОПОЗИЦІЯ], numbers [ТЕСТ].
    public sealed partial class HamletServer
    {
        public const string Court="Court";
        CapitalAssault assault;
        King king;
        Trooper[] retinue=Array.Empty<Trooper>();
        float courtFor, outside, kingShown;
        bool rallied, yielded;

        public King Crowned=>king;
        static bool Royal(Outpost p)=>p!=null && p.id==Court;
        // The king is at home as long as his banner is.
        bool Reigns(Outpost p)=>Royal(p) && PostOf(p).side==Side.Crown;
        internal bool KingFights=>assault!=null && assault.Stage is CapitalAssault.Phase.Duel or CapitalAssault.Phase.Counterattack;
        internal bool Dueling=>assault!=null && assault.Stage==CapitalAssault.Phase.Duel;
        bool Truce=>assault!=null && assault.Stage is CapitalAssault.Phase.Court or CapitalAssault.Phase.Duel;
        // 1 the banner, 2 the yard, 3 the duel, 4 the storm.
        byte CourtStage=>assault==null || assault.Finished?(byte)0:(byte)(1+(int)assault.Stage);
        // Metres to the right and in depth from the gate, as one comes in.
        public Vector3 Within(float x,float z)
        {
            var p=PostNamed(Court);
            return Grounded(p.at+Plane(Quaternion.Euler(0,p.turn+180,0)*new Vector3(x,0,z+War.gateBehind)));
        }
        static Vector2 Plane(Vector3 v)=>new(v.x,v.z);
        Vector3 Ring=>Within(0,15);
        // Whoever goes for the king has everything else already.
        bool Gathered(Side side) { foreach(var p in war.posts) if(p.id!=Court && p.side!=side) return false; return true; }

        void InitCourt()
        {
            king=(King)Array.Find(troops,t=>t is King);
            retinue=Array.FindAll(troops,t=>t.royal && t is not King);
        }
        void Enthrone()
        {
            if(!king) return;
            king.Grade=War.kingGrade;
            king.Post(Spread(Within(0,20.5f)),Within(0,0),false,1,War.kingBlow,true);
            king.Rise();
            for(int i=0;i<retinue.Length;i++) retinue[i].Post(Spread(Within((i%2==0?-1:1)*(2.6f+i/2*2.2f),21-i/2*.9f)),Within(0,0),false,War.royalStout,1.2f);
        }
        void Dethrone() { foreach(var t in troops) if(t.royal && t.gameObject.activeSelf) t.Vanish(); }

        // Called when the party stands before the gate.
        void Besiege(Outpost goal)
        {
            assault=Reigns(goal) && war.side!=Side.Crown?new CapitalAssault(war.count,captain):null;
            courtFor=outside=0; kingShown=1; rallied=yielded=false;
            if(assault==null || !king) return;
            king.Hone(1+War.kingPer*Mathf.Max(0,Comers-1),War.kingBlow*Hard,true);
            king.Rise();
        }
        // The banner is down: the gate goes up.
        bool OpenGate()
        {
            if(assault==null || !assault.TakeBanner(assault.Campaign)) return false;
            courtFor=0;
            order=WarOrder.Hold; ordered=true;
            holding=0;
            guards.RemoveAll(t=>!t.Alive);
            for(int i=0;i<guards.Count;i++) { guards[i].Station(Spread(Within(i%2==0?-7.4f:7.4f,8+i*1.6f)),Ring,true,0,0); }
            foreach(var f in Fighters) if(Joined(f)) Say(f,captain==f.Key?"Брама відчинена!  •  підійдіть до короля й викличте на двобій (‹E›), або ‹G› на загальний штурм":"Брама відчинена! До двору!");
            Speak(king,WarTalk.King(WarTalk.Throne.Gate,war.count));
            warRevision++;
            return true;
        }
        void Lines(float dt)
        {
            // Two lines of the party on both sides of the ring.
            for(int i=0;i<party.Count;i++)
            {
                var t=party[i];
                if(!t.Stands || t.Tends) continue;
                t.Station(Spread(Within((i%2==0?-1:1)*(1.2f+i/2%3*1.7f),6.2f-i/6*1.6f)),Ring,true,0,0);
            }
        }
        void CourtTick(float dt)
        {
            courtFor+=dt;
            var ring=Ring;
            var goal=PostNamed(war.goal);
            bool help=Fighters.Exists(f=>!f.Gone && !f.Helpless && Joined(f) && Vector3.Distance(f.Place,ring)<60);
            if(yielded && assault.KingYields(assault.Campaign)) { Finish(); return; }
            yielded=false;
            if(order==WarOrder.Retreat || !help && (Standing(party)==0 || Comers>0 && courtFor>20) || stageFor>War.longest*2.2f) { assault.Repel(assault.Campaign); Finish(); return; }
            var hero=captain==""?null:Fighters.Find(f=>f.Key==captain);
            bool able=hero is {Gone:false,Helpless:false};
            switch(assault.Stage)
            {
                case CapitalAssault.Phase.Court:
                    Lines(dt);
                    if(able && order==WarOrder.Attack) Storm("Загальний штурм! Усі на короля!");
                    else if(!able && courtFor>6) Storm("Король веде гвардію в бій!");
                    else if(courtFor>War.courtWait) Storm("Королю набридло чекати. Гвардія йде в бій!");
                    break;
                case CapitalAssault.Phase.Duel:
                    Lines(dt);
                    king.Station(ring,ring+(ring-Within(0,20)),true,60,999);
                    if(hero==null || hero.Gone) { Storm("Ватажок зник. Гвардія йде в бій!"); break; }
                    if(hero.Helpless) { Storm("Король переміг у двобої! Рятуйте ватажка!"); break; }
                    outside=Vector3.Distance(hero.Place,ring)>War.duelRing?outside+dt:0;
                    if(outside>3.5f) Storm("Ватажок вийшов із кола. Гвардія йде в бій!");
                    else if(courtFor>War.duelLongest) Storm("Двобій затягся. Гвардія йде в бій!");
                    break;
                case CapitalAssault.Phase.Counterattack:
                    for(int i=0;i<party.Count;i++) if(party[i].Stands && !party[i].Tends) party[i].Station(Spread(king.transform.position+Quaternion.Euler(0,i*51,0)*Vector3.forward*2.4f),king.transform.position,true,60,999);
                    foreach(var t in guards) if(t.Stands) t.Station(Spread(t is King?ring:ring+Quaternion.Euler(0,guards.IndexOf(t)*40,0)*Vector3.forward*4),Within(0,0),true,60,999);
                    if(!rallied && king.Health<king.Whole*.5f)
                    {
                        rallied=true;
                        Palace(War.rally+Comers/2);
                        Speak(king,WarTalk.King(WarTalk.Throne.Rally,war.count));
                        foreach(var f in Fighters) if(Joined(f)) Say(f,"Король кличе гвардію з палацу!");
                    }
                    break;
            }
            float share=king.Health/king.Whole;
            if(Mathf.Abs(share-kingShown)>.015f) { kingShown=share; warRevision++; }
        }
        void Finish() { if(assault.TryFinish(assault.Campaign,out bool won)) End(won); }

        void Storm(string words)
        {
            if(!assault.Counterattack(assault.Campaign)) return;
            courtFor=0;
            order=WarOrder.Attack; ordered=true;
            guards.Add(king);
            foreach(var t in retinue) if(t.Stands) guards.Add(t);
            foreach(var t in guards) t.Attacks=false;
            Palace(War.second+Comers);
            foreach(var f in Fighters) if(Joined(f)) Say(f,words);
            Speak(king,WarTalk.King(WarTalk.Throne.Storm,war.count));
            warRevision++;
        }
        // More men run out of the doors of the palace.
        void Palace(int n)
        {
            for(int i=0;i<n;i++)
            {
                var t=Idle(Side.Crown);
                if(!t) { t=guards.Find(g=>!g.Alive && !g.royal); if(!t) break; guards.Remove(t); t.Vanish(); }
                t.Post(Spread(Within((i%4-1.5f)*1.3f,24-i/4*1.4f)),Within(0,0),false,Stout,Hard);
                t.Station(Ring,Within(0,0),true,60,999);
                guards.Add(t);
            }
            posted=guards.Count;
        }

        // E beside the king.
        string Audience(Fighter f,King k)
        {
            if(war.stage==March.Fight && assault!=null)
            {
                if(assault.Stage!=CapitalAssault.Phase.Court) return "Зараз говорять шаблі";
                if(!Joined(f)) return "Це справа війська";
                if(f.Key!=captain) return "Король битиметься лише з ватажком походу";
                if(!assault.Challenge(assault.Campaign,f.Key)) return "Зараз не вийде";
                courtFor=outside=0;
                order=WarOrder.Hold;
                king.Rise();
                Speak(king,WarTalk.King(WarTalk.Throne.Duel,war.count));
                foreach(var other in Fighters) if(Joined(other) && other!=f) Say(other,$"Двобій!  {CallName(f)} проти короля  •  не втручайтеся");
                warRevision++;
                return "Двобій!  •  не виходьте з кола, а коли король заносить шаблю, відскочте";
            }
            if(war.stage!=March.Peace) return "Королю зараз не до розмов";
            Speak(k,WarTalk.King(Flag(f)==Side.Crown?WarTalk.Throne.Own:WarTalk.Throne.Stranger,(int)(Seconds/900)));
            return null;
        }
        internal void Touch(Fighter f) { assault?.RecordHit(war.count,f.Key); }
        internal void Yield() { yielded=true; }
        internal void Lifted() { warRevision++; }
        internal void Sweep(King k)
        {
            warRevision++;
            if(!KingFights) return;
            bool duel=assault.Stage==CapitalAssault.Phase.Duel;
            var at=k.transform.position;
            foreach(var f in Fighters)
                if(!f.Gone && !f.Helpless && !f.Spared && Flag(f)!=Side.Crown && (duel?f.Key==captain:Joined(f) || angry.Contains(f.Key)) && Vector3.Distance(f.Place,at)<=War.sweepReach) { Harm(f,War.sweepHit*Hard); Say(f,"Королівський удар! Наступного разу відскочте"); }
            if(duel) return;
            foreach(var t in party.ToArray()) if(t.Stands && Vector3.Distance(t.transform.position,at)<=War.sweepReach) t.Suffer(War.sweepHit*.8f,at);
        }
        // Peace: after some days the king comes back to his court, so there is always a last battle ahead.
        void ReturnTick()
        {
            var post=PostOf(PostNamed(Court));
            if(!king || post.side==Side.Crown || Seconds<war.freed+War.kingBack*86400) return;
            post.side=Side.Crown; post.realm="";
            foreach(var f in Fighters) Say(f,"Король повернувся до свого двору з новим військом");
            if(Royal(watchAt)) Man(watchAt);
            warRevision++; FolkRevision++;
            SaveSoon();
        }
    }
}
