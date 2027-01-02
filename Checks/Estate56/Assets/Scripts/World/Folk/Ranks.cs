using System;
using System.Collections.Generic;
using UnityEngine;

namespace Conclusion.World
{
    // What the holder of a rank decides once a day for the whole land.
    public enum Decree { Watch, Purchase, Cargo, Toll }

    // A place in the service of a leader. A man of the camp holds it until a player earns it.
    [Serializable] public sealed class Rank
    {
        public string id="", name="", address="";
        [Tooltip("The household of the leader, and the one who serves while no player does")] public string home="", man="";
        [Tooltip("A certificate of any of these opens the door")] public Course[] courses={};
        public Decree decree;
        [Tooltip("Coins for a day with a deed")] public int pay=40;
    }

    // Ours [ПРОПОЗИЦІЯ] except the formula. What the sources say about such posts is in Docs/Research/ranks-1648.md. Every number is a [ТЕСТ].
    [Serializable] public sealed class RankRules
    {
        [Header("LOGIC 11.2, the score of a candidate")] public float skill=10;
        public float trust=.3f, regard=.2f, term=5, ally=10, scandal=20;
        [Tooltip("What the shop, the tavern and the school of a man add: points for one of their fame, and at most")] public float renown=.1f, renownMost=12;
        [Tooltip("A certificate is one point of skill, and so are these many errands for the leader")] public int errands=2;
        public int skillMost=5;
        [Tooltip("From here on the hetman himself speaks for a man")] public float allied=60;
        [Tooltip("The score of the man of the camp, and how far worlds differ in it")] [NonSerialized] public float rival=50, spread=4;
        [Header("Block 43, the ladder to an office")] [Tooltip("Errands done for the leader himself")] [NonSerialized] public int proven=3;
        [Tooltip("Other houses of the same land that vouch for a man, and the regard with which they do")] [NonSerialized] public int sureties=2;
        [NonSerialized] public float surety=35;
        [Tooltip("A feast for the community, paid together with the plea")] [NonSerialized] public int feast=300;
        [Header("How a rank is given")] [Tooltip("The regard of the leader")] public float asks=40;
        [Tooltip("Game hours a leader thinks, so that others can ask too")] public float thinks=1;
        [Header("Service")] [Tooltip("Days with a deed that make a whole term")] public int days=3;
        public int bonus=60;
        [Tooltip("Game hours in the world before a day without a deed counts. A whole day is twenty real minutes")] public float hours=8;
        [Tooltip("Warnings in a row that end the service")] public int warnings=3;
        [Tooltip("Below this regard every day brings a warning")] public float low=25;
        [Tooltip("Days of the world without the holder after which the place is given away: three real days of a server that never rests")] public float away=216;
        [Tooltip("The same while somebody else asks for it: one real day")] public float waits=72;
        [Header("What the decree of the day does")] [Tooltip("The army pays so many times more, and takes so many times more")] public float dear=1.5f;
        public int more=2;
        [Tooltip("An errand passed on to somebody else pays more")] public float passed=1.25f;
        [Tooltip("What the holder gains with his leader when somebody else has done it")] public float credit=2;
        [Tooltip("How often the man of the camp keeps his patrol on the road")] public float road=.6f;

        public Rank[] list=
        {
            new(){id="Otaman",name="Наказний отаман",address="пане отамане",home="Hetman",man="Данило",courses=new[]{Course.Tactics},decree=Decree.Watch,pay=60},
            new(){id="Penman",name="Помічник писаря",address="пане помічнику",home="Scribe",man="Семен",courses=new[]{Course.Diplomacy,Course.Administration},decree=Decree.Cargo,pay=45},
            new(){id="Steward",name="Помічник обозного",address="пане помічнику",home="Quarter",man="Яків",courses=new[]{Course.Supply,Course.Finance},decree=Decree.Purchase,pay=45},
            // Over the river. Docs/Research/commonwealth-1648.md.
            new(){id="Sergeant",name="Десятник гайдуків",address="пане десятнику",home="Castle",man="Стефан",courses=new[]{Course.Tactics},decree=Decree.Watch,pay=60},
            new(){id="Councillor",name="Райця",address="пане райце",home="Reeve",man="Томаш",courses=new[]{Course.Trade,Course.Administration},decree=Decree.Toll,pay=40},
            new(){id="Aide",name="Помічник шафара",address="пане помічнику",home="Stores",man="Лесько",courses=new[]{Course.Supply,Course.Finance},decree=Decree.Purchase,pay=45}
        };
    }

