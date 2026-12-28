using System;
using UnityEngine;
using static Conclusion.World.Item;

namespace Conclusion.World
{
    // Simple things anybody makes with his own hands wherever he stands. Without them the first workbench would need boards that only a workbench gives.
    // The work goes on while he walks about. A piece is paid for when it is begun.
    public sealed class Handwork
    {
        public Recipe recipe;
        public int left;
        public double started, finish;
        internal double told;
    }

    public sealed partial class HamletServer
    {
        public Handwork Making=>Hero.Making;
        public const int MostByHand=20;

        // The chest within reach of his voice: on his own land he does not have to carry the wood about.
        Stock Stash(Fighter f)
        {
            int lot=LotOf(f);
            if(lot>=0) return land && lot<land.lots.Length && land.lots[lot].Holds(f.Place)?StoreOf(lot):null;
            return lot==-1 && !f.guest && new Vector2(f.Place.x,f.Place.z).magnitude<26?common:null;
        }
        public bool ByTheStash=>Stash(Hero)!=null;
        // How much of a thing he has for this work.
        public int AtHand(Item i)=>Bag[i]+(Stash(Hero)?[i] ?? 0);
        // How many pieces the things at hand allow.
        public int Enough(Recipe r)=>Enough(Hero,r);
        int Enough(Fighter f,Recipe r)
        {
            int most=MostByHand;
            var stash=Stash(f);
            foreach(var p in FarmConfig.CostOf(r)) if(p.n>0) most=Mathf.Min(most,(f.Bag[p.item]+(stash?[p.item] ?? 0))/p.n);
            return most;
        }
        static bool Spend(Fighter f,Stock stash,Recipe r)
        {
            foreach(var p in FarmConfig.CostOf(r)) if(f.Bag[p.item]+(stash?[p.item] ?? 0)<p.n) return false;
            foreach(var p in FarmConfig.CostOf(r))
            {
                int own=Mathf.Min(p.n,f.Bag[p.item]);
                if(own>0) f.Bag.Take(p.item,own);
                if(p.n>own) stash.Take(p.item,p.n-own);
            }
            return true;
        }

        // Null when the work has begun.
        public string MakeByHand(string sender,int index,int n)
        {
            if(!Active || sender!=Owner || Helpless) return "Зараз не вийде";
            if(Making!=null) return "Руки вже зайняті роботою";
            if((uint)index<(uint)farm.recipes.Length && Enough(farm.recipes[index])==0) return "Бракує матеріалів у наплічнику";
            if(!Visiting) return Begin(Hero,index,n);
            if(!Link.Current) return "Зараз не вийде";
            Link.Current.AskHandmade(index,n);
            // The answer of the host is seen in the backpack, the bar runs here.
            var r=farm.recipes[index];
            Hero.Making=new Handwork{recipe=r,left=Mathf.Clamp(n,1,MostByHand),started=Seconds,finish=Seconds+Span(Hero,r)};
            return null;
        }
        public void QuitHandwork()
        {
            if(Hero.Making==null) return;
            Hero.Making.left=1;
            if(Visiting && Link.Current) Link.Current.AskHandmade(255,0);
        }
        internal string ServeHandmade(Visitor v,int index,int n)
        {
            if(index==255) { if(v.Fighter.Making!=null) v.Fighter.Making.left=1; return null; }
            return v.Fighter.Helpless?"Ви поранені":v.Fighter.Making!=null?null:Begin(v.Fighter,index,n);
        }
        double Span(Fighter f,Recipe r)=>r.hours*3600/farm.workPace;
        string Begin(Fighter f,int index,int n)
        {
            if((uint)index>=(uint)farm.recipes.Length || farm.recipes[index].station!=SiteKind.Hands) return "Зараз не вийде";
            var r=farm.recipes[index];
            if(!Spend(f,Stash(f),r)) return "Бракує матеріалів у наплічнику";
            f.Making=new Handwork{recipe=r,left=Mathf.Clamp(n,1,MostByHand),started=Seconds,finish=Seconds+Span(f,r)};
            return null;
        }

        void HandTick()
        {
            foreach(var f in Fighters)
            {
                var m=f.Making;
                if(m==null || f.Gone) continue;
                if(f.Helpless) { f.Making=null; continue; }
                if(Seconds<m.finish) continue;
                var r=m.recipe;
                var stash=Stash(f);
                // At home it goes straight into the chest, that is where a building takes its boards from.
                bool chest=stash!=null && stash.Add(r.product,r.count);
                if(!chest && !f.Bag.Add(r.product,r.count)) { if(Seconds>=m.told) { m.told=Seconds+1800; Say(f,"Готово, але в наплічнику немає місця"); } continue; }
                Train(f,Skill.Crafting,r.hours*farm.xpPerHour);
                Say(f,$"+{r.count}  {Labels.Name(r.product)}  •  {(chest?lotless(f)?"комора":"скриня":"наплічник")}");
                m.left--;
                bool more=m.left>0;
                if(more && Spend(f,stash,r)) { m.started=Seconds-m.finish<Span(f,r)?m.finish:Seconds; m.finish=m.started+Span(f,r); m.told=0; continue; }
                f.Making=null;
                if(more) Say(f,"Матеріал скінчився");
            }
            bool lotless(Fighter f)=>LotOf(f)<0;
        }
        // On the computer of a guest only the bar moves.
        void HandShow()
        {
            var m=Hero.Making;
            if(Helpless) { Hero.Making=null; return; }
            if(m==null || Seconds<m.finish) return;
            if(--m.left>0 && Enough(m.recipe)>0) { m.started=Seconds; m.finish=Seconds+Span(Hero,m.recipe); }
            else Hero.Making=null;
        }
    }
}
