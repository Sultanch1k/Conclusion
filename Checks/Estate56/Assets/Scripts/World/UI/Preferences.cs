using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    public enum KeyAct { Forward, Back, Left, Right, Run, Jump, Use, Hand, Bag, Craft, Orders, Market, Quests, Build, Map, Realm, Order, Pace, Wait, Estate, Cursor, Auto }

    // What the player has chosen for himself: picture, text, mouse and keys. Kept on this computer, the world knows nothing of it.
    public static class Preferences
    {
        // ------------------------------------------------------------ keys
        static readonly (string name,Key key)[] standard={
            ("Уперед",Key.W),("Назад",Key.S),("Ліворуч",Key.A),("Праворуч",Key.D),("Біг",Key.LeftShift),("Стрибок",Key.Space),("Дія поруч",Key.E),("Руки; тримати: коло речей",Key.Q),
            ("Запаси",Key.I),("Ремесло",Key.C),("Накази",Key.O),("Ринок",Key.N),("Доручення",Key.J),("Будівництво",Key.B),("Карта",Key.M),("Громада",Key.K),("Наказ загонові",Key.G),("Темп часу",Key.T),("Швидке очікування",Key.H),("Земельна книга",Key.L),("Показати курсор",Key.LeftAlt),("Іти самому до мітки",Key.X)};
        static Key[] keys;
        public static int Count=>standard.Length;
        public static string Name(KeyAct a)=>standard[(int)a].name;
        public static Key Of(KeyAct a)
        {
            if(keys==null)
            {
                keys=new Key[standard.Length];
                for(int i=0;i<keys.Length;i++) { var k=(Key)PlayerPrefs.GetInt("key."+(KeyAct)i,(int)standard[i].key); keys[i]=Allowed(k)?k:standard[i].key; }
            }
            return keys[(int)a];
        }
        public static bool Down(Keyboard k,KeyAct a)=>k!=null && k[Of(a)].wasPressedThisFrame;
        public static bool Held(Keyboard k,KeyAct a)=>k!=null && k[Of(a)].isPressed;
        // These keep their own meaning.
        public static bool Allowed(Key k)=>k!=Key.None && Enum.IsDefined(typeof(Key),k) && k is not (Key.Escape or Key.Tab or Key.Enter or Key.NumpadEnter or Key.F1 or Key.F2 or Key.F8 or Key.R or Key.LeftArrow or Key.RightArrow or Key.LeftWindows or Key.RightWindows or Key.IMESelected or (>=Key.Digit1 and <=Key.Digit0));
        // Two actions never share a key: the other one gets the key this one had.
        public static bool Bind(KeyAct a,Key k)
        {
            if(!Allowed(k)) return false;
            var had=Of(a);
            for(int i=0;i<keys.Length;i++) if(i!=(int)a && keys[i]==k) { keys[i]=had; PlayerPrefs.SetInt("key."+(KeyAct)i,(int)had); }
            keys[(int)a]=k;
            PlayerPrefs.SetInt("key."+a,(int)k);
            return true;
        }
        public static void StandardKeys() { for(int i=0;i<standard.Length;i++) PlayerPrefs.DeleteKey("key."+(KeyAct)i); keys=null; }
        public static string Sign(KeyAct a)=>Sign(Of(a));
        public static string Sign(Key k)=>k switch { Key.LeftShift=>"Shift", Key.RightShift=>"Shift праворуч", Key.Space=>"Пробіл", Key.LeftCtrl=>"Ctrl", Key.RightCtrl=>"Ctrl праворуч", Key.LeftAlt=>"Alt", Key.RightAlt=>"Alt праворуч", Key.UpArrow=>"↑", Key.DownArrow=>"↓", Key.Backquote=>"~", Key.Comma=>",", Key.Period=>".", Key.Slash=>"/", Key.Semicolon=>";", Key.Quote=>"'", Key.LeftBracket=>"[", Key.RightBracket=>"]", Key.Minus=>"-", Key.Equals=>"=", Key.Backslash=>"\\", _=>k.ToString() };

        // ------------------------------------------------------------ mouse
        static float look=-1;
        public static float Look { get=>look<0?look=Mathf.Clamp(PlayerPrefs.GetFloat("mouse.look",1),.3f,2.5f):look; set=>PlayerPrefs.SetFloat("mouse.look",look=Mathf.Clamp(value,.3f,2.5f)); }
        static int free=-1;
        // The mouse looks round by itself. The old way, with the right button, stays for whoever wants it.
        public static bool FreeLook { get=>(free<0?free=PlayerPrefs.GetInt("mouse.free",1):free)==1; set=>PlayerPrefs.SetInt("mouse.free",free=value?1:0); }
        static int flip=-1;
        public static bool Flip { get=>(flip<0?flip=PlayerPrefs.GetInt("mouse.flip",0):flip)==1; set=>PlayerPrefs.SetInt("mouse.flip",flip=value?1:0); }

        // ------------------------------------------------------------ text
        public static readonly (string name,float by)[] texts={("Звичайний",1),("Більший",1.08f),("Найбільший",1.16f)};
        public static int Text { get=>Mathf.Clamp(PlayerPrefs.GetInt("text.size",1),0,texts.Length-1); set=>PlayerPrefs.SetInt("text.size",Mathf.Clamp(value,0,texts.Length-1)); }
        static readonly Vector2 whole=new(1600,900);
        public static void Size(PanelSettings p) { var s=whole/(texts[Text].by*(Pointing.Touch?1.1f:1)); p.referenceResolution=new Vector2Int(Mathf.RoundToInt(s.x),Mathf.RoundToInt(s.y)); }

        // ------------------------------------------------------------ picture
        // Share of the screen that is drawn, how far shadows fall, smoothing of edges, how far things keep their detail.
        public static readonly (string name,float scale,float shadow,int smooth,float detail)[] grades={("Легка",.75f,.45f,1,.6f),("Звичайна",1,1,0,1),("Висока",1,1.5f,4,1.6f)};
        public static int Grade { get=>Mathf.Clamp(PlayerPrefs.GetInt("picture.grade",Pointing.Touch?0:1),0,grades.Length-1); set { PlayerPrefs.SetInt("picture.grade",Mathf.Clamp(value,0,grades.Length-1)); Picture(); } }
        public static readonly (string name,int rate)[] rates={("Як екран",0),("60",60),("30",30)};
        public static int Rate { get=>Mathf.Clamp(PlayerPrefs.GetInt("picture.rate",0),0,rates.Length-1); set { PlayerPrefs.SetInt("picture.rate",Mathf.Clamp(value,0,rates.Length-1)); Picture(); } }
        static UniversalRenderPipelineAsset first, own;
        static float detail;
        // A copy is changed, never the file of the project.
        public static void Picture()
        {
            if(Application.isBatchMode || Application.isEditor) return;
            if(!first)
            {
                first=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
                if(!first) return;
                own=UnityEngine.Object.Instantiate(first);
                detail=QualitySettings.lodBias;
                QualitySettings.renderPipeline=own;
            }
            var g=grades[Grade];
            own.renderScale=first.renderScale*g.scale;
            own.shadowDistance=first.shadowDistance*g.shadow;
            own.msaaSampleCount=g.smooth==0?first.msaaSampleCount:Mathf.Max(g.smooth,g.smooth>1?first.msaaSampleCount:1);
            QualitySettings.lodBias=detail*g.detail;
            int rate=rates[Rate].rate;
            QualitySettings.vSyncCount=rate==0?1:0;
            Application.targetFrameRate=rate==0?-1:rate;
        }

        static readonly Vector2Int[] windows={new(1280,720),new(1600,900),new(1920,1080),new(2560,1440)};
        // The whole screen first, then every window that fits on it.
        public static List<Vector2Int> Screens()
        {
            var full=new Vector2Int(Display.main.systemWidth,Display.main.systemHeight);
            var l=new List<Vector2Int>{Vector2Int.zero};
            foreach(var w in windows) if(w.x<full.x && w.y<full.y) l.Add(w);
            return l;
        }
        public static bool Shows(Vector2Int s)=>s==Vector2Int.zero?Screen.fullScreen:!Screen.fullScreen && Screen.width==s.x && Screen.height==s.y;
        // Unity remembers the choice itself.
        public static void Resize(Vector2Int s)
        {
            if(s==Vector2Int.zero) Screen.SetResolution(Display.main.systemWidth,Display.main.systemHeight,FullScreenMode.FullScreenWindow);
            else Screen.SetResolution(s.x,s.y,FullScreenMode.Windowed);
        }
    }

    public sealed partial class GameHud
    {
        int settingsOn;
        KeyAct? binding;
        internal bool Binding=>binding!=null;
        readonly Dictionary<Panel,Label> tabKeys=new();
        static KeyAct? ActOf(Panel p)=>p switch { Panel.Bag=>KeyAct.Bag, Panel.Craft=>KeyAct.Craft, Panel.Orders=>KeyAct.Orders, Panel.Market=>KeyAct.Market, Panel.Quests=>KeyAct.Quests, Panel.Build=>KeyAct.Build, Panel.Map=>KeyAct.Map, Panel.Realm=>KeyAct.Realm, Panel.Estate=>KeyAct.Estate, _=>null };
        Label handKey;
        void TabKeys() { handKey?.Set("‹Q›"); foreach(var (p,l) in tabKeys) if(ActOf(p) is {} a) l.Set(Preferences.Sign(a)); }

        // True while the next key belongs to the settings and to nothing else.
        bool Rebind(Keyboard k)
        {
            if(binding is not {} a) return false;
            if(Shown!=Panel.Settings) { binding=null; return false; }
            foreach(var key in k.allKeys)
            {
                if(key==null || !key.wasPressedThisFrame) continue;
                binding=null; drawn=0;
                if(key.keyCode==Key.Escape) break;
                if(!Preferences.Bind(a,key.keyCode)) { Sound(kit.sounds.error); host.Report("Ця клавіша вже зайнята грою, виберіть іншу"); break; }
                Sound(kit.sounds.done); TabKeys();
                break;
            }
            return true;
        }

        VisualElement ChoiceRow(string name,VisualElement into)
        {
            into.Text(name,"name choice-name");
            var row=into.Box("row choice",true);
            return row;
        }
        void Option(VisualElement row,string name,bool on,Action pick)=>Push(row,"chip"+(on?" on":""),()=>{ pick(); drawn=0; },name);

        void DrawSettings()
        {
            var bar=page.Box("row tabs",true);
            string[] names={"Гра","Вигляд","Звук","Керування"};
            for(int i=0;i<names.Length;i++) { int n=i; Push(bar,"chip"+(settingsOn==i?" on":""),()=>{ settingsOn=n; binding=null; drawn=0; },names[i]); }
            switch(settingsOn)
            {
                case 1: DrawPicture(page); break;
                case 2:
                    Level("Дії та кроки",Mix.Effects); Level("Природа",Mix.Nature); Level("Інтерфейс",Mix.Interface);
                    break;
                case 3: DrawControls(page); break;
                default: DrawGame(); return;
            }
            if(settingsOn!=3) page.Box("grow",true);
            Push(page,"action strong big",()=>Toggle(Panel.Settings),"Продовжити гру");
        }
        void Level(string name,Mix mix)=>Slide(page,name,0,1,Loudness.Get(mix),v=>Loudness.Set(mix,v));
        void Slide(VisualElement into,string name,float from,float to,float now,Action<float> set)
        {
            var row=into.Box("row setting",true);
            row.Text(name,"name setting-name");
            var s=row.Add(new Slider(from,to){focusable=false,value=now},"slider");
            s.RegisterValueChangedCallback(e=>set(e.newValue));
        }
        void DrawPicture(VisualElement into)
        {
            var speech=ChoiceRow("Мова",into);
            for(int i=0;i<Tongue.languages.Length;i++) { int n=i; Option(speech,Tongue.AsIs+Tongue.languages[i].name,Tongue.Language==i,()=>Speak(n)); }
            var size=ChoiceRow("Розмір тексту й вікон",into);
            for(int i=0;i<Preferences.texts.Length;i++) { int n=i; Option(size,Preferences.texts[i].name,Preferences.Text==i,()=>{ Preferences.Text=n; Preferences.Size(Document.panelSettings); }); }
            var screen=Pointing.Touch?null:ChoiceRow("Екран",into);
            if(screen!=null) foreach(var s in Preferences.Screens()) { var to=s; Option(screen,s==Vector2Int.zero?"На весь екран":$"{s.x} × {s.y}",Preferences.Shows(s),()=>{ Preferences.Resize(to); page.schedule.Execute(()=>drawn=0).StartingIn(300); }); }
            var grade=ChoiceRow("Якість картинки",into);
            for(int i=0;i<Preferences.grades.Length;i++) { int n=i; Option(grade,Preferences.grades[i].name,Preferences.Grade==i,()=>Preferences.Grade=n); }
            into.Text("Легка для слабших комп’ютерів: простіші тіні й менша чіткість. Висока просить добру відеокарту.","note");
            var rate=ChoiceRow("Кадрів за секунду",into);
            for(int i=0;i<Preferences.rates.Length;i++) { int n=i; Option(rate,Preferences.rates[i].name,Preferences.Rate==i,()=>Preferences.Rate=n); }
        }
        void Speak(int language) { if(Tongue.Language==language) return; Tongue.Language=language; Tongue.Again(Document.rootVisualElement); drawn=0; }
        void DrawControls(VisualElement into)
        {
            Slide(into,Pointing.Touch?"Чутливість повороту":"Чутливість миші",.3f,2.5f,Preferences.Look,v=>Preferences.Look=v);
            if(!Pointing.Touch)
            {
                var way=into.Box("row setting",true); way.Text("Озиратися","name setting-name");
                Option(way,"Рухом миші",Preferences.FreeLook,()=>Preferences.FreeLook=true); Option(way,"З правою кнопкою",!Preferences.FreeLook,()=>Preferences.FreeLook=false);
            }
            var flip=into.Box("row setting",true);
            flip.Text(Pointing.Touch?"Погляд угору й униз":"Вертикаль миші","name setting-name");
            Option(flip,"Звичайна",!Preferences.Flip,()=>Preferences.Flip=false); Option(flip,"Навпаки",Preferences.Flip,()=>Preferences.Flip=true);
            if(Pointing.Touch) { into.Text("Лівий палець веде, правий повертає погляд. Два пальці наближають. Велика кнопка діє тим, що в руках.","note"); return; }
            var list=into.Add(new ScrollView(ScrollViewMode.Vertical){horizontalScrollerVisibility=ScrollerVisibility.Hidden},"scroll");
            list.Text("Натисніть на клавішу, щоб змінити її","subtitle");
            var keys=list.Box("keys",true);
            for(int i=0;i<Preferences.Count;i++)
            {
                var a=(KeyAct)i;
                var row=keys.Box("row key-row",true);
                Push(row,"key key-pick"+(binding==a?" asked":""),()=>{ binding=binding==a?null:a; drawn=0; },binding==a?"Нова…":Preferences.Sign(a));
                row.Text(Preferences.Name(a),"note dark");
            }
            Push(Wrapped(list),"action",()=>{ Preferences.StandardKeys(); binding=null; TabKeys(); drawn=0; },"Повернути стандартні клавіші");
            list.Text("Незмінні","subtitle spaced");
            var still=list.Box("keys",true);
            foreach(var (key,what) in new[]{("Ліва кнопка","Дія предметом"),("Тримати її","Рубати, добувати, бити"),("Тримати й відпустити","Постріл із лука"),("Права кнопка","Поворот, коли видно курсор"),("Коліщатко","Наближення"),("1  2  3  6","Сокира, лук, їжа, кайло"),("7","Сісти на коня, злізти"),("R","Інша річ поруч"),("R, коліщатко","Повернути споруду"),("F1  F2","Родичі"),("Tab","Назви місць"),("Esc","Закрити")})
            {
                var row=still.Box("row key-row",true);
                row.Text(key,"key");
                row.Text(what,"note dark");
            }
            list.Text("Підказки в тексті гри називають стандартні клавіші.","note");
        }
    }
}
