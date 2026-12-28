using System;
using System.Collections.Generic;
using UnityEngine;

namespace Conclusion.World
{
    // Pegs and a rope around a place that is only marked. They go when the work begins.
    sealed class Markout : MonoBehaviour
    {
        Building building;
        static Material wood, rope;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget()=>wood=rope=null;

        internal static void Begin(Building b)
        {
            var m=new GameObject("Markout").AddComponent<Markout>();
            m.transform.SetParent(b.transform,false);
            m.building=b;
            if(!wood)
            {
                // A plain material made here has no shader in a finished build, so the one of the models is borrowed.
                foreach(var r in b.GetComponentsInChildren<Renderer>(true)) foreach(var skin in r.sharedMaterials) if(!wood && skin && skin.renderQueue<2500 && skin.HasProperty("_BaseColor")) wood=skin;
                if(!wood) return;
                wood=new Material(wood);
                if(wood.HasProperty("_BaseMap")) wood.SetTexture("_BaseMap",null);
                rope=new Material(wood);
                wood.SetColor("_BaseColor",new Color(.42f,.29f,.17f));
                rope.SetColor("_BaseColor",new Color(.86f,.78f,.60f));
            }
            float x=b.Rule.size.x/2, z=b.Rule.size.z/2;
            // A small thing gets small pegs.
            float high=Mathf.Clamp(Mathf.Min(x,z)*.8f,.16f,.62f), thick=Mathf.Lerp(.03f,.08f,high/.62f);
            var corners=new[]{new Vector3(-x,0,-z),new Vector3(x,0,-z),new Vector3(x,0,z),new Vector3(-x,0,z)};
            for(int i=0;i<4;i++)
            {
                m.Stick(corners[i],corners[i]+Vector3.up*high,thick,wood);
                var up=Vector3.up*(high*.8f);
                m.Stick(corners[i]+up,corners[(i+1)%4]+up,thick*.3f,rope);
            }
        }
        void Stick(Vector3 a,Vector3 b,float thick,Material skin)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            var solid=g.GetComponent<Collider>();
            solid.enabled=false;
            Destroy(solid);
            g.GetComponent<Renderer>().sharedMaterial=skin;
            g.transform.SetParent(transform,false);
            g.transform.localPosition=(a+b)/2;
            g.transform.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
            g.transform.localScale=new Vector3(thick,(b-a).magnitude/2,thick);
        }
        void Update() { if(!building || !building.Planned) Destroy(gameObject); }
    }

    // What is built is carried there: from the backpack, as much at a time as somebody has with him.
    public sealed partial class HamletServer
    {
        const string HouseId="House";
        static bool ByHand(Building b)=>b && b.Waits && (b.Planned || b.House);

        // Moves into the building whatever it lacks and this stock has. How many pieces went over.
        internal int Stack(Building b,Stock from,double pace,int most,Fighter f=null,Relative r=null)
        {
            if(!b.Waits) return 0;
            int sum=0, all=0;
            foreach(var p in b.Planned?b.Rule.Cost:b.Next.cost) all+=p.n;
            foreach(var p in new List<Price>(b.Owed))
            {
                int n=Mathf.Min(p.n,Mathf.Min(from[p.item],most-sum));
                if(n<=0 || !from.Take(p.item,n)) continue;
                b.Bring(p.item,n);
                sum+=n;
            }
            if(sum==0 && b.Owed.Count>0) return 0;
            b.Pace=pace;
            // Skill grows with what one has really brought.
            double xp=(b.Planned?b.Rule.hours:b.Next.hours)*farm.xpPerHour*(all==0?1:sum/(double)all);
            if(r) Practice(r,Skill.Crafting,xp); else if(f!=null) Train(f,Skill.Crafting,xp);
            BuildRevision++;
            SaveSoon();
            if(b.Owed.Count==0) Launch(b);
            return sum;
        }

        // Everything has been brought. Walls do not grow around somebody.
        void Launch(Building b)
        {
            if(!b.Planned)
            {
                b.Begin(Seconds,Seconds+b.Next.hours*3600/b.Pace);
                BuildRevision++;
                SaveSoon();
                return;
            }
            if(!b.Field && !b.Rule.flat)
            {
                bool Under(Vector3 p)
                {
                    var l=b.transform.InverseTransformPoint(p);
                    return Mathf.Abs(l.x)<b.Rule.size.x/2+.42f && Mathf.Abs(l.z)<b.Rule.size.z/2+.42f && Mathf.Abs(l.y)<3;
                }
                var man=Fighters.Find(f=>!f.Gone && Under(f.Place));
                if(man!=null)
                {
                    if(Time.time-b.Warned>5) { b.Warned=Time.time; Say(man,"Вийдіть за мотузку, і робота почнеться"); }
                    return;
                }
                if(Array.Exists(family,r=>r.gameObject.activeSelf && Under(r.transform.position)))
                {
                    if(b.Blocked<0) b.Blocked=Time.time;
                    if(Time.time-b.Blocked<6) return;
                }
            }
            b.Rise(Seconds,Seconds+b.Rule.hours*3600/b.Pace);
            Physics.SyncTransforms();
            BuildRevision++;
            SaveSoon();
            if(!b.Fence) Herald(b.Lot,"Усе на місці, робота почалася  •  "+b.Rule.name);
        }

        // "дерево 40, камінь 12"
        public static string Needed(Building b,int most=4)
        {
            var text="";
            int n=0;
            foreach(var p in b.Owed)
            {
                if(n++==most) return text+" та інше";
                text+=(text==""?"":", ")+Labels.Name(p.item).ToLower()+" "+p.n;
            }
            return text;
        }

        // The hero brings what he has with him.
        public string Supply(string sender,Building b)
        {
            if(!Active || sender!=Owner || Helpless) return "Зараз не вийде";
            if(!Visiting) return Give(Here,b,CraftPace);
            if(CheckGive(Here,b) is {} why) return why;
            if(!Link.Current) return "Зараз не вийде";
            Link.Current.AskSupply(b.name);
            return null;
        }
        string CheckGive(in Party who,Building b)
        {
            if(!b || b.Lot!=who.lot || !buildings.Contains(b) || !b.Waits) return "Зараз не вийде";
            if(Vector3.Distance(b.Closest(who.body.position),who.body.position)>farm.build.reach+.5f) return "Підійдіть ближче";
            foreach(var p in b.Owed) if(who.man.Bag[p.item]>0) return null;
            return b.Owed.Count==0?"Вийдіть за мотузку, і робота почнеться":"Принесіть у наплічнику:  "+Needed(b);
        }
        string Give(in Party who,Building b,double pace)
        {
            if(CheckGive(who,b) is {} no) return no;
            StandUp(who.man);
            int n=Stack(b,who.man.Bag,pace,int.MaxValue,who.man);
            if(b.Owed.Count>0) Say(who.man,$"Покладено {n}  •  ще треба:  "+Needed(b));
            return null;
        }

        // Whatever waits for materials on this lot, in the order in which it was marked.
        public List<Building> Pending(int lot)=>buildings.FindAll(b=>b.Lot==lot && b.Owed.Count>0);
        public List<Building> Pending()=>Pending(Here.lot);
        // What all of them lack together.
        public List<Price> Wanted(int lot)
        {
            var list=new List<Price>();
            foreach(var b in Pending(lot)) foreach(var p in b.Owed)
            {
                int at=list.FindIndex(x=>x.item==p.item);
                if(at<0) list.Add(p); else list[at]=new Price(p.item,list[at].n+p.n);
            }
            return list;
        }
        // Out of the chest into the backpack, only what the marked places lack and as much as fits. How many pieces were taken.
        public int TakeForBuilding(string sender)
        {
            int sum=0;
            foreach(var p in Wanted(Here.lot))
            {
                int n=Mathf.Min(p.n-Bag[p.item],Store[p.item]);
                while(n>0 && !Bag.Fits(p.item,n)) n--;
                if(n>0 && Transfer(sender,p.item,false,n)) sum+=n;
            }
            return sum;
        }

        // The same for a recipe: what one more round of so many pieces lacks.
        public int TakeForCraft(string sender,Recipe r,int pieces)
        {
            int sum=0;
            foreach(var p in FarmConfig.CostOf(r))
            {
                int n=Mathf.Min(p.n*pieces-Bag[p.item],Store[p.item]);
                while(n>0 && !Bag.Fits(p.item,n)) n--;
                if(n>0 && Transfer(sender,p.item,false,n)) sum+=n;
            }
            return sum;
        }

        static Amount[] Owed(Building b)
        {
            var list=new Amount[b.Owed.Count];
            for(int i=0;i<list.Length;i++) list[i]=new Amount{item=b.Owed[i].item.ToString(),n=b.Owed[i].n};
            return list;
        }
        static IEnumerable<Price> Owed(BuildData d)
        {
            if(d.owed==null) yield break;
            foreach(var a in d.owed) if(Enum.TryParse(a.item,out Item i) && (uint)i<(uint)Item.Count && a.n>=1) yield return new Price(i,(int)a.n);
        }
        // On a guest's computer. True when something is different now.
        static bool SeeOwed(Building b,BuildData d)
        {
            var list=new List<Price>(Owed(d));
            bool same=list.Count==b.Owed.Count;
            for(int i=0;same && i<list.Count;i++) same=list[i].item==b.Owed[i].item && list[i].n==b.Owed[i].n;
            if(!same) b.Owe(list);
            return !same;
        }

        // ------------------------------------------------------------ the levels of a house
        // 0 without a house, 1 with the first one, and one more for every step.
        public int HouseLevel(int lot)
        {
            int best=0;
            foreach(var b in buildings) if(b.Lot==lot && b.Ready && b.Rule.id==HouseId) best=Mathf.Max(best,b.Level+1);
            return best;
        }
        public int MyHouse=>HouseLevel(Here.lot);
        public string HouseName(int level)
        {
            var rule=Array.Find(farm.build.list,b=>b.id==HouseId);
            return rule==null?"":level<2 || rule.steps.Length==0?rule.name:rule.steps[Mathf.Min(level-2,rule.steps.Length-1)].name;
        }
        public string Locked(int level)=>Locked(Here.lot,level);
        string Locked(int lot,int level)=>level<=HouseLevel(lot)?null:level==1?"Спершу збудуйте хату":$"Відкриється з рівнем хати {level}:  {HouseName(level).ToLower()}";
        // What a new level of the house opens.
        public List<string> Opens(int level)
        {
            var list=new List<string>();
            foreach(var b in farm.build.list)
            {
                if(b.gift) continue;
                if(b.house==level) list.Add(b.name.ToLower());
                if(b.id!=HouseId) foreach(var s in b.steps) if(s.house==level) list.Add(s.name.ToLower());
            }
            return list;
        }
        public bool Has(string id)=>Has(Here.lot,id);
        // A workshop of this kind counts wherever it stands, also the one of the old yard or a stove in the room.
        bool Has(int lot,string id)
        {
            var rule=Array.Find(farm.build.list,b=>b.id==id);
            return rule==null || rule.station && WorldSite.Makes(rule.kind) && Array.Exists(sites,s=>s.kind==rule.kind && s.Lot==lot) ||
                buildings.Exists(b=>b.Lot==lot && b.Ready && b.Rule.id==id);
        }

        // Places of work for everything the house has taken in so far. Their names never change, a save finds them again.
        void Outfit(Building b)
        {
            if(!b.House || !b.Ready) return;
            for(int i=0;i<b.Level;i++) foreach(var id in b.Rule.steps[i].takes)
            {
                var rule=Array.Find(farm.build.list,x=>x.id==id);
                var called=b.name+" "+id;
                if(rule==null || !rule.station || !WorldSite.Makes(rule.kind) || b.Rooms.Exists(s=>s.name==called)) continue;
                var s=new GameObject(called).AddComponent<WorldSite>();
                s.transform.SetParent(b.transform,false);
                s.kind=rule.kind;
                s.Lot=b.Lot;
                s.Home=b;
                s.access=new GameObject("Approach").transform;
                s.access.SetParent(s.transform,false);
                s.access.position=b.House.transform.TransformPoint(new Vector3(0,0,-b.House.inner.y*.35f));
                b.Rooms.Add(s);
                Array.Resize(ref sites,sites.Length+1);
                sites[^1]=s;
            }
        }
        // The workshop in the yard is not needed any more: what was being made there is finished under the roof.
        void Absorb(Building house,string id)
        {
            Building old=null;
            foreach(var b in buildings)
                if(b.Lot==house.Lot && b.Ready && b.Rule.id==id && !b.Waits && !b.Improving && (!old || (b.transform.position-house.transform.position).sqrMagnitude<(old.transform.position-house.transform.position).sqrMagnitude)) old=b;
            if(!old) return;
            var room=house.Rooms.Find(s=>s.name==house.name+" "+id);
            if(room && old.Site && old.Site.Shop!=null) old.Site.Shop.Move(room.Shop);
            Remove(old);
        }

        // Where the hero can make things of this kind right now: the workshop before him or the one under his roof.
        public WorldSite StationFor(SiteKind kind)
        {
            if(!WorldSite.Makes(kind)) return null;
            WorldSite best=null;
            float near=interactionRange;
            foreach(var s in sites)
            {
                if(s.kind!=kind || !Ours(s.Lot) || !s.isActiveAndEnabled) continue;
                float far=s.Away(player.transform.position,out _)+(s.Shop.Busy?.4f:0);
                if(far>=near) continue;
                near=far;
                best=s;
            }
            return best;
        }
        // The workshops of the house the hero is in.
        public List<WorldSite> Indoors()
        {
            var list=new List<WorldSite>();
            foreach(var s in sites) if(s.Inner && Ours(s.Lot) && s.Away(player.transform.position,out _)<interactionRange) list.Add(s);
            return list;
        }
    }
}
