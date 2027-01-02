using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    // The rim of the kettle: a needle that runs to and fro, and the green part where it is time to stir.
    sealed class KettleGauge : VisualElement
    {
        public float needle, green; public bool calm; public Color brew;
        public KettleGauge() { style.width=420; style.height=190; style.alignSelf=Align.Center; pickingMode=PickingMode.Position; generateVisualContent+=Draw; }
        void Draw(MeshGenerationContext c)
        {
            var p=c.painter2D; float w=contentRect.width, h=contentRect.height; var o=new Vector2(w/2,h*.93f); float r=h*.80f; float A(float k)=>180+180*k; Vector2 At(float k,float far) { float a=A(k)*Mathf.Deg2Rad; return o+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*far; }
            p.fillColor=brew; p.BeginPath(); p.Arc(o,r*.66f,180,360); p.ClosePath(); p.Fill(); p.fillColor=new Color(1,1,1,.16f); for(int i=0;i<5;i++) { float t=(Time.unscaledTime*(.35f+i*.07f)+i*.21f)%1; p.BeginPath(); p.Arc(o+new Vector2((i-2)*r*.22f,-r*(.08f+.4f*t)),r*.035f*(1+t),0,360); p.Fill(); }
            p.lineCap=LineCap.Butt; p.lineWidth=r*.16f; p.strokeColor=new Color(.55f,.36f,.22f,.35f); p.BeginPath(); p.Arc(o,r*.86f,180,360); p.Stroke(); if(calm) return;
            p.strokeColor=new Color(.25f,.62f,.42f); p.BeginPath(); p.Arc(o,r*.86f,A(green-DyeBook61.Window/2),A(green+DyeBook61.Window/2)); p.Stroke();
            p.lineCap=LineCap.Round; p.lineWidth=r*.05f; p.strokeColor=new Color(.24f,.15f,.10f); p.BeginPath(); p.MoveTo(At(needle,r*.5f)); p.LineTo(At(needle,r*1.0f)); p.Stroke();
        }
    }

    public sealed partial class GameHud
    {
        VisualElement dyeBox; int dyeSign, dyeTab; readonly List<int> dyeJars=new(); int dyeEdge, dyePic, dyeDots=1; bool dyeMarking; int askShade=0, askDays=1, askPrice=25; bool askCrest, askGold;
        // The stirring: how many times, how many of them well, and when it began.
        int stirred, stirredWell; float stirBegan=-1; bool stirCalm, stirSent; KettleGauge gauge;
        DyeData Dye61=>host.Hero.Stable.dyes;
        static Texture2D DyeArt(string id)=>Resources.Load<Texture2D>("Dyes/Icons/"+id);
        static VisualElement DyePicture(VisualElement into,string id,float size) { var v=into.Icon(DyeArt(id),""); v.style.width=size; v.style.height=size; v.style.flexShrink=0; return v; }
        static readonly string[] dyePictures={"Sign_Red","Sign_Amber","Sign_Blue","Sign_Gold","Crest_Star","Clear"};
        static HamletServer.Mark60 MarkOf61(int code) { int m=Mathf.Max(0,code-1); return new HamletServer.Mark60(m%3,m/3%5,12,1+m/15); }
        int DyeTotal(int j)=>Dye61.kit[j]+host.Bag[DyeBook61.stuffs[j]];
        int DyeSign61()
        {
            var d=Dye61; var h=new HashCode(); h.Add(d.step); h.Add(d.seen); h.Add(d.mark); h.Add(d.made); h.Add(d.brew); h.Add(d.starts); h.Add(d.served); h.Add(d.yard); h.Add(d.shade); h.Add(d.crest); h.Add(d.gold); foreach(var p in d.pots) h.Add(p.no*8+p.left); for(int i=0;i<8;i++) h.Add(DyeTotal(i));
            if(dyeTab==1) foreach(var o in host.Orders61) { h.Add(o.id); h.Add(o.takerName); } h.Add(host.Day61); return h.ToHashCode();
        }
        DyeTable TableNear61()=>host.Tables61.OrderBy(t=>Vector3.Distance(t.transform.position,host.player.transform.position)).FirstOrDefault();

        public void OpenDyes()
        {
            Show(Panel.None); CloseDyes(); if(Dye61.step==0) { bool ok=host.DyeAct(HamletServer.DyeBegin); Sound(ok?kit.sounds.done:kit.sounds.error); } dyeTab=0; dyeJars.Clear(); stirBegan=-1; dyeMarking=false;
            dyeBox=chrome.Box("section door56 desk56 case60"); dyeBox.name="dyes61"; dyeBox.style.position=Position.Absolute; dyeBox.style.left=new Length(50,LengthUnit.Percent); dyeBox.style.top=new Length(47,LengthUnit.Percent); dyeBox.style.maxWidth=960; dyeBox.style.minWidth=640; DrawDyes61(); Sound(kit.sounds.open);
        }
        void CloseDyes() { dyeBox?.RemoveFromHierarchy(); dyeBox=null; gauge=null; }
        void WatchDyes()
        {
            if(dyeBox==null) return; if(Shown!=Panel.None || host.Helpless || TableNear61() is not {} t || Vector3.Distance(t.transform.position,host.player.transform.position)>6) { CloseDyes(); return; }
            if(DyeSign61()!=dyeSign) { DrawDyes61(); return; } if(Dye61.brew>=0 && dyeTab==0) RunKettle();
        }
        void DyeButton(VisualElement into,string text,int op,int n=0,bool strong=false,bool on=true,Action after=null) { var b=Push(into,"action"+(strong?" strong":""),()=>{ bool ok=host.DyeAct(op,n); Sound(ok?kit.sounds.done:kit.sounds.error); if(ok) after?.Invoke(); },text); b.SetEnabled(on); }

        void DrawDyes61()
        {
            dyeSign=DyeSign61(); dyeBox.Clear(); gauge=null; var d=Dye61; var side=TableNear61().side; var head=dyeBox.Box("row",true); head.style.alignItems=Align.Center; head.Text("Стіл барвника","subtitle");
            if(d.step==4) { var tabs=Wrapped(dyeBox); string[] names={"Казан","Замовлення","Моя полиця"}; for(int i=0;i<3;i++) { int k=i; Push(tabs,"chip"+(dyeTab==k?" on":""),()=>{ dyeTab=k; DrawDyes61(); },names[k]); } } else dyeTab=0;
            if(dyeTab==1) DrawDyeOrders(d,side); else if(dyeTab==2) DrawDyeShelf(d,side); else if(d.brew>=0) DrawKettle(d); else if(d.step==2 || dyeMarking) DrawMarking(d); else if(d.step==3) DrawFirstSign(d,side); else DrawJars(d,side);
            Push(Wrapped(dyeBox),"action",CloseDyes,"Закрити");
        }
        // ------------------------------------------------------------ 1. jars, a guess, the kettle
        void DrawJars(DyeData d,Side side)
        {
            if(d.step==1) { int want=HamletServer.Want61(d); var task=dyeBox.Box("row need",true); task.style.alignItems=Align.Center; DyePicture(task,dyePictures[want],72); var say=task.Box("grow",true); say.style.marginLeft=12; say.style.flexShrink=1; say.Text($"{HamletServer.Client61((Side)d.home)}: вивіска має бути така, і щоб дощ її не змив","name"); Say60(say,"Огляньте баночки, складіть три разом і зваріть. Матеріали дають, зіпсувати нічого не можна.","note"); }
            var shelf=Wrapped(dyeBox); shelf.style.justifyContent=Justify.Center;
            for(int k=0;k<8;k++)
            {
                int j=k; bool seen=(d.seen&1<<j)!=0; int left=DyeTotal(j)-dyeJars.Count(x=>x==j); var b=Push(shelf,"chip jar"+j,()=>{ if(!seen) { Sound(host.DyeAct(HamletServer.DyeLook,j)?kit.sounds.item:kit.sounds.error); return; } if(dyeJars.Count>=3 || left<=0) { Sound(kit.sounds.error); return; } dyeJars.Add(j); Sound(kit.sounds.item); DrawDyes61(); });
                b.style.width=214; b.style.height=92; b.style.paddingLeft=b.style.paddingRight=8; b.style.flexDirection=FlexDirection.Row; b.style.alignItems=Align.Center; b.style.borderTopLeftRadius=b.style.borderTopRightRadius=b.style.borderBottomLeftRadius=b.style.borderBottomRightRadius=10; b.Icon(kit.Of(DyeBook61.stuffs[j]),"recipe-icon"); var t=b.Box("grow",true); t.style.flexShrink=1; t.style.marginLeft=6; t.Text($"{Labels.Name(DyeBook61.stuffs[j])} ×{left}","name"); Say60(t,seen?DyeBook61.traits[j]:"Оглянути","note"); if(left<=0) b.style.opacity=.5f;
            }
            if(d.seen!=0) { int last=Enumerable.Range(0,8).Where(j=>(d.seen&1<<j)!=0).OrderBy(j=>dyeJars.Count>0 && dyeJars[^1]==j?1:0).Last(); Say60(dyeBox,$"{Labels.Name(DyeBook61.stuffs[last])}: {DyeBook61.looks[last]}.","note"); }
            var mix=dyeBox.Box("row need",true); mix.style.alignItems=Align.Center; mix.style.marginTop=8; for(int k=0;k<3;k++) { int i=k; var s=Push(mix,"chip",()=>{ if(i<dyeJars.Count) { dyeJars.RemoveAt(i); Sound(kit.sounds.click); DrawDyes61(); } }); s.style.width=s.style.height=64; s.style.alignItems=Align.Center; s.style.justifyContent=Justify.Center; if(i<dyeJars.Count) s.Icon(kit.Of(DyeBook61.stuffs[dyeJars[i]]),"recipe-icon"); else s.Text("+","name"); }
            int made=DyeBook61.Brew(dyeJars.ToArray()); var what=mix.Box("grow",true); what.style.marginLeft=14; what.style.flexShrink=1; if(made>=0) { what.Text($"Вийде: {DyeBook61.names[made]}, {DyeBook61.Portions} порції","name"); Say60(what,DyeBook61.uses[made]+".","note"); DyePicture(mix,dyePictures[made],72); } else Say60(what,DyeBook61.Why(dyeJars.ToArray())+".","name");
            var acts=Wrapped(dyeBox); int code=made<0?0:dyeJars[0]|dyeJars[1]<<3|dyeJars[2]<<6; DyeButton(acts,"Варити",HamletServer.DyeBrew,code,true,made>=0,()=>{ dyeJars.Clear(); stirBegan=-1; }); if(dyeJars.Count>0) Push(acts,"action",()=>{ dyeJars.Clear(); DrawDyes61(); },"Прибрати все");
            if(d.known!=0) { var old=Wrapped(dyeBox); for(int k=0;k<DyeBook61.Kinds;k++) { int kind=k; if((d.known&1<<k)==0) continue; var need=DyeBook61.Recipe(k); bool can=need.GroupBy(j=>j).All(g=>DyeTotal(g.Key)>=g.Count()); var b=Push(old,"chip small",()=>{ dyeJars.Clear(); dyeJars.AddRange(need); DrawDyes61(); },DyeBook61.names[k]); b.SetEnabled(can); } }
            if(d.step==4 && d.kit.Sum()==0) Say60(dyeBox,"Складники продає ринок і родить город.","note");
        }
        // ------------------------------------------------------------ 2. twelve seconds over the fire
        void DrawKettle(DyeData d)
        {
            if(stirBegan<0) { stirBegan=Time.unscaledTime; stirred=stirredWell=0; stirCalm=stirSent=false; } Say60(dyeBox,stirCalm?"Вариться на малому вогні. Вийде рівний колір.":"Помішайте тричі, коли стрілка на зеленому. Від цього залежить лише глибина кольору.","name");
            gauge=new KettleGauge{brew=d.brew<3?HamletServer.tints61[d.brew]:d.brew==DyeBook61.Gold?new Color(.88f,.68f,.24f):d.brew==DyeBook61.Ink?new Color(.17f,.15f,.13f):new Color(.66f,.78f,.74f),calm=stirCalm}; gauge.RegisterCallback<PointerDownEvent>(e=>{ Stir(); e.StopPropagation(); }); dyeBox.Add(gauge);
            var bar=dyeBox.Bar("gold"); bar.name="heat"; var acts=Wrapped(dyeBox); acts.style.justifyContent=Justify.Center; if(!stirCalm) { Push(acts,"action strong",Stir,$"Помішати ‹Пробіл›  {stirred} з 3"); Push(acts,"action",()=>{ stirCalm=true; DrawDyes61(); },"Варити спокійно"); }
        }
        void Stir()
        {
            if(stirCalm || stirred>=3 || gauge==null) return; float off=Mathf.Abs(DyeBook61.Needle(Time.unscaledTime-stirBegan)-DyeBook61.Green(Dye61.seed,stirred)); bool well=off<=DyeBook61.Window/2; stirred++; if(well) stirredWell++; Sound(well?kit.sounds.done:kit.sounds.click); DrawDyes61();
        }
        void RunKettle()
        {
            if(gauge==null) { DrawDyes61(); return; } float t=Time.unscaledTime-stirBegan; if(!stirCalm && stirred<3 && Keyboard.current?.spaceKey.wasPressedThisFrame==true) { Stir(); return; }
            gauge.needle=DyeBook61.Needle(t); gauge.green=DyeBook61.Green(Dye61.seed,Mathf.Min(stirred,2)); gauge.calm=stirCalm || stirred>=3; gauge.MarkDirtyRepaint(); dyeBox.Q("heat")?.Fill(t/10);
            if(stirSent && t>stirSentAt+2) stirSent=false; if(!stirSent && t>10 && (stirCalm || stirred>=3)) { stirSent=true; stirSentAt=t; bool ok=host.DyeAct(HamletServer.DyePour,stirCalm?1:stirredWell); Sound(ok?kit.sounds.done:kit.sounds.click); }
        }
        float stirSentAt;
        // ------------------------------------------------------------ 3. a mark of his own
        void DrawMarking(DyeData d)
        {
            Say60(dyeBox,"Оберіть своє клеймо. Воно стоятиме на кожній вивісці, яку ви пофарбуєте.","name"); int code=1+dyeEdge+3*dyePic+15*(dyeDots-1); var row=dyeBox.Box("row",true); row.style.alignItems=Align.Center; row.style.justifyContent=Justify.Center; row.Add(new SealGlyph(MarkOf61(code),false,150)); var c=row.Box("",true); c.style.marginLeft=24;
            Push(c,"action",()=>{ dyeEdge=(dyeEdge+1)%3; DrawDyes61(); },"Інший обвід"); Push(c,"action",()=>{ dyePic=(dyePic+1)%5; DrawDyes61(); },"Інший знак"); Push(c,"action",()=>{ dyeDots=dyeDots%3+1; DrawDyes61(); },"Інші крапки"); DyeButton(Wrapped(dyeBox),"Це моє клеймо",HamletServer.DyeMark,code,true,true,()=>dyeMarking=false);
        }
        void DrawFirstSign(DyeData d,Side side)
        {
            int want=HamletServer.Want61(d); var row=dyeBox.Box("row",true); row.style.alignItems=Align.Center; DyePicture(row,dyePictures[want],130); row.Add(new SealGlyph(MarkOf61(d.mark),false,84)); var say=row.Box("grow",true); say.style.marginLeft=12; say.style.flexShrink=1; var p=d.Of(want); say.Text(DyeBook61.names[want],"name"); Say60(say,p==null?"Цей барвник скінчився. Зваріть ще":$"Партія № {p.no}, колір {DyeBook61.grades[p.grade]}.");
            var acts=Wrapped(dyeBox); if(p!=null) DyeButton(acts,"Пофарбувати вивіску",HamletServer.DyePaint,want,true,true,CloseDyes); else Push(acts,"action strong",()=>{ foreach(int j in DyeBook61.Recipe(want)) dyeJars.Add(j); },"Варити");
        }
        // ------------------------------------------------------------ what stands on his shelf
        void DrawDyeShelf(DyeData d,Side side)
        {
            var top=dyeBox.Box("row",true); top.style.alignItems=Align.Center; top.Add(new SealGlyph(MarkOf61(d.mark),false,64)); var say=top.Box("grow",true); say.style.marginLeft=12; say.Text($"Партій зварено: {d.made}","name"); Say60(say,d.yard>=0?"Фарбуєте вивіску коло своїх воріт.":"Свого двору ще немає, тож фарбуєте вивіску коло столу. Її бачите лише ви.","note"); Push(top,"action",()=>{ dyeTab=0; dyeMarking=true; DrawDyes61(); },"Змінити клеймо");
            var own=d.yard>=0?host.SignAt(d.yard):null; int gold=d.yard>=0?own?.g ?? -1:d.gold; if(gold>host.Hour61) Say60(dyeBox,$"Позолота тьмянітиме ще {Mathf.CeilToInt((gold-host.Hour61)/24f)} дн. Потім зникне, а фарба й герб лишаться.","note");
            if(d.pots.Length==0) Say60(dyeBox,"Поки порожньо. Зваріть щось у казані."); var list=dyeBox.Add(new ScrollView(ScrollViewMode.Vertical){horizontalScrollerVisibility=ScrollerVisibility.Hidden},"scroll"); list.style.maxHeight=340;
            foreach(var p in d.pots) { var row=list.Box("row need",true); row.style.alignItems=Align.Center; row.style.marginTop=6; row.style.flexShrink=0; DyePicture(row,dyePictures[p.kind],56); var t=row.Box("grow",true); t.style.marginLeft=10; t.style.flexShrink=1; t.Text($"{DyeBook61.names[p.kind]}, {p.left} з {DyeBook61.Portions}","name"); Say60(t,$"Партія № {p.no}, колір {DyeBook61.grades[p.grade]}. {(p.kind==DyeBook61.Ink?"Герб цього тижня: "+DyeBook61.crests[host.Feast61]:DyeBook61.uses[p.kind])}.","note"); if(p.kind!=DyeBook61.Clear) DyeButton(row,"Нанести",HamletServer.DyePaint,p.kind); }
        }
        // ------------------------------------------------------------ the board of orders
        static string Work61(DyeOrder o)=>string.Join(", ",new[]{o.shade>=0?DyeBook61.names[o.shade].ToLower():null,o.crest?"герб свята":null,o.gold?"позолота на сім днів":null}.Where(x=>x!=null));
        void DrawDyeOrders(DyeData d,Side side)
        {
            dyeBox.Text("Місто замовляє сьогодні","name"); var city=HamletServer.City61(side,host.Day61,d); var row=Wrapped(dyeBox); for(int k=0;k<3;k++) { int i=k; DyeButton(row,$"{DyeBook61.names[city[k].kind]}: +{city[k].price}",HamletServer.DyeCity,i,false,d.Has(city[k].kind)); }
            Say60(dyeBox,d.starts<2?$"Перші два замовлення ваші за будь-яких обставин. Лишилося: {2-d.starts}.":$"Сьогодні виконано: {(d.day==host.Day61?d.served:0)} з {HamletServer.Quota61}. Міська скарбничка росте з кількістю людей, які справді грають.","note");
            dyeBox.Text("Замовлення людей","name"); var mine=Array.Find(host.Orders61,o=>host.Mine(o)); var list=dyeBox.Add(new ScrollView(ScrollViewMode.Vertical){horizontalScrollerVisibility=ScrollerVisibility.Hidden},"scroll"); list.style.maxHeight=210; if(host.Orders61.Length==0) Say60(list,"Поки ніхто не замовляв.");
            foreach(var o in host.Orders61.OrderByDescending(o=>host.Takes(o)).Take(30))
            {
                var c=list.Box("row need",true); c.style.marginTop=6; c.style.alignItems=Align.Center; c.style.flexShrink=0; if(o.shade>=0) DyePicture(c,dyePictures[o.shade],48); var t=c.Box("grow",true); t.style.marginLeft=10; t.style.flexShrink=1; var work=Work61(o); t.Text($"{char.ToUpper(work[0])+work[1..]}: {o.price} монет","name"); bool own=host.Mine(o), took=host.Takes(o); double hours=Math.Max(0,((took?o.due:o.until)-host.Seconds)/4320/60);
                Say60(t,$"{(own?"Ваша вивіска":o.name+", "+host.land.At(o.lot)?.name)}. Ще {Math.Ceiling(hours):0} год{(o.takerName!="" && !took?". Працює "+o.takerName:"")}.","note");
                if(took) { DyeButton(c,"Здати роботу",HamletServer.DyeHand,o.id,true); DyeButton(c,"Відмовитися",HamletServer.DyeDrop,o.id); } else if(own) DyeButton(c,"Забрати монети",HamletServer.DyeDrop,o.id,false,o.takerName==""); else if(o.takerName=="") DyeButton(c,"Узятися",HamletServer.DyeTake,o.id,true);
            }
            if(d.yard<0 || mine!=null) return; var form=dyeBox.Box("need",true); form.style.marginTop=8; form.Text("Замовити вивіску для свого двору","name"); var f1=Wrapped(form); for(int k=-1;k<3;k++) { int s=k; Push(f1,"chip small"+(askShade==s?" on":""),()=>{ askShade=s; DrawDyes61(); },s<0?"Колір лишити":DyeBook61.names[s]); } Push(f1,"chip small"+(askCrest?" on":""),()=>{ askCrest=!askCrest; DrawDyes61(); },"Герб: "+DyeBook61.crests[host.Feast61]); Push(f1,"chip small"+(askGold?" on":""),()=>{ askGold=!askGold; DrawDyes61(); },"Позолота, 7 днів");
            var f2=Wrapped(form); void Price(int by) { askPrice=Mathf.Clamp(askPrice+by,1,HamletServer.Dearest61); DrawDyes61(); } Push(f2,"chip small",()=>Price(-25),"−25"); Push(f2,"chip small",()=>Price(-5),"−5"); var sum=f2.Text($"{askPrice} монет","name"); sum.style.marginLeft=sum.style.marginRight=8; Push(f2,"chip small",()=>Price(5),"+5"); Push(f2,"chip small",()=>Price(25),"+25"); Push(f2,"chip small",()=>{ askDays=askDays%HamletServer.Days61+1; DrawDyes61(); },"Строк, днів: "+askDays);
            DyeButton(f2,"Замовити",HamletServer.DyeAsk,HamletServer.Ask61(askShade,askCrest,askGold,askDays,askPrice),true); if(askGold) Say60(form,"Позолота помітно тьмяніє щодня й за сім днів зникає. Фарба, герб і клеймо лишаються такими, як були.","note");
        }

        // ------------------------------------------------------------ in the list of errands, and what is written under a sign
        VisualElement signTag; int signShown;
        // Whoever stands by a painted sign sees whose work it is: the mark, the name, the batch.
        void SignTag()
        {
            DyeSign s=null; Vector3 at=default; float least=7; if(!Busy && host.Market56) foreach(var x in host.Signs61) if(host.SignPlace(x.l,out var p,out _) && Vector3.Distance(p,host.player.transform.position) is var d && d<least) { least=d; s=x; at=p; }
            if(s==null || !Project(at+Vector3.up*2.75f,out var on)) { signTag?.Show(false); return; } int key=HashCode.Combine(s.l,s.m,s.n,s.a,s.s);
            if(signTag==null || key!=signShown) { signTag?.RemoveFromHierarchy(); signShown=key; signTag=world.Box("tag tag-place",true); signTag.name="sign61"; signTag.style.flexDirection=FlexDirection.Row; signTag.style.alignItems=Align.Center; if(s.m>0) signTag.Add(new SealGlyph(MarkOf61(s.m),false,44)); var say=signTag.Text($"Майстер {s.a}, партія № {s.n}",""); say.style.marginLeft=6; }
            signTag.Show(true); signTag.style.left=on.x; signTag.style.top=on.y;
        }
        void DrawDyeCard(VisualElement into)
        {
            if(!host.Market56 || host.TableOf(host.MySide) is not {} table) return; var d=Dye61; var card=into.Box("section",true); card.Text("Барвник","subtitle"); var row=card.Box("row",true); DyePicture(row,"Table",72); var say=row.Box("grow",true); say.style.marginLeft=12; say.style.flexShrink=1;
            Say60(say,d.step switch { 0=>$"{HamletServer.Client61(table.side)} шукає майстра на вивіску. Навчать на місці, матеріали дадуть.", 1=>"Зваріть перший барвник", 2=>"Оберіть своє клеймо", 3=>"Пофарбуйте вивіску", _=>$"Партій зварено: {d.made}. Замовлень від людей: {host.Orders61.Count(o=>o.takerName=="" && !host.Mine(o))}" });
            if(Vector3.Distance(table.transform.position,host.player.transform.position)>HamletServer.table61) CaseWay(Wrapped(card),host.BeforeTable(table.side),"Стіл барвника"); else Push(Wrapped(card),"action strong",OpenDyes,"Відкрити");
        }
        void DrawClear(CaseRule r,CaseData d,VisualElement into)
        {
            if(d.step<2) return; if(d.shown) { Say60(caseBox,$"Прихований напис: «{DyeBook61.hidden[d.active]}»","name"); return; }
            void Ask(string text,int n)=>Push(into,"action",()=>{ bool ok=host.DyeAct(HamletServer.DyeShow,n); Sound(ok?kit.sounds.done:kit.sounds.error); },text);
            if(Dye61.Has(DyeBook61.Clear)) Ask("Проявити напис своїм проявником",0); else if(host.StandOf(r.side) is {} s && Vector3.Distance(s.transform.position,host.player.transform.position)<6) Ask($"Попросити проявити напис: {HamletServer.Show61} монети",1);
        }
    }
}
