using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    // Where a great thing hangs on its master. In the space of the bone, worked out by RelicArt.
    public sealed class RelicThing : MonoBehaviour { public HumanBodyBones bone=HumanBodyBones.Hips; public Vector3 at; public Quaternion lie=Quaternion.identity; }

    // One in the whole world. The people are real, the things and what is told of them are ours [ПРОПОЗИЦІЯ]. All numbers are a [ТЕСТ].
    public sealed class RelicRule
    {
        public readonly string id, name, horse, teller, knower, tale, word; public readonly Item asks; public readonly int n; public readonly string[] places;
        public RelicRule(string id,string name,string horse,string teller,string tale,string knower,Item asks,int n,string word,params string[] places)
        { this.id=id; this.name=name; this.horse=horse; this.teller=teller; this.tale=tale; this.knower=knower; this.asks=asks; this.n=n; this.word=word; this.places=places; }
    }
    // Who has it, who had it, where it lies now. The round grows each time the earth takes it back, and old knowledge is worth nothing.
    [Serializable] public sealed class RelicData { public string id="", who="", name=""; public string[] past={}; public int round, place=-1; public double seen; public Vector3 at; }

    public sealed partial class HamletServer
    {
        // Real days without its master after which the earth takes it back. The clock goes only while the server does.
        public const int relicDays=14;
        const double realDay=86400*72d;
        public static readonly RelicRule[] relics={
            new("Pernach","Золотий пернач Хмельницького","Khmel","Іван Чорнота","Після бою під Жовтими Водами гетьман повернувся без пернача. Коня під ним поранили, і поки джура ловив Буревія, пернач зник. Возив тоді поранених Гнат, візник із ярмарку. Він бачив більше, ніж каже.",
                "Гнат",Item.Mead,2,"Було таке. Джура той помер у мене на возі. Сказав, що закопав пернач, аби ворогу не дістався. Кінь гетьманський і досі озирається в той бік.","Дике Поле","Козача балка","Чумацька криниця"),
            new("Sabre","Чорна шабля Богуна","Bohun","Дем’ян","Богун мав шаблю чорну, без жодного блиску, щоб місяць уночі не виказав. Одного разу повернувся пішки й без неї. Зброяр Мартин лагодив її піхви, його й питай.",
                "Мартин",Item.Steel,3,"Руків’я я робив. Богун сховав шаблю сам, коли його обступили, і вивів людей болотом. А Чорний Лис знає дорогу туди, та коня не спитаєш.","Чорний ліс","Лиса Гірка","Байрак"),
            new("Fang","Вовче ікло Сірка","Sirko","Омелян","Кажуть, Сірко вмів обернутися вовком. Може, й брешуть. Але ікло в сріблі він носив на шиї, і коли загубив його, три дні ні з ким не говорив. Ловчий Северин тоді бачив дивний слід.",
                "Северин",Item.Hide,4,"Слід був вовчий, а поруч кінський. Дійшли вони до одного місця й там покрутилися. Перевертень іржав, наче прощався. Я туди більше не ходжу.","Дальній бір","Межовий камінь","Стара борть"),
            new("Clasp","Діамантова застібка Вишневецьких","Yarema","Матей","Князь Ярема застібав плащ зорею з діамантів. Коли двір утікав за Дніпро, скриню з коштовностями везли окремо. До Вісли вона не доїхала. Підстароста Сидір рахував вози.",
                "Сидір",Item.Candle,5,"Одного воза бракувало, правда. Візниця клявся, що закопав скриню й позначив місце. Його не знайшли. Поставлю за нього свічку, а ти шукай.","Руїни замку","Панські лани","Смолярня"),
            new("Dagger","Смарагдовий кинджал Гіреїв","Giray","Селім","Хан подарував кинджал послові, посол поїхав і не повернувся. Три смарагди на руків’ї, як три місяці. Гюльнар готувала послові трунок на дорогу, вона чула, куди він їде.",
                "Гюльнар",Item.Comb,3,"Він боявся своїх більше, ніж чужих. Казав, сховає ханський дар там, де сіль виїдає сліди. Алмаз прийшов додому сам, без вершника.","Соляні ями","Соляна застава","Чумацький стан"),
            new("Torc","Золота гривна Тугай-бея","Tugay","Темір","Гривну Тугай-бей зняв із шиї і віддав побратимові на знак миру. Побратим загинув, а гривна не знайшлася. Осман стріляв у тому бою поруч.",
                "Осман",Item.Arrow,20,"Ми поховали його по-степовому, швидко. Гривну поклали поруч, так велів бей. Якщо земля її віддасть, значить, ти гідний. Степовий Вогонь тебе впізнає.","Дике Поле","Нижній перевіз","Козача балка"),
            new("Pectoral","Скіфська золота пектораль","","Варлаам","У монастирському літописі є рядок про золото степових царів, старше за всі наші церкви. Гончар Панас приносив мені черепок із таким самим візерунком.",
                "Панас",Item.Clay,8,"Черепок? Знайшов, коли глину копав. Там земля насипана людьми, не Богом. Глибше я не поліз, бо вночі там горить синє.","Княжа могила","Сторожова могила","Каплиця"),
            new("Sword","Меч Байди","","Солоха","Пісню про Байду співають у кожному шинку, а про меч його мовчать. Перший отаман на Дніпрі мав меч із рубіном, важкий, як гріх. Лук’ян п’яний хвалився, що дід його той меч ховав.",
                "Лук’ян",Item.Powder,5,"Дід мій, правда. Сховали, щоб ніхто не назвався новим Байдою. Сто років минуло. Може, вже й час. Іди, тільки не сам: туди ще хтось ходить.","Козацький перевіз","Рудний млин","Північна переправа")};
        int relicTurn; float relicLook;
        public static RelicRule RelicOf(string id)=>Array.Find(relics,r=>r.id==id);
        public RelicData Relic(int i)
        {
            if(Array.Find(firmLand.relics,x=>x.id==relics[i].id) is {} d) return d;
            d=new RelicData{id=relics[i].id}; firmLand.relics=firmLand.relics.Append(d).ToArray(); return d;
        }
        public bool Mine(RelicData d)=>Visiting?d.name==Self2:d.who!="" && d.who==Myself;
        // Nothing, heard of it, knows where.
        public int Trail(Fighter f,int i) { int t=f.Stable.trail[i], r=Relic(i).round; return t/10==r?t%10:0; }
        public Vector3? RelicPlace(int i)
        {
            var d=Relic(i); var t=Trail(Hero,i);
            if(d.name!="") return null;
            if(t<2) return NeighbourNamed(t==0?relics[i].teller:relics[i].knower)?.transform.position;
            return PlaceOf(i) is {} p?Grounded(p.at):null;
        }
        public string RelicWhere(int i)=>PlaceOf(i)?.name;
        Lands.Place PlaceOf(int i) { int p=Relic(i).place; return (uint)p<(uint)relics[i].places.Length?Array.Find(land.places,x=>x.name==relics[i].places[p]):null; }
        // What this person can say of it: the number of the thing and the step, or nothing.
        public IEnumerable<(int i,int step)> RelicTalk(Neighbour n)
        {
            for(int i=0;i<relics.Length;i++)
            {
                int t=Trail(Hero,i);
                if(relics[i].teller==n.called) yield return (i,0);
                else if(relics[i].knower==n.called && t>0) yield return (i,1);
            }
        }

        // ------------------------------------------------------------ what one may do: 0 ask, 1 give it back to the earth, 2 take the horse of its master
        internal string ServeRelic(Fighter f,int i,int n,out bool ok)
        {
            ok=false;
            if((uint)i>=(uint)relics.Length || !land) return null;
            var r=relics[i]; var d=Relic(i); int t=Trail(f,i);
            if(n==0)
            {
                string called=t==0?r.teller:r.knower; var man=NeighbourNamed(called);
                if(d.who!="") return $"{r.name}: уже має власника, {d.name}";
                if(t>=2) return "Ви вже знаєте, де шукати";
                if(!man || man.Asleep || Vector3.Distance(f.Place,man.transform.position)>Folk.reach+4) return "Про це треба говорити особисто: "+called;
                if(d.place<0 && !Hide(i,d)) return "Зараз не пригадаю. Приходьте пізніше";
                if(t==1 && !f.Bag.Take(r.asks,r.n)) return $"{called} просить: {Labels.Name(r.asks)} ×{r.n}";
                f.Stable.trail[i]=d.round*10+t+1; ok=true; SaveSoon();
                return t==0?$"Тепер знайдіть: {r.knower}":$"Шукайте: {PlaceOf(i)?.name}. Візьміть кайло й товариша";
            }
            if(d.who!=f.Key) return null;
            if(n==1) { Bury(i,f.Name); ok=true; return r.name+" знову в землі. Хтось іще почує легенду"; }
            if(n!=2 || r.horse=="") return null;
            var l=Horses.Of(r.horse); var s=f.Stable;
            if(l==null) return null;
            if(NearestStation(f.Place) is not {} p || Vector3.Distance(f.Place,NeighbourNamed(p.keeper) is {} k?k.transform.position:SpotOf(p))>Folk.reach+4) return "Підійдіть до стайничого на станції";
            if(Auction?.line==l.id) return $"{l.horse} зараз на великому торзі";
            if(!Free48(l)) return StoryOf(l.id) is {owner:not ""} who?$"{l.horse} зараз має власника: {who.owner}":$"{l.horse} ще стоїть на станції для іншого";
            if(StallLacks(f) is {} full) return full;
            if(!f.Bag.Fits(Item.Horse,1)) return "Немає місця в наплічнику";
            int cost=RelicHorse(l);
            if(!f.Bag.Take(Item.Coin,cost)) return $"Потрібно монет: {cost}";
            s.gifted=true; Return56(f); f.Bag.Add(Item.Horse,1); Collect(StateOf(p.side),cost/10);
            var h=Born(l.id,0); h.name=l.horse; h.cost=cost; Put(s,h); Pass(Story(l.id),f.Name);
            Announce($"{l.horse} впізнав річ свого господаря й пішов за новим: {f.Name}");
            FolkRevision++; SaveSoon(); ok=true; return $"{l.horse} ваш. Поставте тавро, поки ви тут";
        }
        // Half of what a great auction begins with.
        public int RelicHorse(HorseLine l)=>l.price/2;
        void Bury(int i,string last)
        {
            var d=Relic(i); d.past=d.past.Append(last).TakeLast(6).ToArray(); d.who=d.name=""; d.round++; d.place=-1; d.seen=0; FolkRevision++; SaveSoon();
        }

        // ------------------------------------------------------------ the thing in the ground
        static string RelicPack(int i,int round)=>$"Hoard R{i}-{round}";
        internal static int RelicIn(Belongings b)
        {
            if(!b || !b.name.StartsWith("Hoard R")) return -1;
            int at=b.name.IndexOf('-'); return at>7 && int.TryParse(b.name.Substring(7,at-7),out int i) && (uint)i<(uint)relics.Length?i:-1;
        }
        string RelicNo(Belongings b,Fighter f)
        {
            int i=RelicIn(b); if(i<0) return null;
            return Trail(f,i)>=2?null:"Земля мовчить. Спершу дізнайтеся, що тут лежить: ‹J›, «Легендарні речі»";
        }
        void RelicTick()
        {
            if(Visiting || !land || Time.time<relicLook) return;
            relicLook=Time.time+1;
            foreach(var d in firmLand.relics)
            {
                if(d.who=="") continue;
                if(d.seen>Seconds) d.seen=Seconds;
                if(Fighters.Exists(f=>!f.Gone && f.Key==d.who)) { d.seen=Seconds; continue; }
                if(Seconds-d.seen<relicDays*realDay) continue;
                int i=Array.FindIndex(relics,r=>r.id==d.id); var was=d.name; Bury(i,was); Announce($"{relics[i].name}: {was} давно не з’являвся, і річ знову загубилася"); return;
            }
            // One thing a second finds its place, so that nobody feels it.
            relicTurn=(relicTurn+1)%relics.Length; var now=Relic(relicTurn);
            if(now.who=="" && now.place<0) Hide(relicTurn,now);
            for(int i=0;i<relics.Length;i++)
            {
                var d=Relic(i); if(d.who!="" || d.place<0) continue;
                string id=RelicPack(i,d.round);
                if(Packs.Exists(b=>b.name==id) || !Fighters.Exists(f=>!f.Gone && Trail(f,i)>=2 && (f.Place-d.at).sqrMagnitude<80*80)) continue;
                var b=PutPack(new PackData{id=id,at=d.at,until=Seconds+86400}); b.Goods.Add(Item.Coin,60);
            }
        }
        internal bool Hide(int i,RelicData d)
        {
            var dice=new System.Random(worldSeed*31+i*977+d.round*7919); var way=new NavMeshPath(); int first=dice.Next(relics[i].places.Length);
            for(int k=0;k<relics[i].places.Length;k++)
            {
                int at=(first+k)%relics[i].places.Length; var p=Array.Find(land.places,x=>x.name==relics[i].places[at]); if(p==null) continue;
                // A way is looked for from the nearest yard: across the whole world it is too long for one question.
                var yard=land.lots.OrderBy(l=>(l.gate-p.at).sqrMagnitude).First().gate; var from=land.Rest(new Vector3(yard.x,0,yard.y)); int asked=0;
                for(int j=0;j<90 && asked<8;j++)
                {
                    float a=(float)dice.NextDouble()*Mathf.PI*2, r=Mathf.Lerp(8,p.radius+28,(float)dice.NextDouble());
                    var spot=land.Rest(new Vector3(p.at.x+Mathf.Cos(a)*r,0,p.at.y+Mathf.Sin(a)*r));
                    if(!NavMesh.SamplePosition(spot,out var ground,1.2f,NavMesh.AllAreas) || !Wilderness(ground.position)) continue;
                    if(Physics.CheckSphere(ground.position+Vector3.up*1.4f,1.1f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) continue;
                    asked++;
                    if(!NavMesh.CalculatePath(from,ground.position,NavMesh.AllAreas,way) || way.status!=NavMeshPathStatus.PathComplete) continue;
                    d.place=at; d.at=ground.position; FolkRevision++; SaveSoon(); return true;
                }
            }
            return false;
        }
        // The last stroke of the pick gives it to whoever dug.
        void Unearth(Belongings b,Fighter f)
        {
            int i=RelicIn(b); if(i<0) return;
            var d=Relic(i); if(d.who!="" || b.name!=RelicPack(i,d.round)) return;
            d.who=f.Key; d.name=f.Name; d.seen=Seconds; f.Stable.trail[i]=0;
            Announce($"{f.Name} знаходить: {relics[i].name}!"); FolkRevision++; SaveSoon();
        }
        RelicData[] SoundRelics(RelicData[] all)=>Array.FindAll(all ?? Array.Empty<RelicData>(),d=>d?.who!=null && d.name!=null && d.past!=null && RelicOf(d.id) is {} r && d.round>=0 && !double.IsNaN(d.seen) && d.place<r.places.Length && !float.IsNaN(d.at.x+d.at.y+d.at.z))
            .GroupBy(d=>d.id).Select(g=>g.First()).ToArray();

        // ------------------------------------------------------------ worn by its master, seen by everybody
        readonly Dictionary<string,(Transform who,GameObject thing)> shown=new();
        static readonly Dictionary<string,RelicThing> relicLooks=new();
        static RelicThing RelicLook(string id) { if(!relicLooks.TryGetValue(id,out var t) || !t) relicLooks[id]=t=Resources.Load<RelicThing>("Relics/Relic_"+id); return t; }
        Transform MasterOf(RelicData d)
        {
            if(d.name=="") return null;
            if(Mine(d)) return player.transform;
            foreach(var (who,name,_) in Company) if(who && name==d.name) return who;
            return null;
        }
        void AdornRelics()
        {
            var chests=new HashSet<Transform>();
            // The greatest first: there is room for one on a chest.
            for(int i=relics.Length-1;i>=0;i--)
            {
                string id=relics[i].id; var look=RelicLook(id); var who=look && Array.Find(firmLand.relics,x=>x.id==id) is {} d?MasterOf(d):null;
                if(who && look.bone==HumanBodyBones.UpperChest && id!="Sword" && !chests.Add(who)) who=null;
                if(shown.TryGetValue(id,out var has)) { if(has.who==who && has.thing) continue; if(has.thing) Destroy(has.thing); shown.Remove(id); }
                var animator=who?who.GetComponent<VillagerPose>()?.animator:null; if(!animator) continue;
                var bone=animator.GetBoneTransform(look.bone) ?? animator.GetBoneTransform(HumanBodyBones.Chest); if(!bone) continue;
                var g=Instantiate(look.gameObject,bone); g.name=look.name; g.transform.SetLocalPositionAndRotation(look.at,look.lie); g.transform.localScale=Vector3.one/bone.lossyScale.x;
                shown[id]=(who,g);
            }
        }
        public string RelicUnder(string name)
        {
            int n=0; string first=null;
            for(int i=relics.Length-1;i>=0;i--) if(Array.Find(firmLand.relics,x=>x.id==relics[i].id) is {} d && d.name==name && name!="") { n++; first??=relics[i].name; }
            return n==0?null:n==1?first:$"{first} і ще {n-1}";
        }
    }
}
