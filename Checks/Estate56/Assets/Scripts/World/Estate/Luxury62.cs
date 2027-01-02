using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Conclusion.World
{
    // Block 62. Rich things for a house. They give no strength and no income: they swallow coins and show who lives here. [ТЕСТ] all numbers.
    public static class Luxury62
    {
        public const string Mark="Lux_";
        static Buildable Thing(string id,string name,string note,int coins,Item second,int b,float hours,int comfort,int pomp,int most,Vector3 size,Action<Buildable> more=null,params Price[] rest)
        {
            var x=new Buildable{id=Mark+id,icon=Mark+id,name=name,note=note,first=Item.Coin,a=coins,second=second,b=b,more=rest,hours=hours,comfort=comfort,pomp=pomp,most=most,size=size,shift=Vector3.up*.032f,spot=Spot.Room}; more?.Invoke(x); return x;
        }
        static Price P(Item i,int n)=>new(i,n);
        static List<Buildable> Make()=>new()
        {
            Thing("Candelabrum","Позолочений канделябр","П’ять свічок і зелене каміння. Світить темного вечора",120,Item.Candle,5,.5f,5,6,4,new(.56f,1.6f,.56f),x=>x.glow=6.5f),
            Thing("Armchair","Оксамитове крісло","У такому сидить господар. Можна сісти й відпочити",150,Item.Oak,2,.8f,5,7,4,new(.74f,1.38f,.70f),x=>{ x.station=true; x.kind=SiteKind.Seat; x.access=.85f; },P(Item.Leather,2)),
            Thing("Desk","Писарський стіл","Папір, перо й чорнильниця. Ставте до стіни",180,Item.Oak,4,1,5,8,1,new(1.42f,1.08f,.74f),null,P(Item.Nails,10)),
            Thing("Books","Книжкова шафа","Друковані книжки дорогі, повна шафа видає освічену людину",250,Item.Board,12,1,6,11,2,new(1.22f,1.85f,.46f),null,P(Item.Leather,4)),
            Thing("Globe","Глобус","Світ, яким його знають картографи вашого часу",400,Item.Oak,2,1,4,16,1,new(.78f,1.02f,.78f)),
            Thing("Mirror","Дзеркало на повен зріст","Золочена рама з червоним каменем угорі",450,Item.Glass,4,1,5,18,2,new(.98f,2.0f,.44f)),
            Thing("Carpet","Великий східний килим","Лягає на підлогу, на нього можна ставити меблі",500,Item.Leather,4,1,8,19,1,new(3.2f,.05f,2.12f),x=>x.flat=true),
            Thing("Stove","Кахляна груба","Білі кахлі з синім візерунком. Гріє й світить, але хліба не пече",700,Item.Brick,20,3,9,25,1,new(.96f,2.05f,.82f),x=>x.glow=6.5f,P(Item.Lime,6)),
            Thing("Clock","Вежовий годинник на підставці","Таких майстрів у краї одиниці",900,Item.Steel,2,2,4,32,1,new(.46f,1.56f,.40f)),
            Thing("Silver","Шафа зі сріблом","Тарелі, келихи й дзбани. Ще 20 місць для речей",1200,Item.Oak,6,2,6,42,1,new(1.36f,2.06f,.50f),x=>{ x.station=true; x.kind=SiteKind.Pantry; x.access=.98f; x.slots=20; }),
            Thing("Bed","Ліжко з балдахіном","Оксамитові завіси. Спати тут можна так само, як у звичайному",1500,Item.Oak,8,3,10,50,1,new(2.26f,2.3f,1.42f),x=>{ x.station=true; x.kind=SiteKind.Bed; x.access=1.35f; x.turn=-90; },P(Item.Hemp,10)),
            Thing("Casket","Скринька з самоцвітами","Рубіни, діаманти й смарагди на оксамиті",3000,Item.Steel,1,1,3,90,1,new(.60f,1.12f,.46f))
        };
        // The list belongs to the copy in memory. The asset on the disk stays as it was.
        internal static void Join(FarmConfig farm)
        {
            if(!farm || farm.build.list.Any(b=>b.id.StartsWith(Mark))) return; var add=Make();
            foreach(var b in add) { b.look=Resources.Load<GameObject>("Luxury/"+b.id); if(!b.look) Debug.LogWarning("LUXURY62 no model "+b.id); }
            farm.build.list=farm.build.list.Concat(add.Where(b=>b.look)).ToArray();
        }
        static readonly Dictionary<string,Texture2D> icons=new();
        public static Texture2D Icon(string id) { if(!icons.TryGetValue(id,out var t) || !t) icons[id]=t=Resources.Load<Texture2D>("Luxury/Icons/"+id); return t; }
        public static string Title(int pomp)=>pomp<=0?"Без пишноти":pomp<25?"Охайний дім":pomp<70?"Заможний дім":pomp<150?"Панський дім":"Дім, про який говорить увесь край";
    }

    // What the inn lends gives way to what the tenant has put in its place. Only a picture, on every computer for itself.
    public sealed class Lent62 : MonoBehaviour
    {
        internal HamletServer host; internal int lot; internal readonly List<(Transform at,Vector3 size)> things=new(); int seen=-1;
        static bool Lies(string n)=>n is "Rug" or "Runner" or "Pelt"; static bool Hangs(string n)=>n is "Corner" or "Banner";
        void Update()
        {
            if(!host || seen==host.BuildRevision) return; seen=host.BuildRevision;
            foreach(var (at,size) in things)
            {
                if(!at) continue; bool taken=false;
                foreach(var b in host.Buildings) if(b && b.Lot==lot && b.Rule.flat==Lies(at.name) && !(Hangs(at.name) && b.Rule.size.y<1.5f) && Building.Over(at.position,at.rotation,size,b)) { taken=true; break; }
                if(at.gameObject.activeSelf==taken) at.gameObject.SetActive(!taken);
            }
        }
    }

    public sealed partial class HamletServer
    {
        int pompAt=-1; readonly Dictionary<int,int> pomps=new();
        // The second thing of a kind counts half, the rest only stand there: as with comfort, but without a ceiling.
        public int Pomp(int lot)
        {
            if(pompAt!=BuildRevision) { pompAt=BuildRevision; pomps.Clear(); } if(pomps.TryGetValue(lot,out int sum)) return sum;
            foreach(var g in buildings.Where(b=>b && b.Lot==lot && b.Ready && b.Rule.pomp>0).GroupBy(b=>b.Rule)) sum+=g.Key.pomp+(g.Count()>1?g.Key.pomp/2:0);
            return pomps[lot]=sum;
        }
    }
}
