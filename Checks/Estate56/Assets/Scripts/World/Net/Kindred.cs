using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Conclusion.AI;

namespace Conclusion.World
{
    [Serializable] public sealed class HouseholdRules
    {
        [Tooltip("A lot lies farther from the forest than the old yard, so its people go farther to work, metres from the chest")] public float workRange=130;
        [Tooltip("Neighbours come to somebody wounded from here. His own family comes from anywhere")] public float neighbours=60;
        [Tooltip("How hungry and how tired the relatives arrive")] public float food=75, rest=85;
        public string[] women={"Марта","Ганна","Уляна","Катерина","Мотря","Одарка","Христина","Параска","Олена","Меланка","Настя","Явдоха","Горпина","Килина","Софія","Тетяна"};
        public string[] men={"Данило","Степан","Гнат","Тиміш","Іван","Максим","Панас","Федір","Омелько","Петро","Семен","Юхим","Роман","Кіндрат","Яків","Тарас"};
    }
    // What everybody may know about a relative: who it is and where the home is.
    [Serializable] public sealed class KinCard { public string id="", called=""; public int lot, look; public bool woman; }
    // What only the head of the household is told.
    [Serializable] public sealed class KinNews { public PersonData who=new(); public string doing=""; public int act, mode; public float spirit; public bool busy; }
    [Serializable] public sealed class KinLetter { public KinNews[] list={}; }

    // The families of the players. LOGIC P3: a household is a player and two relatives. Nobody is hired and nobody is replaced here.
    public sealed partial class HamletServer
    {
        [Header("Families of the players")] public GameObject kinsman;
        public CharacterOutfit[] women=Array.Empty<CharacterOutfit>(), men=Array.Empty<CharacterOutfit>();
        HouseholdRules Homes=>farm.home;
        public int KinRevision { get; private set; }

        // The relatives of the player at this computer. Everybody else's are only neighbours.
        public Relative[] Household
        {
            get
            {
                int now=KinRevision*4096+EstateRevision;
                if(own!=null && now==ownSeen) return own;
                ownSeen=now;
                var list=Array.FindAll(family,r=>Visiting?MyHome>=0 && r.Lot==MyHome:Ours(r.Lot));
                // The same people stay the same list, or a talk would break off whenever somebody settles far away.
                if(own==null || !System.Linq.Enumerable.SequenceEqual(own,list)) own=list;
                return own;
            }
        }
        Relative[] own;
        int ownSeen;

        internal static string KeyOf(string player)=>"guest-"+player;
        string HouseholdOf(int lot)=>lot==HomeLot?Owner:lot<0?Commons:KeyOf(EstateAt(lot)?.Owner);
        // Whoever leads this household and is here now, or null.
        Fighter MasterOf(int lot)
        {
            var key=HouseholdOf(lot);
            return key==Owner?Hosted?Hero:null:Visitors.Find(v=>v.Key==key)?.Fighter;
        }
        // The store where a household eats and where its people come back to.
        public WorldSite Hearth(int lot)=>lot<0?Pantry:Array.Find(sites,s=>s.kind==SiteKind.Pantry && s.Lot==lot) ?? Pantry;
        // The same seen from outside: whoever lives in a room has his home where the door is.
        internal Vector3 HomeSpot(int lot)=>Lands.IsRoom(lot) && !Visiting?Porch(lot):Hearth(lot).access.position;
        public WorldSite[] FieldsOf(int lot)
        {
            if(lot<0) { var own=StripsOf(lot).ToArray(); return own.Length==0?Fields:Fields.Concat(own).ToArray(); }
            var list=new List<WorldSite>();
            foreach(var f in Croplands()) if(f.Lot==lot) list.Add(f);
            list.AddRange(StripsOf(lot));
            return list.ToArray();
        }
        // The player these people listen to. Null while he is away.
        internal Fighter LeaderOf(Relative r)=>Visiting?MyHome>=0 && r.Lot==MyHome?Hero:null:r.Household==Owner?Hosted?Hero:null:Fighters.Find(f=>f.guest && f.Key==r.Household);
        internal bool Present(Relative r,float range)=>LeaderOf(r) is {} f && Vector3.Distance(f.Place,r.transform.position)<=range;
        public string FamilyOf(Relative r)=>EstateAt(r.Lot)?.Name;

