using System;
using System.Linq;
using UnityEngine;

namespace Conclusion.World
{
    // The way to the first horse of one's own goes beside the story and never stops it: coins, the purchase, the brand, the first care, the tax.
    public sealed partial class HamletServer
    {
        // What one is paid for each of the five steps. [ТЕСТ]
        static readonly int[] ownPay={0,0,5,5,10};
        public const int Owned59=5;
        HorseLine Cheapest(Side side)=>Horses.lines.Where(l=>l.common && !l.Legend).OrderBy(l=>HorsePrice(l,side,side)).First();
        // The horse, its brand and the first week of the tax.
        // The same at a station of another country, where a horse costs more.
        public int OwnNeedAt(Side at) { var l=Cheapest(MySide); return HorsePrice(l,at,MySide)+OwnNeed(MySide)-l.price; }
        // The first horse is bought where the coins are enough for it: the station at hand, if it is his own country or he can pay its price, otherwise the one at home.
        internal Firm FirstHorseAt() { var near=LessonStation(); return near==null || near.side==MySide || Bag[Item.Coin]>=OwnNeedAt(near.side)?near:Array.Find(Firms.places,p=>p.station && p.side==MySide) ?? near; }
        public int OwnNeed(Side side) { var l=Cheapest(side); return l.price+Mathf.Max(1,Mathf.CeilToInt(l.price*Horses.brand))+Horses.week[l.tier]; }
        static HorseData OwnHorse(StableData s)=>Array.Find(s.horses,h=>!h.lent && !h.Taken);
        void OwnTick(Fighter f)
        {
            var s=f.Stable; if(!Market56 || s.own>=Owned59 || s.runs<1) return;
            var h=OwnHorse(s); int was=s.own;
            // Whoever had a horse before this was written has nothing to learn here.
            if(was==0 && h!=null && h.brand>0 && h.until>realty.clock) { s.own=Owned59; return; }
            bool done=was switch
            {
                0=>h!=null || f.Bag[Item.Coin]>=OwnNeed(f.Side), 1=>h!=null, 2=>h!=null && h.brand>0,
                3=>h!=null && h.trust>0, _=>h!=null && h.brand>0 && h.until>realty.clock
            };
            // The coins were spent on something else.
            if(was==1 && h==null && f.Bag[Item.Coin]<OwnNeed(f.Side)) { s.own=0; return; }
            if(!done) return;
            s.own++; if(ownPay[was]>0) HorsePay(f.Key,ownPay[was]);
            Say(f,s.own switch { 1=>"Грошей на коня досить! Їдьте до стайничого", 2=>"Тепер у вас свій кінь. Поставте йому тавро, поки ви тут", 3=>$"Кінь записаний на вас, +{ownPay[was]} монет. Тепер нагодуйте його", 4=>$"Він запам’ятав вашу руку, +{ownPay[was]} монет. Лишився податок за перший тиждень", _=>$"Кінь ваш по праву, +{ownPay[was]} монет. Наступна ціль: дорожній" });
            SaveSoon();
        }
        public bool OwnGoal=>Market56 && Hero.Stable.own<Owned59 && Hero.Stable.runs>0;
        public string OwnText()=>!OwnGoal?null:Hero.Stable.own switch
        {
            0=>$"Перший кінь: {Mathf.Min(Bag[Item.Coin],OwnNeed(MySide))} з {OwnNeed(MySide)} монет", 1=>"Перший кінь: купіть його у стайничого", 2=>"Перший кінь: поставте тавро у стайничого",
            3=>"Перший кінь: нагодуйте його тут же, у стайничого", _=>"Перший кінь: сплатіть податок у касі, інакше за тиждень його заберуть"
        };
        public Vector3? OwnSpot()=>!OwnGoal?null:Hero.Stable.own switch
        {
            1=>FirstHorseAt() is {} shop?StationSpot(shop):null, 2 or 3=>LessonStation() is {} p?StationSpot(p):null, 4=>NearestDesk is {} desk?BeforeDesk(desk):null, _=>null
        };
    }
}
