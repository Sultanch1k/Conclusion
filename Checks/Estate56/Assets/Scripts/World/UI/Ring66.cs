using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    // Block 66: the ring of things for the hands, going by itself along the marked way, the next thing at hand.
    public sealed partial class GameHud
    {
        const float Wheel66=330, Cell66=74, Hold66=.22f;
        VisualElement wheel; readonly VisualElement[] wheelSlots=new VisualElement[belt.Length], wheelIcons=new VisualElement[belt.Length]; Label wheelName; Vector2 wheelWay; double handDown=-1; int wheelOn=-1;
        // While it is open the mouse chooses and does not turn the head.
        public bool Wheel=>wheel!=null && wheel.style.display!=DisplayStyle.None;
        internal int WheelOn=>wheelOn;
        void HandKey66(Keyboard k)
        {
            bool may=!Busy && !MenuOpen && !Talking && !Telling && !Placing && !host.Drawing && !host.Helpless;
            if(Preferences.Down(k,KeyAct.Hand)) handDown=Time.unscaledTimeAsDouble;
            if(handDown<0) { if(Wheel) wheel.Show(false); return; }
            if(!may) { if(Wheel) wheel.Show(false); if(!Preferences.Held(k,KeyAct.Hand)) handDown=-1; return; }
            if(Preferences.Held(k,KeyAct.Hand)) { if(!Wheel && Time.unscaledTimeAsDouble-handDown>Hold66) OpenWheel66(); return; }
            handDown=-1; if(!Wheel) { SwapHand(); if(!Application.isBatchMode && PlayerPrefs.GetInt("wheel.told",0)==0) { PlayerPrefs.SetInt("wheel.told",1); host.Report("Утримайте ‹Q›: відкриється коло з усіма речами"); } return; }
            wheel.Show(false); if(wheelOn<0) return; var i=OnBelt(wheelOn); if(host.InHand!=i) Quick(wheelOn);
        }
        void OpenWheel66()
        {
            if(wheel==null)
            {
                wheel=chrome.Box("",true); wheel.style.position=Position.Absolute; wheel.style.left=Length.Percent(50); wheel.style.top=Length.Percent(50); wheel.style.width=Wheel66; wheel.style.height=Wheel66; wheel.style.marginLeft=-Wheel66/2; wheel.style.marginTop=-Wheel66/2-40; wheel.style.backgroundColor=new Color(.12f,.24f,.25f,.82f); foreach(var set in new Action<StyleLength>[]{v=>wheel.style.borderTopLeftRadius=v,v=>wheel.style.borderTopRightRadius=v,v=>wheel.style.borderBottomLeftRadius=v,v=>wheel.style.borderBottomRightRadius=v}) set(Wheel66/2);
                for(int i=0;i<belt.Length;i++)
                {
                    float a=i*Mathf.PI*2/belt.Length; var s=wheelSlots[i]=wheel.Box("hand",true); s.style.position=Position.Absolute; s.style.backgroundColor=new Color(.99f,.97f,.90f); s.style.marginLeft=s.style.marginTop=s.style.marginRight=s.style.marginBottom=0; s.style.width=Cell66; s.style.height=Cell66; s.style.left=Wheel66/2+Mathf.Sin(a)*118-Cell66/2; s.style.top=Wheel66/2-Mathf.Cos(a)*118-Cell66/2; wheelIcons[i]=s.Icon(null,"hand-icon");
                }
                wheelName=wheel.Text("","name"); wheelName.style.position=Position.Absolute; wheelName.style.left=Wheel66/2-62; wheelName.style.width=124; wheelName.style.top=Wheel66/2-24; wheelName.style.height=48; wheelName.style.whiteSpace=WhiteSpace.Normal; wheelName.style.unityTextAlign=TextAnchor.MiddleCenter; wheelName.style.color=new Color(1,.96f,.86f);
            }
            for(int i=0;i<belt.Length;i++) { var it=OnBelt(i); wheelIcons[i].style.backgroundImage=kit.Of(it); wheelSlots[i].style.opacity=host.Bag[it]>0?1:.4f; }
            wheelWay=default; wheelOn=-1; wheel.Show(true); Sound(kit.sounds.open); Turn66(default);
        }
        internal void Turn66(Vector2 mouse)
        {
            if(!Wheel) return; wheelWay=Vector2.ClampMagnitude(wheelWay+mouse,90);
            int on=wheelWay.magnitude<22?-1:Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(wheelWay.x,wheelWay.y)/(Mathf.PI*2),1)*belt.Length)%belt.Length; if(on!=wheelOn && on>=0) Sound(kit.sounds.click); wheelOn=on;
            for(int i=0;i<belt.Length;i++) { wheelSlots[i].style.scale=new Scale(Vector3.one*(i==on?1.22f:1)); wheelSlots[i].EnableInClassList("on",i==on); } if(on<0) { wheelName.Set("Ведіть мишею"); return; } var it=OnBelt(on); wheelName.Set(Tongue.Say(Labels.Name(it))+(host.Bag[it]>0?"":"\n"+Tongue.Say("немає")));
        }

        // ------------------------------------------------------------ going by itself
        // Along the golden way when something is marked, otherwise straight ahead. Null when he has come.
        internal Vector3? Steer66(Vector3 ahead,bool led)
        {
            if(!led) return ahead; if(Distance<There) return null; if(!wayKnown || route.Count<2) return Vector3.zero;
            var man=host.Outer(host.player.transform.position); var spot=Ahead(man,host.Hero.Rides?5:2.2f);
            // No corner is cut: the end of a railing or of a fence stands there.
            if(UnityEngine.AI.NavMesh.SamplePosition(man,out var feet,1.5f,-1) && UnityEngine.AI.NavMesh.SamplePosition(spot,out var on,1.5f,-1) && UnityEngine.AI.NavMesh.Raycast(feet.position,on.position,out _,-1)) { int i=1; while(i<route.Count-1 && new Vector2(route[i].x-man.x,route[i].z-man.z).sqrMagnitude<.36f) i++; spot=route[i]; }
            var to=spot-man; to.y=0; return to.sqrMagnitude<.04f?Vector3.zero:to.normalized;
        }
        internal bool MayGo66=>ready && !host.Choosing && !host.Helpless && !Busy && !MenuOpen && !Talking && !Telling && !Placing && !host.Drawing && (host.Hero.Rides || !host.Threatened);

        // Names that would lie on one another stand one above the other.
        readonly System.Collections.Generic.List<Rect> spread66=new(); readonly System.Collections.Generic.List<Label> order66=new();
        void Spread66(int n)
        {
            spread66.Clear(); order66.Clear(); for(int i=0;i<n;i++) order66.Add(tags[i]); order66.Sort((a,b)=>b.style.top.value.value.CompareTo(a.style.top.value.value));
            foreach(var l in order66)
            {
                float w=l.resolvedStyle.width, h=l.resolvedStyle.height; if(!(w>1) || !(h>1)) continue; float x=l.style.left.value.value, y=l.style.top.value.value, was=y;
                for(int go=0;go<8;go++) { int hit=spread66.FindIndex(r=>r.Overlaps(new Rect(x-w/2,y-h,w,h))); if(hit<0) break; y=spread66[hit].yMin-2; } if(y!=was) l.style.top=y; spread66.Add(new Rect(x-w/2,y-h,w,h));
            }
        }

        // ------------------------------------------------------------ the next thing at hand
        Transform other66; float otherAsk;
        string Next66(Transform near)
        {
            if(Time.unscaledTime>=otherAsk) { otherAsk=Time.unscaledTime+.2f; other66=near && !host.Work && host.InHand!=Item.Rod?host.Other66(near):null; }
            return other66 && near && other66!=near?"   •   ‹R› інше поруч":"";
        }
    }
}