        // ------------------------------------------------------------ coming to live here
        // Two relatives come through the gate with their beds. An older world gets them when it is opened.
        void MoveIn(int lot)
        {
            if(!kinsman || !land || EstateAt(lot)==null || Array.Exists(family,r=>r.Lot==lot)) return;
            var l=land.At(lot);
            var bed=Array.Find(farm.build.list,b=>b.station && b.kind==SiteKind.Bed);
            for(int have=CountOf(bed,lot);bed!=null && have<2 && !Lands.IsRoom(lot);have++)
                if(Room(lot,bed) is {} place) Open(Put(bed,bed.id+"-"+(++built),place.at,place.turn,Seconds,Seconds,lot)); else break;
            var dice=new System.Random(unchecked(worldSeed*131+lot*7919));
            for(int i=0;i<2;i++)
            {
                bool woman=i==0;
                var way=new Vector3(l.inward.x,0,l.inward.y);
                var at=Lands.IsRoom(lot)?Lands.CellOf(lot)+new Vector3(i*1.6f-.8f,0,-.6f):new Vector3(l.gate.x,0,l.gate.y)+way*(1-i*1.4f)+Vector3.Cross(Vector3.up,way)*(i*1.2f-.6f);
                var r=Bring(KinName(lot,i),FreshName(woman,dice),lot,FreshFace(woman,lot),woman,at);
                r.job=woman?SiteKind.Berries:SiteKind.Timber;
                r.initialFood=Homes.food;
                r.initialEnergy=Homes.rest;
                r.transform.rotation=Quaternion.LookRotation(way==Vector3.zero?Vector3.forward:way);
                Enlist(r,Lands.IsRoom(lot)?2+family.Length*2+i:2+lot*2+i,null);
                // First home, then to work.
                Order(r.Household,r,"Retreat");
            }
            SaveSoon();
        }
        string KinName(int lot,int i) { string id=$"kin-{lot+1}-{i+1}"; for(int n=2;Array.Exists(family,r=>r.id==id);n++) id=$"kin-{lot+1}-{i+1}-{n}"; return id; }
        string FreshName(bool woman,System.Random dice)
        {
            var pool=woman?Homes.women:Homes.men;
            int first=dice.Next(pool.Length);
            for(int i=0;i<pool.Length;i++) { var n=pool[(first+i)%pool.Length]; if(!Array.Exists(family,r=>r.Name==n)) return n; }
            return pool[first];
        }
        int FreshFace(bool woman,int lot)
        {
            int n=Mathf.Max(1,(woman?women:men).Length);
            for(int i=0;i<n;i++) if(!Array.Exists(family,r=>r.Lot>=0 && r.feminine==woman && r.Look==(lot+i)%n)) return (lot+i)%n;
            return lot%n;
        }