    // Somebody asks for a rank. The score is from the last moment he was here.
    [Serializable] public sealed class Plea { public string who="", name=""; public float score; public double at; }
    [Serializable] public sealed class RankData
    {
        // An empty holder is the man of the camp.
        public string id="", holder="", name="", pick="";
        // How many people have held it so far, so that a deed is not written down to the next one.
        public int served, strikes, tenure;
        public float score;
        public bool did, chosen;
        // Game seconds the holder was in the world today, and since he was last seen.
        public double here, away;
        // What the strangers have paid at the gate and the holder has not been given yet.
        public float till;
        // Nothing or one errand for somebody else.
        public Quest[] order={};
        public Plea[] pleas={};
    }
    // The same for the eyes of one player, without anybody's identity.
    [Serializable] public sealed class RankNews
    {
        public string id="", name="", pick="";
        public int slot=-1, served, strikes, others;
        public float rival;
        public bool player, mine, did, chosen, posted;
        // When his plea is answered. Below zero he has not asked, zero is the end of the term.
        public double answer=-1;
    }
    public readonly struct Merit
    {
        public readonly float skill, trust, regard, terms, ally, scandals, renown;
        public float Total=>skill+trust+regard+terms+ally+renown-scandals;
        public Merit(float skill,float trust,float regard,float terms,float ally,float scandals,float renown=0) { this.renown=renown; this.skill=skill; this.trust=trust; this.regard=regard; this.terms=terms; this.ally=ally; this.scandals=scandals; }
    }

    // Ranks of the army. The same rules for the hero, for a guest and on a dedicated server.
    public sealed partial class HamletServer
    {
        public const string Road="road", Yard="yard";
        RankRules Duty=>farm.ranks;
        readonly List<RankData> ranks=new();
        RankNews[] rankNews=Array.Empty<RankNews>();
        (int,int) rankNewsAt=(-1,-1);
        public Side SideOf(Rank k)=>HouseNamed(k?.home)?.Rule.side ?? Side.Host;
        public Rank RankOf(FolkHouse h)=>h==null?null:Array.Find(Duty.list,k=>k.home==h.Rule.id);
        Rank Named(string id)=>Array.Find(Duty.list,k=>k.id==id);
        RankData Now(Rank k)=>ranks.Find(d=>d.id==k.id);
        RankData Held(Fighter f)=>f==null?null:ranks.Find(d=>d.holder!="" && d.holder==f.Key);

        // Everything about ranks as the player at this computer sees it.
        public RankNews[] Ranks
        {
            get
            {
                if(Visiting || rankNewsAt==(FolkRevision,Visitors.Count)) return rankNews;
                rankNewsAt=(FolkRevision,Visitors.Count);
                return rankNews=NewsFor(Owner,0);
            }
        }
        public RankNews NewsOf(Rank k)=>k==null?null:Array.Find(Ranks,n=>n.id==k.id);
        public Rank MyRank=>Array.Find(Ranks,n=>n.mine) is {} n?Named(n.id):null;
        // Which rank the player in this seat has, for the sign over his head.
        public string TitleOf(int slot)=>Array.Find(Ranks,n=>n.player && !n.mine && n.slot==slot) is {} n?Named(n.id)?.name:null;
        // A man of the camp who serves in the place of a player.
        public string TitleOf(Neighbour n)=>Array.Find(Duty.list,k=>k.man==n.called && NewsOf(k) is {player:false}) is {} k?k.name:null;

        RankNews[] NewsFor(string key,int own)
        {
            var list=new RankNews[ranks.Count];
            for(int i=0;i<list.Length;i++)
            {
                var d=ranks[i];
                bool mine=d.holder!="" && d.holder==key;
                var plea=Array.Find(d.pleas,p=>p.who==key);
                list[i]=new RankNews{id=d.id,name=d.name,pick=d.pick,player=d.holder!="",mine=mine,slot=mine?own:SeatOf(d.holder),posted=d.order.Length>0,rival=Mathf.Round(d.score*10)/10,
                    others=d.pleas.Length-(plea==null?0:1),answer=plea==null?-1:d.holder!=""?0:DueOf(d)};
                if(mine) { list[i].served=d.served; list[i].strikes=d.strikes; list[i].did=d.did; list[i].chosen=d.chosen; }
            }
            return list;
        }
        int SeatOf(string key)=>key==""?-1:key==Owner?Hosted?0:-1:Visitors.Find(v=>v.Key==key) is {} v?v.Slot:-1;
        double DueOf(RankData d)
        {
            double first=double.MaxValue;
            foreach(var p in d.pleas) first=Math.Min(first,p.at);
            return first+Duty.thinks*3600;
        }

