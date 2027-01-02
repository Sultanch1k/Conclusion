using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    // CHECK COPY ONLY. A player without hands: it begins a new world with nothing and lives in it by the same orders a man has.
    // It never gives itself a thing. What it cannot do is written down with the words the game said.
    //   Conclusion.exe -batchmode -nographics -career farmer|builder|trader|courier|hunter|warrior|scholar|envoy|gambler|novice [-land 0..4] [-hours 3] [-rush 5] -saves folder -logFile file
    public sealed partial class Career50 : MonoBehaviour
    {
        static string Word(string k)=>Link.Told(k);
        static float Num(string k,float other)=>float.TryParse(Word(k),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out var v)?v:other;
        const string Me=HamletServer.Owner;
        // On a server he is a guest like anybody: he asks, and the answer comes a little later.
        bool Far=>host && host.Visiting;
        StableData S=>host.Hero.Stable;
        IEnumerator Heed(float real=.7f) { if(!Far) yield break; if(Link.Current && host.Company.Count>16) real+=.8f; for(float end=Time.unscaledTime+real;Time.unscaledTime<end;) { host.MoveIntent(Me,Vector3.zero,false); yield return null; } }
        string Touch(Transform t) { if(!Far) return host.Interact(Me,t); if(t && Link.Current) { Link.Current.AskUse(host.Ticket(t)); host.SeeDig(t); } return null; }
        void Quit() { if(Far && host.Work) Touch(host.Work.transform); host.StopWork(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Before() { if(Word("-career")!=null) { Sight.Off=true; HamletServer.Asks=true; SaveFiles.Automatic=true; } }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin()
        {
            if(Word("-career")==null) return;
            Application.targetFrameRate=60; QualitySettings.vSyncCount=0; Application.runInBackground=true; AudioListener.pause=true;
            Application.SetStackTraceLogType(LogType.Log,StackTraceLogType.None);
            DontDestroyOnLoad(new GameObject("Career",typeof(Career50)));
        }

        HamletServer host;
        string role; float rush, began=-1, hours; bool slow, over;
        readonly Dictionary<string,int> said=new();
        readonly HashSet<string> firsts=new();
        string lastNotice; float noticeAt;
        int falls, stuck, earned, lastCoins=-1; bool down;
        readonly Dictionary<string,int> income=new(); string doing="start";
        System.Random dice;

        float Minute=>began<0?0:(Time.time-began)/60;
        int Coins=>host.Bag[Item.Coin];
        void Tell(string text)=>Debug.Log($"CAREER {role} m{Minute:0.0} d{host.Days+1} {(int)host.Hour:00}h c{Coins} | {text}");
        void First(string key,string text) { if(firsts.Add(key)) Tell("FIRST "+text); }

        IEnumerator Start()
        {
            role=Word("-career"); rush=Num("-rush",5); hours=Num("-hours",3); dice=new System.Random(role.GetHashCode());
            bool guest=Word("-join")!=null; Application.targetFrameRate=guest?40:60;
            if(guest)
            {
                Time.timeScale=1; while(!(FindAnyObjectByType<HamletServer>() is {} h && h.Visiting && h.Company!=null)) yield return null;
                yield return new WaitForSecondsRealtime(4);
            }
            yield return Find();
            // Nobody looks at this screen: pictures and sounds only take memory.
            if(guest && Application.isBatchMode && !Application.isEditor)
            {
                int gone=0; foreach(var x in Resources.FindObjectsOfTypeAll<Texture2D>()) if(x.width*x.height>=128*128) { DestroyImmediate(x,true); gone++; }
                foreach(var x in Resources.FindObjectsOfTypeAll<AudioClip>()) { DestroyImmediate(x,true); gone++; }
                System.GC.Collect(); Tell($"without {gone} pictures and sounds, memory {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()>>20} of {UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong()>>20} MB");
            }
            if(!guest && host.Choosing)
            {
                var side=(Side)(int)Num("-land",0);
                int lot=Array.FindIndex(host.land.lots,l=>l.side==side);
                Debug.Log($"CAREER {role} begins in {side} lot {lot}: {host.Begin(Me,side,lot)}");
                yield return null; yield return null;
                host=null; yield return Find();
            }
            began=Time.time; Time.timeScale=rush;
            Tell($"at {Here} home {host.Abode} side {host.MySide} chest {Inside(host.Store)} bag {Inside(host.Bag)}");
            StartCoroutine(Guarded(Life()));
        }
        IEnumerator Find()
        {
            while(!host || !(host.Ready || host.Visiting)) { host=FindAnyObjectByType<HamletServer>(); yield return null; }
            yield return null;
            if(host.player.TryGetComponent<PlayerView>(out var v)) v.enabled=false;
            foreach(var h in FindObjectsByType<GameHud>(FindObjectsSortMode.None)) h.gameObject.SetActive(false);
            foreach(var h in FindObjectsByType<Settlement48>(FindObjectsSortMode.None)) h.enabled=false;
            foreach(var c in Camera.allCameras) c.enabled=false;
        }
        // One broken idea must not end the whole life.
        IEnumerator Guarded(IEnumerator what)
        {
            var stack=new Stack<IEnumerator>(); stack.Push(what);
            while(stack.Count>0)
            {
                bool more; var top=stack.Peek();
                try { more=top.MoveNext(); } catch(Exception e) { Debug.LogException(e); Tell("BROKEN "+e.Message); stack.Pop(); continue; }
                if(!more) { stack.Pop(); continue; }
                if(top.Current is IEnumerator inner) stack.Push(inner); else yield return top.Current;
            }
        }
        static string Inside(Stock s)=>string.Join(" ",Enumerable.Range(0,(int)Item.Count).Where(i=>s[(Item)i]>0).Select(i=>(Item)i+":"+s[(Item)i]));

        float cut;
        void Update()
        {
            // The server has closed: nobody plays on alone.
            if(joined && !over && !(host && host.Visiting)) { cut+=Time.unscaledDeltaTime; if(cut>12) { Debug.Log($"CAREER {role} CUT OFF {Link.News}"); Time.timeScale=1; over=true; Application.Quit(); } return; } cut=0;
            if(!host || began<0 || over) return; if(Far) joined=true;
            if(Far) { Time.timeScale=rush; Meetings(); } else Time.timeScale=slow?1:Foe(14)?Mathf.Min(2,rush):rush;
            if(host.Notice!=lastNotice || host.NoticeUntil>noticeAt+.5f)
            {
                lastNotice=host.Notice; noticeAt=host.NoticeUntil;
                if(!string.IsNullOrEmpty(lastNotice)) { said.TryGetValue(lastNotice,out int n); said[lastNotice]=n+1; if(n==0) Tell("says: "+lastNotice); }
            }
            if(lastCoins>=0 && Coins>lastCoins) { income.TryGetValue(doing,out int g); income[doing]=g+Coins-lastCoins; earned+=Coins-lastCoins; }
            lastCoins=Coins;
            foreach(int c in new[]{100,300,1000,3000,6000}) if(Coins>=c) First("c"+c,$"{c} coins in the purse, earned {earned}");
            if(host.Helpless!=down) { down=host.Helpless; if(down) { falls++; Tell($"FALL {falls} at {Here} while {doing}"); } else { calm56=host.Market56?Time.time+40:0; Tell("up again"); } }
            if(host.MyRank is {} rank) First("rank"+rank.id,"office "+rank.name);
            if(host.Holdings>0) First("hold"+host.Holdings,$"holdings {host.Holdings}");
            if(host.MyPath.step>0) First("path"+host.MyPath.step,"step of the path "+(host.NextStep?.text ?? "all"));
            if(S.lesson>0) First("ride"+S.lesson,"riding lesson "+S.lesson);
            if(host.MyStage>0) First("stage"+host.MyStage,"homestead "+host.Stages[host.MyStage-1].name);
            foreach(var p in host.Firms.places) if(host.Mine(host.StateOf(p))) First("firm"+p.id,"business "+p.name);
            for(int c=0;c<6;c++) if(host.Passed((Course)c)) First("course"+c,"certificate "+(Course)c);
            for(int s=0;s<host.Hero.Skills.xp.Length;s++) { int l=host.Level(host.Hero,(Skill)s); if(l>0) First($"skill{s}-{l}",$"skill {(Skill)s} {l}"); }
            for(int r=20;r<=100;r+=20) if(host.Reputation>=r) First("rep"+r,"reputation "+r);
            if(Minute>=hours*60) End();
        }
        void End()
        {
            over=true;
            Tell($"END earned {earned} falls {falls} stuck {stuck} reputation {host.Reputation:0} quests {host.CareerDone} holdings {host.Holdings} letters {S.runs} races {S.races} rungs {host.RungCount} path {host.MyPath.step} kills {kills} game {taken} reaped {reaped} caught {caught} satiety {host.Hero.Satiety:0} bag {Inside(host.Bag)} chest {Inside(host.Store)}");
            Tell("INCOME "+string.Join("; ",income.OrderByDescending(x=>x.Value).Select(x=>x.Key+" "+x.Value)));
            Tell("MET "+string.Join("; ",met.OrderByDescending(x=>x.Value).Select(x=>$"{x.Key} {x.Value/60:0.0} min")));
            Tell($"DEALS orders filled {filled} posted {asked52}, sold {sold} bought {bought}, helped {helped}, met {met.Count}");
            Tell("REGARD "+string.Join(" ",host.Ties.Regards.Where(r=>r.Value.opinion>21).Select(r=>$"{r.Key}:{r.Value.opinion:0}")));
            foreach(var s in said.OrderByDescending(x=>x.Value).Take(25)) Debug.Log($"SAID {role} x{s.Value} {s.Key}");
            Time.timeScale=1; Application.Quit();
        }

        // ------------------------------------------------------------ the body
        Vector3 Here=>host.player.transform.position;
        static float Flat(Vector3 a,Vector3 b) { a-=b; a.y=0; return a.magnitude; }
        Prey Foe(float reach)
        {
            Prey best=null;
            foreach(var p in host.wild)
            {
                if(!p || !p.Alive || !p.gameObject.activeSelf || p.deer || p is Carter || !host.CareerFoe(p)) continue;
                if(p is not (Bandit or Trooper) && !p.wolf && !p.bear) continue;
                float d=Vector3.Distance(p.transform.position,Here);
                if(d<reach) { reach=d; best=p; }
            }
            return best;
        }
        bool ok, joined;
        IEnumerator Wait(float s) { for(float end=Time.time+s;Time.time<end;) { if(Asked) { yield return Reply(); end+=5; } host.MoveIntent(Me,Vector3.zero,false); yield return null; } }

        // ------------------------------------------------------------ other players
        readonly Dictionary<string,float> met=new(); float metAt; int sold, bought, helped; bool dealing; readonly Dictionary<string,float> traded=new();
        void Meetings()
        {
            if(Time.time<metAt) return; float dt=3; metAt=Time.time+dt;
            foreach(var c in host.Company) if(c.who && Flat(c.who.position,Here)<15) { if(!met.ContainsKey(c.name)) { met[c.name]=0; Tell($"MEETS {c.name} at {Here} while {doing}"); } met[c.name]+=dt; }
        }
        bool Asked=>Far && !dealing && host.Dealing.revision>0;
        static readonly Item[] fare={Item.Food,Item.FriedFish,Item.Soup,Item.Borscht};
        // How many of them he would take from another player, and for how much each.
        int Wants(Item i,out float pay)
        {
            pay=host.Worth(i)*.9f; if(host.Worth(i)<=0) return 0;
            if(fare.Contains(i)) { if(role=="trader") return 20; return Mathf.Max(0,(role=="warrior" || role=="rival"?14:8)-host.Bag[Item.Food]-host.Bag[i]); }
            if(i is Item.Bandage) return role is "warrior" or "rival" or "hunter"?Mathf.Max(0,4-host.Bag[i]):0;
            if(i is Item.Sabre or Item.Armour) return role is "warrior" or "rival" && host.Bag[i]==0?1:0;
            if(i is Item.Arrow) return role is "hunter" or "warrior"?Mathf.Max(0,30-host.Bag[i]):0;
            if(i is Item.Pick) return role is "digger" or "smith" or "builder" && host.Bag[i]==0?1:0;
            if(i is Item.Board or Item.Nails or Item.Brick && role is "builder" or "keeper" or "chief") return 15;
            if(i is Item.Ore or Item.Coal or Item.Ingot && role=="smith") return 12;
            pay=host.Worth(i)*.7f; return role is "trader" or "keeper"?20:0;
        }
        IEnumerator Reply()
        {
            dealing=true; var d=host.Dealing; var who=host.Company.Find(c=>c.name==d.with).who; int had=Coins; var before=Inside(host.Bag);
            if(who)
            {
                host.DealWith(Me,who); yield return Heed();
                for(float end=Time.unscaledTime+7;host.Dealing.revision>0 && host.Dealing.get.Length==0 && Time.unscaledTime<end;) yield return Heed(.3f);
                float worth=0; bool all=true;
                foreach(var g in host.Dealing.get) { var i=Enum.TryParse<Item>(g.item,out var x)?x:Item.Count; if(i==Item.Count) continue; int n=Wants(i,out float pay); int m=(int)g.n; if(n<m/2) all=false; worth+=Mathf.Min(m,n)*pay; }
                int price=Mathf.FloorToInt(worth);
                if(!all || price<1 || price>Coins-5) { host.DealQuit(Me); yield return Heed(); }
                else
                {
                    host.DealOffer(Me,Item.Coin,price); yield return Heed();
                    for(float end=Time.unscaledTime+8;host.Dealing.revision>0 && Time.unscaledTime<end;) { if(!host.Dealing.mine) host.DealAgree(Me,host.Dealing.revision); yield return Heed(.5f); }
                    if(host.Dealing.revision>0) host.DealQuit(Me); yield return Heed();
                    if(Coins<had) { bought++; Tell($"BOUGHT from {d.with} for {had-Coins}: {before} -> {Inside(host.Bag)}"); }
                }
            }
            else { host.DealQuit(Me); yield return Heed(); }
            dealing=false;
        }
        int Spare(Item i)=>i is Item.Coin or Item.Horse or Item.Axe or Item.Bow or Item.Rod or Item.Seeds?0:i==Item.Food?host.Bag[i]-8:i==Item.Arrow?host.Bag[i]-30:i is Item.Sabre or Item.Armour or Item.Pick or Item.Saw or Item.SteelAxe or Item.SteelPick?host.Bag[i]-(role is "smith" or "trader"?0:1):i==Item.Bandage?host.Bag[i]-3:host.Bag[i];
        // Offers what he has too much of to whoever stands near.
        IEnumerator Peddle()
        {
            if(!Far || dealing || Asked) yield break;
            var what=Enumerable.Range(0,(int)Item.Count).Select(i=>(Item)i).Where(i=>Spare(i)>0 && host.Worth(i)>0).OrderByDescending(i=>Spare(i)*host.Worth(i)).Take(2).ToArray(); if(what.Length==0) yield break;
            foreach(var c in host.Company.Where(c=>c.who && Flat(c.who.position,Here)<14 && !host.IsFallen(c.who) && (!traded.TryGetValue(c.name,out var t) || Time.time>t)).OrderBy(c=>Flat(c.who.position,Here)).Take(2).ToArray())
            {
                traded[c.name]=Time.time+500; dealing=true;
                yield return Go(c.who.position,2.2f,false); if(!ok || !c.who || Flat(c.who.position,Here)>3.2f) { dealing=false; continue; }
                host.DealWith(Me,c.who); yield return Heed();
                foreach(var i in what)
                {
                    if(host.Dealing.revision==0) break; int n=Mathf.Min(Spare(i),12), had=Coins; if(n<=0) continue;
                    foreach(var o in what) if(o!=i) host.DealOffer(Me,o,0);
                    host.DealOffer(Me,i,n); yield return Heed();
                    for(float end=Time.unscaledTime+9;host.Dealing.revision>0 && Time.unscaledTime<end;) { int gives=host.Dealing.get.Where(g=>g.item=="Coin").Sum(g=>(int)g.n); if(gives>=n*host.Worth(i)*.3f) { if(!host.Dealing.mine) host.DealAgree(Me,host.Dealing.revision); } yield return Heed(.5f); }
                    if(Coins>had) { sold++; Tell($"SOLD to {c.name} {i} {n} for {Coins-had}"); }
                }
                if(host.Dealing.revision>0) host.DealQuit(Me); yield return Heed(); dealing=false;
            }
        }
        // Whoever lies beside the road is helped up.
        Transform Fallen()=>Far?host.Company.Where(c=>c.who && Flat(c.who.position,Here)<18 && host.IsFallen(c.who)).Select(c=>c.who).FirstOrDefault():null;
        float aid;
        IEnumerator Help(Transform t)
        {
            aid=Time.time+90; dealing=true; string name=host.Company.Find(c=>c.who==t).name; yield return Go(t.position,1.4f,false);
            if(ok && t && host.IsFallen(t)) { yield return Face(t); if(host.Nearby()==t) { Touch(t); for(float end=Time.time+25;t && host.IsFallen(t) && Time.time<end && !host.Helpless;) { host.MoveIntent(Me,Vector3.zero,false); yield return null; } if(t && !host.IsFallen(t)) { helped++; Tell("HELPED UP "+name); } } }
            dealing=false;
        }
        // What other players have on their shelves.
        IEnumerator Shelves()
        {
            if(!Far) yield break;
            foreach(var v in host.Venues.Where(v=>v.At && v.Lot!=host.Abode && v.Kind==SiteKind.Shop && v.Data.shelves.Any(w=>w.has>0)).ToArray()) foreach(var w in v.Data.shelves.Where(w=>w.has>0).ToArray())
            {
                int n=Mathf.Min(w.has,Wants(w.What,out float pay),5); if(n<=0 || w.price>pay*1.6f || n*w.price>Coins-10) continue;
                doing="shopping"; yield return Go(v.At.Closest(Here),1.6f); if(!ok) break; int had=host.Bag[w.What];
                host.Counter(Me,v,Ledger.Buy,w.What,n,w.price); yield return Heed();
                Tell(host.Bag[w.What]>had?$"BOUGHT at the shop of {host.OwnerOf(v.Lot)}: {w.What} {n} at {w.price}":"shop would not sell: "+host.Notice); if(host.Bag[w.What]>had) bought++;
            }
        }
        // ------------------------------------------------------------ a place to live
        IEnumerator Settle()
        {
            doing="settling";
            for(int k=0;k<12 && host.Abode<0;k++)
            {
                int lot=Enumerable.Range(0,host.land.lots.Length).Where(i=>host.Allows(host.MySide,i) && !host.Taken(i)).OrderBy(i=>Flat(new Vector3(host.land.lots[i].gate.x,0,host.land.lots[i].gate.y),Here)).Skip(k).FirstOrDefault();
                var l=host.land.lots[lot]; var at=host.land.Rest(new Vector3(l.gate.x+l.inward.x*4,0,l.gate.y+l.inward.y*4));
                yield return Go(at,1.5f); if(!ok) continue;
                yield return Wait(1); if(host.Offered<0) { Tell($"lot {lot} {l.name} is not offered"); continue; }
                host.Settle(Me); yield return Heed(3);
            }
            Tell(host.Abode>=0?$"SETTLED on lot {host.Abode} {host.land.At(host.Abode).name}, family {host.Household.Length}":"NO HOME");
        }
        IEnumerator Care()
        {
            if(host.Helpless) { while(host.Helpless) yield return null; yield return Wait(1); yield return Flee(); yield return Regain(); }
            for(int i=0;i<4 && (host.Hero.Satiety<45 || host.Hero.Health<55);i++)
            {
                var dish=Meals.Best(host.Bag,host.Hero.Satiety);
                if(host.Hero.Health<55 && host.Bag[Item.Bandage]>0) dish=Item.Bandage;
                if(dish==Item.Count || host.Bag[dish]==0 || !host.Consume(Me,dish)) break;
                yield return Heed(); yield return Wait(1);
            }
            if(!eats && host.Hero.Satiety<40 && Meals.Best(host.Bag,host.Hero.Satiety)==Item.Count && host.Abode>=0 && host.Store[Item.Food]>2 && Foe(30)==null) { eats=true; string was=doing; yield return Fetch(Item.Food,8); eats=false; doing=was; if(host.Bag[Item.Food]>0) { host.Consume(Me,Item.Food); yield return Heed(); } }
            if(Time.time>aid && !dealing && Foe(20)==null && Fallen() is {} poor) yield return Help(poor);
            if(Asked) yield return Reply();
            if(host.Hero.Satiety<25) First("hungry","hungry, satiety below 25 and nothing to eat");
        }
        // Whoever has been lifted where he fell first gets away from there.
        IEnumerator Flee()
        {
            var home=host.sites.Where(x=>x && x.kind==SiteKind.Pantry && x.Lot==host.Abode).OrderBy(x=>Flat(x.access.position,Here)).FirstOrDefault();
            if(!home || Foe(70)==null) yield break;
            yield return Go(home.access.position,60,true,()=>Foe(90)==null,false);
        }
        // Nobody goes back to a fight with a fresh wound.
        IEnumerator Mend()
        {
            for(float end=Time.time+240;host.Hero.Health<85 && Time.time<end && !host.Helpless;)
            {
                if(host.Bag[Item.Bandage]>0 && host.Hero.Health<55) host.Consume(Me,Item.Bandage);
                else if(host.Hero.Satiety<70) { var dish=Meals.Best(host.Bag,host.Hero.Satiety); if(dish!=Item.Count && host.Bag[dish]>0) host.Consume(Me,dish); }
                yield return Wait(4);
            }
        }
        bool regains, eats; int taken;
        // What he lost where he fell.
        IEnumerator Regain()
        {
            if(regains) yield break;
            var b=host.Packs.Where(x=>x && !x.Free && host.Mine(x)).OrderBy(x=>Flat(x.transform.position,Here)).FirstOrDefault(); if(!b) yield break;
            regains=true; var at=b.transform.position; float t=Time.time;
            yield return Mend();
            yield return Go(at,1.2f,true,null,false);
            if(ok && host.Nearby()==b.transform) { Touch(b.transform); yield return Heed(); Tell($"took his things back in {(Time.time-t)/60:0.0} min"); yield return Flee(); } else First("lostthings","could not get his things back");
            regains=false;
        }
        NavMeshPath path;
        bool Way(Vector3 from,Vector3 to)
        {
            path??=new NavMeshPath();
            return NavMesh.SamplePosition(from,out var a,4,NavMesh.AllAreas) && NavMesh.SamplePosition(to,out var b,5,NavMesh.AllAreas) &&
                NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete;
        }
        // Places from which the ways go on: a long way is found from one of them to the next, as a man goes from sign to sign.
        Vector3[] marks; float[,] legs; int led, detours;
        float Length() { float n=0; for(int i=1;i<path.corners.Length;i++) n+=Vector3.Distance(path.corners[i-1],path.corners[i]); return n; }
        void Survey()
        {
            var ferry=host.GetComponent<Ferry48>(); var list=new List<Vector3>(ferry?ferry.banks:Array.Empty<Vector3>());
            foreach(var p in host.Firms.places) list.Add(host.SpotOf(p));
            foreach(var l in host.Wilds.places) list.Add(host.SpotOf(l));
            foreach(var l in host.land.lots) list.Add(host.land.Rest(new Vector3(l.gate.x,0,l.gate.y)));
            foreach(var s in new[]{host.trader,host.office}) if(s) list.Add(s.access.position);
            for(int x=-600;x<=600;x+=150) for(int z=-750;z<=750;z+=150) { var p=host.land.Rest(new Vector3(x,0,z)); if(NavMesh.SamplePosition(p,out var g,20,NavMesh.AllAreas)) list.Add(g.position); }
            marks=list.ToArray(); int n=marks.Length; legs=new float[n,n];
            for(int i=0;i<n;i++) for(int j=i+1;j<n;j++) legs[i,j]=legs[j,i]=Flat(marks[i],marks[j])<420 && Way(marks[i],marks[j])?Length():float.MaxValue;
            if(ferry) for(int i=0;i<ferry.banks.Length;i+=2) legs[i,i+1]=legs[i+1,i]=60;
        }
        // The next mark on the shortest way, or -1.
        List<int> Route(Vector3 from,Vector3 to)
        {
            if(marks==null) Survey();
            int n=marks.Length; var cost=new float[n]; var back=new int[n]; var seen=new bool[n];
            for(int i=0;i<n;i++) { back[i]=-1; cost[i]=Flat(from,marks[i])<420 && Way(from,marks[i])?Length():float.MaxValue; }
            int end=-1; float best=float.MaxValue;
            for(;;)
            {
                int k=-1; for(int i=0;i<n;i++) if(!seen[i] && cost[i]<float.MaxValue && (k<0 || cost[i]<cost[k])) k=i;
                if(k<0 || cost[k]>=best) break; seen[k]=true;
                if(Flat(marks[k],to)<420 && Way(marks[k],to) && cost[k]+Length()<best) { best=cost[k]+Length(); end=k; }
                for(int i=0;i<n;i++) if(!seen[i] && legs[k,i]<float.MaxValue && cost[k]+legs[k,i]<cost[i]) { cost[i]=cost[k]+legs[k,i]; back[i]=k; }
            }
            var list=new List<int>(); for(int k=end;k>=0;k=back[k]) list.Insert(0,k);
            return list;
        }
        IEnumerator Lead(Vector3 to,Func<Vector3,IEnumerator> with)
        {
            var list=Route(Here,to); ok=false;
            if(list.Count==0 && !Way(Here,to) && path.status==NavMeshPathStatus.PathPartial && path.corners.Length>1 && Flat(path.corners[^1],to)<Flat(Here,to)-60)
            {
                // The search gives up on a long way before the end. What it has found is a good beginning.
                yield return with(path.corners[^1]); ok=ok && Way(Here,to); if(ok) yield break;
            }
            // Out of the river bed or from behind a fence one walks straight to where the ways begin.
            if(list.Count==0 && !NavMesh.SamplePosition(Here,out _,4,NavMesh.AllAreas) && NavMesh.SamplePosition(Here,out var dry,60,NavMesh.AllAreas))
            {
                host.Equip(Me,Item.Count);
                for(float end=Time.time+50;Time.time<end && Flat(Here,dry.position)>1.5f;) { var d=dry.position-Here; d.y=0; host.MoveIntent(Me,d.normalized,false); yield return null; }
                list=Route(Here,to);
            }
            if(list.Count==0) { stuck++; Tell($"NOWAY from {Here} to {to}"); yield break; }
            var ferry=host.GetComponent<Ferry48>(); int banks=ferry?ferry.banks.Length:0;
            for(int k=0;k<list.Count;k++)
            {
                int m=list[k];
                if(k>0 && m<banks && list[k-1]==(m^1))
                {
                    int by=m^1; First("ferry"+by/2,"crosses with the ferry "+by/2);
                    host.MoveIntent(Me,Vector3.zero,false); host.Equip(Me,Item.Count); slow=true;
                    for(int t=0;t<40*Mathf.Max(1,Time.timeScale) && ferry.Busy(by);t++) yield return Wait(1);
                    if(Far) { Link.Current.AskFerry(by); yield return Heed(2.5f); } else host.Report(host.ServeFerry(host.Hero,by));
                    for(float end=Time.time+60*Mathf.Max(1,Time.timeScale);ferry.Busy(by) && Time.time<end;) yield return null;
                    slow=false; ok=true; continue;
                }
                if(k==0 && m>=banks && list.Count>1 && list[1]>=banks && Flat(Here,marks[m])<40 && Way(Here,marks[list[1]])) continue;
                // A way found in one direction is not always found in the other: then that leg is forgotten and another way is looked for.
                if(k>0 && !Way(Here,marks[m]) && Flat(Here,marks[list[k-1]])<8 && detours<12) { detours++; legs[list[k-1],m]=float.MaxValue; yield return Lead(to,with); yield break; }
                yield return with(marks[m]);
                if(!ok) yield break;
            }
            ok=true;
        }
        // A bend may be cut only where nothing stands between: otherwise he pushes against the fence he wants to go round.
        bool Turns(Vector3[] c,int i,float reach)
        {
            if(i>=c.Length-1) return false; float d=Flat(Here,c[i]); if(d<.45f) return true;
            return d<reach && NavMesh.SamplePosition(Here,out var a,1,NavMesh.AllAreas) && !NavMesh.Raycast(a.position,c[i+1],out _,NavMesh.AllAreas);
        }
        Vector3 Ground(Vector3 p) { var g=host.land.Rest(p); return Mathf.Abs(g.y-p.y)>3 && !NavMesh.SamplePosition(p,out _,1.5f,NavMesh.AllAreas)?g:p; }
        IEnumerator Go(Vector3 to,float stop=1.8f,bool ride=true,Func<bool> quit=null,bool fights=true)
        {
            ok=false; if(host.Market56) { yield return Doors56(to,stop); if(crossed) yield break; } to=Ground(to);
            yield return Care();
            // What stands by a wall or on a small patch of ground is reached from beside it.
            if(!Way(Here,to) && Flat(Here,to)<420) foreach(float far in new[]{1.5f,2.5f,4}) for(int a=0;a<360 && !ok;a+=45) { var p=to+Quaternion.Euler(0,a,0)*Vector3.forward*far; if(Mathf.Abs(host.land.Rest(p).y-to.y)<2 && Way(Here,p) && Flat(path.corners[^1],to)<far+1.5f) { to=p; ok=true; } }
            if(!ok && !Way(Here,to) && Route(Here,to).Count==0) foreach(float far in new[]{2f,3.5f,6}) for(int a=0;a<360 && !ok;a+=45)
            {
                // He himself is shut in between a wall and a fence: a step or two straight out.
                var p=host.land.Rest(Here+Quaternion.Euler(0,a,0)*Vector3.forward*far); if(!Way(p,to) && Route(p,to).Count==0) continue; ok=true; host.Equip(Me,Item.Count);
                for(float end=Time.time+6;Time.time<end && Flat(Here,p)>.5f;) { var d=p-Here; d.y=0; host.MoveIntent(Me,d.normalized,false); if(Time.time>end-4) host.JumpIntent(Me); yield return null; }
            }
            ok=false;
            if(!Way(Here,to))
            {
                if(led>5) { stuck++; Tell($"LOST in the ways at {Here} to {to}"); yield return Wait(1); yield break; }
                led++; yield return Lead(to,p=>Go(p,3,ride,quit,fights)); led--;
                if(!ok || quit!=null && quit()) yield break;
                ok=false;
            }
            float limit=Time.time+60+Flat(Here,to)/3*2, look=0, moved=Time.time, best=float.MaxValue, nearer=Time.time, onFoot=0; var was=Here; int corner=1, tries=0; Vector3[] corners=null;
            while(Flat(Here,to)>stop && !(quit!=null && quit()))
            {
                if(Asked) { yield return Reply(); moved=Time.time; limit+=40; }
                if(!dealing && Time.time>aid && quit==null && Fallen() is {} poor && Foe(25)==null) { yield return Help(poor); ok=false; look=0; moved=Time.time; limit+=40; }
                if(host.Helpless) { yield return Care(); limit=Time.time+60+Flat(Here,to)/3*2; look=0; }
                if(Time.time>limit) { stuck++; Tell($"STUCK late at {Here} going to {to}"); Still(); yield break; }
                if(fights && Time.time>calm56 && !host.Hero.Rides && Foe(9) is {} foe) { yield return Fight(foe); look=0; moved=Time.time; was=Here; limit+=20; continue; }
                float far=Flat(Here,to);
                if(ride && far>45 && Time.time>onFoot && !host.Hero.Rides && host.Bag[Item.Horse]>0 && host.HorseLacks(host.Hero)==null && !House.Around(Here)) host.Equip(Me,Item.Horse);
                if(host.Hero.Rides && far<9) host.Equip(Me,Item.Count);
                if(Time.time>look)
                {
                    look=Time.time+2;
                    if(Way(Here,to)) { corners=path.corners; corner=1; float left=Length(); if(left<best-3) { best=left; nearer=Time.time; } else if(Time.time-nearer>9) { nearer=Time.time; best=left; onFoot=Time.time+12; if(host.Hero.Rides) { First("orbit","rides in circles at "+Here); host.Equip(Me,Item.Count); } } } else if(corners==null) { stuck++; Tell($"LOST at {Here} to {to}"); Still(); yield break; }
                }
                while(Turns(corners,corner,host.Hero.Rides?2.2f:1)) corner++;
                var way=(corner<corners.Length?corners[corner]:to)-Here; way.y=0;
                if(way.magnitude<.4f && corner>=corners.Length-1) way=to-Here;
                bool tired=host.HorseOf(host.Hero) is {} h && host.Hero.Rides && (h.tired || h.breath<.12f);
                bool bend=host.Hero.Rides && way.magnitude<9 && corner<corners.Length-1; host.MoveIntent(Me,bend?way.normalized*.55f:way.normalized,!tired && !bend);
                if(way.sqrMagnitude>.01f) host.player.transform.rotation=Quaternion.LookRotation(new Vector3(way.x,0,way.z));
                if(Flat(was,Here)>1.2f) { was=Here; moved=Time.time; }
                else if(Time.time-moved>4)
                {
                    moved=Time.time;
                    if(++tries>6) { stuck++; Tell($"STUCK at {Here} going to {to}"); Still(); yield break; }
                    if(host.Hero.Rides && tries>2) host.Equip(Me,Item.Count);
                    host.JumpIntent(Me);
                    var aside=Quaternion.Euler(0,dice.Next(2)==0?80:-80,0)*way.normalized;
                    for(float end=Time.time+1.2f;Time.time<end;) { host.MoveIntent(Me,aside,true); yield return null; }
                    look=0;
                }
                yield return null;
            }
            Still(); ok=true;
            yield return null;
        }
        void Still() { host.MoveIntent(Me,Vector3.zero,false); if(host.Hero.Rides) host.Equip(Me,Item.Count); }

        Item Arm()=>new[]{Item.Sabre,Item.SteelAxe,Item.Axe}.FirstOrDefault(i=>host.Bag[i]>0) is var a && host.Bag[a]>0?a:Item.Count;
        int kills, reaped;
        // As a careful man fights: goes near, strikes, steps back when hurt and eats.
        IEnumerator Fight(Prey foe)
        {
            if(host.Bag[Item.Armour]>0 && !host.Armoured) host.Wear(Me,true);
            string who=foe.name;
            // A bow is there to be used while they are far.
            if(host.Bag[Item.Bow]>0) for(float end=Time.time+25;foe && foe.Alive && host.Bag[Item.Arrow]>0 && Time.time<end && !host.Helpless;)
            {
                float d=Flat(foe.transform.position,Here); if(d<6 || d>30) break;
                var to=foe.transform.position-Here; to.y=0; host.player.transform.rotation=Quaternion.LookRotation(to); host.MoveIntent(Me,Vector3.zero,false);
                if(host.InHand!=Item.Bow) host.Equip(Me,Item.Bow);
                host.Aim(Me,foe.Heart-host.Hero.Eye);
                if(!host.Drawing) host.Draw(Me,true); else if(host.DrawShare>=1) host.Release(Me);
                yield return null;
            }
            host.Equip(Me,Arm());
            for(float end=Time.time+60;foe && foe.Alive && foe.gameObject.activeSelf && Time.time<end;)
            {
                if(host.Helpless) { yield return Care(); yield break; }
                if(host.Hero.Health<45 && Meals.Best(host.Bag,host.Hero.Satiety) is var m && m!=Item.Count && host.Bag[m]>0) { host.Consume(Me,m); }
                var next=Foe(4); if(next) foe=next;
                var to=foe.transform.position-Here; to.y=0;
                if(to.magnitude>40) break;
                if(to.sqrMagnitude>.01f) host.player.transform.rotation=Quaternion.LookRotation(to);
                host.Aim(Me,foe.Heart-host.Hero.Eye);
                host.MoveIntent(Me,to.magnitude>1.7f?to.normalized:Vector3.zero,to.magnitude>4);
                if(to.magnitude<2.3f) host.Swing(Me);
                yield return null;
            }
            host.MoveIntent(Me,Vector3.zero,false);
            if(foe && !foe.Alive) { kills++; First("kill","won a fight against "+who); }
        }

        // ------------------------------------------------------------ work and the chest
        bool Stands(WorldSite s)=>s && s.isActiveAndEnabled && (s.Lot<0 || s.Lot==host.Abode);
        IEnumerator Chest(Action<Transform> with)
        {
            var s=host.sites.Where(x=>x && x.kind==SiteKind.Pantry && x.Lot==host.Abode).OrderBy(x=>Flat(x.access.position,Here)).FirstOrDefault();
            if(!s) { First("nochest","no chest at home"); ok=false; yield break; }
            yield return Go(s.access.position,1.2f);
            if(!ok) yield break;
            if(!host.IsPantry(host.Nearby())) { yield return Face(s.transform); }
            with(s.transform); yield return Heed();
        }
        float calm56;
        IEnumerator First56()
        {
            doing="first errand"; var h=host.Houses.FirstOrDefault(x=>x.Rule.id==HamletServer.Ruler(host.MySide)); var n=Man(h);
            if(host.ChargeOf(h)==null)
            {
                yield return To(n); if(!ok) yield break; Say(Parley.Greet,n); Say(Parley.Talk,n); yield return Heed(1.6f); yield return Wait(.5f);
                if(host.OfferOf(h) is {} o) { bool took=Say(Parley.Accept,n); Tell($"first errand: {o.kind} {o.target} {Flat(o.at,Here):0} m for {o.reward} {(took?"taken":"refused")}"); } else Tell("first errand: no offer");
                Say(Parley.Leave,n); yield return Heed(); yield return Wait(1);
            }
            foreach(var q in host.Quests.Where(q=>q.taken).ToArray()) yield return Do(q);
        }
        IEnumerator Face(Transform t)
        {
            for(float end=Time.time+3;host.Nearby()!=t && Time.time<end;) { var d=t.position-Here; d.y=0; host.MoveIntent(Me,d.normalized*.6f,false); yield return null; }
            host.MoveIntent(Me,Vector3.zero,false);
        }
        IEnumerator Fetch(Item i,int n) { doing="chest"; yield return Chest(_=>{ if(!host.Transfer(Me,i,false,Mathf.Min(n,host.Store[i]))) First("fetch"+i,$"cannot take {i} {n} from the chest of {host.Store[i]}"); }); }
        IEnumerator Stow(params Item[] keep) { doing="chest"; yield return Chest(_=>{ for(int i=0;i<(int)Item.Count;i++) if(host.Bag[(Item)i]>0 && (Item)i is not (Item.Coin or Item.Horse or Item.Axe or Item.Sabre or Item.Food or Item.Armour or Item.Bow or Item.Arrow) && !keep.Contains((Item)i)) host.Transfer(Me,(Item)i,true,host.Bag[(Item)i]); }); }

        // Goes on with one kind of place until there is enough or nothing more to take.
        readonly List<int> woods=new(); readonly Dictionary<int,float> spoiled=new();
        IEnumerator Gather(SiteKind kind,Item what,int n)
        {
            doing="gather "+what; int start=host.Bag[what]; float t0=Time.time; int misses=0;
            while(host.Bag[what]<n && host.Bag.Fits(what,1) && misses<7)
            {
                yield return Care();
                if(kind is SiteKind.Timber && host.Bag[Item.Axe]+host.Bag[Item.SteelAxe]>0) host.Equip(Me,host.Bag[Item.SteelAxe]>0?Item.SteelAxe:Item.Axe); else if(host.Bag[Item.Pick]>0 && kind is SiteKind.Stone or SiteKind.Ore or SiteKind.Coal or SiteKind.Clay) host.Equip(Me,Item.Pick);
                var s=host.sites.Where(x=>Stands(x) && x.kind==kind && x.units>0 && x.Occupant==null).OrderBy(x=>Flat(x.access.position,Here)).Skip(misses).FirstOrDefault();
                int tree=-1;
                if(kind==SiteKind.Timber && host.Woods) foreach(float far in new[]{45f,130,280})
                {
                    woods.Clear(); host.Woods.Collect(SiteKind.Timber,Here,far,woods); float least=far;
                    foreach(int id in woods) { float d=Flat(host.Woods.Place(id),Here); if(d<least && !(spoiled.TryGetValue(id,out var till) && till>Time.time)) { least=d; tree=id; } } if(tree>=0) break;
                }
                // Another one is taken next time if this one is busy or behind a fence.
                if(tree>=0) spoiled[tree]=Time.time+300;
                var tag=default(Vector3);
                if(tree>=0 && (!s || Flat(host.Woods.Place(tree),Here)<Flat(s.access.position,Here))) { tag=host.Woods.Place(tree); s=null; } else if(s) tag=s.access.position;
                else { First("none"+kind,$"no {kind} anywhere to work"); break; }
                yield return Go(tag,s?1.1f:1.6f);
                if(!ok) { misses++; continue; }
                if(kind==SiteKind.Timber) host.Equip(Me,host.Bag[Item.SteelAxe]>0?Item.SteelAxe:Item.Axe);
                var near=host.Nearby();
                if(!near || !near.TryGetComponent<WorldSite>(out var w) || w.Product!=what) { if(s) yield return Face(s.transform); near=host.Nearby(); }
                if(!near || !near.TryGetComponent<WorldSite>(out w) || w.Product!=what) { misses++; continue; }
                var word=Touch(near); yield return Heed();
                if(!host.Work) { First("work"+kind,$"work {kind} refused: {word}"); misses++; continue; }
                for(float end=Time.time+180;host.Work && host.Bag[what]<n && Time.time<end && !host.Helpless;) { if(Foe(7) is {} f) { Quit(); yield return Fight(f); break; } yield return null; }
                if(host.Work) { Quit(); yield return Heed(.4f); }
            }
            int got=host.Bag[what]-start; ok=got>0;
            if(got>0) First("gather"+what,$"gathered {got} {what} in {(Time.time-t0)/60:0.0} min");
            yield return null;
        }

        // ------------------------------------------------------------ trade
        int GoodOf(Item i)=>Array.FindIndex(host.marketConfig.goods,g=>g.item==i);
        IEnumerator ToMarket() { if(!host.trader) { ok=false; yield break; } yield return Go(host.trader.access.position,1.3f); if(ok && !host.AtMarket) yield return Face(host.trader.transform); ok=host.AtMarket; if(!ok) First("market","stands at the stall but cannot trade"); }
        IEnumerator Sell(Item i,int keep=0)
        {
            int at=GoodOf(i), before=Coins; if(at<0) yield break;
            if(Far) for(int k=0;k<6 && host.Bag[i]>keep;k++)
            {
                int had=host.Bag[i], q=Mathf.Min(had-keep,host.Market.Remaining(at,false),host.marketConfig.maxBatch); if(q<=0) { First("sold"+i,$"merchant takes no more {i} today"); break; }
                if(k>2) q=Mathf.Max(1,q/3);
                host.Trade(Me,at,false,q,host.Market.Revision); yield return Heed(); if(host.Bag[i]==had && k>3) { First("sell"+i,$"cannot sell {i}: {host.Notice}"); break; }
            }
            else
            for(int n=host.Bag[i]-keep;n>0;)
            {
                int q=Mathf.Min(n,host.Market.Remaining(at,false),host.marketConfig.maxBatch); if(q<=0) { First("sold"+i,$"merchant takes no more {i} today"); break; }
                string no=null; for(;q>0;q/=2) if((no=host.Trade(Me,at,false,q,host.Market.Revision))==null) break;
                if(q==0) { First("sell"+i,$"cannot sell {i}: {no}"); break; }
                n-=q;
            }
            int got=Coins-before; if(got>0) First("sale"+i,$"first sale of {i}, +{got}");
        }
        IEnumerator Buy(Item i,int n)
        {
            int at=GoodOf(i); ok=false; if(at<0 || n<=0) yield break;
            if(Far)
            {
                int had=host.Bag[i];
                for(int k=0;k<3 && host.Bag[i]==had;k++) { if(host.Market.Quote(at,true,n)>Coins) break; host.Trade(Me,at,true,n,host.Market.Revision); yield return Heed(); }
                ok=host.Bag[i]>had; if(ok) First("bought"+i,$"bought {i} {n}"); else First("buy"+i,$"cannot buy {i} {n}: {host.Notice}"); yield break;
            }
            var no=host.Trade(Me,at,true,n,host.Market.Revision);
            if(no!=null) First("buy"+i,$"cannot buy {i} {n}: {no}"); else First("bought"+i,$"bought {i} {n}");
            ok=no==null;
        }
        // The board of orders: gives what others ask for, takes what was brought for him and asks for what he needs himself.
        int filled, asked52;
        IEnumerator Wishing()
        {
            foreach(var w in host.Wishes.Where(w=>!host.Mine(w) && host.SpareFor(w)>0).ToArray())
            {
                System.Enum.TryParse<Item>(w.item,out var i); int n=host.SpareFor(w), had=Coins; if(i==Item.Food && host.Bag[i]-n<6) continue;
                host.AskWish(Me,WishAct.Fill,w.id,n,0); yield return Heed(); if(Coins>had) { filled++; Tell($"FILLED for {(w.who=="" && w.name==HamletServer.TownName?"the town":w.name)} {i} {n} for {Coins-had}"); }
            }
            foreach(var w in host.Wishes.Where(w=>host.Mine(w) && w.Waiting>0).ToArray()) { host.AskWish(Me,WishAct.Collect,w.id,0,0); yield return Heed(); Tell($"GOT his order {w.item} {w.Waiting}"); }
            var need=role switch { "warrior" or "rival"=>new[]{(Item.Sabre,1),(Item.Bandage,3),(Item.Armour,1)}, "hunter"=>new[]{(Item.Arrow,15),(Item.Bandage,2)}, "builder"=>new[]{(Item.Nails,20),(Item.Board,20)}, "farmer"=>new[]{(Item.Sickle,1)}, "digger"=>new[]{(Item.Pick,1)}, "trader" or "courier"=>new[]{(Item.Bandage,2),(Item.Sabre,1)}, _=>System.Array.Empty<(Item,int)>() };
            foreach(var (i,n) in need)
            {
                int each=Mathf.CeilToInt(host.UsualPrice(i)*1.1f); if(host.Bag[i]+host.Store[i]>=n || each*n>Coins*.5f || host.Wishes.Count(host.Mine)>=2 || host.Wishes.Any(w=>host.Mine(w) && w.item==i.ToString())) continue;
                host.AskWish(Me,WishAct.Post,(int)i,n,each); yield return Heed(); if(host.Wishes.Any(w=>host.Mine(w) && w.item==i.ToString())) { asked52++; Tell($"ORDERS {i} {n} at {each}"); }
            }
        }
        IEnumerator SellAll(params Item[] what) { doing="market"; yield return ToMarket(); if(ok) { yield return Wishing(); foreach(var i in what) yield return Sell(i,i==Item.Food?6:0); yield return Peddle(); if(host.Bag[Item.Food]<4 && Coins>20) yield return Buy(Item.Food,5); yield return Wait(1); } }
        IEnumerator Earn(int coins)
        {
            for(int k=0;k<12 && Coins<coins && !over;k++)
            {
                int had=Coins; float t=Time.time;
                // A letter pays better than wood, if there is a sound horse.
                if(Far && k%3!=2 && host.Bag[Item.Horse]>0 && host.HorseLacks(host.Hero)==null && host.Hour is >7 and <20) { yield return Letter(0); if(Coins>had) continue; }
                yield return Gather(SiteKind.Timber,Item.Wood,40);
                yield return SellAll(Item.Wood,Item.Stone,Item.Hide);
                if(Coins<=had) yield return Errands();
                if(Coins>had) First("wage",$"wood for the market brings {(Coins-had)/Mathf.Max(.1f,(Time.time-t)/60):0} coins a minute");
                else if(k>2) break;
            }
        }

        // ------------------------------------------------------------ people
        Neighbour Man(FolkHouse h)=>host.folk.Where(n=>n && n.isActiveAndEnabled && host.HomeOf(n)==h).OrderBy(n=>n.home==h.Rule.id?0:1).FirstOrDefault();
        IEnumerator To(Neighbour n)
        {
            ok=false; if(!n) yield break;
            for(int k=0;k<4;k++)
            {
                yield return Go(n.Within(n.transform.position),2);
                if(!ok) yield break;
                if(Vector3.Distance(n.Within(Here),Here)<2.6f) break;
            }
            if(n.Asleep) { ok=false; First("asleep"+n.called,$"{n.called} sleeps at {host.Hour:0}h"); }
        }
        bool Say(Parley act,Neighbour n,int index=0,int count=0)=>host.Speak(Me,act,n,index,count);
        IEnumerator Sleep() { doing="sleep"; for(float end=Time.time+420;(host.Hour<7 || host.Hour>=21) && Time.time<end;) yield return Wait(5); }

        // All tasks he can get and do: the board of Mykyta and the leaders of his land.
        IEnumerator Errands()
        {
            doing="errands"; detours=0;
            yield return ToMarket();
            if(ok) foreach(var q in host.Quests.Where(q=>!q.taken && q.tier<=host.MostTier).ToArray()) if(q.kind==QuestKind.Goods?Affords(q):q.target!="Bandit" && kinds.Contains(role)) { var no=host.TakeQuest(Me,q.id); yield return Heed(); Tell($"quest {q.kind} {q.target} {q.need} for {q.reward}: {no ?? "taken"}"); }
            foreach(var h in host.Houses.Where(h=>HamletServer.Leads(h) && h.Rule.side==host.MySide).ToArray())
            {
                if(host.ChargeOf(h)!=null || Man(h) is not {} n) continue;
                yield return To(n); if(!ok) continue;
                Say(Parley.Greet,n); Say(Parley.Talk,n); yield return Heed(1.6f); yield return Wait(.5f);
                if(host.OfferOf(h) is {} o) { if(o.kind==QuestKind.Goods?Affords(o):o.kind!=QuestKind.Hunt || o.target!="Bandit" && kinds.Contains(role) || host.MyPath.claims>0 && o.need<3) { bool took=Say(Parley.Accept,n); Tell($"errand of {h.Rule.id}: {o.kind} {o.target} {o.need} for {o.reward} {(took?"taken":"refused")}"); } else Say(Parley.Decline,n); }
                Say(Parley.Leave,n); yield return Heed();
            }
            foreach(var q in host.Quests.Where(q=>q.taken).ToArray()) yield return Do(q);
        }
        static readonly string[] kinds={"hunter","warrior","rival"};
        // Only what he can buy or cut himself, and not at a loss.
        bool Affords(Quest q)
        {
            var i=Known(q); int lack=q.need-host.Bag[i]; if(lack<=0 || i is Item.Wood or Item.Stone) return true; int at=GoodOf(i);
            return at>=0 && lack<=host.Market.Goods[i] && lack<=host.Market.Remaining(at,true) && host.Market.Quote(at,true,lack) is >0 and var c && c<=Coins && c<q.reward;
        }
        static Item Known(Quest q)=>Enum.TryParse<Item>(q.target,out var i)?i:Item.Count;
        IEnumerator Do(Quest q)
        {
            doing="errand "+q.kind; int had=Coins; float t=Time.time;
            if(q.kind==QuestKind.Goods)
            {
                var i=Known(q); int lack=q.need-host.QuestCount(q);
                if(lack>0 && i==Item.Wood) yield return Gather(SiteKind.Timber,i,lack);
                else if(lack>0 && i==Item.Stone) yield return Gather(SiteKind.Stone,i,lack);
                else if(lack>0)
                {
                    int at=GoodOf(i); yield return ToMarket();
                    if(ok && at>=0) { int n=Mathf.Min(lack,host.Market.Goods[i],host.Market.Remaining(at,true)); if(n>0 && host.Market.Quote(at,true,n)<=Coins && (n==lack?host.Market.Quote(at,true,n)<q.reward:false)) yield return Buy(i,n); else First("lack"+i,$"errand wants {i} {q.need}, merchant has {host.Market.Goods[i]}, quote {(n>0?host.Market.Quote(at,true,n):0)}, pays {q.reward}"); }
                }
            }
            else if(q.kind==QuestKind.Letter) { if(host.Whereto(q) is {} at) yield return Go(at,1.7f); yield return Heed(1.5f); }
            else
            {
                for(int k=0;k<5 && host.QuestCount(q)<q.need && !over;k++)
                {
                    if(host.Whereto(q) is {} at) { yield return Go(at,6); yield return Clean(40); }
                    else yield return Hunt(q.target);
                    if(falls>5) break;
                }
            }
            if(host.QuestCount(q)<q.need && host.Quests.Contains(q)) { Tell($"errand not done: {q.kind} {q.target} {host.QuestCount(q)} of {q.need}"); yield break; }
            if(string.IsNullOrEmpty(q.by)) { yield return ToMarket(); var no=ok?host.FinishQuest(Me,q.id):"far"; yield return Heed(); if(no!=null) Tell("board says "+no); }
            else { var h=host.Houses.First(x=>x.Rule.id==q.by); yield return To(Man(h)); if(ok) { Say(Parley.Account,Man(h)); yield return Heed(); } }
            Tell($"errand {q.kind} {q.target} {(Coins>had?"paid "+(Coins-had):"brought nothing")} in {(Time.time-t)/60:0.0} min");
        }
        IEnumerator Clean(float reach) { int fell=falls; for(int k=0;k<8 && falls==fell && !host.Helpless && Foe(reach) is {} f;k++) { yield return Fight(f); yield return Care(); } }

        // Every neighbour of his land, a word a day with each.
        IEnumerator Round()
        {
            doing="talk";
            foreach(var h in host.Houses.Where(h=>h.Rule.side==host.MySide).OrderBy(h=>Man(h) is {} m?Flat(m.transform.position,Here):9999).ToArray())
            {
                if(Man(h) is not {} n) { First("nobody"+h.Rule.id,"nobody of the house "+h.Rule.id); continue; }
                yield return To(n); if(!ok) continue;
                Say(Parley.Greet,n); Say(Parley.Talk,n);
                for(int w=0;w<h.Rule.wants.Length;w++) if(Spare(h.Rule.wants[w].item)>0) { Say(Parley.Give,n,w,Spare(h.Rule.wants[w].item)); yield return Heed(.3f); }
                Say(Parley.Leave,n); yield return Heed();
            }
            First("round","spoke with everybody at home");
        }
        // Buys from Mykyta what a house pays more for.
        IEnumerator Haul()
        {
            doing="haul"; if(host.Hour is <6 or >19) { yield return Earn(Coins+20); ok=true; yield break; } yield return ToMarket(); if(!ok) yield break;
            FolkHouse best=null; int index=0, count=0; float most=0;
            foreach(var h in host.Houses) for(int w=0;w<h.Rule.wants.Length;w++)
            {
                var want=h.Rule.wants[w]; int at=GoodOf(want.item); if(at<0 || Man(h) is not {} n) continue;
                int c=Mathf.Min(host.Room(h,want),host.Market.Goods[want.item],host.Market.Remaining(at,true),20);
                while(c>0 && (host.Market.Quote(at,true,c)>Coins || !host.Bag.Fits(want.item,c))) c--;
                if(c<=0) continue;
                float gain=(host.EarnedFor(h,want,c)-host.Market.Quote(at,true,c))/(1+Flat(n.transform.position,Here)/90);
                if(gain>most) { most=gain; best=h; index=w; count=c; }
            }
            if(best==null) { First("nohaul","no trade between Mykyta and the houses pays"); ok=false; yield break; }
            var item=best.Rule.wants[index].item; int had=Coins; float t=Time.time;
            yield return Buy(item,count); if(!ok) yield break;
            var man=Man(best); yield return To(man);
            if(!ok) { for(int k=0;k<1 && host.Hour is <7 or >=21;k++) yield return Sleep(); yield return To(man); }
            if(ok) { Say(Parley.Greet,man); Say(Parley.Give,man,index,count); yield return Heed(); Say(Parley.Leave,man); }
            Tell($"haul {item} {count} to {best.Rule.id} ({best.Rule.side}) gain {Coins-had} in {(Time.time-t)/60:0.0} min");
            ok=Coins>had;
        }

        // ------------------------------------------------------------ the horse
        Firm Station()=>host.Firms.places.Where(p=>p.station).OrderBy(p=>Flat(host.SpotOf(p),Here)).First();
        IEnumerator AtStation(Firm p)
        {
            // In the lesson he trusts the mark alone, like a player, and says whom he has found there.
            if(host.TaleNow?.key is "ride" or "letter" && host.TaleSpot() is {} mark && S.letter==0)
            {
                yield return Go(mark,2); p=Station(); var n=host.NeighbourNamed(p.keeper);
                Tell($"MARK {host.TaleNow?.key} {p.id} {host.Hour:0.0}h mark to keeper {(n?Flat(mark,n.transform.position):-1):0.0} me to keeper {(n?Flat(Here,n.transform.position):-1):0.0} hand on {(host.Nearby() is {} h?h.name:"nothing")} seen {(n && n.Seen)} asleep {(n && n.Asleep)}");
            }
            yield return To(host.NeighbourNamed(p.keeper)); if(!ok) yield return Go(host.SpotOf(p),3); }
        IEnumerator Letter(int kind)
        {
            doing="letters"; var p=Station(); yield return AtStation(p); if(!ok) yield break;
            int had=Coins, i=Array.IndexOf(host.Firms.places,p); float t=Time.time; ok=false;
            if(!host.Stabling(Me,HorseAct.Letter,i,kind)) { yield return Wait(2); yield break; }
            yield return Heed(1); if(Far && S.letter==0) { First("noletter","no letter: "+host.Notice); yield return Wait(20); yield break; }
            int runs=S.runs; var to=host.LetterSpot(S);
            host.Equip(Me,Item.Horse);
            for(int k=0;k<4 && S.letter>0;k++) { yield return Ride(to,()=>S.letter==0); if(!ok) break; }
            yield return Heed(); ok=S.runs>runs;
            Tell(ok?$"letter kind {kind} paid {Coins-had} in {(Time.time-t)/60:0.0} min":"letter lost");
            if(S.letter>0) host.Stabling(Me,HorseAct.Quit);
        }
        // Like Go, but stays in the saddle to the end.
        IEnumerator Ride(Vector3 to,Func<bool> done)
        {
            to=Ground(to);
            if(!Way(Here,to)) { if(led>5) { ok=false; yield return Wait(1); yield break; } led++; yield return Lead(to,p=>Ride(p,()=>Flat(Here,p)<4)); led--; if(!ok) yield break; }
            float limit=Time.time+400, look=0, moved=Time.time; var was=Here; Vector3[] corners=null; int corner=1; ok=false;
            while(!done())
            {
                if(host.Helpless) { yield return Care(); look=0; }
                if(Time.time>limit) { stuck++; Tell($"RIDE late at {Here} to {to}"); yield break; }
                if(!host.Hero.Rides && !host.Equip(Me,Item.Horse)) { if(host.HorseLacks(host.Hero) is {} ill) { First("ill","horse is hurt on the road: "+ill); if(host.Bag[Item.Bandage]==0 || !host.Stabling(Me,HorseAct.Bind,-1,0)) yield break; } }
                if(Time.time>look) { look=Time.time+2; if(Way(Here,to)) { corners=path.corners; corner=1; } else if(corners==null) { stuck++; Tell($"RIDE no way {Here} to {to}"); yield break; } }
                while(Turns(corners,corner,2.4f)) corner++;
                var way=(corner<corners.Length?corners[corner]:to)-Here; way.y=0;
                var h=host.HorseOf(host.Hero); host.MoveIntent(Me,way.normalized,h!=null && !h.tired && h.breath>.06f);
                if(way.sqrMagnitude>.01f) host.player.transform.rotation=Quaternion.LookRotation(way);
                if(Flat(was,Here)>1.2f) { was=Here; moved=Time.time; }
                else if(Time.time-moved>4) { moved=Time.time; stuck++; First("ridestuck","horse stuck at "+Here); host.JumpIntent(Me); var aside=Quaternion.Euler(0,90,0)*way.normalized; for(float end=Time.time+1;Time.time<end;) { host.MoveIntent(Me,aside,true); yield return null; } look=0; if(Flat(Here,to)<2) break; }
                yield return null;
            }
            host.MoveIntent(Me,Vector3.zero,false); ok=true;
        }
        IEnumerator Race()
        {
            doing="races"; var p=Station(); yield return AtStation(p); if(!ok) yield break;
            int c=HamletServer.CourseOf(p), had=Coins;
            if(!host.Stabling(Me,HorseAct.Race,Array.IndexOf(host.Firms.places,p))) yield break;
            yield return Heed(1); int races=S.races;
            while(S.course>=0 && !over) { int g=S.gate; if(!host.Hero.Rides) host.Equip(Me,Item.Horse); yield return Ride(host.GateSpot(c,g),()=>S.course<0 || S.gate!=g); if(!ok) break; }
            yield return Heed();
            Tell($"race on {p.id} {(S.races>races?"finished":"not finished")}, coins {Coins-had}");
        }

        // ------------------------------------------------------------ hunting
        IEnumerator Hunt(string kind=null)
        {
            doing="hunt"; if(host.Bag[Item.Bow]==0 || host.Bag[Item.Arrow]<3) { ok=false; First("nobow","no bow or arrows to hunt with"); yield break; }
            var prey=host.wild.Where(p=>p && p.Alive && p.gameObject.activeSelf && p is not (Bandit or Trooper) && (kind==null?p.deer || !p.bear && !p.wolf:kind=="Bear"?p.bear:kind=="Wolf"?p.wolf:!p.bear && !p.wolf && !p.deer)).OrderBy(p=>Flat(p.transform.position,Here)).FirstOrDefault();
            if(!prey && Far) { var any=host.Woods.Near(Here+Quaternion.Euler(0,dice.Next(360),0)*Vector3.forward*120,90); if(any>=0) yield return Go(host.Woods.Place(any),6); ok=false; yield break; }
            if(!prey) { First("noprey","no game anywhere"); ok=false; yield break; }
            float t=Time.time; int shots=0;
            yield return Go(prey.transform.position,24,true,()=>!prey.Alive || Flat(prey.transform.position,Here)<24,false);
            slow=true;
            for(float end=Time.time+90;prey.Alive && Time.time<end && host.Bag[Item.Arrow]>0 && !host.Helpless;)
            {
                float d=Flat(prey.transform.position,Here); if(d>70) break;
                if(d<3 && !prey.deer) { yield return Fight(prey); break; }
                var to=prey.transform.position-Here; to.y=0; host.player.transform.rotation=Quaternion.LookRotation(to);
                if(d>18) { host.MoveIntent(Me,to.normalized,false); yield return null; continue; }
                host.MoveIntent(Me,Vector3.zero,false);
                if(host.InHand!=Item.Bow) host.Equip(Me,Item.Bow);
                if(!host.Drawing) host.Draw(Me,true);
                host.Aim(Me,prey.Heart-host.Hero.Eye);
                // Behind a fence or a hump nothing is hit: he goes nearer, as anybody does who sees no mark on the screen.
                if(host.DrawShare>=1 && host.Sight(host.Hero,out _,out _)!=prey) { host.MoveIntent(Me,Quaternion.Euler(0,Mathf.Sin(Time.time*.7f)*50,0)*to.normalized,false); yield return null; continue; }
                if(host.DrawShare>=1) { host.Aim(Me,prey.Heart-host.Hero.Eye); if(host.Release(Me)) shots++; }
                yield return null;
            }
            slow=false; ok=!prey.Alive;
            if(ok)
            {
                yield return Go(prey.transform.position,1.4f,false);
                var word=host.Nearby()==prey.transform?Touch(prey.transform) ?? "asked":"cannot reach the game"; yield return Heed(); taken++;
                First("game"+prey.Breed,$"took {prey.Breed} with {shots} shots in {(Time.time-t)/60:0.0} min: {word}");
            }
            else First("missed",$"game got away after {shots} shots");
        }

        // ------------------------------------------------------------ the school
        IEnumerator AtClerk() { yield return Go(host.office.access.position,1.3f); if(ok && !host.AtOffice) yield return Face(host.office.transform); ok=host.AtOffice; if(!ok) First("clerk","at the clerk but the clerk does not answer"); }
        IEnumerator Study(Course c)
        {
            doing="study "+c; if(host.Passed(c)) yield break;
            if(!host.Paid(c)) yield return Earn(130);
            yield return AtClerk(); if(!ok) yield break;
            float t=Time.time;
            if(host.Studying!=c && !host.Attend(Me,Lecture.Enrol,(int)c)) { Tell("clerk refuses "+c); yield break; }
            yield return Heed(1.6f); if(host.Studying!=c) { Tell($"clerk refuses {c}: {host.Notice}"); yield break; }
            host.Attend(Me,Lecture.Heard); yield return Heed();
            Tell($"studies {c}: deed {host.DeedsOf(c)}, trial {host.TrialOf(c).words}");
            for(int k=0;k<14 && !host.ReadyForExam && !over;k++)
            {
                yield return c switch { Course.Tactics=>Battle(), Course.Supply=>k%2==0?Errands():Haul(), Course.Trade=>k%3==2?Errands():Haul(), Course.Finance=>k%2==0?Haul():Errands(), Course.Diplomacy=>(k%3) switch { 0=>Round(), 1=>Errands(), _=>Envoy() }, _=>Farm() };
                Tell($"study {c}: known {host.Learned:0.00}, deeds {host.Deeds} of {host.DeedsOf(c)}, trial {host.Feats} of {host.TrialOf(c).need}, word {host.VoucherOf(c) ?? "nobody"}");
                doing="study "+c;
            }
            if(!host.ReadyForExam) { Tell($"STOP study {c} not ready after {(Time.time-t)/60:0} min"); yield break; }
            for(int k=0;k<3 && !host.Passed(c);k++)
            {
                yield return AtClerk(); if(!host.HeardLesson) { host.Attend(Me,Lecture.Heard); yield return Heed(); }
                if(!host.Attend(Me,Lecture.Sit)) { yield return Wait(60); continue; }
                yield return Heed(); if(host.Exam.number==0) { yield return Wait(60); continue; }
                while(host.Exam.number!=0) { var e=host.Exam; var paper=ExamPaper.Of(c,e.number,host.farm.courses.questions); host.Attend(Me,Lecture.Answer,ExamPaper.Reply(e.at,Array.IndexOf(paper[e.at].order,0))); yield return Heed(); yield return null; }
            }
            Tell($"exam {c}: {(host.Passed(c)?"passed":"failed")} {(Time.time-t)/60:0} min after the start");
        }
        IEnumerator Office()
        {
            doing="office";
            foreach(var k in host.farm.ranks.list.Where(k=>host.SideOf(k)==host.MySide && host.HasPaperFor(k)))
            {
                for(int i=0;i<10 && host.StepsTo(k).Any(s=>!s.done) && !over;i++)
                {
                    Tell($"office {k.id}: "+string.Join("; ",host.StepsTo(k).Where(s=>!s.done).Select(s=>s.text)));
                    if(Coins<host.farm.ranks.feast) yield return Earn(host.farm.ranks.feast+40);
                    yield return i%2==0?Errands():Round(); doing="office";
                    if(host.Hour is <7 or >=21) yield return Sleep();
                }
                var h=host.Houses.First(x=>x.Rule.id==k.home); yield return To(Man(h));
                if(ok && Say(Parley.Plead,Man(h))) { yield return Heed(); Tell("asked for the office "+k.id+" score "+host.MeritOf(k).Total); yield return Wait(120); }
                Tell("office answer: "+(host.MyRank?.name ?? (host.Ties.Regards.TryGetValue(k.home,out var r)?r.verdict:"nothing")));
                if(host.MyRank!=null) break;
            }
            if(!host.farm.ranks.list.Any(k=>host.SideOf(k)==host.MySide)) First("norank","there is no office to serve in for "+host.MySide);
        }

        // ------------------------------------------------------------ embassy, war, holdings
        IEnumerator Envoy()
        {
            doing="embassy"; var home=host.Houses.First(h=>h.Rule.id==HamletServer.Ruler(host.MySide)); var man=Man(home);
            yield return To(man); if(!ok) yield break;
            Say(Parley.Greet,man); Say(Parley.Talk,man); yield return Heed(1.6f);
            if(host.Embassy==null)
            {
                var to=HamletServer.States5.Where(s=>s!=host.MySide && host.EnvoyRefuses(s)==null).OrderByDescending(s=>host.Between(host.MySide,s)?.liking ?? 0).Select(s=>(Side?)s).FirstOrDefault();
                if(to==null) { First("noenvoy","no letter yet: "+host.EnvoyRefuses(Side.Khan)); yield break; }
                if(!Say(Parley.Envoy,man,(int)to)) yield break; yield return Heed(1.8f); if(host.Embassy==null) { Tell("no embassy: "+host.Notice); yield break; }
            }
            var e=host.Embassy; var gifts=PowerRules.gifts;
            int gift=Array.FindIndex(gifts,g=>host.Bag[g.item]>=g.n);
            if(gift<0)
            {
                yield return ToMarket();
                gift=ok?Enumerable.Range(0,gifts.Length).Where(i=>GoodOf(gifts[i].item)>=0 && host.Market.Goods[gifts[i].item]>=gifts[i].n && host.Market.Quote(GoodOf(gifts[i].item),true,gifts[i].n)<=Coins).OrderBy(i=>host.Market.Quote(GoodOf(gifts[i].item),true,gifts[i].n)).DefaultIfEmpty(-1).First():-1;
                if(gift>=0) { int g0=gift; yield return Buy(gifts[g0].item,gifts[g0].n); if(!ok) yield break; }
                else { First("nogift","has a letter but no gift for the ruler can be bought"); yield return Earn(110); yield break; }
            }
            var there=Man(host.Houses.First(h=>h.Rule.id==HamletServer.Ruler(e.to))); yield return To(there); if(!ok) yield break;
            Say(Parley.Greet,there); Say(Parley.Speech,there,gift); yield return Heed(1.6f); e=host.Embassy ?? e;
            // He listens to the hint as an attentive man would.
            for(int k=0;k<3 && !e.answered;k++) { Say(Parley.Speech,there,(int)HamletServer.Wants(e)); yield return Heed(1.6f); e=host.Embassy ?? e; yield return Wait(1); }
            Tell("embassy to "+e.to+": "+e.outcome); Say(Parley.Leave,there);
            yield return To(man); if(ok) { Say(Parley.Envoy,man); yield return Heed(1.6f); }
        }
        readonly Dictionary<string,float> shy=new();
        IEnumerator Battle()
        {
            doing="holdings"; detours=0; var l=host.Wilds.places.Where(x=>!x.throne && host.HolderOf(x)==null && !(shy.TryGetValue(x.id,out var till) && till>Time.time)).OrderBy(x=>x.edge*x.men*40+Flat(host.SpotOf(x),Here)*.3f).FirstOrDefault();
            if(l==null) { if(shy.Count>0) { yield return Earn(Coins+60); yield break; } Tell("no free holding in the whole world: "+string.Join(", ",host.Wilds.places.Where(x=>!x.throne).Select(x=>x.id+" "+host.HolderOf(x)?.name))); yield return Errands(); yield break; }
            if(Arm()==Item.Count) { yield return Chest(_=>{ if(host.Store[Item.Axe]>0) host.Transfer(Me,Item.Axe,false,1); }); }
            if(Arm()==Item.Count) yield return Earn(45);
            if(Arm()==Item.Count || host.Bag[Item.Food]+host.Bag[Item.FriedFish]<4) { yield return ToMarket(); if(ok) { yield return Buy(Item.Food,6); if(Arm()==Item.Count) yield return Buy(Item.Axe,1); if(host.Bag[Item.Bandage]<2 && Coins>40) yield return Buy(Item.Bandage,2); } }
            yield return Mend(); float t=Time.time; int f0=falls;
            yield return Go(host.SpotOf(l),20,true,null,false); if(!ok || falls>f0) { shy[l.id]=Time.time+1500; yield break; }
            Still(); yield return Wait(1); yield return Clean(45); if(falls==f0) yield return Go(host.SpotOf(l),2.5f,false);
            for(int k=0;k<6 && falls==f0 && !host.Mine(l) && !host.Helpless;k++) { yield return Wait(3); if(Foe(40)) yield return Clean(45); else if(ok) { yield return Go(host.SpotOf(l),2.5f,false); } }
            Tell($"holding {l.id} men {l.men}: {(host.Mine(l)?"taken":"not taken")}, falls {falls-f0}, {(Time.time-t)/60:0.0} min"); if(!host.Mine(l)) shy[l.id]=Time.time+(falls>f0?2400:700);
            if(host.Mine(l) && Coins>=host.GuardPrice && host.Holding(Me,0,l)) First("guard","hired a guard");
            doing="holdings";
        }
        IEnumerator War()
        {
            doing="war"; First("warstage",$"war stage {host.Campaign.stage}");
            if(host.Campaign.stage!=March.Called || host.Campaign.side!=host.MySide) yield break;
            var h=host.Houses.FirstOrDefault(x=>HamletServer.Gathers(x,host.MySide)); if(h==null) yield break;
            yield return To(Man(h)); if(!ok || !Say(Parley.Enlist,Man(h))) yield break; yield return Heed(1);
            Tell("enlisted"); yield return Go(host.MusterOf(host.MySide),4);
            for(float end=Time.time+900;host.Campaign.stage!=March.Peace && Time.time<end && !over;)
            {
                yield return Care(); if(Foe(25) is {} foe) { yield return Fight(foe); continue; }
                var t=host.wild.Where(p=>p is Trooper and not Rover && p.Alive && p.gameObject.activeSelf && ((Trooper)p).side==host.MySide).OrderBy(p=>Flat(p.transform.position,Here)).FirstOrDefault();
                if(t && Flat(t.transform.position,Here)>5) yield return Go(t.transform.position,4,false,()=>Foe(12)); else yield return Wait(1);
            }
            Tell($"march is over, stage {host.Campaign.stage}, marches won {host.MyPath.marches}");
        }

        // ------------------------------------------------------------ the homestead
        IEnumerator Farm()
        {
            doing="farm"; detours=0;
            if(Landless) { yield return CommonField(); yield break; }
            if(!host.FieldsOf(host.Abode).Any()) { yield return Raise("Field",0,null); doing="farm"; }
            foreach(var f in host.FieldsOf(host.Abode).ToArray())
            {
                if(f.Plot.Stage==Phase.Growing) continue;
                if(f.Plot.Stage is Phase.Empty)
                {
                    var c=host.Sowable(host.Bag).FirstOrDefault();
                    if(c==null && host.Store[Item.Seeds]>0) { yield return Fetch(Item.Seeds,20); c=host.Sowable(host.Bag).FirstOrDefault(); }
                    if(c==null) { yield return ToMarket(); if(ok) { yield return Buy(Item.Seeds,10); if(Coins>60) foreach(var x in new[]{Item.Onion,Item.Beet,Item.Cabbage}) yield return Buy(x,5); } c=host.Sowable(host.Bag).FirstOrDefault(); }
                    if(c==null) { First("noseed","nothing to sow"); continue; }
                    yield return Go(f.access.position,1.2f); if(!ok) continue;
                    if(host.Nearby()!=f.transform) yield return Face(f.transform);
                    var word=host.Sow(Me,f,c.item); First("sow"+c.item,$"sows {c.item}: {word}"); yield return Heed();
                }
                else { yield return Go(f.access.position,1.2f); if(!ok) continue; if(host.Nearby()!=f.transform) yield return Face(f.transform); var said0=Touch(f.transform); yield return Heed(); First("reap","reaps: "+(said0 ?? host.Notice)); reaped++; }
                for(float end=Time.time+400;host.Work && Time.time<end;) yield return null;
            }
            if(host.FieldsOf(host.Abode).All(f=>f.Plot.Stage==Phase.Growing)) {
                // What the chest holds over the needs of the house goes to the market.
                if(host.Store[Item.Food]>25) yield return Fetch(Item.Food,host.Store[Item.Food]-20); if(host.Store[Item.Grain]>15) yield return Fetch(Item.Grain,host.Store[Item.Grain]-12);
                foreach(var g in new[]{Item.Onion,Item.Beet,Item.Cabbage}) if(host.Store[g]>8) yield return Fetch(g,host.Store[g]-5);
                int had=Coins; if(host.Bag[Item.Grain]+host.Bag[Item.Food]<25) yield return Gather(SiteKind.Timber,Item.Wood,host.Bag.Fits(Item.Wood,30)?30:10);
                yield return SellAll(Item.Grain,Item.Food,Item.Onion,Item.Beet,Item.Cabbage,Item.Wood); yield return Deliver(); Tell($"harvest trip brought {Coins-had}, chest {Inside(host.Store)}");
            }
        }
        // Houses pay more than the merchant for what they live on.
        IEnumerator Deliver()
        {
            doing="deliver";
            for(int k=0;k<3;k++)
            {
                var best=host.Houses.Where(h=>Man(h)).SelectMany(h=>h.Rule.wants.Select((w,i)=>(h,w,i))).Where(x=>Spare(x.w.item)>0 && host.Room(x.h,x.w)>0).Select(x=>(x.h,x.w,x.i,n:Mathf.Min(Spare(x.w.item),host.Room(x.h,x.w)))).OrderByDescending(x=>host.EarnedFor(x.h,x.w,x.n)/(1+Flat(Man(x.h).transform.position,Here)/120)).FirstOrDefault();
                if(best.h==null || host.EarnedFor(best.h,best.w,best.n)<10) yield break;
                int had=Coins; var man=Man(best.h); yield return To(man); if(!ok) yield break;
                Say(Parley.Greet,man); Say(Parley.Give,man,best.i,best.n); yield return Heed(); Say(Parley.Leave,man); Tell($"brought {best.w.item} {best.n} to {best.h.Rule.id}, +{Coins-had}"); if(Coins==had) yield break;
            }
        }
        int Recipe(Item i,SiteKind at)=>Array.FindIndex(host.farm.recipes,r=>r.product==i && r.station==at);
        // Everything a homestead grows by, one after another.
        IEnumerator Homestead()
        {
            doing="homestead"; if(host.NextRung is not {} r) yield break;
            string id=!string.IsNullOrEmpty(r.building)?r.building:r.item!=Item.Count?null:r.site.ToString();
            if(id==null)
            {
                var forge=Recipe(r.item,SiteKind.Forge); yield return ToMarket();
                if(ok && GoodOf(r.item)>=0) { yield return Buy(r.item,1); if(ok) yield break; }
                yield return Make(r.item,forge); yield break;
            }
            yield return Raise(id,r.level,r);
        }
        IEnumerator Raise(string id,int level,Rung r)
        {
            var rule=host.farm.build.list.First(b=>b.id==id); float t=Time.time;
            var up=level>0?host.Buildings.FirstOrDefault(b=>b.Lot==host.Abode && b.Rule.id==id):null;
            foreach(var c in up?up.Next.cost:rule.Cost) yield return Have(c.item,c.n);
            Building made=up;
            if(up) { yield return Go(up.Closest(Here),2.5f); var no=host.Improve(Me,up); Tell($"improve {id}: {no ?? "begun"}"); yield return Heed(3); }
            else
            {
                var gate=host.Abode>=0?host.land.At(host.Abode):null; string no=null; bool placed=false;
                var mid=host.FieldsOf(host.Abode).FirstOrDefault()?.transform.position ?? (gate!=null?new Vector3(gate.gate.x,0,gate.gate.y):Here);
                var near=host.sites.First(x=>x.kind==SiteKind.Pantry && x.Lot==host.Abode).access.position;
                // From afar no spot can be tried. The field goes to the edge, or a small yard has no room left for the house.
                if(Flat(Here,near)>20) yield return Go(near,3);
                for(int step=0;step<11 && !placed;step++) for(int a=0;a<8 && !placed;a++)
                {
                    int ring=id=="Field"?10-step:step; var at=(gate!=null?new Vector3(gate.at.x,near.y,gate.at.y):near)+Quaternion.Euler(0,a*45+ring*20,0)*Vector3.forward*ring*1.5f; float face=gate!=null?gate.turn:0; if(gate!=null && !gate.Holds(at,2)) continue;
                    if(!NavMesh.SamplePosition(at,out var g,1,NavMesh.AllAreas) || !Way(Here,g.position)) continue;
                    if(Flat(Here,at)>4.5f) { yield return Go(at,4,false); if(!ok) continue; }
                    for(int q=0;q<4 && !placed;q++) { no=host.CheckPlace(rule,host.land.Rest(at),face+q*90); if(no==null) { no=host.Build(Me,id,at,face+q*90); placed=no==null; if(placed && Far) { yield return Heed(3.2f); placed=host.Buildings.Any(b=>b.Rule.id==id && b.Lot==host.Abode); if(!placed) no=host.Notice; } } }
                }
                Tell($"build {id}: {(placed?"marked":no)}"); if(!placed) { First("noplace"+id,$"no place for {id}: {no}"); yield return Earn(Coins+50); yield break; }
                made=host.Buildings.LastOrDefault(b=>b.Rule.id==id && b.Lot==host.Abode);
            }
            for(int k=0;k<8 && made && made.Waits && made.Owed.Count>0;k++)
            {
                foreach(var c in made.Owed.ToArray()) yield return Have(c.item,c.n);
                yield return Go(made.Closest(Here),1.8f); if(host.Nearby()==made.transform) Touch(made.transform); yield return Heed(2.6f); yield return Wait(1);
            }
            for(float end=Time.time+500;made && (!made.Ready || made.Improving) && Time.time<end;) yield return Wait(3);
            Tell($"{id} {(r==null?made && made.Ready:host.Reached(r))} stands after {(Time.time-t)/60:0.0} min");
        }
        // Gets a material the way a man would: from the chest, with his hands, at the bench, for money.
        IEnumerator Have(Item i,int n)
        {
            n=Mathf.Min(n,40);
            if(host.Bag[i]>=n) yield break;
            if(host.Store[i]>0) yield return Fetch(i,n-host.Bag[i]);
            if(host.Bag[i]>=n) yield break;
            if(!host.Bag.Fits(i,n-host.Bag[i])) yield return Stow(i);
            SiteKind? from=i switch { Item.Wood=>SiteKind.Timber, Item.Stone=>SiteKind.Stone, Item.Ore=>SiteKind.Ore, Item.Coal=>SiteKind.Coal, Item.Clay=>SiteKind.Clay, Item.Oak=>SiteKind.Oak, _=>null };
            if(from is {} k) { yield return Gather(k,i,n); yield break; }
            int hand=Recipe(i,SiteKind.Hands);
            if(i==Item.Board && hand>=0)
            {
                while(host.Bag[i]<n && !over)
                {
                    int lots=Mathf.Min(n-host.Bag[i],8); yield return Gather(SiteKind.Timber,Item.Wood,lots*3); int had=host.Bag[i];
                    if(host.MakeByHand(Me,hand,lots) is {} no) { First("hand"+i,"by hand: "+no); break; }
                    yield return Heed();
                    for(float end=Time.time+400;host.Making!=null && Time.time<end;) yield return Wait(2);
                    if(host.Bag[i]==had) break;
                }
                yield break;
            }
            yield return ToMarket(); if(ok) { int at=GoodOf(i), want=n-host.Bag[i]; if(at>=0 && host.Market.Quote(at,true,Mathf.Min(want,Mathf.Max(1,host.Market.Goods[i])))>Coins) yield return Earn(Mathf.Min(400,Coins+want*20)); yield return ToMarket(); if(ok && at>=0 && host.Market.Goods[i]>0) yield return Buy(i,Mathf.Min(want,host.Market.Goods[i],host.Market.Remaining(at,true))); }
            if(host.Bag[i]<n) for(int q=0;q<host.farm.recipes.Length;q++) if(host.farm.recipes[q].product==i && host.sites.Any(s=>s.kind==host.farm.recipes[q].station && s.Lot==host.Abode)) { yield return Make(i,q,n); break; }
            if(host.Bag[i]<n) First("lacks"+i,$"cannot get {i} {n}, has {host.Bag[i]}");
        }
        IEnumerator Make(Item i,int recipe,int n=1)
        {
            if(recipe<0) { First("norecipe"+i,"no way to make "+i); yield break; }
            var r=host.farm.recipes[recipe]; int times=Mathf.Clamp(Mathf.CeilToInt(n/(float)r.count),1,10);
            foreach(var c in FarmConfig.CostOf(r)) yield return Have(c.item,c.n*times);
            var s=host.sites.FirstOrDefault(x=>x.kind==r.station && x.Lot==host.Abode); if(!s) { First("nostation"+r.station,$"{i} needs {r.station}"); yield break; }
            yield return Go(s.access.position,1.2f); bool made=host.Craft(Me,recipe,times); yield return Heed(2.6f);
            if(!made) { First("craft"+i,"cannot craft "+i); yield break; }
            int clean=0; double due=s.Shop.Finish; float began=Time.time;
            // He lends his own hands while it is made.
            for(float end=Time.time+600;s.Shop.Busy && Time.time<end;)
            {
                var b=host.Rhythm; if(b==null) { host.Tap(Me); yield return Wait(.5f); continue; }
                int way=Rhythm.Way(b.Age); if(way>b.last && way>0 && Mathf.Abs(Rhythm.Place(b.Age)-b.Middle(way))<b.Half*.5f) { int had=b.Hits; host.Tap(Me); if(b.Hits>had) clean++; } yield return null;
            }
            First("hands"+r.station,$"hands at {r.station}: {clean} clean blows in {Time.time-began:0.0} s");
            yield return Wait(1); if(host.Bag[i]==0 && host.Store[i]>0) yield return Fetch(i,n);
            First("made"+i,"made "+i);
        }

        // ------------------------------------------------------------ business and games
        IEnumerator Business()
        {
            var own=host.Firms.places.Where(p=>host.Mine(host.StateOf(p))).ToArray();
            foreach(var p in own)
            {
                doing="business"; var d=host.StateOf(p); if(d.till<40 && !d.broken && d.stock>=p.daily) continue;
                if(d.broken) foreach(var c in p.mend) yield return Have(c.item,c.n);
                else if(d.stock<p.daily*2) yield return Have(p.need,p.daily*3);
                doing="business"; yield return To(host.NeighbourNamed(p.keeper)); if(!ok) continue;
                if(d.broken) host.Business(Me,FirmAct.Repair,p); host.Business(Me,FirmAct.Supply,p); host.Business(Me,FirmAct.Collect,p); yield return Heed(1.2f);
            }
            if(own.Length>=host.Firms.most) yield break;
            var next=host.Firms.places.Where(p=>host.StateOf(p).name=="").OrderBy(p=>host.PriceOf(p)).FirstOrDefault();
            if(next!=null && Coins>=host.PriceOf(next)+60) { yield return To(host.NeighbourNamed(next.keeper)); if(ok) { bool got=host.Business(Me,FirmAct.Buy,next); yield return Heed(1.8f); if(Far) got=host.Mine(host.StateOf(next)); Tell($"buys {next.id} for {host.PriceOf(next)}: {got}"); } }
        }
        IEnumerator Tavern(Side side)
        {
            doing="games"; var n=host.folk.Where(x=>x && x.isActiveAndEnabled && host.Gambles(x)).OrderBy(x=>Flat(x.transform.position,Here)).FirstOrDefault(); if(!n) { First("notavern","nowhere to play"); yield break; }
            yield return To(n); if(!ok) yield break;
            int had=Coins, rounds=0;
            for(;rounds<12 && Coins>=10;rounds++)
            {
                if(rounds%2==0) { if(!host.Gamble(Me,GameAct.Dice,n,5)) break; yield return Heed(); }
                else { if(!host.Gamble(Me,GameAct.Deal,n,5)) break; yield return Heed(); for(int k=0;k<8 && S.luck.Plays;k++) { host.Gamble(Me,GameRules.Count(S.luck.mine)<16?GameAct.Hit:GameAct.Stand,n); yield return Heed(); yield return Wait(.6f); } }
                yield return Wait(1.5f);
            }
            Tell($"{rounds} rounds at {n.called}: {Coins-had} coins");
            var p=Station(); yield return AtStation(p); if(!ok) yield break; had=Coins;
            for(int k=0;k<3;k++) host.Gamble(Me,GameAct.Bet,host.NeighbourNamed(p.keeper),k%GameRules.horses*100000+5);
            yield return Wait(200); Tell($"three bets on horses: {Coins-had} coins");
        }

        // ------------------------------------------------------------ who lives how
        IEnumerator Life()
        {
            yield return Wait(1);
            // The hint line and the first chest are what every newcomer sees.
            if(Far && host.Abode<0) yield return Settle();
            yield return Chest(_=>{ foreach(var i in new[]{Item.Axe,Item.Food,Item.Bow,Item.Arrow}) if(host.Store[i]>0) host.Transfer(Me,i,false,Mathf.Min(host.Store[i],i==Item.Arrow?20:5)); });
            Tell("dressed: "+Inside(host.Bag));
            if(role=="tale") { yield return Story(); End(); yield break; }
            if(role=="survey") { yield return Surveyor(); End(); yield break; }
            var courses=new Queue<Course>(role switch { "scholar"=>new[]{Course.Supply,Course.Trade,Course.Administration}, "envoy"=>new[]{Course.Diplomacy}, "warrior" or "rival"=>new[]{Course.Tactics}, "trader"=>new[]{Course.Trade}, _=>Array.Empty<Course>() });
            for(int turn=0;!over;turn++)
            {
                float t=Time.time;
                if(host.Hour is <6 or >=22 && role is not ("courier" or "warrior" or "rival" or "gambler" or "digger" or "angler")) yield return Sleep();
                yield return Care(); if(host.Market56) yield return Property();
                if(host.Bag[Item.Food]<3 && Coins>15) { yield return ToMarket(); if(ok) yield return Buy(Item.Food,Mathf.Min(6,Coins/5)); }
                if(turn%3==1) yield return Shelves();
                switch(role)
                {
                    case "farmer": yield return Farm(); if(turn%4==3) yield return Errands(); break;
                    case "builder": yield return Homestead(); if(Coins<60) yield return Earn(80); break;
                    case "trader": if(Coins<40) yield return Earn(90); yield return Haul(); if(!ok) yield return Errands(); yield return Business(); if(Coins>200 && courses.Count>0) yield return Study(courses.Dequeue()); break;
                    case "courier":
                        if(turn==0) yield return Race();
                        yield return Letter(S.runs%4==3?1:0); yield return Mounts(); break;
                    case "hunter": if(host.Bag[Item.Bow]==0) { if(Coins<70) yield return Earn(80); yield return ToMarket(); if(ok) yield return Buy(Item.Bow,1); } if(host.Bag[Item.Arrow]<6 && Coins>30) { yield return ToMarket(); if(ok) yield return Buy(Item.Arrow,8); } yield return Hunt(); if(turn%3==2) yield return SellAll(Item.Hide,Item.Leather); if(turn%4==3) yield return Errands(); break;
                    case "warrior": case "rival":
                        if(Coins>110 && host.Bag[Item.Sabre]==0) { yield return ToMarket(); if(ok) yield return Buy(Item.Sabre,1); }
                        else if(Coins>150 && host.Bag[Item.Armour]==0) { yield return ToMarket(); if(ok) yield return Buy(Item.Armour,1); }
                        if(host.Campaign.stage==March.Called) yield return War();
                        if(falls>=3 && host.Bag[Item.Sabre]==0) yield return Earn(120);
                        if(Coins>200 && courses.Count>0) yield return Study(courses.Dequeue());
                        yield return Battle(); if(turn%3==2) yield return Office(); break;
                    case "scholar": case "envoy":
                        if(courses.Count>0) yield return Study(courses.Dequeue()); else if(host.MyRank==null) yield return Office(); else { yield return Errands(); yield return Envoy(); } break;
                    case "gambler": yield return Earn(60); yield return Tavern(host.MySide); break;
                    case "angler": yield return Fish(); if(turn%2==1) { yield return SellAll(Item.Fish,Item.BigFish,Item.Hide); yield return Deliver(); } break;
                    case "smith": yield return Craftsman(); break;
                    case "keeper": yield return Shopkeeper(); break;
                    case "digger": yield return Treasure(); break;
                    case "chief": yield return Errands(); yield return Round(); yield return Homestead(); yield return Founding(); break;
                    // Only what the line on the screen says.
                    case "novice": yield return Errands(); yield return Round(); yield return Letter(0); yield return Battle(); yield return Homestead(); break;
                    default: Tell("no such role"); End(); yield break;
                }
                if(Time.time-t<2) yield return Wait(10);
                if(turn%6==5) Tell($"turn {turn} earned {earned} reputation {host.Reputation:0} satiety {host.Hero.Satiety:0} health {host.Hero.Health:0}");
            }
        }
        // ------------------------------------------------------------ the other ways to live
        Vector3 pier; bool knows; int caught; float fed;
        IEnumerator Fish()
        {
            doing="fishing"; detours=0;
            if(host.Bag[Item.Rod]==0) { yield return Have(Item.Wood,3); int rod=Recipe(Item.Rod,SiteKind.Hands); var no=host.MakeByHand(Me,rod,1); for(float end=Time.time+200;host.Making!=null && Time.time<end;) yield return Wait(1); yield return Heed(1); if(host.Bag[Item.Rod]==0) { First("norod","no rod: "+(no ?? host.Notice)); yield return Earn(40); yield break; } First("rod","made a rod"); }
            if(host.Bag[Item.Crumbs]<14 && host.Bag[Item.Food]>3) { host.MakeByHand(Me,Recipe(Item.Crumbs,SiteKind.Hands),3); for(float end=Time.time+200;host.Making!=null && Time.time<end;) yield return Wait(1); yield return Heed(1); }
            if(!knows)
            {
                float best=9999;
                for(float far=10;far<520 && best>far;far+=12) for(int a=0;a<360;a+=12)
                {
                    var p=host.land.Rest(Here+Quaternion.Euler(0,a,0)*Vector3.forward*far); if(Mathf.Abs(p.x)>990 || Mathf.Abs(p.z)>990 || !NavMesh.SamplePosition(p,out var g,2,NavMesh.AllAreas) || host.Wet(g.position)) continue;
                    for(int b=0;b<360;b+=45) if(host.Shore(g.position,Quaternion.Euler(0,b,0)*Vector3.forward,out _) && far<best && (Way(Here,g.position) || Route(Here,g.position).Count>0)) { best=far; pier=g.position; knows=true; break; }
                }
                if(!knows) { First("nowater","no water to fish in"); yield return Earn(60); yield break; } Tell($"fishes at {pier}, {best:0} m from here");
            }
            yield return Go(pier,.5f,true); if(!ok) { knows=false; yield break; }
            host.Equip(Me,Item.Rod); yield return Heed(); int n0=host.Bag[Item.Fish], b0=host.Bag[Item.BigFish]; float t=Time.time;
            for(float until=Time.time+420;Time.time<until && !host.Helpless && host.Bag.Fits(Item.Fish,2);)
            {
                if(Asked) { yield return Reply(); host.Equip(Me,Item.Rod); yield return Heed(); }
                if(host.Line==null)
                {
                    for(int b=0;b<360;b+=45) if(host.Shore(Here,Quaternion.Euler(0,b,0)*Vector3.forward,out _)) { host.player.transform.rotation=Quaternion.Euler(0,b,0); break; }
                    if(host.Bag[Item.Crumbs]>7 && Time.time>fed) { fed=Time.time+240*Mathf.Max(1,Time.timeScale); host.Chum(Me); yield return Heed(); First("chum","feeds the water: "+host.Notice); }
                    host.Angle(Me,true); yield return Heed(1); host.Angle(Me,false); if(host.Line==null) { First("noline","the line is not cast: "+host.Notice); knows=false; break; }
                }
                var l=host.Line; if(l==null) { yield return null; continue; }
                if(l.stage==Cast.Bite) { host.Angle(Me,true); yield return Heed(.3f); }
                else if(l.stage==Cast.Reel) { bool pull=l.tension<.55f; if(pull!=l.holds) host.Angle(Me,pull); }
                yield return null;
            }
            if(host.Line!=null) { host.Equip(Me,Item.Count); yield return Heed(); }
            caught+=host.Bag[Item.Fish]-n0+host.Bag[Item.BigFish]-b0; Tell($"fishing {(Time.time-t)/60:0.0} min: fish {host.Bag[Item.Fish]-n0}, big {host.Bag[Item.BigFish]-b0}");
        }
        // Makes what is worth most over its materials at the stations he has.
        IEnumerator Craftsman()
        {
            doing="craft"; var stations=host.sites.Where(x=>x && x.isActiveAndEnabled && x.Lot==host.Abode).Select(x=>x.kind).Append(SiteKind.Hands).ToHashSet();
            if(!stations.Contains(SiteKind.Forge)) { if(Coins<30) yield return Earn(60); foreach(var id in new[]{"Bench","Forge"}) if(!host.Buildings.Any(b=>b.Lot==host.Abode && b.Rule.id==id && b.Ready)) { yield return Raise(id,0,null); break; } yield break; }
            if(host.Bag[Item.Pick]==0) { yield return ToMarket(); if(ok) yield return Buy(Item.Pick,1); }
            var list=host.farm.recipes.Select((r,i)=>(r,i)).Where(x=>stations.Contains(x.r.station) && host.Worth(x.r.product)>0 && x.r.level<=host.Level(host.Hero,Skill.Crafting) && FarmConfig.CostOf(x.r).All(c=>c.item is Item.Wood or Item.Ore or Item.Coal or Item.Stone or Item.Clay or Item.Ingot or Item.Board or Item.Steel))
                .OrderByDescending(x=>(x.r.count*host.Worth(x.r.product)-FarmConfig.CostOf(x.r).Sum(c=>c.n*host.Worth(c.item)*.5f))/(x.r.hours+.4f)).ToArray();
            if(list.Length==0) { yield return Earn(Coins+40); yield break; }
            // What somebody has ordered goes first, the dearest work before the others.
            var order=list.Select(x=>(x,w:host.Wishes.Where(w=>!host.Mine(w) && w.Left>0 && w.item==x.r.product.ToString()).OrderByDescending(w=>w.Left*w.coins).FirstOrDefault())).Where(x=>x.w!=null).OrderByDescending(x=>x.w.Left*x.w.coins).FirstOrDefault();
            var pick=order.w!=null?order.x:list[made0++%Mathf.Min(3,list.Length)]; float t=Time.time; int had=Coins; if(order.w!=null) Tell($"works on the order {order.w.item} {order.w.Left} at {order.w.coins} for {order.w.name}");
            yield return Make(pick.r.product,pick.i,order.w!=null?Mathf.Min(order.w.Left,pick.r.count*4):pick.r.count*4); if(host.Store[pick.r.product]>0) yield return Fetch(pick.r.product,host.Store[pick.r.product]);
            int n=host.Bag[pick.r.product]; yield return SellAll(pick.r.product); yield return Deliver();
            Tell($"craft {pick.r.product}: had {n}, left {host.Bag[pick.r.product]}, coins {Coins-had} in {(Time.time-t)/60:0.0} min");
        }
        int made0;
        Venue Mine()=>host.Venues.FirstOrDefault(v=>v.At && v.Lot==host.Abode && v.Kind==SiteKind.Shop);
        IEnumerator Shopkeeper()
        {
            doing="shop"; var v=Mine();
            if(v==null) { if(Coins<30) yield return Earn(60); yield return Raise("Shop",0,null); if(Mine()==null) yield return Homestead(); yield break; }
            // One of the family stands at the counter.
            if(!host.Household.Any(r=>r.job==SiteKind.Shop)) foreach(var kin in host.Household) { yield return Go(kin.transform.position,4); if(host.Command(Me,kin,"Shop")) { yield return Heed(2); Tell($"{kin.Name} keeps the counter: {kin.job}"); break; } }
            yield return Gather(SiteKind.Timber,Item.Wood,30); int hand=Recipe(Item.Board,SiteKind.Hands); if(host.MakeByHand(Me,hand,5)==null) { yield return Heed(); for(float end=Time.time+300;host.Making!=null && Time.time<end;) yield return Wait(2); }
            yield return ToMarket(); if(ok && Coins>40) foreach(var i in new[]{Item.Food,Item.Bandage,Item.Arrow}) { int at=GoodOf(i), n=Mathf.Min(4,host.Market.Goods[i]); if(at>=0 && n>0 && host.Market.Quote(at,true,n)<Coins*.3f) yield return Buy(i,n); } yield return Peddle();
            yield return Chest(_=>{ for(int i=0;i<(int)Item.Count;i++) if(Spare((Item)i)>0) host.Transfer(Me,(Item)i,true,Spare((Item)i)); });
            v=Mine(); if(v==null) yield break; yield return Go(v.At.Closest(Here),1.6f); int had=Coins;
            foreach(var i in Enumerable.Range(0,(int)Item.Count).Select(i=>(Item)i).Where(i=>host.Store[i]>0 && host.Sells(v,i)).OrderByDescending(i=>host.Worth(i)*host.Store[i]).Take(host.ShelvesOf(v)).ToArray()) { if(v.Of(i) is {} w && w.price==host.Expected(v,i)) continue; var no=host.Counter(Me,v,Ledger.Put,i,i==Item.Food?10:0,host.Expected(v,i)); yield return Heed(); if(no!=null) First("shelf"+i,"shelf: "+no); }
            v=Mine(); if(v!=null && v.Data.till>0) { host.Counter(Me,v,Ledger.Take); yield return Heed(1); }
            if(v!=null) Tell($"shop: shelves {string.Join(" ",v.Data.shelves.Select(w=>w.item+":"+w.has+"@"+w.price))}, guests {v.Data.guests}, fame {v.Data.fame:0}, took {Coins-had}");
        }
        IEnumerator Treasure()
        {
            doing="treasure"; if(host.Bag[Item.Pick]+host.Bag[Item.SteelPick]==0) { yield return Earn(70); yield return ToMarket(); if(ok) yield return Buy(Item.Pick,1); if(!ok) yield return Wait(60); yield break; }
            var b=host.Packs.Where(x=>x && x.Hoard && HamletServer.RelicIn(x)<0).OrderBy(x=>Flat(x.transform.position,Here)).FirstOrDefault();
            if(!b) { yield return Gather(SiteKind.Stone,Item.Stone,30); yield return SellAll(Item.Stone,Item.Wood); yield return Deliver(); yield break; }
            int had=Coins; float t=Time.time; var at=b.transform.position; yield return Go(at,1.3f); if(!ok) yield break; if(!b) { Tell("somebody was at the treasure before him"); yield break; }
            yield return Face(b.transform); bool dug=b.Buried; if(dug) Touch(b.transform);
            for(float end=Time.time+120;b && b.Buried && Time.time<end && !host.Helpless;) { if(Foe(8) is {} f) { yield return Fight(f); yield return Go(at,1.3f); if(b) { yield return Face(b.transform); Touch(b.transform); } } host.MoveIntent(Me,Vector3.zero,false); yield return null; }
            if(b && !b.Buried) { yield return Face(b.transform); Touch(b.transform); yield return Heed(1); }
            Tell($"treasure at {at}: {(Coins>had?"+"+(Coins-had)+" coins":"nothing")} in {(Time.time-t)/60:0.0} min, bag {Inside(host.Bag)}"); yield return SellAll(Item.Steel,Item.Powder,Item.Bullet,Item.Glass,Item.Nails,Item.Mead);
        }
        IEnumerator Founding()
        {
            doing="community"; if(host.MyRealm!=null) { First("realm","in the community "+host.MyRealm.name); yield break; }
            if(host.Realms.Length>0) { host.Govern(Me,RealmAct.Ask,host.Realms[0].id); yield return Heed(1); yield break; }
            if(host.FoundLock is {} no) { First("foundlock","community: "+no); yield break; }
            if(Coins<1500) { First("foundcoins","community needs 1500 coins, has "+Coins); yield break; }
            host.Govern(Me,RealmAct.Found,"Вільна громада",1); yield return Heed(1.5f); Tell("founds a community: "+(host.MyRealm?.name ?? host.Notice));
        }
        // Does what the story asks, step by step, and nothing else.
        IEnumerator Story()
        {
            int seen=-1, tries=0; float since=Time.time, began=Time.time; string key="";
            while(!over && host.TaleNow is {} s)
            {
                if(host.MyTale.step!=seen) { if(seen>=0) Tell($"STORY {key} done in {(Time.time-since)/60:0.0} min, tries {tries}"); seen=host.MyTale.step; key=s.key; since=Time.time; tries=0; }
                if(++tries>12) { Tell($"STORY STUCK at {key}: {host.TaleText()}"); yield break; }
                if(host.Hour is <6 or >=22) yield return Sleep();
                yield return Care(); if(host.OwnGoal && (S.own>=2 || Coins>=host.OwnNeed(host.MySide))) yield return Mounted(); doing="story "+key;
                switch(key)
                {
                    case "bread": yield return Fetch(Item.Food,3); break;
                    case "eat": host.Consume(Me,Item.Food); yield return Wait(20); break;
                    case "wood": yield return Gather(SiteKind.Timber,Item.Wood,host.Bag[Item.Wood]+5); break;
                    case "sow": yield return Farm(); break;
                    case "make": { int r=Recipe(Item.Board,SiteKind.Hands); if(host.Bag[Item.Wood]<3) yield return Fetch(Item.Wood,6); var no=host.MakeByHand(Me,r,1); if(no!=null) Tell("by hand: "+no); for(float end=Time.time+120;host.Making!=null && Time.time<end;) yield return null; break; }
                    case "ride": case "letter": if(S.lesson<2) { host.Equip(Me,Item.Horse); yield return Wait(2); } if(S.lesson==1) { var p0=Here; yield return Go(host.land.Rest(host.trader.access.position),3,true,()=>S.lesson>1 || Flat(p0,Here)>260); } yield return AtStation(Station()); yield return Wait(2); if(S.lesson>=3) yield return Letter(0); break;
                    case "nag": yield return Mounted(); break;
                    case "ruler": yield return To(Man(host.Houses.First(h=>h.Rule.id==HamletServer.Ruler(host.MySide)))); if(ok) { var n=Man(host.Houses.First(h=>h.Rule.id==HamletServer.Ruler(host.MySide))); Say(Parley.Greet,n); Say(Parley.Talk,n); yield return Wait(2); Say(Parley.Leave,n); } break;
                    case "errand": if(host.Market56) yield return First56(); else yield return Errands(); break;
                    case "sell": if(new[]{Item.Wood,Item.Grain,Item.Hide}.All(i=>host.Bag[i]==0)) yield return Fetch(Item.Wood,6); yield return ToMarket(); if(ok) foreach(var i in new[]{Item.Wood,Item.Grain,Item.Board,Item.Food}) if(host.TaleNow?.key=="sell" && host.Bag[i]>0) { yield return Sell(i); yield return Wait(1.5f); } break;
                    case "bandage": yield return ToMarket(); if(ok) { yield return Buy(Item.Bandage,1); if(!ok) yield return Earn(40); } break;
                    case "study": yield return AtClerk(); if(ok) { if(host.Studying==null) host.Attend(Me,Lecture.Enrol,(int)Course.Supply); yield return Wait(1); host.Attend(Me,Lecture.Heard); } break;
                    case "hunt": yield return Hunt(); break;
                    case "band": case "flag": yield return Battle(); break;
                    case "way": yield return To(Man(host.Houses.First(h=>h.Rule.id==HamletServer.Ruler(host.MySide)))); host.Stabling(Me,HorseAct.Tale,-1,1+dice.Next(5)); break;
                    default: if(host.TaleSpot() is {} at) yield return Go(at,1.8f); break;
                }
                yield return Wait(1.5f);
            }
            Tell($"STORY OVER in {(Time.time-began)/60:0.0} min, coins {Coins}, way {host.MyTale.way}");
        }
        // What lies how far from the first door of every country.
        IEnumerator Surveyor()
        {
            string Far(Vector3 from,Vector3 to) { if(Way(from,to=Ground(to))) return $"{Length():0}"; var r=Route(from,to); return r.Count==0?"NOWAY":$"~{Flat(from,to):0}{(r.Any(k=>k<host.GetComponent<Ferry48>().banks.Length)?" ferry":"")}"; }
            foreach(var side in HamletServer.States5) for(int k=0,done=0;k<host.land.lots.Length && done<2;k++)
            {
                var l=host.land.lots[k]; if(l.side!=side) continue; done++;
                var at=host.land.Rest(new Vector3(l.gate.x,0,l.gate.y));
                var words=new List<string>();
                foreach(var kind in new[]{SiteKind.Timber,SiteKind.Stone,SiteKind.Ore,SiteKind.Coal,SiteKind.Clay,SiteKind.Berries}) { var s=host.sites.Where(x=>x && x.kind==kind && x.Lot<0).OrderBy(x=>Flat(x.access.position,at)).FirstOrDefault(); words.Add($"{kind} {(s?Far(at,s.access.position):"none")}"); }
                int tree=host.Woods.Near(at,300); words.Add("tree "+(tree<0?"none":Far(at,host.Woods.Place(tree))));
                words.Add("market "+Far(at,host.trader.access.position)); words.Add("clerk "+Far(at,host.office.access.position));
                var p=host.Firms.places.Where(x=>x.station).OrderBy(x=>Flat(host.SpotOf(x),at)).First(); words.Add($"station {p.id} "+Far(at,host.SpotOf(p)));
                var ruler=host.Houses.First(h=>h.Rule.id==HamletServer.Ruler(side)); words.Add("ruler "+(Man(ruler) is {} m?Far(at,m.transform.position):"nobody"));
                var lair=host.Wilds.places.Where(x=>!x.throne).OrderBy(x=>Flat(host.SpotOf(x),at)).First(); words.Add($"holding {lair.id} "+Far(at,host.SpotOf(lair)));
                Tell($"SURVEY {side} lot {k} {l.name} at {at}: "+string.Join(", ",words)); yield return null;
            }
            foreach(var n in host.folk) if(n && n.isActiveAndEnabled) { var p=n.transform.position; float g=host.land.Rest(p).y; if(Mathf.Abs(g-p.y)>1.5f) Tell($"HEIGHT {n.called} of {n.home} stands at {p}, ground {g:0.0}"); }
            foreach(var h in host.Houses) if(!Man(h)) Tell("EMPTY house "+h.Rule.id);
        }
        IEnumerator Mounts()
        {
            var h=host.HorseOf(host.Hero); int first=h==null?-1:Array.IndexOf(S.horses,h); var p=Station(); int i=Array.IndexOf(host.Firms.places,p);
            var line=host.Horses.lines.FirstOrDefault(l=>(int)l.rank==1 && host.Stocked(l,p));
            bool saddle=S.horses.Any(x=>x.Here && (int)host.Horses.Of(x.line).rank>=1);
            if(!saddle && line!=null && Coins>=host.HorsePrice(line,p.side,host.MySide)+host.BrandCost(new HorseData{line=line.id})+host.Horses.week[line.tier]+host.Horses.licence+20)
            {
                yield return AtStation(p); if(!ok) yield break;
                if((S.licences>>(int)p.side&1)==0 && !host.Stabling(Me,HorseAct.Licence,i)) { First("nolicence","licence refused"); yield break; }
                yield return Heed(1);
                if(host.OwnedHorses(host.Hero)>=S.stalls) { int weak=Array.FindIndex(S.horses,x=>x.Here && !x.lent && (int)host.Horses.Of(x.line).rank==0); First("stalls","the stable is full: "+S.stalls); if(weak<0 || !host.Stabling(Me,HorseAct.Sell,i,weak)) yield break; yield return Heed(1); }
                if(host.Stabling(Me,HorseAct.Buy,i,Array.IndexOf(host.Horses.lines,line))) { yield return Heed(1); int k=S.horses.Length-1; host.Stabling(Me,HorseAct.Register,i,k); host.Stabling(Me,HorseAct.First,-1,k); First("saddle","saddle horse "+line.name); }
            }
            else if(first>=0 && Coins>20)
            {
                foreach(var a in new[]{HorseAct.Heal,HorseAct.Shoe,HorseAct.Tack}) if(host.MendCost(h,a)>=2 && (a==HorseAct.Heal?h.health<.7f:a==HorseAct.Shoe?h.shoes<.4f:h.tack<.4f)) { yield return AtStation(p); if(ok) host.Stabling(Me,a,i,first); }
                if(host.Bag[Item.Grain]<6) { yield return ToMarket(); if(ok) yield return Buy(Item.Grain,10); }
            }
        }
    }

    public sealed partial class HamletServer
    {
        // Only for reading: whom the hero may strike and how many tasks he has done.
        internal bool CareerFoe(Prey p)=>MayStrike(Hero,p);
        internal int CareerDone=>mine.done;
    }
}
