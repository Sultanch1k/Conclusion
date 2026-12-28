using System;
using System.Collections.Generic;
using UnityEngine;
using Conclusion.AI;

namespace Conclusion.World
{
    // What a guest keeps in this world. It stays with the host's save and waits for the guest to come back.
    [Serializable] public sealed class GuestData
    {
        public string id, name, hand;
        public Vector3 at;
        public Amount[] bag={};
        public SkillData skills=new();
        public int trade;
        // Added later. Below zero means the file has none of this.
        public float health=-1;
        public bool worn;
        public float armour=1, load=1, satiety=80;
        // How he looks. The same every time he comes.
        public int look=-1;
        // What he has promised to the village. The hours in these tasks are the time that is left.
        public Quest[] quests={};
        public float reputation=-1;
        public int questsDone;
        // Real seconds of rest and of a good dinner that are left.
        public float fresh, freshGain, full;
        // What is left of a sharp edge, and how the families of the settlement regard him.
        public float keen;
        public Regard[] regards={};
        public StudyData study=new();
        // Whose subject he is, see Side.
        public byte side;
        // What is left of his tools, see Gear.Worn.
        public float[] tools={};
    }

    // The guest's own things as they are sent to him.
    [Serializable] public sealed class Purse
    {
        public GuestData own=new();
        public string work;
        public MarketData market=new();
        public int revision;
        public DealView deal=new();
        public int life, faint, hurts;
        public string bed="";
        // Where he sits or lies, whether he eats there, and the strength he has gathered at home.
        public string seat="";
        public bool dines;
        public float waits, help, liftShare;
        public string lifts="";
        // His homestead: the number of the lot, the size of the store and what lies in it.
        public int lot=-1, room=1;
        public Amount[] store={};
        public string[] rungs={};
        // Where robbers are now: the number of the lot, -1 is the old yard, -2 nowhere.
        public int raid=-2;
    }

    // Work and trade of the guests. The guest only asks, everything is counted here.
    public sealed partial class HamletServer
    {
        internal readonly List<Visitor> Visitors=new();
        readonly List<GuestData> absent=new();
        // Answers are a little late, so the host allows one more step than on his own screen.
        const float Late=.6f;

        internal Visitor Admit(string id,string name,int slot,Side side=Side.Host)
        {
            int at=absent.FindIndex(g=>g.id==id);
            var past=at<0?null:absent[at];
            if(at>=0) absent.RemoveAt(at);
            var v=Welcome(slot,past!=null && past.look>=0?past.look:FreshLook(id),past!=null?past.at:Doorstep(side),true).GetComponent<Visitor>();
            v.Id=id;
            v.Name=name;
            v.Slot=slot;
            v.Key=KeyOf(id);
            v.Bag=new Stock(farm.bag,farm.stack,true);
            // Whoever comes back is who he was. Only an oath changes that.
            v.Fighter.Side=past!=null?(Side)past.side:side;
            if(past==null)
            {
                v.Bag.Add(Item.Axe,1);
                v.Bag.Add(Item.Coin,farm.coins);
            }
            else
            {
                // First the course that makes the backpack bigger, then what lies in it.
                v.Study=Revive(past.study);
                Apply(v.Fighter);
                Fill(v.Bag,past.bag);
                Unpack(past.skills,v.Skills);
                v.Trade[0]=past.trade;
                if(past.health>=0) v.Health=past.health;
                // Whoever left the game lying is found where he lay.
                if(v.Health<=0) Fall(v.Plight);
                v.Fighter.wears=past.worn;
                v.Fighter.ArmourLeft=past.armour;
                v.Fighter.Load=past.load;
                v.Fighter.Fresh=past.fresh;
                v.Fighter.FreshGain=past.freshGain;
                v.Fighter.Full=past.full;
                v.Fighter.Satiety=Mathf.Clamp(past.satiety,0,100);
                v.Fighter.Keen=past.keen;
                v.Fighter.Tools=past.tools;
                Unpack(past.regards,v.Ties);
                v.Grip=Known(past.hand,out var held)?held:Item.Count;
            }
            v.Fighter.graceUntil=Time.time+hunt.graceSeconds;
            UnpackErrands(past,v);
            Visitors.Add(v);
            Repost();
            if(EstateOf(v) is {} e && e.Name!=name) { e.Name=name; EstateRevision++; }
            Fighters.Add(v.Fighter);
            SaveSoon();
            return v;
        }