        Relative Bring(string id,string called,int lot,int look,bool woman,Vector3 at)
        {
            if(land && land.ground) at=land.Rest(at); if(NavMesh.SamplePosition(at,out var ground,6,NavMesh.AllAreas)) at=ground.position;
            var g=Instantiate(kinsman,at,Quaternion.identity,transform);
            g.name=id;
            var r=g.GetComponent<Relative>();
            r.id=id;
            r.called=called;
            r.feminine=woman;
            r.Lot=lot;
            r.Look=look;
            r.Household=HouseholdOf(lot);
            var list=woman?women:men;
            if(list.Length>0) g.GetComponent<VillagerPose>().visual.Apply(list[Mathf.Abs(look)%list.Length]);
            Array.Resize(ref family,family.Length+1);
            family[^1]=r;
            KinRevision++;
            return r;
        }
        // CHECK COPY ONLY (47U): many relatives with real minds to weigh them. They live at the lots of the map, twenty at each if need be.
        internal void Populate(int n)
        {
            var dice=new System.Random(47);
            var free=new List<int>();
            for(int i=0;i<land.lots.Length;i++) if(!Taken(i) && EstateAt(i)==null) { free.Add(i); var e=Found(i,"bot"+(free.Count-1),"Рід "+free.Count); PlaceChest(i); e.Store.Add(Item.Food,50); }
            if(free.Count==0) return;
            for(int i=0;i<n;i++)
            {
                int lot=free[i%free.Count];
                var l=land.lots[lot];
                var r=Bring("trial-"+i,FreshName(i%2==0,dice),lot,i,i%2==0,new Vector3(l.at.x+dice.Next(-8,9),0,l.at.y+dice.Next(-8,9)));
                r.job=i%2==0?SiteKind.Berries:SiteKind.Timber;
                r.initialFood=Homes.food;
                r.initialEnergy=Homes.rest;
                Enlist(r,2+i,null);
            }
        }
        void Enlist(Relative r,int index,PersonData past)
        {
            r.Spawn(this,1648+index,past);
            scheduler.Register(r.Brain);
            if(past!=null) Resume(r,past);
        }
        // After the homesteads and their buildings are back.
        void RestoreKin(SaveData d)
        {
            if(d!=null && kinsman)
                foreach(var p in d.family)
                {
                    int lot=p.estate-1;
                    if(lot<0 || EstateAt(lot)==null || Array.Exists(family,r=>r.id==p.id) || Array.FindAll(family,r=>r.Lot==lot).Length>=2) continue;
                    Enlist(Bring(p.id,p.called,lot,p.look,p.woman,p.at),2+lot*2+(p.woman?0:1),p);
                }
            foreach(var e in estates.ToArray()) MoveIn(e.Lot);
        }

        // A free piece of the lot, the nearest one behind the chest, with a way to it.
        (Vector3 at,float turn)? Room(int lot,Buildable b)
        {
            var l=land.At(lot);
            var chest=Hearth(lot);
            var from=chest.Lot==lot?chest.transform.position:new Vector3(l.at.x,0,l.at.y);
            var deep=new Vector3(l.inward.x,0,l.inward.y).normalized;
            if(deep==Vector3.zero) deep=Vector3.forward;
            var side=Vector3.Cross(Vector3.up,deep);
            float turn=Mathf.Atan2(deep.x,deep.z)*Mathf.Rad2Deg;
            var way=Quaternion.Euler(0,turn,0);
            var half=b.size*.5f;
            var places=new List<Vector2>();
            for(float x=-14;x<=14;x+=1.75f) for(float z=-14;z<=14;z+=1.75f) places.Add(new Vector2(x,z));
            // Rather beside the chest than far behind it, rather behind it than in front of it.
            float Cost(Vector2 p)=>Mathf.Abs(p.x)+Mathf.Abs(p.y-1.75f)*1.5f+(p.y<0?6:0);
            places.Sort((p,q)=>Cost(p).CompareTo(Cost(q)));
            Physics.SyncTransforms();
            foreach(var p in places)
            {
                var at=from+side*p.x+deep*p.y;
                if(land && land.ground) at=land.Rest(at); else at.y=0;
                bool inside=true;
                for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2) inside&=l.Holds(at+way*new Vector3(half.x*x,0,half.z*z),.5f);
                // Before the door of a house, not under its roof.
                var door=at+way*Vector3.back*(b.look.GetComponent<House>()?half.z+.9f:b.access);
                if(!inside || !l.Holds(door,.5f) || Physics.CheckBox(at+Vector3.up*(half.y+.15f),new Vector3(half.x+.45f,half.y,half.z+.45f),way,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) continue;
                if(buildings.Exists(x=>Building.Over(at,way,b.size+new Vector3(.9f,0,.9f),x) || x.Rule.station && (x.Closest(door)-door).sqrMagnitude<.3f)) continue;
                if(Array.Exists(sites,s=>s.Lot==lot && Blocks(s.access.position)) || buildings.Exists(x=>x.Lot==lot && x.Site && Blocks(x.Site.access.position))) continue;
                if(!NavMesh.SamplePosition(door,out _,.35f,NavMesh.AllAreas)) continue;
                return (at,turn);
                bool Blocks(Vector3 entry) { var q=Quaternion.Inverse(way)*(entry-at); return Mathf.Abs(q.x)<half.x+.7f && Mathf.Abs(q.z)<half.z+.7f; }
            }
            return null;
        }