        internal void InitRanks()
        {
            ranks.Clear();
            foreach(var k in Duty.list)
            {
                var d=new RankData{id=k.id};
                ranks.Add(d);
                Deputize(d,k);
            }
        }
        // Another one holds it. The decree of this day and a posted errand stay as they are.
        static void Anew(RankData d)
        {
            d.tenure++;
            d.served=d.strikes=0;
            d.did=false;
            d.here=d.away=0;
            d.till=0;
        }
        // Whatever ends the service, the part of the toll he has earned waits for him.
        void Reckon(RankData d,Rank k)
        {
            if(d.holder=="" || d.till<1 || RegardOf(d.holder,k.home) is not {} r) return;
            int coins=Mathf.FloorToInt(d.till);
            r.owed+=coins;
            d.till-=coins;
        }
        // The man of the camp steps in.
        void Deputize(RankData d,Rank k)
        {
            Reckon(d,k);
            d.holder="";
            d.name=k.man;
            Anew(d);
            d.score=RivalOf(k);
            if(d.pick=="") d.pick=Habit(k);
            FolkRevision++;
        }
        float RivalOf(Rank k)=>Duty.rival+Duty.spread*(Neighbour.Mix(k.id+k.man,worldSeed,7)%201/100f-1);

        // ------------------------------------------------------------ the score. LOGIC 11.2
        Merit MeritOf(Rank k,Ties t,StudyData s,string who)=>MeritOf(k,home=>t.regards.TryGetValue(home,out var r)?r:null,s,who);
        // Of anybody who has ever been here, from the file when he is away.
        Merit MeritOf(Rank k,string who)=>TiesOf(who) is {} t?MeritOf(k,t,StudyOf(who),who):MeritOf(k,home=>Absent(who,home),StudyOf(who) ?? new StudyData(),who);
        Merit MeritOf(Rank k,Func<string,Regard> regards,StudyData s,string who)
        {
            var r=regards(k.home);
            float all=0;
            int leaders=0;
            var side=SideOf(k);
            foreach(var h in houses) if(Leads(h) && h.Rule.side==side) { leaders++; all+=regards(h.Rule.id)?.opinion ?? Folk.start; }
            int papers=Array.FindAll(k.courses,c=>Has(s,c)).Length, skill=Mathf.Min(Duty.skillMost,papers+(r==null?0:r.done/Mathf.Max(1,Duty.errands)));
            // Nobody is kept out for his birth or faith in this version, so the historical share is always one.
            return new Merit(Duty.skill*skill,Duty.trust*all/Mathf.Max(1,leaders),Duty.regard*(r?.opinion ?? Folk.start),Duty.term*(r?.terms ?? 0),
                regards(Chief(side)) is {} chief && chief.opinion>=Duty.allied?Duty.ally:0,Duty.scandal*(r?.scandals ?? 0),Mathf.Min(Duty.renownMost,Duty.renown*RenownOf(who)));
        }
        public Merit MeritOf(Rank k)=>MeritOf(k,ties,study,Owner);
        // What a man still lacks before he may ask. Null when the leader will hear him.
        string Unfit(Fighter f,Rank k,Ties t,StudyData s,bool serves)
        {
            // LOGIC 11.2, who may be chosen at all: only a subject of that side.
            if(f.Side!=SideOf(k)) return "Лише для підданих:  "+Labels.Name(SideOf(k));
            if(serves) return "Ви вже на службі. Спершу складіть посаду";
            foreach(var (done,text) in Rungs(f,k,t,s)) if(!done) return "Ще треба:  "+text;
            return null;
        }
        // Block 43. An office is a ladder: every rung can be seen from the ground.
        List<(bool done,string text)> Rungs(Fighter f,Rank k,Ties t,StudyData s)
        {
            t.regards.TryGetValue(k.home,out var r);
            float opinion=r?.opinion ?? Folk.start;
            int done=r?.done ?? 0, stand=0;
            var side=SideOf(k);
            foreach(var h in houses) if(h.Rule.side==side && h.Rule.id!=k.home && t.regards.TryGetValue(h.Rule.id,out var x) && x.opinion>=Duty.surety) stand++;
            return new(){
                (Array.Exists(k.courses,c=>Has(s,c)),"свідоцтво з науки: "+Papers(k)),
                (done>=Duty.proven,$"доручення для {OfficeOf(k)}: {Mathf.Min(done,Duty.proven)} з {Duty.proven}"),
                (opinion>=Duty.asks,$"приязнь {OfficeOf(k)}: {Mathf.Min(opinion,Duty.asks):0} з {Duty.asks:0}"),
                (stand>=Duty.sureties,$"порука інших дворів, де приязнь {Duty.surety:0}: {Mathf.Min(stand,Duty.sureties)} з {Duty.sureties}"),
                (f.Bag[Item.Coin]>=Duty.feast,$"частування для громади: {Duty.feast} монет із собою")
            };
        }
        public IReadOnlyList<(bool done,string text)> StepsTo(Rank k)=>Rungs(Hero,k,ties,study);
        public static string Papers(Rank k)=>string.Join(" або ",Array.ConvertAll(k.courses,c=>Labels.Name(c).ToLower()));
        public bool HasPaperFor(Rank k)=>Array.Exists(k.courses,Passed);
        public string Unfit(Rank k)=>Unfit(Hero,k,ties,study,MyRank!=null);