        // Nobody else here looks like this, as long as there are looks enough. The host keeps the first one.
        int FreshLook(string id)
        {
            for(int look=Hosted?1:0;look<Looks;look++)
                if(!Visitors.Exists(v=>v.Look==look) && !absent.Exists(g=>g.look==look)) return look;
            int sum=0;
            foreach(char c in id) sum=(sum*31+c)&0xffff;
            return sum%Looks;
        }

        internal void Farewell(Visitor v)
        {
            if(!v || !Visitors.Remove(v)) return;
            Fighters.Remove(v.Fighter);
            GetUp(v.Fighter);
            StandUp(v.Fighter);
            Quit(v);
            Halt(v);
            lying.Remove(v.Plight);
            if(nursing==v.Plight) nursing=null;
            foreach(var o in Visitors) if(o.Nursing==v.Plight) o.Nursing=null;
            absent.Add(Pack(v));
            Repost();
            Dismiss(v.Key);
            Destroy(v.gameObject);
            SaveSoon();
        }

        GuestData Pack(Visitor v)
        {
            var d=PackSelf(v);
            PackErrands(v,d);
            d.regards=Pack(v.Ties);
            return d;
        }
        static GuestData PackSelf(Visitor v)=>new(){id=v.Id,name=v.Name,at=v.transform.position,hand=v.InHand==Item.Count?"":v.InHand.ToString(),
            bag=List(i=>v.Bag[i]),skills=Pack(v.Skills),trade=v.Trade[0],health=v.Health,
            worn=v.Fighter.wears,armour=v.Fighter.ArmourLeft,load=v.Fighter.Load,look=v.Look,fresh=v.Fighter.Fresh,freshGain=v.Fighter.FreshGain,full=v.Fighter.Full,satiety=v.Fighter.Satiety,keen=v.Fighter.Keen,study=v.Study.Copy(),side=(byte)v.Fighter.Side,tools=v.Fighter.Tools};
        GuestData[] CaptureGuests()
        {
            var all=new List<GuestData>(absent);
            foreach(var v in Visitors) all.Add(Pack(v));
            return all.ToArray();
        }
        void RestoreGuests(SaveData d) { absent.Clear(); absent.AddRange(d.guests); }

        // The world for a guest's eyes: without the host's stores and without the identities of others.
        internal SaveData Postcard()
        {
            var d=Capture();
            d.guests=Array.Empty<GuestData>();
            d.bag=d.store=Array.Empty<Amount>();
            d.hero=new HeroData{at=d.hero.at,health=100};
            d.home=0;
            d.quests=Array.Empty<Quest>();
            d.asked=Array.Empty<Asked>();
            d.reputation=-1;
            d.questsDone=0;
            d.study=new StudyData();
            // Who has joined and who belongs where is told without anybody's key.
            d.realms=Array.Empty<RealmData>();
            d.war=new WarData{posts=Array.ConvertAll(war.posts,p=>new PostData{id=p.id,side=p.side}),next=war.next,count=war.count};
            d.packs=CapturePacks(false);
            d.folk=CaptureFolk(null);
            d.estates=CaptureEstates(false);
            d.sites=CaptureSites(false);
            // Which trees are cut and who lives here comes with the letter about the land, and how they feel is for their own family.
            d.family=Array.Empty<PersonData>();
            return d;
        }

