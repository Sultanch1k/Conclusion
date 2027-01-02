using System;
using System.Collections.Generic;
using UnityEngine;

namespace Conclusion.World
{
    [Serializable] public sealed class CropRule
    {
        public Item item;
        [Tooltip("What goes into the ground. A vegetable is planted from itself")] public Item seed;
        public int sown, yield;
        [Tooltip("Game hours in the ground")] public float hours;
        [Tooltip("As in: sow what")] public string name;
        [Tooltip("Where the first ones come from")] public string from;
        public Color32 leaf, fruit;
    }

    // [ТЕСТ] What grows on a field besides rye, what manure gives, and why the same thing should not be sown twice.
    [Serializable] public sealed class GardenRules
    {
        [Tooltip("Health a bandage gives")] public float bandage=45;
        [Tooltip("Compost for one field, what it adds to the harvest and what part of the time it saves")] public int compost=2;
        public float rich=.5f, sooner=.25f;
        [Tooltip("The ground is tired of the same crop")] public float tired=.3f;
        [Tooltip("A vegetable stands this much longer than rye would with the same hours. The hours themselves are those of the calm game, the quick one hurries all crops alike")] public float slower=2;
        public const float Calm=72;
        public CropRule[] crops={
            new(){item=Item.Grain,seed=Item.Seeds,sown=5,yield=30,hours=72,name="жито",from="насіння є в Микити",leaf=new(118,150,62,255),fruit=new(222,178,82,255)},
            new(){item=Item.Onion,seed=Item.Onion,sown=3,yield=16,hours=48,name="цибулю",from="у мельників Криничного",leaf=new(92,146,74,255),fruit=new(214,158,84,255)},
            new(){item=Item.Cabbage,seed=Item.Cabbage,sown=3,yield=14,hours=60,name="капусту",from="в ігумена монастиря",leaf=new(120,168,104,255),fruit=new(190,214,150,255)},
            new(){item=Item.Beet,seed=Item.Beet,sown=3,yield=16,hours=60,name="буряк",from="на торговиці",leaf=new(96,128,66,255),fruit=new(140,40,74,255)},
            new(){item=Item.Hops,seed=Item.Hops,sown=2,yield=12,hours=84,name="хміль",from="у шинкарів, коли вам довіряють",leaf=new(96,142,66,255),fruit=new(176,196,96,255)},
            new(){item=Item.Hemp,seed=Item.Hemp,sown=3,yield=14,hours=72,name="коноплі",from="на Січі, коли вам довіряють",leaf=new(82,130,70,255),fruit=new(134,158,84,255)}
        };
        public CropRule Of(Item i)=>Array.Find(crops,c=>c.item==i) ?? crops[0];
        public bool Grows(Item i)=>Array.Exists(crops,c=>c.item==i);
    }

    // What can be eaten, the strongest first.
    [Serializable] public sealed class Dish { public Item item; public float sates, heals; public bool hearty; }
    public static class Meals
    {
        // [ТЕСТ]
        public static readonly Dish[] all={
            new(){item=Item.Borscht,sates=65,heals=40,hearty=true}, new(){item=Item.Soup,sates=55,heals=35,hearty=true},
            new(){item=Item.FriedFish,sates=40,heals=25}, new(){item=Item.Food,sates=25,heals=0}
        };
        public static Dish Of(Item i)=>Array.Find(all,d=>d.item==i);
        public static bool Is(Item i)=>Of(i)!=null;
        // Bread is what a hand takes for a small hunger, a dinner for a big one.
        public static Item Best(Stock bag,float satiety)
        {
            Item last=Item.Count;
            foreach(var d in all)
            {
                if(bag[d.item]==0) continue;
                last=d.item;
                if(100-satiety>=d.sates*.7f) return d.item;
            }
            return last;
        }
        public static int Count(Stock bag) { int n=0; foreach(var d in all) n+=bag[d.item]; return n; }
    }

