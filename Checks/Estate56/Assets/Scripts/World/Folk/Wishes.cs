using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Conclusion.World
{
    // Ours [ПРОПОЗИЦІЯ], the numbers are a [ТЕСТ].
    [Serializable] public sealed class WishRules
    {
        [Tooltip("Open orders of one person, and how many pieces one order may ask for")] public int own=3, pieces=40;
        [Tooltip("Days an order stays open")] public float days=4;
        [Tooltip("The least and the most for one piece, shares of the usual price")] public float cheap=.5f, dear=5;
        [Header("Orders from the town, for made things Mykyta does not have")]
        [Tooltip("So many stay open, one more for every household up to the limit")] public int town=3, townMost=10;
        public float townHours=6, townDays=2, townPays=1.45f;
        [Tooltip("The value of one order from the town")] public int least=60, most=150;
        public Item[] made={Item.Axe,Item.Bow,Item.Leather,Item.Armour,Item.Sabre,Item.Pick,Item.Saw,Item.Sickle,Item.Steel,Item.SteelAxe,Item.SteelPick,Item.Mead,Item.Borscht,Item.Bandage,Item.Brick,Item.Candle,Item.Rod,Item.FriedFish};
    }
    public enum WishAct { Post, Fill, Collect, Cancel }
    // The coins for what is still missing lie with Mykyta. Without an owner it is an order from the town.
    [Serializable] public sealed class WishData
    {
        public int id, need, have, taken, coins;
        public string who="", name="", item="";
        public double until;
        public bool closed;
        public int Left=>closed?0:need-have;
        public int Waiting=>have-taken;
    }

    // The board of orders: whoever needs a thing leaves the coins, whoever can make it brings it, and they need not meet.
    public sealed partial class HamletServer
    {
        public const string TownName="Місто";
        WishRules Orders48=>farm.quests.wishes;
        public WishRules WishRule=>Orders48;
        public WishData[] Wishes=>firmLand.wishes;
        public bool Mine(WishData w)=>Visiting?w.name==Self2:w.who!="" && w.who==Myself;
        public int UsualPrice(Item i) { int at=Array.FindIndex(marketConfig.goods,g=>g.item==i); return at<0?0:marketConfig.goods[at].price; }
        public static bool Wishable(Item i)=>i is not (Item.Coin or Item.Horse or Item.BigFish or Item.Count);
        public int LeastFor(Item i)=>Mathf.Max(1,Mathf.CeilToInt(UsualPrice(i)*Orders48.cheap));
        public int MostForPiece(Item i)=>Mathf.Max(2,Mathf.FloorToInt(UsualPrice(i)*Orders48.dear));

        // Nobody takes a worn thing for a new one: the one in use stays with its owner.
        int Spare(Fighter f,Item i)
        {
            int n=f.Bag[i];
            bool used=i==Item.Armour?f.ArmourLeft<.98f:Array.IndexOf(Gear.Worn,i)>=0 && f.ToolLeft(i)<.98f;
            return used?Mathf.Max(0,n-1):n;
        }
        public int SpareFor(WishData w)=>Known(w.item,out var i)?Mathf.Min(w.Left,Spare(Hero,i)):0;

        public bool AskWish(string sender,WishAct what,int a,int n,int coins)
        {
            if(sender!=Owner) return false;
            if(!AtMarket) { Report("Підійдіть до прилавка"); return false; }
            if(Visiting) { if(!Link.Current) return false; Link.Current.AskWish((byte)what,a,n,coins); return true; }
            var word=ServeWish(Hero,(byte)what,a,n,coins,out bool ok);
            if(word!=null) Report(word);
            return ok;
        }
        internal string ServeWish(Fighter f,byte act,int a,int n,int coins,out bool ok)
        {
            ok=false;
            if(f.Helpless) return "Ви поранені";
            if(act>(byte)WishAct.Cancel) return null;
            if(!trader || trader.Away(f.Place,out _)>=interactionRange+Late) return "Підійдіть до прилавка";
            var word=Do(out ok);
            if(ok) { FolkRevision++; SaveSoon(); }
            return word;

            string Do(out bool done)
            {
                done=false; var r=Orders48;
                if((WishAct)act==WishAct.Post)
                {
                    var i=(Item)a;
                    if((uint)a>=(uint)Item.Count || !Wishable(i) || UsualPrice(i)==0) return "Такого не замовляють";
                    if(n<1 || n>r.pieces) return $"За раз можна замовити від 1 до {r.pieces}";
                    if(coins<LeastFor(i) || coins>MostForPiece(i)) return $"За одну штуку дають від {LeastFor(i)} до {MostForPiece(i)} монет";
                    if(firmLand.wishes.Count(w=>w.who==f.Key)>=r.own) return $"У вас уже {r.own} замовлення. Заберіть готове або скасуйте одне";
                    if(!f.Bag.Take(Item.Coin,n*coins)) return $"Треба {n*coins} монет у наплічнику";
                    Hang(f.Key,f.Name,i,n,coins,r.days);
                    done=true;
                    foreach(var x in Fighters) if(x!=f) Say(x,$"{f.Name} замовляє: {Labels.Name(i).ToLower()} ×{n}, по {coins}  •  Ринок, «Замовлення»");
                    return $"Замовлено: {Labels.Name(i).ToLower()} ×{n}. {n*coins} монет лежать у Микити";
                }
                var w=Array.Find(firmLand.wishes,x=>x.id==a);
                if(w==null || !Known(w.item,out var item)) return "Цього замовлення вже немає";
                bool own=w.who!="" && w.who==f.Key;
                switch((WishAct)act)
                {
                    case WishAct.Fill:
                    {
                        if(own) return "Це ваше замовлення";
                        if(w.Left<1) return "Тут уже все принесли";
                        int give=Mathf.Min(Mathf.Min(n,w.Left),Spare(f,item));
                        if(give<1) return f.Bag[item]>0 && n>0?"Зношену річ не приймуть":"Немає в наплічнику";
                        if(!f.Bag.Take(item,give)) return "Немає в наплічнику";
                        w.have+=give; HorsePay(f.Key,give*w.coins); done=true;
                        if(w.who=="") { if(w.Left==0) Unhang(w); }
                        else if(Fighters.Find(x=>x.Key==w.who && !x.Gone) is {} boss) Say(boss,$"{f.Name} приносить на ваше замовлення: {Labels.Name(item).ToLower()} ×{give}  •  заберіть у Микити");
                        return $"Здано: {Labels.Name(item).ToLower()} ×{give}  •  +{give*w.coins} монет";
                    }
                    case WishAct.Collect:
                    {
                        if(!own) return "Це не ваше замовлення";
                        int take=w.Waiting; while(take>0 && !f.Bag.Fits(item,take)) take--;
                        if(take<1) return w.Waiting<1?"Ще нічого не принесли":"Наплічник повний";
                        int had=f.Bag[item]; f.Bag.Add(item,take);
                        if(item==Item.Armour) f.ArmourLeft=Tear(item,take,1,had>0?f.ArmourLeft:1);
                        w.taken+=take; done=true;
                        if(w.Left==0 && w.Waiting==0) Unhang(w);
                        return $"Забрано: {Labels.Name(item).ToLower()} ×{take}";
                    }
                    default:
                        if(!own) return "Це не ваше замовлення";
                        if(w.Left<1) return "Заберіть те, що принесли";
                        int back=w.Left*w.coins; Close(w); done=true;
                        return $"Замовлення скасовано, {back} монет повернуто"+(w.Waiting>0?". Принесене чекає на вас":"");
                }
            }
        }
        void Hang(string who,string name,Item i,int n,int coins,float days)
        {
            int id=firmLand.wishes.Length==0?1:firmLand.wishes.Max(x=>x.id)+1;
            firmLand.wishes=firmLand.wishes.Append(new WishData{id=id,who=who,name=name,item=i.ToString(),need=n,coins=coins,until=Seconds+days*86400}).ToArray();
        }
        void Unhang(WishData w)=>firmLand.wishes=firmLand.wishes.Where(x=>x!=w).ToArray();
        // No more is brought, the coins for the rest go home and what was brought waits for its owner.
        void Close(WishData w)
        {
            int left=w.Left; w.closed=true;
            if(w.who!="") HorsePay(w.who,left*w.coins);
            if(w.Waiting<1 || w.who=="") Unhang(w);
        }

        void WishTick()
        {
            foreach(var w in firmLand.wishes)
            {
                if(w.closed || w.Left<1 || Seconds<w.until) continue;
                if(w.who!="" && Fighters.Find(f=>f.Key==w.who && !f.Gone) is {} f) Say(f,$"Строк замовлення минув, {w.Left*w.coins} монет повернуто");
                Close(w); FolkRevision++; SaveSoon();
            }
            if(Seconds<firmLand.nextWish) return;
            firmLand.nextWish=Seconds+Orders48.townHours*3600;
            if(FromTown()) { FolkRevision++; SaveSoon(); }
        }
        // The town asks for things that need skilled hands and do not lie on the shelf, or it would be enough to carry them over the counter.
        internal bool FromTown()
        {
            var r=Orders48; bool any=false;
            int room=Mathf.Min(r.townMost,r.town+Parties().Count())-firmLand.wishes.Count(w=>w.who=="");
            var dice=new System.Random(unchecked(worldSeed*17+(int)(Seconds/3600)*97));
            for(int k=0;k<Mathf.Min(room,3);k++)
            {
                var free=r.made.Where(i=>UsualPrice(i)>0 && !firmLand.wishes.Any(w=>w.who=="" && w.item==i.ToString())).ToList();
                while(free.Count>0)
                {
                    var i=free[dice.Next(free.Count)]; free.Remove(i);
                    int coins=Mathf.CeilToInt(UsualPrice(i)*r.townPays), n=Mathf.Max(1,Mathf.RoundToInt(dice.Next(r.least,r.most+1)/(float)coins));
                    if(Market.Goods[i]>=n) continue;
                    Hang("",TownName,i,n,coins,r.townDays); any=true; break;
                }
            }
            return any;
        }
        void RestoreWishes()
        {
            firmLand.wishes=Array.FindAll(firmLand.wishes ?? Array.Empty<WishData>(),w=>w?.who!=null && w.name!=null && Known(w.item,out var i) && Wishable(i) && w.coins>0 && w.need>0 && w.need<=1000 && w.have>=0 && w.have<=w.need && w.taken>=0 && w.taken<=w.have && !double.IsNaN(w.until));
            if(double.IsNaN(firmLand.nextWish)) firmLand.nextWish=0;
        }
    }
}
