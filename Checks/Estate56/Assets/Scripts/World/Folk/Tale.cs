using System;
using System.Linq;
using UnityEngine;

namespace Conclusion.World
{
    // The story a newcomer comes in with: what his father left, and the seals that make it valid.
    [Serializable] public sealed class TaleData
    {
        // The step, how much of it is done, the road that was chosen, and whether he does not want to hear it.
        public int step, have, way, v; public bool off, begun;
        [NonSerialized] internal int coins=-1, goods, wood; [NonSerialized] internal float fed=-1; [NonSerialized] internal bool makes;
        internal TaleData Sound() { step=Mathf.Clamp(step,0,Mathf.Max(HamletServer.tale.Length,HamletServer.taleNew.Length)); have=Mathf.Max(0,have); way=Mathf.Clamp(way,0,HamletServer.taleWays.Length); return this; }
    }
    public readonly struct TaleStep
    {
        public readonly int part, coins, need; public readonly string key, text;
        public TaleStep(int part,string key,int coins,int need,string text) { this.part=part; this.key=key; this.coins=coins; this.need=need; this.text=text; }
    }

    // Ours [ПРОПОЗИЦІЯ]. Every seal teaches one side of the life here. All numbers are a [ТЕСТ].
    public sealed partial class HamletServer
    {
        // Who speaks, the name of the seal, what he says when it begins. {0} is the paper as it is called in this country, {1} its ruler.
        public static readonly (string seal,string who,string word)[] taleParts=
        {
            ("Печатка дому","Рідні","Батько пішов із військом і не вернувся. Лишив двір, коня й {0} без печаток. «Землю тримає той, за кого поручилася вся околиця», казав він. Шість печаток, і двір ваш по праву. Перша тут, удома: покажіть, що з вами цей двір не помре з голоду."),
            ("Печатка дороги","Стайничий","Я знав вашого батька. Він возив листи, коли інші боялися вийти за браму. Навчіться триматися в сідлі й довезіть бодай один лист. Тоді поручуся."),
            ("Печатка людей","{1}","Папір папером, а я дивлюся, хто людині вірить. Прийдіть, назвіться, зробіть комусь добре діло. І в шинок зайдіть: там почуєте більше, ніж у моїй канцелярії."),
            ("Печатка торгу","Микита","На Ярмарку вашого батька шанували: не дурив і себе дурити не давав. Привезіть щось своє на продаж. Хто вміє продати, той і зиму переживе."),
            ("Печатка науки","Писар Лука","Ваш батько лишив у мене сто монет. «Як прийде, хай учиться», сказав. Оберіть науку й послухайте перший урок. Свідоцтво відчиняє двері, які сокирою не відчиниш."),
            ("Печатка шаблі","Дозорець","Батько не вернувся через ватагу. Їхні отамани досі сидять на пустищах. Спершу навчіться влучати, потім беріть бинти й проженіть їх. Першою тримайте малу ватагу, поодинці їх бийте здалеку."),
            ("Читання","{1}","Шість печаток. Давно я такого не бачив. Тепер {0} має силу, і двір ваш. Скажіть лише, яким шляхом підете. Звернути можна будь-коли.")
        };
        public static readonly TaleStep[] tale=
        {
            new(0,"bread",2,1,"Підійдіть до скрині (‹E›) і покладіть хліб у наплічник"),
            new(0,"eat",2,1,"З’їжте хліб: 3, потім ліва кнопка"),
            new(0,"wood",5,5,"Нарубайте деревини або наламайте каменю: 1, тримайте ліву кнопку коло дерева чи брили"),
            new(0,"sow",4,1,"Засійте поле: батькове насіння у вас, станьте на поле, ‹E›"),
            new(0,"make",4,1,"Зробіть щось руками: ‹C›, «Руками». Дошка потребує 3 деревини"),
            new(1,"ride",5,1,""), new(1,"letter",10,1,""),
            new(2,"ruler",5,1,"Назвіться правителеві своєї землі: підійдіть удень, ‹E›"),
            new(2,"errand",15,1,"Візьміть доручення й виконайте його. ‹J› показує, хто просить і куди йти"),
            new(2,"inn",5,1,"Зайдіть до шинку: там новини, гаряча страва, а хто хоче, той грає в кості"),
            new(3,"fair",5,1,"Їдьте на великий Ярмарок до купця Микити"),
            new(3,"sell",10,1,"Продайте Микиті що завгодно зі свого: дерево, зерно, шкуру"),
            new(3,"bandage",5,1,"Майте при собі бинт. Його продає Микита, роблять руками з конопель"),
            new(4,"clerk",100,1,"Знайдіть писаря Луку: він тримає ваші сто монет"),
            new(4,"study",10,1,"Оберіть науку (‹E› біля Луки) й послухайте урок"),
            new(5,"hunt",10,1,"Уполюйте звіра й заберіть здобич: 2, тримайте ліву кнопку, цільтеся, відпустіть"),
            new(5,"band",20,1,"Здолайте одного розбійника на пустищі. Поранені відходьте: рани гояться, бинт у руки й клац"),
            new(5,"flag",30,1,"Проженіть усю ватагу й станьте коло прапора. Щодня звідти йтиме прибуток"),
            new(6,"way",0,1,"Поверніться до правителя, відкрийте ‹J› і оберіть свій шлях")
        };
        // Where nobody gets a yard and a horse for nothing. Each step gives what the next one needs: the horse of the inn takes him to the
        // station, the letter shows that the road pays. His own horse he buys when he has the coins: see Horses/FirstHorse, it never stops the story.
        public static readonly TaleStep[] taleNew=
        {
            new(0,"bread",2,1,"Підійдіть до скрині (‹E›) і покладіть хліб у наплічник"),
            new(0,"eat",2,1,"З’їжте хліб: 3, потім ліва кнопка"),
            new(0,"nag",3,1,"Вийдіть із заїзду й візьміть коня біля конов’язі: ‹E›. Він для тих, хто прийшов пішки"),
            new(1,"ride",5,1,""), new(1,"letter",10,1,""),
            new(2,"ruler",5,1,"Назвіться правителеві своєї землі: підійдіть удень, ‹E›"),
            new(2,"errand",15,1,"Візьміть перше доручення у правителя: лист неподалік. ‹J› показує, кому він, а відповідь несіть назад"),
            new(2,"inn",5,1,"Зайдіть до шинку: там новини, гаряча страва, а хто хоче, той грає в кості"),
            new(3,"wood",5,5,"Нарубайте деревини або наламайте каменю: 1, тримайте ліву кнопку коло дерева чи брили"),
            new(3,"make",4,1,"Зробіть щось руками: ‹C›, «Руками». Дошка потребує 3 деревини"),
            new(3,"sow",4,1,"Засійте смугу на громадському лані: станьте на неї, ‹E›. Урожай буде ваш"),
            new(3,"fair",5,1,"Їдьте на великий Ярмарок до купця Микити"),
            new(3,"sell",10,1,"Продайте Микиті що завгодно зі свого: дерево, зерно, шкуру"),
            new(3,"bandage",5,1,"Майте при собі бинт. Його продає Микита, роблять руками з конопель"),
            new(4,"clerk",100,1,"Знайдіть писаря Луку: він тримає ваші сто монет"),
            new(4,"study",10,1,"Оберіть науку (‹E› біля Луки) й послухайте урок"),
            new(5,"hunt",10,1,"Уполюйте звіра й заберіть здобич: 2, тримайте ліву кнопку, цільтеся, відпустіть"),
            new(5,"band",20,1,"Здолайте одного розбійника на пустищі. Поранені відходьте: рани гояться, бинт у руки й клац"),
            new(5,"flag",30,1,"Проженіть усю ватагу й станьте коло прапора. Щодня звідти йтиме прибуток"),
            new(6,"yard",5,1,"Підійдіть до вільного двору й дізнайтеся ціну: ‹E› біля воріт"),
            new(6,"way",0,1,"Поверніться до правителя, відкрийте ‹J› і оберіть свій шлях")
        };
        public TaleStep[] Steps=>Market56?taleNew:tale;
        static readonly System.Collections.Generic.Dictionary<int,string> wordsNew=new()
        {
            [0]="Батько пішов із військом і не вернувся. Двір забрали за борги, бо ніхто не прийшов сплатити. Лишилися кімната в заїзді та {0} без печаток. «Землю тримає той, за кого поручилася вся околиця», казав він. Зберіть шість печаток, і вам знову продадуть двір. Поїжте й виходьте: заїзд дає коня тим, хто свого не має.",
            [1]="Я знав вашого батька: возив листи, коли інші боялися вийти за браму. Довезіть один лист і побачите, що дорога годує. А назбираєте монет, приходьте: продам вам коня. Позичений возить, та не слухається, як свій.",
            [6]="Шість печаток. Давно я такого не бачив. Тепер {0} має силу, і вам продадуть двір. Погляньте, що скільки коштує, і скажіть, яким шляхом на нього заробите. Звернути можна будь-коли."
        };
        public static readonly (string name,string text,string next)[] taleWays=
        {
            ("Господар","Хата, поле, майстерні, згодом палац","Розбудовуйте двір: ‹B›, «Сходинки двору»"),
            ("Купець","Купити дешево, продати дорого, потім свій заклад","Возіть товар туди, де його бракує. Назбираєте, купіть заклад край дороги: ‹E› біля господаря"),
            ("Вершник","Листи, перегони, рідкісні коні","Отримайте на станції ліцензію й кращого коня: за листи платять майже вдвічі більше"),
            ("Воїн","Володіння, походи, трони","Візьміть ще два володіння й чекайте, коли військо стане під корогву"),
            ("Урядник","Науки, свідоцтва, посада, посольства","Складіть іспит у Луки, виконайте три доручення керівника й просіться на посаду")
        };
        public static string Paper(Side s)=>s switch { Side.Crown=>"привілей", Side.Tsar=>"грамоту", Side.Khan=>"ярлик", _=>"універсал" };
        static string PaperName(Side s)=>s==Side.Tsar?"грамота":Paper(s);
        string RulerName(Side s)=>Array.Find(folk,n=>n && n.home==Ruler(s)) is {} r?r.called:"Правитель";
        public (string seal,string who,string word) TalePart(int i,Side s)
        {
            var p=taleParts[i]; if(Market56 && wordsNew.TryGetValue(i,out var w)) p.word=w;
            return (p.seal,string.Format(p.who,"",RulerName(s)),string.Format(p.word,i==taleParts.Length-1?PaperName(s):Paper(s),RulerName(s)));
        }