    public sealed partial class HamletServer
    {
        internal GardenRules Garden=>farm.garden;
        // Null when it is done, or why not. Compost goes under the crop, anything else is planted.
        public string Sow(string sender,WorldSite s,Item what)
        {
            if(!Active || sender!=Owner || Helpless || !s || s.Plot==null) return "Немає доступу";
            if(!Visiting) return Sow(Hero,s,what);
            if(Link.Current) Link.Current.AskSow(Ticket(s.transform),what);
            return null;
        }
        internal string ServeSow(Visitor v,string ticket,Item what)
        {
            var s=Array.Find(sites,x=>x.Plot!=null && Ticket(x.transform)==ticket);
            return s?Sow(v.Fighter,s,what):"Немає доступу";
        }
        string Sow(Fighter f,WorldSite s,Item what)
        {
            if(f.Helpless) return "Ви поранені";
            if(s.Lot!=LotOf(f) && !(Market56 && IsShared(s.Lot))) return "Це чуже поле";
            if(Vector3.Distance(f.Place,s.access.position)>reach+2.5f) return "Підійдіть ближче";
            if(IsShared(s.Lot) && Strip56(f,s) is {} kept) return kept;
            if(what==Item.Compost)
            {
                if(s.Plot.Fed) return "Поле вже вгноєне";
                if(s.Plot.Stage is not (Phase.Empty or Phase.Sowing)) return "Гній заорюють до сівби";
                if(!f.Bag.Take(Item.Compost,Garden.compost)) return $"Потрібно {Garden.compost} компосту в наплічнику";
                s.Plot.Fed=true;
                Train(f,Skill.Farming,.5*farm.xpPerHour);
                SaveSoon();
                return $"Поле вгноєне  •  врожай +{Mathf.RoundToInt(Garden.rich*100)}%, достигне раніше";
            }
            if(!Garden.Grows(what)) return "Таке не сіють";
            if(s.Plot.Stage!=Phase.Empty) return "Поле вже зайняте";
            var c=Garden.Of(what);
            if(f.Bag[c.seed]<c.sown) return $"Потрібно {c.sown}: {Labels.Name(c.seed).ToLower()} у наплічнику";
            s.Plot.Plan=what;
            return f.guest is {} v?Till(v,s):BeginWork(s);
        }
        // For the choice over an empty field.
        public IEnumerable<CropRule> Sowable(Stock bag)
        {
            foreach(var c in Garden.crops) if(bag[c.seed]>=c.sown) yield return c;
        }
        string Reaped(Item crop,string where)=>$"Врожай зібрано  •  {Labels.Name(crop).ToLower()} {where}";

        // A dish or a bandage used from the backpack.
        public bool Consume(string sender,Item what)
        {
            if(!Active || sender!=Owner || Helpless || Bag[what]==0 || !(Meals.Is(what) || what==Item.Bandage)) return false;
            if(!Visiting) return what==Item.Bandage?Bandage(Hero):Eat(Hero,what);
            if(Link.Current) Link.Current.AskMeal(what);
            return true;
        }
        internal string ServeMeal(Visitor v,Item what) { if(what==Item.Bandage) Bandage(v.Fighter); else Eat(v.Fighter,what); return null; }
        internal bool Bandage(Fighter f)
        {
            if(f.Helpless || f.Health>=hunt.health*.95f || !f.Bag.Take(Item.Bandage,1)) return false;
            f.Health=Mathf.Min(hunt.health,f.Health+farm.garden.bandage);
            Say(f,$"Рану перев’язано  •  здоров’я {Mathf.RoundToInt(f.Health)}");
            SaveSoon();
            return true;
        }
    }

