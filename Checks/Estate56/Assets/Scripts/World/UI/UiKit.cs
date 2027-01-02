using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    [CreateAssetMenu(menuName="Conclusion/UI kit")]
    public sealed class UiKit : ScriptableObject
    {
        public PanelSettings panel;
        public StyleSheet style;
        public Texture2D[] items;
        public Texture2D[] symbols;
        public SoundKit sounds;
        public Texture2D Of(Item i) => (uint)i<items.Length ? items[(int)i] : null;
        public Texture2D Of(string symbol) => symbol!=null && symbol.StartsWith(Luxury62.Mark)?Luxury62.Icon(symbol):Array.Find(symbols,t=>t && t.name==symbol);
    }

    // Small builders, so panels read as layout and not as plumbing.
    static class Ui
    {
        public static T Add<T>(this VisualElement parent,T child,string classes) where T:VisualElement
        {
            foreach(var c in classes.Split(' ')) if(c.Length>0) child.AddToClassList(c);
            parent.Add(child);
            return child;
        }
        public static VisualElement Box(this VisualElement parent,string classes,bool passive=false)
        {
            var e=parent.Add(new VisualElement(),classes);
            if(passive) e.pickingMode=PickingMode.Ignore;
            return e;
        }
        public static Label Text(this VisualElement parent,string text,string classes)
        {
            var l=parent.Add(new Label(),classes); Tongue.Put(l,text);
            l.pickingMode=PickingMode.Ignore;
            return l;
        }
        public static VisualElement Icon(this VisualElement parent,Texture2D image,string classes="icon")
        {
            var e=parent.Box(classes,true);
            e.style.backgroundImage=image;
            return e;
        }
        public static void Show(this VisualElement e,bool on)
        {
            var d=on?DisplayStyle.Flex:DisplayStyle.None;
            if(e.style.display!=d) e.style.display=d;
        }
        public static void Set(this TextElement l,string text) => Tongue.Put(l,text);
        public static void Fill(this VisualElement bar,float share) => bar.style.width=Length.Percent(Mathf.Clamp01(share)*100);
        // A track with a coloured fill. Returns the fill.
        public static VisualElement Bar(this VisualElement parent,string tone,string classes="bar")
            => parent.Box(classes,true).Box("bar-fill "+tone,true);
    }

    // Play arrows drawn as vectors, one to three.
    sealed class PaceMark : VisualElement
    {
        readonly int count;
        public PaceMark(int count)
        {
            this.count=count;
            pickingMode=PickingMode.Ignore;
            AddToClassList("pace-mark");
            generateVisualContent+=Draw;
            RegisterCallback<CustomStyleResolvedEvent>(_=>MarkDirtyRepaint());
        }
        void Draw(MeshGenerationContext c)
        {
            var p=c.painter2D;
            float w=9,h=12,x=(contentRect.width-w*count)/2,y=(contentRect.height-h)/2;
            p.fillColor=resolvedStyle.color;
            for(int i=0;i<count;i++)
            {
                p.BeginPath();
                p.MoveTo(new Vector2(x+i*w,y));
                p.LineTo(new Vector2(x+i*w+w,y+h/2));
                p.LineTo(new Vector2(x+i*w,y+h));
                p.ClosePath();
                p.Fill();
            }
        }
    }
}
