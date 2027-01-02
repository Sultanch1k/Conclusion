using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    // The first question of a new world: whose subject one is, and where he lives.
    public sealed partial class GameHud
    {
        Side beginSide;
        int beginLot=-1;

        static readonly Side[] Countries48={Side.Host,Side.Crown,Side.Tsar,Side.Khan,Side.Free};
        static string CountryNote(Side s)=>s switch {
            Side.Crown=>"Королівський двір і Мостище. Ратуша, ремесла й торгівля.",
            Side.Tsar=>"Путивль. Цар, воєвода, північна переправа й рудні.",
            Side.Khan=>"Ор-Капи. Хан, ор-бей, соляні ями й південний шлях.",
            Side.Free=>"Січ. Вільна громада, кошовий отаман і рибальський стан.",
            _=>"Криничне. Козацькі хутори та Ярмарок біля Великого мосту."
        };

        void DrawBegin()
        {
            var land=host.land;
            var row=page.Box("row columns",true);
            var paper=row.Box("paper",true);
            // Every place to begin lies in the middle of the country.
            Frame(paper,1,new Vector2(.5f,.5f));
            void Set(VisualElement e,Vector2 at)=>this.Pin(e,new Vector3(at.x,0,at.y));
            foreach(var p in land.places)
                if(p.chart && System.Array.FindIndex(land.lots,l=>l.name==p.name)<0 && p.name!=Yardstead) Set(paper.Text(p.name,"place-name far"),p.at);
            // A dot for every yard and one name for the settlement: three dozen names over each other tell nothing.
            if(host.Market56) { DrawCountries(); return; }
            void Take(int lot) { beginSide=lot<0?Side.Host:land.lots[lot].side; beginLot=lot; drawn=0; }
            void Dot(int lot,Vector2 at) { if(lot!=beginLot) Set(Push(paper,"yard-dot",()=>Take(lot)),at); }
            if(beginSide==Side.Host) Dot(-1,Vector2.zero);
            var yards=Enumerable.Range(0,land.lots.Length).Where(i=>land.lots[i].side==beginSide).ToArray();
            foreach(int i in yards) Dot(i,land.lots[i].at);
            var named=new System.Collections.Generic.List<Vector2>();
            foreach(var g in yards.GroupBy(i=>Settled(land.lots[i].name)))
            {
                var mid=Vector2.zero; float top=float.MinValue; foreach(int i in g) { mid+=land.lots[i].at/g.Count(); top=Mathf.Max(top,land.lots[i].at.y); }
                int first=g.First(); var on=OnPaper(new Vector3(mid.x,0,top+70));
                on.x=Mathf.Clamp(on.x,110,Paper-130);
                foreach(var o in named) if(Mathf.Abs(o.x-on.x)<230 && Mathf.Abs(o.y-on.y)<30) on.y=o.y+(on.y>=o.y?30:-30);
                named.Add(on);
                var sign=Push(paper,"place-name pin",()=>Take(first),$"{g.Key}  •  дворів {g.Count()}"); sign.style.left=on.x; sign.style.top=on.y;
            }
            Set(Push(paper,"yard-dot on",()=>{}),beginLot<0?Vector2.zero:land.lots[beginLot].at);

            var side=row.Box("map-info begin",true);
            var called=side.Box("row setting",true);
            called.Text("Ваше ім’я","name begin-name");
            var name=called.Add(new TextField{value=Link.PlayerName,maxLength=20},"entry");
            name.RegisterValueChangedCallback(e=>Link.PlayerName=e.newValue);
            var speech=side.Box("row setting",true);
            for(int i=0;i<Tongue.languages.Length;i++) { int n=i; Push(speech,"chip small"+(Tongue.Language==i?" on":""),()=>Speak(n),Tongue.AsIs+Tongue.languages[i].name); }
            side.Text("Чий ви підданий","subtitle spaced");
            foreach(var s in Countries48)
            {
                if(s!=Side.Host && !System.Array.Exists(land.lots,l=>l.side==s))continue;
                var card=Push(side,"chip"+(beginSide==s?" on":""),()=>
                {
                    if(beginSide==s) return;
                    beginSide=s;
                    beginLot=s==Side.Host?-1:System.Array.FindIndex(land.lots,l=>l.side==s);
                    drawn=0;
                });
                card.Set(s==Side.Free?"Січ · Вільна громада":Labels.Name(s));
            }
            side.Text(CountryNote(beginSide),"note dark");
            side.Text(beginLot<0?"Готовий хутір":"Ділянка:  "+land.lots[beginLot].name,"subtitle spaced");
            side.Text(beginLot<0?"Хата, два поля, піч, верстат і двоє родичів уже чекають. Ринок просто біля воріт.":"Нова хата з меблями, поле, скриня з припасами й двоє родичів. Далі будуєте самі.","note dark");
            side.Box("grow",true);
            side.Text("Країна у війні, та мирних людей пускають через річку в обидва боки. Присягу згодом можна змінити.","note");
            var acts=side.Box("row begin-acts",true);
            Push(acts,"action",()=>{ Link.PlayerSide=beginSide; Show(Panel.Together); },"До друга");
            Push(acts,"action strong grow",()=>
            {
                if(!host.Begin(Me,beginSide,beginLot)) { Sound(kit.sounds.error); return; }
                Link.PlayerSide=beginSide;
                Show(Panel.None);
            },"Почати гру",kit.sounds.done);
        }
        static string Settled(string yard) { int i=yard.IndexOf(", двір"); return i<0?yard:yard[..i]; }
        const string Yardstead="Хутір";
    }
}
namespace Conclusion.World
{
    public sealed partial class GameHud
    {
        // In a world with the land book everybody begins at an inn, so there is only the country to choose.
        void DrawCountries()
        {
            page.Clear();
            var side=page.Box("map-info begin",true);
            var called=side.Box("row setting",true);
            called.Text("Ваше ім’я","name begin-name");
            var name=called.Add(new TextField{value=Link.PlayerName,maxLength=20},"entry");
            name.RegisterValueChangedCallback(e=>Link.PlayerName=e.newValue);
            side.Text("Чий ви підданий","subtitle spaced");
            foreach(var s in Countries48) { var card=Push(side,"chip"+(beginSide==s?" on":""),()=>{ beginSide=s; drawn=0; }); card.Set(s==Side.Free?"Січ · Вільна громада":Labels.Name(s)); }
            side.Text(CountryNote(beginSide),"note dark");
            side.Text("Кімната в заїзді","subtitle spaced");
            side.Text("З вами двоє родичів, скриня й постіль. Кімната ваша назавжди. Двір купують або наймають згодом, коли заробите.","note");
            var acts=side.Box("row begin-acts",true);
            Push(acts,"action",()=>{ Link.PlayerSide=beginSide; Show(Panel.Together); },"До друга");
            Push(acts,"action strong grow",()=>{ if(!host.Begin(Me,beginSide,-1)) { Sound(kit.sounds.error); return; } Link.PlayerSide=beginSide; Show(Panel.None); },"Почати гру",kit.sounds.done);
        }
    }
}
