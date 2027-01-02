using System;
using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    // [ТЕСТ] What there is to do while the villages sleep.
    [Serializable] public sealed class NightRules
    {
        [Header("Old silver burns with a blue flame. By the hours of the clock")] public float from=21, till=5;
        [Tooltip("Fires in one night, and one more for every so many players after the first")] public int hoards=3, company=2;
        [Tooltip("Seconds of digging for one man with an iron pick")] public int dig=9;
        public float steel=1.6f;
        [Tooltip("The least way from a yard, from the next fire and from a player")] public float yard=26, apart=70, away=45;
        public int coins=40, coinsMore=70;
        [Tooltip("How often somebody else comes for the same silver, how many of them")] public float rivals=.6f;
        public int band=2;
        [Tooltip("A band at its hideout sleeps too. The share of its usual watchfulness that is left")] public float doze=.45f;
    }

    public sealed partial class HamletServer
    {
        NightRules Silver=>farm.nights;
        // The number of the last night whose fires were lit, counted from one.
        int kindled;
        static readonly (Item item,int least,int most)[] silver={(Item.Steel,2,4),(Item.Powder,5,9),(Item.Bullet,8,14),(Item.Glass,2,4),(Item.Nails,8,16),(Item.Sabre,1,1),(Item.Mead,2,3),(Item.Candle,3,6)};
        public bool HoardHour=>Hour>=Silver.from || Hour<Silver.till;

        void HoardTick()
        {
            if(!land || !HoardHour) return;
            int night=1+(int)Math.Floor((Seconds/3600+8-Silver.from)/24);
            // In the small hours nothing new is lit: it would go out at once.
            if(night<=kindled || night<1 || Hour<Silver.till) return;
            kindled=night;
            int n=Kindle(night);
            if(n==0) return;
            var first=Packs.FindLast(b=>b.Hoard);
            Tell($"Синій вогонь над скарбом:  {land.Whither(first.transform.position)}  •  візьміть кайло");
            SaveSoon();
        }

        // Fires stand in the open country, where a man can walk, and never at anybody's door.
        internal int Kindle(int night)
        {
            var dice=new System.Random(1648+night*7919);
            int want=Silver.hoards+Mathf.Max(0,Fighters.Count-1)/Mathf.Max(1,Silver.company), lit=0;
            var way=new NavMeshPath();
            // The first one is by the old fair, the others near the people of every land.
            var homes=Array.FindAll(land.lots,l=>Taken(Array.IndexOf(land.lots,l)));
            for(int i=0;i<400 && lit<want;i++)
            {
                float reach=Mathf.Min(land.half-16,240);
                var mid=lit>0 && homes.Length>0?homes[dice.Next(homes.Length)].gate:default;
                var at=land.Rest(new Vector3(mid.x+(float)(dice.NextDouble()*2-1)*reach,0,mid.y+(float)(dice.NextDouble()*2-1)*reach));
                if(Mathf.Abs(at.x)>land.half-16 || Mathf.Abs(at.z)>land.half-16) continue;
                if(!NavMesh.SamplePosition(at,out var ground,1.2f,NavMesh.AllAreas) || !Wilderness(ground.position)) continue;
                if(Packs.Exists(b=>b.Hoard && (b.transform.position-ground.position).sqrMagnitude<Silver.apart*Silver.apart)) continue;
                if(Fighters.Exists(f=>!f.Gone && (f.Place-ground.position).sqrMagnitude<Silver.away*Silver.away)) continue;
                if(Physics.CheckSphere(ground.position+Vector3.up*1.4f,1.1f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) continue;
                if(!NavMesh.CalculatePath(mid==default?Pantry.access.position:land.Rest(new Vector3(mid.x,0,mid.y)),ground.position,NavMesh.AllAreas,way) || way.status!=NavMeshPathStatus.PathComplete) continue;
                Bury(ground.position,night,lit++,dice);
            }
            return lit;
        }
        bool Wilderness(Vector3 p)
        {
            if(InYard(p) || Array.Exists(land.lots,l=>l.Holds(p,-Silver.yard))) return false;
            if(House.Around(p,8) || !Dry(p)) return false;
            var spot=new Vector2(p.x,p.z);
            return !Array.Exists(folk,n=>n && (n.transform.position-p).sqrMagnitude<Silver.yard*Silver.yard) && !Array.Exists(farm.war.posts,x=>Vector3.Distance(SpotOf(x),p)<Silver.yard) && !Array.Exists(land.places,x=>x.chart && Vector2.Distance(x.at,spot)<Mathf.Min(x.radius*.7f,Silver.yard));
        }
        // Neither in the river nor on its wet bank.
        bool Dry(Vector3 p)
        {
            for(int a=0;a<360;a+=45) if(land.Height(p+Quaternion.Euler(0,a,0)*Vector3.forward*3.5f)<-.05f) return false;
            return land.Height(p)>=-.05f;
        }
        internal Belongings Bury(Vector3 at,int night,int number,System.Random dice)
        {
            var b=PutPack(new PackData{id=$"Hoard {night}-{number}",at=at,until=Seconds+((Silver.till-Hour+24)%24)*3600});
            b.Goods.Add(Item.Coin,Silver.coins+dice.Next(Silver.coinsMore+1));
            var (item,least,most)=silver[dice.Next(silver.Length)];
            b.Goods.Add(item,least+dice.Next(most-least+1));
            return b;
        }

        // The same request begins the work and ends it. Whoever walks away stops too.
        internal string Dig(Belongings b,Fighter f)
        {
            if(f.Dig==b) { f.Dig=null; return "Копання припинено"; }
            if(Gear.Best(f.Bag,SiteKind.Vein)==Item.Count) return "Скарб закопано глибоко  •  потрібне кайло";
            if(RelicNo(b,f) is {} no) return no;
            if(f.Rides) f.Dismount();
            f.Dig=b;
            f.digFrom=f.Place;
            return "Копаєте  •  стійте на місці";
        }
        // A guest sees himself dig at once, the host counts.
        internal void SeeDig(Transform t) { if(t && t.TryGetComponent<Belongings>(out var b) && b.Buried) Dig(b,Hero); }
        void DigTick(Fighter f,float dt)
        {
            if(f.Dig is null) return;
            var b=f.Dig;
            if(!b || !b.Buried || f.Helpless || f.Work || f.Seat || f.Striking || f.Drawing || Vector2.Distance(new Vector2(f.Place.x,f.Place.z),new Vector2(f.digFrom.x,f.digFrom.z))>.7f) { f.Dig=null; return; }
            if(Visiting) return;
            var tool=Gear.Best(f.Bag,SiteKind.Vein);
            if(tool==Item.Count) { f.Dig=null; return; }
            float before=b.Dug, half=Silver.dig*.5f;
            b.Dug=Mathf.Min(Silver.dig,before+dt*(Gear.Steel(tool)?Silver.steel:1));
            if((int)(before/2)!=(int)(b.Dug/2)) Blunt(f,SiteKind.Vein);
            if(before<half && b.Dug>=half && (RelicIn(b)>=0 || luck()<Silver.rivals)) Rivals(b);
            if(b.Buried) return;
            Unearth(b,f);
            foreach(var d in Fighters) if(d.Dig==b) { d.Dig=null; Say(d,"Кайло вдарило об залізо  •  ‹E›, щоб забрати скарб"); }
            // What was dug out does not go back into the ground at dawn.
            b.Until=Seconds+DropHours*3600;
            SaveSoon();
        }
        // They saw the light as well. The band sits down by the pit when nobody is there to fight with, and leaves when nobody looks.
        internal bool Rivals(Belongings b)
        {
            if(Raiding || Lurking || robbers.Length==0) return false;
            var near=Fighters.FindAll(f=>!f.Gone && (f.Place-b.transform.position).sqrMagnitude<30*30);
            int n=Mathf.Min(Plain,Silver.band+Mathf.Max(0,near.Count-1));
            if(!Gather(new Quest{id=b.name,kind=QuestKind.Hunt,target="Bandit",need=n,tier=Mathf.Max(1,n),at=b.transform.position})) return false;
            foreach(var f in near) Say(f,"Із темряви чути кроки  •  хтось іще прийшов по скарб");
            return true;
        }
    }
}