        // The player is gone: nobody follows him or stands guard for him any longer. Everyday work goes on.
        void Dismiss(string household)
        {
            foreach(var r in family)
            {
                if(r.Household!=household || r.Brain==null) continue;
                r.Listening=false;
                if(r.Brain.Orders.Get(Conclusion.AI.Kind.Situational)?.Target is MoveTarget) Order(household,r,"Resume");
            }
        }

        // ------------------------------------------------------------ wishes of the guests
        Relative OwnKin(Visitor v,string id)=>Array.Find(family,r=>r.id==id && r.Household==v.Key && r.Lot>=0);
        internal string ServeOrder(Visitor v,string id,string key)
        {
            var r=OwnKin(v,id);
            if(!r) return "Це не ваша родина";
            if(v.Fighter.Helpless) return "Ви поранені";
            var no=Order(v.Key,r,key);
            return no==null?null:r.Name+":  "+no;
        }
        internal string ServeTalk(Visitor v,string id,byte topic)
        {
            var r=OwnKin(v,id);
            if(!r || topic>(byte)Topic.Praise) return null;
            if(Talk(v.Key,r,(Topic)topic)) r.SpeakUntil=Time.time+3.2f;
            return null;
        }
        internal string ServeGift(Visitor v,string id,Item item)
        {
            var r=OwnKin(v,id);
            return !r || (uint)item>=(uint)Item.Count?"Зараз не вийде":Gift(v.Key,r,item);
        }
        internal string ServeAttend(Visitor v,string id,bool on) { var r=OwnKin(v,id); if(r) Attend(v.Key,r,on); return null; }

        // ------------------------------------------------------------ telling the guests
        KinCard[] Cards() => Array.ConvertAll(Array.FindAll(family,r=>r.Lot>=0),r=>new KinCard{id=r.id,called=r.called,lot=r.Lot,look=r.Look,woman=r.feminine});
        // Whole numbers, so that a letter goes only when something has really changed.
        internal KinLetter News(Visitor v)
        {
            var list=new List<KinNews>();
            foreach(var r in family)
            {
                if(r.Lot<0 || r.Household!=v.Key || r.Brain==null) continue;
                var p=Portray(r);
                p.at=p.post=default;
                p.turn=0;
                p.satiety=Mathf.Round(p.satiety); p.energy=Mathf.Round(p.energy); p.health=Mathf.Ceil(p.health); p.social=Mathf.Round(p.social);
                p.mood=Mathf.Round(p.mood); p.everyday=Mathf.Round(p.everyday*10)/10; p.deep=Mathf.Round(p.deep*10)/10;
                p.lastTalk=0;
                p.learnLeft=Math.Ceiling(p.learnLeft/300)*300;
                Trim(p.skills);
                list.Add(new KinNews{who=p,doing=StateOf(r),act=(int)r.Brain.Current,mode=(int)r.State.ActivityMode,spirit=Mathf.Round(r.Spirit.Value),busy=r.Quarry});
            }
            return new KinLetter{list=list.ToArray()};
        }
        static void Trim(SkillData s)
        {
            static double Tenth(double v)=>Math.Round(v,1);
            s.farming=Tenth(s.farming); s.mining=Tenth(s.mining); s.survival=Tenth(s.survival); s.shooting=Tenth(s.shooting); s.crafting=Tenth(s.crafting); s.melee=Tenth(s.melee);
            s.drill=0;
            s.unfinished=Array.Empty<Amount>();
        }

