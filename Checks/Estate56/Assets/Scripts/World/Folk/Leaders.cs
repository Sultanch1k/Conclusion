using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    // What a leader answers for and what he asks of a visitor.
    [Serializable] public sealed class Office
    {
        [Tooltip("As in: go back to ... An empty word is nobody's office")] public string to="";
        [Tooltip("How far the other leaders have to trust a visitor before this one has work for him")] public float trust;
        public Item[] goods={};
        public bool letters, beasts, bands;
    }

    // Ours [ПРОПОЗИЦІЯ]: a camp of the Zaporozhian Host by the southern road. Names and duties are in Docs/Research/leaders-1648.md, every number is a [ТЕСТ].
    [Serializable] public sealed class CampRules
    {
        [Header("Errands of the leaders")] [Tooltip("How many one leader has for one visitor in a day, a refused one counts too")] public int daily=3;
        public float offerHours=12;
        public int days=2;
        [Header("How a leader regards a visitor. LOGIC 10.3: a task +3 to +10, a failure -1 to -5")] public float gain=5, gainPerTier=2.5f, loss=4;
        [Header("Coins")] [Tooltip("For goods: a share of their price and something for every tier")] public float goods=1.25f;
        public int perTier=30;
        [Tooltip("For a letter: a fixed part and something for the way")] public int letter=25;
        public float perMetre=.25f;
        [Tooltip("For every tier of a hunt and of a fight with a band")] public int beast=55, band=110;
        [Header("Bands")] [Tooltip("Where a band may sit")] public Vector2[] hideouts={new(-132,-30),new(60,-124),new(-112,-88),new(26,-186),new(-60,158),new(196,96)};
        [Tooltip("It is there when somebody who looks for it is this near, and gone when everybody is this far")] public float wake=80, sleep=130;
        [Tooltip("How near a man may come before they rise")] public float notice=14;
        [Header("A writ of protection")] [Tooltip("The share of raids that is left for its owner")] public float writ=.5f;

        public Homefolk[] homes=
        {
            new(){id="Hetman",name="У гетьмана",place="Криничне, двір гетьмана",opens=7,closes=21,army=true,office=new Office{to="гетьмана",trust=35,goods=new[]{Item.Food,Item.Powder},beasts=true,bands=true},
                services=new Service[]
                {
                    new(){id="Writ",name="Охоронний універсал",note="Лист із печаткою. Розбійники вдвічі рідше йдуть до вашого двору",kind=Favour.Writ,icon="a_Orders",trust=60},
                    new(){id="Oath",name="Присягнути Війську Запорозькому",note="Ви станете підданим гетьмана. Посади в Мостищі закриються, а там це запам’ятають надовго",kind=Favour.Oath,icon="a_Guard",trust=50},
                    new(){id="Move",name="Переїхати на цю землю",note="Дім, люди й речі їдуть із вами на вільну ділянку Війська Запорозького. Ви станете підданим гетьмана",kind=Favour.Move,icon="a_Build",coins=2500,trust=55}
                },
                wants=new[]{new Want(Item.BigFish,2,1,54),new Want(Item.Borscht,30,8,11),new Want(Item.Bandage,20,5,13)},
                talk=new[]{"Військо тримається на хлібі, поросі й слові. Слово найдорожче.","Хто допоміг моїм людям, того я пам’ятаю.","Сьогодні стоїмо тут, а завтра як Бог дасть.","Говоріть коротко, гінці чекають."}},
            new(){id="Scribe",name="У писаря",place="Намет писаря",opens=7,closes=21,army=true,news=true,office=new Office{to="писаря",letters=true},
                talk=new[]{"Кожен лист має дійти. Інакше навіщо було писати?","Чорнило сохне швидше, ніж гетьман диктує.","Слово на папері живе довше за того, хто його сказав.","У канцелярії тиша. У таборі її ніколи немає."}},
            new(){id="Quarter",name="В обозі",place="Обоз",opens=6,closes=20,army=true,
                office=new Office{to="обозного",goods=new[]{Item.Food,Item.Arrow,Item.Board,Item.Leather,Item.Saltpeter,Item.Sulfur,Item.Bullet},beasts=true},
                services=new Service[]
                {
                    new(){id="Powder",name="Порох із діжки",note="Сухий, з-під замка",gives=Item.Powder,n=5,coins=40,daily=3,trust=30,uses=Item.Powder},
                    new(){id="Bullets",name="Кулі",note="Відлиті тут, у таборі",gives=Item.Bullet,n=10,coins=24,daily=4,trust=30},
                    new(){id="Musket",name="Мушкет з обозу",note="Лише для тих, кому військо вірить",gives=Item.Musket,coins=200,daily=1,trust=65}
                },
                wants=new[]{new Want(Item.Food,60,15,4),new Want(Item.Saltpeter,12,3,9),new Want(Item.Sulfur,12,3,8),new Want(Item.Board,20,5,7),new Want(Item.Powder,20,4,6)},
                talk=new[]{"Гармата їсть більше, ніж сотня козаків.","Віз без коня, то паркан. Кінь без вівса, то горе.","Порох любить сухе місце. Не паліть коло діжок!","Рахую все двічі. Уночі ще раз."}},
            new(){id="Guard",name="Вартові",place="Варта табору",opens=0,closes=24,army=true,
                talk=new[]{"Проходьте. Лише не чіпайте гармат.","До гетьмана? Спершу поговоріть із писарем і обозним.","Уночі вогонь видно аж із хутора.","Хто йде? А, це ви. Проходьте."}}
        };
    }

    // The leaders of the army and what they ask. The same rules for the hero, for a guest and on a dedicated server.
    public sealed partial class HamletServer
    {
        CampRules Camp=>farm.camp;
        public static bool Leads(FolkHouse h)=>h!=null && h.Rule.office!=null && !string.IsNullOrEmpty(h.Rule.office.to);
        public bool MetArmy { get { foreach(var h in houses) if(h.Rule.army && h.Rule.side==Side.Host && ties.regards.ContainsKey(h.Rule.id)) return true; return false; } }
        FolkHouse HouseNamed(string id)=>houses.Find(h=>h.Rule.id==id);
        Fighter FighterOf(Visitor who)=>who?who.Fighter:Hero;
        Ties TiesOf(Errands e)=>e==mine?ties:Visitors.Find(v=>v.Errands==e)?.Ties;

        // How the army trusts a visitor: the mean of its leaders, or of the others when one of them asks about him.
        float Credit(Ties t,Side side,FolkHouse but=null)
        {
            float sum=0;
            int n=0;
            foreach(var h in houses)
            {
                if(!Leads(h) || h==but || h.Rule.side!=side) continue;
                sum+=t.regards.TryGetValue(h.Rule.id,out var r)?r.opinion:Folk.start;
                n++;
            }
            return n==0?0:sum/n;
        }
        public float ArmyTrust=>CreditOf(Side.Host);
        public float CreditOf(Side side)=>Credit(ties,side);
        public float WordFor(FolkHouse h)=>Credit(ties,h.Rule.side,h);
        public bool HasWrit=>Writ(ties);
        static bool Writ(Ties t)=>t!=null && (t.regards.TryGetValue(Chief(Side.Host),out var r) && r.writ || t.regards.TryGetValue(Chief(Side.Crown),out r) && r.writ);
        // The household of the first man of each side.
        public static string RulerOf(Side side)=>Chief(side);
        static string Chief(Side side)=>side switch{Side.Crown=>"Castle",Side.Tsar=>"Voivode",Side.Khan=>"OrBey",Side.Free=>"Kosh",_=>"Hetman"};
        internal float Boldness(int lot)=>Unrest(SideOf(lot))*(Writ(TiesOf(HouseholdOf(lot)))?Camp.writ:1)*(1-War.calm*(RealmOf(HouseholdOf(lot)) is {stage:Bond.Free} d?Forts(d):Posts(SideOf(lot))));

        // ------------------------------------------------------------ what a leader has for one visitor
        // For the player at this computer: what he has promised to this leader, and what he is asked for.
        public Quest ChargeOf(FolkHouse h)=>mine.taken.Find(q=>q.by==h.Rule.id);
        public Quest OfferOf(FolkHouse h)=>ties.offers.TryGetValue(h.Rule.id,out var q) && q.until>Seconds?q:null;
        float TrustOf(Quest q)=>Camp.gain+Camp.gainPerTier*(q.tier-1);
        // What this player really gets: whoever has learned to talk is remembered better.
        public float TrustBy(Quest q)=>q.Board?TrustFor(q):TrustOf(q)*Warmth(Hero);
        public int DaysBy(Quest q)=>string.IsNullOrEmpty(q.by)?DaysFor(q):Camp.days;
        public string AskerOf(Quest q)=>HouseNamed(q.by) is {} h?h.Rule.office.to:"Микити";
        // Where to go for this task now. Null when it can be done anywhere.
        public Vector3? Whereto(Quest q)
        {
            // The one who waits for a letter does not stand still: show him where he is now.
            if(Market56 && QuestCount(q)<q.need && q.kind==QuestKind.Letter && Addressee(q.target,out var to) && to) return to.transform.position;
            if(QuestCount(q)<q.need) return q.Placed?q.at:null;
            var h=HouseNamed(q.by);
            var n=h==null?null:Array.Find(folk,x=>x && x.home==h.Rule.id);
            return n?n.transform.position:null;
        }

        // A task whose leader or addressee is not in this world any more cannot be reported to anybody.
        bool Somebodys(Quest q)=>!(q.Band && (town.Contains(new Vector2(q.at.x,q.at.z)) || InHaven(new Vector2(q.at.x,q.at.z)))) && (q.Board || Leads(HouseNamed(q.by)) && (q.kind!=QuestKind.Letter || Addressee(q.target,out _)));
        // An offer nobody has answered is over after some hours.
        void Forget()
        {
            foreach(var (who,_) in Parties())
            {
                var t=who?who.Ties:ties;
                List<string> old=null;
                foreach(var o in t.offers) if(Seconds>=o.Value.until || o.Value.Passed && Posted(HouseNamed(o.Key))?.id!=o.Value.id) (old??=new()).Add(o.Key);
                if(old==null) continue;
                foreach(var k in old) t.offers.Remove(k);
                FolkRevision++;
            }
        }

        bool Sought(string key)
        {
            foreach(var (_,e) in Parties()) if(e.taken.Exists(q=>q.Key==key)) return true;
            return board.Exists(q=>q.Key==key);
        }
        Quest Offer(Fighter f,Ties t,Errands e,Regard r,FolkHouse h)
        {
            var o=h.Rule.office;
            if(e.taken.Exists(q=>q.by==h.Rule.id)) return null;
            t.offers.TryGetValue(h.Rule.id,out var old);
            if(Novice(f,h) && First56(f,h) is {} first) return old?.id.StartsWith(First)==true && old.until>Seconds?old:t.offers[h.Rule.id]=first;
            // Whoever serves here has passed something on: that goes before everything else.
            if(Sent(f,t,h) is {} sent) return old?.id==sent.id && old.Passed?old:t.offers[h.Rule.id]=sent.Shift(0);
            if(old!=null)
            {
                if(old.until>Seconds && (old.kind!=QuestKind.Hunt || !Sought(old.Key))) return old;
                t.offers.Remove(h.Rule.id);
            }
            if(r.served>=Camp.daily || Credit(t,h.Rule.side,h)<o.trust) return null;
            var dice=new System.Random(unchecked(worldSeed*31+Neighbour.Mix(h.Rule.id+f.Key,FolkDays,r.done*8+r.served)));
            int most=Mathf.Clamp(1+Mathf.FloorToInt(r.opinion/Village.trustStep),1,Village.tiers.Length);
            var kinds=new List<List<Quest>>();
            void Kind(List<Quest> list) { list.RemoveAll(q=>e.taken.Exists(x=>x.Key==q.Key) || q.kind==QuestKind.Hunt && Sought(q.Key)); if(list.Count>0) kinds.Add(list); }
            if(o.goods.Length>0) Kind(Supplies(o,1+dice.Next(most)).FindAll(q=>!Enum.TryParse<Item>(q.target,out var own) || f.Bag[own]<q.need)); // What he already carries is no task.
            if(o.letters) Kind(Post(f,h));
            if(o.beasts)
            {
                var list=new List<Quest>();
                Afar(list,most);
                // A bear is a matter for the hetman himself, small game is not.
                list.RemoveAll(q=>q.Bear!=o.bands);
                foreach(var q in list) q.reward=Camp.beast*q.tier+Village.farPay;
                Kind(list);
            }
            if(o.bands && robbers.Length>0 && lair==null) Kind(Bands(Mathf.Min(1+dice.Next(most),Plain)));
            if(kinds.Count==0) return null;
            var some=kinds[dice.Next(kinds.Count)];
            var chosen=some[dice.Next(some.Count)];
            // Whoever holds the roads pays better.
            chosen.reward=Mathf.RoundToInt(chosen.reward*(1+War.errands*Posts(h.Rule.side)));
            chosen.by=h.Rule.id;
            chosen.id=$"{h.Rule.id}-{(int)Seconds}-{chosen.Key}";
            chosen.until=Seconds+Camp.offerHours*3600;
            t.offers[h.Rule.id]=chosen;
            return chosen;
        }
        // The first errand of the story: a letter from one's own ruler to somebody a few minutes away, whatever the hour.
        const string First="First-"; const int firstPay=60;
        bool Novice(Fighter f,FolkHouse h)=>Market56 && !f.Stable.tale.off && f.Stable.tale.step<taleNew.Length && taleNew[f.Stable.tale.step].key=="errand" && h.Rule.id==Ruler(f.Side);
        internal Quest First56(Fighter f,FolkHouse h)
        {
            var from=Array.Find(folk,x=>x && x.home==h.Rule.id); if(!from) return null;
            Neighbour to=null; float best=float.MaxValue;
            foreach(var n in folk)
            {
                if(!n || n==from || n.passing || !n.isActiveAndEnabled || HomeOf(n) is not {} at || at==h || at.Rule.side!=h.Rule.side) continue;
                // Far enough to be a ride, near enough to be back soon.
                float d=Vector3.Distance(n.transform.position,from.transform.position); if(d<25) d+=400; if(at.Rule.army) d+=150;
                if(d<best) { best=d; to=n; }
            }
            return to?new Quest{kind=QuestKind.Letter,target=to.called,need=1,tier=1,at=to.transform.position,reward=firstPay,by=h.Rule.id,id=$"{First}{h.Rule.id}-{(int)Seconds}",until=Seconds+Camp.offerHours*3600}:null;
        }
        List<Quest> Supplies(Office o,int tier)
        {
            var list=new List<Quest>();
            foreach(var item in o.goods)
            {
                int at=Array.FindIndex(marketConfig.goods,g=>g.item==item);
                if(at<0) continue;
                int price=marketConfig.goods[at].price, need=Mathf.Max(1,Village.tiers[tier-1]*9/10/price);
                list.Add(new Quest{kind=QuestKind.Goods,target=item.ToString(),need=need,tier=tier,reward=Mathf.RoundToInt(need*price*Camp.goods)+Camp.perTier*tier});
            }
            return list;
        }

        // ------------------------------------------------------------ letters
        const string Merchant="Микита", Clerk="Лука";
        // The one a letter is for: a neighbour, the merchant or the clerk.
        Transform Addressee(string called,out Neighbour n)
        {
            n=NeighbourNamed(called);
            if(n) return n.transform;
            var s=called==Merchant?trader:called==Clerk?office:null;
            return s?s.access:null;
        }
        List<Quest> Post(Fighter f,FolkHouse from)
        {
            var list=new List<Quest>();
            float Off(FolkHouse h) { var there=Array.Find(folk,x=>x && x.home==h.Rule.id); var here=Array.Find(folk,x=>x && x.home==from.Rule.id); return there && here?Vector3.Distance(there.day[0].spots[0].transform.position,here.day[0].spots[0].transform.position):0; }
            void To(string called)
            {
                var to=Addressee(called,out _);
                if(!to) return;
                float way=Vector3.Distance(f.Place,to.position);
                list.Add(new Quest{kind=QuestKind.Letter,target=called,need=1,tier=way>120?2:1,at=to.position,reward=Camp.letter+Mathf.RoundToInt(way*Camp.perMetre)});
            }
            // To the people around him, and over the river to everybody but soldiers.
            foreach(var n in folk) if(n && !n.passing && HomeOf(n) is {} h && h!=from && !h.Rule.army && (h.Rule.side!=from.Rule.side || !Leads(h)) && Off(h)<=(Abroad(from.Rule.side) || from.Rule.side==Side.Free?345:230)) To(n.called);
            To(Merchant);
            To(Clerk);
            return list;
        }
        static readonly string[] thanks={"Від писаря? Зараз відпишу. Ось, тримайте.","Дякую, що донесли. Скажіть, що зробимо.","Лист із табору? Почекайте хвилину, я відповім.","Новини не найгірші. Відповідь у вас, не загубіть."},
            thanksTown={"Від війта? Зараз відпишу. Ось, тримайте.","Дякую, що донесли. Скажіть, що зробимо.","Лист із Мостища? Почекайте хвилину, я відповім.","Новини не найгірші. Відповідь у вас, не загубіть."};
        // Whoever comes up to the right person hands the letter over.
        bool Deliver()
        {
            bool changed=false;
            foreach(var (who,e) in Parties())
                foreach(var q in e.taken)
                {
                    if(q.kind!=QuestKind.Letter || q.have>=q.need) continue;
                    var f=FighterOf(who);
                    if(f==null || f.Gone || f.Helpless) continue;
                    var to=Addressee(q.target,out var n);
                    if(!to || n && n.Asleep && !q.id.StartsWith(First) || Vector3.Distance(f.Place,n?n.Within(f.Place):to.position)>Folk.reach) continue;
                    q.have=q.need;
                    if(n)
                    {
                        n.Attend(f.At,4);
                        n.SpeakUntil=Time.time+3;
                        TiesOf(e).Hear(n.called,(HouseNamed(q.by)?.Rule.side is not (null or Side.Host or Side.Free)?thanksTown:thanks)[Neighbour.Mix(n.called,FolkDays,1)%thanks.Length]);
                    }
                    Say(who,$"Лист передано  •  {q.target} дає відповідь для {AskerOf(q)}");
                    Deed(f,Course.Diplomacy,1);
                    changed=true;
                }
            if(changed) SaveSoon();
            return changed;
        }

        // ------------------------------------------------------------ bands of robbers
        // Which band is out there now. It appears when its hunters come near, so nothing of it has to be saved.
        Quest lair;
        public bool Lurking=>lair!=null;
        // Those who came to a treasure do not sleep by the fire.
        internal bool Awaited=>lair!=null && lair.id.StartsWith("Hoard ");
        List<Quest> Bands(int size)
        {
            var list=new List<Quest>();
            foreach(var p in Camp.hideouts)
            {
                var at=land?land.Rest(new Vector3(p.x,0,p.y)):new Vector3(p.x,0,p.y);
                if(NavMesh.SamplePosition(at,out var ground,6,NavMesh.AllAreas))
                    list.Add(new Quest{kind=QuestKind.Hunt,target="Bandit",need=size,tier=size,at=ground.position,reward=Camp.band*size+Village.farPay});
            }
            return list;
        }
        void LairTick()
        {
            if(robbers.Length==0) return;
            if(lair==null)
            {
                if(Raiding) return;
                foreach(var (who,e) in Parties())
                    foreach(var q in e.taken)
                    {
                        if(!q.Band || q.have>=q.need) continue;
                        var f=FighterOf(who);
                        if(f==null || f.Gone || f.Helpless || Vector3.Distance(f.Place,q.at)>Camp.wake) continue;
                        if(Gather(q)) return;
                    }
                return;
            }
            // They stay while the one who looks for them is about, or while anybody at all could see them vanish.
            bool left=Array.Exists(robbers,b=>b.gameObject.activeSelf && b.Alive), wanted=false;
            foreach(var (who,e) in Parties()) wanted|=e.taken.Contains(lair) && FighterOf(who) is {Gone:false} f && Vector3.Distance(f.Place,lair.at)<Camp.sleep;
            wanted|=Awaited && Fighters.Exists(f=>!f.Gone && !f.Helpless && Vector3.Distance(f.Place,lair.at)<Camp.wake);
            if(left && (wanted || Array.Exists(robbers,b=>b.gameObject.activeSelf && b.Alive && Watched(b.transform.position,Raids.unseen)))) return;
            foreach(var b in robbers) if(b.Alive) b.gameObject.SetActive(false);
            lair=null;
        }
        // A place out of sight behind the hideout with a way to it. They come from there and run there.
        Vector3? Backwoods(Vector3 at)
        {
            var path=new NavMeshPath();
            var side=Vector3.Scale(at,new Vector3(1,0,1)).normalized*45;
            for(int i=0;i<12;i++)
            {
                var to=at+Quaternion.Euler(0,(i+1)/2*(i%2==0?30:-30),0)*side;
                if(land) to=land.Rest(to);
                if(Watched(to,Raids.unseen) || !NavMesh.SamplePosition(to,out var ground,4,NavMesh.AllAreas)) continue;
                if(NavMesh.CalculatePath(ground.position,at,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete) return ground.position;
            }
            return null;
        }
        bool Gather(Quest q)
        {
            int come=0;
            // Somebody stands there already: they come back from the wood instead of growing out of the ground.
            bool seen=Watched(q.at,Raids.unseen);
            if(Backwoods(q.at) is not {} way) { if(seen) return false; way=q.at; }
            // A large band has a leader, he is one of those who were counted.
            var men=(Bandit[])robbers.Clone();
            if(Ataman && q.need>Raids.chiefFrom) Array.Reverse(men); else if(Ataman) Array.Resize(ref men,Plain);
            foreach(var b in men)
            {
                if(come>=q.need-q.have) break;
                b.Grade=Mathf.Clamp(q.need-1,0,Raids.grades);
                float turn=come*137+q.need*40;
                var at=q.at+Quaternion.Euler(0,turn,0)*Vector3.forward*(1.6f+.4f*come);
                if(!NavMesh.SamplePosition(at,out var ground,3,NavMesh.AllAreas)) continue;
                // They sit in a ring and look at each other.
                var from=seen && NavMesh.SamplePosition(way+at-q.at,out var edge,3,NavMesh.AllAreas)?edge.position:seen?way:ground.position;
                b.Lurk(from,ground.position,way,q.at);
                come++;
            }
            if(come>0) lair=q;
            return come>0;
        }
        // One less at the hideout, whether he fell or ran away for good. The leader wants a free road, not a list of who struck.
        void Thinned()
        {
            var q=lair;
            bool changed=false;
            foreach(var (who,e) in Parties())
            {
                if(q.have>=q.need || !e.taken.Contains(q)) continue;
                q.have++;
                changed=true;
                Say(who,q.have<q.need?$"Ватага рідшає  •  {q.have} з {q.need}":$"Ватагу розігнано  •  повертайтеся до {AskerOf(q)}");
            }
            if(!changed) return;
            Repost();
            SaveSoon();
        }

        // ------------------------------------------------------------ the talk
        bool Fulfilled(Fighter f,Quest q)=>q.have+(q.kind==QuestKind.Goods && Known(q.target,out var i)?f.Bag[i]:0)>=q.need;
        string Audience(Fighter f,Ties t,Errands e,Regard r,FolkHouse h,string hello)
        {
            var o=h.Rule.office;
            if(e.taken.Find(x=>x.by==h.Rule.id) is {} q)
                return hello+" "+(Fulfilled(f,q)?"Бачу, справу зроблено. Доповідайте.":q.kind==QuestKind.Letter?"Лист іще у вас? Там на нього чекають.":"Чекаю на добрі вісті.");
            bool crown=h.Rule.side is not (Side.Host or Side.Free);
            if(Credit(t,h.Rule.side,h)<o.trust && !Novice(f,h) && Sent(f,t,h)==null) return $"{hello} Я про вас іще мало чув. Хай спершу {h.Rule.side switch{Side.Crown=>"війт і шафар",Side.Tsar=>"піддячий і сотник",Side.Khan=>"митник і старшина варти",Side.Free=>"товариші",_=>"писар і обозний"}} скажуть за вас добре слово.";
            if(Offer(f,t,e,r,h) is not {} ask) return hello+" "+(r.served>=Camp.daily?"На сьогодні справ досить. Приходьте завтра.":h.Rule.talk[t.tale%h.Rule.talk.Length]);
            if(ask.Passed) return $"{hello} {RankOf(h).name} {ask.from} шукає людину для справи. Візьметеся?";
            return hello+" "+(ask.kind==QuestKind.Letter?"Маю лист, а гінці всі в дорозі. Віднесете?":ask.kind==QuestKind.Goods?crown?"Замкові потрібні припаси. Виручите?":"Війську потрібні припаси. Виручите?":
                ask.Band?"Коло шляху засіла ватага. Людей послати не можу. Візьметеся?":ask.Bear?crown?"Ведмідь тримає дорогу, і вози стоять. Впораєтеся?":"Ведмідь перейняв дорогу нашим роз’їздам. Впораєтеся?":crown?"Звір підходить до самих пасовищ. Допоможете?":"Звір лякає наших коней. Допоможете?");
        }
        string TakeOn(Fighter f,Ties t,Errands e,FolkHouse h,out bool ok)
        {
            ok=false;
            if(!t.offers.TryGetValue(h.Rule.id,out var q) || e.taken.Exists(x=>x.by==h.Rule.id)) return Gone;
            var r=RegardOf(t,h.Rule.id);
            t.offers.Remove(h.Rule.id);
            if(q.until<=Seconds || q.kind==QuestKind.Hunt && Sought(q.Key) || q.Band && lair!=null || q.Passed && Posted(h)?.id!=q.id) return "Цю справу вже залагоджено";
            if(q.Passed) Now(RankOf(h)).order=Array.Empty<Quest>();
            r.served++;
            q.taken=true;
            q.until=Seconds+Camp.days*86400;
            e.taken.Add(q);
            Repost();
            FolkRevision++;
            ok=true;
            return "Доручення прийнято  •  ‹J›";
        }
        string Decline(Ties t,FolkHouse h)
        {
            if(!t.offers.Remove(h.Rule.id,out var q)) return null;
            if(q.Passed) t.passed=q.id; else if(q.until>Seconds) RegardOf(t,h.Rule.id).served++;
            FolkRevision++;
            return null;
        }
        string Account(Fighter f,Ties t,Errands e,FolkHouse h,out bool ok)
        {
            ok=false;
            if(e.taken.Find(x=>x.by==h.Rule.id) is not {} q) return Gone;
            var no=Finish(f,e,h,true,f.Bag,null,q.id,out int coins);
            ok=no==null || no.StartsWith(Part);
            return no ?? $"Дякуємо!  +{coins} монет  •  вам вірять більше";
        }
        // A promise that was broken costs the regard of the one who asked.
        string Disappoint(Errands e,Quest q)
        {
            if(HouseNamed(q.by) is {} h && TiesOf(e) is {} t)
            {
                Warm(RegardOf(t,h.Rule.id),-Camp.loss);
                FolkRevision++;
                return $"приязнь {h.Rule.office.to} −{Camp.loss}";
            }
            e.Trust(-Village.loss);
            return "репутація −"+Village.loss;
        }
    }
}