        internal Purse Describe(Visitor v)
        {
            var p=new Purse{own=PackSelf(v),work=v.Work?v.Work.name:"",market=Market.Capture(),revision=Market.Revision,deal=ViewOf(v),life=(int)v.Plight.State,waits=Mathf.Round(v.Plight.For),help=v.Plight.Help};
            p.own.health=Mathf.Round(v.Health);
            p.own.armour=Mathf.Ceil(v.Fighter.ArmourLeft*20)/20;
            p.own.load=Mathf.Floor(v.Fighter.Load*4)/4;
            for(int i=0;i<p.own.tools.Length;i++) p.own.tools[i]=Mathf.Ceil(p.own.tools[i]*50)/50;
            p.faint=(int)v.Fighter.faint;
            p.hurts=v.Fighter.Harmed;
            p.bed=v.Fighter.bed?v.Fighter.bed.name:"";
            p.seat=v.Fighter.Seat?v.Fighter.Seat.name:"";
            p.dines=v.Fighter.dines;
            // He counts the seconds himself, a letter only sets him right.
            p.own.fresh=Mathf.Ceil(v.Fighter.Fresh/15)*15;
            p.own.full=Mathf.Ceil(v.Fighter.Full/15)*15;
            p.own.satiety=Mathf.Ceil(v.Fighter.Satiety/2)*2;
            p.own.keen=Mathf.Ceil(v.Fighter.Keen/15)*15;
            p.own.study=Rounded(v.Study);
            if(v.Nursing!=null) { p.lifts=CallName(v.Nursing); p.liftShare=v.Nursing.Help/hunt.reviveSeconds; }
            p.raid=Raiding?RaidLot:Nowhere;
            if(EstateOf(v) is {} home) { p.lot=home.Lot; p.room=home.Store.Capacity; p.store=List(i=>home.Store[i]); p.rungs=home.Rungs; }
            p.own.id="";
            // The place comes with every picture anyway.
            p.own.at=default;
            p.market.experience=v.Trade[0];
            return p;
        }

        static bool Beside(Visitor v,WorldSite s,float spare)=>s && s.isActiveAndEnabled && s.Away(v.transform.position,out _)<v.Host.interactionRange+spare;
        internal void Halt(Visitor v)
        {
            if(v.Work) v.Work.Release(v.Key,Act.Work);
            v.Work=null;
            v.Hews=false;
        }