        // ------------------------------------------------------------ on the guest's computer
        // Newcomers are added at the end and nobody leaves, so a number means the same person on both computers.
        void SeeKin(KinCard[] list)
        {
            foreach(var c in list)
            {
                if(Array.Find(family,r=>r.id==c.id) is {} known) { if(known.Lot!=c.lot) { known.Lot=c.lot; known.Household=HouseholdOf(c.lot); KinRevision++; } continue; }
                var r=Bring(c.id,c.called,c.lot,c.look,c.woman,Vector3.zero);
                r.Spawn(this,1648,null);
                r.Agent.enabled=false;
                r.gameObject.AddComponent<Puppet>();
                r.gameObject.SetActive(false);
            }
            if(Link.Current) Link.Current.Gather();
        }
        internal void Own(KinLetter letter)
        {
            foreach(var n in letter.list)
            {
                var r=Array.Find(family,x=>x.id==n.who.id);
                if(!r || r.State==null) continue;
                var p=n.who;
                r.State=new NPCNeedsState(r.id,p.satiety,p.energy,p.health,p.social,(NPCActivityMode)Mathf.Clamp(n.mode,0,(int)NPCActivityMode.Downed));
                if(Enum.TryParse(p.job,out SiteKind job)) r.job=job;
                r.Collected=p.collected;
                r.Told=n.doing;
                r.seen=(Act)n.act;
                r.hunts=n.busy;
                r.Spirit.Reset(Mathf.Clamp(n.spirit,0,100));
                Reopen(r,p);
                Shape(r,0,p);
                Unpack(p.skills,r.Skills);
            }
        }

        // ------------------------------------------------------------ what a relative is doing, in words
        public string Doing(WorldSite s,Relative r=null)
            => (s.Plot==null?Labels.Resource(s):Labels.PhaseName(s.Plot.Stage))+"  "+TimeLeft(s,r);

        public string StateOf(Relative r)
        {
            // Somebody else decides over there and says how it goes.
            if(Visiting) return r.Told ?? "";
            if(r.Plight.Down) return r.Plight.Help>0?"Стає на ноги":r.feminine?"Поранена, потребує допомоги":"Поранений, потребує допомоги";
            if(r.Tending) return "Допомагає пораненому";
            if(r.Rescuing) return "Біжить на допомогу";
            if(r.Listening) return "Слухає вас";
            if(r.Defending && r.Quarry is Bandit b) return r.Spirit.Flees || Weak(r)?"Рятується":Awaits(r,b)?"Стає на захист скрині":"Б’ється";
            if(r.Defending) return "Захищає вас";
            if(r.Quarry) return (r.Aiming?"Цілиться в ":"Вистежує ")+r.Quarry.Victim;
            if(r.Reading && r.Learns is {} book) return $"Читає: {Labels.Name(book).ToLower()}, {Mathf.FloorToInt(ReadShare(r)*100)}%";
            if(r.Keeps) return r.Keeps.kind==SiteKind.School?"Веде урок":"Стоїть за прилавком";
            if(r.ActiveSite) return Doing(r.ActiveSite,r);
            if(r.Doing!=null) return r.Doing;
            if(r.State.ActivityMode==NPCActivityMode.Sleeping)
                return "Спить  "+Eta((needsConfig.Thresholds.EnergyTarget-r.State.Energy)*3600/needsConfig.EnergySleepRecovery);
            if(r.Brain==null) return "";
            return r.Brain.Current switch
            {
                Act.Eat=>"Іде їсти", Act.Sleep=>"Іде спати", Act.Work=>r.job==SiteKind.Learn?"Іде читати":r.job==SiteKind.Supply?"Дбає про будову":"Іде до роботи",
                Act.Guard=>"Охороняє", Act.Escort=>"Іде за вами", Act.Retreat=>"Повертається",
                Act.Wander=>"Прогулюється", Act.Idle=>"Відпочиває", Act.Inspect=>"Оглядає двір", Act.Socialize=>"Розмовляє",
                _=>r.Problem??"Вільний час"
            };
        }
    }
}

