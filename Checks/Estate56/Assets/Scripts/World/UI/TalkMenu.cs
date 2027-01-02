using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Conclusion.AI;

namespace Conclusion.World
{
    // Choices float around a person's head in two columns. A choice either acts or opens the next ring.
    public sealed partial class GameHud
    {
        sealed class Choice
        {
            public string icon, name;
            public Action act;
            public Func<bool> can;
            public Func<List<Choice>> next;
        }
        VisualElement ring, saying;
        Label sayingText;
        Relative talking;
        Transform subject;
        readonly List<(VisualElement bubble,Vector2 offset,Choice choice)> bubbles=new();
        Label ringTitle;
        Button ringCentre;
        float sayingUntil;
        Transform speaker;
        public bool MenuOpen => subject;

        void BuildMenu()
        {
            ring=root.Box("ring",true);
            saying=root.Box("saying",true);
            sayingText=saying.Text("","saying-text");
            saying.Show(false);
        }

        public void OpenMenu(Relative r)
        {
            if(subject==r.transform) { CloseMenu(); return; }
            if(!host.Ours(r.Lot))
            {
                Say(r.transform,"Дай Боже здоров’я!");
                host.Report(r.Lot<0?r.Name+"  •  живе на хуторі":r.Name+"  •  родина гравця "+host.FamilyOf(r));
                return;
            }
            if(host.IsFallen(r.transform)) { host.Report(r.Name+(r.feminine?" поранена":" поранений")+"  •  підійдіть і натисніть ‹E›"); return; }
            if(host.Helpless) return;
            if(Busy) Show(Panel.None);
            CloseMenu(false);
            subject=r.transform;
            talking=r;
            host.Attend(Me,r,true);
            Sound(kit.sounds.open);
            Ring(r.Name,People(r),null);
        }

        // An empty field asks what to plant. False when there is nothing to choose and the work simply goes on.
        bool OpenField(WorldSite s)
        {
            if(s.Plot.Stage!=Phase.Empty || s.Lot!=host.HomeLot && !(host.Market56 && HamletServer.IsShared(s.Lot) && !host.Busy56(s))) return false;
            if(subject==s.transform) { CloseMenu(); return true; }
            var list=new List<Choice>();
            foreach(var c in host.farm.garden.crops)
            {
                var crop=c;
                bool has=host.Bag[c.seed]>=c.sown;
                list.Add(new(){icon=c.item.ToString(),name=$"{Labels.Name(c.item)}  {host.Bag[c.seed]}/{c.sown}"+(c.item==s.Plot.Last?"  •  земля втомлена":""),act=()=>
                {
                    if(!has) { host.Report($"Садять {crop.name}: треба {crop.sown}. Перші {crop.from}"); Sound(kit.sounds.error); return; }
                    if(host.Sow(Me,s,crop.item) is {} said) host.Report(said);
                }});
            }
            list.Add(new(){icon="Compost",name=s.Plot.Fed?"Вгноєно":$"Угноїти  {host.Bag[Item.Compost]}/{host.farm.garden.compost}",can=()=>!s.Plot.Fed,act=()=>{ if(host.Sow(Me,s,Item.Compost) is {} said) host.Report(said); }});
            if(Busy) Show(Panel.None);
            CloseMenu(false);
            subject=s.transform;
            Sound(kit.sounds.open);
            Ring("Що садити",list,null);
            return true;
        }

        void OpenMerchant()
        {
            if(subject==host.trader.transform) { CloseMenu(); return; }
            CloseMenu(false);
            subject=host.trader.transform;
            Sound(kit.sounds.open);
            Ring("Купець Микита",new List<Choice>{
                new(){icon="a_Market",name="Торгувати",act=()=>Show(Panel.Market)},
                new(){icon="a_Talk",name="Що вигідно продати?",act=()=>Say(host.trader.transform,host.MerchantTip())},
                new(){icon="a_Heart",name="Привітатися",act=()=>Say(host.trader.transform,"Вітаю, господарю! Заходьте до крамниці.")}
            },null);
        }

        public void CloseMenu(bool sound=true)
        {
            if(!subject) return;
            if(talking) host.Attend(Me,talking,false);
            talking=null;
            subject=null;
            ring.Clear();
            bubbles.Clear();
            if(sound) Sound(kit.sounds.close);
        }

        void Say(Transform who,string text)
        {
            speaker=who;
            sayingText.Set(text);
            sayingUntil=Time.time+3.4f;
            Sound(kit.sounds.talk);
        }

