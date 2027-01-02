using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Conclusion.AI;

namespace Conclusion.World
{
    // Saving and restoring the world.
    public sealed partial class HamletServer
    {
        [Header("Saving, LOGIC: every 5 minutes and after important operations")]
        public float autosaveSeconds=300, soonSeconds=4;
        public bool Restored { get; private set; }
        public DateTime? SavedAt { get; private set; }
        public string SaveProblem { get; private set; }
        SaveFiles files;
        string worldId;
        bool locked, leaving;
        float nextSave=float.PositiveInfinity;

        SaveData OpenSave()
        {
            worldId=Guid.NewGuid().ToString("N");
            if(!SaveFiles.Automatic) return null;
            files=new SaveFiles(SaveFiles.Folder);
            nextSave=Time.unscaledTime+autosaveSeconds;
            SaveData data=null;
            try { data=files.Read(out var problem,out locked); SaveProblem=problem; }
            catch(Exception e) { Debug.LogException(e); SaveProblem="Не вдалося прочитати збереження"; locked=true; }
            if(data==null && SaveProblem!=null)
            {
                // The unreadable file stays on the disk. A new world must not overwrite it.
                if(!locked) try { files.SetAside(); } catch(Exception e) { Debug.LogException(e); locked=true; }
                Report(SaveProblem+(locked?"  •  цю гру не буде збережено":"  •  почато нову гру"));
            }
            return data;
        }

        void AfterLoad(SaveData data)
        {
            if(data==null) return;
            Restored=true;
            Report((SaveProblem==null?"Гру відновлено":"Відновлено з резервної копії")+"  •  день "+(Days+1));
        }

        // Important operations ask for a save. Several in a row become one.
        internal void SaveSoon()
        {
            if(files!=null) nextSave=Mathf.Min(nextSave,Time.unscaledTime+soonSeconds);
        }

        void KeepTick()
        {
            if(Time.unscaledTime>=nextSave) WriteNow();
        }

        public bool Save(string sender)
        {
            if(!IsServer || sender!=Owner || files==null) return false;
            return WriteNow();
        }

        bool WriteNow()
        {
            nextSave=Time.unscaledTime+autosaveSeconds;
            if(files==null || locked || leaving || Choosing || scheduler==null) return false;
            try
            {
                files.Write(Capture());
                try { files.MarkDay(); } catch(Exception x) when(x is System.IO.IOException or UnauthorizedAccessException) { Debug.LogWarning("No mark: "+x.Message); }
                SavedAt=DateTime.Now;
                SaveProblem=null;
                return true;
            }
            catch(Exception e)
            {
                Debug.LogException(e);
                SaveProblem="Не вдалося зберегти";
                Report(SaveProblem);
                return false;
            }
        }

        public bool CanSave => files!=null && !locked;

        public bool NewGame(string sender)
        {
            if(!IsServer || sender!=Owner) return false;
            try { files?.SetAside(); }
            catch(Exception e)
            {
                Debug.LogException(e);
                Report("Не вдалося відкласти стару гру");
                return false;
            }
            Link.Close();
            leaving=true;
            SceneManager.LoadScene(gameObject.scene.name);
            return true;
        }

        public string[] Marks()
        {
            try { return files?.Marks() ?? Array.Empty<string>(); } catch(Exception e) when(e is System.IO.IOException or UnauthorizedAccessException) { return Array.Empty<string>(); }
        }
        // The world goes back to a copy. A server without a screen opens again by itself.
        internal string GoBack(string name)
        {
            if(files==null) return "Збереження вимкнено";
            try { if(!files.Return(name)) return "Такої копії немає або її пошкоджено"; }
            catch(Exception e) { Debug.LogException(e); return "Не вдалося повернути копію"; }
            leaving=true;
            StartCoroutine(Again());
            return null;
        }
        System.Collections.IEnumerator Again()
        {
            yield return new WaitForSecondsRealtime(1);
            Link.Close();
            yield return new WaitForSecondsRealtime(.5f);
            SceneManager.LoadScene(gameObject.scene.name);
        }

        void OnApplicationQuit() => WriteNow();
        // A phone may end a game that has gone to the background without another word.
        void OnApplicationPause(bool away) { if(away && Application.isMobilePlatform) WriteNow(); }

