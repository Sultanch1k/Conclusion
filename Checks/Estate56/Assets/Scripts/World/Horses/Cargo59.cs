using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Conclusion.World
{
    // The saddle bags are a store of the server with a place of their own. They are reached only beside the horse, and nothing in them is ever copied:
    // a thing leaves one store and enters the other, or nothing happens at all.
    public sealed partial class HamletServer
    {
        // How full they are, 0 to 1.
        internal float Laden(HorseData h)=>h.cargo.Length==0 || !h.bags?0:Mathf.Clamp01(CargoOf(h).Used/(float)LineOf(h).load);
        public Stock CargoOf(HorseData h)
        {
            var s=new Stock(Mathf.Max(1,LineOf(h).load),farm.stack);
            for(int i=0;i+1<h.cargo.Length;i+=2) if((uint)h.cargo[i]<(uint)Item.Count && h.cargo[i+1]>0) s.Add((Item)h.cargo[i],h.cargo[i+1]);
            return s;
        }
        static void Write(HorseData h,Stock s)
        {
            var all=new List<int>();
            for(int i=0;i<(int)Item.Count;i++) if(s[(Item)i]>0) { all.Add(i); all.Add(s[(Item)i]); }
            h.cargo=all.ToArray();
        }
        // Money stays in the purse, where it can be lost, and a horse does not ride on a horse.
        public static bool Loads59(Item i)=>i is not (Item.Coin or Item.Horse) && (uint)i<(uint)Item.Count;
        // Why the bags cannot be reached now, or null. The horse under the saddle follows its master out of doors, the others stand at home or at a station.
        public string BagsLack(Fighter f,HorseData h)
        {
            if(!h.bags) return "Сакви купують на поштовій станції";
            if(!h.Here || h.lent) return $"{h.name} зараз не з вами";
            if(f.Helpless) return "Зараз не вийде";
            if(House.Around(f.Place) || Lands.Beyond(f.Place)) return "Вийдіть до коня надвір";
            if(h==HorseOf(f)) return null;
            if(NearestStation(f.Place) is {} p && Vector3.Distance(StationSpot(p),f.Place)<14) return null;
            return Home59(f)?null:Away59(h);
        }
        static string Away59(HorseData h)=>$"{h.name} стоїть удома. Сакви відкривають біля коня";
        bool Home59(Fighter f)=>land && LotOf(f)>=0 && land.LotAt(f.Place)==LotOf(f);
        // One number says it all: the horse, the thing, the way and how many.
        public const int PackMost=1000;
        public static int PackCode(int horse,Item item,bool into,int n)=>((horse*256+(int)item)*2+(into?1:0))*PackMost+Mathf.Clamp(n,1,PackMost-1);
        string ServePack(Fighter f,int code,out bool ok)
        {
            ok=false; if(code<0) return null;
            int n=code%PackMost; code/=PackMost; bool into=(code&1)==1; code/=2; var item=(Item)(code%256); int at=code/256; var s=f.Stable;
            if((uint)at>=(uint)s.horses.Length || n<1 || !Loads59(item)) return null;
            var h=s.horses[at]; if(BagsLack(f,h) is {} no) return no;
            if(into && Stock.Tool(item) && f.Bag[item]-n<1 && f.InHand==item) return "Спершу приберіть це з рук";
            if(s.haul && s.letter>0 && h==HorseOf(f)) return "У саквах чужий вантаж, його ще везти";
            var bags=CargoOf(h); var from=into?f.Bag:bags; var to=into?bags:f.Bag;
            n=Mathf.Min(n,from[item]); while(n>0 && !to.Fits(item,n)) n=n>8?n*3/4:n-1;
            if(n<1) return from[item]==0?null:into?"Сакви повні":"Наплічник повний";
            if(!from.MoveTo(to,item,n)) return null;
            Write(h,bags); ok=true; SaveSoon(); return null;
        }
        // The horse goes away for good. What it carried goes to the master, then to his chest. What fits nowhere is left at the keeper's and is named.
        internal void Unload(Fighter f,HorseData h)
        {
            if(h.cargo.Length==0) return;
            var bags=CargoOf(h); var home=StoreOf(LotOf(f)); int left=0;
            for(int i=0;i<(int)Item.Count;i++)
                foreach(var to in new[]{home,f.Bag})
                    for(int n=bags[(Item)i];n>0 && to!=null;n/=2) if(to.Fits((Item)i,n)) bags.MoveTo(to,(Item)i,n);
            for(int i=0;i<(int)Item.Count;i++) left+=bags[(Item)i];
            h.cargo=Array.Empty<int>();
            Say(f,left==0?$"Поклажу коня {h.name} перенесено до вашої скрині":$"Поклажу коня {h.name} перенесено до скрині, не вмістилося речей: {left}"); SaveSoon();
        }

        // ------------------------------------------------------------ water
        public static float Level59=-.28f;
        // So deep a horse goes on its feet. Deeper it swims with the back above the water, and so does a man.
        internal const float Ford=1.05f, Draft=1.16f, Chin=1.34f;
        internal float DepthAt(Vector3 p)=>p.y>Level59 || Lands.Beyond(p) || !land || !land.ground?0:Mathf.Max(0,Level59-land.Height(p));
        // The pace in the water: to the knee, to the belly, swimming.
        internal static float Wade(float depth,bool rides)=>depth<.3f?1:depth<Ford?Mathf.Lerp(.85f,.5f,(depth-.3f)/(Ford-.3f)):rides?.30f:.34f;
        void DrinkTick(Fighter f)
        {
            if(HorseOf(f) is not {} h || !h.Here) return;
            if(h.water>.97f) { h.parched=false; return; }
            if(h.water<.2f && !h.parched) { h.parched=true; Say(f,$"{h.name} хоче пити: зупиніться біля води або нагодуйте його на станції"); }
            if(!f.Rides || f.Body.velocity.sqrMagnitude>9 || Lands.Beyond(f.Place)) return;
            var way=f.At.forward; bool near=false;
            for(int k=0;k<3 && !near;k++) near=Wet(f.Place+way*(k*1.3f));
            if(!near) return;
            float was=h.water; h.water=Mathf.Min(1,h.water+.2f);
            if(was<.97f && h.water>=.97f) Say(f,$"{h.name} напився");
        }
    }
}