        string Plead(Fighter f,Ties t,Rank k,out bool ok)
        {
            ok=false;
            var d=Now(k);
            var s=StudyOf(f);
            if(Held(f)==d) return "Ця посада вже ваша";
            if(Unfit(f,k,t,s,Held(f)!=null) is {} no) return no;
            if(Array.Exists(d.pleas,p=>p.who==f.Key)) return "Ваше прохання вже чекає";
            if(Duty.feast>0 && !f.Bag.Take(Item.Coin,Duty.feast)) return $"Потрібно {Duty.feast} монет на частування";
            // One wish at a time: a new plea takes back the older one.
            foreach(var x in ranks) x.pleas=Array.FindAll(x.pleas,p=>p.who!=f.Key);
            Array.Resize(ref d.pleas,d.pleas.Length+1);
            d.pleas[^1]=new Plea{who=f.Key,name=CallName(f),score=MeritOf(k,t,s,f.Key).Total,at=Seconds};
            RegardOf(t,k.home).verdict="";
            FolkRevision++;
            ok=true;
            return d.holder==""?$"Громаду почастовано, прохання подано  •  {k.name}":"Прохання подано  •  посада зайнята, рішення наприкінці служби";
        }
        static string CallName(Fighter f)=>f.guest is null?Link.PlayerName:f.guest.Name;

        // Every decision has a reason, and whoever asked hears it.
        void Decide(RankData d,Rank k)
        {
            Refresh(d,k);
            var list=new List<Plea>(d.pleas);
            list.RemoveAll(p=>ranks.Exists(x=>x!=d && x.holder==p.who));
            list.Sort((a,b)=>a.score!=b.score?b.score.CompareTo(a.score):a.at.CompareTo(b.at));
            d.pleas=Array.Empty<Plea>();
            FolkRevision++;
            if(list.Count==0) return;
            string holder=d.holder, rival=d.name;
            float had=d.score, near=had;
            var best=list[0];
            bool won=best.score>had;
            if(list.Count>1 && list[1].score>had) { rival=list[1].name; near=list[1].score; }
            if(won)
            {
                Reckon(d,k);
                d.holder=best.who;
                d.name=best.name;
                d.score=best.score;
                Anew(d);
                Proclaim(best.who,$"{best.name}  •  тепер {k.name.ToLower()}");
                if(holder!="") Answer(holder,k,$"Посаду передано: {best.name} має бал {best.score:0}, у вас {had:0}. Вашу службу зараховано","Дякую за службу. Тепер черга іншого.");
            }
            foreach(var p in list)
            {
                if(p==best && won) Answer(p.who,k,$"Вас призначено: {k.name}. Ваш бал {p.score:0}, {rival} має {near:0}","Вітаю на службі. Не підведіть.");
                else Answer(p.who,k,$"Відмовлено: {d.name} має бал {d.score:0}, у вас {p.score:0}. {Advice(k,p.who)}","Цього разу служитиме інший. Приходьте ще.");
            }
            SaveSoon();
        }
        // What would have helped the most.
        string Advice(Rank k,string who)
        {
            var m=MeritOf(k,who);
            float skill=1-m.skill/(Duty.skill*Duty.skillMost), trust=1-m.trust/(Duty.trust*100), regard=1-m.regard/(Duty.regard*100);
            if(skill*Duty.skill*Duty.skillMost>=Mathf.Max(trust*Duty.trust,regard*Duty.regard)*100) return $"Найбільше бракує справ для {OfficeOf(k)}";
            return trust*Duty.trust>=regard*Duty.regard?"Найбільше бракує довіри інших керівників":$"Найбільше бракує приязні {OfficeOf(k)}";
        }
        string OfficeOf(Rank k)=>HouseNamed(k.home)?.Rule.office.to ?? "";
        internal Ties TiesOf(string who)=>who==Owner?ties:Visitors.Find(v=>v.Key==who)?.Ties;

