using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    // The story of a newcomer on the screen: a card when somebody begins to speak, and the page with the seals.
    public sealed partial class GameHud
    {
        // Told over the whole picture, a page at a time, until the player himself turns it. Robots and tests are not told.
        static bool? stories;
        public static bool Stories { get=>stories ??= !Application.isBatchMode && Array.IndexOf(Environment.GetCommandLineArgs(),"-career")<0; set=>stories=value; }
        VisualElement scene, sceneFace, task; Label sceneHead, sceneWord, scenePage, taskHead, taskText, taskWay, taskDone, taskOwn; Button sceneNext;
        readonly VisualElement[] taskSeals=new VisualElement[6];
        readonly System.Collections.Generic.List<(string head,string word,string face)> pages=new();
        int pageNow, sealNow=-1, taleShown=-1, taskStep=-1; float taskGlow;
        public bool Telling=>scene!=null && pages.Count>0;
        void BuildTale()
        {
            scene=root.Box("layer",true); scene.pickingMode=PickingMode.Position; scene.style.justifyContent=Justify.SpaceBetween; scene.style.backgroundColor=new Color(.05f,.07f,.07f,.35f);
            var top=scene.Box("",true); top.style.height=Length.Percent(11); top.style.backgroundColor=new Color(.05f,.07f,.07f,.96f);
            var low=scene.Box("row",true); var st=low.style; st.backgroundColor=new Color(.05f,.07f,.07f,.94f); st.paddingLeft=st.paddingRight=Length.Percent(9); st.paddingTop=24; st.paddingBottom=26; st.alignItems=Align.Center; st.minHeight=Length.Percent(32);
            sceneFace=low.Icon(null,"portrait portrait-big"); sceneFace.style.width=sceneFace.style.height=112; sceneFace.style.borderTopLeftRadius=sceneFace.style.borderTopRightRadius=sceneFace.style.borderBottomLeftRadius=sceneFace.style.borderBottomRightRadius=56; sceneFace.style.marginRight=26;
            var words=low.Box("grow",true); words.style.flexShrink=1;
            sceneHead=words.Text("","title"); sceneHead.style.color=new Color(.96f,.77f,.38f);
            sceneWord=words.Text("","name light-ink"); sceneWord.style.whiteSpace=WhiteSpace.Normal; sceneWord.style.fontSize=21; sceneWord.style.marginTop=8;
            var acts=words.Box("row",true); acts.style.marginTop=16; acts.style.alignItems=Align.Center;
            sceneNext=Push(acts,"action strong",NextPage,"Далі"); Push(acts,"action",Hush,"Пропустити"); scenePage=acts.Text("","note light gap");
            scene.Show(false);

            task=chrome.Box("card",true); var t=task.style; t.position=Position.Absolute; t.left=22; t.width=Pointing.Touch?300:336; t.flexDirection=FlexDirection.Column; t.alignItems=Align.Stretch;
            taskHead=task.Text("","subtitle");
            var row=task.Box("row",true); row.style.marginTop=4; row.style.marginBottom=6;
            row.style.alignItems=Align.Center; for(int i=0;i<6;i++) taskSeals[i]=SealOf(row,i,40);
            taskDone=task.Text("","note");
            taskText=task.Text("","name dark"); taskText.style.whiteSpace=WhiteSpace.Normal; taskText.style.fontSize=19;
            var way=task.Box("row",true); way.style.marginTop=8; way.style.alignItems=Align.Center;
            Push(way,"chip small",()=>{ if(host.TaleNow is {} s && host.TaleSpot() is {} spot) { hushed.Remove("tale"+host.MyTale.step); GoTo(spot,HamletServer.taleParts[s.part].seal); } },"Показати дорогу"); taskWay=way.Text("","name gap");
            taskOwn=task.Text("","note dark"); taskOwn.style.marginTop=8; taskOwn.style.borderTopWidth=1; taskOwn.style.paddingTop=6; taskOwn.style.borderTopColor=new Color(.45f,.36f,.22f,.35f); taskOwn.style.whiteSpace=WhiteSpace.Normal;
            task.Show(false);
        }
        // ------------------------------------------------------------ the wax
        static readonly Texture2D[] wax=new Texture2D[6];
        static VisualElement SealOf(VisualElement into,int i,float size)
        {
            if(!wax[i]) wax[i]=Resources.Load<Texture2D>("Seals/Seal_"+i);
            var d=into.Box("",true); d.style.width=d.style.height=size; d.style.marginRight=size<50?6:0; d.style.flexShrink=0; d.style.backgroundImage=wax[i]; d.style.backgroundSize=new BackgroundSize(BackgroundSizeType.Contain); return d;
        }
        // Earned: red wax. Now earned: gold, not yet hard. Not earned: only the place for it.
        static void WaxOf(VisualElement d,int i,int now)
        {
            d.style.unityBackgroundImageTintColor=i<now?Color.white:i==now?new Color(1,.86f,.55f,.80f):new Color(.30f,.36f,.34f,.26f); d.style.scale=new Scale(Vector3.one*(i==now?1.08f:1));
        }
        // A new seal is pressed before the eyes of the player: it falls, shakes and lies on the paper for a moment.
        VisualElement stamp, stampWax; Label stampHead, stampWho; float stampAt=-99; int stampShown=-1;
        void Stamp(int i)
        {
            if(stamp==null)
            {
                stamp=root.Box("layer",true); stamp.pickingMode=PickingMode.Ignore; stamp.style.alignItems=Align.Center; stamp.style.justifyContent=Justify.Center;
                var paper=stamp.Box("",true); var p=paper.style; p.alignItems=Align.Center; p.backgroundColor=new Color(.96f,.91f,.78f,.97f); p.paddingLeft=p.paddingRight=46; p.paddingTop=20; p.paddingBottom=24; p.borderTopLeftRadius=p.borderTopRightRadius=p.borderBottomLeftRadius=p.borderBottomRightRadius=14; p.marginBottom=Length.Percent(12);
                p.borderLeftWidth=p.borderRightWidth=p.borderTopWidth=p.borderBottomWidth=3; p.borderLeftColor=p.borderRightColor=p.borderTopColor=p.borderBottomColor=new Color(.72f,.56f,.32f);
                stampHead=paper.Text("","title"); stampWho=paper.Text("","name dark"); stampWho.style.marginTop=4; stampWho.style.marginBottom=10; stampWax=SealOf(paper,i,176);
            }
            stampShown=i; stampAt=Time.unscaledTime; stampWax.style.backgroundImage=wax[i]?wax[i]:wax[i]=Resources.Load<Texture2D>("Seals/Seal_"+i); var part=host.TalePart(i,host.MySide); stampHead.Set(part.seal); stampWho.Set($"{part.who} поручається за вас  •  {i+1} з 6"); stamp.Show(true); Sound(kit.sounds.done);
        }
        public bool Stamping=>stamp!=null && Time.unscaledTime-stampAt<3.4f;
        void StampTick()
        {
            if(stamp==null || stampShown<0) return;
            float t=Time.unscaledTime-stampAt; if(t>3.4f) { stamp.Show(false); stampShown=-1; return; }
            float fall=Mathf.Clamp01((t-.35f)/.22f), size=Mathf.Lerp(2.6f,1,fall*fall); if(fall>=1) size+=.10f*Mathf.Exp(-(t-.57f)*9)*Mathf.Cos((t-.57f)*30);
            stampWax.style.scale=new Scale(Vector3.one*size); stampWax.style.opacity=Mathf.Clamp01((t-.30f)/.12f); stamp.style.opacity=Mathf.Clamp01(t/.25f)*Mathf.Clamp01((3.4f-t)/.5f); stamp.BringToFront();
        }
        void Tell(string head,string word,string face=null)=>pages.Add((head,word,face));
        void NextPage() { if(++pageNow>=pages.Count) Hush(); else Page(); }
        void Hush() { pages.Clear(); pageNow=0; scene.Show(false); chrome.Show(true); }
        void Page()
        {
            var p=pages[pageNow]; var art=p.face==null?null:kit.Of(p.face);
            sceneHead.Set(p.head); sceneWord.Set(p.word); scenePage.Set(pages.Count>1?$"{pageNow+1} з {pages.Count}":"");
            sceneFace.Show(art); if(art) sceneFace.style.backgroundImage=art; Tongue.Put(sceneNext,pageNow+1<pages.Count?"Далі":"До справи");
            chrome.Show(false); scene.Show(true); scene.BringToFront(); if(pageNow==0 && player) player.Roomy67();
        }
        bool TaleKeys(Keyboard k)
        {
            if(!Telling) return false;
            if(k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame) { Sound(kit.sounds.click); NextPage(); }
            else if(k.escapeKey.wasPressedThisFrame) Hush();
            return true;
        }
        string SpeakerFace(int part)=>part switch { 0=>"p_"+(host.Household.Length>0?host.Household[0]:host.family[0]).GetComponent<VillagerPose>().visual.outfit.name, 3=>"p_Mykyta", 4=>"p_Luka",
            1=>host.NeighbourNamed(host.NearestStation(host.player.transform.position)?.keeper) is {} y && y?"p_"+y.GetComponent<VillagerPose>().visual.outfit.name:null,
            2 or 6=>Array.Find(host.folk,n=>n && n.home==HamletServer.Ruler(host.MySide)) is {} r?"p_"+r.GetComponent<VillagerPose>().visual.outfit.name:null, _=>null };
        void Spoken() { int i=host.TaleNow.Value.part; var p=host.TalePart(i,host.MySide); Tell($"{p.who}  •  {p.seal}",p.word,SpeakerFace(i)); }
        void Prologue()
        {
            Tell("1648 рік",host.Market56?"Козаки повстали, і війна йде від Дніпра до Вісли. Одні збирають військо, інші рятують урожай. У вас є лише кімната в заїзді й батьків папір.":"Козаки повстали, і війна йде від Дніпра до Вісли. Одні збирають військо, інші рятують урожай. Ви просто хочете, щоб рідний двір устояв.");
            Spoken();
            Tell("Шість печаток","Дім, дорога, люди, торг, наука, шабля. За кожною стоїть людина, яка знала батька. Вона навчить вас свого діла, заплатить і поручиться за вас.");
            Tell("Далі вирішуєте ви","Господар, купець, вершник, воїн чи урядник. Можна розбагатіти, зібрати громаду, тримати землі й дійти до трону. Історія ще не написана. Її висновок залежить від тебе.");
        }
        void TaleHud()
        {
            if(scene==null) BuildTale();
            int part=host.TaleNow is {} s?s.part:-1; var t=host.MyTale; StampTick();
            if(part!=sealNow && (!host.Visiting || host.Settled)) { if(sealNow>=0 && part==sealNow+1 && !t.off) Stamp(sealNow); sealNow=part; }
            if(Stories && part>=0 && part!=taleShown && !Busy && !Telling && !Stamping && !host.Choosing && (!host.Visiting || host.Settled) && !host.Helpless && !(host.Abode>=0 && host.RaidOn(host.Abode)))
            {
                // Whoever comes back in the middle of a seal has heard these words.
                bool fresh=taleShown>=0 || t.step==0 || host.Steps[t.step-1].part!=part; taleShown=part;
                if(fresh) { if(t.step==0) Prologue(); else Spoken(); pageNow=0; Page(); }
            }
            bool on=part>=0 && !Busy && !Placing && !Telling && !host.Choosing && (!host.Visiting || host.Settled);
            task.Show(on); if(!on) return;
            task.style.top=float.IsNaN(people.layout.yMax) || people.layout.height<10?22:people.layout.yMax+2;
            int first=Array.FindIndex(host.Steps,x=>x.part==part), all=0; foreach(var x in host.Steps) if(x.part==part) all++;
            if(taskStep!=t.step) { if(taskStep>=0 && t.step>taskStep) { taskGlow=Time.unscaledTime+6; Sound(kit.sounds.done); } taskStep=t.step; }
            bool glow=Time.unscaledTime<taskGlow; taskDone.Show(glow); if(glow) taskDone.Set("✓ Зроблено. Тепер наступне:");
            taskHead.Set(part<6?$"{HamletServer.taleParts[part].seal}  •  {t.step-first+1} з {all}":"Читання");
            for(int i=0;i<6;i++) WaxOf(taskSeals[i],i,part);
            taskText.Set(TaleTask()); taskOwn.Show(host.OwnGoal); if(host.OwnGoal) taskOwn.Set(host.OwnText());
            taskWay.parent.Show(host.TaleSpot()!=null); if(host.TaleSpot() is {} at) taskWay.Set(Metres(Way67(host.Through(at))));
        }
        string TaleTask()=>TaleGoal() is {} g?g.StartsWith(HamletServer.taleParts[host.TaleNow.Value.part].seal)?host.TaleText():g:"";
        int TaleSign() { var t=host.MyTale; return HashCode.Combine(t.step,t.have,t.off,t.way,host.Hero.Stable.lesson); }
        bool taleWhole;
        void DrawTale(VisualElement into)
        {
            var t=host.MyTale; bool over=t.step>=host.Steps.Length;
            if(host.OwnGoal)
            {
                var first=into.Box("section",true); first.Text(host.OwnText(),"subtitle"); int have=host.Bag[Item.Coin], need=host.OwnNeed(host.MySide), own=host.Hero.Stable.own;
                if(own==0) { first.Bar("gold").Fill(have/(float)need); Earn59(first); } else if(host.OwnSpot() is {} there) Push(Wrapped(first),"action",()=>{ GoTo(there,"Перший кінь"); Show(Panel.None); },"Показати дорогу");
            }
            if(t.off || over)
            {
                if(over)
                {
                    var road=into.Box("section",true); road.Text("Ваш шлях: "+HamletServer.taleWays[Mathf.Max(0,t.way-1)].name,"name"); road.Text(HamletServer.taleWays[Mathf.Max(0,t.way-1)].next,"note dark"); Ways(road);
                }
                else Push(Wrapped(into.Box("section",true)),"action",()=>{ host.Stabling(Me,HorseAct.Tale,-1,-1); taleShown=-1; drawn=0; },"Слухати батькову історію далі");
                return;
            }
            var now=host.Steps[t.step]; var part=host.TalePart(now.part,host.MySide);
            var card=into.Box("section",true);
            card.Text($"Батьків {(host.MySide==Side.Tsar?"лист: грамота":HamletServer.Paper(host.MySide))}  •  печаток {now.part} з 6","subtitle");
            var seals=Wrapped(card);
            for(int i=0;i<6;i++)
            {
                var one=seals.Box("",true); one.style.alignItems=Align.Center; one.style.width=86; one.style.marginTop=6; one.style.marginBottom=6;
                WaxOf(SealOf(one,i,72),i,now.part); one.Text(HamletServer.taleParts[i].seal.Replace("Печатка ",""),i==now.part?"name":"note");
            }
            if(taleWhole) { var said=card.Text($"{part.who}: «{part.word}»","note dark"); said.style.whiteSpace=WhiteSpace.Normal; }
            for(int i=0;i<host.Steps.Length;i++) if(host.Steps[i].part==now.part && (i==t.step || taleWhole))
                card.Text((i<t.step?"✓  ":i==t.step?"→  ":"     ")+(i==t.step?host.TaleText():host.Steps[i].key=="ride"?"Проїдьтеся верхи до станції":host.Steps[i].key=="letter"?"Довезіть лист":host.Steps[i].text)+(i<t.step || host.Steps[i].coins==0?"":$"  (+{host.Steps[i].coins})"),i==t.step?"name":"note");
            if(now.key=="way") Ways(card);
            var acts=Wrapped(card);
            if(host.TaleSpot() is {} spot) Push(acts,"action strong",()=>{ GoTo(spot,part.seal); Show(Panel.None); },"Показати дорогу");
            Push(acts,"action",()=>{ taleWhole=!taleWhole; drawn=0; },taleWhole?"Згорнути":"Слова й усі кроки");
            HorseButton(acts,"Відкласти історію",HorseAct.Tale,-1,0);
        }
        void Ways(VisualElement into)
        {
            for(int i=0;i<HamletServer.taleWays.Length;i++)
            {
                int n=i+1; var w=HamletServer.taleWays[i]; var row=into.Box("row need",true);
                Push(row,"chip small"+(host.MyTale.way==n?" on":""),()=>{ Sound(host.Stabling(Me,HorseAct.Tale,-1,n)?kit.sounds.done:kit.sounds.error); drawn=0; },w.name);
                row.Text(w.text,"note gap");
            }
        }
        string TaleGoal()
        {
            if(host.TaleText() is not {} text) return null;
            if(host.TaleNow?.key=="errand") foreach(var q in host.Quests) if(q.taken) return QuestGoal(q);
            if(host.TaleNow?.key=="make" && host.Bag[Item.Wood]<3 && host.Store[Item.Wood]>0) return "Візьміть 3 деревини зі скрині й зробіть дошку: ‹C›, «Руками»";
            return HamletServer.taleParts[host.TaleNow.Value.part].seal+":  "+text;
        }
        string WayGoal()=>host.MyTale.step>=host.Steps.Length && host.MyTale.way>0?HamletServer.taleWays[host.MyTale.way-1].name+":  "+HamletServer.taleWays[host.MyTale.way-1].next:null;
    }
}