        // ------------------------------------------------------------ world to data
        static Amount[] List(Func<Item,double> count)
        {
            var list=new List<Amount>();
            for(var i=(Item)0;i<Item.Count;i++) if(count(i)>0) list.Add(new Amount{item=i.ToString(),n=count(i)});
            return list.ToArray();
        }
        static void Each(Amount[] list,Action<Item,double> act)
        {
            foreach(var a in list) if(Known(a.item,out var i)) act(i,a.n);
        }
        public static bool Known(string name,out Item item)
            => Enum.TryParse(name,out item) && Enum.IsDefined(typeof(Item),item) && item!=Item.Count;
        static SkillData Pack(Worker w)=>new(){farming=w.xp[(int)Skill.Farming],mining=w.xp[(int)Skill.Mining],survival=w.xp[(int)Skill.Survival],shooting=w.xp[(int)Skill.Shooting],
            crafting=w.xp[(int)Skill.Crafting],melee=w.xp[(int)Skill.Melee],trade=w.xp[(int)Skill.Trade],drill=w.drill,drillDay=w.drillDay,unfinished=List(i=>w.fraction[(int)i])};
        static void Unpack(SkillData s,Worker w)
        {
            w.xp[(int)Skill.Farming]=s.farming; w.xp[(int)Skill.Mining]=s.mining; w.xp[(int)Skill.Survival]=s.survival; w.xp[(int)Skill.Shooting]=s.shooting;
            w.xp[(int)Skill.Crafting]=s.crafting; w.xp[(int)Skill.Melee]=s.melee; w.xp[(int)Skill.Trade]=s.trade; w.drill=s.drill; w.drillDay=s.drillDay;
            Each(s.unfinished,(i,n)=>w.fraction[(int)i]=n);
        }

        internal SaveData Capture()
        {
            var view=player.GetComponent<PlayerView>();
            var d=new SaveData{saveVersion=SaveData.Current,worldId=worldId,timestamp=DateTime.UtcNow.ToString("o"),seed=worldSeed,seconds=Seconds,pace=multiplier,
                bag=List(i=>Bag[i]),store=List(i=>common[i]+Stolen(i)),home=HomeLot+1,raid=raid,study=study,market=Market.Capture(),
                plots=CapturePlots(),estates=CaptureEstates(),
                sites=CaptureSites(true),
                animals=Array.ConvertAll(wild,p=>p.Capture(p.name+" "+Array.IndexOf(wild,p))),
                hero=new HeroData{at=SavePosition48(player.transform),turn=player.transform.eulerAngles.y,yaw=view?view.yaw:0,pitch=view?view.pitch:19,
                    health=Health,downed=Downed,downFor=DownFor,hand=InHand==Item.Count?"":InHand.ToString(),skills=Pack(hero),worn=Hero.wears,armour=Hero.ArmourLeft,load=Load,fresh=Hero.Fresh,freshGain=Hero.FreshGain,full=Hero.Full,satiety=Hero.Satiety,keen=Hero.Keen,tools=Hero.Tools,stable=Hero.Stable.Copy(),side=(byte)Hero.Side,
                    gathered=HasGathered,traded=HasTraded,sold=HasSold,hunted=HasHunted}};
            CaptureQuests(d);
            CaptureBuildings(d);
            d.furnished=furnished;
            d.rungs=yardRungs;
            d.guests=CaptureGuests();
            d.packs=CapturePacks();
            d.kindled=kindled;
            d.folk=CaptureFolk(ties);
            d.folk.ranks=CaptureRanks();
            d.venues=CaptureVenues();
            d.war=CaptureWar();
            d.catches=records; d.trophies=trophies; d.legendOver=legendOver;
            d.realms=CaptureRealms();
            d.states=CaptureStates();
            d.realty=realty;
            d.family=Array.ConvertAll(family,Portray);
            return d;
        }
        PersonData Portray(Relative r)
        {
            var q=r.Brain.Orders;
            var order=q.Get(Kind.Forced) ?? q.Get(Kind.Situational);
            var s=r.State;
            var data=new PersonData{id=r.id,called=r.called ?? "",estate=r.Lot+1,look=r.Look,woman=r.feminine,job=r.job.ToString(),order=order==null?"":order.TargetId,at=SavePosition48(r.transform),turn=r.transform.eulerAngles.y,
                post=order?.Target is MoveTarget m?m.Post:default,satiety=s.Satiety,energy=s.Energy,health=s.Health,social=s.SocialNeed,
                asleep=s.ActivityMode==NPCActivityMode.Sleeping,lastTalk=r.LastTalk,collected=r.Collected,skills=Pack(r.Skills),
                learns=r.Learns?.ToString() ?? "",learnLeft=r.Learns==null?0:r.LearnLeft,learnTo=r.Learns==null?0:r.LearnTo,before=r.Before?.ToString() ?? ""};
            Describe(r,data);
            return data;
        }