        // To everybody but one.
        void Proclaim(string but,string text)
        {
            foreach(var f in Fighters) if(f.Key!=but) Say(f,text);
            if(!Hosted) Report(text);
        }
        // The word of the leader waits for a player who is away.
        void Answer(string who,Rank k,string text,string words)
        {
            if(TiesOf(who) is {} t)
            {
                RegardOf(t,k.home).verdict=text;
                if(Array.Find(folk,n=>n.home==k.home) is {} leader) t.Hear(leader.called,words);
                FolkRevision++;
                if(Fighters.Find(f=>f.Key==who) is {} f) { Say(f,text); return; }
            }
            else if(Absent(who,k.home) is {} r) r.verdict=text;
            else return;
        }
        Regard Absent(string who,string home)
        {
            var g=absent.Find(x=>KeyOf(x.id)==who);
            return g?.regards==null?null:Array.Find(g.regards,r=>r.home==home);
        }
        internal Regard RegardOf(string who,string home)=>TiesOf(who) is {} t?RegardOf(t,home):Absent(who,home);
        bool Present(string who)=>who==Owner?Hosted:Visitors.Exists(v=>v.Key==who);

        // The score is counted anew before every decision.
        void Refresh(RankData d,Rank k)
        {
            if(d.holder!="") d.score=MeritOf(k,d.holder).Total;
            foreach(var p in d.pleas) p.score=MeritOf(k,p.who).Total;
        }

        // ------------------------------------------------------------ the days of service
        void RankTick(double elapsed)
        {
            foreach(var k in Duty.list)
            {
                var d=Now(k);
                if(d.holder!="")
                {
                    if(Present(d.holder)) { d.here+=elapsed; d.away=0; }
                    else if((d.away+=elapsed)>(d.pleas.Length>0?Duty.waits:Duty.away)*86400)
                    {
                        Answer(d.holder,k,$"Вас довго не було, і {OfficeOf(k)} служить {k.man}. Проситися можна знову","Довго вас не було. Служба не чекає.");
                        Deputize(d,k);
                        SaveSoon();
                    }
                }
                if(d.order.Length>0 && Seconds>=d.order[0].until) { d.order=Array.Empty<Quest>(); FolkRevision++; }
                if(d.holder=="" && d.pleas.Length>0 && Seconds>=DueOf(d)) Decide(d,k);
            }
        }
        // Every morning: what yesterday was like, and what this day brings.
        void RankDawn(int ended)
        {
            foreach(var k in Duty.list)
            {
                var d=Now(k);
                if(d.holder!="") Account(d,k,ended);
                d.did=d.chosen=false;
                d.here=0;
                d.pick=Habit(k);
                if(d.holder!="" && Fighters.Find(f=>f.Key==d.holder) is {} man) Say(man,$"Новий день служби  •  дайте наказ і спитайте справу в {OfficeOf(k)}");
            }
            FolkRevision++;
        }
        void Account(RankData d,Rank k,int ended)
        {
            string who=d.holder, to=OfficeOf(k);
            var r=RegardOf(who,k.home);
            if(r==null) return;
            bool idle=!d.did && d.here>=Duty.hours*3600, cold=r.opinion<Duty.low;
            Refresh(d,k);
            Reckon(d,k);
            if(d.did)
            {
                if(Earn(r,k,ended)) d.served++;
                if(!cold) d.strikes=0;
            }
            if(idle || cold && d.here>0)
            {
                d.strikes++;
                if(d.strikes>=Duty.warnings)
                {
                    r.scandals++;
                    Answer(who,k,$"Вас звільнено: {(cold?"приязнь "+to+" упала нижче "+Duty.low.ToString("0"):"кілька днів без жодної справи")}. Посаду знову має {k.man}","Службі кінець. Довіру доведеться заслужити знову.");
                    Proclaim(who,$"{d.name}  •  більше не {k.name.ToLower()}");
                    Deputize(d,k);
                    SaveSoon();
                    return;
                }
                Answer(who,k,$"Попередження {d.strikes} з {Duty.warnings}: {(cold?"приязнь "+to+" надто низька":"учора не було жодної справи для "+to)}","Чекаю від вас справ, а не обіцянок.");
            }
            if(d.served<Duty.days) return;
            // A whole term. Others may be better by now, and then he leaves with honour.
            d.served=0;
            r.terms++;
            r.owed+=Duty.bonus;
            Answer(who,k,$"Службу зараховано: {Duty.days} дні зі справою. Платня й нагорода чекають у {to}","Добра служба. Так і тримайте.");
            Refresh(d,k);
            if(d.pleas.Length>0) Decide(d,k);
            SaveSoon();
        }
        // One day is paid once, even when he has left and come back in it.
        static bool Earn(Regard r,Rank k,int day)
        {
            if(r.paid==day) return false;
            r.paid=day;
            r.owed+=k.pay;
            return true;
        }
        // An errand for the leader is done, by the holder himself or by whom he has sent.
        internal void Serviced(Fighter by,FolkHouse asker,Quest q)
        {
            var k=RankOf(asker);
            if(k==null || Now(k) is not {} d || d.holder=="") return;
            bool own=d.holder==by.Key, sent=!own && q.Passed && q.tenure==d.tenure;
            if(!own && !sent) return;
            if(sent && RegardOf(d.holder,k.home) is {} r) Warm(r,Duty.credit);
            string news=(sent?$"{CallName(by)}  •  ваш наряд виконано":"Службу цього дня виконано")+(d.did?"":"  •  платня +"+k.pay);
            if((sent || !d.did) && Fighters.Find(f=>f.Key==d.holder) is {} man) Say(man,news);
            d.did=true;
            FolkRevision++;
        }

