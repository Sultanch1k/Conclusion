using System;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    // What the homestead has reached and what it can grow into, stage beside stage.
    public sealed partial class GameHud
    {
        void DrawLadder()
        {
            int stage=host.MyStage;
            var next=host.NextRung;
            page.Text(next==null?"Усе пройдено. Такого двору немає на всю околицю.":"Кожна пройдена сходинка дає щось двору назавжди, навіть якщо потім інструмент зламається.","note dark");
            var row=page.Box("row ladder",true);
            for(int i=0;i<host.Stages.Length;i++)
            {
                var s=host.Stages[i];
                var box=row.Box("section stage"+(i<stage?" done":i==stage?" now":" later"),true);
                int have=0;
                foreach(var r in s.rungs) if(host.Reached(r)) have++;
                var head=box.Box("row section-head",true);
                head.Text(s.name,"subtitle");
                head.Text(i<stage?"пройдено":have+" з "+s.rungs.Length,"note count");
                box.Text(s.gain,"note gain");
                foreach(var one in s.rungs)
                {
                    var r=one;
                    bool got=host.Reached(r);
                    var card=Push(box,"rung"+(got?" have":"")+(r==next?" on":""),()=>{ if(!host.Reached(r)) Lead(r); });
                    card.Icon(kit.Of(r.icon) ?? (r.item!=Item.Count?kit.Of(r.item):null),"icon-l");
                    var t=card.Box("grow rung-body",true);
                    t.Text(r.name,"name");
                    t.Text(r.why,"note");
                    if(got) card.Icon(kit.Of("a_Yes"),"icon-m").Show(kit.Of("a_Yes")!=null);
                }
            }
            if(next==null) return;
            var foot=page.Box("row build-foot",true);
            foot.Text("Далі:  "+next.name+".  "+Way(next),"note dark grow");
            Push(foot,"action strong",()=>Lead(next),next.item!=Item.Count?"До кузні":next.level>0?"До перебудови":"Будувати");
        }

        string Way(Rung r)
        {
            if(r.item==Item.Count) return r.level>0?"Перебудова на вкладці «Надворі», річ лишається на своєму місці":"Оберіть місце на своїй землі";
            return Owns(SiteKind.Forge)?"Викуйте у своїй кузні":"Спершу поставте кузню або замовте в коваля";
        }
        // To the window where this can be done.
        void Lead(Rung r)
        {
            if(r.item==Item.Count) { PlanFor(string.IsNullOrEmpty(r.building)?Array.Find(host.farm.build.list,b=>b.station && b.kind==r.site)?.id:r.building); return; }
            int n=Array.FindIndex(host.farm.recipes,c=>c.product==r.item);
            if(n<0) return;
            Show(Panel.Craft);
            craftAt=host.farm.recipes[n].station;
            recipe=n;
            drawn=0;
        }
    }
}
