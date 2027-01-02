using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Conclusion.World
{
    // Block 64. A thing one wishes to make, taken apart into what has to be done, from the first piece of wood to the last blow.
    public sealed class Step64
    {
        public enum What { Gather, Build, Make }
        public What what; public Item item; public int have, need; public SiteKind station; public int recipe=-1;
        public bool Done=>what!=What.Build && have>=need;
    }
    public static class Plan64
    {
        // Pool: what he has. Owns: which workshops. Raw: what can be taken from the ground as it is.
        public static List<Step64> Steps(Recipe[] book,int goal,int pieces,Func<Item,int> pool,Func<SiteKind,bool> owns,Func<Item,bool> raw)
        {
            var steps=new List<Step64>(); var left=new Dictionary<Item,int>(); var chain=new HashSet<Item>(); int Left(Item i)=>left.TryGetValue(i,out int n)?n:left[i]=pool(i);
            int Way(Item i) { int best=-1, rank=9; for(int k=0;k<book.Length;k++) { var r=book[k]; if(r.product!=i || FarmConfig.CostOf(r).Any(p=>p.n>0 && chain.Contains(p.item))) continue; int cost=r.station!=SiteKind.Hands && owns(r.station)?0:r.station==SiteKind.Hands?1:2; if(cost<rank) { rank=cost; best=k; } } return best; }
            void Need(Item i,int n)
            {
                int had=Mathf.Min(n,Left(i)); left[i]-=had; int more=n-had; int way=more>0?Way(i):-1; bool dig=raw(i) && (way<0 || !owns(book[way].station));
                if(more>0 && way>=0 && !dig && chain.Count<8) { Make(way,more); return; }
                var old=steps.Find(s=>s.what==Step64.What.Gather && s.item==i); if(old!=null) { old.need+=n; old.have+=had; return; } steps.Add(new Step64{what=Step64.What.Gather,item=i,have=had,need=n});
            }
            void Make(int way,int n)
            {
                var r=book[way]; int runs=(n+r.count-1)/r.count; chain.Add(r.product); foreach(var p in FarmConfig.CostOf(r)) if(p.n>0) Need(p.item,p.n*runs); chain.Remove(r.product);
                if(r.station!=SiteKind.Hands && !owns(r.station) && !steps.Exists(s=>s.what==Step64.What.Build && s.station==r.station)) steps.Add(new Step64{what=Step64.What.Build,station=r.station});
                left[r.product]=Left(r.product)+runs*r.count-n; var old=steps.Find(s=>s.what==Step64.What.Make && s.recipe==way); if(old!=null) { old.need+=n; return; } steps.Add(new Step64{what=Step64.What.Make,item=r.product,need=n,station=r.station,recipe=way});
            }
            Make(goal,pieces); return steps;
        }
        // The first thing that is still to be done. What is ready is passed over.
        public static Step64 Next(List<Step64> steps)=>steps.Find(s=>!s.Done);
    }
    public sealed partial class HamletServer
    {
        // The nearest place where this is taken with one's own hands, or null.
        public Vector3? Source64(Item i)
        {
            var me=player.transform.position; WorldSite best=null; float near=1e9f; bool steel=Bag[Item.SteelAxe]>0;
            foreach(var s in sites) if(s && s.isActiveAndEnabled && s.Plot==null && !WorldSite.Makes(s.kind) && s.Product==i && s.units>0 && (s.Lot<0 || Ours(s.Lot)) && (i!=Item.Oak || steel || s.kind!=SiteKind.Oak)) { float d=Gap(Outer(s.transform.position),Outer(me)); if(d<near) { near=d; best=s; } }
            if(Woods) { int id=Woods.Nearest64(Outer(me),i); if(id>=0 && Gap(Woods.Place(id),Outer(me))<near) return Woods.Place(id); }
            return best?Outer(best.access?best.access.position:best.transform.position):null;
        }
        public bool Raw64(Item i)=>i is Item.Wood or Item.Stone or Item.Ore or Item.Coal or Item.Sulfur or Item.Saltpeter or Item.Clay or Item.Oak or Item.Hide or Item.Grain or Item.Fish or Item.BigFish or Item.Onion or Item.Cabbage or Item.Beet or Item.Hops or Item.Hemp or Item.Comb or Item.Glass or Item.Seeds;
    }
}