        // ------------------------------------------------------------ what the player at this computer sees
        public TaleData MyTale=>Hero.Stable.tale;
        public TaleStep? TaleNow=>!MyTale.off && MyTale.step<Steps.Length?Steps[MyTale.step]:null;
        public string TaleText()
        {
            if(TaleNow is not {} s) return null;
            if(s.key is "ride" or "letter") return ridersPath[Mathf.Min(Hero.Stable.lesson,4)].text;
            // The chest stands in the room of the inn: who is still in the street needs to hear of the door first.
            if(Market56 && Abode>=0 && Lands.IsRoom(Abode) && player) { bool inside=Lands.RoomAt(player.transform.position)>=0;
                if(s.key=="bread" && !inside) return "Зайдіть до своєї кімнати: її двері в глибині заїзду, там ‹E›"; if(s.key=="nag" && inside) return "Вийдіть надвір: ‹E› біля дверей. Кінь від заїзду чекає коло конов’язі"; }
            return s.need>1?$"{s.text}  ({Mathf.Min(MyTale.have,s.need)} з {s.need})":s.text;
        }
        public Vector3? TaleSpot()
        {
            if(TaleNow is not {} s) return null;
            var at=Outer(Hero.Place);
            Vector3? Man(string home)=>Array.Find(folk,n=>n && n.home==home) is {} m?m.transform.position:null;
            switch(s.key)
            {
                case "bread": return Hearth(Abode)?.access.position;
                case "wood": return sites.Where(x=>x && x.isActiveAndEnabled && x.Lot<0 && x.kind is SiteKind.Timber or SiteKind.Stone).OrderBy(x=>(x.access.position-at).sqrMagnitude).FirstOrDefault() is {} w?w.access.position:null;
                case "sow": return FieldsOf(Abode).FirstOrDefault() is {} f?f.access.position:Market56?sites.Where(x=>x && IsShared(x.Lot)).OrderBy(x=>(x.access.position-at).sqrMagnitude).FirstOrDefault()?.access.position:null;
                case "ride": case "letter": return RiderSpot(out _);
                case "nag": return NearestPost is {} post?post.transform.position+post.transform.forward*1.6f:null;
                case "yard": return Addresses.Current.list.Where(a=>a.deed==Deed56.Yard && a.side==MySide && RowOf(a.id)?.state=="free").OrderBy(a=>new Vector2(a.gate.x-at.x,a.gate.y-at.z).sqrMagnitude).FirstOrDefault() is {} y?land.Rest(new Vector3(y.gate.x,0,y.gate.y)):null;
                case "ruler": case "way": return Man(Ruler(MySide));
                case "errand": return Quests.Any(q=>q.taken)?null:Man(Ruler(MySide));
                case "inn": return Inns().OrderBy(p=>(p-at).sqrMagnitude).Cast<Vector3?>().FirstOrDefault();
                case "fair": case "sell": case "bandage": return trader?trader.access.position:null;
                case "clerk": case "study": return office?office.access.position:null;
                case "band": case "flag": return Wilds.places.Where(l=>!l.throne && HolderOf(l)==null).OrderBy(l=>l.edge*200+(SpotOf(l)-at).magnitude).FirstOrDefault() is {} l?SpotOf(l):null;
                default: return null;
            }
        }
        System.Collections.Generic.IEnumerable<Vector3> Inns()=>Firms.places.Where(p=>Array.IndexOf(GameRules.taverns,p.id)>=0).Select(SpotOf).Concat(folk.Where(n=>n && n.home=="Keeper").Select(n=>n.transform.position));