    // Beds of a vegetable garden: made once for every crop out of a few faces, in the room of the old corn.
    public static class CropLook
    {
        static readonly Dictionary<(Item,bool),Mesh> made=new();
        public static Mesh Of(CropRule c,bool ripe,Bounds room)
        {
            if(made.TryGetValue((c.item,ripe),out var m) && m) return m;
            var v=new List<Vector3>(); var leaf=new List<int>(); var fruit=new List<int>();
            var random=new System.Random((int)c.item*7+1);
            float R(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
            void Blade(List<int> to,Vector3 root,Vector3 tip,float width)
            {
                var side=Vector3.Cross(tip-root,Vector3.up).normalized*width;
                if(side.sqrMagnitude<1e-6f) side=Vector3.right*width;
                var mid=Vector3.Lerp(root,tip,.55f)+Vector3.up*.03f;
                int n=v.Count;
                foreach(var p in new[]{root,mid-side,mid+side,tip,root,mid-side,mid+side,tip}) v.Add(p);
                to.AddRange(new[]{n,n+1,n+2,n+1,n+3,n+2,n+4,n+6,n+5,n+5,n+6,n+7});
            }
            void Ball(List<int> to,Vector3 at,float r,float tall)
            {
                const int k=6;
                for(int ring=0;ring<2;ring++) for(int i=0;i<k;i++)
                {
                    float a=i*Mathf.PI*2/k, b=(i+1)*Mathf.PI*2/k, y0=ring==0?-.35f:.35f;
                    Vector3 P(float t,float y,float s)=>at+new Vector3(Mathf.Cos(t)*r*s,y*r*tall,Mathf.Sin(t)*r*s);
                    int n=v.Count;
                    if(ring==0) { v.Add(P(a,-.35f,1)); v.Add(P(a,.4f,.85f)); v.Add(P(b,.4f,.85f)); v.Add(P(b,-.35f,1)); to.AddRange(new[]{n,n+1,n+2,n,n+2,n+3}); }
                    else { v.Add(P(a,.4f,.85f)); v.Add(P(0,1,0)); v.Add(P(b,.4f,.85f)); to.AddRange(new[]{n,n+1,n+2}); }
                }
            }
            bool tall=c.item is Item.Hops or Item.Hemp;
            float step=c.item==Item.Hops?1.1f:c.item==Item.Hemp?.38f:c.item==Item.Cabbage?.75f:.55f, row=c.item==Item.Hemp?.55f:.85f, y=room.min.y;
            for(float z=room.min.z+.45f;z<room.max.z-.25f;z+=row) for(float x=room.min.x+.4f;x<room.max.x-.25f;x+=step)
            {
                var at=new Vector3(x+R(-.07f,.07f),y,z+R(-.06f,.06f));
                switch(c.item)
                {
                    case Item.Cabbage:
                        for(int i=0;i<6;i++) { float a=i*1.047f+R(-.2f,.2f); Blade(leaf,at,at+new Vector3(Mathf.Cos(a)*.3f,.16f,Mathf.Sin(a)*.3f),.12f); }
                        if(ripe) Ball(fruit,at+Vector3.up*.12f,.17f,.9f);
                        break;
                    case Item.Onion:
                        for(int i=0;i<4;i++) { float a=i*1.57f+R(-.3f,.3f); Blade(leaf,at,at+new Vector3(Mathf.Cos(a)*.1f,.42f,Mathf.Sin(a)*.1f),.022f); }
                        if(ripe) Ball(fruit,at+Vector3.up*.03f,.085f,1);
                        break;
                    case Item.Beet:
                        for(int i=0;i<5;i++) { float a=i*1.257f+R(-.3f,.3f); Blade(leaf,at,at+new Vector3(Mathf.Cos(a)*.2f,.3f,Mathf.Sin(a)*.2f),.06f); }
                        if(ripe) Ball(fruit,at+Vector3.up*.02f,.11f,1);
                        break;
                    case Item.Hops:
                        Blade(leaf,at,at+Vector3.up*1.75f,.035f);
                        for(int i=0;i<12;i++) { float a=i*2.1f, h=.2f+i*.125f; Blade(leaf,at+Vector3.up*h,at+new Vector3(Mathf.Cos(a)*.24f,h+.06f,Mathf.Sin(a)*.24f),.08f); if(ripe && i%2==1) Ball(fruit,at+new Vector3(Mathf.Cos(a+1)*.17f,h-.04f,Mathf.Sin(a+1)*.17f),.055f,1.4f); }
                        break;
                    default:
                        for(int i=0;i<5;i++) { float a=i*2.2f+R(-.3f,.3f), h=.25f+i*.2f; Blade(leaf,at+Vector3.up*(h-.25f),at+new Vector3(Mathf.Cos(a)*.17f,h+.15f,Mathf.Sin(a)*.17f),.035f); }
                        if(ripe) Ball(fruit,at+Vector3.up*1.2f,.06f,1.6f);
                        break;
                }
            }
            m=new Mesh{name="Crop "+c.item,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            m.SetVertices(v);
            m.subMeshCount=2;
            m.SetTriangles(leaf,0); m.SetTriangles(fruit,1);
            m.RecalculateNormals(); m.RecalculateBounds();
            return made[(c.item,ripe)]=m;
        }
        static readonly Dictionary<Color32,Material> dyes=new();
        public static Material Dye(Material like,Color32 c)
        {
            if(dyes.TryGetValue(c,out var m) && m) return m;
            m=new Material(like){name="Crop dye"};
            m.SetColor("_BaseColor",c);
            m.SetTexture("_BaseMap",null);
            return dyes[c]=m;
        }
    }
}
