using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    // Block 63. The glass: a person tries rich things on himself before he pays, and changes clothes anywhere.
    public sealed class Glass63
    {
        readonly GameObject root; readonly CharacterVisual who; readonly CharacterOutfit own; readonly HamletServer host; CharacterOutfit made; readonly Camera eye; public readonly RenderTexture picture; public float turn=18; float near, want, hand, grip; string palm="RightHand"; int shown=-1;
        public Glass63(HamletServer host,int code)
        {
            this.host=host; own=host.OwnLook; root=new GameObject("glass63"); root.transform.position=new Vector3(0,-400,0); var stand=new GameObject("stand").transform; stand.SetParent(root.transform,false); who=host.Figure63(stand,own,0); Dress(code);
            picture=new RenderTexture(640,960,24){antiAliasing=4}; eye=new GameObject("eye").AddComponent<Camera>(); eye.transform.SetParent(root.transform,false); eye.targetTexture=picture; eye.fieldOfView=26; eye.nearClipPlane=.1f; eye.farClipPlane=12; eye.clearFlags=CameraClearFlags.SolidColor; eye.backgroundColor=new Color(.46f,.40f,.33f); var more=eye.GetUniversalAdditionalCameraData(); more.renderShadows=false; more.renderPostProcessing=false;
            void Lamp(Vector3 at,Color c,float power) { var l=new GameObject("lamp").AddComponent<Light>(); l.transform.SetParent(root.transform,false); l.transform.localPosition=at; l.type=LightType.Point; l.range=9; l.intensity=power; l.color=c; l.shadows=LightShadows.None; }
            Lamp(new(1.6f,2.3f,2.2f),new(1,.93f,.82f),9); Lamp(new(-2f,1.4f,1.6f),new(.75f,.85f,1),4); Place();
        }
        public void Dress(int code) { if(code==shown) return; shown=code; var look=Attire63.Look(who,own,code); who.Apply(look); if(made) UnityEngine.Object.Destroy(made); made=look==own?null:look; foreach(var l in who.GetComponentsInChildren<LODGroup>()) l.ForceLOD(0); }
        public void Closer(bool on) { want=on?1:0; grip=0; } public bool Close=>want>0; public bool Hand=>grip>0;
        // A ring is looked at on the hand, not from across the room.
        public void ToHand(bool on,bool left=false) { grip=on?1:0; if(on) { want=0; palm=left?"LeftHand":"RightHand"; } }
        void Place() { var at=Vector3.Lerp(new(0,1.02f,0),new(0,1.5f,0),near); eye.transform.localPosition=at+new Vector3(0,.08f,Mathf.Lerp(5.1f,2.0f,near)); eye.transform.LookAt(root.transform.position+at); who.transform.parent.localRotation=Quaternion.Euler(0,turn,0); if(hand<=0 || !who.TryGetComponent<Animator>(out var body) && !(body=who.GetComponentInChildren<Animator>()) || body.GetBoneTransform(palm=="LeftHand"?HumanBodyBones.LeftHand:HumanBodyBones.RightHand) is not {} held) return; var goal=held.position+Vector3.down*.07f; float s=Mathf.SmoothStep(0,1,hand); var side=who.transform.parent.rotation*Vector3.right*(palm=="LeftHand"?-1:1); var from=goal+(palm=="LeftHand"?side*.45f+Vector3.forward*.75f:side*.9f+Vector3.forward*.35f).normalized*.95f+Vector3.up*.12f; eye.transform.position=Vector3.Lerp(eye.transform.position,from,s); eye.transform.LookAt(Vector3.Lerp(root.transform.position+at,goal,s)); }
        public void Run(bool held) { if(!held) turn+=Time.unscaledDeltaTime*9; near=Mathf.MoveTowards(near,want,Time.unscaledDeltaTime*3); hand=Mathf.MoveTowards(hand,grip,Time.unscaledDeltaTime*2.5f); Glint67.GlintEye=eye; Place(); }
        public void Break() { Glint67.GlintEye=null; eye.targetTexture=null; picture.Release(); UnityEngine.Object.Destroy(picture); if(made) UnityEngine.Object.Destroy(made); UnityEngine.Object.Destroy(root); }
    }

    public sealed partial class GameHud
    {
        VisualElement wearBox; Glass63 glass; int wearTry, wearSign; bool wearHeld; VisualElement wearSide;
        TailorStand TailorNear()=>host.Tailors.FirstOrDefault(t=>t && Vector3.Distance(t.transform.position,host.player.transform.position)<HamletServer.tailor63+1.4f);
        static string Sewn(WearThing t)=>t.earned?Tongue.Say("Дають біля булави Муромця на Ярмарку"):t.sides.Length==0?"":Tongue.Say("Шиють")+": "+string.Join(", ",t.sides.Select(s=>Tongue.Say(SideName(s))));
        public void OpenAttire()
        {
            Show(Panel.None); CloseAttire(); wearTry=host.Attire.worn; glass=new Glass63(host,wearTry);
            wearBox=chrome.Box("section door56 desk56 case60"); wearBox.name="attire63"; var s=wearBox.style; s.position=Position.Absolute; s.left=new Length(50,LengthUnit.Percent); s.top=new Length(48,LengthUnit.Percent); s.maxWidth=1120; s.minWidth=980; s.flexDirection=FlexDirection.Row;
            var left=wearBox.Box("",true); left.style.flexShrink=0; var view=left.Add(new VisualElement(),""); view.name="glass"; view.style.width=360; view.style.height=540; view.style.backgroundImage=Background.FromRenderTexture(glass.picture); view.style.borderTopLeftRadius=view.style.borderTopRightRadius=view.style.borderBottomLeftRadius=view.style.borderBottomRightRadius=10;
            view.RegisterCallback<PointerDownEvent>(e=>{ wearHeld=true; view.CapturePointer(e.pointerId); }); view.RegisterCallback<PointerUpEvent>(e=>{ wearHeld=false; view.ReleasePointer(e.pointerId); }); view.RegisterCallback<PointerMoveEvent>(e=>{ if(wearHeld && glass!=null) glass.turn-=e.deltaPosition.x*.6f; }); view.RegisterCallback<WheelEvent>(e=>{ glass?.Closer(e.delta.y<0); e.StopPropagation(); });
            var hint=left.Text("Тягніть, щоб повернути. Коліщатко наближає","note"); hint.style.unityTextAlign=TextAnchor.MiddleCenter; hint.style.marginTop=6;
            wearSide=wearBox.Box("grow",true); wearSide.style.marginLeft=20; wearSide.style.flexShrink=1; DrawAttire(); Sound(kit.sounds.open);
        }
        void CloseAttire() { wearBox?.RemoveFromHierarchy(); wearBox=null; wearHeld=false; glass?.Break(); glass=null; }
        int WearSign()=>HashCode.Combine(host.Attire.owned,host.Attire.worn,wearTry,host.Bag[Item.Coin],TailorNear()?(int)TailorNear().side:-1);
        void WatchAttire() { if(wearBox==null) return; if(Shown!=Panel.None || host.Helpless) { CloseAttire(); return; } glass.Run(wearHeld); if(WearSign()!=wearSign) DrawAttire(); }

        void DrawAttire()
        {
            wearSign=WearSign(); wearSide.Clear(); var a=host.Attire; var by=TailorNear(); glass.Dress(wearTry);
            var head=wearSide.Box("row",true); head.style.justifyContent=Justify.SpaceBetween; head.Text(by?"Кравець і золотар":"Ваше вбрання","subtitle"); head.Text($"У гаманці монет: {host.Bag[Item.Coin]}","note");
            var list=Enumerable.Range(0,Attire63.things.Length).Where(i=>by || Attire63.Has(a.owned,i)).OrderBy(i=>Attire63.Has(a.owned,i) || by && Attire63.things[i].SoldIn(by.side)?0:1).ToArray();
            if(list.Length==0) Say60(wearSide,"Багатого вбрання у вас ще немає. Кравець і золотар стоїть у кожній столиці, міряти в нього можна без грошей.");
            var scroll=wearSide.Add(new ScrollView(ScrollViewMode.Vertical){horizontalScrollerVisibility=ScrollerVisibility.Hidden},""); scroll.style.maxHeight=330; var grid=Wrapped(scroll.contentContainer);
            foreach(int k in list)
            {
                int i=k; var t=Attire63.things[i]; bool on=Attire63.Has(wearTry,i), mine=Attire63.Has(a.owned,i), here=by && t.SoldIn(by.side);
                var b=Push(grid,"chip"+(on?" on":""),()=>{ wearTry=Attire63.Has(wearTry,i)?Attire63.Without(wearTry,i):Attire63.With(wearTry,i); DrawAttire(); bool put=Attire63.Has(wearTry,i); glass.ToHand(put && t.part.StartsWith("Ring_"),i==Attire63.RingRuby); if(put && (t.part.StartsWith("Earring") || t.part.StartsWith("Brooch") || t.part.StartsWith("Hat"))) glass.Closer(true); }); b.name="wear"+i; b.style.width=212; if(on) b.style.color=Color.white; b.style.height=StyleKeyword.Auto; b.style.flexDirection=FlexDirection.Row; b.style.alignItems=Align.Center; b.style.marginRight=b.style.marginBottom=6; b.tooltip=Tongue.Say(t.note);
                var pic=b.Icon(Attire63.Icon(t.part),""); pic.style.width=pic.style.height=54; pic.style.flexShrink=0; var say=b.Box("grow",true); say.style.flexShrink=1; say.style.marginLeft=6; var name=say.Text(t.name,""); name.style.whiteSpace=WhiteSpace.Normal; name.style.fontSize=14; name.style.unityTextAlign=TextAnchor.MiddleLeft; var cost=say.Text(mine?"Ваше":here?$"{t.coins} монет":Sewn(t),"note"); cost.style.fontSize=13; if(on) cost.style.color=new Color(.85f,.95f,.92f); cost.style.whiteSpace=WhiteSpace.Normal; cost.style.unityTextAlign=TextAnchor.MiddleLeft; if(!mine && !here) b.style.opacity=.75f;
            }
            // Colours: only for what is on him, and only where there is somebody to dye it.
            if(by) for(int s=0;s<4;s++)
            {
                int slot=s; if(!Attire63.things.Where((t,i)=>t.tone==slot && Attire63.Has(wearTry,i)).Any()) continue; var row=wearSide.Box("row",true); row.style.alignItems=Align.Center; row.style.marginTop=5; var w=row.Text(Attire63.toned[s],"note"); w.style.width=70;
                for(int c=0;c<Attire63.tones.Length;c++) { int tone=c; var b=Push(row,"",()=>{ wearTry=Attire63.Toned(wearTry,slot,tone); DrawAttire(); }); b.name=$"tone{s}_{c}"; b.tooltip=Tongue.Say(Attire63.tones[c]); bool now=Attire63.Tone(wearTry,s)==c; var z=b.style; z.width=z.height=34; z.marginRight=7; z.paddingLeft=z.paddingRight=z.paddingTop=z.paddingBottom=0; z.backgroundColor=Attire63.tints[c]; z.borderTopLeftRadius=z.borderTopRightRadius=z.borderBottomLeftRadius=z.borderBottomRightRadius=17; z.borderTopWidth=z.borderBottomWidth=z.borderLeftWidth=z.borderRightWidth=now?4:1; var edge=now?new Color(.86f,.62f,.2f):new Color(.3f,.22f,.16f); z.borderTopColor=z.borderBottomColor=z.borderLeftColor=z.borderRightColor=edge; }
            }
            var buys=Buys().ToArray(); int need=buys.Sum(i=>Attire63.things[i].coins)+Tints().Count()*Attire63.TintCost; var far=buys.Where(i=>!by || !Attire63.things[i].SoldIn(by.side)).ToArray();
            var sum=wearSide.Text(Attire63.Title(Attire63.Worth(wearTry)),"name"); sum.style.marginTop=8; if(far.Length>0) Say60(wearSide,$"{Tongue.Say(Attire63.things[far[0]].name)}. {Sewn(Attire63.things[far[0]])}"); else if(need>host.Bag[Item.Coin]) Say60(wearSide,$"Бракує монет: {need-host.Bag[Item.Coin]}");
            var acts=Wrapped(wearSide); bool change=((wearTry^a.worn)&Attire63.All)!=0 || Tints().Any(); var go=Push(acts,"action strong",PutOn,need>0?$"Купити й одягти за {need}":"Одягти"); go.name="puton"; go.SetEnabled(change && far.Length==0 && need<=host.Bag[Item.Coin]);
            if(wearTry!=a.worn) Push(acts,"action",()=>{ wearTry=host.Attire.worn; DrawAttire(); },"Повернути як було"); else if((a.worn&Attire63.All)!=0) Push(acts,"action",()=>{ wearTry&=~Attire63.All; DrawAttire(); },"Просте вбрання");
            Push(acts,"action",()=>glass?.Closer(!glass.Close),"Обличчя"); if(!by && host.TailorOf(host.MySide)) CaseWay(acts,host.BeforeTailor(host.MySide),"Кравець і золотар","Дорога до кравця"); Push(acts,"action",CloseAttire,"Закрити");
        }
        IEnumerable<int> Buys()=>Enumerable.Range(0,Attire63.things.Length).Where(i=>Attire63.Has(wearTry,i) && !Attire63.Has(host.Attire.owned,i));
        // A new thing comes in any colour. Another colour of an old one is work for the dyer.
        IEnumerable<int> Tints()=>Enumerable.Range(0,4).Where(s=>Attire63.Tone(wearTry,s)!=Attire63.Tone(host.Attire.worn,s) && Attire63.things.Where((t,i)=>t.tone==s && Attire63.Has(wearTry,i) && Attire63.Has(host.Attire.owned,i)).Any());
        void PutOn()
        {
            int now=host.Attire.worn, aim=wearTry; var tints=Tints().ToArray(); bool ok=true; foreach(int s in tints) ok&=host.AttireAct(HamletServer.AttireTint,s|Attire63.Tone(aim,s)<<8);
            foreach(int i in Buys().ToArray()) { int s=Attire63.things[i].tone; ok&=host.AttireAct(HamletServer.AttireBuy,i|(s<0?0:Attire63.Tone(aim,s))<<8); now=Attire63.With(now,i); }
            for(int i=0;i<Attire63.things.Length;i++) if(Attire63.Has(aim,i) && !Attire63.Has(now,i)) { ok&=host.AttireAct(HamletServer.AttireWear,i); now=Attire63.With(now,i); }
            for(int i=0;i<Attire63.things.Length;i++) if(!Attire63.Has(aim,i) && Attire63.Has(now,i)) { ok&=host.AttireAct(HamletServer.AttireWear,i); now=Attire63.Without(now,i); }
            Sound(ok?kit.sounds.done:kit.sounds.error);
        }
        void DrawAttireCard(VisualElement into)
        {
            if(!host.Market56 || host.TailorOf(host.MySide) is not {} t) return; var card=into.Box("section",true); card.Text("Кравець і золотар","subtitle"); var row=card.Box("row",true); var pic=row.Icon(Attire63.Icon("Hat_Shlyk"),""); pic.style.width=pic.style.height=72; pic.style.flexShrink=0; var say=row.Box("grow",true); say.style.marginLeft=12; say.style.flexShrink=1;
            Say60(say,$"Оксамит, соболь, золото й діаманти. Міряти можна без грошей. Ваших речей: {Enumerable.Range(0,Attire63.things.Length).Count(i=>Attire63.Has(host.Attire.owned,i))} з {Attire63.things.Length}"); var acts=Wrapped(card); if(!TailorNear()) CaseWay(acts,host.BeforeTailor(host.MySide),"Кравець і золотар"); Push(acts,"action",OpenAttire,TailorNear()?"Приміряти":"Моє вбрання");
        }
    }
}
