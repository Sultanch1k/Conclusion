using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    // Block 64. "My plan": one thing the player wishes to make stays on the screen until it is made, with the next step and the way to it.
    public sealed partial class GameHud
    {
        int goal64=-1, goalHad, goalNowAt; VisualElement goalCard; float goalAsk; int goalSign; List<Step64> goalSteps=new();
        public int Goal64=>goal64; public IReadOnlyList<Step64> GoalSteps=>goalSteps;
        public void Wish64(int recipe)
        {
            goal64=recipe==goal64?-1:recipe; Keep64(); goalSign=0; goalAsk=0; if(goal64>=0) { goalHad=Owned64(host.farm.recipes[goal64].product); host.Report("Задум записано. Наступний крок видно праворуч"); } Sound(kit.sounds.click);
        }
        // The wish outlives the evening: it is kept on this computer by the name of the thing, because the list of recipes may grow.
        bool goalRead;
        void Keep64() { if(Application.isBatchMode) return; PlayerPrefs.SetString("goal64",goal64<0?"":host.farm.recipes[goal64].product+" "+host.farm.recipes[goal64].station); PlayerPrefs.Save(); }
        void Recall64() { goalRead=true; if(Application.isBatchMode) return; var s=PlayerPrefs.GetString("goal64",""); if(s=="") return; goal64=System.Array.FindIndex(host.farm.recipes,r=>r.product+" "+r.station==s); if(goal64>=0) goalHad=Owned64(host.farm.recipes[goal64].product); }
        int Owned64(Item i)=>host.Bag[i]+(host.Settled || !host.Visiting?host.Store[i]:0);
        void WatchGoal()
        {
            if(!goalRead && host.Active) Recall64();
            if(goal64<0 || goal64>=host.farm.recipes.Length) { goalCard?.Show(false); return; }
            goalCard?.Show(!Layered && !Telling && !Busy && !Placing && !host.Helpless); if(Time.time<goalAsk) return; goalAsk=Time.time+.6f;
            var r=host.farm.recipes[goal64]; int now=Owned64(r.product); if(now>goalHad) { Sound(kit.sounds.done); host.Report("Задум здійснено: "+Labels.Name(r.product)); goal64=-1; Keep64(); goalCard?.Show(false); return; } goalHad=Mathf.Min(goalHad,now);
            // The thing itself does not count: he wishes one more.
            goalSteps=Plan64.Steps(host.farm.recipes,goal64,r.count,Owned64,Owns,host.Raw64); int sign=goal64+1; foreach(var s in goalSteps) sign=System.HashCode.Combine(sign,s.have,s.need,(int)s.item,(int)s.station); if(sign!=goalSign) { goalSign=sign; DrawGoal(r); }
        }
        static string Word64(Step64 s)=>s.what switch { Step64.What.Build=>"Поставте: "+Tongue.Say(Labels.Station(s.station)).ToLower(), Step64.What.Make=>"Зробіть: "+Tongue.Say(Labels.Name(s.item)).ToLower()+(s.need>1?" ×"+s.need:""), _=>$"{Tongue.Say(Labels.Name(s.item))}: {Mathf.Min(s.have,s.need)} / {s.need}" };
        void DrawGoal(Recipe r)
        {
            goalCard?.RemoveFromHierarchy(); goalCard=chrome.Box("card",true); goalCard.name="goal64"; var c=goalCard.style; c.position=Position.Absolute; c.right=22; c.top=Pointing.Touch?300:430; c.width=Pointing.Touch?270:300; c.flexDirection=FlexDirection.Column; c.alignItems=Align.Stretch;
            var head=goalCard.Box("row",true); head.style.alignItems=Align.Center; head.Icon(kit.Of(r.product),"icon-m"); var t=head.Box("grow",true); t.style.marginLeft=8; t.Text("Мій задум","note"); t.Text(Labels.Name(r.product),"name dark"); Push(head,"chip small",()=>Wish64(goal64),"×");
            var next=Plan64.Next(goalSteps); int at=goalSteps.IndexOf(next), from0=Mathf.Max(0,at-1), to=Mathf.Min(goalSteps.Count,from0+5); for(int i=from0;i<to;i++)
            {
                var s=goalSteps[i]; var row=goalCard.Box("row",true); row.style.alignItems=Align.Center; row.style.marginTop=4; var pic=row.Icon(s.what==Step64.What.Build?kit.Of("a_Build") ?? kit.Of(Item.Board):kit.Of(s.item),"icon-s"); var w=row.Text((s.Done?"✓ ":"")+Word64(s),s==next?"name dark":"note"); w.style.marginLeft=6; w.style.whiteSpace=WhiteSpace.Normal; w.style.flexShrink=1; if(s==next) w.style.fontSize=17; if(s.Done) row.style.opacity=.6f;
                if(s==next && s.what==Step64.What.Gather) { var where=goalCard.Text(Labels.From(s.item),"note"); where.style.whiteSpace=WhiteSpace.Normal; where.style.marginLeft=34; }
            }
            if(to<goalSteps.Count) goalCard.Text($"і ще кроків: {goalSteps.Count-to}","note").style.marginTop=4;
            if(next==null) return; var acts=Wrapped(goalCard); acts.style.marginTop=8;
            if(next.what==Step64.What.Gather)
            {
                var item=next.item; if(host.Source64(item)!=null) Push(acts,"chip small",()=>{ if(host.Source64(item) is {} spot) GoTo(spot,Labels.Name(item)); },"Показати дорогу");
            }
            else if(next.what==Step64.What.Build) { var plot=System.Array.Find(host.farm.build.list,x=>x.station && x.kind==next.station && host.Offers(x)); if(plot!=null) Push(acts,"chip small",()=>PlanFor(plot.id),"Поставити"); else goalCard.Text("Для цього потрібен свій двір або хата","note").style.whiteSpace=WhiteSpace.Normal; }
            else { int k=next.recipe; var site=next.station; Push(acts,"chip small",()=>{ recipe=k; craftAt=site; Show(Panel.Craft); },"До ремесла"); if(site!=SiteKind.Hands && !host.StationFor(site) && Shop64(site) is {} way) Push(acts,"chip small",()=>GoTo(way,Labels.Station(site)),"Показати дорогу"); }
        }
        Vector3? Shop64(SiteKind k) { Vector3? best=null; float near=1e9f; foreach(var s in host.sites) if(s && s.isActiveAndEnabled && s.kind==k && host.Ours(s.Lot)) { var p=host.Outer(s.transform.position); float d=(p-host.Outer(host.player.transform.position)).sqrMagnitude; if(d<near) { near=d; best=p; } } return best; }
    }
}
