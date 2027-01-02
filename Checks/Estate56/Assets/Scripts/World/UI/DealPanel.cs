using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    public sealed partial class GameHud
    {
        bool dealt;
        float dealAsked;

        void OpenDeal(Transform who)
        {
            var no=host.DealWith(Me,who);
            if(no!=null) { host.Report(no); Sound(kit.sounds.error); return; }
            dealt=false;
            dealAsked=Time.unscaledTime;
            Show(Panel.Deal);
            Sound(kit.sounds.open);
        }

        // The exchange may end without us: agreed, refused, walked away.
        void WatchDeal()
        {
            if(Shown!=Panel.Deal) return;
            bool on=host.Dealing.revision>0;
            dealt|=on;
            if(on || !dealt && Time.unscaledTime-dealAsked<2) return;
            if(dealt) Sound(kit.sounds.close);
            dealt=false;
            Show(Panel.None);
        }

        static int CountOf(Amount[] list,Item i)=>(int)Array.Find(list,a=>a.item==i.ToString()).n;

        void DrawDeal()
        {
            var d=host.Dealing;
            if(d.revision==0) { page.Text("Чекаю на відповідь…","note"); return; }
            var columns=page.Box("row columns",true);
            var bag=columns.Box("section bag-side");
            bag.Text("Ваш наплічник","subtitle");
            var own=bag.Box("grid",true);
            var right=columns.Box("deal-side",true);
            var give=right.Box("section deal-half",true);
            give.Text("Ви віддаєте"+(d.mine?"  •  ви погодилися":""),"subtitle");
            var give2=give.Box("grid",true);
            var get=right.Box("section deal-half",true);
            get.Text(d.with+" віддає"+(d.theirs?"  •  погоджується":""),"subtitle");
            var get2=get.Box("grid",true);

            void Cell(VisualElement grid,Item i,int n,Action<int> click)
            {
                var s=grid.Box("slot"+(click==null?" still":""));
                s.Icon(kit.Of(i),"slot-icon");
                if(n>1) s.Text(n.ToString(),"slot-count");
                s.tooltip=Tongue.Say(Labels.Name(i));
                if(click==null) return;
                s.RegisterCallback<PointerDownEvent>(e=>{ if(e.button==0) { Sound(kit.sounds.item); click(e.shiftKey?10:1); } });
            }
            bool any=false;
            for(var i=(Item)0;i<Item.Count;i++)
            {
                var item=i;
                int mine=CountOf(d.give,i), theirs=CountOf(d.get,i), left=host.Bag[i]-mine;
                any|=mine+theirs>0;
                if(left>0) Cell(own,i,left,n=>Change(item,mine+n));
                if(mine>0) Cell(give2,i,mine,n=>Change(item,mine-n));
                if(theirs>0) Cell(get2,i,theirs,null);
            }
            page.Text("Натисніть на річ, щоб запропонувати її або забрати назад. З Shift одразу десять. Кожна зміна скасовує згоду обох.","note spaced");
            var foot=page.Box("row deal-foot",true);
            Push(foot,"action sell big",()=>Toggle(Panel.Deal),"Не треба");
            var yes=Push(foot,"action strong big",()=>
            {
                var no=host.DealAgree(Me,d.revision);
                if(no!=null) { host.Report(no); Sound(kit.sounds.error); }
            },d.mine?"Чекаємо на згоду: "+d.with:"Погодитися");
            yes.SetEnabled(!d.mine && any);
        }

        void Change(Item item,int n)
        {
            var no=host.DealOffer(Me,item,n);
            if(no!=null) host.Report(no);
        }
    }
}
