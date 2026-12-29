using UnityEngine;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    // The first question of a new world: whose subject one is, and where he lives.
    public sealed partial class GameHud
    {
        Side beginSide;
        int beginLot=-1;

        static string CountryNote(Side s)=>s==Side.Crown
            ?"Король далеко, а містечко Мостище за мостом живе торгом. Там замок, ратуша, крамарі й зброяр. Мита ви не платите."
            :"Козацький край на захід від річки. Поруч ринок Микити, слобода Криничне й військовий табір. Гетьман править на Січі.";
        static string CountryPosts(Side s)=>s==Side.Crown
            ?"Служба:  десятник гайдуків, райця, помічник шафара"
            :"Служба:  наказний отаман, помічник писаря, помічник обозного";

        void DrawBegin()
        {
            var land=host.land;
            var row=page.Box("row columns",true);
            var paper=row.Box("paper",true);
            // Every place to begin lies in the middle of the country.
            Frame(paper,2,new Vector2(.5f,.5f));
            void Set(VisualElement e,Vector2 at)=>this.Pin(e,new Vector3(at.x,0,at.y));
            foreach(var p in land.places)
                if(p.chart && System.Array.FindIndex(land.lots,l=>l.name==p.name)<0 && p.name!=Yardstead) Set(paper.Text(p.name,"place-name far"),p.at);
            void Pin(int lot,string name,Vector2 at)
            {
                bool open=lot<0?beginSide==Side.Host:land.lots[lot].side==beginSide;
                var b=Push(paper,"place-name pin"+(beginLot==lot && open?" on":open?"":" shut"),()=>{ beginSide=lot<0?Side.Host:land.lots[lot].side; beginLot=lot; drawn=0; },name);
                Set(b,at);
                Lift(b,lot);
            }
            Pin(-1,"Готовий хутір",Vector2.zero);
            for(int i=0;i<land.lots.Length;i++) if(land.lots[i].side<=Side.Crown) Pin(i,land.lots[i].name,land.lots[i].at);

            var side=row.Box("map-info begin",true);
            var called=side.Box("row setting",true);
            called.Text("Ваше ім’я","name begin-name");
            var name=called.Add(new TextField{value=Link.PlayerName,maxLength=20},"entry");
            name.RegisterValueChangedCallback(e=>Link.PlayerName=e.newValue);
            side.Text("Чий ви підданий","subtitle spaced");
            foreach(var s in new[]{Side.Host,Side.Crown})
            {
                var card=Push(side,"section country"+(beginSide==s?" on":""),()=>
                {
                    if(beginSide==s) return;
                    beginSide=s;
                    beginLot=s==Side.Host?-1:System.Array.FindIndex(land.lots,l=>l.side==s);
                    drawn=0;
                });
                var top=card.Box("row",true);
                top.Icon(kit.Of(s==Side.Crown?"a_Market":"a_Guard"),"icon-m");
                top.Text(Labels.Name(s),"title country-name");
                card.Text(CountryNote(s),"note dark");
                card.Text(CountryPosts(s),"note");
            }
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
        const string Yardstead="Хутір";
    }
}
