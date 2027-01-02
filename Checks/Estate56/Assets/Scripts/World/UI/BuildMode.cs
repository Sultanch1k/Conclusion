using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    // The ghost of a future building follows the pointer. Nothing changes in the world until the host agrees.
    public sealed partial class GameHud
    {
        Buildable plan;
        GameObject model;
        Renderer[] skins;
        MaterialPropertyBlock paint;
        float turned;
        bool dismantling;
        Building marked;
        VisualElement bar;
        Label barText;
        // The thing that is being moved, and the mode in which one is chosen.
        Building shifted;
        bool moving;
        public bool Placing => plan!=null || dismantling || moving;
        bool indoors, asked, ladder, rich;
        // The building somebody was sent here for.
        string wanted;

        void DrawBuild()
        {
            var home=House.Within;
            if(!asked) { indoors=home && host.Ours(home.Lot); ladder=rich=false; }
            var modes=page.Box("row tabs",true);
            void Tab(string name,bool room,bool steps=false,bool lux=false) { Push(modes,"action tab"+(indoors==room && ladder==steps && rich==lux?" on":""),()=>{ indoors=room; ladder=steps; rich=lux; asked=true; drawn=0; },name); }
            Tab("Надворі",false);
            Tab("У хаті",true);
            Tab("Пишні речі",true,false,true);
            Tab("Сходинки двору",false,true);
            if(ladder) { DrawLadder(); return; }
            bool housed=!host.HasChest || host.CountOf("House")>0 || Lands.IsRoom(host.Abode);
            if(indoors)
            {
                int cosy=host.Comfort(host.Abode);
                int pomp=host.Pomp(host.Abode);
                if(rich && housed) page.Text($"{Luxury62.Title(pomp)}  •  пишність {pomp}. Її бачить кожен, хто заходить до вас. Сили й прибутку ці речі не дають. Якщо розібрати річ, у скриню повернеться половина монет.","note dark");
                else if(!housed) page.Text("Спершу збудуйте хату на вкладці «Надворі».","note dark");
                else page.Text($"{HamletServer.ComfortName(cosy)}  •  затишок {cosy} зі 100  •  відпочинок удома дає праці +{Mathf.RoundToInt(host.FreshGain(cosy)*100)}%. Посидьте на лаві або полежте в ліжку, пообідайте за столом.","note dark");
            }
            else page.Text("Розмітьте місце будь-коли, а матеріали приносьте в наплічнику, хоч і частинами. Коли все на місці, споруда росте сама.","note dark");
            var grid=page.Add(new ScrollView(ScrollViewMode.Vertical){horizontalScrollerVisibility=ScrollerVisibility.Hidden},"scroll").Box("builds",true);
            DrawPending(grid);
            if(!indoors) { DrawHouse(grid); DrawSteps(grid); }
            // In a room its own furniture comes first.
            var list=new List<Buildable>(host.farm.build.list);
            if(indoors) list=list.FindAll(b=>b.spot==Spot.Room); else list.RemoveAll(b=>b.spot==Spot.Room);
            if(indoors) list.InsertRange(0,Array.FindAll(host.farm.build.list,b=>b.spot==Spot.Anywhere && b.comfort>0));
            if(indoors) list.AddRange(Array.FindAll(host.farm.build.list,b=>b.spot==Spot.Anywhere && b.comfort<=0));
            if(indoors) list.RemoveAll(b=>b.pomp>0!=rich);
            foreach(var one in list)
            {
                if(!host.Offers(one)) continue;
                var b=one;
                var card=Push(grid,"section build-card",()=>
                {
                    if(host.Locked(b.house) is {} low) { host.Report(low); Sound(kit.sounds.error); return; }
                    wanted=null;
                    Begin(b);
                });
                var closed=host.Locked(b.house);
                card.EnableInClassList("poor",closed!=null);
                card.EnableInClassList("wanted",wanted==b.id);
                card.Icon(kit.Of(b.icon),"build-icon");
                var t=card.Box("grow",true);
                t.Text(b.name,"subtitle");
                t.Text((host.HasChest && b.kind==SiteKind.Bed && b.station?"Тут ви отямитеся після поразки":b.note)+(b.comfort>0?"  •  затишок +"+b.comfort:"")+(b.pomp>0?"  •  пишність +"+b.pomp:""),"note");
                if(closed!=null) { t.Text(closed,"note alert"); continue; }
                Pay(t,b.Cost);
                int have=host.CountOf(b);
                if(have>0) t.Text("Збудовано:  "+have,"note");
            }
            var foot=page.Box("row build-foot",true);
            var shift=Push(foot,"action",()=>{ Show(Panel.None); moving=true; },"Переставити");
            shift.SetEnabled(CanMove);
            var off=Push(foot,"action sell",()=>{ Show(Panel.None); dismantling=true; },"Розібрати споруду");
            off.SetEnabled(CanTakeDown);
            foot.Text("Повертається половина матеріалів, а з розмітки все","note gap");
        }

        void Pay(VisualElement parent,IEnumerable<Price> cost)
        {
            var pay=parent.Box("row build-pay",true);
            foreach(var p in cost)
            {
                pay.Icon(kit.Of(p.item),"icon-s").tooltip=Tongue.Say(Labels.Name(p.item));
                pay.Text(host.Bag[p.item]+" / "+p.n,host.Bag[p.item]>=p.n?"number":"number alert");
            }
            var home="";
            foreach(var p in cost) if(host.Bag[p.item]<p.n && host.Store[p.item]>0) home+=(home==""?"":", ")+Labels.Name(p.item).ToLower()+" "+host.Store[p.item];
            if(home!="") parent.Text((host.HasChest?"У скрині є:  ":"У коморі є:  ")+home,"note");
        }

        // Places that wait for materials, first of all on every page.
        void DrawPending(VisualElement grid)
        {
            foreach(var one in host.Pending())
            {
                var b=one;
                var step=b.Planned?null:b.Next;
                var card=grid.Box("section build-card step-card wide-card pending",true);
                card.Icon(kit.Of(step?.icon ?? b.Rule.icon),"build-icon");
                var t=card.Box("grow",true);
                t.Text(step==null?b.Rule.name:$"{b.Name}  →  {step.name}","subtitle");
                t.Text("Ще треба принести","note");
                Pay(t,b.Owed);
                t.Bar("gold").Fill(b.Share);
                var row=t.Box("row pending-acts",true);
                Push(row,"action strong",()=>
                {
                    var no=host.Supply(Me,b);
                    Sound(no==null?kit.sounds.item:kit.sounds.error);
                    if(no!=null) host.Report(no);
                },"Покласти з наплічника");
                bool asked=host.Household.Length>0 && Array.TrueForAll(host.Household,r=>r.job==SiteKind.Supply);
                var help=Push(row,"action",()=>
                {
                    int n=host.CallToBuild(Me);
                    Sound(n>0?kit.sounds.talk:kit.sounds.error);
                    host.Report(n>0?"Рідні візьмуться за матеріали":"Рідні далеко або зараз не можуть");
                    drawn=0;
                },asked?"Рідні вже носять":"Попросити рідних");
                help.SetEnabled(!asked && host.Household.Length>0);
            }
        }

        // The house grows and takes the yard in: what this level gives and what it asks for.
        void DrawHouse(VisualElement grid)
        {
            int level=host.MyHouse;
            Building home=null;
            foreach(var b in host.Buildings) if(host.Ours(b.Lot) && b.Ready && b.House && b.Rule.id=="House" && (!home || b.Level>home.Level)) home=b;
            if(!home) return;
            var line=grid.Box("section house-line",true);
            line.Icon(kit.Of(home.Level==0?home.Rule.icon:home.Rule.steps[home.Level-1].icon),"build-icon");
            var t=line.Box("grow",true);
            t.Text($"{home.Name}  •  рівень {level} з {home.Rule.steps.Length+1}","subtitle");
            var inside=new List<string>();
            for(int i=0;i<home.Level;i++) foreach(var id in home.Rule.steps[i].takes) if(Array.Find(host.farm.build.list,b=>b.id==id) is {} rule) inside.Add(rule.name.ToLower());
            if(inside.Count>0) t.Text("Уже під дахом:  "+string.Join(", ",inside),"note");
            if(home.Next==null) { t.Text("Кращої оселі немає в усій окрузі","note"); return; }
            List<string> takes=new(), lacks=new();
            foreach(var id in home.Next.takes) if(Array.Find(host.farm.build.list,b=>b.id==id) is {} rule) { takes.Add(rule.name.ToLower()); if(!host.Has(id)) lacks.Add(rule.name.ToLower()); }
            t.Text($"Рівень {level+1}:  "+home.Next.name.ToLower(),"note dark");
            if(takes.Count>0) t.Text("Під дах перейдуть:  "+string.Join(", ",takes),"note dark");
            if(lacks.Count>0) t.Text("Ще не збудовано:  "+string.Join(", ",lacks),"note alert");
            var opens=host.Opens(level+1);
            if(opens.Count>0) t.Text("Відкриються:  "+string.Join(", ",opens),"note dark");
        }
        // Opens the list at the building somebody asked for.
        void PlanFor(string id)
        {
            Show(Panel.Build);
            indoors=ladder=rich=false;
            asked=true;
            wanted=id;
            drawn=0;
        }

        // Buildings that can be made better on their own place. The nearest of a kind is offered.
        void DrawSteps(VisualElement grid)
        {
            var kinds=new HashSet<string>();
            var list=new List<Building>(host.Buildings);
            var me=host.player.transform.position;
            list.RemoveAll(b=>!host.Ours(b.Lot) || !b.Ready || b.Next==null || b.Waits);
            list.Sort((a,b)=>a.Improving!=b.Improving?(a.Improving?-1:1):Vector3.Distance(a.Closest(me),me).CompareTo(Vector3.Distance(b.Closest(me),me)));
            foreach(var one in list)
            {
                if(!one.Improving && !kinds.Add(one.Rule.id)) continue;
                var b=one;
                var step=b.Next;
                float sure=-10;
                var card=Push(grid,"section build-card step-card",()=>
                {
                    var no=host.CheckStep(b);
                    // Much goes into it, so it is asked for twice.
                    if(no==null && Time.unscaledTime-sure>4) { sure=Time.unscaledTime; host.Report("Натисніть іще раз, щоб почати перебудову"); return; }
                    no??=host.Improve(Me,b);
                    Sound(no==null?kit.sounds.craft:kit.sounds.error);
                    if(no!=null) host.Report(no);
                });
                var closed=b.Rule.id=="House"?null:host.Locked(step.house);
                card.EnableInClassList("poor",closed!=null);
                card.EnableInClassList("wanted",wanted==b.Rule.id);
                card.Icon(kit.Of(step.icon),"build-icon");
                var t=card.Box("grow",true);
                t.Text($"{b.Name}  →  {step.name}","subtitle");
                t.Text(step.note+(step.comfort>0?"  •  затишок +"+step.comfort:"")+(step.slots>0?$"  •  ще {step.slots} місць":""),"note");
                if(closed!=null) { t.Text(closed,"note alert"); continue; }
                if(!b.Improving) { Pay(t,step.cost); continue; }
                var state=t.Text("","note dark");
                var done=t.Bar("gold");
                live.Add(()=>{ if(!b) return; done.Fill(b.UpProgress); state.Set("Триває робота  •  "+host.Eta(b.UpTo-host.Seconds)); });
            }
        }

        bool CanTakeDown { get { foreach(var b in host.Buildings) if(host.Ours(b.Lot) && !b.Rule.gift) return true; return false; } }

        bool CanMove { get { foreach(var b in host.Buildings) if(host.Ours(b.Lot) && b.Ready && b.Rule.Movable) return true; return false; } }

        // The real thing is out of sight while its ghost looks for a better place.
        static void Hide(Building b,bool on) { if(b) foreach(var r in b.GetComponentsInChildren<Renderer>()) r.forceRenderingOff=on; }
        void Lift(Building b)
        {
            Mark(null);
            Begin(b.Rule);
            shifted=b;
            moving=true;
            turned=Mathf.Round(b.transform.eulerAngles.y);
            Hide(b,true);
        }
        void PutBack()
        {
            Hide(shifted,false);
            shifted=null;
            if(model) Destroy(model);
            model=null;
            plan=null;
        }

        void Begin(Buildable b)
        {
            Show(Panel.None);
            EndPlan();
            plan=b;
            // Most yards do not lie along the sides of the world, so a new thing first stands along the fence.
            float fence=host.land && host.Abode>=0?host.land.At(host.Abode)?.turn ?? 0:0;
            turned=Mathf.Repeat(fence+Mathf.Round((player.yaw-fence)/90)*90,360);
            model=new GameObject("Plan");
            Building.Model(b,model.transform,host.SideOf(host.Abode));
            skins=model.GetComponentsInChildren<Renderer>();
            foreach(var s in skins) s.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public void EndPlan()
        {
            PutBack();
            dismantling=moving=false;
            Mark(null);
        }

        void Tint(Renderer[] list,Color? c)
        {
            paint??=new MaterialPropertyBlock();
            foreach(var r in list)
            {
                if(!r) continue;
                if(c==null) { r.SetPropertyBlock(null); continue; }
                paint.SetColor("_BaseColor",c.Value);
                r.SetPropertyBlock(paint);
            }
        }
        void Mark(Building b)
        {
            if(marked==b) return;
            if(marked) Tint(marked.GetComponentsInChildren<Renderer>(),null);
            marked=b;
            if(marked) Tint(marked.GetComponentsInChildren<Renderer>(),new Color(.95f,.38f,.30f));
        }

        // Clockwise when the step is above zero.
        void Turn(int steps)
        {
            if(plan==null || steps==0) return;
            turned=Mathf.Repeat(turned+steps*15,360);
            Sound(kit.sounds.hover);
        }
        float nextNotch;

        bool Ground(out Vector3 at,out bool free)
        {
            at=default;
            var mouse=Pointing.At;
            free=Pointing.Touch || IsPicture(root.panel.Pick(RuntimePanelUtils.ScreenToPanel(root.panel,new Vector2(mouse.x,Screen.height-mouse.y))));
            var ray=player.view.ScreenPointToRay(mouse);
            if(ray.direction.y>-.02f) return false;
            var man=host.player.transform.position;
            // Upstairs the floor lies higher than the ground.
            man.y=House.Around(man) is {} h?h.LevelOf(man):0;
            at=ray.GetPoint((man.y-ray.origin.y)/ray.direction.y);
            at=man+Vector3.ClampMagnitude(at-man,host.farm.build.reach);
            return true;
        }

        void RefreshPlan()
        {
            bar??=chrome.Box("build-bar",true);
            barText??=bar.Text("","build-text");
            bar.Show(Placing);
            if(!Placing) return;
            if(host.Helpless || Busy) { EndPlan(); return; }
            if(!Pointing.Any || !Ground(out var at,out bool free)) return;
            bool click=Pointing.Struck && free;
            float wheel=Pointing.Touch?0:Pointing.Wheel;
            if(Mathf.Abs(wheel)>.05f && Time.unscaledTime>=nextNotch) { nextNotch=Time.unscaledTime+.04f; Turn(wheel>0?1:-1); }
            if(dismantling || plan==null)
            {
                Building best=null;
                float near=1.4f;
                foreach(var b in host.Buildings)
                {
                    if(!host.Ours(b.Lot) || (dismantling?b.Rule.gift:!b.Rule.Movable || !b.Ready)) continue;
                    // The table before the rug under it, the chair before the house around it.
                    float d=Vector3.Distance(b.Closest(at),at)+(b.House?.02f:b.Rule.flat?.01f:0);
                    if(d>=near) continue;
                    near=d;
                    best=b;
                }
                Mark(best);
                if(!dismantling)
                {
                    barText.Set(best?"Переставити:  "+best.Rule.name+"      Esc  готово":"Наведіть на річ      Esc  готово");
                    if(!click || !best) return;
                    if(best.Busy) { Sound(kit.sounds.error); host.Report("Зараз зайнято"); return; }
                    Sound(kit.sounds.item);
                    Lift(best);
                    return;
                }
                barText.Set(best?"Розібрати:  "+best.Rule.name+"      Esc  готово":"Наведіть на споруду      Esc  готово");
                if(!click || !best) return;
                var no=host.Demolish(Me,best);
                Sound(no==null?kit.sounds.item:kit.sounds.error);
                if(no!=null || !host.Visiting) host.Report(no??"Розібрано  •  матеріали "+InStore);
                if(!CanTakeDown) EndPlan();
                return;
            }
            at=host.Snap(plan,at,turned);
            model.transform.SetPositionAndRotation(at,Quaternion.Euler(0,turned,0));
            if(moving && (!shifted || shifted.Busy)) { PutBack(); return; }
            var why=host.CheckPlace(plan,at,turned,shifted);
            Tint(skins,why==null?new Color(.55f,.95f,.62f):new Color(.98f,.45f,.38f));
            barText.Set(Pointing.Touch?why??plan.name:(why??plan.name)+"      ‹Q›  ліворуч      ‹E›  праворуч      Коліщатко  точніше      Права кнопка  озирнутися      Esc  "+(plan.strength>0?"готово":"скасувати"));
            if(!click) return;
            if(shifted)
            {
                var not=host.Shift(Me,shifted,at,turned);
                Sound(not==null?kit.sounds.craft:kit.sounds.error);
                if(not!=null) host.Report(not); else PutBack();
                return;
            }
            // The house comes first: a yard is not wide.
            if(Time.unscaledTime-tight56>5 && !host.LeavesRoom(plan,at,turned)) { tight56=Time.unscaledTime; Sound(kit.sounds.error); host.Report("Після цього на дворі не лишиться місця для хати. Натисніть ще раз, якщо так і треба"); return; }
            tight56=-10; var refused=host.Build(Me,plan.id,at,turned);
            Sound(refused==null?kit.sounds.craft:kit.sounds.error);
            if(refused!=null) { host.Report(refused); return; }
            // A fence is usually longer than one section.
            if(plan.strength<=0) EndPlan();
        }

        float tight56=-10;
        bool PlanKeys(Keyboard k)
        {
            if(!Placing) return false;
            int quarter=plan!=null && plan.strength>0?1:3;
            if(Preferences.Down(k,KeyAct.Use) || k.rKey.wasPressedThisFrame && !k.shiftKey.isPressed) Turn(quarter);
            if(Preferences.Down(k,KeyAct.Hand) || k.rKey.wasPressedThisFrame && k.shiftKey.isPressed) Turn(-quarter);
            // Q means something else as soon as the building stands.
            if(!k.escapeKey.wasPressedThisFrame) return Preferences.Down(k,KeyAct.Hand);
            if(shifted) PutBack(); else EndPlan();
            Sound(kit.sounds.close);
            return true;
        }
    }
}
