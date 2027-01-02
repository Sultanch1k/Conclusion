using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Conclusion.World
{
    public enum GameAct : byte { Dice, Deal, Hit, Stand, Call, Answer, Cancel, Bet }

    // Only the coins of the game are played for. The house always keeps a little, so that gambling takes coins out of the world
    // and never makes them, and a man who has lost enough for a day is sent home. Every number is a [ТЕСТ].
    [Serializable] public sealed class GameRules
    {
        [Tooltip("The dearest stake against the house, against a player, on a horse")] public int house=200, duel=2000, bet=300;
        [Tooltip("What one may lose to the house in a day of the game")] public int limit=500;
        [Tooltip("What a win at dice pays, two aces, the part the house takes of a duel, of what the owner of the tavern gets of every stake")] public float dice=.9f, aces=1.5f, cut=.03f, owner=.02f;
        [Tooltip("Seconds to think")] public float think=45;
        [Tooltip("Game seconds from one race to the next, and how long it runs. The part of the bets that is paid back")] public double every=14400, runs=3600; public float back=.90f;
        public const int horses=6;
        public static readonly string[] taverns={"Shynok","Kavyarnia","Banya","Fence"};
        // Thirty six cards, six to ace. The old count: jack 2, queen 3, king 4, ace 11.
        public static readonly int[] worth={6,7,8,9,10,2,3,4,11};
        public static readonly string[] faces={"6","7","8","9","10","В","Д","К","Т"};
        public static bool Aces(IList<int> c)=>c.Count==2 && c[0]%9==8 && c[1]%9==8;
        public static int Count(IList<int> c) { if(Aces(c)) return 21; int n=0; foreach(int x in c) n+=worth[x%9]; return n; }
    }
    // What a player sees of his own table. It travels with his stable, because that letter is his alone.
    [Serializable] public sealed class LuckData
    {
        // 0 nothing, 1 cards with the house, 2 cards with a player, 3 dice are thrown.
        public int game, stake, lost, day=-1, serial;
        public int[] mine={}, theirs={};
        public bool stood; public string rival="", last="";
        public bool Plays=>game is 1 or 2;
        internal LuckData Sound()
        {
            mine=Array.FindAll(mine ?? Array.Empty<int>(),c=>(uint)c<36); theirs=Array.FindAll(theirs ?? Array.Empty<int>(),c=>(uint)c<36);
            stake=Mathf.Max(0,stake); lost=Mathf.Clamp(lost,-1000000,1000000); rival??=""; last??=""; return this;
        }
    }
    [Serializable] public sealed class GameCall { public int id, game, stake; public string place="", who="", name=""; }
    [Serializable] public sealed class HorseBet { public int race, horse, coins; public string who=""; }
    [Serializable] public sealed class TrackData { public int race=-1, winner; public string last=""; public HorseBet[] bets={}; }

    public sealed partial class HamletServer
    {
        public GameRules Games=>farm.games;
        sealed class Hand { public string key, place, name; public int stake; public List<int> deck, mine=new(), theirs=new(); public Hand other; public bool stood; public float end; }
        readonly Dictionary<string,Hand> hands=new();
        // Whose hand was ended while he was away: his stake is not given back a second time.
        readonly HashSet<string> settled=new();
        float gameLook;

        // ------------------------------------------------------------ where
        public bool Gambles(Neighbour n)=>n && (FirmOf(n) is {} p?Array.IndexOf(GameRules.taverns,p.id)>=0:HomeOf(n) is {} h && Array.Exists(h.Rule.services,s=>s.kind==Favour.Dice));
        public IEnumerable<GameCall> CallsAt(string place)=>firmLand.calls.Where(c=>c.place==place);
        public bool Mine(GameCall c)=>Visiting?c.name==Self2:c.who==Myself;

        // ------------------------------------------------------------ the race track: the same for every station, counted alike by everybody
        static uint Mix(int a,int b) { uint x=(uint)a*2654435761u^(uint)b*2246822519u; x^=x>>15; x*=2654435761u; return x^x>>13; }
        static float Lot48(int a,int b)=>(Mix(a,b)>>8)/16777216f;
        public int RaceNow=>(int)(Seconds/Games.every);
        public double RaceLeft=>(RaceNow+1)*Games.every-Games.runs-Seconds;
        public bool Running=>RaceLeft<=0;
        // From 0 to 1 while they run.
        public float RaceShare=>Mathf.Clamp01((float)(-RaceLeft/Games.runs));
        public TrackData Races=>firmLand.track;
        static float Strong(int race,int horse)=>.35f+Lot48(race,horse)*Lot48(race,horse+50)*2.4f;
        public float ChanceOf(int race,int horse) { float all=0; for(int i=0;i<GameRules.horses;i++) all+=Strong(race,i); return Strong(race,horse)/all; }
        // For one coin so many come back.
        public float OddsOf(int race,int horse)=>Mathf.Max(1.1f,Mathf.Floor(Games.back/ChanceOf(race,horse)*10)/10);
        public (string name,HorseLine line) RunnerOf(int race,int horse)
        {
            int n=HorseRules.names.Length, from=(int)(Mix(race,7)%(uint)n);
            // Steps that have no common part with the length never meet the same name twice.
            return (HorseRules.names[(from+horse*5)%n],Horses.lines[(int)((Mix(race,9)+(uint)horse*2)%9u)]);
        }
        public float RunOf(int race,int horse,int winner,float share)
        {
            float needs=horse==winner?.90f:.925f+.075f*Lot48(race,horse+90), s=Mathf.Clamp01(share/needs);
            return Mathf.Clamp01(s+.05f*Mathf.Sin(Mathf.PI*s)*Mathf.Sin(6.28f*(s*(1+Lot48(race,horse+20))+Lot48(race,horse+30))));
        }
        void TrackTick()
        {
            var t=firmLand.track; int now=RaceNow;
            if(Running && t.race!=now) DrawWinner(now);
            foreach(int race in t.bets.Where(b=>b.race<now).Select(b=>b.race).Distinct().ToArray())
            {
                // The time was hurried past the race, then it is run in the head.
                if(t.race!=race) DrawWinner(race);
                var (name,_)=RunnerOf(race,t.winner);
                foreach(var b in t.bets.Where(b=>b.race==race))
                {
                    bool won=b.horse==t.winner; int pays=won?Mathf.FloorToInt(b.coins*OddsOf(race,b.horse)):0;
                    HorsePay(b.who,pays);
                    if(Fighters.Find(f=>f.Key==b.who && !f.Gone) is {} f) { Lost(f,-pays); Say(f,won?$"Іподром: {name} перший! Ваш виграш {pays} монет":$"Іподром: перший {name}. Ставка {b.coins} програла"); }
                }
                t.bets=t.bets.Where(b=>b.race!=race).ToArray(); FolkRevision++; SaveSoon();
            }
            if(t.race>=0 && t.race<now && RunnerOf(t.race,t.winner).name is {} last && t.last!=last) { t.last=last; FolkRevision++; }
        }
        void DrawWinner(int race)
        {
            var t=firmLand.track; float at=(float)luck(); int w=0;
            while(w<GameRules.horses-1 && (at-=ChanceOf(race,w))>=0) w++;
            t.race=race; t.winner=w; FolkRevision++;
            foreach(var b in t.bets) if(b.race==race && Fighters.Find(f=>f.Key==b.who && !f.Gone) is {} f) Say(f,"Іподром: коні пішли! Дивіться забіг на станції");
        }

        // ------------------------------------------------------------ the purse of one evening
        LuckData LuckOf(Fighter f) { var l=f.Stable.luck; if(l.day!=FolkDays) { l.day=FolkDays; l.lost=0; } return l; }
        void Lost(Fighter f,int coins)=>LuckOf(f).lost+=coins;
        string Stake(Fighter f,int coins,int most,bool house)
        {
            if(coins<1 || coins>most) return $"Ставка від 1 до {most} монет";
            if(house && LuckOf(f).lost+coins>Games.limit) return $"Сьогодні досить: за день можна програти закладу не більше {Games.limit} монет";
            return f.Bag.Take(Item.Coin,coins)?null:$"Потрібно монет: {coins}";
        }
        // The owner of a tavern lives of every stake at his tables.
        void Rake(string place,int stake,float part)
        {
            int cut=Mathf.RoundToInt(stake*part);
            if(cut<=0 || NeighbourNamed(place) is not {} n || !n) return;
            if(FirmOf(n) is {} p && StateOf(p) is {who:not ""} d) Earn(p,d,cut); else Collect(StateOf(HomeOf(n)?.Rule.side ?? Side.Host),cut);
        }

        // ------------------------------------------------------------ what one may do
        public bool Gamble(string sender,GameAct what,Neighbour at,int n=0)
        {
            if(!Active || sender!=Owner || Helpless || !at) return false;
            if(Visiting) { if(!Link.Current) return false; Link.Current.AskGame((byte)what,at.called,n); return true; }
            var word=ServeGame(Hero,(byte)what,at.called,n,out bool ok);
            if(word!=null) Report(word);
            return ok;
        }
        internal string ServeGame(Fighter f,byte act,string place,int n,out bool ok)
        {
            ok=false;
            if(f.Helpless || act>(byte)GameAct.Bet || string.IsNullOrEmpty(place)) return null;
            var keeper=NeighbourNamed(place); var what=(GameAct)act;
            if(!keeper || Vector3.Distance(f.Place,keeper.transform.position)>Folk.reach+4) return "Підійдіть до столу";
            if(what==GameAct.Bet?FirmOf(keeper) is not {station:true}:!Gambles(keeper)) return null;
            var word=Play(out ok);
            if(ok) SaveSoon();
            return word;

            string Play(out bool done)
            {
                done=false; var l=LuckOf(f); string no;
                bool busy=hands.ContainsKey(f.Key);
                if(busy && what is not (GameAct.Hit or GameAct.Stand or GameAct.Bet)) return "Спершу дограйте цю роздачу";
                switch(what)
                {
                    case GameAct.Dice:
                    {
                        if((no=Stake(f,n,Games.house,true))!=null) return no;
                        int[] a={Throw(),Throw()}, b={Throw(),Throw()}; int x=a[0]+a[1], y=b[0]+b[1];
                        int pays=x>y?n+Mathf.FloorToInt(n*Games.dice):x==y?n:0;
                        HorsePay(f.Key,pays); Lost(f,n-pays); Rake(place,n,Games.owner);
                        Thrown(f,keeper.called,n,a,b,x>y?$"{x} проти {y}. Ви виграли {pays-n} монет":x==y?$"{x} і {y}. Нічия, ставка ваша":$"{x} проти {y}. Програли {n} монет");
                        done=true; return null;
                    }
                    case GameAct.Deal:
                    {
                        if((no=Stake(f,n,Games.house,true))!=null) return no;
                        var h=new Hand{key=f.Key,name=f.Name,place=place,stake=n,deck=Deck(),end=Time.time+Games.think};
                        hands[f.Key]=h; settled.Remove(f.Key);
                        for(int i=0;i<2;i++) { Draw(h.deck,h.mine); Draw(h.deck,h.theirs); }
                        Rake(place,n,Games.owner);
                        l.last="";
                        if(GameRules.Count(h.mine)>=21) End(h); else Lay(f,h,false);
                        done=true; return null;
                    }
                    case GameAct.Hit: case GameAct.Stand:
                    {
                        if(!busy) return null;
                        var h=hands[f.Key];
                        if(h.stood) return "Чекаємо на суперника";
                        h.end=Time.time+Games.think;
                        if(what==GameAct.Hit) Draw(h.deck,h.mine);
                        if(what==GameAct.Stand || GameRules.Count(h.mine)>=21) h.stood=true;
                        if(h.stood && (h.other==null || h.other.stood)) End(h); else Lay(f,h,false);
                        done=true; return null;
                    }
                    case GameAct.Call:
                    {
                        int game=n/100000, stake=n%100000;
                        if(game is not (0 or 1)) return null;
                        if(firmLand.calls.Any(c=>c.who==f.Key)) return "Ваш виклик уже на столі";
                        if((no=Stake(f,stake,Games.duel,false))!=null) return no;
                        firmLand.calls=firmLand.calls.Append(new GameCall{id=firmLand.calls.Length==0?1:firmLand.calls.Max(c=>c.id)+1,game=game,stake=stake,place=place,who=f.Key,name=f.Name}).ToArray();
                        foreach(var o in Fighters) if(o!=f && !o.Gone && Vector3.Distance(o.Place,f.Place)<30) Say(o,$"{f.Name} кличе зіграти в {(game==0?"кості":"двадцять одне")} на {stake} монет");
                        FolkRevision++; done=true; return $"{stake} монет на столі. Відійдете — ставка повернеться";
                    }
                    case GameAct.Cancel:
                    {
                        if(!TakeBack(f.Key)) return null;
                        done=true; return "Ставку повернуто";
                    }
                    case GameAct.Answer:
                    {
                        var c=Array.Find(firmLand.calls,x=>x.id==n && x.place==place);
                        if(c==null) return "Цей виклик уже прийняли";
                        if(c.who==f.Key) return null;
                        var o=Fighters.Find(x=>x.Key==c.who && !x.Gone);
                        if(o==null || hands.ContainsKey(o.Key)) return "Суперника немає за столом";
                        if((no=Stake(f,c.stake,Games.duel,false))!=null) return no;
                        TakeBack(f.Key); firmLand.calls=firmLand.calls.Where(x=>x!=c).ToArray(); FolkRevision++;
                        int bank=c.stake*2, cut=Mathf.RoundToInt(bank*Games.cut);
                        if(c.game==0)
                        {
                            int[] a,b; do { a=new[]{Throw(),Throw()}; b=new[]{Throw(),Throw()}; } while(a[0]+a[1]==b[0]+b[1]);
                            bool first=a[0]+a[1]>b[0]+b[1]; Rake(place,bank,Games.cut);
                            HorsePay(first?o.Key:f.Key,bank-cut);
                            string W(int m,int t)=>m>t?$"{m} проти {t}. Ви забрали банк: {bank-cut} монет":$"{m} проти {t}. Банк забрав суперник";
                            Thrown(o,f.Name,c.stake,a,b,W(a[0]+a[1],b[0]+b[1])); Thrown(f,o.Name,c.stake,b,a,W(b[0]+b[1],a[0]+a[1]));
                            Say(o,$"{f.Name} приймає виклик: {W(a[0]+a[1],b[0]+b[1])}");
                            done=true; return null;
                        }
                        var deck=Deck();
                        Hand one=new(){key=o.Key,name=o.Name,place=place,stake=c.stake,deck=deck,end=Time.time+Games.think}, two=new(){key=f.Key,name=f.Name,place=place,stake=c.stake,deck=deck,end=Time.time+Games.think};
                        one.other=two; two.other=one;
                        foreach(var h in new[]{one,two}) { hands[h.key]=h; settled.Remove(h.key); Draw(deck,h.mine); Draw(deck,h.mine); h.stood=GameRules.Count(h.mine)>=21; }
                        if(one.stood && two.stood) End(one); else { Lay(o,one,false); Lay(f,two,false); }
                        Say(o,$"{f.Name} сідає за стіл. Ваш хід");
                        done=true; return null;
                    }
                    case GameAct.Bet:
                    {
                        int horse=n/100000, stake=n%100000, race=RaceNow;
                        if((uint)horse>=GameRules.horses) return null;
                        if(Running) return "Коні вже біжать. Ставки на наступний забіг за хвилину";
                        if(firmLand.track.bets.Count(b=>b.who==f.Key && b.race==race)>=3) return "На один забіг не більше трьох ставок";
                        if((no=Stake(f,stake,Games.bet,true))!=null) return no;
                        // It counts as lost until the horse comes in.
                        Lost(f,stake);
                        firmLand.track.bets=firmLand.track.bets.Append(new HorseBet{race=race,horse=horse,coins=stake,who=f.Key}).ToArray();
                        FolkRevision++; done=true; return $"{stake} монет на коня {RunnerOf(race,horse).name}. Виграш {Mathf.FloorToInt(stake*OddsOf(race,horse))}";
                    }
                }
                return null;
            }
        }
        int Throw()=>1+Math.Min(5,(int)(luck()*6));
        List<int> Deck()
        {
            var d=Enumerable.Range(0,36).ToList();
            for(int i=35;i>0;i--) { int j=Math.Min(i,(int)(luck()*(i+1))); (d[i],d[j])=(d[j],d[i]); }
            return d;
        }
        static void Draw(List<int> deck,List<int> to) { if(deck.Count==0) return; to.Add(deck[^1]); deck.RemoveAt(deck.Count-1); }
        void Thrown(Fighter f,string rival,int stake,int[] mine,int[] theirs,string last)
        {
            var l=LuckOf(f); l.game=3; l.stake=stake; l.rival=rival; l.mine=mine; l.theirs=theirs; l.last=last; l.serial++;
        }
        // Of the other hand only what may be seen goes out: one card of the house, only the number of cards of a player.
        void Lay(Fighter f,Hand h,bool open,string last="")
        {
            if(f==null) return;
            var l=LuckOf(f);
            l.game=open?0:h.other!=null?2:1; l.stake=h.stake; l.stood=h.stood; l.rival=h.other?.name ?? h.place; l.last=last;
            l.mine=h.mine.ToArray(); l.theirs=open?(h.other?.mine ?? h.theirs).ToArray():h.other!=null?Array.Empty<int>():new[]{h.theirs[0]};
        }
        void End(Hand h)
        {
            var f=Fighters.Find(x=>x.Key==h.key && !x.Gone);
            int a=GameRules.Count(h.mine);
            if(h.other==null)
            {
                if(a<=21 && !GameRules.Aces(h.mine)) while(GameRules.Count(h.theirs)<17) Draw(h.deck,h.theirs);
                int b=GameRules.Count(h.theirs); bool win=a<=21 && (b>21 || a>b), even=a<=21 && a==b;
                int pays=win?h.stake+Mathf.FloorToInt(h.stake*(GameRules.Aces(h.mine)?Games.aces:1)):even?h.stake:0;
                Close(h,f,pays,a>21?$"Перебір: {a}. Програли {h.stake} монет":win?$"{a} проти {b}. Ви виграли {pays-h.stake} монет":even?$"По {a}. Ставка ваша":$"{a} проти {b}. Програли {h.stake} монет");
                if(f!=null) Lost(f,h.stake-pays);
                return;
            }
            var o=h.other; int c=GameRules.Count(o.mine), bank=h.stake*2, cut=Mathf.RoundToInt(bank*Games.cut);
            int x=a>21?-1:a, y=c>21?-1:c;
            var g=Fighters.Find(z=>z.Key==o.key && !z.Gone);
            if(x!=y) Rake(h.place,bank,Games.cut);
            string Tell(int m,int t,int mp,int tp)=>mp==tp?$"{m} і {t}. Нічия, ставки назад":mp>tp?$"{m} проти {t}. Банк ваш: {bank-cut} монет":$"{m} проти {t}. Банк забрав суперник";
            Close(h,f,x==y?h.stake:x>y?bank-cut:0,Tell(a,c,x,y)); Close(o,g,x==y?h.stake:y>x?bank-cut:0,Tell(c,a,y,x));
        }
        void Close(Hand h,Fighter f,int pays,string word)
        {
            hands.Remove(h.key); HorsePay(h.key,pays);
            if(f==null) settled.Add(h.key); else { Lay(f,h,true,word); Say(f,word); }
        }
        bool TakeBack(string who)
        {
            var c=Array.Find(firmLand.calls,x=>x.who==who); if(c==null) return false;
            firmLand.calls=firmLand.calls.Where(x=>x!=c).ToArray(); HorsePay(who,c.stake); FolkRevision++; return true;
        }

        void GameTick()
        {
            if(Time.time<gameLook) return;
            gameLook=Time.time+.5f;
            TrackTick();
            foreach(var h in hands.Values.ToArray())
            {
                if(!hands.ContainsKey(h.key) || h.stood || Time.time<h.end) continue;
                h.stood=true;
                if(h.other==null || h.other.stood) End(h);
            }
            foreach(var c in firmLand.calls)
            {
                var f=Fighters.Find(x=>x.Key==c.who && !x.Gone); var at=NeighbourNamed(c.place);
                if(f!=null && !f.Helpless && at && Vector3.Distance(f.Place,at.transform.position)<14) continue;
                TakeBack(c.who); if(f!=null) Say(f,"Ви відійшли від столу, ставку повернуто"); break;
            }
            foreach(var f in Fighters)
            {
                if(f.Gone || !f.Stable.luck.Plays || hands.ContainsKey(f.Key)) continue;
                // The world was closed in the middle of a hand.
                var l=f.Stable.luck; if(!settled.Remove(f.Key)) HorsePay(f.Key,l.stake);
                l.game=0; l.mine=l.theirs=Array.Empty<int>(); l.last="";
            }
        }
        // Coins that lay on a table when the world was closed go home.
        void RestoreGames()
        {
            firmLand.track??=new TrackData();
            firmLand.track.last??=""; firmLand.track.winner=Mathf.Clamp(firmLand.track.winner,0,GameRules.horses-1);
            firmLand.track.bets=Array.FindAll(firmLand.track.bets ?? Array.Empty<HorseBet>(),b=>b?.who!=null && b.coins>0 && (uint)b.horse<GameRules.horses);
            firmLand.calls=Array.FindAll(firmLand.calls ?? Array.Empty<GameCall>(),c=>c?.who!=null && c.name!=null && c.place!=null && c.stake>0);
            if(Visiting) return;
            hands.Clear(); settled.Clear();
            foreach(var c in firmLand.calls)
            {
                var due=Array.Find(firmLand.dues,x=>x.who==c.who);
                if(due==null) firmLand.dues=firmLand.dues.Append(due=new DueData{who=c.who}).ToArray();
                due.coins+=c.stake;
            }
            firmLand.calls=Array.Empty<GameCall>();
        }
    }
}
