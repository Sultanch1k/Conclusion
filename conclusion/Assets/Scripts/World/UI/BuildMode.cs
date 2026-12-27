using System;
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
        public bool Placing => plan!=null || dismantling;

        void DrawBuild()
        {
            page.Text(host.Visiting?"Матеріали беруться зі скрині. Будувати можна на своїй ділянці. Споруда росте сама, поки ви зайняті іншим.":"Матеріали беруться з комори. Споруда росте сама, поки ви зайняті іншим.","note dark");
            var grid=page.Box("builds",true);
            foreach(var one in host.farm.build.list)
            {
                if(!host.Offers(one)) continue;
                var b=one;
                var card=Push(grid,"section build-card",()=>
                {
                    if(!host.CanPay(b)) { host.Report(host.Visiting?"У скрині бракує матеріалів":"У коморі бракує матеріалів"); Sound(kit.sounds.error); return; }
                    Begin(b);
                });
                card.EnableInClassList("poor",!host.CanPay(b));
                card.Icon(kit.Of(b.icon),"build-icon");
                var t=card.Box("grow",true);
                t.Text(b.name,"subtitle");
                t.Text(host.Visiting && b.kind==SiteKind.Bed && b.station?"Тут ви отямитеся після поразки":b.note,"note");
                var pay=t.Box("row build-pay",true);
                void Cost(Item i,int n)
                {
                    if(i==Item.Count) return;
                    pay.Icon(kit.Of(i),"icon-s");
                    pay.Text(host.Store[i]+" / "+n,host.Store[i]>=n?"number":"number alert");
                }
                Cost(b.first,b.a);
                Cost(b.second,b.b);
                int have=host.CountOf(b);
                if(have>0) t.Text("Збудовано:  "+have,"note");
            }
            var foot=page.Box("row build-foot",true);
            var off=Push(foot,"action sell",()=>{ Show(Panel.None); dismantling=true; },"Розібрати споруду");
            off.SetEnabled(CanTakeDown);
            foot.Text("Повертається половина матеріалів","note gap");
        }

        bool CanTakeDown { get { foreach(var b in host.Buildings) if(host.Ours(b.Lot) && !b.Rule.gift) return true; return false; } }

        void Begin(Buildable b)
        {
            Show(Panel.None);
            EndPlan();
            plan=b;
            turned=Mathf.Round(player.yaw/90)*90;
            model=new GameObject("Plan");
            Building.Model(b,model.transform);
            skins=model.GetComponentsInChildren<Renderer>();
            foreach(var s in skins) s.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public void EndPlan()
        {
            if(model) Destroy(model);
            model=null;
            plan=null;
            dismantling=false;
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
            if(dismantling)
            {
                Building best=null;
                float near=1.4f;
                foreach(var b in host.Buildings)
                {
                    if(!host.Ours(b.Lot) || b.Rule.gift) continue;
                    float d=Vector3.Distance(b.Closest(at),at);
                    if(d>=near) continue;
                    near=d;
                    best=b;
                }
                Mark(best);
                barText.Set(best?"Розібрати:  "+best.Rule.name+"      Esc  готово":"Наведіть на споруду      Esc  готово");
                if(!click || !best) return;
                var no=host.Demolish(Me,best);
                Sound(no==null?kit.sounds.item:kit.sounds.error);
                if(no!=null || !host.Visiting) host.Report(no??"Розібрано  •  матеріали в коморі");
                if(!CanTakeDown) EndPlan();
                return;
            }
            at=host.Snap(plan,at,turned);
            model.transform.SetPositionAndRotation(at,Quaternion.Euler(0,turned,0));
            var why=host.CheckPlace(plan,at,turned);
            Tint(skins,why==null?new Color(.55f,.95f,.62f):new Color(.98f,.45f,.38f));
            barText.Set((why??plan.name)+"      Q  ліворуч      E  праворуч      Коліщатко  точніше      Esc  "+(plan.strength>0?"готово":"скасувати"));
            if(!click) return;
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
            EndPlan();
            Sound(kit.sounds.close);
            return true;
        }
    }
}
