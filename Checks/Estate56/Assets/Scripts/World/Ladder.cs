using System;
using UnityEngine;

namespace Conclusion.World
{
    // One thing a homestead grows by: a place of work, a house of some level, or a tool that was made once.
    [Serializable] public sealed class Rung
    {
        public string key, name, why, icon;
        [Tooltip("A place of work on the lot")] public SiteKind site=SiteKind.Pantry;
        [Tooltip("Or a building and how many times it has been made better")] public string building;
        public int level;
        [Tooltip("Or a thing at hand")] public Item item=Item.Count;
    }
    [Serializable] public sealed class Stage
    {
        public string name, gain;
        public Rung[] rungs={};
        [Tooltip("Places in the store")] public int slots;
        [Tooltip("How much faster crafts and building go, and the work of the relatives")] public float craft, kin;
    }
    // Ours [ПРОПОЗИЦІЯ]: what a yard grows into and what each step gives for good. Every number is a [ТЕСТ].
    [Serializable] public sealed class LadderRules
    {
        public Stage[] stages=
        {
            new(){name="Простий двір",gain="Скриня більша на 60 місць",slots=60,rungs=new Rung[]
            {
                new(){key="Field",name="Своє поле",why="Зерно на хліб і насіння на новий посів",icon="a_Field",site=SiteKind.Field},
                new(){key="House",name="Хата",why="Де спати, обідати й ставити меблі",icon="b_House",building="House"},
                new(){key="Bench",name="Верстат",why="Дошки, лук, стріли та шкіра",icon="b_Bench",site=SiteKind.Bench},
                new(){key="Oven",name="Піч",why="Хліб із власного зерна",icon="b_Oven",site=SiteKind.Oven}
            }},
            new(){name="Добре господарство",gain="Скриня ще більша на 100 місць, ремесло й будівництво швидші на 15%",slots=100,craft=.15f,rungs=new Rung[]
            {
                new(){key="Forge",name="Кузня",why="Залізо, цвяхи, інструменти й сталь",icon="b_Forge",site=SiteKind.Forge},
                new(){key="Pick",name="Кайло",why="Швидший камінь і глибокі жили у штольні",icon="Pick",item=Item.Pick},
                new(){key="Trestle",name="Козли з пилкою",why="Більше дощок із тієї самої колоди",icon="b_Trestle",site=SiteKind.Trestle},
                new(){key="Kiln",name="Випальна піч",why="Цегла, вапно й деревне вугілля",icon="b_Kiln",site=SiteKind.Kiln},
                new(){key="House2",name="Добра хата",why="Ґонтовий дах і більше затишку",icon="b_House2",building="House",level=1}
            }},
            new(){name="Майстерний двір",gain="Скриня ще більша на 160 місць, рідні працюють швидше на 20%",slots=160,kin=.2f,rungs=new Rung[]
            {
                new(){key="SteelAxe",name="Сталева сокира",why="Тільки вона бере старі дуби",icon="SteelAxe",item=Item.SteelAxe},
                new(){key="SteelPick",name="Сталеве кайло",why="Найшвидше йде крізь камінь і руду",icon="SteelPick",item=Item.SteelPick},
                new(){key="Storage2",name="Мурована комора",why="Удвічі більше місця за товстими стінами",icon="b_Storage2",building="Storage",level=1},
                new(){key="House3",name="Кам’яниця",why="Цегла, дуб і скло, найкраща хата околиці",icon="b_House3",building="House",level=2}
            }}
        };
    }

    // What a household has reached. It is never lost again, even when a pick breaks or a kiln is taken down.
    public sealed partial class HamletServer
    {
        public Stage[] Stages=>farm.ladder.stages;
        // The old yard has a list of its own, like every homestead.
        string[] yardRungs=Array.Empty<string>();
        string[] mineRungs=Array.Empty<string>();
        string[] RungsOf(int lot)=>Visiting?Ours(lot)?mineRungs:Array.Empty<string>():lot<0?yardRungs:EstateAt(lot)?.Rungs ?? Array.Empty<string>();
        public bool Reached(Rung r)=>Array.IndexOf(RungsOf(Here.lot),r.key)>=0;
        // How many stages are complete, one after another.
        int StageOf(string[] have)
        {
            int n=0;
            while(n<Stages.Length && Array.TrueForAll(Stages[n].rungs,r=>Array.IndexOf(have,r.key)>=0)) n++;
            return n;
        }
        public int StageOf(int lot)=>StageOf(RungsOf(lot));
        public int RungCount=>RungsOf(Here.lot).Length;
        public int MyStage=>StageOf(Here.lot);
        // The first thing of the present stage that is still missing, or null.
        public Rung NextRung { get { int n=MyStage; return n<Stages.Length && Here.lot!=Nowhere?Array.Find(Stages[n].rungs,r=>!Reached(r)):null; } }

        int StageSlots(int stage) { int sum=0; for(int i=0;i<stage;i++) sum+=Stages[i].slots; return sum; }
        double StageCraft(int lot) { double sum=1; for(int i=StageOf(lot)-1;i>=0;i--) sum+=Stages[i].craft; return sum; }
        double StageKin(int lot) { double sum=1; for(int i=StageOf(lot)-1;i>=0;i--) sum+=Stages[i].kin; return sum; }

        bool Stands(Rung r,int lot)
        {
            if(r.site!=SiteKind.Pantry) return Array.Exists(sites,s=>s.kind==r.site && s.Lot==lot);
            if(!string.IsNullOrEmpty(r.building)) return buildings.Exists(b=>b.Lot==lot && b.Ready && b.Rule.id==r.building && b.Level>=r.level);
            var key=HouseholdOf(lot);
            return StoreOf(lot)?[r.item]>0 || Fighters.Exists(f=>f.Key==key && f.Bag[r.item]>0);
        }
        float climbed;
        int climbing;
        void LadderTick()
        {
            // A few homes a frame: on a full server all of them at once were a hitch twice a second.
            if(climbing<=0)
            {
                if(Time.time<climbed) return;
                climbed=Time.time+.5f; Climb(-1); climbing=estates.Count;
            }
            climbing=Math.Min(climbing,estates.Count);
            for(int n=0;n<16 && climbing>0;n++) Climb(estates[--climbing].Lot);
        }
        void Climb(int lot)
        {
            var have=RungsOf(lot);
            int before=StageOf(have);
            if(before>=Stages.Length) return;
            var more=have;
            foreach(var stage in Stages) foreach(var r in stage.rungs)
                if(Array.IndexOf(more,r.key)<0 && Stands(r,lot)) { Array.Resize(ref more,more.Length+1); more[^1]=r.key; }
            if(more==have) return;
            int now=StageOf(more);
            // The ready homestead has the first step from the beginning, that is no news.
            bool news=have.Length>0;
            if(lot<0) yardRungs=more; else EstateAt(lot).Rungs=more;
            SaveSoon();
            if(now==before) return;
            StoreOf(lot)?.Grow(StageSlots(now)-StageSlots(before));
            if(news) Herald(lot,$"{Stages[now-1].name}!  {Stages[now-1].gain}");
        }
    }
}