        string Resign(Fighter f,Rank k,out bool ok)
        {
            ok=false;
            var d=Now(k);
            if(Held(f)!=d) return "Це не ваша посада";
            // The deed of this day is paid all the same.
            if(d.did && RegardOf(f.Key,k.home) is {} r) Earn(r,k,folkDay);
            Answer(f.Key,k,"Ви склали посаду. Проситися можна знову","Шкода. Двері для вас відчинені.");
            Proclaim(f.Key,$"{d.name}  •  більше не {k.name.ToLower()}");
            Deputize(d,k);
            ok=true;
            return null;
        }
        string PayOff(Fighter f,Regard r,out bool ok)
        {
            ok=false;
            if(r.owed<=0) return "Платні поки немає";
            if(!f.Bag.Add(Item.Coin,r.owed)) return "Немає місця для монет";
            Deed(f,Course.Finance,r.owed);
            string text=$"Платня  •  +{r.owed} монет";
            r.owed=0;
            FolkRevision++;
            ok=true;
            return text;
        }

        // ------------------------------------------------------------ an errand for somebody else
        Quest Posted(FolkHouse h)=>RankOf(h) is {} k && Now(k) is {order:{Length:>0}} d && d.order[0].until>Seconds?d.order[0]:null;
        // The posted errand as this player may have it.
        Quest Sent(Fighter f,Ties t,FolkHouse h)=>Posted(h) is {} q && t.passed!=q.id && Held(f)?.id!=RankOf(h).id?q:null;
        string PassOn(Fighter f,Ties t,Rank k,FolkHouse h,out bool ok)
        {
            ok=false;
            var d=Now(k);
            if(Held(f)!=d) return "Це не ваша посада";
            if(d.order.Length>0) return "Один наряд уже чекає на охочого";
            if(!t.offers.TryGetValue(h.Rule.id,out var q) || q.until<=Seconds) return "Спершу спитайте, що треба зробити";
            t.offers.Remove(h.Rule.id);
            RegardOf(t,h.Rule.id).served++;
            q=q.Shift(0);
            q.from=d.name;
            q.tenure=d.tenure;
            t.passed=q.id;
            q.reward=Mathf.RoundToInt(q.reward*Duty.passed);
            q.until=Seconds+Camp.offerHours*3600;
            d.order=new[]{q};
            FolkRevision++;
            Proclaim(f.Key,$"{k.name} {d.name} шукає охочого  •  питайте {h.Rule.office.to}");
            ok=true;
            return "Наряд оголошено  •  хто візьметься, той служить і за вас";
        }

