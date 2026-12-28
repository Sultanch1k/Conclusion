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
        bool indoors, asked, ladder;
        // The building somebody was sent here for.
        string wanted;

        void DrawBuild()
        {
            var home=House.Within;
            if(!asked) { indoors=home && host.Ours(home.Lot); ladder=false; }
            var modes=page.Box("row tabs",true);
            void Tab(string name,bool room,bool steps=false) { Push(modes,"action tab"+(indoors==room && ladder==steps?" on":""),()=>{ indoors=room; ladder=steps; asked=true; drawn=0; },name); }
            Tab("Надворі",false);
            Tab("У хаті",true);
            Tab("Сходинки двору",false,true);
            if(ladder) { DrawLadder(); return; }
            bool housed=!host.HasChest || host.CountOf("House")>0;
            if(indoors)
            {
                int cosy=host.Comfort(host.Abode);
                if(!housed) page.Text("Спершу збудуйте хату на вкладці «Надворі».","note dark");
                else page.Text($"{HamletServer.ComfortName(cosy)}  •  затишок {cosy} зі 100  •  відпочинок удома дає праці +{Mathf.RoundToInt(host.FreshGain(cosy)*100)}%. Посидьте на лаві або полежте в ліжку, пообідайте за столом.","note dark");
            }
            else page.Text(host.HasChest?"Матеріали беруться зі скрині. Будувати можна на своїй ділянці. Споруда росте сама, поки ви зайняті іншим.":"Матеріали беруться з комори. Споруда росте сама, поки ви зайняті іншим.","note dark");
            var grid=page.Add(new ScrollView(ScrollViewMode.Vertical){horizontalScrollerVisibility=ScrollerVisibility.Hidden},"scroll").Box("builds",true);
            if(!indoors) DrawSteps(grid);
            // In a room its own furniture comes first.
            var list=new List<Buildable>(host.farm.build.list);
            if(indoors) list=list.FindAll(b=>b.spot==Spot.Room); else list.RemoveAll(b=>b.spot==Spot.Room);
            if(indoors) list.InsertRange(0,Array.FindAll(host.farm.build.list,b=>b.spot==Spot.Anywhere && b.comfort>0));
            if(indoors) list.AddRange(Array.FindAll(host.farm.build.list,b=>b.spot==Spot.Anywhere && b.comfort<=0));
            foreach(var one in list)
            {
                if(!host.Offers(one)) continue;
                var b=one;
                var card=Push(grid,"section build-card",()=>
                {
                    if(!host.CanPay(b)) { host.Report(Short(b.Cost)); Sound(kit.sounds.error); return; }
                    wanted=null;
                    Begin(b);
                });
                card.EnableInClassList("poor",!host.CanPay(b));
                card.EnableInClassList("wanted",wanted==b.id);
                card.Icon(kit.Of(b.icon),"build-icon");
                var t=card.Box("grow",true);
                t.Text(b.name,"subtitle");
                t.Text((host.HasChest && b.kind==SiteKind.Bed && b.station?"Тут ви отямитеся після поразки":b.note)+(b.comfort>0?"  •  затишок +"+b.comfort:""),"note");
                Pay(t,b.Cost);
                int have=host.CountOf(b);
                if(have>0) t.Text("Збудовано:  "+have,"note");
            }
            var foot=page.Box("row build-foot",true);
            var shift=Push(foot,"action",()=>{ Show(Panel.None); moving=true; },"Переставити");
            shift.SetEnabled(CanMove);
            var off=Push(foot,"action sell",()=>{ Show(Panel.None); dismantling=true; },"Розібрати споруду");
            off.SetEnabled(CanTakeDown);
            foot.Text("Повертається половина матеріалів","note gap");
        }

        void Pay(VisualElement parent,IEnumerable<Price> cost)
        {
            var pay=parent.Box("row build-pay",true);
            foreach(var p in cost)
            {
                pay.Icon(kit.Of(p.item),"icon-s").tooltip=Labels.Name(p.item);
                pay.Text(host.Store[p.item]+" / "+p.n,host.Store[p.item]>=p.n?"number":"number alert");
            }
        }
        // What is missing and where it comes from, in one line.
        string Short(IEnumerable<Price> cost)
        {
            foreach(var p in cost) if(host.Store[p.item]<p.n) return $"Бракує:  {Labels.Name(p.item).ToLower()} {p.n-host.Store[p.item]}  •  {Labels.From(p.item)}";
            return "";
        }
        // Opens the list at the building somebody asked for.
        void PlanFor(string id)
        {
            Show(Panel.Build);
            indoors=ladder=false;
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
            list.RemoveAll(b=>!host.Ours(b.Lot) || !b.Ready || b.Next==null);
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
                    if(no!=null && !host.Store.Has(step.cost)) no=Short(step.cost);
                    // Much goes into it, so it is asked for twice.
                    if(no==null && Time.unscaledTime-sure>4) { sure=Time.unscaledTime; host.Report("Натисніть іще раз, щоб почати перебудову"); return; }
                    no??=host.Improve(Me,b);
                    Sound(no==null?kit.sounds.craft:kit.sounds.error);
                    if(no!=null) host.Report(no);
                });
                card.EnableInClassList("poor",!b.Improving && !host.Store.Has(step.cost));
                card.EnableInClassList("wanted",wanted==b.Rule.id);
                card.Icon(kit.Of(step.icon),"build-icon");
                var t=card.Box("grow",true);
                t.Text($"{b.Name}  →  {step.name}","subtitle");
                t.Text(step.note+(step.comfort>0?"  •  затишок +"+step.comfort:"")+(step.slots>0?$"  •  ще {step.slots} місць":""),"note");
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
            turned=Mathf.Round(player.yaw/90)*90;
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
            var mouse=Mouse.current.position.ReadValue();
            free=root.panel.Pick(RuntimePanelUtils.ScreenToPanel(root.panel,new Vector2(mouse.x,Screen.height-mouse.y)))==null;
            var ray=player.view.ScreenPointToRay(mouse);
            if(ray.direction.y>-.02f) return false;
            at=ray.GetPoint(-ray.origin.y/ray.direction.y);
            var man=host.player.transform.position;
            man.y=0;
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
            var mouse=Mouse.current;
            if(mouse==null || !Ground(out var at,out bool free)) return;
            bool click=mouse.leftButton.wasPressedThisFrame && free;
            float wheel=mouse.scroll.ReadValue().y;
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
            barText.Set((why??plan.name)+"      Q  ліворуч      E  праворуч      Коліщатко  точніше      Esc  "+(plan.strength>0?"готово":"скасувати"));
            if(!click) return;
            if(shifted)
            {
                var not=host.Shift(Me,shifted,at,turned);
                Sound(not==null?kit.sounds.craft:kit.sounds.error);
                if(not!=null) host.Report(not); else PutBack();
                return;
            }
            var refused=host.Build(Me,plan.id,at,turned);
            Sound(refused==null?kit.sounds.craft:kit.sounds.error);
            if(refused!=null) { host.Report(refused); return; }
            // A fence is usually longer than one section.
            if(plan.strength<=0 || !host.CanPay(plan)) EndPlan();
        }

        bool PlanKeys(Keyboard k)
        {
            if(!Placing) return false;
            int quarter=plan!=null && plan.strength>0?1:3;
            if(k.eKey.wasPressedThisFrame || k.rKey.wasPressedThisFrame && !k.shiftKey.isPressed) Turn(quarter);
            if(k.qKey.wasPressedThisFrame || k.rKey.wasPressedThisFrame && k.shiftKey.isPressed) Turn(-quarter);
            // Q means something else as soon as the building stands.
            if(!k.escapeKey.wasPressedThisFrame) return k.qKey.wasPressedThisFrame;
            if(shifted) PutBack(); else EndPlan();
            Sound(kit.sounds.close);
            return true;
        }
    }
}
