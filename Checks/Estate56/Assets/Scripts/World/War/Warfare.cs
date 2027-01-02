using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    // The small war for three places on the roads. The same rules for the hero, for a guest and on a dedicated server.
    public sealed partial class HamletServer
    {
        WarRules War=>farm.war;
        WarData war=new();
        Trooper[] troops=Array.Empty<Trooper>();
        readonly List<Trooper> party=new(), guards=new();
        // What everybody has done in this fight, by household.
        readonly Dictionary<string,int> deeds=new();
        // Those who have struck a man of the other side. They are enemies from now on, whether they have given their word or not.
        readonly HashSet<string> angry=new();
        WarOrder order;
        bool ordered, ghost;
        float stageFor, waited, holding, warLook, spokenAt;
        // The horn of the guards: it calls once in a fight.
        bool horn;
        float reliefIn, reliefAt;
        int posted;
        string captain="";
        List<Vector3> way=new();
        int wayAt;
        WarNews warNews=new();
        (int,int) warNewsAt=(-1,-1);
        int warRevision;
        Trooper speaker;
        string speech="";

        // ------------------------------------------------------------ what everybody can see
        public WarNews Campaign
        {
            get
            {
                if(Visiting || warNewsAt==(warRevision,FolkRevision)) return warNews;
                warNewsAt=(warRevision,FolkRevision);
                return warNews=WarNewsFor(Hero,ties);
            }
        }
        public Side HolderOf(Outpost p) { int i=Array.IndexOf(War.posts,p); return (uint)i<(uint)Campaign.posts.Length?Campaign.posts[i]:p.side; }
        public Outpost Goal=>PostNamed(Campaign.goal);
        public Vector3 SpotOf(Outpost p)=>Grounded(p.at);
        public Vector3 MusterOf(Side side)=>Campaign.goal==Court && Campaign.stage!=March.Peace && side!=Side.Crown?Grounded(War.royal):side==Side.Free?SeatNamed(Seat+(Visiting?Campaign.realm:war.realm)) is {} seat?SpotOf(seat):Grounded(land && land.lots.Length==290?new Vector2(584.4f,-366.5f):Commune.yard):Grounded(MusterPoint48(side));
        Vector2 MusterPoint48(Side side){
            if(side==Side.Tsar || side==Side.Khan){
                var capital=Array.Find(land.places,p=>p.name==(side==Side.Tsar?"Путивль":"Ор-Капи"));
                return capital?.at ?? Array.Find(land.lots,l=>l.side==side).gate;
            }
            return War.muster[(int)side];
        }
        public string RealmHolding(Outpost p) { int i=Array.IndexOf(War.posts,p); return (uint)i<(uint)Campaign.realms.Length?Campaign.realms[i]:""; }
        public int Held(Side side) { int n=0; foreach(var s in Campaign.posts) if(s==side) n++; return n; }
        // The banner of a community is a place to fight for as well, but nobody can keep it.
        Outpost PostNamed(string id)=>SeatNamed(id) ?? Array.Find(War.posts,p=>p.id==id);
        PostData PostOf(Outpost p)=>Array.Find(war.posts,x=>x.id==p.id) ?? new PostData{id=p.id,side=Side.Free,realm=p.id[Seat.Length..]};
        int Posts(Side side) { int n=0; foreach(var p in war.posts) if(p.side==side) n++; return n; }
        Vector3 Grounded(Vector2 p) { var at=new Vector3(p.x,0,p.y); return land?land.Rest(at):at; }
        // A soldier the player at this computer fights with, or only looks at.
        public bool Ally(Trooper t)=>t is not Rover && t.side==MyFlag;
        // What a man under a helmet has just said, for the words over his head.
        public string WordsOf(Trooper t)=>Visiting?warWords==t?warSaid:null:speaker==t && Time.time<spokenAt+4?speech:null;
        Trooper warWords;
        string warSaid;

        WarNews WarNewsFor(Fighter f,Ties t)
        {
            var n=new WarNews{stage=war.stage,goal=war.goal,side=war.side,at=war.at,next=war.next,joined=Joined(f),order=order,calls=MayLead(f,t),taken=Mathf.Round(holding/War.take*10)/10,
                ours=Standing(party),theirs=Standing(guards),players=war.joined.Length,court=CourtStage,king=Mathf.Round(kingShown*50)/50,sweep=king && king.Winding && KingFights,relief=reliefIn>0 || Coming,captain=war.stage==March.Peace?"":CaptainName()};
            n.leads=n.joined && captain==f.Key;
            n.posts=Array.ConvertAll(war.posts,p=>p.side);
            n.realms=Array.ConvertAll(war.posts,p=>p.realm);
            n.realm=war.realm;
            return n;
        }
        // Called for every letter to a guest.
        internal WarLetter WarFor(Visitor v)
        {
            bool talks=speaker && Time.time<spokenAt+4;
            return new WarLetter{news=WarNewsFor(v.Fighter,v.Ties),who=talks?Array.IndexOf(wild,speaker):-1,words=talks?speech:""};
        }
        internal void Own(WarLetter l)
        {
            if(l?.news==null || l.news.posts==null || l.news.posts.Length!=War.posts.Length || l.news.realms==null || l.news.realm==null || l.news.goal==null || !Enum.IsDefined(typeof(March),l.news.stage)) return;
            if(warNews.stage!=l.news.stage || warNews.goal!=l.news.goal) FolkRevision++;
            warNews=l.news;
            warWords=(uint)l.who<(uint)wild.Length?wild[l.who] as Trooper:null;
            warSaid=l.words;
        }
        string CaptainName()=>captain==""?"":Fighters.Find(f=>f.Key==captain) is {} f?CallName(f):"";
        static int Standing(List<Trooper> list) { int n=0; foreach(var t in list) if(t.Stands) n++; return n; }
        bool Joined(Fighter f)=>f!=null && Array.IndexOf(war.joined,f.Key)>=0;
        bool Marching=>war.stage is March.Way or March.Fight;
        // A man on a campaign cannot hurry the clock.
        internal bool Campaigning(Fighter f)=>Marching && !ghost && (Joined(f) || angry.Contains(f.Key));
        // A sergeant or an otaman leads, and so does anybody whom the three leaders trust enough.
        bool MayLead(Fighter f,Ties t)=>Flag(f)==Side.Free?Commands(f) && war.realm==RealmOf(f.Key)?.id:t!=null && (Held(f) is {} d && Named(d.id) is {decree:Decree.Watch} k && SideOf(k)==f.Side || Credit(t,f.Side)>=War.leads);

        // ------------------------------------------------------------ the beginning and the file
        void InitWar()
        {
            troops=Array.ConvertAll(Array.FindAll(wild,p=>p is Trooper and not Rover),p=>(Trooper)p);
            war=new WarData{posts=Array.ConvertAll(War.posts,p=>new PostData{id=p.id,side=p.side})};
            war.next=Clock(War.firstDay,War.hourFrom+1);
            InitCourt();
            FindPonds();
            StandDown();
        }
        static double Clock(int day,float hour)=>(day*24+hour-8)*3600d;
        WarData CaptureWar()=>war;
        void RestoreWar(WarData d)
        {
            // An older world has none of this: its posts are as they were in the beginning.
            if(d?.posts==null || d.posts.Length==0) { war.next=Math.Max(war.next,Seconds+War.notice*3600); return; }
            foreach(var p in war.posts) if(Array.Find(d.posts,x=>x.id==p.id) is {} old) { p.side=old.side; p.realm=old.realm; }
            Orphans();
            war.next=d.next;
            war.count=d.count;
            war.freed=d.freed;
            StandDown();
            if(d.stage!=March.Peace && PostNamed(d.goal) is {} goal && PostOf(goal).side!=d.side && (d.side!=Side.Free || realms.Exists(r=>r.id==d.realm)))
            {
                war.stage=March.Called; war.goal=d.goal; war.side=d.side; war.realm=d.realm; war.joined=d.joined; war.leader=d.leader;
                // Those who were on the road gather once more.
                war.at=d.stage==March.Called?d.at:Seconds+3600;
            }
            warRevision++;
        }
        void StandDown()
        {
            foreach(var t in troops) if(t.Alive) t.Vanish();
            assault=null;
            party.Clear(); guards.Clear(); deeds.Clear(); angry.Clear(); way.Clear();
            war.stage=March.Peace; war.goal=war.realm=""; war.joined=Array.Empty<string>(); war.leader="";
            captain=""; order=WarOrder.Attack; ordered=ghost=false;
            stageFor=waited=holding=0;
            horn=false; reliefIn=reliefAt=0;
            warRevision++;
        }

        // ------------------------------------------------------------ the call
        // Null when it was called, otherwise the reason in plain words.
        string Call(Side side,Outpost goal,Fighter by,string realm="")
        {
            if(war.stage!=March.Peace) return "Один похід уже готується";
            if(realm=="" && side is Side.Host or Side.Crown && PactOf(Side.Host,Side.Crown)!=Pact.War) return "Зараз між гетьманом і королем миру не порушують";
            if(goal==null || PostOf(goal) is var held && held.side==side && held.realm==realm) return "Ця застава й так наша";
            if(Reigns(goal) && !Gathered(side)) return "Спершу візьміть решту застав. До королівського двору йдуть останнім походом";
            war.stage=March.Called;
            war.side=side;
            war.goal=goal.id;
            war.realm=realm;
            war.count++;
            war.leader=by?.Key ?? "";
            war.joined=by==null?Array.Empty<string>():new[]{by.Key};
            war.at=Seconds+(by==null?War.notice:War.notice/2)*3600;
            warRevision++;
            string hour=ClockOf(war.at);
            foreach(var f in Fighters)
                if(Flag(f)!=side || side==Side.Free && RealmOf(f.Key)?.id!=realm) Say(f,Fit($"{Caller(side,realm)} готує похід на заставу «{goal.name}»",goal));
                else if(f!=by) Say(f,Fit(by==null?WarTalk.Call(side,goal.name,hour,war.count):$"{CallName(by)} веде загін на заставу «{goal.name}»  •  збір о {hour}",goal));
            SaveSoon();
            return null;
        }
        string Caller(Side side,string realm)=>side==Side.Free && realms.Find(r=>r.id==realm) is {} d?$"Громада «{d.name}»":Labels.Name(side);
        // A banner by somebody's gate is no post on a road.
        static string Fit(string text,Outpost goal)=>!Seated(goal)?text:text.Replace("заставу «","двір громади «").Replace("застави «","двору громади «").Replace("заставі «","дворі громади «").Replace("заставою «","двором громади «").Replace("Заставу «","Двір громади «");
        internal static string ClockOf(double seconds) { int m=(int)(seconds/60+480)%1440; return $"{m/60}:{m%60:00}"; }
        void CallTick()
        {
            float hour=Hour;
            if(Seconds<war.next || hour<War.hourFrom || hour>War.hourTo) return;
            // Whoever has left without a word is brought back first.
            if(Rebel() is {} rebel) { Call(rebel.side,SeatNamed(Seat+rebel.id),null); return; }
            // They take turns, but whoever has everything has nothing to go for.
            var side=war.count%2==0?Side.Host:Side.Crown;
            if(Posts(side)==war.posts.Length) side=side==Side.Host?Side.Crown:Side.Host;
            Outpost best=null;
            float near=float.MaxValue;
            foreach(var p in War.posts)
            {
                if(PostOf(p).side==side || Reigns(p) && !Gathered(side)) continue;
                float d=(p.at-War.muster[(int)side]).sqrMagnitude;
                if(d<near) { near=d; best=p; }
            }
            if(best!=null) Call(side,best,null);
        }
        // The hetman sits at the Sich, far from the banner. In the camp his quartermaster writes the names down.
        public static bool Gathers(FolkHouse h,Side side)=>h.Rule.id==Chief(side) || side!=Side.Crown && h.Rule.id=="Quarter";
        string Enlist(Fighter f,out bool ok)
        {
            ok=false;
            if(war.stage!=March.Called) return war.stage==March.Peace?"Зараз ніхто нікуди не йде":"Загін уже в дорозі";
            if(Flag(f)!=war.side || war.side==Side.Free && RealmOf(f.Key)?.id!=war.realm) return "Це похід іншої сторони";
            ok=true;
            if(Joined(f))
            {
                if(war.leader==f.Key) { ok=false; return "Ви скликали цей похід"; }
                war.joined=Array.FindAll(war.joined,k=>k!=f.Key);
                warRevision++;
                return "Ви лишаєтеся вдома";
            }
            war.joined=Append(war.joined,f.Key);
            warRevision++;
            return $"Ви йдете в похід  •  збір о {ClockOf(war.at)} коло прапора";
        }
        static string[] Append(string[] list,string one) { var all=new string[list.Length+1]; list.CopyTo(all,0); all[^1]=one; return all; }
        string Lead(Fighter f,Ties t,int goal,out bool ok)
        {
            ok=false;
            if(Flag(f)==Side.Free) return "Ваша громада вільна. Її похід скликають у вікні громади  •  ‹K›";
            if(!MayLead(f,t)) return $"Загін довірять, коли довіра сягне {War.leads:0} або коли матимете військову посаду";
            if((uint)goal>=War.posts.Length) return null;
            if(Unready() is {} early) return early;
            var no=Call(f.Side,War.posts[goal],f);
            ok=no==null;
            return no ?? $"Збір о {ClockOf(war.at)} коло прапора";
        }
        string Unready()=>Hour<War.hourFrom-2 || Hour>War.hourTo+1?"На ніч у похід не ходять. Приходьте зранку":
            war.count>0 && war.next>Seconds+War.every*86400*.6?"Люди ще не відпочили після походу. Приходьте завтра":null;
        // The word of the one who leads.
        internal string Command(Fighter f,WarOrder what)
        {
            if(!Marching || captain!=f.Key || !Enum.IsDefined(typeof(WarOrder),what)) return null;
            order=what;
            ordered=true;
            warRevision++;
            Shout(party,what switch { WarOrder.Attack=>"Уперед!", WarOrder.Hold=>"Стій! Тримай стрій!", _=>"Відходимо!" });
            return what switch { WarOrder.Attack=>"Наказ:  уперед", WarOrder.Hold=>"Наказ:  тримати стрій", _=>"Наказ:  відходити" };
        }
        public bool Command(string sender,WarOrder what)
        {
            if(!Active || sender!=Owner) return false;
            if(Visiting) { if(!Link.Current || !Campaign.leads) return false; Link.Current.AskWar(what); return true; }
            var word=Command(Hero,what);
            if(word!=null) Report(word);
            return word!=null;
        }

        // ------------------------------------------------------------ every frame
        void WarTick(float dt)
        {
            if(troops.Length==0 || war.posts.Length==0) return;
            if(speaker && Time.time>spokenAt+4) { speaker=null; warRevision++; }
            switch(war.stage)
            {
                case March.Peace: CallTick(); ReturnTick(); break;
                case March.Called:
                    if(Seconds>=war.at-1800 && party.Count==0 && Cared) Form();
                    if(Seconds>=war.at) SetOut();
                    break;
                case March.Way: stageFor+=dt; if(ghost) { if(Seconds>=war.at) Decide(); } else WayTick(dt); break;
                case March.Fight: stageFor+=dt; FightTick(dt); break;
            }
            if(Time.time<warLook) return;
            warLook=Time.time+.5f;
            GuardTick();
            NurseTick();
        }
        // Somebody will see this campaign.
        bool Cared { get { if(war.joined.Length>0) return true; return PostNamed(war.goal) is {} g && (Watched(SpotOf(g),War.wake) || Watched(MusterOf(war.side),War.wake)); } }
        Trooper Idle(Side side) => Array.Find(troops,t=>!t.royal && t.side==side && !t.gameObject.activeSelf && !party.Contains(t) && !guards.Contains(t));
        static Vector3 Spread(Vector3 at) => NavMesh.SamplePosition(at,out var g,4,NavMesh.AllAreas)?g.position:at;

        void Form()
        {
            // Those who stand on some post of this side are called away from it.
            foreach(var t in troops) if(!t.royal && t.side==war.side && t.gameObject.activeSelf && !(guards.Contains(t) && watchAt is {} w && Watched(SpotOf(w),War.wake))) { guards.Remove(t); t.Vanish(); }
            var at=MusterOf(war.side);
            var ahead=Vector3.Scale(SpotOf(PostNamed(war.goal))-at,new Vector3(1,0,1)).normalized;
            var side=Vector3.Cross(Vector3.up,ahead);
            int squad=war.side==Side.Free?Mathf.Min(War.squad,realms.Find(r=>r.id==war.realm)?.guards ?? 0):Reigns(PostNamed(war.goal))?War.courtSquad:War.squad;
            for(int i=0;i<squad;i++)
            {
                if(Idle(war.side) is not {} t) break;
                // One in front of the line, as is fit for a leader.
                var spot=i==0?at+ahead*2.4f:at+side*((i-1)-(War.squad-2)/2f)*1.5f;
                t.Post(Spread(spot),at+(i==0?-ahead*4:ahead*8),true);
                party.Add(t);
            }
            Chatter(WarTalk.Moment.Muster);
            warRevision++;
        }
        void SetOut()
        {
            var goal=PostNamed(war.goal);
            ghost=!Cared;
            war.stage=March.Way;
            stageFor=waited=0;
            // Whoever has called it leads. After him a man in service, after him the one who is trusted most.
            float trust=-1;
            captain="";
            foreach(var f in Fighters)
            {
                if(!Joined(f) || f.Gone || TiesOf(f.Key) is not {} t || !MayLead(f,t)) continue;
                float v=f.Key==war.leader?1000:(Held(f)!=null?500:0)+Credit(t,f.Side);
                if(war.side==Side.Free && RealmOf(f.Key)?.id!=war.realm) continue;
                if(v>trust) { trust=v; captain=f.Key; }
            }
            warRevision++;
            if(ghost)
            {
                war.at=Seconds+Vector3.Distance(SpotOf(goal),MusterOf(war.side))*1.3/War.walk*gameSecondsPerSecond;
                return;
            }
            if(party.Count==0) Form();
            way.Clear();
            var path=new NavMeshPath();
            var from=Spread(MusterOf(war.side));
            if(NavMesh.CalculatePath(from,Spread(SpotOf(goal)),NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete) way.AddRange(path.corners); else { way.Add(from); way.Add(SpotOf(goal)); }
            Trim(way,War.edge);
            wayAt=1;
            foreach(var f in Fighters)
                if(Flag(f)==war.side) Say(f,Fit(WarTalk.News(war.side,goal.name,WarTalk.Event.Left),goal)+(Joined(f) && Vector3.Distance(f.Place,from)>War.near?"  •  наздоганяйте":""));
            Chatter(WarTalk.Moment.Way);
            GuardTick();
        }
        // Cuts the last metres off a way.
        static void Trim(List<Vector3> way,float off)
        {
            while(way.Count>1)
            {
                float last=Vector3.Distance(way[^1],way[^2]);
                if(last>off) { way[^1]=Vector3.MoveTowards(way[^1],way[^2],off); return; }
                off-=last;
                if(way.Count==2) return;
                way.RemoveAt(way.Count-1);
            }
        }

        // ------------------------------------------------------------ on the road
        void WayTick(float dt)
        {
            party.RemoveAll(t=>!t.Alive);
            if(party.Count==0) { End(false); return; }
            if(order==WarOrder.Retreat) { End(false); return; }
            var first=party[0];
            // Slower for those who have come along, but not for ever.
            bool late=false;
            foreach(var f in Fighters) if(Joined(f) && !f.Gone) { float d=Vector3.Distance(f.Place,first.transform.position); late|=d>War.gap && d<War.wake; }
            bool halt=late && waited<War.patience || order==WarOrder.Hold && ordered;
            if(late) waited+=dt;
            var next=way[Mathf.Min(wayAt,way.Count-1)];
            if((first.transform.position-next).sqrMagnitude<6 && wayAt<way.Count-1) next=way[++wayAt];
            bool there=wayAt==way.Count-1 && Vector3.Distance(first.transform.position,next)<2.6f;
            for(int i=0;i<party.Count;i++)
            {
                var t=party[i];
                if(i==0) { t.Station(halt?t.transform.position:next,halt?t.transform.position-t.transform.forward:next,false,0,0); continue; }
                // Two by two behind the first one.
                var lead=first.transform;
                var spot=lead.position-lead.forward*(1.7f*((i+1)/2))+lead.right*(i%2==0?.8f:-.8f);
                t.Station(Spread(spot),lead.position+lead.forward*10,Vector3.Distance(t.transform.position,spot)>5,0,0);
            }
            if(stageFor%18<dt) Chatter(WarTalk.Moment.Way);
            // Whoever has got stuck does not hold up a war.
            if(there || stageFor>260) Engage();
        }
        void Engage()
        {
            war.stage=March.Fight;
            stageFor=holding=0;
            var goal=PostNamed(war.goal);
            if(captain!="" && !ordered) order=WarOrder.Hold;
            if(guards.Count==0 || watchAt!=goal) Man(goal);
            horn=false; reliefIn=reliefAt=0;
            Strengthen(goal);
            Besiege(goal);
            foreach(var f in Fighters)
                Say(f,Joined(f)?captain==f.Key?"Перед вами застава  •  ‹G› наказ, Shift+‹G› відхід":"Ось і застава  •  тримайтеся своїх":WarTalk.News(war.side,goal.name,WarTalk.Event.Begun));
            Chatter(WarTalk.Moment.Before);
            warRevision++;
        }

        // ------------------------------------------------------------ the fight
        void FightTick(float dt)
        {
            var goal=PostNamed(war.goal);
            var flag=SpotOf(goal);
            if(assault!=null && assault.Stage!=CapitalAssault.Phase.Banner) { CourtTick(dt); return; }
            if(captain!="" && !ordered && stageFor>War.ponder) { ordered=true; order=WarOrder.Attack; warRevision++; Shout(party,"Уперед!"); }
            int ours=Standing(party), theirs=Standing(guards);
            bool help=Fighters.Exists(f=>!f.Gone && !f.Helpless && Joined(f) && Vector3.Distance(f.Place,flag)<45);
            if(order==WarOrder.Retreat || ours==0 && !help || stageFor>War.longest || captain=="" && ours<=party.Count*War.breaks && !help && theirs>0) { End(false); return; }
            var back=way.Count>0?way[^1]:MusterOf(war.side);
            var ahead=Vector3.Scale(flag-back,new Vector3(1,0,1)).normalized;
            for(int i=0;i<party.Count;i++)
            {
                var t=party[i];
                if(!t.Stands || t.Tends) continue;
                if(order==WarOrder.Hold) t.Station(Spread(back+Vector3.Cross(Vector3.up,ahead)*(i-(party.Count-1)/2f)*1.7f),flag,true,11,14);
                else t.Station(Spread(flag+Quaternion.Euler(0,i*72,0)*-ahead*2.6f),flag,true,60,999);
            }
            ReliefTick(dt,goal,flag,theirs);
            // The flag comes down when only one side is left by it.
            bool mine=party.Exists(t=>t.Stands && Close(t.transform.position)) || Fighters.Exists(f=>!f.Gone && !f.Helpless && Joined(f) && Close(f.Place));
            bool his=guards.Exists(t=>t.Stands && Vector3.Distance(t.transform.position,flag)<War.flag*2.5f) ||
                Fighters.Exists(f=>!f.Gone && !f.Helpless && Flag(f)!=war.side && angry.Contains(f.Key) && Close(f.Place));
            float was=holding;
            // While the others are running to the flag nobody pulls it down.
            holding=mine && !his?Coming?holding:holding+dt:Mathf.Max(0,holding-dt*2);
            if(reliefIn>0) holding=Mathf.Min(holding,War.take*.9f);
            if(Mathf.FloorToInt(was/War.take*10)!=Mathf.FloorToInt(holding/War.take*10)) warRevision++;
            if(holding<War.take) return;
            foreach(var f in Fighters) if(Joined(f) && Close(f.Place)) Count(f.Key,3);
            if(!OpenGate()) End(true);
            bool Close(Vector3 p)=>Vector3.Distance(p,flag)<War.flag;
        }
        // ------------------------------------------------------------ the guards against players
        int Comers { get { int n=0; foreach(var f in Fighters) if(Joined(f) && !f.Gone) n++; return n; } }
        float Stout=>Mathf.Min(War.stoutest,1+War.stout*Comers);
        float Hard=>Mathf.Min(War.hardest,1+War.blow*Comers);
        // Against a party without players everything is as it was. By the banner of a community stand only its own men.
        void Strengthen(Outpost goal)
        {
            posted=guards.Count;
            if(Comers==0 || Seated(goal)) return;
            for(int i=0;i<guards.Count;i++) guards[i].Hone(i==0?Stout*War.elder:Stout,Hard,i==0);
            for(int i=guards.Count;i<Watchmen(goal);i++)
            {
                if(Idle(PostOf(goal).side) is not {} t) break;
                t.Post(Spread(Station(goal,i)),Outlook(goal,i),false,Stout,Hard);
                guards.Add(t);
            }
            posted=guards.Count;
        }
        bool Coming=>reliefAt>0 && Time.time<reliefAt+War.reliefRuns && PostNamed(war.goal) is {} p && guards.Exists(t=>t.Stands && t.Quick && Vector3.Distance(t.transform.position,SpotOf(p))>War.flag*2.5f);
        void ReliefTick(float dt,Outpost goal,Vector3 flag,int theirs)
        {
            if(!horn)
            {
                if(Comers==0 || Seated(goal) || theirs*2>posted && holding<War.take*.3f) return;
                horn=true;
                reliefIn=War.relief;
                foreach(var f in Fighters) if(Joined(f) || angry.Contains(f.Key)) Say(f,Joined(f)?"Сурма! До застави біжить підмога  •  тримайтеся коло прапора":"Сурма! До нас біжить підмога");
                Shout(guards,"Сурми! Сюди, на поміч!");
                warRevision++;
                return;
            }
            if(reliefIn<=0) return;
            reliefIn-=dt;
            if(reliefIn>0) return;
            Relieve(goal,flag);
            warRevision++;
        }
        void Relieve(Outpost goal,Vector3 flag)
        {
            var side=PostOf(goal).side;
            // They come along the road from their own people.
            var from=flag;
            var road=new NavMeshPath();
            float left=War.reliefFrom;
            if(NavMesh.CalculatePath(Spread(flag),Spread(MusterOf(side)),NavMesh.AllAreas,road))
                for(int i=1;i<road.corners.Length && left>0;i++)
                {
                    float d=Vector3.Distance(road.corners[i-1],road.corners[i]);
                    from=Vector3.MoveTowards(road.corners[i-1],road.corners[i],left);
                    left-=d;
                }
            var ahead=Vector3.Scale(flag-from,new Vector3(1,0,1)).normalized;
            var across=Vector3.Cross(Vector3.up,ahead);
            for(int i=0;i<War.second+Comers;i++)
            {
                var t=Idle(side);
                // There are only so many of them: the place of a fallen man is taken by the next one.
                if(!t) { t=guards.Find(g=>!g.Alive); if(!t) break; guards.Remove(t); t.Vanish(); }
                t.Post(Spread(from+across*((i%4-1.5f)*1.4f)-ahead*(i/4*1.6f)),flag,false,Stout,Hard);
                t.Station(Spread(Station(goal,i%Wards.Length)),Outlook(goal,i),true,60,War.leash);
                guards.Add(t);
            }
            posted=guards.Count;
            reliefAt=Time.time;
            Shout(guards.FindAll(g=>g.Quick),"Тримайся, браття! Ми вже тут!");
        }
        void Count(string who,int n) { if(string.IsNullOrEmpty(who)) return; deeds.TryGetValue(who,out int had); deeds[who]=had+n; }

        // Nobody was there to see it. The better placed side has the better chance.
        void Decide()
        {
            var goal=PostNamed(war.goal);
            float chance=War.odds+War.balance*(war.posts.Length/2f-Posts(war.side));
            bool won=new System.Random(unchecked(worldSeed*13+war.count*7919)).NextDouble()<chance;
            // Nobody takes the king while there is nobody to see it.
            End(won && !Reigns(goal));
        }

        void End(bool won)
        {
            var goal=PostNamed(war.goal);
            bool throne=assault!=null;
            assault=null;
            guards.RemoveAll(t=>t.royal);
            if(throne && won)
            {
                war.freed=Seconds;
                Speak(king,WarTalk.King(WarTalk.Throne.Yield,war.count));
                foreach(var t in troops) if(t.royal) t.Leave(Spread(Within(0,24.5f)));
            }
            var side=war.side;
            var flag=SpotOf(goal);
            var post=PostOf(goal);
            var old=post.side;
            var seat=RealmOfSeat(goal);
            if(won) { post.side=side; post.realm=war.realm; }
            foreach(var f in Fighters)
            {
                bool joined=Joined(f), foe=Flag(f)!=side && angry.Contains(f.Key);
                bool there=joined || foe;
                if(there && !f.Gone && !ghost && Vector3.Distance(f.Place,flag)<War.sleep) Reward(f,goal,joined?won:!won,joined && captain==f.Key,throne);
                else Say(f,Fit(WarTalk.News(won?side:Flag(f)==side?side:old,goal.name,won?WarTalk.Event.Taken:Flag(f)==side?WarTalk.Event.Back:WarTalk.Event.Kept),goal));
            }
            if(!Hosted) Report(Fit(WarTalk.News(won?side:old,goal.name,won?WarTalk.Event.Taken:WarTalk.Event.Kept),goal));
            var stay=new List<Trooper>(won?party:guards);
            var go=new List<Trooper>(won?guards:party);
            // Those who are left on their feet keep the place, the others go home.
            var home=MusterOf(won?old:side);
            // Nobody stays by a banner that has been taken down.
            if(seat!=null && won) { go.AddRange(stay); stay.Clear(); }
            foreach(var t in go) t.Leave(Spread(Vector3.MoveTowards(t.transform.position,home,70)));
            if(!(throne && won)) Chatter(won?WarTalk.Moment.Won:WarTalk.Moment.Lost,won?party:go);
            if(throne && !won) Enthrone();
            war.next=Clock(Days,0)+War.every*86400+War.hourFrom*3600;
            // Who fought best, said to everybody who was there.
            if(war.joined.Length>1 && !ghost)
            {
                string first=""; int most=0;
                foreach(var k in war.joined) if(deeds.TryGetValue(k,out int n) && n>most) { most=n; first=k; }
                if(Fighters.Find(f=>f.Key==first) is {} hero) foreach(var f in Fighters) if(Joined(f)) Say(f,f==hero?"Сьогодні у війську говорять про вас  •  найбільше подвигів":$"Найславніший у бою:  {CallName(hero)}");
            }
            string words=speech;
            var who=speaker;
            party.Clear(); guards.Clear(); deeds.Clear(); angry.Clear(); way.Clear();
            war.stage=March.Peace; war.goal=war.realm=""; war.joined=Array.Empty<string>(); war.leader="";
            captain=""; order=WarOrder.Attack; ordered=ghost=false; stageFor=waited=holding=0;
            horn=false; reliefIn=reliefAt=0;
            speaker=who; speech=words;
            foreach(var t in stay) if(t.Stands) guards.Add(t);
            watchAt=guards.Count>0?goal:null;
            if(watchAt!=null) Settle(goal);
            if(seat!=null) { if(won) Fallen(seat); else Repelled(seat); }
            warRevision++;
            FolkRevision++;
            SaveSoon();
        }
        void Reward(Fighter f,Outpost goal,bool won,bool led,bool throne=false)
        {
            deeds.TryGetValue(f.Key,out int did);
            did=Mathf.Min(did,War.mostDeeds);
            int pay=throne?War.courtPay:War.pay;
            int coins=won?pay+War.perDeed*did+(led?pay/2:0):War.consolation+War.perDeed*did/2;
            if(!f.Bag.Add(Item.Coin,coins)) coins=0;
            var t=TiesOf(f.Key);
            // Nobody above a free community thanks its people.
            if(t!=null && Flag(f)!=Side.Free) Warm(RegardOf(t,Chief(f.Side)),(won?War.regard:War.regardLost)*Warmth(f));
            Deed(f,Course.Tactics,won?2:1);
            if(won) { PathOf(f.Key).marches++; if(throne && Flag(f)==war.side && Flag(f)!=Side.Crown && !Trophy(f.Key,Side.Crown)) { PathOf(f.Key).thrones|=1<<(int)Side.Crown; Say(f,"Трон короля, назавжди: "+GiftOf(Side.Crown)); } }
            Train(f,Skill.Melee,War.xp*(won?1:.5));
            bool theirs=Flag(f)==war.side;
            Say(f,Fit(won?theirs?throne?"Короля переможено! Двір ваш":$"Заставу «{goal.name}» взято":$"Заставу «{goal.name}» втримано":theirs?"Загін відступив":$"Заставу «{goal.name}» втрачено",goal)+(coins>0?$"  •  +{coins} монет":"")+(won?"  •  вам вірять більше":""));
        }

        // ------------------------------------------------------------ the guards
        Outpost watchAt;
        void Man(Outpost p)
        {
            foreach(var t in guards) if(t.Alive) t.Vanish();
            guards.Clear();
            watchAt=p;
            if(Reigns(p)) Enthrone(); else Dethrone();
            var side=PostOf(p).side;
            for(int i=0;i<Watchmen(p);i++)
            {
                if(Idle(side) is not {} t) break;
                t.Post(Spread(Station(p,i)),Outlook(p,i),false);
                guards.Add(t);
            }
            warRevision++;
        }
        // By the banner of a community stand its own men, and when it is attacked some neighbours come too.
        int Watchmen(Outpost p)=>RealmOfSeat(p) is {} d?Mathf.Min(5,d.guards+(war.goal==p.id && Marching && d.folds.Length>0?Commune.volunteers:0)):(Royal(p)?War.courtGuard:War.guard)+(Marching && war.goal==p.id?War.perPlayer*Mathf.Max(0,Comers-1):0);
        void Settle(Outpost p)
        {
            // One flag needs no more than the usual watch, the others go home.
            while(guards.Count>Watchmen(p)) { guards[^1].Leave(Spread(Vector3.MoveTowards(guards[^1].transform.position,MusterOf(PostOf(p).side),70))); guards.RemoveAt(guards.Count-1); }
            for(int i=0;i<guards.Count;i++)
            {
                guards[i].Attacks=false;
                guards[i].Hone(1,1,false);
                guards[i].Station(Spread(Station(p,i%Wards.Length)),Outlook(p,i),false,War.notices,War.leash);
            }
        }
        // Where they stand: metres to the right and to the front of the flag, and where they look.
        static readonly Vector3[] Wards={new(-2.6f,5.2f,0),new(2.6f,5.2f,0),new(-5.4f,-1.2f,-90),new(4.8f,-2.4f,120),new(0,-4.6f,180),new(0,4.2f,0),new(-3.8f,2.2f,-60),new(3.8f,2.2f,60)};
        Vector3 Outlook(Outpost p,int i)=>SpotOf(p)+Quaternion.Euler(0,p.turn+Wards[i%Wards.Length].z,0)*Vector3.forward*20;
        Vector3 Station(Outpost p,int i)=>Grounded(p.at)+Quaternion.Euler(0,p.turn,0)*new Vector3(Wards[i%Wards.Length].x+i/Wards.Length*1.3f,0,Wards[i%Wards.Length].y);
        IEnumerable<Outpost> Watched()
        {
            foreach(var p in War.posts) yield return p;
            foreach(var d in realms) if(d.guards>0) yield return SeatNamed(Seat+d.id);
        }
        // There are men on the post that somebody can see. On the others they are only in the book.
        void GuardTick()
        {
            if(war.stage==March.Fight) return;
            Outpost want=null;
            if(war.stage==March.Way && !ghost) want=PostNamed(war.goal);
            else
            {
                float near=War.wake;
                foreach(var p in Watched())
                    foreach(var f in Fighters)
                    {
                        if(f.Gone || f==Hero && !Hosted) continue;
                        float d=Vector3.Distance(f.Place,SpotOf(p));
                        if(d<near) { near=d; want=p; }
                    }
                if(want==null && watchAt!=null && Watched(SpotOf(watchAt),War.sleep)) want=watchAt;
            }
            if(want==watchAt) return;
            if(want==null) { Dethrone(); foreach(var t in guards) if(t.Alive) t.Vanish(); guards.Clear(); watchAt=null; return; }
            Man(want);
        }

        // ------------------------------------------------------------ what a soldier asks the host
        // The nearest enemy he may go for.
        internal Transform Foe(Trooper me)
        {
            if(me is Rover rover) return Prowl(rover);
            if(war.stage!=March.Fight || me.Notice<=0) return null;
            if(me.royal && !KingFights) return null;
            if(Truce) return me is King && KingFights?Fighters.Find(f=>f.Key==captain && !f.Gone && !f.Helpless)?.At:null;
            Transform best=null;
            float near=me.Notice;
            foreach(var t in me.Attacks?guards:party) if(t.Alive && t.gameObject.activeSelf && (t.Stands || Near(t.transform)<4)) Take(t.transform);
            foreach(var f in Fighters) if(!f.Spared && !f.Gone && Flag(f)!=me.side && (Joined(f) || angry.Contains(f.Key))) Take(f.At);
            return best;
            float Near(Transform t)=>Vector3.Distance(t.position,me.transform.position);
            void Take(Transform t)
            {
                float d=Near(t);
                if(d>=near || Vector3.Distance(t.position,me.Place)>me.Leash) return;
                near=d;
                best=t;
            }
        }
        internal Vector3 Rear(Trooper me)
        {
            Vector3 from=me.transform.position-me.transform.forward;
            if(me is Rover) return Spread(from-me.transform.forward*6);
            float near=float.MaxValue;
            foreach(var t in me.Attacks?guards:party) if(t.Stands) { float d=(t.transform.position-me.transform.position).sqrMagnitude; if(d<near) { near=d; from=t.transform.position; } }
            return Spread(me.transform.position+Vector3.Scale(me.transform.position-from,new Vector3(1,0,1)).normalized*8);
        }
        internal void Fell(Trooper t)
        {
            if(t is Rover rover) { Beaten(rover); return; }
            var friends=t.Attacks?party:guards;
            foreach(var x in friends) if(x!=t && x.Stands) x.Spirit.Shake(hunt.morale.friendFell*.6f,hunt.morale);
            foreach(var x in t.Attacks?guards:party) if(x.Stands) x.Spirit.Lift(hunt.morale.victory);
            if(t.Elder && !t.Attacks)
            {
                foreach(var x in guards) if(x.Stands) x.Spirit.Shake(War.elderFell,hunt.morale);
                foreach(var f in Fighters) if(Joined(f)) Say(f,"Старшина застави поліг  •  варта хитається");
            }
            foreach(var k in t.Hands) Count(k,2);
            warRevision++;
        }
        // Peace is peace: nobody is struck on the road, and never one's own.
        // A guest hears from the host whether there is a fight.
        internal bool MayStrike(Fighter f,Prey p)
        {
            if(p is not Trooper t) return true;
            if(t is Rover r) return Strikable(f,r);
            if(t.side==Flag(f) || Campaign.stage!=March.Fight) return false;
            // While two men settle it, the others keep their sabres down.
            if(Visiting) return warNews.court switch { 2=>false, 3=>t is King && warNews.leads, 4=>true, _=>!t.royal };
            if(Truce) return t is King && KingFights && f.Key==captain;
            return party.Contains(t) || guards.Contains(t);
        }
        public bool CanRaise(Trooper t)=>t is not Rover && !t.Alive && !t.Raised && t.side==MyFlag && Campaign.stage is March.Way or March.Fight;
        void Angered(Fighter f,Prey p) { if(p is Rover) return; if(p is Trooper && angry.Add(f.Key)) warRevision++; if(p is Trooper) Count(f.Key,1); }

        // A friend on the ground. A hand is enough once.
        string Raise(Fighter f,Trooper t)
        {
            if(t.Alive) return "Він на ногах";
            if(t.side!=Flag(f)) return null;
            if(!Marching) return "Його вже забирають свої";
            if(t.Raised) return "Йому треба до лікаря";
            t.Raise(War.lifted);
            Count(f.Key,2);
            warRevision++;
            Speak(t,"Дякую, брате. Стою.");
            return "Ви підняли товариша";
        }
        // When no enemy is by, they lift the players of their side.
        void NurseTick()
        {
            foreach(var t in troops) if(t.Tends && !lying.Exists(p=>p.who==t.Tends)) t.Tends=null;
            if(war.stage==March.Peace && guards.Count==0) return;
            foreach(var p in lying)
            {
                if(FighterOf(p) is not {} f || Array.Exists(troops,t=>t.Tends==p.who && t.Stands)) continue;
                Trooper best=null;
                float near=26;
                foreach(var t in troops)
                {
                    if(!t.Stands || t.side!=Flag(f) || t.Tends) continue;
                    float d=Vector3.Distance(t.transform.position,p.who.position);
                    if(d<near) { near=d; best=t; }
                }
                if(best) best.Tends=p.who;
            }
        }
        bool Tended(Plight p)=>Array.Exists(troops,t=>t.Tends==p.who && t.Stands && Beside(t.transform,p));
        bool Hopeful(Plight p)=>Array.Exists(troops,t=>t.Tends==p.who && t.Stands);

        // ------------------------------------------------------------ words
        void Speak(Trooper t,string text) { if(!t || string.IsNullOrEmpty(text)) return; speaker=t; speech=text; spokenAt=Time.time; warRevision++; }
        void Shout(List<Trooper> list,string text) => Speak(list.Find(t=>t.Stands),text);
        void Chatter(WarTalk.Moment when,List<Trooper> of=null)
        {
            of??=party;
            int at=unchecked(war.count*7+(int)(Time.time*3));
            var t=of.Count==0?null:of[(at&1023)%of.Count];
            if(t && t.Alive) Speak(t,WarTalk.Line(t.side,when,at));
        }
    }

    [Serializable] public sealed class WarLetter { public WarNews news=new(); public int who=-1; public string words=""; }
}