        // ------------------------------------------------------------ the decree of the day
        // What can be chosen, the same list on every computer. Lots and goods have names, not numbers.
        public List<string> Choices(Rank k)
        {
            var list=new List<string>();
            switch(k.decree)
            {
                case Decree.Watch:
                    // Each side guards its own land.
                    var side=SideOf(k);
                    list.Add(side==Side.Crown?Bridge:Road);
                    if(side==Side.Host) list.Add(Yard);
                    foreach(var e in estates) if(SideOf(e.Lot)==side) list.Add("lot"+e.Lot);
                    break;
                case Decree.Purchase:
                    if(HouseNamed(k.home) is {} h) foreach(var w in h.Rule.wants) list.Add(w.item.ToString());
                    break;
                case Decree.Toll:
                    list.Add(Usual);
                    list.Add(Free);
                    list.Add(Heavy);
                    break;
                default:
                    foreach(var g in marketConfig.goods) list.Add(g.item.ToString());
                    break;
            }
            return list;
        }
        public string NameOf(Rank k,string pick)
        {
            if(k.decree==Decree.Toll) return pick==Free?"Вільний торг":pick==Heavy?"Подвійне мито":"Звичайне мито";
            if(k.decree!=Decree.Watch) return Known(pick,out var i)?Labels.Name(i):"";
            return pick==Road?"Шлях":pick==Bridge?"Шлях до Мостища":pick==Yard?"Хутір":LotIn(pick) is >=0 and var lot && EstateAt(lot) is {} e?"Садиба: "+e.Name:"Чиста ділянка";
        }
        // One line for everybody.
        public string DecreeLine(Rank k,string pick)=>k.decree switch
        {
            Decree.Watch when SideOf(k)>Side.Crown=>Labels.Name(SideOf(k))+" • варта • "+NameOf(k,pick),
            Decree.Purchase when SideOf(k)>Side.Crown=>HouseNamed(k.home).Rule.place+" • закупівля • "+NameOf(k,pick),
            Decree.Watch when SideOf(k)==Side.Crown=>pick==Bridge?"Гайдуки стережуть шлях, крам до Мостища дійде цілим":"Гайдуки стережуть садибу"+(LotIn(pick) is >=0 and var far && EstateAt(far) is {} x?" гравця "+x.Name:""),
            Decree.Watch=>pick==Road?"Дозор стереже шлях, віз Микити дійде цілим":pick==Yard?"Дозор стереже хутір":"Дозор стереже садибу"+(LotIn(pick) is >=0 and var lot && EstateAt(lot) is {} e?" гравця "+e.Name:""),
            Decree.Toll=>pick==Free?"У Мостищі вільний торг, чужі мита не платять":pick==Heavy?$"У Мостищі подвійне мито для чужих, {Mathf.RoundToInt(Border.toll*Border.heavy*100)}%":$"У Мостищі звичайне мито для чужих, {Mathf.RoundToInt(Border.toll*100)}%",
            Decree.Purchase=>$"{(SideOf(k)==Side.Crown?"Замок":"Військо")} скуповує: {NameOf(k,pick).ToLower()}. Платить у {Duty.dear:0.#} раза більше",
            _=>$"Микиту просять завтра привезти: {NameOf(k,pick).ToLower()}"
        };
        static int LotIn(string pick)=>pick!=null && pick.StartsWith("lot") && int.TryParse(pick.Substring(3),out int n)?n:-1;
        string Pick(Decree what,Side side=Side.Host) { foreach(var n in Ranks) if(Named(n.id) is {} k && k.decree==what && SideOf(k)==side) return n.pick; return ""; }
        public bool Guarded(string place){
            if(Pick(Decree.Watch)==place || Pick(Decree.Watch,Side.Crown)==place)return true;
            int lot=LotIn(place);
            return lot>=0 && Pick(Decree.Watch,SideOf(lot))==place;
        }
        internal Standing Dispatch48(Side side,int slot){
            int lot=LotIn(Pick(Decree.Watch,side));
            if(lot<0||!land||lot>=land.lots.Length||SideOf(lot)!=side)return null;
            int index=4+2*lot+slot;
            return index<watch.Length?watch[index]:null;
        }
        static string Place(int lot)=>lot<0?Yard:"lot"+lot;
        public Item Coveted(Side side)=>Known(Pick(Decree.Purchase,side),out var i)?i:Item.Count;
        bool Sought(FolkHouse h,Want w){
            if(!Leads(h))return false;
            if(h.Rule.side<=Side.Crown)return w.item==Coveted(h.Rule.side);
            var k=RankOf(h);
            return k!=null && k.decree==Decree.Purchase && Known(NewsOf(k)?.pick??"",out var item) && w.item==item;
        }
        bool Trades(FolkHouse h)=>h.Rule.side==Side.Crown && Fair;
        // The army pays more today for what its steward looks for.
        public int PayFor(FolkHouse h,Want w)
        {
            float more=(Sought(h,w)?Duty.dear:1)*(Trades(h)?Border.dear:1)*(h.Rule.side is Side.Tsar or Side.Khan && WarsOf(h.Rule.side)>0?Politics.dear:1);
            return more>1?Mathf.CeilToInt(w.pay*more-.001f):w.pay;
        }
        public int Hold(FolkHouse h,Want w)=>Mathf.RoundToInt(w.full*(Sought(h,w)?Duty.more:1)*(Trades(h)?Border.more:1));
        // What is left of a sum after the gate has had its part.
        static int Net(int coins,float toll)=>toll<=0?coins:Mathf.Max(1,Mathf.FloorToInt(coins*(1-toll)+.001f));
        public int EarnedFor(FolkHouse h,Want w,int n)=>Net(n*PayFor(h,w),Toll(h));
        // Before the cart leaves the merchant reads the letter once more.
        void Instruct()
        {
            var d=Now(Array.Find(Duty.list,k=>k.decree==Decree.Cargo));
            Market.Wish=Known(d.pick,out var i)?Array.FindIndex(marketConfig.goods,g=>g.item==i):-1;
            Market.Urged=d.chosen;
        }