        // ------------------------------------------------------------ the server
        // Robbers and beasts leave a newcomer alone until the story teaches him to fight. Whoever strikes first is on his own for a while.
        static readonly int lesson56=Array.FindIndex(taleNew,s=>s.key=="hunt");
        void Shelter(Fighter f,TaleData t)
        {
            if(!Market56 || t.step>=lesson56) return;
            if(f.graceUntil<0) { f.rash=Time.time; f.graceUntil=0; }
            if(Time.time-f.rash>15) f.graceUntil=Mathf.Max(f.graceUntil,Time.time+3);
        }
        void TaleTick(Fighter f)
        {
            var t=f.Stable.tale;
            // Whoever has lived here for long before the story was written does not begin at the chest.
            if(!t.begun) { t.begun=true; t.off=FolkDays>3 && (ErrandsOf48(f).done>0 || PathOf(f.Key).claims>0 || f.Stable.races>0); }
            // Three steps have left the story for the way to the first horse.
            if(t.v<59) { t.v=59; if(Market56) t.step=t.step>=8?t.step-3:Mathf.Min(t.step,5); }
            if(t.off || t.step>=Steps.Length || f.Helpless) return;
            Shelter(f,t);
            var s=Steps[t.step]; var bag=f.Bag;
            int coins=bag[Item.Coin], raw=bag[Item.Wood]+bag[Item.Stone], goods=0;
            for(var i=(Item)0;i<Item.Count;i++) if(i!=Item.Coin) goods+=bag[i];
            bool done=false; int lot=LotOf(f);
            switch(s.key)
            {
                case "bread": done=bag[Item.Food]>0; break;
                case "eat": done=t.have>0 || t.fed>=0 && f.Satiety>t.fed+1; break;
                // One by one it comes from the hands. A heap comes from the chest.
                case "wood": if(t.coins>=0 && raw-t.wood is 1 or 2) t.have+=raw-t.wood; done=t.have>=s.need; break;
                case "sow": { var fields=FieldsOf(lot); done=fields.Length>0 && Array.Exists(fields,x=>x.Plot.Stage!=Phase.Empty) || Market56 && registry.ByKey(f.Key) is {} h && Array.Exists(sites,x=>x && IsShared(x.Lot) && x.Plot!=null && x.Plot.Stage!=Phase.Empty && Array.Exists(realty.strips,y=>y.id==x.name && y.who==h.id)); break; }
                case "make": done=t.makes && f.Making==null; t.makes=f.Making!=null; break;
                case "ride": done=f.Stable.lesson>=3; break;
                case "letter": done=f.Stable.lesson>=5; break;
                case "nag": done=Array.Exists(f.Stable.horses,x=>x.Here); break;
                case "yard": done=Addresses.Current.list.Any(a=>a.deed==Deed56.Yard && Flat56(f.Place,new Vector3(a.gate.x,0,a.gate.y))<14 && !Taken(a.lot)) || registry.ByKey(f.Key) is {} me && registry.YardOf(me)!=null; break;
                case "ruler": done=TiesOf(ErrandsOf48(f)) is {} ties && ties.regards.ContainsKey(Ruler(f.Side)); break;
                case "errand": done=ErrandsOf48(f).done>0; break;
                case "inn": done=Inns().Any(p=>Vector3.Distance(p,f.Place)<9); break;
                case "fair": done=trader && Vector3.Distance(trader.access.position,f.Place)<9; break;
                case "sell": done=t.coins>=0 && coins>t.coins && goods<t.goods && trader && Vector3.Distance(trader.access.position,f.Place)<9; break;
                case "bandage": done=bag[Item.Bandage]>0; break;
                case "clerk": done=office && Vector3.Distance(office.access.position,f.Place)<7; break;
                case "study": { var y=StudyOf(f); done=y!=null && (y.heard || Enum.GetValues(typeof(Course)).Cast<Course>().Any(c=>Knows(f,c))); break; }
                case "band": case "hunt": done=t.have>0; break;
                case "flag": done=PathOf(f.Key).claims>0; break;
                case "way": done=t.way>0; break;
            }
            t.coins=coins; t.goods=goods; t.wood=raw; t.fed=f.Satiety;
            if(done) TaleOn(f);
        }
        void TaleOn(Fighter f)
        {
            var t=f.Stable.tale; var s=Steps[t.step]; t.step++; t.have=0; t.coins=-1; t.fed=-1; t.makes=false;
            HorsePay(f.Key,s.coins);
            string gain=s.coins>0?$"  •  +{s.coins} монет":"";
            if(t.step>=Steps.Length) Say(f,$"{char.ToUpper(PaperName(f.Side)[0])+PaperName(f.Side)[1..]} має силу. Ваш шлях: {taleWays[Mathf.Max(0,t.way-1)].name}");
            else if(Steps[t.step].part!=s.part) Say(f,$"{taleParts[s.part].seal} ваша{gain}");
            else Say(f,"Зроблено"+gain);
            // The family may have sown the last of the chest.
            if(t.step<Steps.Length && Steps[t.step].key=="sow" && f.Bag[Item.Seeds]<10) f.Bag.Add(Item.Seeds,10-f.Bag[Item.Seeds]);
            // What the watchman gives for the road.
            if(t.step<Steps.Length && Steps[t.step].key=="hunt" && f.Bag[Item.Bow]==0) f.Bag.Add(Item.Bow,1);
            if(t.step<Steps.Length && Steps[t.step].key=="hunt") f.Bag.Add(Item.Arrow,Mathf.Clamp(20-f.Bag[Item.Arrow],0,20));
            if(t.step<Steps.Length && Steps[t.step].key=="band") f.Bag.Add(Item.Bandage,2);
            SaveSoon();
        }
        // Somebody has taken game or felled a robber.
        void TaleDeed(Fighter f,string key) { var t=f.Stable.tale; if(!t.off && t.step<Steps.Length && Steps[t.step].key==key) t.have++; }
        // 0 to stop listening, -1 to listen again, otherwise the road.
        string TaleChoose(Fighter f,int n,out bool ok)
        {
            ok=false; var t=f.Stable.tale;
            if(n==0) { t.off=true; ok=true; SaveSoon(); return "Історію відкладено. Повернутися можна в ‹J›"; }
            if(n==-1) { t.off=false; ok=true; SaveSoon(); return null; }
            if(n<1 || n>taleWays.Length || t.off || t.step!=Steps.Length-1 && t.step<Steps.Length) return null;
            if(t.step>=Steps.Length) { t.way=n; ok=true; SaveSoon(); return "Тепер ваш шлях: "+taleWays[n-1].name; }
            if(!Array.Exists(folk,m=>m && m.home==Ruler(f.Side) && Vector3.Distance(m.transform.position,f.Place)<14)) return "Шлях обирають перед правителем";
            t.way=n; ok=true;
            switch(n)
            {
                case 1: f.Bag.Add(Item.Seeds,10); f.Bag.Add(Item.Board,6); break;
                case 3: f.Bag.Add(Item.Grain,10); break;
                case 4: f.Bag.Add(Item.Bandage,2); f.Bag.Add(Item.Arrow,20); break;
            }
            HorsePay(f.Key,n is 2 or 5?90:40);
            SaveSoon();
            return null;
        }
    }
}
