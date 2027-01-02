using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    // The map of the country, and the name of a place when a man comes to it.
    public sealed partial class GameHud
    {
        const float Paper=612;
        Label arrival;
        Lands.Place entered;
        House visited;
        float arrivalUntil;
        bool atEnd;

        // The part of the picture that lies on the paper: how many times nearer, and the middle of it from 0 to 1.
        const float Nearest=4;
        float mapZoom=2, viewZoom=1;
        Vector2? mapEye;
        Vector2 viewEye=new(.5f,.5f);
        void Frame(VisualElement paper,float zoom,Vector2 eye)
        {
            float edge=.5f/zoom;
            viewZoom=zoom;
            viewEye=new Vector2(Mathf.Clamp(eye.x,edge,1-edge),Mathf.Clamp(eye.y,edge,1-edge));
            paper.style.overflow=Overflow.Hidden;
            paper.style.backgroundImage=host.land.chart;
            paper.style.backgroundSize=new BackgroundSize(new Length(zoom*Paper),new Length(zoom*Paper));
            paper.style.backgroundRepeat=new BackgroundRepeat(Repeat.NoRepeat,Repeat.NoRepeat);
            paper.style.backgroundPositionX=new BackgroundPosition(BackgroundPositionKeyword.Left,new Length((.5f-viewEye.x*zoom)*Paper));
            paper.style.backgroundPositionY=new BackgroundPosition(BackgroundPositionKeyword.Top,new Length((.5f-(1-viewEye.y)*zoom)*Paper));
        }
        Vector2 OnPaper(Vector3 p) { var c=host.land.OnChart(p); return new Vector2(((c.x-viewEye.x)*viewZoom+.5f)*Paper,(.5f-(c.y-viewEye.y)*viewZoom)*Paper); }
        // From the paper back to the land.
        Vector2 Under(Vector2 on) { var land=host.land; return new Vector2((on.x/Paper-.5f)/viewZoom+viewEye.x-.5f,(.5f-on.y/Paper)/viewZoom+viewEye.y-.5f)*land.chartSize; }
        void Pin(VisualElement e,Vector3 at)
        {
            var p=OnPaper(at);
            e.style.left=p.x;
            e.style.top=p.y;
            e.style.visibility=p.x>4 && p.y>4 && p.x<Paper-4 && p.y<Paper-4?Visibility.Visible:Visibility.Hidden;
        }
        void Closer(float by,Vector2? on=null)
        {
            float next=Mathf.Clamp(mapZoom*by,1,Nearest);
            if(Mathf.Approximately(next,mapZoom)) return;
            // What lies under the pointer stays under it.
            if(on is {} o) { var held=Under(o)/host.land.chartSize+Vector2.one*.5f; mapEye=held-new Vector2(o.x/Paper-.5f,.5f-o.y/Paper)/next; }
            mapZoom=next;
            drawn=0;
        }

        static string Compass(Vector2 way)=>Lands.Side(way);

        // The names of two lots side by side would lie on each other: one goes up and the other down.
        void Lift(VisualElement name,int lot)
        {
            if(lot<0) return;
            Vector2 Of(int i) { var at=host.land.lots[i].at; return host.land.OnChart(new Vector3(at.x,0,at.y))*viewZoom; }
            var mine=Of(lot);
            float up=0;
            for(int i=0;i<host.land.lots.Length;i++)
            {
                var gap=(Of(i)-mine)*Paper;
                if(i!=lot && Mathf.Abs(gap.x)<104 && Mathf.Abs(gap.y)<34) up+=(34-Mathf.Abs(gap.y))/2*(gap.y<0 || gap.y==0 && i<lot?1:-1);
            }
            name.style.top=name.style.top.value.value-up;
        }

        bool mapHelp;
        // Of two names that lie on each other only the more important one stays. All of them stay on the paper.
        static void Untangle(List<(Label name,int weight)> names)
        {
            names.Sort((a,b)=>b.weight.CompareTo(a.weight));
            var kept=new List<Rect>();
            foreach(var (l,_) in names)
            {
                if(l.panel==null || l.resolvedStyle.visibility==Visibility.Hidden) continue;
                var at=l.worldBound;
                if(kept.Exists(k=>k.Overlaps(at))) l.style.visibility=Visibility.Hidden; else kept.Add(at);
            }
        }

        void DrawMap()
        {
            var land=host.land;
            if(!land) { page.Text("Карти ще немає.","note"); return; }
            var row=page.Box("row columns",true);
            var paper=row.Box("paper");
            mapEye??=land.OnChart(host.Outer(host.player.transform.position));
            Frame(paper,mapZoom,mapEye.Value);
            mapEye=viewEye;
            paper.RegisterCallback<WheelEvent>(e=>{ Closer(e.delta.y<0?1.4f:1/1.4f,e.localMousePosition); e.StopPropagation(); });
            paper.RegisterCallback<PointerDownEvent>(e=>{ if(e.button==1 || Flagged && OnFlag(e.localPosition)) GoNowhere(); else if(e.button==0) PickOnMap(e.localPosition); });
            paper.Add(new RouteLine(()=>WayKnown?route:null,OnPaper),"route");
            var line=paper.Q(className:"route");
            var names=new List<(Label name,int weight)>();
            void Rim(Label l,Vector3 at)=>l.RegisterCallback<GeometryChangedEvent>(_=>{ float w=l.layout.width/2+6; l.style.left=Mathf.Clamp(OnPaper(at).x,w,Paper-w); });
            VisualElement Mark(string classes) => paper.Box("mark "+classes,true);
            void Set(VisualElement e,Vector3 at)=>Pin(e,at);
            foreach(var p in land.places)
            {
                if(!p.chart) continue;
                int lot=Array.FindIndex(land.lots,x=>x.name==p.name);
                var e=host.EstateAt(lot);
                bool field=lot>=0 && e==null && host.Taken(lot);
                bool own=lot>=0 && host.Ours(field?host.HolderOf(lot):lot);
                var l=paper.Text(field?p.name+"\n"+(own?"Ваше поле":"Зайнято"):e==null?p.name:p.name+"\n"+(own?"Ви":e.Name),"place-name"+(lot<0?"":own?" home":e==null && !field?" lot":" taken"));
                Set(l,new Vector3(p.at.x,0,p.at.y));
                Lift(l,lot);
                // From far away only the great names and one's own.
                if(mapZoom<1.6f && !own && (lot>=0 || p.radius<24)) l.style.visibility=Visibility.Hidden;
                // Names at the rim stay on the paper.
                Rim(l,new Vector3(p.at.x,0,p.at.y)); names.Add((l,own?100:lot<0?60+(int)Mathf.Min(p.radius,30):20));
            }

            // The three posts, in the colours of those who hold them.
            for(int i=0;i<host.farm.war.posts.Length;i++)
            {
                var p=host.farm.war.posts[i];
                var fort=Mark("fort"+(host.HolderOf(p)==Side.Crown?" crown":""));
                if(host.HolderOf(p)==Side.Free && host.RealmNamed(host.RealmHolding(p)) is {} free) fort.style.backgroundColor=host.ColorOf(free);
                Set(fort,host.SpotOf(p));
                var title=paper.Text(p.name,"place-name fort-name");
                Set(title,host.SpotOf(p)+Vector3.back*22/mapZoom); Rim(title,host.SpotOf(p)); names.Add((title,50));
                if(mapZoom<1.6f) title.style.visibility=Visibility.Hidden;
            }
            // The holdings: grey is a band, green is yours, gold is a throne.
            foreach(var l in host.Wilds.places)
            {
                var pin=Mark("fort lair"); pin.style.backgroundColor=HoldColour(l);
                Set(pin,host.SpotOf(l));
                if(l.throne) continue;
                var title=paper.Text(l.name+(host.HolderOf(l)==null?"":host.Mine(l)?"\nВаше":"\n"+host.HolderOf(l).name),"place-name fort-name");
                Set(title,host.SpotOf(l)+Vector3.back*22/mapZoom); Rim(title,host.SpotOf(l)); names.Add((title,host.Mine(l)?90:40));
                if(mapZoom<1.6f) title.style.visibility=Visibility.Hidden;
            }
            // The places of business: violet, yours are green.
            foreach(var f in host.Firms.places)
            {
                var pin=Mark("kin firm"); pin.style.backgroundColor=FirmColour(f);
                Set(pin,host.SpotOf(f));
                var title=paper.Text(f.name,"place-name fort-name"); Set(title,host.SpotOf(f)+Vector3.back*18/mapZoom); Rim(title,host.SpotOf(f)); names.Add((title,30));
                if(mapZoom<1.9f) title.style.visibility=Visibility.Hidden;
            }
            var wagon=Mark("kin wagon"); wagon.style.backgroundColor=new Color(.85f,.6f,.12f);
            // The banners of the communities, large where the head lives.
            foreach(var r in host.Realms)
                foreach(int lot in r.lots)
                {
                    var flag=Mark("banner-dot"+(lot==r.lot?" seat":""));
                    flag.style.backgroundColor=host.ColorOf(r);
                    Set(flag,host.BannerOf(lot));
                }
            paper.schedule.Execute(()=>Untangle(names)).StartingIn(40);
            if(mapLand && host.Market56) LandOnMap(paper);
            if(host.Market56) DesksOnMap(paper);
            var info=row.Box("map-info",true);
            var here=info.Text("","subtitle");
            var way=info.Text("","note");
            var heading=info.Text("","note dark heading");
            var quick=info.Box("row quick",true);
            if(HomeSpot() is {} home0) Push(quick,"chip small",()=>GoTo(home0,"Додому"),"Додому");
            if(host.trader) Push(quick,"chip small",()=>GoTo(host.trader.access.position,"Ринок"),"На ринок");
            if(host.Market56 && host.NearestDesk is {} till) Push(quick,"chip small"+(Owed56>0?" on":""),()=>GoTo(host.BeforeDesk(till),"Каса"),Owed56>0?"До каси: "+Owed56:"До каси");
            var stop=Push(quick,"chip small",GoNowhere,"Прибрати позначку");
            var glass=info.Box("row quick",true);
            Push(glass,"chip small",()=>Closer(1.4f),"Наблизити");
            Push(glass,"chip small",()=>Closer(1/1.4f),"Віддалити");
            Push(glass,"chip small",()=>{ mapZoom=1; drawn=0; },"Увесь край");
            Push(glass,"chip small",()=>{ mapEye=null; mapZoom=Mathf.Max(2,mapZoom); drawn=0; },"Де я");
            if(host.Market56) { Push(glass,"chip small"+(mapLand?" on":""),()=>{ mapLand=!mapLand; drawn=0; },"Земля"); if(mapLand) LandKinds(info); }
            if(mapHelp) info.Text("Заклади: фіолетові можна купити, зелені ваші","note");
            if(mapHelp) info.Text("Ваше місце","note legend mine");
            if(mapHelp && host.Household.Length>0) info.Text("Ваша родина","note legend kin");
            if(mapHelp && host.Company.Count>0) info.Text("Інші гравці","note legend others");
            if(mapHelp && host.Packs.Exists(host.Mine)) info.Text("Ваші речі","note legend goods");
            if(host.NextStep is {} step && host.StepSpot() is {} spotTo) Push(quick,"chip small on",()=>GoTo(spotTo,"Шлях"),"Шлях");
            if(mapHelp) info.Text("Володіння: сірі у ватаг, зелені ваші, золоті престоли","note");
            if(mapHelp) info.Text("Торговий віз","note legend").style.borderLeftColor=new Color(.85f,.6f,.12f);
            if(mapHelp) info.Text("Застави Війська","note legend host-fort");
            if(mapHelp) info.Text("Застави Речі Посполитої","note legend crown-fort");
            if(mapHelp) foreach(var r in host.Realms) info.Text($"Громада «{r.name}»","note legend").style.borderLeftColor=host.ColorOf(r);
            Push(info.Box("row quick",true),"chip small"+(mapHelp?" on":""),()=>{ mapHelp=!mapHelp; drawn=0; },"Що означають позначки");
            var target=info.Text("Місце доручення","note legend errand");
            var alarm=info.Text("Напад розбійників","note legend raid");
            var rulers=info.Box("row quick",true);
            Push(rulers,"chip small",()=>GoTo(host.Crowned?host.Crowned.transform.position:host.Within(0,20.5f),"Король"),"Король");
            void Guide(string role,string title){
                var person=Array.Find(host.folk,n=>n && n.craft==role);
                if(person)Push(rulers,"chip small",()=>GoTo(person.transform.position,person.called),title);
            }
            Guide("гетьман","Гетьман");Guide("цар московський","Цар");Guide("кримський хан","Хан");Guide("кошовий отаман","Кошовий");
            info.Text("Найближчі місця","subtitle spaced").Show(!mapHelp);
            var near=new Button[4];
            var spots=new Lands.Place[near.Length];
            for(int i=0;i<near.Length;i++) { int n0=i; near[i]=Push(info,"note near near-go",()=>{ if(spots[n0]!=null) GoTo(new Vector3(spots[n0].at.x,0,spots[n0].at.y),spots[n0].name); }); near[i].Show(!mapHelp); }
            info.Box("grow",true);
            info.Text(host.HomeLot<0 && !host.Visiting?"Червоним обведено ділянки. На вільних оселяються гравці, які приходять у ваш світ.":!host.Settled?"Червоним обведено ділянки. Станьте на вільну у своїй країні й натисніть ‹E›, щоб оселитися. За річкою на схід земля Речі Посполитої.":"На вашій ділянці можна будувати, майструвати й сіяти.","note");

            var folk=host.Household;
            var kin=Array.ConvertAll(folk,_=>Mark("kin"));
            var friends=new List<(VisualElement dot,Label name)>();
            var hunts=new List<VisualElement>();
            var goods=Mark("goods");
            var fire=Mark("raid");
            var post=Mark("flag");
            var me=paper.Add(new MapArrow(),"me");
            var sorted=new List<Lands.Place>(land.places);
            void Now()
            {
                var man=host.Outer(host.player.transform.position);
                Set(me,man);
                wagon.Show(host.Wagon && host.Wagon.gameObject.activeSelf); if(host.Wagon) Set(wagon,host.Wagon.transform.position);
                me.style.rotate=new Rotate(host.player.transform.eulerAngles.y);
                for(int i=0;i<kin.Length;i++) Set(kin[i],host.Outer(folk[i].transform.position));
                while(friends.Count<host.Company.Count) friends.Add((Mark("others"),paper.Text("","friend-name")));
                for(int i=0;i<friends.Count;i++)
                {
                    bool on=i<host.Company.Count && host.Company[i].who;
                    friends[i].dot.Show(on);
                    friends[i].name.Show(on);
                    if(!on) continue;
                    Set(friends[i].dot,host.Company[i].who.position);
                    Set(friends[i].name,host.Company[i].who.position);
                    friends[i].name.Set(host.Company[i].name);
                }
                var mine=host.Packs.Find(host.Mine);
                goods.Show(mine);
                if(mine) Set(goods,mine.transform.position);
                bool led=Flagged;
                post.Show(led);
                if(led) Set(post,BoundFor);
                stop.Show(led);
                heading.Set(led?$"Навігатор:  {Bound},  {Metres(Distance)}. Клацніть на прапорець, щоб прибрати":"Клацніть місце на карті, і навігатор поведе туди");
                line.MarkDirtyRepaint();
                int n=0;
                foreach(var q in host.Quests)
                {
                    if(!q.taken || host.Whereto(q) is not {} spot) continue;
                    if(n==hunts.Count) { hunts.Add(Mark("errand")); hunts[n].SendToBack(); }
                    Set(hunts[n++],spot);
                }
                for(int i=0;i<hunts.Count;i++) hunts[i].Show(i<n);
                target.Show(n>0);
                alarm.Show(host.Raiding);
                fire.Show(host.Raiding);
                if(host.Raiding) Set(fire,host.Hearth(host.RaidLot).transform.position);
                var place=land.At(man);
                here.Set(place?.name ?? "Відкритий край");
                bool settled=host.Abode>=0;
                var back=(settled?Lands.IsRoom(host.Abode)?new Vector2(host.Porch(host.Abode).x,host.Porch(host.Abode).z):land.At(host.Abode).at:Vector2.zero)-new Vector2(man.x,man.z);
                float home=back.magnitude;
                way.Set(settled && land.LotAt(man) is var here0 && here0>=0 && host.Taken(here0) && host.Ours(host.HolderOf(here0)) || !settled && !host.Visiting && home<30?"Ви вдома":$"До {(settled?"вашої садиби":"хутора")} {Mathf.RoundToInt(home/10)*10} м, на {Compass(back)}");
                sorted.Sort((a,b)=>Gap(a).CompareTo(Gap(b)));
                for(int i=0,k=0;i<sorted.Count && k<near.Length;i++)
                {
                    if(sorted[i]==place) continue;
                    var to=sorted[i].at-new Vector2(man.x,man.z);
    spots[k]=sorted[i];
                    near[k++].Set($"{sorted[i].name}  {Mathf.RoundToInt(to.magnitude/10)*10} м, {Compass(to)}");
                }
                float Gap(Lands.Place p)=>(p.at-new Vector2(man.x,man.z)).sqrMagnitude;
            }
            live.Add(Now);
        }

        // A short sign under the top edge, once for every visit.
        void WatchPlace()
        {
            if(!host.land) return;
            if(Shown!=Panel.Map) mapEye=null;
            arrival??=chrome.Text("","arrival");
            var place=host.land.At(host.player.transform.position);
            if(place!=entered)
            {
                bool first=entered==null && Time.timeSinceLevelLoad<5;
                entered=place;
                var e=place==null?null:host.EstateAt(Array.FindIndex(host.land.lots,l=>l.name==place.name));
                if(place!=null && !first) { arrival.Set(e==null?place.side!=Side.Host?place.name+"  •  "+Labels.Name(place.side):place.name:host.Ours(e.Lot)?"Ваша садиба":place.name+"  •  "+e.Name); arrivalUntil=Time.unscaledTime+3.2f; }
            }
            if(House.Within!=visited) { visited=House.Within; if(visited) { int pomp=host.Pomp(visited.Lot); var called=visited.Called; if(pomp>0) called=(called==null?"":called+"  •  ")+Luxury62.Title(pomp)+$"  •  пишність {pomp}"; if(called!=null) { arrival.Set(called); arrivalUntil=Time.unscaledTime+(pomp>0?3.5f:2.5f); } } }
            arrival.EnableInClassList("shown",Time.unscaledTime<arrivalUntil && !Busy);
            var man=host.player.transform.position;
            bool end=!Lands.Beyond(man) && Mathf.Max(Mathf.Abs(man.x),Mathf.Abs(man.z))>host.land.half-3;
            if(end && !atEnd) host.Report("Далі шлях веде до інших країв. Туди ще не дійти");
            atEnd=end;
        }
    }

    // Where the player stands and looks.
    sealed class MapArrow : VisualElement
    {
        public MapArrow() { pickingMode=PickingMode.Ignore; generateVisualContent+=Draw; }
        void Draw(MeshGenerationContext c)
        {
            var p=c.painter2D;
            float w=contentRect.width, h=contentRect.height;
            p.fillColor=new Color(.78f,.22f,.16f);
            p.strokeColor=new Color(1,.97f,.9f);
            p.lineWidth=2.5f;
            p.lineJoin=LineJoin.Round;
            p.BeginPath();
            p.MoveTo(new Vector2(w/2,1));
            p.LineTo(new Vector2(w-3,h-2));
            p.LineTo(new Vector2(w/2,h*.74f));
            p.LineTo(new Vector2(3,h-2));
            p.ClosePath();
            p.Fill();
            p.Stroke();
        }
    }
}