        List<Choice> People(Relative r)
        {
            Choice Order(string icon,string name,string key,Func<bool> can=null)=>new(){icon=icon,name=name,can=can,act=()=>
            {
                bool ok=host.Command(Me,r,key);
                if(!ok) Sound(kit.sounds.error);
                Say(r.transform,ok?(key=="Follow"?"Іду з вами.":key=="Sleep"?"Нарешті відпочину.":"Гаразд, зроблю."):"Зараз не вийде.");
                r.SpeakUntil=Time.time+1.5f;
            }};
            Choice Talk(string icon,string name,Topic topic)=>new(){icon=icon,name=name,act=()=>
            {
                if(r.State.ActivityMode==NPCActivityMode.Sleeping) { Say(r.transform,"Хррр…"); return; }
                if(Vector3.Distance(r.transform.position,host.player.transform.position)>HamletServer.TalkRange) { host.Report("Підійдіть ближче, щоб поговорити"); return; }
                host.Talk(Me,r,topic);
                Say(r.transform,host.Answer(r,topic));
            }};
            // The fields of this household, as many as there are.
            List<Choice> Crops()
            {
                var list=new List<Choice>();
                var fields=host.FieldsOf(r.Lot);
                for(int i=0;i<fields.Length;i++)
                {
                    var plot=fields[i].Plot;
                    list.Add(Order("Seeds","Сіяти поле "+(i+1),"Sow"+i,()=>plot.CanWork(true,host.Store)));
                    list.Add(Order("Grain","Жати поле "+(i+1),"Reap"+i,()=>plot.CanWork(false,host.Store)));
                }
                return list;
            }
            return new List<Choice>{
                new(){icon="a_Talk",name="Розмова",next=()=>new(){Talk("a_Heart","Привітати",Topic.Greet),Talk("a_Talk","Як справи?",Topic.News),Talk("a_Sun","Похвалити",Topic.Praise),
                    new(){icon="a_Quest",name="Подарувати",next=()=>Presents(r)}}},
                Order("a_Follow","Іди за мною","Follow"),
                new(){icon="a_Work",name="Робота",next=()=>new(){Order("a_Build","Допомогти з будовою","Supply",()=>host.Pending(r.Lot).Count>0),Order("Wood","Рубати дерево","Timber"),Order("a_Berries","Збирати ягоди","Berries"),Order("Stone","Добувати камінь","Stone"),
                    Order("Ore","Добувати руду","Ore"),Order("a_Snare","Перевіряти сильця","Snare"),Order("Bow","Полювати","Hunt",()=>host.Store[Item.Bow]>0 && host.Store[Item.Arrow]>0)}},
                Order("a_Guard","Охороняй тут","Guard"),
                new(){icon="a_Field",name="Поле",can=()=>host.FieldsOf(r.Lot).Length>0,next=Crops},
                Order("a_Sleep","Відпочинь","Sleep",()=>r.State.Energy<host.needsConfig.Thresholds.EnergyTarget),
                Order("a_Orders","До звичної справи","Resume"),
                Order("a_Retreat","Іди додому","Retreat")};
        }

        // The dearest things from the backpack first.
        List<Choice> Presents(Relative r)
        {
            var list=new List<Choice>();
            for(var i=(Item)0;i<Item.Count;i++)
            {
                var item=i;
                int n=item==Item.Coin?host.farm.kin.coinGift:1;
                if((Gear.Heavy(item) || item is Item.Bow or Item.Sabre or Item.Musket or Item.Sickle) && host.Bag[item]<2) continue; // never offer the last tool
                if(host.Bag[item]<n || host.GiftValue(item)<=0) continue;
                list.Add(new(){icon=item.ToString(),name=Labels.Name(item)+(n>1?" ×"+n:""),can=()=>host.Bag[item]>=n,act=()=>
                {
                    var no=host.Gift(Me,r,item);
                    if(no!=null) { host.Report(no); Sound(kit.sounds.error); return; }
                    Say(r.transform,host.GiftValue(item)>=20?"Ой, яка краса! Дякую!":item==Item.Food?"Смачно! Дякую.":"Дякую, згодиться.");
                }});
            }
            list.Sort((a,b)=>host.GiftValue(Enum.Parse<Item>(b.icon)).CompareTo(host.GiftValue(Enum.Parse<Item>(a.icon))));
            if(list.Count>8) list.RemoveRange(8,list.Count-8);
            return list;
        }

        void Ring(string title,List<Choice> choices,Action back)
        {
            ring.Clear();
            bubbles.Clear();
            ringCentre=Push(ring,back==null?"ring-title":"ring-title back",()=>{ if(back!=null) back(); else CloseMenu(false); });
            if(back!=null) ringCentre.Text("‹","chevron");
            ringTitle=ringCentre.Text(title,"ring-name");
            int rows=(choices.Count+1)/2;
            for(int i=0;i<choices.Count;i++)
            {
                var c=choices[i];
                int side=i%2==0?-1:1, row=i/2, inColumn=side<0?rows:choices.Count/2;
                float y=(row-(inColumn-1)*.5f)*58;
                float bow=1-Mathf.Pow(Mathf.Abs(y)/150,2);
                var b=Push(ring,"bubble "+(side<0?"left":"right"),()=>
                {
                    if(c.next!=null) { Ring(c.name,c.next(),()=>Ring(title,choices,back)); return; }
                    var act=c.act;
                    CloseMenu(false);
                    act();
                });
                b.Icon(kit.Of(c.icon)??kit.Of(Enum.TryParse<Item>(c.icon,out var item)?item:Item.Count),"bubble-icon");
                b.Text(c.next!=null?c.name+"…":c.name,"bubble-text");
                b.SetEnabled(c.can==null || c.can());
                bubbles.Add((b,new Vector2(side*(82+34*bow),y),c));
                b.AddToClassList("folded");
                b.schedule.Execute(()=>b.RemoveFromClassList("folded")).StartingIn(16+18*i);
            }
            RefreshMenu();
        }

