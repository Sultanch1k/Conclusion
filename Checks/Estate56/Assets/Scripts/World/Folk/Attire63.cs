using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    // Block 63. Rich clothes and jewellery on the person himself. They give no strength: they swallow coins and everybody sees them. [ТЕСТ] all numbers.
    public sealed class WearThing
    {
        public bool earned; public readonly string part, name, note; public readonly int coins, group, tone; public readonly Side[] sides;
        // Group: 0 coat, 1 hat, others stand alone. Tone: which of the four colours it takes, or -1.
        public WearThing(string part,string name,string note,int coins,int group,int tone,params Side[] sides) { this.part=part; this.name=name; this.note=note; this.coins=coins; this.group=group; this.tone=tone; this.sides=sides; }
        public bool SoldIn(Side s)=>!earned && (sides.Length==0 || Array.IndexOf(sides,s)>=0);
    }
    // What he has bought, one bit for each, and what is on him: the same bits and four colours, three bits for each.
    [Serializable] public sealed class AttireData
    {
        public int owned, worn;
        internal AttireData Sound() { owned&=Attire63.All; worn=Attire63.Clean(worn,owned); return this; }
    }

    public static class Attire63
    {
        public const int Coats=0, Hats=1, TintCost=30;
        public const int Kuntush=0, Feryaz=1, Khalat=2, Mantle=3, Belt=8, Boots=9, Chain=10, Brooch=11, Earring=12, RingRuby=13, RingDiamond=14, Sabre=15, BeltStrong=16, Bracers=17;
        public static readonly WearThing[] things=
        {
            new("Coat_Kuntush","Оксамитовий кунтуш","Золоті петлиці, рубінові ґудзики й розрізні рукави",900,0,0,Side.Host,Side.Crown,Side.Free),
            new("Coat_Feryaz","Парчева ферязь","Золоте листя по сукну й комір, шитий перлами",1200,0,0,Side.Tsar),
            new("Coat_Khalat","Бахчисарайський халат","Шовк, золоті смуги й соболина облямівка",1000,0,0,Side.Khan),
            new("Mantle","Плащ із соболиним коміром","Застібка зі смарагдом завбільшки з горіх",1500,2,2),
            new("Hat_Shlyk","Козацька шапка зі шликом","Соболь, золота китиця й рубін",250,1,1,Side.Host,Side.Free),
            new("Hat_Kolpak","Ковпак із чаплиним пером","Пір’я тримає діамантова шпилька",600,1,1,Side.Crown),
            new("Hat_Boyar","Висока соболина шапка","Такі носять у боярській думі",500,1,1,Side.Tsar),
            new("Hat_Turban","Тюрбан із рубіном","Білий муслін і перо над чолом",450,1,1,Side.Khan),
            new("Belt_Gold","Золототканий пояс","Його тчуть пів року. Видно здалеку",700,3,-1),
            new("Boots_Fine","Сап’янці","М’який сап’ян, гострий носок, золотий кант",180,4,3),
            new("Chain_Gold","Золотий ланцюг із медальйоном","Такі дарують послам",1800,5,-1),
            new("Brooch_Diamond","Діамантова зірка","Дев’ять діамантів у сріблі, носять під горлом",4000,6,-1),
            new("Earring_Ruby","Золотий кульчик","Один, у ліве вухо, з рубіновою краплею",300,7,-1),
            new("Ring_Ruby","Перстень із рубіном","Ним можна й листа запечатати",900,8,-1),
            new("Ring_Diamond","Перстень із діамантом","Один камінь вартий двора",6000,9,-1),
            new("Sabre_Gold","Шабля в золотих піхвах","Для свят, не для бою. Удару не додає",2500,10,-1),
            new("Belt_Strong","Пояс силача","Його не купити. Дають тому, чий удар булавою почула площа",0,3,-1){earned=true},
            new("Bracers_Copper","Мідні наручі","Важкі, у три обручі. З ними й рукави сидять інакше",650,11,-1)
        };
        public static readonly string[] tones={"Вишневий","Синій","Зелений","Фіалковий","Чорний","Слонова кістка"};
        public static readonly string[] toned={"Каптан","Шапка","Плащ","Чоботи"};
        public static readonly Color[] tints={new(.557f,.106f,.18f),new(.122f,.29f,.47f),new(.122f,.353f,.263f),new(.357f,.165f,.4f),new(.15f,.15f,.18f),new(.91f,.87f,.77f)};
        // The colours lie between the sixteenth and the last things.
        public const int All=0x3000FFFF; public static int Bit(int i)=>i<16?i:i+12;
        public static bool Has(int code,int i)=>(code&1<<Bit(i))!=0;
        public static int Tone(int code,int slot)=>Mathf.Min(tones.Length-1,code>>16+slot*3&7);
        public static int Toned(int code,int slot,int tone)=>code&~(7<<16+slot*3)|Mathf.Clamp(tone,0,tones.Length-1)<<16+slot*3;
        // One coat and one hat at a time.
        public static int With(int code,int i) { for(int k=0;k<things.Length;k++) if(things[k].group==things[i].group) code&=~(1<<Bit(k)); return code|1<<Bit(i); }
        public static int Without(int code,int i)=>code&~(1<<Bit(i));
        public static int Clean(int code,int owned)
        {
            int fine=code&0x0FFF0000; for(int s=0;s<4;s++) fine=Toned(fine,s,Tone(code,s)); for(int i=0;i<things.Length;i++) if(Has(code,i) && Has(owned,i)) fine=With(fine,i); return fine;
        }
        public static int Worth(int code) { int n=0; for(int i=0;i<things.Length;i++) if(Has(code,i)) n+=things[i].coins; return n; }
        public static string Title(int worth)=>worth<=0?"Просте вбрання":worth<800?"Охайне вбрання":worth<2500?"Заможне вбрання":worth<7000?"Панське вбрання":"Вбрання, на яке озирається весь базар";

        // ------------------------------------------------------------ on the figure
        static AttireKit kit; static Dictionary<string,SkinnedMeshRenderer> parts;
        static bool Ready()
        {
            if(kit) return true; if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null) return false; kit=Resources.Load<GameObject>("Attire/Kit")?.GetComponent<AttireKit>(); if(!kit) return false;
            parts=kit.GetComponentsInChildren<SkinnedMeshRenderer>(true).ToDictionary(r=>r.name); return true;
        }
        // What is too small to be seen from afar has no second mesh.
        static bool Small(string part)=>part.StartsWith("Ring_") || part.StartsWith("Earring") || part.StartsWith("Brooch");
        static readonly string[] slots={"Coat","Hat","Mantle","Boots"};
        static void Add(CharacterVisual v,string part,WearSlot slot,int tone)
        {
            if(v.Find(part)!=null || !parts.TryGetValue(part,out var src)) return; var like=v.Find("Head_M") ?? v.wardrobe[0]; var bones=v.GetComponentsInChildren<Transform>(true).GroupBy(t=>t.name).ToDictionary(g=>g.Key,g=>g.First());
            // A hand goes far from where it was in the workshop: a ring must not be thought out of sight.
            Bounds Wide(Bounds b,string id) { if(id.StartsWith("Ring_") && v.Find("Hands_M") is {} h) b.Encapsulate(h.near.localBounds); return b; }
            SkinnedMeshRenderer Hang(string name)
            {
                var from=parts[name]; var g=new GameObject(name); var on=like.near.transform; g.transform.SetParent(on.parent,false); g.transform.SetLocalPositionAndRotation(on.localPosition,on.localRotation); g.transform.localScale=on.localScale; g.layer=on.gameObject.layer;
                var r=g.AddComponent<SkinnedMeshRenderer>(); r.sharedMesh=from.sharedMesh; r.bones=from.bones.Select(b=>bones[b.name]).ToArray(); r.rootBone=bones[from.rootBone.name]; r.localBounds=Wide(from.localBounds,part); r.shadowCastingMode=like.near.shadowCastingMode; g.SetActive(false); return r;
            }
            var w=new WearPart{name=part,slot=slot,near=Hang(part),far=Small(part)?null:Hang(part+"_LOD1"),surfaces=src.sharedMaterials.Select(m=>m.name=="Rich"?"Rich"+(tone<0?"":slots[tone]):m.name).ToArray()};
            Glint67.Hang(w.near,part); v.wardrobe=v.wardrobe.Append(w).ToArray();
        }
        static WearSlot SlotOf(WearThing t)=>t.group switch { 0=>WearSlot.Coat, 1=>WearSlot.Hat, 2=>WearSlot.Bag, 3=>WearSlot.Belt, 4=>WearSlot.Feet, 7=>WearSlot.Ears, 8 or 9 or 11=>WearSlot.Wrists, 10=>WearSlot.Strap, _=>WearSlot.Neck };
        // The look of this person in these things. Nought gives back his own.
        public static CharacterOutfit Look(CharacterVisual v,CharacterOutfit own,int code)
        {
            if((code&All)==0 || !own || !v || !Ready()) return own;
            var on=things.Where((_,i)=>Has(code,i)).ToArray(); bool coat=on.Any(t=>t.group==0), belt=Has(code,Belt) || Has(code,BeltStrong);
            foreach(var t in on) Add(v,t.part,SlotOf(t),t.tone); if(Has(code,Kuntush)) Add(v,"Kuntush_Sleeves",WearSlot.Strap,0);
            var list=new List<string>();
            foreach(var p in own.parts)
            {
                if(v.Find(p) is not {} w) continue;
                if(coat && w.slot is WearSlot.Coat or WearSlot.Strap or WearSlot.Wrists or WearSlot.Bag or WearSlot.Belt && coat) continue;
                if(belt && w.slot==WearSlot.Belt || Has(code,Bracers) && p=="Bracers" || on.Any(t=>t.group==1) && w.slot is WearSlot.Hat or WearSlot.Hair && on.Any(t=>t.group==1) || Has(code,Boots) && w.slot==WearSlot.Feet || w.slot==WearSlot.Neck && (Has(code,Chain) || Has(code,Brooch))) continue;
                list.Add(p);
            }
            // Belts, chains and sheaths are cut for a full coat, so a short one gives way to a long one of the same cloth.
            if(!coat && (belt || Has(code,Mantle) || Has(code,Chain) || Has(code,Sabre))) { int at=list.IndexOf("Coat_Sleeveless"); if(at>=0) { list[at]="Zhupan"; list.Remove("Strap"); list.Remove("Bracers"); list.Remove("Pouch"); int s=list.IndexOf("Sash_M"); if(s>=0) list[s]="Sash_Wide"; } }
            if(coat && !belt && !Has(code,Feryaz)) list.Add("Sash_Wide"); if(on.Any(t=>t.group==1)) list.Add("Hair_Short");
            list.AddRange(on.Select(t=>t.part)); if(Has(code,Kuntush)) list.Add("Kuntush_Sleeves");
            var look=ScriptableObject.CreateInstance<CharacterOutfit>(); look.name=own.name; look.parts=list.Where(p=>v.Find(p)!=null).Distinct().ToArray(); look.scale=own.scale; look.manner=own.manner;
            var dyes=own.dyes.ToList(); foreach(var m in parts.Values.SelectMany(r=>r.sharedMaterials).Distinct()) if(m && m.name!="Rich" && dyes.All(d=>d.surface!=m.name)) dyes.Add(new Dye{surface=m.name,material=m});
            for(int s=0;s<slots.Length;s++) dyes.Add(new Dye{surface="Rich"+slots[s],material=kit.rich[Tone(code,s)]}); dyes.Add(new Dye{surface="Rich",material=kit.rich[0]}); look.dyes=dyes.ToArray(); return look;
        }
        static readonly Dictionary<string,Texture2D> icons=new();
        public static Texture2D Icon(string part) { if(!icons.TryGetValue(part,out var t) || !t) icons[part]=t=Resources.Load<Texture2D>("Attire/Icons/"+part); return t; }
    }

    // The place of the tailor and the goldsmith: he stands there in the dress of his country.
    public sealed class TailorStand : MonoBehaviour { public Side side; public Transform figure; }

    public sealed partial class HamletServer
    {
        // Checked by Attire63Scout: level, free, not under the hand of anything else. The third number is the turn.
        internal static readonly Dictionary<Side,Vector3> tailorSpots=new() { [Side.Host]=new(-192.2f,73.5f,3f), [Side.Crown]=new(-747.8f,76.9f,-1f), [Side.Free]=new(581.7f,-352.9f,148f), [Side.Tsar]=new(-14.0f,686.7f,-1f), [Side.Khan]=new(-58.1f,-742.8f,-103f) };
        internal const int AttireBuy=0, AttireWear=1, AttireTint=2; public const float tailor63=3.6f;
        readonly Dictionary<Side,TailorStand> tailors=new(); public IEnumerable<TailorStand> Tailors=>tailors.Values;
        public TailorStand TailorOf(Side s)=>tailors.TryGetValue(s,out var t)?t:null;
        public Vector3 BeforeTailor(Side s)=>land.Rest(TailorOf(s).transform.position+TailorOf(s).transform.forward*1.9f);
        public AttireData Attire=>Hero.Stable.attire;
        public bool AttireAct(int op,int n=0)=>Stabling(Owner,HorseAct.Attire,op,n);
        internal string ServeAttire(Fighter f,int op,int n,out bool ok)
        {
            ok=false; if(!Market56 || !land || n<0) return null; var a=f.Stable.attire; int i=n&255, tone=n>>8&7; if(tone>=Attire63.tones.Length) return null;
            var by=tailors.Values.FirstOrDefault(t=>t && Flat56(f.Place,t.transform.position)<tailor63+Late);
            switch(op)
            {
                case AttireBuy:
                {
                    if(i>=Attire63.things.Length) return null; var t=Attire63.things[i]; if(!by) return "Підійдіть до кравця"; if(Attire63.Has(a.owned,i)) return "Ця річ у вас уже є"; if(!t.SoldIn(by.side)) return "Тут такого не шиють";
                    if(!f.Bag.Take(Item.Coin,t.coins)) return $"Потрібно монет: {t.coins}";
                    a.owned|=1<<Attire63.Bit(i); a.worn=Attire63.With(t.tone<0?a.worn:Attire63.Toned(a.worn,t.tone,tone),i); Debug.Log($"ATTIRE63 {f.Name} buys {t.part} for {t.coins}"); Seen63(f); ok=true; return $"Куплено: {t.name}";
                }
                case AttireWear:
                    if(i>=Attire63.things.Length || !Attire63.Has(a.owned,i)) return null; a.worn=Attire63.Has(a.worn,i)?Attire63.Without(a.worn,i):Attire63.With(a.worn,i); Seen63(f); ok=true; return "";
                case AttireTint:
                    if(i>3) return null; if(!by) return "Підійдіть до кравця"; if(Attire63.Tone(a.worn,i)==tone) return null; if(!Attire63.things.Where((t,k)=>t.tone==i && Attire63.Has(a.owned,k)).Any()) return null;
                    if(!f.Bag.Take(Item.Coin,Attire63.TintCost)) return $"Потрібно монет: {Attire63.TintCost}"; a.worn=Attire63.Toned(a.worn,i,tone); Seen63(f); ok=true; return "Перефарбовано";
            }
            return null;
        }
        void Seen63(Fighter f) { SaveSoon(); int slot=f==Hero?0:Company.FirstOrDefault(c=>c.who==f.Body.transform).slot; if(Link.Current && (f==Hero || slot>0)) Link.Current.TellWear(slot,f.Stable.attire.worn); }

        // ------------------------------------------------------------ what is seen
        sealed class Dressed { public CharacterOutfit own, made; public int code; }
        readonly Dictionary<Transform,Dressed> dressed=new(); float dressedAt;
        int CodeOf(Transform who,int slot)
        {
            int c; if(who==player.transform) c=Attire.worn; else if(!Visiting) c=who.GetComponent<Visitor>() is {} v?v.Fighter.Stable.attire.worn:0; else c=Link.Current?Link.Current.WearOf(slot):0;
            // One great thing is enough for one place.
            if((c&Attire63.All)==0) return c; foreach(var (id,has) in shown) if(has.who==who) c=id switch { "Sabre"=>Attire63.Without(c,Attire63.Sabre), "Sword"=>Attire63.Without(c,Attire63.Mantle), "Fang" or "Clasp" or "Torc" or "Pectoral"=>Attire63.Without(Attire63.Without(c,Attire63.Chain),Attire63.Brooch), _=>c }; return c;
        }
        void ShowAttire()
        {
            if(!Market56 || Dedicated.Headless || !player || Time.unscaledTime<dressedAt || SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null) return; dressedAt=Time.unscaledTime+.25f;
            Clad63(player.transform,0); foreach(var (who,_,slot) in Company) if(who) Clad63(who,slot);
            foreach(var gone in dressed.Keys.Where(k=>!k).ToArray()) { if(dressed[gone].made) Destroy(dressed[gone].made); dressed.Remove(gone); }
        }
        void Clad63(Transform who,int slot)
        {
            int code=CodeOf(who,slot); dressed.TryGetValue(who,out var d); if(d==null && (code&Attire63.All)==0 || d!=null && d.code==code) return; var pose=who.GetComponent<VillagerPose>(); if(!pose || !pose.visual) return;
            if(d==null) dressed[who]=d=new Dressed{own=pose.Plain}; var old=d.made; var look=Attire63.Look(pose.visual,d.own,code); d.code=code; d.made=look==d.own?null:look; pose.Clad(look); if(old) Destroy(old);
        }
        public CharacterOutfit OwnLook=>dressed.TryGetValue(player.transform,out var d)?d.own:player.GetComponent<VillagerPose>().Plain;

        // A living figure without a life: for the tailor and for the glass in which one tries things on.
        internal CharacterVisual Figure63(Transform at,CharacterOutfit own,int code)
        {
            var from=companion.GetComponent<VillagerPose>().visual; var v=Instantiate(from,at); v.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity); v.wardrobe=v.wardrobe.ToArray(); foreach(var c in v.GetComponentsInChildren<Collider>()) Destroy(c);
            v.Apply(Attire63.Look(v,own,code)); return v;
        }
        static int Country63(Side s)=>s switch { Side.Host=>Code63(0,4,8,9,12), Side.Crown=>Attire63.Toned(Attire63.Toned(Code63(0,5,8,9,15),0,1),1,1), Side.Free=>Attire63.Toned(Code63(0,4,9,15),0,4), Side.Tsar=>Attire63.Toned(Attire63.Toned(Code63(1,6,9,10),0,2),1,2), _=>Attire63.Toned(Code63(2,7,8,9),0,3) };
        static int Code63(params int[] l)=>l.Aggregate(0,Attire63.With);
        void SetTailors()
        {
            foreach(var (side,s) in tailorSpots)
            {
                var g=new GameObject("tailor "+side).transform; g.SetParent(Addresses.Current.transform,false); g.SetPositionAndRotation(land.Rest(new Vector3(s.x,0,s.y)),Quaternion.Euler(0,s.z,0));
                var box=g.gameObject.AddComponent<BoxCollider>(); box.center=new(0,.9f,0); box.size=new(2.5f,1.8f,.7f); var o=g.gameObject.AddComponent<NavMeshObstacle>(); o.shape=NavMeshObstacleShape.Box; o.center=box.center; o.size=box.size; o.carving=true; o.carvingTimeToStationary=0;
                var t=g.gameObject.AddComponent<TailorStand>(); t.side=side; tailors[side]=t; if(Dedicated.Headless || SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null) continue;
                void Put(string id,Vector3 at,float turn) { if(Resources.Load<GameObject>("Luxury/"+id) is not {} look) return; var v=Instantiate(look,g); foreach(var c in v.GetComponentsInChildren<Collider>()) Destroy(c); v.transform.SetLocalPositionAndRotation(at,Quaternion.Euler(0,turn,0)); }
                Put("Lux_Carpet",new(0,.03f,.35f),0); Put("Lux_Mirror",new(-.95f,.05f,-.05f),160); Put("Lux_Casket",new(.95f,.05f,0),190);
                t.figure=new GameObject("master").transform; t.figure.SetParent(g,false); t.figure.localPosition=new(0,.06f,0); Figure63(t.figure,companionLooks[((int)side+1)%companionLooks.Length],Country63(side));
            }
        }
    }
}
