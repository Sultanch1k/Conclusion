using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Conclusion.World
{
    // Every horse is somebody: a line, a name, a brand, a state. In the backpack it is still one thing, so that riding, trade and
    // the letters about the backpack stay as they were. Here the two are kept equal.
    public sealed partial class HamletServer
    {
        public HorseRules Horses=>farm.horses;
        float horseLook;
        // Lent, laid into a chest or on the way from hand to hand.
        readonly List<HorseData> loose=new();

        public HorseData HorseOf(Fighter f)=>Array.Find(f.Stable.horses,h=>h.Here);
        HorseLine LineOf(HorseData h)=>Horses.Of(h.line);
        public string HorseLacks(Fighter f)=>Under(f) is {Sick:true} h?$"{h.name} поранений, його треба лікувати":null;
        // The line, the coat and the cloth in one byte, for everybody who sees the rider.
        internal uint StyleOf(Fighter f)=>Under(f) is {} h?StyleOf58(h):0;

        // ------------------------------------------------------------ riding
        internal float RidePace(Fighter f,ref bool run)
        {
            if(Under(f) is not {} h) return farm.ride*Gallop(f);
            if(h.tired) run=false;
            float fast=LineOf(h).speed*(h.lent?Horses.nagPace:1)*Mathf.Min(1+Horses.mostPace,(1+Horses.saddlePace*h.saddle)*Gallop(f))*(h.shoes<Horses.limps?Horses.limp:1)*(h.tack<Horses.limps?Horses.worn:1)*(1-Horses.heavy[h.armour])*(1-Horses.laden*(f.Stable.haul && f.Stable.letter>0?1:Laden(h)));
            // The trot is a part of the gallop, a walking man has nothing to do with it.
            return run?fast:fast*Horses.trot*sprint/walk;
        }
        // A horse is heavy: it gains its pace little by little, turns in an arc and does not stop on the spot.
        internal Vector3 Canter(Fighter f,Vector3 way,float most,float dt)
        {
            var line=Under(f) is {} h?LineOf(h):null; var ahead=Flatten(f.At.forward); bool asks=way.sqrMagnitude>.001f;
            float along=asks?Vector3.Dot(ahead,way.normalized):1, wanted=asks?most*way.magnitude*Mathf.Clamp(.2f+.8f*along,.2f,1):0;
            f.pace=Mathf.MoveTowards(f.pace,wanted,(wanted<f.pace?20:(line?.gain ?? 6)*(f.pace<5?2.5f:1))*dt);
            // Against a wall it does not go on galloping on the spot.
            if((f.Body.collisionFlags&CollisionFlags.Sides)!=0) f.pace=Mathf.Min(f.pace,2.5f);
            return ahead*f.pace;
        }
        internal float RideTurn(Fighter f)=>Under(f) is {} h?LineOf(h).turn*(1+(h.bridle?Horses.bridle:0)+Horses.drillTurn*h.drill)*(h.shoes<Horses.limps?.8f:1):1;
        internal void Rode(Fighter f,float metres,bool run)
        {
            if(!IsServer || !(metres>0) || metres>8 || Under(f) is not {} h) return;
            if(f.Stable.letter>0 && !f.Stable.Tries) f.Stable.letterRode+=metres;
            var line=LineOf(h);
            h.ridden+=metres;
            h.shoes=Mathf.Max(0,h.shoes-metres/Horses.shoes);
            h.tack=Mathf.Max(0,h.tack-metres/Horses.harness);
            h.water=Mathf.Max(0,h.water-metres/Horses.drink*line.drinks);
            if(!run) return;
            // A horse that knows its master runs a little longer for him.
            h.breath=Mathf.Max(0,h.breath-metres/(line.breath*(1+Mathf.Min(Horses.mostBreath,.2f*h.trust+Horses.saddleBreath*h.saddle+Horses.drillBreath*h.drill))));
            h.drill=Mathf.Min(1,h.drill+metres/Horses.school);
            if(h.breath>0 || h.tired) return;
            h.tired=true;
            Say(f,$"{h.name} захекався. Дайте йому перепочити");
        }
        // The horse takes a part of the wound. What is left for the rider.
        internal float Shielded(Fighter f,float amount)
        {
            if(!f.Rides || f.Stable.Tries || HorseOf(f) is not {} h) return amount;
            if(HorseOf(f).stirrup) amount*=1-Horses.stirrup;
            float part=amount*Horses.shield;
            h.health=Mathf.Max(0,h.health-part/hunt.health*(1-LineOf(h).calm)*(1-Horses.guard[h.armour])/LineOf(h).grit);
            // A horse that is not used to war shies from a blow: it loses its pace and its breath.
            if(part>0 && luck()>h.nerve59(LineOf(h))) { f.pace*=.35f; h.breath=Mathf.Max(0,h.breath-.1f); Say(f,$"{h.name} сахнувся"); }
            if(h.Sick && h.lent) { Return56(f); Say(f,"Кінь заїзду поранений і втік додому. Там дадуть іншого"); return amount-part; }
            if(h.Sick) { h.sick=FolkDays; f.Dismount(); Say(f,$"{h.name} поранений! Перевʼяжіть його бинтом або лікуйте на станції, є {Horses.waits} дні"); SaveSoon(); }
            return amount-part;
        }

        // ------------------------------------------------------------ keeping
        HorseData Born(string line,int brand)
        {
            var d=new HorseData{line=line,name=HorseRules.names[Mathf.Min(HorseRules.names.Length-1,(int)(luck()*HorseRules.names.Length))],brand=brand,bought=FolkDays,paid=FolkDays};
            return d;
        }
        static void Put(StableData s,HorseData h) { Array.Resize(ref s.horses,s.horses.Length+1); s.horses[^1]=h; }
        static void Drop(StableData s,HorseData h)=>s.horses=Array.FindAll(s.horses,x=>x!=h);

        void HorseTick()
        {
            RaceTick();
            if(Time.time<horseLook) return;
            float dt=Mathf.Clamp(Time.time-horseLook+1,0,2);
            horseLook=Time.time+1;
            LegendTick(); MarketTick59();
            // First whoever has given one away, then whoever has got one.
            foreach(var f in Fighters)
            {
                if(f.Gone) continue;
                var s=f.Stable;
                if(!s.given)
                {
                    s.given=true;
                    if(Horses.gift && !Market56 && f.Bag[Item.Horse]==0 && s.horses.Length==0 && f.Bag.Add(Item.Horse,1))
                    {
                        var first=Born("Village",(int)f.Side+1); Numbered(first,FreeNumber());
                        Put(s,first); SaveSoon();
                        Say(f,$"Ваш перший кінь, {first.name}. 7 — сісти в сідло");
                    }
                }
                while(s.horses.Count(h=>h.Here)>f.Bag[Item.Horse])
                {
                    var gone=Array.FindLast(s.horses,h=>h.Here);
                    // The book knew another master.
                    gone.brand=0; gone.trust=0; gone.bought=FolkDays;
                    if(gone.rent>0) { RentLost(gone); gone.rent=0; } Unload(f,gone); Drop(s,gone); loose.Add(gone);
                    if(loose.Count>400) loose.RemoveAt(0);
                }
            }
            foreach(var f in Fighters)
            {
                if(f.Gone) continue;
                var s=f.Stable;
                while(s.horses.Count(h=>h.Here)<f.Bag[Item.Horse])
                {
                    HorseData got;
                    if(loose.Count>0) { got=loose[^1]; loose.RemoveAt(loose.Count-1); got.bought=got.paid=FolkDays;
                        // The horse of an inn is nobody's to give away.
                        if(got.lent) { f.Bag.Take(Item.Horse,1); Say(f,"Це кінь заїзду, він пішов додому"); continue; } }
                    // From the time before the lines.
                    else got=Born("Steppe",(int)f.Side+1);
                    Put(s,got);
                    if(got.brand==0) Say(f,$"{got.name} ще не записаний на вас. Поставте тавро на станції, є {Horses.owe} дні");
                    SaveSoon();
                }
                bool rides=f.Rides, stands=f.Body.velocity.sqrMagnitude<1, trots=rides && Under(f) is {} u && f.Body.velocity.magnitude<sprint*LineOf(u).speed*.85f;
                for(int i=0;i<s.horses.Length;i++)
                {
                    var h=s.horses[i];
                    if(h.Here && !h.Sick && (!rides || h!=HorseOf(f) || trots)) h.breath=Mathf.Min(1,h.breath+dt/Horses.rest*(h.water<.2f?Horses.thirst:1)*(rides && h==HorseOf(f) && !stands?.4f:1));
                    if(h.tired && h.breath>=Horses.again) h.tired=false;
                    // Branded before there were numbers.
                    if(h.brand>0 && h.number==0) Numbered(h,FreeNumber());
                }
                foreach(var h in s.horses) if(!h.lent) Mark58(h);
                StallTick(f); RiderTick(f,dt); DrinkTick(f); FameTick(f);
                // Days without the master do not count.
                if(s.day==FolkDays) continue;
                bool first1=s.day<0; s.day=FolkDays;
                if(!first1) HorseDay(f);
            }
        }
        internal void HorseDay(Fighter f)
        {
            var s=f.Stable;
            foreach(var h in s.horses.ToArray())
            {
                var line=LineOf(h); int rank=(int)line.rank;
                if(h.lent) { h.health=1; if(s.gifted && FolkDays>h.bought) { Return56(f); Say(f,"День минув, кінь повернувся до заїзду"); } continue; }
                if(h.stored) continue;
                if(h.rent>0) { Fed59(f,h,line); continue; }
                if(h.Taken)
                {
                    if(FolkDays-h.taken>=Horses.kept) { Unload(f,h); Drop(s,h); if(firmLand.lots.Length>=Horses.lots) Released(h); else Stand(h,"","штрафна стайня",Mathf.Max(5,Mathf.RoundToInt(line.price*Horses.seized))); Say(f,$"{h.name}: штрафна стайня виставила коня на торг"); }
                    continue;
                }
                if(h.Sick)
                {
                    if(h.sick<0) h.sick=FolkDays;
                    if(FolkDays-h.sick>Horses.waits) { f.Bag.Take(Item.Horse,1); Unload(f,h); Drop(s,h); Released(h); Say(f,line.Legend?$"{h.name} утік у степ лікувати рани. Легенди не вмирають, він ще вийде на торг":$"{h.name} помер від ран"); }
                    continue;
                }
                // In the stable there is always water. Corn comes out of its own bags first, then from the master, then out of the chest at home.
                h.water=1; if(line.eats>0 && h.cargo.Length>0) { var bags=CargoOf(h); if(bags.Take(Item.Grain,line.eats)) { Write(h,bags); h.health=Mathf.Min(1,h.health+.1f); h.trust=Mathf.Min(1,h.trust+.04f); goto fed; } }
                var home=StoreOf(LotOf(f));
                if(line.eats==0 || f.Bag.Take(Item.Grain,line.eats) || home!=null && home.Take(Item.Grain,line.eats)) { h.health=Mathf.Min(1,h.health+.1f); h.trust=Mathf.Min(1,h.trust+.04f); }
                else
                {
                    // Hunger alone does not kill it.
                    h.health=Mathf.Max(.15f,h.health-.12f); h.trust=Mathf.Max(0,h.trust-.1f);
                    Say(f,$"{h.name} голодний: на день треба зерна {line.eats}");
                }
                fed:
                if(h.brand==0)
                {
                    if(FolkDays-h.bought>=Horses.owe) Seize(f,h,"без тавра, тож безгосподній");
                    continue;
                }
                if(Market56)
                {
                    if(h.until<=0) h.until=realty.clock+7*realty.day;
                    if(realty.clock>=h.until+Horses.Lost*realty.day) Seize(f,h,"податок не сплачено");
                    else if(HorseOwed(h)>0) Say(f,$"За коня {h.name} треба сплатити {HorseOwed(h)} у касі, інакше його заберуть");
                    continue;
                }
                if(FolkDays-h.paid<Horses.month) continue;
                if(f.Bag.Take(Item.Coin,Horses.tax[rank])) { Collect(StateOf((Side)(h.brand-1)),Horses.tax[rank]); h.paid=FolkDays; Say(f,$"Податок за коня {h.name}: {Horses.tax[rank]} монет"); }
                else if(FolkDays-h.paid>=Horses.month+Horses.owe) Seize(f,h,"податок не сплачено");
                else Say(f,$"За коня {h.name} треба {Horses.tax[rank]} монет податку, інакше його заберуть");
            }
            SaveSoon();
        }
        // A hired horse eats from the one who rides it and owes nothing to anybody.
        void Fed59(Fighter f,HorseData h,HorseLine line)
        {
            h.water=1; if(h.Sick) { if(h.sick<0) h.sick=FolkDays; return; } var home=StoreOf(LotOf(f));
            if(line.eats==0 || f.Bag.Take(Item.Grain,line.eats) || home!=null && home.Take(Item.Grain,line.eats)) h.health=Mathf.Min(1,h.health+.1f); else { h.health=Mathf.Max(.15f,h.health-.12f); Say(f,$"{h.name} голодний: на день треба зерна {line.eats}"); }
        }
        // A noble horse of a line comes once in a season, and everybody hears of it.
        void Sold59(Fighter f,HorseLine l)
        {
            if(l.rank!=HorseClass.Noble) return;
            firmLand.sales=firmLand.sales.Where(x=>x.season==Season).Append(new HorseSale{line=l.id,season=Season}).ToArray(); Announce($"{f.Name} має елітного коня: {l.name}");
        }
        void Seize(Fighter f,HorseData h,string why)
        {
            if(HorseOf(f)==h) f.Dismount();
            f.Bag.Take(Item.Horse,1);
            h.taken=FolkDays; h.due=FineOf(h);
            Say(f,$"{h.name} на штрафній стайні: {why}. Викуп {h.due} монет на будь-якій станції, {Horses.kept} днів");
        }

        void Announce(string text) { foreach(var f in Fighters) if(!f.Gone) Say(f,text); }

        // ------------------------------------------------------------ money
        public int HorsePrice(HorseLine l,Side at,Side whose)=>Mathf.CeilToInt(l.price*(at==whose?1:Horses.foreign));
        public int BrandCost(HorseData h)=>Mathf.Max(1,Mathf.CeilToInt(LineOf(h).price*Horses.brand));
        int FineOf(HorseData h)=>Mathf.Max(3,Mathf.Min(Mathf.CeilToInt(LineOf(h).price*Horses.fine),Horses.week[LineOf(h).tier]*Horses.fineWeeks))+Horses.tax[(int)LineOf(h).rank]+(h.brand==0?BrandCost(h):0);
        public int MendCost(HorseData h,HorseAct what)
        {
            var (left,part)=what switch { HorseAct.Heal=>(h.health,Horses.heal), HorseAct.Shoe=>(h.shoes,Horses.shoe), _=>(h.tack,Horses.tack) };
            return left>=.99f?0:Mathf.Max(1,Mathf.CeilToInt(Horses.Care(LineOf(h))*part*(1-left)));
        }
        public int DealerGives(HorseData h)=>Mathf.FloorToInt((h.cost>0?Mathf.Min(h.cost,LineOf(h).price):LineOf(h).price)*Horses.dealer*(.4f+.4f*h.health+.1f*h.shoes+.1f*h.tack));
        int Season=>FolkDays/Horses.season;
        public double NextSeason=>(Season+1.0)*Horses.season*86400;
        public bool InStock(HorseLine l)=>!l.Legend && !l.royal && (l.rank!=HorseClass.Noble || !Array.Exists(firmLand.sales,x=>x.line==l.id && x.season==Season));
        public bool Stocked(HorseLine l,Firm p)=>!l.Legend && !l.royal && (l.common || l.side==p.side);

        // ------------------------------------------------------------ the right to have one
        float NameOf(Fighter f)=>(f.guest?f.guest.Errands:mine).reputation;
        bool Serves(Fighter f,Side side)=>Held(f) is {} d && Named(d.id) is {} k && SideOf(k)==side;
        float TrustOf(Fighter f,Side side)
        {
            float most=0;
            if(TiesOf(f.Key) is {} t) foreach(var h in houses) if(h.Rule.side==side && Leads(h) && t.regards.TryGetValue(h.Rule.id,out var r)) most=Mathf.Max(most,r.opinion);
            return most;
        }
        string HorseRight(Fighter f,HorseLine l,Side at)
        {
            if(l.rank==HorseClass.Work) return null;
            if((f.Stable.licences>>(int)at&1)==0) return "Спершу отримайте тут ліцензію на верхового коня";
            if(l.rank==HorseClass.Saddle || l.Legend) return null;
            if(!Serves(f,l.side) && !Trophy(f.guest?f.Key:Myself,l.side)) return $"Елітного коня дають за службу: {l.access}";
            return l.id=="Sultan" && NameOf(f)<Horses.best?$"Потрібне добре імʼя: {Horses.best:0}, у вас {NameOf(f):0}":null;
        }

        // ------------------------------------------------------------ what one may do
        // The station is -1 for what the rider does himself on the road.
        public bool Stabling(string sender,HorseAct what,int station=-1,int n=0)
        {
            if(!Active || sender!=Owner || Helpless) return false;
            if(Visiting) { if(!Link.Current) return false; Link.Current.AskHorse((byte)what,station,n); return true; }
            var word=ServeHorse(Hero,(byte)what,station,n,out bool ok);
            if(word!=null) Report(word);
            return ok;
        }
        internal string ServeHorse(Fighter f,byte act,int station,int n,out bool ok)
        {
            ok=false;
            if(f.Helpless || act>(byte)HorseAct.Wonder) return null;
            var what=(HorseAct)act;
            if(what==HorseAct.Tale) return TaleChoose(f,n,out ok);
            if(what==HorseAct.Pack) return ServePack(f,n,out ok);
            if(what==HorseAct.Deal) return ServeDeal(f,station,n,out ok);
            if(what==HorseAct.Meet) return ServeMeet(f,n,out ok);
            if(what==HorseAct.Case) return ServeCase(f,station,n,out ok); if(what==HorseAct.Dye) return ServeDye(f,station,n,out ok); if(what==HorseAct.Attire) return ServeAttire(f,station,n,out ok);
            if(what==HorseAct.Mace) return ServeMace(f,station,n,out ok); if(what==HorseAct.Wonder) return ServeWonder(f,station,out ok);
            if(what==HorseAct.Nag) return Lend56(f,out ok);
            if(what==HorseAct.Relic) return ServeRelic(f,station,n,out ok);
            var s=f.Stable;
            Firm p=null;
            if(what==HorseAct.Feed && station>=0 || what is not (HorseAct.First or HorseAct.Feed or HorseAct.Nail or HorseAct.Patch or HorseAct.Bind or HorseAct.Quit or HorseAct.Name))
            {
                if((uint)station>=(uint)Firms.places.Length || !(p=Firms.places[station]).station) return null;
                var keeper=NeighbourNamed(p.keeper);
                if(Vector3.Distance(f.Place,keeper?keeper.transform.position:SpotOf(p))>Folk.reach+4) return "Підійдіть до стайничого на станції";
            }
            HorseData h=null; string said;
            if(what is HorseAct.Letter or HorseAct.Quit or HorseAct.Race or HorseAct.Try or HorseAct.Offer or HorseAct.Take or HorseAct.Bid)
            {
                said=ServeRider(f,what,p,n,out ok);
                if(ok) SaveSoon();
                return said;
            }
            if(what is not (HorseAct.Buy or HorseAct.Licence or HorseAct.Stall))
            {
                int at=what==HorseAct.Tune?n/Gear59.Step:what==HorseAct.Trim?n/16:what==HorseAct.Number?n/10000:n;
                if((uint)at>=(uint)s.horses.Length) return null;
                h=s.horses[at];
                if(h.lent && what is not (HorseAct.First or HorseAct.Feed or HorseAct.Nail or HorseAct.Patch or HorseAct.Bind)) return "Це кінь заїзду, не ваш";
                if(h.rent>0 && what is not (HorseAct.First or HorseAct.Feed or HorseAct.Nail or HorseAct.Patch or HorseAct.Bind or HorseAct.Heal or HorseAct.Shoe or HorseAct.Tack)) return "Це орендований кінь, не ваш";
                if(what is HorseAct.Sell or HorseAct.Free && (h.test || h.loan>0)) return h.test?"Тестового коня повертають у Королівській конюшні":"Спершу закрийте розстрочку";
                if(h.Taken && what!=HorseAct.Redeem) return $"{h.name} на штрафній стайні";
                if(what==HorseAct.Home) { var said58=Exchange58(f,h,out ok); return said58; }
                if(h.stored && what is not (HorseAct.Sell or HorseAct.Free)) return $"{h.name} під охороною в громадській стайні. Спершу заберіть його додому";
            }
            string word=what is HorseAct.Tune or HorseAct.Number or HorseAct.Name?ServeTune(f,what,h,n,out ok):Do(out ok);
            if(ok) { SaveSoon(); if(p!=null) FolkRevision++; }
            return word;

            bool Pay(int coins,out string lacks)
            {
                lacks=null;
                if(coins>0 && !f.Bag.Take(Item.Coin,coins)) { lacks=$"Потрібно монет: {coins}"; return false; }
                return true;
            }
            string Do(out bool done)
            {
                done=false; string lacks;
                switch(what)
                {
                    case HorseAct.Buy:
                    {
                        if((uint)n>=(uint)Horses.lines.Length) return null;
                        var l=Horses.lines[n];
                        if(!Stocked(l,p)) return "Таких коней тут не тримають";
                        if(StallLacks(f) is {} full) return full;
                        if(HorseRight(f,l,p.side) is {} no) return no;
                        if(!InStock(l)) return $"Такого коня вже продано. Наступного приведуть у день {(Season+1)*Horses.season+1}";
                        if(!f.Bag.Fits(Item.Horse,1)) return "Немає місця в наплічнику";
                        int cost=PriceFor(f,l,p.side);
                        if(!Pay(cost,out lacks)) return lacks;
                        s.gifted=true; Return56(f);
                        f.Bag.Add(Item.Horse,1);
                        // A foreign horse pays at the border, a home one brings the state its tenth.
                        Collect(StateOf(p.side),p.side==f.Side?cost/10:Mathf.Max(0,cost-l.price)+cost/10);
                        Sold59(f,l);
                        var horse=Born(l.id,0); horse.cost=cost; Mark58(horse); Put(s,horse);
                        done=true; return $"{horse.name} тепер ваш. Поставте тавро, поки ви тут";
                    }
                    case HorseAct.Licence:
                    {
                        if((s.licences>>(int)p.side&1)==1) return "Ліцензія у вас уже є";
                        if(NameOf(f)<Horses.name && TrustOf(f,p.side)<Horses.trust && !Serves(f,p.side)) return $"Потрібна репутація {Horses.name:0} або порука тутешнього керівника (приязнь {Horses.trust:0})";
                        if(!Pay(Horses.licence,out lacks)) return lacks;
                        Collect(StateOf(p.side),Horses.licence); s.licences|=1<<(int)p.side;
                        done=true; return "Ліцензію на верхових коней видано";
                    }
                    case HorseAct.Register:
                    {
                        if(h.brand>0) return "Тавро вже є";
                        if(HorseRight(f,LineOf(h),p.side) is {} no) return no;
                        int cost=BrandCost(h);
                        if(!Pay(cost,out lacks)) return lacks;
                        Collect(StateOf(p.side),cost); h.brand=(int)p.side+1; h.paid=FolkDays;
                        // The first week is paid for at the desk at once.
                        if(Market56) h.until=Math.Max(.001,realty.clock-10);
                        if(h.number==0) Numbered(h,FreeNumber());
                        done=true; return $"{h.name} записаний у ярмаркову книгу, тавро № {h.number}";
                    }
                    case HorseAct.Heal: case HorseAct.Shoe: case HorseAct.Tack:
                    {
                        int cost=MendCost(h,what);
                        if(cost==0) return "Тут усе гаразд";
                        if(!Pay(cost,out lacks)) return lacks;
                        if(what==HorseAct.Heal) { h.health=1; h.sick=-1; } else if(what==HorseAct.Shoe) h.shoes=1; else h.tack=1;
                        done=true; return what==HorseAct.Heal?$"{h.name} здоровий":what==HorseAct.Shoe?"Підкуто наново":"Збруя як нова";
                    }
                    case HorseAct.Stall:
                        return "Стійл не продають: їх дає житло. "+StallWord(s);
                    case HorseAct.Redeem:
                        if(!h.Taken) return null;
                        if(!f.Bag.Fits(Item.Horse,1)) return "Немає місця в наплічнику";
                        if(!Pay(h.due,out lacks)) return lacks;
                        Collect(StateOf(p.side),h.due); f.Bag.Add(Item.Horse,1);
                        if(h.brand==0) h.brand=(int)p.side+1;
                        Return56(f); if(Market56) h.until=realty.clock+7*realty.day;
                        h.taken=-1; h.due=0; h.paid=h.bought=FolkDays;
                        done=true; return $"{h.name} знову ваш";
                    case HorseAct.Sell: case HorseAct.Free:
                    {
                        if(h.cargo.Length>0) return "Спершу спорожніть сакви";
                        int gives=what==HorseAct.Sell?DealerGives(h):0;
                        if(HorseOf(f)==h) f.Dismount();
                        if(h.Here) f.Bag.Take(Item.Horse,1); Drop(s,h); Released(h);
                        if(gives>0) f.Bag.Add(Item.Coin,gives);
                        if(LineOf(h).rank==HorseClass.Noble) { (f.guest?f.guest.Errands:mine).Trust(-Horses.scandal); Announce($"Скандал: {f.Name} позбувся коня лінії «{LineOf(h).name}»"); }
                        done=true; return what==HorseAct.Sell?$"Баришник дав {gives} монет":$"{h.name} пішов до громадської стайні";
                    }
                    case HorseAct.Trim:
                        if(n%16>=HorseRules.trims.Length || h.trim==n%16) return null; if(n%16==8 && !Legends.CanOrderHarness(f.Key)) return "Таку попону шиють лише тому, хто впорався з Буцефалом";
                        if(!Pay(n%16==0?0:Horses.trim,out lacks)) return lacks;
                        h.trim=n%16; done=true; return $"{h.name}: {HorseRules.trims[h.trim]}";
                    case HorseAct.First:
                        if(h==HorseOf(f)) return null;
                        f.Dismount(); s.horses=new[]{h}.Concat(s.horses.Where(x=>x!=h)).ToArray();
                        done=true; return $"Тепер під сідлом {h.name}";
                    case HorseAct.Feed:
                        if(h.breath>.9f && h.trust>=1 && (p==null || h.water>.9f)) return $"{h.name} ситий";
                        // The keeper has corn for those who have none with them.
                        if(p!=null) { if(!Pay(Horses.oats,out lacks)) return lacks; } else if(!f.Bag.Take(Item.Grain,1)) return "Потрібне зерно";
                        h.breath=Mathf.Min(1,h.breath+.5f); if(p!=null) h.water=1; h.trust=Mathf.Min(1,h.trust+.01f);
                        done=true; return $"{h.name} бере зерно з рук";
                    case HorseAct.Nail:
                        if(h.shoes>.95f) return "Підкови добрі";
                        if(!f.Bag.Take(Item.Nails,4)) return "Потрібно цвяхів: 4";
                        h.shoes=Mathf.Min(1,h.shoes+.5f); done=true; return "Підкови прибито";
                    case HorseAct.Patch:
                        if(h.tack>.95f) return "Збруя ціла";
                        if(!f.Bag.Take(Item.Leather,1)) return "Потрібна шкіра";
                        h.tack=Mathf.Min(1,h.tack+.5f); done=true; return "Збрую зашито";
                    case HorseAct.Bind:
                        if(h.health>.95f) return $"{h.name} здоровий";
                        if(!f.Bag.Take(Item.Bandage,1)) return "Потрібен бинт";
                        h.health=Mathf.Min(1,h.health+.3f); h.sick=-1; done=true; return $"Рану перевʼязано: {h.name}";
                }
                return null;
            }
        }
    }
}