        // What the man of the camp would do, or a deputy: he follows the need, not his friends.
        string Habit(Rank k)
        {
            var dice=new System.Random(unchecked(worldSeed*13+FolkDays*7919+Neighbour.Mix(k.id,0,0)));
            var list=Choices(k);
            if(k.decree==Decree.Watch) return dice.NextDouble()<Duty.road || list.Count<2?list[0]:list[1+dice.Next(list.Count-1)];
            // On a market day guests are worth more than their toll.
            if(k.decree==Decree.Toll) return dice.NextDouble() is var luck && luck<(Fair?.5:.15)?Free:luck>.88?Heavy:Usual;
            string best=list.Count>0?list[0]:"";
            float least=float.MaxValue;
            foreach(var x in list)
            {
                if(!Known(x,out var i)) continue;
                float has=1;
                if(k.decree==Decree.Cargo) has=Market==null?1:Market.Plenty(Array.FindIndex(marketConfig.goods,g=>g.item==i));
                else if(HouseNamed(k.home) is {} h && Array.Find(h.Rule.wants,w=>w.item==i) is {} want) has=h.Has(i)/(float)want.full;
                has+=(float)dice.NextDouble()*.1f;
                if(has>=least) continue;
                least=has;
                best=x;
            }
            return best;
        }
        string Proclaim(Fighter f,Rank k,int index,out bool ok)
        {
            ok=false;
            var d=Now(k);
            var list=Choices(k);
            if(Held(f)!=d) return "Це не ваша посада";
            if((uint)index>=list.Count) return "Такого наказу немає";
            if(d.chosen) return "Наказ на сьогодні вже дано";
            d.pick=list[index];
            d.chosen=true;
            FolkRevision++;
            Proclaim(f.Key,DecreeLine(k,d.pick));
            ok=true;
            return DecreeLine(k,d.pick);
        }
        // For the tests and tours: a decree without its holder.
        internal void Order(string rank,string pick,bool chosen=false) { var d=ranks.Find(x=>x.id==rank); d.pick=pick; d.chosen=chosen; FolkRevision++; }
        // Robbers have come to a yard that is watched.
        void Repel(int lot,RaidData d)
        {
            d.at=-1;
            d.last=Days;
            d.quiet=0;
            Herald(lot,$"Дозор відігнав розбійників від {(lot<0?"хутора":"вашої садиби")}");
            SaveSoon();
        }

        // Where the patrol stands today. The same on every computer.
        [Tooltip("Two places at the road, two at the old yard and two at every lot")] public Standing[] watch=Array.Empty<Standing>();
        [Tooltip("Two places at the road to the town")] public Standing[] townRoad=Array.Empty<Standing>();
        internal Standing Beat(int man)
        {
            // Men 2 and 3 are the haiduks.
            bool far=man>1;
            if(far) man-=2;
            var pick=Pick(Decree.Watch,far?Side.Crown:Side.Host);
            if(far && LotIn(pick)<0) return (uint)man<(uint)townRoad.Length?townRoad[man]:null;
            int at=(pick==Yard?1:LotIn(pick) is >=0 and var lot?2+lot:0)*2+man;
            return (uint)at<(uint)watch.Length && watch[at]?watch[at]:watch.Length>man?watch[man]:null;
        }

        // ------------------------------------------------------------ saving
        RankData[] CaptureRanks()=>ranks.ToArray();
        void RestoreRanks(RankData[] list)
        {
            InitRanks();
            // The word of another version about a rank that is not known here is left out.
            if(list!=null) foreach(var x in list)
            {
                int at=ranks.FindIndex(r=>r.id==x.id);
                if(at<0) continue;
                var k=Named(x.id);
                ranks[at]=x;
                if(x.holder=="") { x.name=k.man; x.score=RivalOf(k); }
                x.order=Array.FindAll(x.order,q=>q.Good() && Somebodys(q));
                if(!Choices(k).Contains(x.pick)) x.pick=Habit(k);
            }
            FolkRevision++;
        }
        internal static bool Fine(RankData[] list)
        {
            static bool Good(double v)=>!double.IsNaN(v) && !double.IsInfinity(v);
            return list!=null && Array.TrueForAll(list,d=>d!=null && !string.IsNullOrEmpty(d.id) && d.holder!=null && d.name!=null && d.pick!=null && d.served>=0 && d.strikes>=0 && d.tenure>=0 && Good(d.score) && Good(d.here) && Good(d.away) && Good(d.till) && d.till>=0 &&
                d.order!=null && d.order.Length<=1 && Array.TrueForAll(d.order,q=>q!=null && q.Good()) && d.pleas!=null && Array.TrueForAll(d.pleas,p=>p!=null && !string.IsNullOrEmpty(p.who) && p.name!=null && Good(p.score) && Good(p.at)));
        }
        void Own(RankNews[] list)
        {
            if(list==null || !Array.TrueForAll(list,n=>n!=null && n.id!=null && n.name!=null && n.pick!=null)) return;
            rankNews=list;
        }
    }
}


