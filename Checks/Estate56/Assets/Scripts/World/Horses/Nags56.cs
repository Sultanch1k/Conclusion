using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    // The rail by an inn with a horse for whoever has come on foot.
    public sealed class NagPost : MonoBehaviour { public Address inn; }

    // How a newcomer gets to a horse of his own: a slow one from the inn, a letter on it, then his own from the station, the brand, the desk.
    public sealed partial class HamletServer
    {
        readonly List<NagPost> posts56=new();
        public IReadOnlyList<NagPost> Posts56=>posts56;
        // Found by Desk56Tests.Scout, like the desks.
        static readonly Dictionary<string,Vector3> postSpots=new()
        {
            ["З-01"]=new(189.0f,84.0f,178f),
            ["З-02"]=new(-205.6f,95.0f,-161f),
            ["З-03"]=new(-414.8f,41.0f,-1f),
            ["З-04"]=new(-916.5f,-141.8f,64f),
            ["З-05"]=new(306.1f,-97.2f,-63f),
            ["З-06"]=new(849.4f,-279.2f,-56f),
            ["З-07"]=new(-264.9f,735.3f,109f),
            ["З-08"]=new(-0.1f,702.3f,-41f),
            ["З-09"]=new(-82.0f,-737.7f,-131f),
            ["З-10"]=new(159.7f,-831.8f,4f),
        };
        void SetPosts()
        {
            foreach(var a in Addresses.Current.list)
            {
                if(a.deed!=Deed56.Inn || !postSpots.TryGetValue(a.id,out var s)) continue;
                var g=new GameObject("post "+a.id).transform; g.SetParent(Addresses.Current.transform,false);
                g.SetPositionAndRotation(land.Rest(new Vector3(s.x,0,s.y)),Quaternion.Euler(0,s.z,0));
                var box=g.gameObject.AddComponent<BoxCollider>(); box.center=new(0,.6f,-.2f); box.size=new(2.4f,1.2f,.9f);
                var o=g.gameObject.AddComponent<NavMeshObstacle>(); o.shape=NavMeshObstacleShape.Box; o.center=new(0,.5f,-.2f); o.size=new(2.6f,1,1.4f); o.carving=true; o.carvingTimeToStationary=0;
                var d=g.gameObject.AddComponent<NagPost>(); d.inn=a; posts56.Add(d);
                if(Dedicated.Headless) continue;
                var dark=Homesteads.Current?Homesteads.Current.Stuff56("WoodDark"):null;
                void Beam(Vector3 at,Vector3 size) { var q=GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(q.GetComponent<Collider>()); q.transform.SetParent(g,false); q.transform.localPosition=at; q.transform.localScale=size; if(dark) q.GetComponent<Renderer>().sharedMaterial=dark; }
                if(!Trade68.Put("NagRail",g)) { Beam(new(-1.2f,.6f,-.75f),new(.13f,1.2f,.13f)); Beam(new(1.2f,.6f,-.75f),new(.13f,1.2f,.13f)); Beam(new(0,1.08f,-.75f),new(2.6f,.11f,.11f)); Beam(new(0,.28f,-.75f),new(1.5f,.34f,.4f)); }
                if(Resources.Load<GameObject>("Horse") is {} look && look)
                {
                    var m=Instantiate(look,g.TransformPoint(new Vector3(0,0,.05f)),g.rotation*Quaternion.Euler(0,90,0),g).GetComponent<Mount>(); m.name="Nag "+a.id; m.shown=true; m.Dress(1);
                }
            }
        }
        internal static bool AtPost(Vector3 p,NagPost d,float spare=0)=>d && Mathf.Abs(p.y-d.transform.position.y)<2 && Flat56(p,d.transform.position)<DeskReach+spare;
        bool NoHorse=>posts56.Count>0 && !Array.Exists(Hero.Stable.horses,h=>h.Here);
        public NagPost NearestPost { get { var p=Outer(player.transform.position); return posts56.OrderBy(d=>Flat56(p,d.transform.position)).FirstOrDefault(); } }

        string Lend56(Fighter f,out bool ok)
        {
            ok=false; var s=f.Stable;
            if(!Market56 || !posts56.Exists(d=>AtPost(f.Place,d,Late))) return "Коней позичають біля заїзду";
            if(Array.Exists(s.horses,h=>h.Here)) return "Кінь у вас уже є";
            if(!f.Bag.Fits(Item.Horse,1)) return "Немає місця в наплічнику";
            if(s.gifted && !f.Bag.Take(Item.Coin,Horses.nag)) return $"Потрібно монет: {Horses.nag}";
            var h=Born("Village",(int)f.Side+1); h.lent=true; s.given=true;
            f.Bag.Add(Item.Horse,1); Put(s,h); SaveSoon();
            ok=true; return s.gifted?$"{h.name} ваш на день":$"{h.name} возитиме вас, доки не матимете свого. Їдьте до стайничого на станцію";
        }
        // The lent one goes home as soon as he has his own.
        void Return56(Fighter f)
        {
            if(Array.Find(f.Stable.horses,h=>h.lent) is not {} h) return;
            f.Dismount(); f.Bag.Take(Item.Horse,1); Drop(f.Stable,h);
        }
        // Nobody is given a horse: every one is bought.
        public int PriceFor(Fighter f,HorseLine l,Side at)=>HorsePrice(l,at,f.Side);

        // ------------------------------------------------------------ the tax, at the same desk as the land
        internal double RealtyNow=>Visiting?RealtyClock:realty.clock;
        public int HorseOwed(HorseData h)=>Market56 && !h.lent && h.rent==0 && h.Here && h.brand>0 && h.until>0 && RealtyNow>=h.until?Horses.week[LineOf(h).tier]:0;
        // The land first, its bills are older. One press covers all of it.
        Said PayAll(Fighter f,Household56 h,string id,int sum)
        {
            var due=Array.FindAll(f.Stable.horses,x=>HorseDue(x)>0);
            if(id!="" || due.Length==0) return registry.Pay(h,id,sum);
            int owed=registry.BillsOf(h).Sum(b=>b.left), paid=0; Said said=new(true,null);
            if(owed>0) { said=registry.Pay(h,"",Math.Min(sum,owed)); if(!said.ok || sum<=owed) return said; paid=owed; }
            foreach(var x in due)
            {
                int tax=HorseOwed(x); if(tax>0 && sum-paid>=tax && registry.Charge(h,tax)) { Collect(StateOf((Side)(x.brand-1)),tax); paid+=tax; x.until=realty.clock+7*realty.day; }
                int part=LoanOwed(x); if(part>0 && sum-paid>=part && registry.Charge(h,part)) { Collect(StateOf(f.Side),part/10); paid+=part; x.loan-=part; x.loanDue+=7*realty.day; if(x.loan<=0) { x.loan=x.loanPart=0; Say(f,$"{x.name} повністю ваш: розстрочку виплачено"); } }
            }
            SaveSoon(); int left=due.Sum(HorseDue);
            return paid==0?"Не вистачає монет":new Said(true,left==0?$"Сплачено {paid}. Боргу немає":$"Сплачено {paid}. Залишилося {left}");
        }
    }
}