        // ------------------------------------------------------------ data to world
        void Restore(SaveData d)
        {
            Restored56=!Visiting;
            worldId=d.worldId;
            worldSeed=d.seed;
            Seconds=nextTick=lastDecision=d.seconds;
            multiplier=Array.Exists(new[]{farm.normal,farm.fast,farm.faster},v=>v==d.pace)?d.pace:farm.normal;
            furnished=d.furnished;
            ReadRealty(d.realty);
            RestoreEstates(d.estates);
            if(!Visiting && EstateAt(d.home-1) is {} home && home.Owner==Owner)
            {
                HomeLot=d.home-1;
                Store=home.Store;
            }
            RestoreBuildings(d);
            yardRungs=d.rungs;
            common.Grow(StageSlots(StageOf(yardRungs)));
            FillEstates(d.estates);
            study=Revive(d.study);
            Apply(Hero);
            Fill(Bag,d.bag);
            Fill(common,d.store);
            Market.Restore(d.market);
            RestoreCrafts(d);
            RestorePlots(d.plots);
            RestoreSites(d.sites);
            foreach(var a in d.animals) Array.Find(wild,p=>p.name+" "+Array.IndexOf(wild,p)==a.id)?.Restore(a);

            RestoreQuests(d);
            RestoreGuests(d);
            RestorePacks(d.packs);
            kindled=d.kindled;
            RestoreFolk(d.folk);
            RestoreVenues(d.venues);
            RestoreRealms(d.realms);
            RestoreStates(d.states);
            RestoreWar(d.war);
            RestoreCatches(d.catches); RestoreTrophies(d.trophies,d.legendOver);
            raid=d.raid;

            var h=d.hero;
            player.enabled=false;
            player.transform.SetPositionAndRotation(h.at+Vector3.up*.03f,Quaternion.Euler(0,h.turn,0));
            player.enabled=true;
            Physics.SyncTransforms();
            if(player.TryGetComponent<PlayerView>(out var view)) { view.yaw=h.yaw; view.pitch=h.pitch; }
            Health=h.health;
            if(h.downed) { Self.State=Life.Downed; Self.For=h.downFor; lying.Add(Self); }
            HasGathered=h.gathered; HasTraded=h.traded; HasSold=h.sold; HasHunted=h.hunted;
            Unpack(h.skills,hero);
            grip=Known(h.hand,out var held)?held:Item.Count;
            Hero.wears=h.worn;
            Hero.ArmourLeft=h.armour;
            Hero.Load=Mathf.Clamp01(h.load);
            Hero.Fresh=h.fresh;
            Hero.FreshGain=h.freshGain;
            Hero.Full=h.full;
            Hero.Satiety=Mathf.Clamp(h.satiety,0,100);
            Hero.Keen=h.keen;
            Hero.Tools=h.tools;
            Hero.Stable=(h.stable ?? new StableData()).Sound(Horses).Woken();
            Hero.Side=(Side)h.side;
            if(hunt) Hero.graceUntil=Time.time+hunt.graceSeconds;
        }

        static void Fill(Stock stock,Amount[] list)
        {
            for(var i=(Item)0;i<Item.Count;i++) stock.Take(i,stock[i]);
            Each(list,(i,n)=>
            {
                int left=(int)n;
                while(left>0 && !stock.Add(i,left)) left--;
            });
        }

        // Runs after the relative has a brain. An order that is no longer possible simply lapses.
        void Resume(Relative r,PersonData p)
        {
            Unpack(p.skills,r.Skills);
            r.LastTalk=p.lastTalk;
            r.Collected=p.collected;
            r.Post=p.post;
            var order=p.asleep?"Sleep":p.order;
            if(!string.IsNullOrEmpty(order)) Order(r.Household,r,order);
            r.Post=null;
        }
    }
}
