using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    // The mark on a clasp and in the book of pledges. Worn: a part of the edge is missing, the eye has to compare.
    sealed class SealGlyph : VisualElement
    {
        readonly HamletServer.Mark60 m; readonly bool worn;
        public SealGlyph(HamletServer.Mark60 m,bool worn,float size) { this.m=m; this.worn=worn; style.width=size; style.height=size; style.flexShrink=0; pickingMode=PickingMode.Ignore; generateVisualContent+=Draw; }
        void Draw(MeshGenerationContext c)
        {
            var p=c.painter2D; float r=contentRect.width/2; var o=new Vector2(r,r); var ink=worn?new Color(.45f,.27f,.08f):new Color(.55f,.1f,.1f); Vector2 At(float a,float k)=>o+new Vector2(Mathf.Sin(a),-Mathf.Cos(a))*r*k;
            p.fillColor=worn?new Color(.86f,.66f,.33f):new Color(.96f,.86f,.78f); p.BeginPath(); p.Arc(o,r*.93f,0,360); p.Fill(); p.strokeColor=ink; p.fillColor=ink; p.lineWidth=r*.06f; p.lineCap=LineCap.Round; p.lineJoin=LineJoin.Round;
            void Loop(int n,Func<int,Vector2> at) { p.BeginPath(); p.MoveTo(at(0)); for(int i=1;i<n;i++) p.LineTo(at(i)); p.ClosePath(); p.Stroke(); }
            // The edge: a ring, a shield or a square on its corner.
            if(m.edge==0) { p.BeginPath(); p.Arc(o,r*.68f,0,360); p.Stroke(); } else if(m.edge==1) Loop(5,i=>new[]{new Vector2(r*.42f,r*.45f),new Vector2(r*1.58f,r*.45f),new Vector2(r*1.5f,r*1.12f),new Vector2(r,r*1.66f),new Vector2(r*.5f,r*1.12f)}[i]); else Loop(4,i=>At(i*Mathf.PI/2,.72f));
            for(int i=0;i<m.teeth;i++) { if(worn && i%5==3) continue; float a=i*Mathf.PI*2/m.teeth; p.BeginPath(); p.MoveTo(At(a,.78f)); p.LineTo(At(a,.90f)); p.Stroke(); }
            p.lineWidth=r*.09f;
            switch(m.sign)
            {
                case 0: p.BeginPath(); p.Arc(o,r*.26f,40,320); p.Stroke(); break;
                case 1: p.BeginPath(); p.MoveTo(At(0,.32f)); p.LineTo(At(Mathf.PI,.34f)); p.MoveTo(o+new Vector2(-r*.24f,-r*.08f)); p.LineTo(o+new Vector2(r*.24f,-r*.08f)); p.Stroke(); break;
                case 2: for(int i=0;i<3;i++) { p.BeginPath(); p.MoveTo(At(i*Mathf.PI/3,.32f)); p.LineTo(At(i*Mathf.PI/3+Mathf.PI,.32f)); p.Stroke(); } break;
                case 3: p.BeginPath(); p.MoveTo(o+new Vector2(-r*.3f,r*.2f)); p.LineTo(o+new Vector2(0,-r*.28f)); p.LineTo(o+new Vector2(r*.3f,r*.2f)); p.Stroke(); break;
                default: p.BeginPath(); p.MoveTo(o+new Vector2(r*.2f,-r*.3f)); p.LineTo(o+new Vector2(-r*.2f,-r*.02f)); p.LineTo(o+new Vector2(r*.2f,r*.06f)); p.LineTo(o+new Vector2(-r*.2f,r*.3f)); p.Stroke(); break;
            }
            for(int i=0;i<m.dots;i++) { p.BeginPath(); p.Arc(o+new Vector2((i-(m.dots-1)/2f)*r*.19f,r*.44f),r*.055f,0,360); p.Fill(); }
        }
    }
    // A whole map. Nine windows look at it, each turned in its own way.
    sealed class TornMap : VisualElement
    {
        readonly int seed,stones; public TornMap(int seed,int stones,float size) { this.seed=seed; this.stones=stones; style.position=Position.Absolute; style.width=size; style.height=size; pickingMode=PickingMode.Ignore; generateVisualContent+=Draw; }
        void Draw(MeshGenerationContext c)
        {
            var p=c.painter2D; float s=contentRect.width; var d=new System.Random(seed); Vector2 V(float x,float y)=>new(x*s,y*s); float R()=>(float)d.NextDouble();
            p.fillColor=new Color(.91f,.83f,.64f); p.BeginPath(); p.MoveTo(V(0,0)); p.LineTo(V(1,0)); p.LineTo(V(1,1)); p.LineTo(V(0,1)); p.ClosePath(); p.Fill(); p.lineCap=LineCap.Round; p.lineJoin=LineJoin.Round;
            // The river from the left to the right, the road from the top to the bottom: they cross every row and every column.
            float a=.2f+R()*.12f, b=.5f+R()*.14f, e=.72f+R()*.14f; p.strokeColor=new Color(.29f,.50f,.60f); p.lineWidth=s*.045f; p.BeginPath(); p.MoveTo(V(0,a)); p.BezierCurveTo(V(.3f,a-.1f),V(.35f,b+.1f),V(.5f,b)); p.BezierCurveTo(V(.66f,b-.12f),V(.75f,e+.08f),V(1,e)); p.Stroke();
            float g=.72f+R()*.1f, h=.3f+R()*.08f; p.strokeColor=new Color(.55f,.33f,.15f); p.lineWidth=s*.016f; p.BeginPath(); p.MoveTo(V(g,0)); p.BezierCurveTo(V(g+.06f,.3f),V(.62f,.36f),V(.5f,.5f)); p.BezierCurveTo(V(.34f,.66f),V(h-.1f,.8f),V(h,1)); p.Stroke();
            // Every piece has a corner of its own, so that there is only one right way to lay it: trees, hills, houses, and the sun of the map.
            p.strokeColor=new Color(.35f,.42f,.2f); p.lineWidth=s*.011f;
            void Tree(float x,float y) { p.BeginPath(); p.MoveTo(V(x,y)); p.LineTo(V(x,y-.05f)); p.MoveTo(V(x-.025f,y-.035f)); p.LineTo(V(x,y-.085f)); p.LineTo(V(x+.025f,y-.035f)); p.Stroke(); }
            void Hill(float x,float y) { p.BeginPath(); p.MoveTo(V(x-.05f,y)); p.BezierCurveTo(V(x-.02f,y-.06f),V(x+.02f,y-.06f),V(x+.05f,y)); p.Stroke(); }
            void House(float x,float y) { p.BeginPath(); p.MoveTo(V(x-.03f,y)); p.LineTo(V(x-.03f,y-.035f)); p.LineTo(V(x,y-.065f)); p.LineTo(V(x+.03f,y-.035f)); p.LineTo(V(x+.03f,y)); p.ClosePath(); p.Stroke(); }
            Tree(.08f,.11f); Tree(.14f,.12f); Hill(.44f,.1f); Hill(.53f,.11f); House(.93f,.12f); Tree(.07f,.62f); Tree(.13f,.63f); Hill(.58f,.42f); House(.92f,.45f); House(.08f,.95f); Hill(.14f,.78f); Hill(.9f,.96f); Hill(.82f,.95f);
            // The pile of stones by the road. Its number is what one came for.
            p.fillColor=new Color(.65f,.12f,.1f); for(int i=0;i<stones;i++) { p.BeginPath(); p.Arc(V(.44f+i*.042f,.90f-.02f),s*.016f,0,360); p.Fill(); } p.strokeColor=p.fillColor; p.BeginPath(); p.Arc(V(.44f+(stones-1)*.021f,.88f),s*(.035f+.021f*stones),0,360); p.lineWidth=s*.008f; p.Stroke();
        }
    }
    // Earth over a find. The hand rubs it off.
    sealed class Crust : VisualElement
    {
        readonly (Vector2 at,float r,Color tone)[] clods; readonly bool[] gone; readonly Action<float> told; public float Clean=>gone.Count(g=>g)/(float)gone.Length;
        public Crust(int seed,Action<float> told)
        {
            this.told=told; var d=new System.Random(seed); clods=new (Vector2,float,Color)[150]; gone=new bool[clods.Length]; float R()=>(float)d.NextDouble();
            for(int i=0;i<clods.Length;i++) { float a=i*2.39996f, k=Mathf.Sqrt((i+.5f)/clods.Length)*.47f, t=R()*.12f; clods[i]=(new Vector2(.5f+Mathf.Cos(a)*k,.5f+Mathf.Sin(a)*k),.052f+R()*.022f,new Color(.33f+t,.22f+t*.8f,.13f+t*.6f)); }
            style.position=Position.Absolute; style.left=0; style.top=0; style.right=0; style.bottom=0; generateVisualContent+=c=> { var p=c.painter2D; float s=contentRect.width; for(int i=0;i<clods.Length;i++) { if(gone[i]) continue; p.fillColor=clods[i].tone; p.BeginPath(); p.Arc(clods[i].at*s,clods[i].r*s,0,360); p.Fill(); } };
            RegisterCallback<PointerMoveEvent>(e=>Rub(e.localPosition)); RegisterCallback<PointerDownEvent>(e=>Rub(e.localPosition));
        }
        void Rub(Vector2 at) { float s=contentRect.width; bool any=false; for(int i=0;i<clods.Length;i++) if(!gone[i] && (clods[i].at*s-at).sqrMagnitude<s*s*.011f) gone[i]=any=true; if(any) { MarkDirtyRepaint(); told(Clean); } }
        public void Wipe() { for(int i=0;i<gone.Length;i++) gone[i]=true; MarkDirtyRepaint(); told(1); }
    }

    // The notebook of a case: one leaf for what is to be done now.
    public sealed partial class GameHud
    {
        VisualElement caseBox; int caseSign, casePick=-1; Side caseShelf; bool caseGifts; readonly int[] caseWay=new int[3], caseTurn=new int[9]; int caseFor=-1; float caseSure=-10; int caseEnd=-1;
        CaseData Case60=>host.Hero.Stable.cases;
        static Texture2D Drawing60(string id)=>Resources.Load<Texture2D>("Finds/Icons/"+id);
        int CaseSign60() { var d=Case60; return HashCode.Combine(d.active,d.step,d.heard,d.hints*2+(d.shown?1:0),d.dug,d.marks.Length,d.done.Length,HashCode.Combine(host.Gifts60.Length,Dye61.Has(DyeBook61.Clear))); }
        static VisualElement Picture60(VisualElement into,string id,float size) { var v=into.Icon(Drawing60(id),""); v.style.width=size; v.style.height=size; v.style.flexShrink=0; return v; }
        static Label Say60(VisualElement into,string text,string cls="note dark") { var l=into.Text(text,cls); l.style.whiteSpace=WhiteSpace.Normal; return l; }

        string CaseHint60(CaseMark m)
        {
            if(m.thing) return "Підняти знайдену річ"; if(m.mark<0) return Case60.step==5 && host.CaseNow?.side==m.side?"Полиця знахідок: віддати річ громаді":"Полиця знахідок"; var d=Case60;
            return m.mark<d.kinds.Length?d.kinds[m.mark]==8?"Червона шматка: знак на дорозі":(d.dug&1<<m.mark)!=0?$"{CaseBook60.marks[d.kinds[m.mark]]}: тут уже порожньо":$"{CaseBook60.marks[d.kinds[m.mark]]}: копати тут":"";
        }
        void OpenMark60(CaseMark m)
        {
            if(m.thing) { bool ok=host.CaseAct(HamletServer.CaseBegin,HamletServer.NextCase(Case60,m.side)); Sound(ok?kit.sounds.done:kit.sounds.error); if(ok) OpenCase(); return; }
            if(m.mark<0) { caseShelf=m.side; OpenCase(Case60.step!=5 || host.CaseNow.side!=m.side); return; }
            if(Case60.kinds[m.mark]==8) { host.Report("Знак показує далі"); Sound(kit.sounds.click); return; }
            bool found=host.CaseAct(HamletServer.CaseDig,m.mark); Sound(found?kit.sounds.done:kit.sounds.click); if(found) OpenCase();
        }
        public void OpenCase(bool gifts=false)
        {
            Show(Panel.None); CloseCase(); caseGifts=gifts; caseSign=0; caseBox=chrome.Box("section door56 desk56 case60"); caseBox.name="case60"; caseBox.style.position=Position.Absolute; caseBox.style.left=new Length(50,LengthUnit.Percent); caseBox.style.top=new Length(46,LengthUnit.Percent); caseBox.style.maxWidth=780; DrawCase(); Sound(kit.sounds.open);
        }
        void CloseCase() { caseBox?.RemoveFromHierarchy(); caseBox=null; }
        void WatchCase()
        {
            if(caseBox==null) return; if(Shown!=Panel.None || host.Helpless) { CloseCase(); return; }
            if(caseGifts && (host.StandOf(caseShelf) is not {} s || Vector3.Distance(s.transform.position,host.player.transform.position)>6)) { CloseCase(); return; }
            if(CaseSign60()!=caseSign) DrawCase();
        }
        void CaseButton(VisualElement into,string text,int op,int n,bool strong=false,Action after=null) => Push(into,"action"+(strong?" strong":""),()=>{ bool ok=host.CaseAct(op,n); Sound(ok?kit.sounds.done:kit.sounds.error); if(ok) after?.Invoke(); },text);
        void CaseWay(VisualElement into,Vector3? at,string name,string text="Показати дорогу") { if(at is {} spot) Push(into,"action",()=>{ GoTo(spot,name); CloseCase(); Show(Panel.None); },text); }

        void DrawCase()
        {
            var d=Case60; caseSign=CaseSign60(); caseBox.Clear(); if(caseGifts) { DrawShelf(); return; }
            if(d.active<0) { LastWord(); return; }
            var r=host.CaseNow; if(caseFor!=d.seed) { caseFor=d.seed; casePick=-1; caseEnd=-1; for(int i=0;i<3;i++) caseWay[i]=-1; Array.Clear(caseTurn,0,9); }
            caseBox.Text(r.title,"subtitle");
            switch(d.step) { case 1: DrawWitnesses(r,d); break; case 2: if(r.kind==0) DrawBook(r,d); else if(r.kind==1) DrawTraces(r,d); else DrawTorn(r,d); break; case 3: DrawField(r,d); break; case 4: DrawCleaning(r,d); break; default: DrawChoice(r,d); break; }
            var foot=Wrapped(caseBox); DrawClear(r,d,foot); if(d.step<4) { Push(foot,"action",()=>{ if(Time.unscaledTime-caseSure>4) { caseSure=Time.unscaledTime; host.Report("Почнете її спочатку. Натисніть ще раз, щоб відкласти"); return; } host.CaseAct(HamletServer.CaseLeave); caseSure=-10; CloseCase(); },"Відкласти справу"); } Push(foot,"action",CloseCase,"Закрити");
        }
        void LastWord()
        {
            var last=Case60.done.LastOrDefault(); if(last==null) { CloseCase(); return; } var r=CaseBook60.all[last.no]; caseBox.Text("Справу закрито","subtitle"); var row=caseBox.Box("row",true); Picture60(row,r.thing,96); var say=row.Box("grow",true); say.style.marginLeft=12; say.Text(r.find,"name"); Say60(say,"«"+r.script+"»"); Say60(say,Ending60(r,last.end),"note");
            int next=HamletServer.NextCase(Case60,r.side); if(next>=0) Say60(caseBox,"Коло полиці вже лежить інша річ. Захочете, підніміть її.","note dark"); else Say60(caseBox,"У цьому краї всі речі заговорили. В інших краях є свої полиці.","note dark"); Push(caseBox,"action strong",CloseCase,"Добре");
        }
        static string Ending60(CaseRule r,int end)=>end switch { 0=>"Літопис: "+r.sign, 1=>"Літопис: "+r.home, _=>"Літопис: річ зберігає той, хто знає її історію." };
        static string Word60(CaseRule r,int end)=>end switch { 0=>r.proud, 1=>r.thanks, _=>r.kept };

        // ------------------------------------------------------------ 1. who says what
        void DrawWitnesses(CaseRule r,CaseData d)
        {
            var head=caseBox.Box("row",true); Picture60(head,r.thing,84); var start=Say60(head,r.start); start.style.flexGrow=1; start.style.flexShrink=1; start.style.marginLeft=12;
            for(int k=0;k<3;k++) { int i=k; if(k==2 && (d.heard&3)!=3) { Say60(caseBox,"Третій свідок знайдеться, коли вислухаєте двох перших.","note"); continue; } WitnessRow(caseBox,r,d,i); }
            if((d.heard&3)==3) Say60(caseBox,"Двоє кажуть різне. Може, кожен знає тільки частину.","note dark");
        }
        void WitnessRow(VisualElement into,CaseRule r,CaseData d,int i)
        {
            var c=into.Box("need",true); c.style.flexShrink=0; c.style.marginTop=8; var n=host.NeighbourNamed(r.who[i]); bool heard=(d.heard&1<<i)!=0; c.Text(n?$"{n.called}, {n.craft}":r.who[i],"name");
            if(heard) { Say60(c,"«"+r.says[i]+"»"); return; } bool there=n && n.isActiveAndEnabled && !n.Asleep; if(!there) Say60(c,"Зараз відпочиває. Можна розбудити або прочитати його слова коло полиці знахідок.","note");
            var acts=Wrapped(c); CaseButton(acts,"Розпитати",HamletServer.CaseHear,i,true); CaseWay(acts,there?n.transform.position:host.StandOf(r.side)?host.Before60(r.side):null,there?r.who[i]:"Полиця знахідок");
        }
        void DrawCaseTalk(VisualElement into,Neighbour n)
        {
            var d=Case60; if(host.CaseNow is {} r && Array.IndexOf(r.who,n.called) is var i && i>=0 && (d.step==1 && (i<2 || (d.heard&3)==3) || d.step==5 && i==r.heir))
            {
                var card=into.Box("section",true); card.style.flexShrink=0; card.Text("Справа: "+r.title,"subtitle");
                if(d.step==5) { Say60(card,"«"+r.script+"». Розкажіть, що знайшли."); CaseButton(Wrapped(card),$"Віддати річ: {n.called}, +{HamletServer.CasePay} монет",HamletServer.CaseFinish,1,true,()=>OpenCase()); }
                else if((d.heard&1<<i)!=0) Say60(card,"«"+r.says[i]+"»"); else CaseButton(Wrapped(card),"Розпитати",HamletServer.CaseHear,i,true);
            }
            // He remembers how it ended, and speaks of the last thing first.
            foreach(var e in d.done.Reverse()) { var old=CaseBook60.all[e.no]; if(old.who[old.heir]!=n.called) continue; var card=into.Box("section",true); card.style.flexShrink=0; Say60(card,"«"+Word60(old,e.end)+"»"); break; }
        }

        // ------------------------------------------------------------ 2. the puzzles
        void HintRow(CaseData d,params string[] hints)
        {
            for(int i=0;i<Mathf.Min(d.hints,hints.Length);i++) Say60(caseBox,hints[i],"note dark"); if(d.hints<hints.Length) CaseButton(Wrapped(caseBox),d.hints==0?"Підказка":"Ще підказка",HamletServer.CaseHint,0);
        }
        void DrawBook(CaseRule r,CaseData d)
        {
            var (book,right)=HamletServer.SealsOf(d.seed); Say60(caseBox,"Зліва знак на вашій застібці, трохи стертий. Справа відбитки з книги. Котрий той самий?");
            var row=caseBox.Box("row",true); row.style.marginTop=8; row.style.justifyContent=Justify.Center; var own=row.Box("",true); own.style.alignItems=Align.Center; own.style.marginRight=26; own.Add(new SealGlyph(book[right],true,128)); own.Text("Застібка","note");
            for(int k=0;k<4;k++) { int i=k; var b=Push(row,"chip seal"+k,()=>{ bool ok=host.CaseAct(HamletServer.CaseSolve,i); Sound(ok?kit.sounds.done:kit.sounds.error); }); b.style.height=128; b.style.width=116; b.style.paddingLeft=b.style.paddingRight=6; b.style.borderTopLeftRadius=b.style.borderTopRightRadius=b.style.borderBottomLeftRadius=b.style.borderBottomRightRadius=10; b.style.alignItems=Align.Center; b.style.justifyContent=Justify.Center; b.Add(new SealGlyph(book[i],false,100)); if(d.hints>=3 && i==right) b.style.backgroundColor=new Color(.3f,.6f,.35f,.4f); }
            HintRow(d,"Дивіться на обвід: коло, щит чи ромб.","Тепер порахуйте крапки внизу й погляньте на малюнок посередині.","Потрібний відбиток підсвічено зеленим.");
        }
        void DrawTraces(CaseRule r,CaseData d)
        {
            var order=HamletServer.TracesOf(d.seed); Say60(caseBox,"Кожен сказав частину правди. Чиї слова підтверджує кожна прикмета?");
            for(int i=0;i<3;i++) Say60(caseBox,$"{r.who[i]}: «{r.says[i]}»","note");
            for(int k=0;k<3;k++)
            {
                int i=k, t=order[k]; var row=caseBox.Box("row need",true); row.style.marginTop=6; row.style.alignItems=Align.Center; row.Icon(r.signs[t].StartsWith("a_")?kit.Of(r.signs[t]):kit.Of(Enum.Parse<Item>(r.signs[t])),"recipe-icon"); var what=Say60(row,r.traces[t],"name"); what.style.flexGrow=1; what.style.flexShrink=1; what.style.width=230;
                for(int w=0;w<3;w++) { int at=w; Push(row,"chip small"+(caseWay[i]==w?" on":""),()=>{ caseWay[i]=at; DrawCase(); },r.who[w]); }
            }
            bool full=caseWay.All(x=>x>=0); var go=Push(Wrapped(caseBox),"action strong",()=>{ bool ok=host.CaseAct(HamletServer.CaseSolve,caseWay[0]+3*caseWay[1]+9*caseWay[2]); Sound(ok?kit.sounds.done:kit.sounds.error); },"Зіставити"); go.SetEnabled(full);
            string One(int k)=>$"«{r.traces[order[k]]}»: про це говорить {r.who[order[k]]}."; HintRow(d,One(0),One(1),One(2));
        }
        void DrawTorn(CaseRule r,CaseData d)
        {
            var torn=HamletServer.TornOf(d.seed); const float cell=112; Say60(caseBox,"Клацайте клапті, щоб повернути їх. Річка тече зліва направо, дорога йде згори вниз."); int aim=HamletServer.AimOf(r,d.seed);
            var frame=caseBox.Box("",true); frame.style.width=frame.style.height=cell*3; frame.style.alignSelf=Align.Center; frame.style.marginTop=frame.style.marginBottom=8; frame.pickingMode=PickingMode.Position;
            for(int k=0;k<9;k++)
            {
                int i=k; var t=new VisualElement{name="torn"+i}; t.style.position=Position.Absolute; t.style.left=i%3*cell; t.style.top=i/3*cell; t.style.width=t.style.height=cell-2; t.style.overflow=Overflow.Hidden; var map=new TornMap(d.seed,aim-3,cell*3); map.style.left=-i%3*cell; map.style.top=-(i/3)*cell; t.Add(map); frame.Add(t);
                // The size of the window follows the size of the piece, so a piece turns about its own middle.
                void Lie() { t.style.rotate=new Rotate((torn[i]+caseTurn[i])*90); bool wrong=(torn[i]+caseTurn[i])%4!=0; t.style.opacity=d.hints>=2 && wrong?.62f:1; } Lie();
                t.RegisterCallback<PointerDownEvent>(e=>{ caseTurn[i]++; Lie(); Sound(kit.sounds.click); e.StopPropagation(); if(Enumerable.Range(0,9).All(x=>(torn[x]+caseTurn[x])%4==0)) { int n=0; for(int x=8;x>=0;x--) n=n*4+caseTurn[x]%4; bool ok=host.CaseAct(HamletServer.CaseSolve,n); Sound(ok?kit.sounds.done:kit.sounds.error); } });
            }
            HintRow(d,"Почніть із середнього клаптя: там дорога перетинає річку.","Бліді клапті ще лежать неправильно.");
        }

        // ------------------------------------------------------------ 3. on the spot
        void DrawField(CaseRule r,CaseData d)
        {
            int aim=HamletServer.AimOf(r,d.seed); bool trail=r.kind==1 && d.marks.Length<4; var row=caseBox.Box("row",true); if(!trail) Picture60(row,CaseBook60.looks[aim],150); else { var rag=row.Box("",true); rag.style.width=rag.style.height=20; rag.style.marginTop=6; rag.style.backgroundColor=new Color(.72f,.16f,.17f); }
            var say=row.Box("grow",true); say.style.marginLeft=14; say.style.flexShrink=1; say.Text(r.place,"name");
            Say60(say,trail?$"Від місця до місця хтось лишив червоні шматки на палицях. Знайдено {Mathf.Max(0,d.marks.Length-1)} з 3. Ідіть від однієї до другої.":r.kind==1?"Червоні шматки привели сюди. Копайте коло цієї прикмети.":r.kind==0?"Такий малюнок стоїть поруч із відбитком. Знайдіть це місце й копайте коло нього.":$"На карті коло дороги намальовано каменів: {aim-3}. Знайдіть таку саму купу й копайте.");
            Say60(say,"Кайла не треба, земля м’яка. Помилитеся, копайте в іншому місці.","note"); CaseWay(Wrapped(caseBox),host.CaseSpot(out _),r.place); if(r.kind!=1) HintRow(d,CaseBook60.marks[aim]+", десь за тридцять кроків від середини місця.","Дорогу показано просто до прикмети.");
        }
        // ------------------------------------------------------------ 4. the earth off
        void DrawCleaning(CaseRule r,CaseData d)
        {
            Say60(caseBox,"Водіть по знахідці, щоб зняти землю."); var plate=caseBox.Box("",true); plate.style.width=plate.style.height=330; plate.style.alignSelf=Align.Center; plate.style.marginTop=8; plate.pickingMode=PickingMode.Position; Picture60(plate,r.thing,330);
            var bar=caseBox.Bar("gold"); float began=Time.unscaledTime; bool sent=false; Crust crust=null;
            void Send() { if(sent) return; sent=true; bool ok=host.CaseAct(HamletServer.CaseClean); Sound(ok?kit.sounds.done:kit.sounds.click); if(!ok) sent=false; }
            crust=new Crust(d.seed,k=>{ bar.Fill(k); if(k>=.93f) { float wait=1.7f-(Time.unscaledTime-began); if(wait<=0) Send(); else if(crust!=null) crust.schedule.Execute(Send).StartingIn((long)(wait*1000)); } }); plate.Add(crust); bar.Fill(0);
            var easy=Push(Wrapped(caseBox),"action",()=>crust.Wipe(),"Протерти ганчіркою"); easy.name="wipe";
        }
        // ------------------------------------------------------------ 5. three ways to end it
        void DrawChoice(CaseRule r,CaseData d)
        {
            var row=caseBox.Box("row",true); Picture60(row,r.thing,110); var say=row.Box("grow",true); say.style.marginLeft=12; say.style.flexShrink=1; say.Text(r.find,"name"); Say60(say,"«"+r.script+"»"); Say60(say,"Річ одна, і рішення одне. Що далі?","note");
            string heir=r.who[r.heir];
            void Way(int end,string name,string what,Vector3? at,string where)
            {
                var c=caseBox.Box("need",true); c.style.marginTop=8; c.style.flexShrink=0; c.Text(name,"name"); Say60(c,what); var acts=Wrapped(c);
                Push(acts,"action strong",()=>{ if(caseEnd!=end) { caseEnd=end; DrawCase(); return; } bool ok=host.CaseAct(HamletServer.CaseFinish,end); if(!ok) caseEnd=-1; Sound(ok?kit.sounds.coins:kit.sounds.error); },caseEnd==end?"Так, це моє рішення":"Обрати"); if(at!=null) CaseWay(acts,at,where);
            }
            Way(0,"Віддати громаді","Стане на полицю з вашим ім’ям, її побачать усі. Репутація +2.",host.StandOf(r.side)?host.Before60(r.side):null,"Полиця знахідок");
            Way(1,$"Повернути: {heir}",$"{heir} пам’ятатиме це. Приязнь +8, {HamletServer.CasePay} монет на дорогу.",host.HeirSpot(r),heir);
            Way(2,"Лишити собі","Стоятиме у вас удома на столі. Продати чи передати її не можна.",null,"");
        }

        // ------------------------------------------------------------ the shelf of the country
        void DrawShelf()
        {
            caseBox.Text("Полиця знахідок","subtitle"); var all=host.Gifts60.Where(g=>CaseBook60.all[g.no].side==caseShelf).Reverse().ToArray(); if(all.Length==0) Say60(caseBox,"Поки порожньо. Тут стоятимуть речі, які люди повернули краєві.");
            var list=caseBox.Add(new ScrollView(ScrollViewMode.Vertical){horizontalScrollerVisibility=ScrollerVisibility.Hidden},"scroll"); list.style.maxHeight=380;
            foreach(var g in all.Take(12)) { var r=CaseBook60.all[g.no]; var row=list.Box("row need",true); row.style.marginTop=8; row.style.flexShrink=0; Picture60(row,r.thing,76); var say=row.Box("grow",true); say.style.marginLeft=12; say.style.flexShrink=1; say.Text(r.find,"name"); Say60(say,r.sign); Say60(say,"Дарунок громаді: "+g.name,"note"); }
            var d=Case60; if(d.active<0 && HamletServer.NextCase(d,caseShelf) is var n && n>=0) CaseButton(Wrapped(caseBox),"Оглянути річ без імені",HamletServer.CaseBegin,n,true,()=>OpenCase()); else if(d.step==1 && host.CaseNow.side==caseShelf) Push(Wrapped(caseBox),"action strong",()=>OpenCase(),"Моя справа"); Push(caseBox,"action",CloseCase,"Закрити");
        }

        // ------------------------------------------------------------ in the list of errands
        void DrawCases(VisualElement into)
        {
            if(!host.Market56) return; var d=Case60; var card=into.Box("section",true); card.Text("Річ трьох власників","subtitle");
            if(host.CaseNow is {} r)
            {
                var row=card.Box("row",true); Picture60(row,r.thing,64); var say=row.Box("grow",true); say.style.marginLeft=12; say.style.flexShrink=1; say.Text(r.title,"name"); Say60(say,d.step switch { 1=>$"Вислухано свідків: {(d.heard&1)+(d.heard>>1&1)+(d.heard>>2&1)} з 3", 2=>"Зіставте почуте", 3=>"Шукайте: "+r.place, 4=>"Очистьте знахідку", _=>"Вирішіть, кому вона належить" });
                var acts=Wrapped(card); Push(acts,"action strong",()=>OpenCase(),"Відкрити записник"); CaseWay(acts,host.CaseSpot(out var name),name);
            }
            else
            {
                Say60(card,"Коло полиці знахідок у кожній столиці лежить річ, про яку троє людей кажуть різне. Кінь, кайло й гроші не потрібні."); var side=host.MySide; if(HamletServer.NextCase(d,side)<0) side=Enum.GetValues(typeof(Side)).Cast<Side>().FirstOrDefault(s=>HamletServer.NextCase(d,s)>=0);
                if(HamletServer.NextCase(d,side)>=0 && host.StandOf(side)) CaseWay(Wrapped(card),host.Before60(side),"Полиця знахідок"); else Say60(card,"Ви розгадали всі п’ятнадцять.","note");
            }
            if(d.done.Length==0) return; card.Text($"Мій літопис: {d.done.Length} з {CaseBook60.all.Length}","name");
            foreach(var e in d.done.Reverse().Take(casesWhole?99:2)) { var old=CaseBook60.all[e.no]; var row=card.Box("row",true); row.style.marginTop=8; Picture60(row,old.thing,64); var say=row.Box("grow",true); say.style.marginLeft=12; say.style.flexShrink=1; say.Text(old.title,"name"); Say60(say,"«"+old.script+"»"); Say60(say,Ending60(old,e.end),"note"); if(e.shown) Say60(say,$"Прихований напис: «{DyeBook61.hidden[e.no]}»","note"); }
            if(d.done.Length>2) Push(Wrapped(card),"action",()=>{ casesWhole=!casesWhole; drawn=0; },casesWhole?"Згорнути":"Увесь літопис");
        }
        bool casesWhole;
    }
}