        // Fields, stores and workshops belong to the household of the host. The forest and the rocks belong to nobody.
        internal string Serve(Visitor v,string place)
        {
            var s=SiteNamed(place);
            if(v.Fighter.Helpless) return "Ви поранені";
            var wounded=lying.Find(p=>FigureOf(p)==place);
            if(wounded!=null)
            {
                if(!Beside(v.transform,wounded)) return "Підійдіть ближче";
                if(v.Nursing==wounded) { v.Nursing=null; return "Допомогу перервано"; }
                Halt(v);
                v.Nursing=wounded;
                return "Допомагаєте:  "+CallName(wounded);
            }
            var game=Array.Find(wild,w=>Ticket(w.transform)==place);
            if(game) return !game.gameObject.activeSelf || Vector3.Distance(v.transform.position,game.transform.position)>=interactionRange+Late?"Підійдіть ближче":TakeCarcass(v.Fighter,game);
            var pack=Packs.Find(b=>b.name==place);
            if(pack) return Vector3.Distance(v.transform.position,pack.transform.position)<interactionRange+Late?Collect(pack,v.Fighter):"Підійдіть ближче";
            if(buildings.Find(b=>b.name==place) is {} plan && ByHand(plan)) return ServeSupply(v,place);
            if(!Beside(v,s,Late)) return "Підійдіть ближче";
            // Anybody may have a rest on somebody's bench.
            if(s.kind==SiteKind.Seat) return Settle(v.Fighter,s);
            if(s.Lot>=0 && !Holds(v,s)) return "Це садиба гравця "+(EstateAt(s.Lot)?.Name ?? "");
            if(s.Lot>=0)
                return s.Plot!=null?Till(v,s):s.kind switch { SiteKind.Bed or SiteKind.Seat=>Settle(v.Fighter,s), SiteKind.Pantry=>"Ваша скриня", _=>Labels.Station(s.kind) };
            if(s.kind==SiteKind.Hive) return "Це чужа пасіка";
            if(s.Product==Item.Count) return Hosted && HomeLot<0?"Це належить господарю":"Це належить громаді";
            if(v.Work==s) { Halt(v); return "Роботу призупинено"; }
            Halt(v);
            StandUp(v.Fighter);
            v.Nursing=null;
            if(!v.Bag.Fits(Yield(s,v.Fighter),1)) return "Немає місця";
            if(Gear.Lacks(s.kind,ToolFor(s,v.Fighter)) is {} lacks) return lacks;
            if(!s.TryReserve(v.Key,Act.Work,out var reason)) return reason;
            v.Work=s;
            return "Збір ресурсу • "+s.units;
        }
        internal string Serve(Visitor v,Item hold)
        {
            if(v.Fighter.Helpless) return "Ви поранені";
            if(hold!=Item.Count && v.Bag[hold]==0) return "Немає в наплічнику";
            v.Fighter.Drawing=false;
            v.Grip=hold;
            return null;
        }
        // Weapons of the guests. What cannot be done now is simply not done, the next letter tells how things are.
        internal string ServeDraw(Visitor v,bool on) { Draw(v.Fighter,on); return null; }
        internal string ServeRelease(Visitor v,Vector3 way)
        {
            if(Sound(way)) { v.Fighter.AimWay=way.normalized; Release(v.Fighter); }
            return null;
        }
        internal string ServeSwing(Visitor v) { Swing(v.Fighter); return null; }
        internal string ServeEat(Visitor v) { Eat(v.Fighter); return null; }
        internal string ServeDrop(Visitor v,Item item,int n)
        {
            if(v.Fighter.Helpless) return "Ви поранені";
            return PutDown(v.Fighter,item,n)?"Викинуто:  "+Labels.Name(item)+(n>1?" ×"+n:""):"Немає в наплічнику";
        }
        internal string ServeWear(Visitor v,bool on) => Wear(v.Fighter,on)?null:"Броні немає в наплічнику";
        // How a guest names the thing in front of him. Animals share their names, so they go by number.
        internal string Ticket(Transform t)=>t.TryGetComponent<Prey>(out var p)?"wild "+Array.IndexOf(wild,p):t.name;
        internal string Serve(Visitor v,int index,bool buy,int quantity,int revision)
        {
            if(v.Fighter.Helpless) return "Ви поранені";
            if(!Beside(v,trader,Late)) return "Підійдіть до прилавка";
            if((uint)index>=marketConfig.goods.Length) return "Такого товару немає";
            int sum=Market.Quote(index,buy,quantity,v.Trade);
            int tax=buy?TaxOn(sum,WellState):0;
            var error=Market.Exchange(v.Bag,v.Bag,index,buy,quantity,revision,v.Trade,tax);
            if(error!=null) return error;
            Collect(WellState,tax);
            Dealt(v.Fighter,buy,sum);
            SaveSoon();
            return $"{Labels.Name(marketConfig.goods[index].item)} ×{quantity}:  {(buy?"−":"+")}{sum+tax} монет";
        }

