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

        static string Side(Vector2 way)
        {
            string[] names={"північ","північний схід","схід","південний схід","південь","південний захід","захід","північний захід"};
            return names[Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(way.x,way.y)*Mathf.Rad2Deg,360)/45)%8];
        }

        void DrawMap()
        {
            var land=host.land;
            if(!land) { page.Text("Карти ще немає.","note"); return; }
            var row=page.Box("row columns",true);
            var paper=row.Box("paper",true);
            paper.style.backgroundImage=land.chart;
            VisualElement Mark(string classes) => paper.Box("mark "+classes,true);
            void Set(VisualElement e,Vector3 at) { var p=land.OnChart(at); e.style.left=p.x*Paper; e.style.top=(1-p.y)*Paper; }
            foreach(var p in land.places)
            {
                if(!p.chart) continue;
                int lot=Array.FindIndex(land.lots,x=>x.name==p.name);
                var e=host.EstateAt(lot);
                bool own=host.Visiting && lot>=0 && host.Ours(lot);
                var l=paper.Text(e==null?p.name:p.name+"\n"+(own?"Ви":e.Name),"place-name"+(lot<0?"":own?" home":e==null?" lot":" taken"));
                Set(l,new Vector3(p.at.x,0,p.at.y));
                // Names at the rim stay on the paper.
                l.RegisterCallback<GeometryChangedEvent>(_=>{ float w=l.layout.width/2+6; l.style.left=Mathf.Clamp(land.OnChart(new Vector3(p.at.x,0,p.at.y)).x*Paper,w,Paper-w); });
            }

            var info=row.Box("map-info",true);
            var here=info.Text("","subtitle");
            var way=info.Text("","note");
            info.Text("Ваше місце","note legend mine");
            if(host.Household.Length>0) info.Text("Ваша родина","note legend kin");
            if(host.Company.Count>0) info.Text("Інші гравці","note legend others");
            if(host.Packs.Exists(host.Mine)) info.Text("Ваші речі","note legend goods");
            var target=info.Text("Місце доручення","note legend errand");
            var alarm=info.Text("Напад розбійників","note legend raid");
            info.Text("Найближчі місця","subtitle spaced");
            var near=new Label[6];
            for(int i=0;i<near.Length;i++) near[i]=info.Text("","note near");
            info.Box("grow",true);
            info.Text(!host.Visiting?"Червоним обведено ділянки. На вільних оселяються гравці, які приходять у ваш світ.":!host.Settled?"Червоним обведено ділянки. Станьте на вільну й натисніть E, щоб оселитися.":"На вашій ділянці можна будувати, майструвати й сіяти.","note");

            var folk=host.Household;
            var kin=Array.ConvertAll(folk,_=>Mark("kin"));
            var friends=new List<(VisualElement dot,Label name)>();
            var hunts=new List<VisualElement>();
            var goods=Mark("goods");
            var fire=Mark("raid");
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
                int n=0;
                foreach(var q in host.Quests)
                {
                    if(!q.taken || !q.Far || q.have>=q.need) continue;
                    if(n==hunts.Count) { hunts.Add(Mark("errand")); hunts[n].SendToBack(); }
                    Set(hunts[n++],q.at);
                }
                for(int i=0;i<hunts.Count;i++) hunts[i].Show(i<n);
                target.Show(n>0);
                alarm.Show(host.Raiding);
                fire.Show(host.Raiding);
                if(host.Raiding) Set(fire,host.Hearth(host.RaidLot).transform.position);
                var place=land.At(man);
                here.Set(place?.name ?? "Відкритий край");
                bool settled=host.Visiting && host.Settled;
                var back=(settled?land.lots[host.MyLot].at:Vector2.zero)-new Vector2(man.x,man.z);
                float home=back.magnitude;
                way.Set(settled && host.Ours(land.LotAt(man)) || !host.Visiting && home<30?"Ви вдома":$"До {(settled?"вашої садиби":"хутора")} {Mathf.RoundToInt(home/10)*10} м, на {Side(back)}");
                sorted.Sort((a,b)=>Gap(a).CompareTo(Gap(b)));
                for(int i=0,k=0;i<sorted.Count && k<near.Length;i++)
                {
                    if(sorted[i]==place) continue;
                    var to=sorted[i].at-new Vector2(man.x,man.z);
                    near[k++].Set($"{sorted[i].name}  {Mathf.RoundToInt(to.magnitude/10)*10} м, {Side(to)}");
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
                if(place!=null && !first) { arrival.Set(e==null?place.name:host.Visiting && host.Ours(e.Lot)?"Ваша садиба":place.name+"  •  "+e.Name); arrivalUntil=Time.unscaledTime+3.2f; }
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
