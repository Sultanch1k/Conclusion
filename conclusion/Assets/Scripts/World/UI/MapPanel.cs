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
        float arrivalUntil;
        bool atEnd;

        static string Compass(Vector2 way)=>Lands.Side(way);

        // The names of two lots side by side would lie on each other: one goes up and the other down.
        void Lift(VisualElement name,int lot)
        {
            if(lot<0) return;
            Vector2 Of(int i) { var at=host.land.lots[i].at; return host.land.OnChart(new Vector3(at.x,0,at.y)); }
            var mine=Of(lot);
            float up=0;
            for(int i=0;i<host.land.lots.Length;i++)
            {
                var gap=(Of(i)-mine)*Paper;
                if(i!=lot && Mathf.Abs(gap.x)<104 && Mathf.Abs(gap.y)<34) up+=(34-Mathf.Abs(gap.y))/2*(gap.y<0 || gap.y==0 && i<lot?1:-1);
            }
            name.style.top=name.style.top.value.value-up;
        }

        void DrawMap()
        {
            var land=host.land;
            if(!land) { page.Text("Карти ще немає.","note"); return; }
            var row=page.Box("row columns",true);
            var paper=row.Box("paper");
            paper.style.backgroundImage=land.chart;
            paper.RegisterCallback<PointerDownEvent>(e=>{ if(e.button==1 || Flagged && OnFlag(e.localPosition)) GoNowhere(); else if(e.button==0) PickOnMap(e.localPosition); });
            paper.Add(new RouteLine(()=>WayKnown?route:null,p=>{ var c=land.OnChart(p); return new Vector2(c.x*Paper,(1-c.y)*Paper); }),"route");
            var line=paper.Q(className:"route");
            VisualElement Mark(string classes) => paper.Box("mark "+classes,true);
            void Set(VisualElement e,Vector3 at) { var p=land.OnChart(at); e.style.left=p.x*Paper; e.style.top=(1-p.y)*Paper; }
            foreach(var p in land.places)
            {
                if(!p.chart) continue;
                int lot=Array.FindIndex(land.lots,x=>x.name==p.name);
                var e=host.EstateAt(lot);
                bool own=lot>=0 && host.Ours(lot);
                var l=paper.Text(e==null?p.name:p.name+"\n"+(own?"Ви":e.Name),"place-name"+(lot<0?"":own?" home":e==null?" lot":" taken"));
                Set(l,new Vector3(p.at.x,0,p.at.y));
                Lift(l,lot);
                // Names at the rim stay on the paper.
                l.RegisterCallback<GeometryChangedEvent>(_=>{ float w=l.layout.width/2+6; l.style.left=Mathf.Clamp(land.OnChart(new Vector3(p.at.x,0,p.at.y)).x*Paper,w,Paper-w); });
            }

            // The three posts, in the colours of those who hold them.
            for(int i=0;i<host.farm.war.posts.Length;i++)
            {
                var p=host.farm.war.posts[i];
                var fort=Mark("fort"+(host.HolderOf(p)==Side.Crown?" crown":""));
                if(host.HolderOf(p)==Side.Free && host.RealmNamed(host.RealmHolding(p)) is {} free) fort.style.backgroundColor=host.ColorOf(free);
                Set(fort,host.SpotOf(p));
                Set(paper.Text(p.name,"place-name fort-name"),host.SpotOf(p)+Vector3.back*11);
            }
            // The banners of the communities, large where the head lives.
            foreach(var r in host.Realms)
                foreach(int lot in r.lots)
                {
                    var flag=Mark("banner-dot"+(lot==r.lot?" seat":""));
                    flag.style.backgroundColor=host.ColorOf(r);
                    Set(flag,host.BannerOf(lot));
                }
            var info=row.Box("map-info",true);
            var here=info.Text("","subtitle");
            var way=info.Text("","note");
            var heading=info.Text("","note dark heading");
            var quick=info.Box("row quick",true);
            if(HomeSpot() is {} home0) Push(quick,"chip small",()=>GoTo(home0,"Додому"),"Додому");
            if(host.trader) Push(quick,"chip small",()=>GoTo(host.trader.access.position,"Ринок"),"На ринок");
            var stop=Push(quick,"chip small",GoNowhere,"Прибрати позначку");
            info.Text("Ваше місце","note legend mine");
            if(host.Household.Length>0) info.Text("Ваша родина","note legend kin");
            if(host.Company.Count>0) info.Text("Інші гравці","note legend others");
            if(host.Packs.Exists(host.Mine)) info.Text("Ваші речі","note legend goods");
            info.Text("Застави Війська","note legend host-fort");
            info.Text("Застави Речі Посполитої","note legend crown-fort");
            foreach(var r in host.Realms) info.Text($"Громада «{r.name}»","note legend").style.borderLeftColor=host.ColorOf(r);
            var target=info.Text("Місце доручення","note legend errand");
            var alarm=info.Text("Напад розбійників","note legend raid");
            info.Text("Найближчі місця","subtitle spaced");
            var near=new Button[6];
            var spots=new Lands.Place[near.Length];
            for(int i=0;i<near.Length;i++) { int n0=i; near[i]=Push(info,"note near near-go",()=>{ if(spots[n0]!=null) GoTo(new Vector3(spots[n0].at.x,0,spots[n0].at.y),spots[n0].name); }); }
            info.Box("grow",true);
            info.Text(host.HomeLot<0 && !host.Visiting?"Червоним обведено ділянки. На вільних оселяються гравці, які приходять у ваш світ.":!host.Settled?"Червоним обведено ділянки. Станьте на вільну у своїй країні й натисніть E, щоб оселитися. За річкою на схід земля Речі Посполитої.":"На вашій ділянці можна будувати, майструвати й сіяти.","note");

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
                var man=host.player.transform.position;
                Set(me,man);
                me.style.rotate=new Rotate(host.player.transform.eulerAngles.y);
                for(int i=0;i<kin.Length;i++) Set(kin[i],folk[i].transform.position);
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
                var back=(settled?land.lots[host.Abode].at:Vector2.zero)-new Vector2(man.x,man.z);
                float home=back.magnitude;
                way.Set(settled && host.Ours(land.LotAt(man)) || !settled && !host.Visiting && home<30?"Ви вдома":$"До {(settled?"вашої садиби":"хутора")} {Mathf.RoundToInt(home/10)*10} м, на {Compass(back)}");
                sorted.Sort((a,b)=>Gap(a).CompareTo(Gap(b)));
                for(int i=0,k=0;i<sorted.Count && k<near.Length;i++)
                {
                    if(sorted[i]==place) continue;
                    var to=sorted[i].at-new Vector2(man.x,man.z);
    spots[k]=sorted[i];
                    near[k++].text=string.Concat($"{sorted[i].name}  {Mathf.RoundToInt(to.magnitude/10)*10} м, {Compass(to)}");
                }
                float Gap(Lands.Place p)=>(p.at-new Vector2(man.x,man.z)).sqrMagnitude;
            }
            live.Add(Now);
        }

        // A short sign under the top edge, once for every visit.
        void WatchPlace()
        {
            if(!host.land) return;
            arrival??=chrome.Text("","arrival");
            var place=host.land.At(host.player.transform.position);
            if(place!=entered)
            {
                bool first=entered==null && Time.timeSinceLevelLoad<5;
                entered=place;
                var e=place==null?null:host.EstateAt(Array.FindIndex(host.land.lots,l=>l.name==place.name));
                if(place!=null && !first) { arrival.Set(e==null?place.side==Side.Crown?place.name+"  •  "+Labels.Name(place.side):place.name:host.Ours(e.Lot)?"Ваша садиба":place.name+"  •  "+e.Name); arrivalUntil=Time.unscaledTime+3.2f; }
            }
            arrival.EnableInClassList("shown",Time.unscaledTime<arrivalUntil && !Busy);
            var man=host.player.transform.position;
            bool end=Mathf.Max(Mathf.Abs(man.x),Mathf.Abs(man.z))>host.land.half-3;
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