        void GuestTick(Visitor v,double elapsed)
        {
            var s=v.Work;
            if(!s) return;
            if(!s.Holds(v.Key,Act.Work) || !Beside(v,s,Late)) { Halt(v); return; }
            elapsed*=Vigour(v.Fighter,s);
            if(s.Plot!=null) { TillTick(v,s,elapsed*farm.workPace); return; }
            // Whoever has put the axe away does not chop any more.
            if(v.Hews && !Suits(v.InHand,s)) { Halt(v); return; }
            void End(string why) { Halt(v); if(Link.Current) Link.Current.Note(v,why); }
            var gives=Yield(s,v.Fighter);
            if(!v.Bag.Fits(gives,1)) { End("Немає місця"); return; }
            if(Gear.Lacks(s.kind,ToolFor(s,v.Fighter)) is {} lacks) { End(lacks); return; }
            elapsed=Hands(elapsed)*farm.workPace;
            var skill=SkillOf(s.kind);
            int before=farm.Level(v.Skills.xp[(int)skill]);
            v.Skills.xp[(int)skill]+=elapsed/3600*farm.xpPerHour;
            int now=farm.Level(v.Skills.xp[(int)skill]);
            if(now!=before && Link.Current) Link.Current.Note(v,"Ви  •  "+Labels.Name(skill)+": рівень "+now);
            ref double part=ref v.Skills.fraction[(int)gives];
            part+=RateOf(s,v.Skills,16,null,ToolFor(s,v.Fighter))*elapsed/3600*Tempo(v.Fighter);
            if(part<1-1e-9) return;
            if(!s.Extract(v.Key,v.Bag,gives)) { End("Немає місця"); return; }
            part=Math.Max(0,part-1);
            if(Link.Current) Link.Current.Note(v,"+1  "+Labels.Name(gives)+"  •  наплічник");
            Blunt(v.Fighter,s.kind);
            if(s.units==0) Halt(v);
        }

        // ------------------------------------------------------------ on the guest's computer
        float roseAt=-1;
        internal void Own(Purse p)
        {
            told=p.deal;
            Health=Mathf.Clamp(p.own.health,0,hunt.health);
            if(p.hurts>Hero.Harmed) { Drawing=false; Hero.lastHarm=Time.time; }
            Hero.Harmed=p.hurts;
            Hero.wears=p.own.worn;
            if(p.own.side<=(byte)Side.Crown) Hero.Side=(Side)p.own.side;
            Hero.ArmourLeft=p.own.armour;
            Hero.Tools=p.own.tools;
            if(Mathf.Abs(Hero.Load-p.own.load)>.3f) Hero.Load=p.own.load;
            if(p.faint!=(int)Hero.faint) Hero.Next((Faint)Mathf.Clamp(p.faint,0,3));
            Hero.bed=string.IsNullOrEmpty(p.bed)?null:Array.Find(sites,s=>s.name==p.bed);
            // Whoever has just got up does not fall back because of an older letter.
            if(string.IsNullOrEmpty(p.seat) || Time.time>roseAt+.7f) Hero.Seat=string.IsNullOrEmpty(p.seat)?null:Array.Find(sites,s=>s.name==p.seat);
            Hero.dines=p.dines;
            if(p.own.fresh<=0 || Mathf.Abs(Hero.Fresh-p.own.fresh)>16) Hero.Fresh=p.own.fresh;
            if(p.own.full<=0 || Mathf.Abs(Hero.Full-p.own.full)>16) Hero.Full=p.own.full;
            if(p.own.satiety<=0 || Mathf.Abs(Hero.Satiety-p.own.satiety)>2.5f) Hero.Satiety=p.own.satiety;
            if(p.own.keen<=0 || Mathf.Abs(Hero.Keen-p.own.keen)>16) Hero.Keen=p.own.keen;
            Hero.FreshGain=p.own.freshGain;
            Self.State=p.life is (int)Life.Downed or (int)Life.Recovering?(Life)p.life:Life.Active;
            Self.For=p.waits;
            Self.Help=p.help;
            lifts=p.lifts;
            liftShare=p.liftShare;
            Own(p.own.study);
            Fill(Bag,p.own.bag);
            OwnEstate(p);
            Unpack(p.own.skills,hero);
            // Fractions that are gone are not in the list.
            foreach(var s in sites) if(s.Product!=Item.Count && !Array.Exists(p.own.skills.unfinished,a=>a.item==s.Product.ToString())) hero.fraction[(int)s.Product]=0;
            grip=Known(p.own.hand,out var held)?held:Item.Count;
            Work=SiteNamed(p.work);
            HasSold=p.own.trade>0;
            Market.Restore(p.market);
            Market.Stamp(p.revision);
        }
    }
}