        void RefreshMenu()
        {
            if(subject)
            {
                float far=Vector3.Distance(subject.position,host.player.transform.position);
                if(talking && far<=HamletServer.TalkRange) host.Attend(Me,talking,true);
                if(talking && far>HamletServer.TalkRange+1) host.Attend(Me,talking,false);
                bool seen=Project(subject.position+Vector3.up*1.75f,out var at);
                float w=root.resolvedStyle.width,h=root.resolvedStyle.height;
                // Someone out of sight can still be given an order from the family card.
                if(!seen) at=new Vector2(w*.5f,h*.42f);
                at=new Vector2(Mathf.Clamp(at.x,560,w-390),Mathf.Clamp(at.y,190,h-270));
                ringCentre.style.left=at.x; ringCentre.style.top=at.y;
                foreach(var b in bubbles)
                {
                    b.bubble.style.left=at.x+b.offset.x; b.bubble.style.top=at.y+b.offset.y;
                    b.bubble.SetEnabled(b.choice.can==null || b.choice.can());
                }
            }
            bool speaks=speaker && Time.time<sayingUntil && !Busy;
            if(speaks && Project(speaker.position+Vector3.up*2.15f,out var mouth)) { saying.style.left=mouth.x; saying.style.top=mouth.y; }
            else speaks=false;
            saying.Show(speaks);
        }

        // Left click on a person in the world opens the same menu.
        void PointAtPeople()
        {
            if(!Pointing.Any || Sight.Held || Busy || Placing || host.Drawing || !Pointing.Picked || !Point(out var hit)) return;
            if(!hit) { CloseMenu(); return; }
            if(hit.TryGetComponent<Relative>(out var who)) OpenMenu(who);
            else if(hit.TryGetComponent<Neighbour>(out var n)) { if(Vector3.Distance(hit.position,host.player.transform.position)<=host.farm.folk.reach) OpenFolk(n); else host.Report("Підійдіть ближче, щоб поговорити"); }
            else OpenMerchant();
        }

        // The pointer rests on neither a control nor a person, so a click belongs to the hands.
        public bool Free => ready && !MenuOpen && (Sight.Held || Point(out var hit) && !hit);

        // Something is open in which one chooses, so the cursor is needed. One answer for all layers.
        public bool Layered => !ready || Busy || MenuOpen || Talking || Telling || Typing || doorBox?.parent!=null || deskBox?.parent!=null || caseBox?.parent!=null || dyeBox?.parent!=null || wearBox?.parent!=null;

        // Once in the life of this computer.
        float lookTold;
        internal void TellOfLook()
        {
            if(!Stories || PlayerPrefs.GetInt("look.told",0)==1) return;
            if(lookTold==0) lookTold=Time.unscaledTime;
            if(Time.unscaledTime-lookTold<2) return;
            PlayerPrefs.SetInt("look.told",1); host.Report($"Рухайте мишею, щоб озирнутися. Курсор з’явиться, поки тримаєте ‹{Preferences.Sign(KeyAct.Cursor)}›");
        }

        // False when an interface control takes the click.
        bool Point(out Transform person)
        {
            person=null;
            Transform hit=null;
            var mouse=Pointing.At;
            var at=RuntimePanelUtils.ScreenToPanel(root.panel,new Vector2(mouse.x,Screen.height-mouse.y));
            if(!IsPicture(root.panel.Pick(at))) return false;
            float best=float.MaxValue;
            void Try(Transform t)
            {
                float d=Vector3.Distance(t.position,player.view.transform.position);
                if(d>30 || d>best || !Project(t.position+Vector3.up*1.85f,out var top) || !Project(t.position,out var feet)) return;
                float half=(feet.y-top.y)*.32f+8;
                if(at.y<top.y-8 || at.y>feet.y+8 || Mathf.Abs(at.x-(top.x+feet.x)*.5f)>half) return;
                best=d;
                hit=t;
            }
            foreach(var r in host.family) if(r.gameObject.activeSelf) Try(r.transform);
            if(host.trader) Try(host.trader.transform);
            foreach(var n in host.folk) if(n && n.Seen && !n.Asleep) Try(n.transform);
            person=hit;
            return true;
        }
    }
}
