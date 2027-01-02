using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    public sealed partial class GameHud
    {
        bool wishesOn;
        Item wishItem=Item.Axe;
        int wishedN=1, wishedFor;

        int WishSign()=>HashCode.Combine(wishesOn,wishItem,wishedN,wishedFor,host.FolkRevision);
        void WishChip(VisualElement top)
        {
            int ready=host.Wishes.Count(w=>host.Mine(w) && w.Waiting>0);
            Push(top,"chip"+(wishesOn?" on":""),()=>wishesOn=!wishesOn,wishesOn?"До крамниці":ready>0?"Замовлення: заберіть готове":"Замовлення "+host.Wishes.Count(w=>w.Left>0));
        }
        void DrawWishes()
        {
            void Do(WishAct what,int a,int n,int coins) { bool ok=host.AskWish(Me,what,a,n,coins); Sound(ok?what==WishAct.Fill?kit.sounds.coins:kit.sounds.done:kit.sounds.error); }
            page.Text("Хто замовляє, лишає монети в Микити. Майстер приносить річ і одразу отримує плату, навіть якщо замовника зараз немає.","note");
            var list=page.Add(new ScrollView(ScrollViewMode.Vertical){horizontalScrollerVisibility=ScrollerVisibility.Hidden},"scroll trade");
            foreach(var x in host.Wishes.OrderByDescending(w=>host.Mine(w)).ThenByDescending(w=>host.SpareFor(w)>0).ThenBy(w=>w.until))
            {
                var w=x; bool own=host.Mine(w);
                if(!Enum.TryParse<Item>(w.item,out var item) || !own && w.Left<1) continue;
                var row=list.Box("row good",true);
                var name=row.Box("row grow",true); name.Icon(kit.Of(item),"icon-m");
                var words=name.Box("grow",true);
                words.Text($"{Labels.Name(item)}  ×{(own?w.need:w.Left)}","name");
                var note=words.Text("","note");
                live.Add(()=>note.Set(own?$"Ваше замовлення  •  принесли {w.have} з {w.need}"+(w.Left>0?"  •  ще "+DaysLeft(w.until-host.Seconds):""):$"{w.name}  •  ще {DaysLeft(w.until-host.Seconds)}  •  у вас {host.Bag[item]}"));
                row.Icon(kit.Of(Item.Coin),"icon-s"); row.Text(w.coins+" за штуку","number gap");
                if(own)
                {
                    if(w.Waiting>0) Push(row,"action strong",()=>Do(WishAct.Collect,w.id,0,0),"Забрати "+w.Waiting,kit.sounds.click).SetEnabled(host.AtMarket);
                    if(w.Left>0) Push(row,"action sell",()=>Do(WishAct.Cancel,w.id,0,0),"Скасувати",kit.sounds.click).SetEnabled(host.AtMarket);
                }
                else
                {
                    int n=host.SpareFor(w);
                    Push(row,"action strong",()=>Do(WishAct.Fill,w.id,n,0),n>0?$"Здати {n}  •  +{n*w.coins}":"Здати",kit.sounds.click).SetEnabled(host.AtMarket && n>0);
                }
            }
            if(host.Wishes.Length==0) list.Text("Зараз ніхто нічого не замовляє","note");

            var form=page.Box("section",true); form.style.flexShrink=0;
            form.Text("Замовити для себе","subtitle");
            var goods=host.marketConfig.goods.Select(g=>g.item).Where(HamletServer.Wishable).OrderBy(StallOf).ToArray();
            var pick=form.Box("row",true); pick.style.flexWrap=Wrap.Wrap;
            foreach(var g in goods) { var i=g; var b=Push(pick,"chip small"+(wishItem==i?" on":""),()=>{ wishItem=i; wishedFor=0; }); b.Icon(kit.Of(i),"icon-s"); b.tooltip=Tongue.Say(Labels.Name(i)); }
            int least=host.LeastFor(wishItem), most=host.MostForPiece(wishItem), coins=Mathf.Clamp(wishedFor>0?wishedFor:host.UsualPrice(wishItem),least,most);
            var line=form.Box("row",true);
            line.Text($"{Labels.Name(wishItem)}  ×{wishedN}","name gap");
            foreach(int d in new[]{-5,-1,1,5}) Push(line,"chip small",()=>wishedN=Mathf.Clamp(wishedN+d,1,host.WishRule.pieces),d>0?"+"+d:d.ToString());
            line.Text($"по {coins}","number gap");
            foreach(int d in new[]{-10,-1,1,10}) Push(line,"chip small",()=>wishedFor=Mathf.Clamp(coins+d,least,most),d>0?"+"+d:d.ToString());
            int sum=coins*wishedN;
            var go=Push(line,"action strong",()=>Do(WishAct.Post,(int)wishItem,wishedN,coins),$"Замовити за {sum}",kit.sounds.click);
            go.SetEnabled(host.AtMarket && host.Bag[Item.Coin]>=sum && host.Wishes.Count(host.Mine)<host.WishRule.own);
            page.Text($"Звична ціна {host.UsualPrice(wishItem)} монет за штуку. Що більше даєте, то швидше принесуть. Скасувати можна будь-коли, монети за непринесене повернуться.","note");
        }
    }
}
