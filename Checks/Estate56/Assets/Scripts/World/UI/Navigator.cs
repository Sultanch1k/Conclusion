using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    // The way over the ground to one spot. Unity gives up on long paths, so the country is cut into squares here:
    // the search spreads from the goal, and wherever a man then stands, he knows the next square on the way to it.
    sealed class Wayfinder
    {
        const float Cell=3;
        const byte Unknown=0, Blocked=1, Open=2;
        readonly float half;
        readonly int side;
        readonly byte[] state;
        readonly Vector3[] ground;
        readonly float[] cost;
        readonly int[] next;
        readonly bool[] done;
        readonly List<(float cost,int at)> heap=new();
        readonly System.Diagnostics.Stopwatch watch=new();
        Vector3 goal;
        bool seeded;

        public Wayfinder(float half)
        {
            this.half=half;
            side=Mathf.CeilToInt(half*2/Cell);
            state=new byte[side*side]; ground=new Vector3[side*side]; cost=new float[side*side]; next=new int[side*side]; done=new bool[side*side];
        }
        int At(Vector3 p)=>Mathf.Clamp((int)((p.x+half)/Cell),0,side-1)+side*Mathf.Clamp((int)((p.z+half)/Cell),0,side-1);
        bool Walkable(int i,Lands land)
        {
            if(state[i]!=Unknown) return state[i]==Open;
            var p=land.Rest(new Vector3((i%side+.5f)*Cell-half,0,(i/side+.5f)*Cell-half));
            bool on=NavMesh.SamplePosition(p,out var hit,2.2f,NavMesh.AllAreas) && new Vector2(hit.position.x-p.x,hit.position.z-p.z).sqrMagnitude<2;
            if(on) ground[i]=hit.position;
            state[i]=on?Open:Blocked;
            return on;
        }
        // The nearest square a man can stand on.
        int Near(Vector3 p,Lands land,int reach)
        {
            int c=At(p), best=-1;
            float least=float.MaxValue;
            for(int r=0;r<=reach && best<0;r++)
                for(int y=-r;y<=r;y++) for(int x=-r;x<=r;x++)
                {
                    if(Mathf.Max(Mathf.Abs(x),Mathf.Abs(y))!=r) continue;
                    int cx=c%side+x, cy=c/side+y;
                    if(cx<0 || cy<0 || cx>=side || cy>=side || !Walkable(cx+cy*side,land)) continue;
                    float d=(ground[cx+cy*side]-p).sqrMagnitude;
                    if(d<least) { least=d; best=cx+cy*side; }
                }
            return best;
        }
        int Known(Vector3 p)
        {
            int c=At(p), best=-1;
            float least=float.MaxValue;
            for(int y=-6;y<=6;y++) for(int x=-6;x<=6;x++)
            {
                int cx=c%side+x, cy=c/side+y;
                if(cx<0 || cy<0 || cx>=side || cy>=side || !done[cx+cy*side]) continue;
                float d=(ground[cx+cy*side]-p).sqrMagnitude;
                if(d<least) { least=d; best=cx+cy*side; }
            }
            return best;
        }
        public void Aim(Vector3 to)
        {
            goal=to;
            seeded=false;
            heap.Clear();
            Array.Clear(done,0,done.Length);
            // Fences and houses appear, so the ground is looked at anew.
            Array.Clear(state,0,state.Length);
            for(int i=0;i<cost.Length;i++) { cost[i]=float.PositiveInfinity; next[i]=-1; }
        }
        // Spreads for a moment. True when the man's square is reached and the way is known.
        public bool Reach(Vector3 man,Lands land,List<Vector3> way,out float length)
        {
            length=0;
            if(!seeded)
            {
                seeded=true;
                // The nearest square may be the top of a mound or a yard without a gate, so its whole neighbourhood is a goal too.
                int g=Near(goal,land,12);
                if(g>=0)
                {
                    int ring=Mathf.Max(Mathf.Abs(g%side-At(goal)%side),Mathf.Abs(g/side-At(goal)/side))+4, c=At(goal);
                    for(int y=-ring;y<=ring;y++) for(int x=-ring;x<=ring;x++)
                    {
                        int cx=c%side+x, cy=c/side+y;
                        if(cx<0 || cy<0 || cx>=side || cy>=side) continue;
                        int n=cx+cy*side;
                        if(!Walkable(n,land)) continue;
                        // Going round is always better than giving up in front of a wall.
                        cost[n]=n==g?0:30+4*Vector3.Distance(ground[n],goal);
                        Push(cost[n],n);
                    }
                }
            }
            int me=Near(man,land,3);
            if(me<0) return false;
            watch.Restart();
            while(!done[me] && heap.Count>0 && watch.Elapsed.TotalMilliseconds<1.5)
            {
                var (c,i)=Pop();
                if(done[i] || c>cost[i]) continue;
                done[i]=true;
                for(int y=-1;y<=1;y++) for(int x=-1;x<=1;x++)
                {
                    int cx=i%side+x, cy=i/side+y;
                    if(x==0 && y==0 || cx<0 || cy<0 || cx>=side || cy>=side) continue;
                    int n=cx+cy*side;
                    if(done[n] || !Walkable(n,land)) continue;
                    float sum=c+Vector3.Distance(ground[i],ground[n]);
                    if(sum>=cost[n] || NavMesh.Raycast(ground[n],ground[i],out _,NavMesh.AllAreas)) continue;
                    cost[n]=sum;
                    next[n]=i;
                    Push(sum,n);
                }
            }
            // He may stand in a house or behind a fence, where the squares do not meet. Then the nearest one that knows the way will do.
            if(!done[me] && heap.Count==0) me=Known(man);
            if(me<0 || !done[me]) return false;
            way.Clear();
            way.Add(man);
            // Of the squares he can walk straight to, the one from which the whole way is the shortest. So the way never leads back to the middle of his own square.
            var feet=NavMesh.SamplePosition(man,out var spot,1.5f,NavMesh.AllAreas)?spot.position:man;
            float shortest=float.MaxValue;
            int own=At(man);
            for(int y=-2;y<=2;y++) for(int x=-2;x<=2;x++)
            {
                int cx=own%side+x, cy=own/side+y;
                if(cx<0 || cy<0 || cx>=side || cy>=side) continue;
                int n=cx+cy*side;
                if(!done[n]) continue;
                float sum=cost[n]+Vector3.Distance(feet,ground[n]);
                if(sum>=shortest || NavMesh.Raycast(feet,ground[n],out _,NavMesh.AllAreas)) continue;
                shortest=sum;
                me=n;
            }
            // Counted over the squares, so that the number only falls while he walks. Squares make a way a little longer than it is.
            length=.95f*(shortest<float.MaxValue?shortest:cost[me]+Vector3.Distance(feet,ground[me]));
            way.Add(ground[me]);
            for(int k=0,i=me;k<12 && next[i]>=0;k++)
            {
                i=next[i];
                if(!NavMesh.Raycast(feet,ground[i],out _,NavMesh.AllAreas)) { me=i; way[1]=ground[i]; }
            }
            // Straight on as far as nothing stands between.
            int from=me;
            while(from>=0)
            {
                int far=from;
                for(int k=0,i=from;k<9 && next[i]>=0;k++)
                {
                    i=next[i];
                    if(!NavMesh.Raycast(way[^1],ground[i],out _,NavMesh.AllAreas)) far=i;
                }
                if(far==from) far=next[from];
                if(far<0) break;
                way.Add(ground[far]);
                from=far;
            }
            var last=way[^1];
            length+=new Vector2(goal.x-last.x,goal.z-last.z).magnitude;
            return true;
        }
        // Everything within reach of the goal has been looked at and the man is not there.
        public bool Lost=>seeded && heap.Count==0;

        void Push(float c,int i)
        {
            heap.Add((c,i));
            for(int k=heap.Count-1;k>0;)
            {
                int up=(k-1)/2;
                if(heap[up].cost<=heap[k].cost) break;
                (heap[up],heap[k])=(heap[k],heap[up]);
                k=up;
            }
        }
        (float cost,int at) Pop()
        {
            var top=heap[0];
            heap[0]=heap[^1];
            heap.RemoveAt(heap.Count-1);
            for(int k=0;;)
            {
                int a=k*2+1, b=a+1, least=k;
                if(a<heap.Count && heap[a].cost<heap[least].cost) least=a;
                if(b<heap.Count && heap[b].cost<heap[least].cost) least=b;
                if(least==k) return top;
                (heap[k],heap[least])=(heap[least],heap[k]);
                k=least;
            }
        }
    }

    // The way drawn over a map.
    sealed class RouteLine : VisualElement
    {
        readonly Func<List<Vector3>> way;
        readonly Func<Vector3,Vector2> on;
        public RouteLine(Func<List<Vector3>> way,Func<Vector3,Vector2> on)
        {
            this.way=way; this.on=on;
            pickingMode=PickingMode.Ignore;
            style.position=Position.Absolute;
            style.left=0; style.top=0; style.right=0; style.bottom=0;
            generateVisualContent+=Draw;
        }
        void Draw(MeshGenerationContext c)
        {
            var list=way();
            if(list==null || list.Count<2) return;
            var p=c.painter2D;
            p.lineJoin=LineJoin.Round;
            p.lineCap=LineCap.Round;
            void Line(float wide,Color tone)
            {
                p.lineWidth=wide;
                p.strokeColor=tone;
                p.BeginPath();
                p.MoveTo(on(list[0]));
                for(int i=1;i<list.Count;i++) p.LineTo(on(list[i]));
                p.Stroke();
            }
            Line(7,new Color(.16f,.1f,.05f,.55f));
            Line(4,new Color(1,.78f,.24f));
        }
    }

    // Always on the screen: a small map around the hero, the place he goes to, how far it is and which way to turn.
    public sealed partial class GameHud
    {
        const float Glass=188, Zoom=1.6f, There=7;
        public enum Guide { None, Home, Errand, Goods, Alarm, Chosen }
        VisualElement compass, sheet, needle, glassMe, flag, glassHome;
        MapArrow turn;
        RouteLine glassLine;
        Label bound, stretch;
        Button leave;
        readonly List<VisualElement> glassMarks=new(), trail=new();
        readonly List<Vector3> route=new();
        Wayfinder finder;
        Vector3? chosenSpot;
        string chosenName="";
        Vector3 aimed;
        float wayLength, nextLook;
        bool wayKnown, aimedOnce;

        public Guide Leading { get; private set; }
        public string Bound { get; private set; }="";
        public Vector3 BoundFor { get; private set; }
        // Metres on foot, or in a straight line until the way is found.
        public float Distance { get; private set; }
        public bool WayKnown=>wayKnown;
        public IReadOnlyList<Vector3> Route=>route;

        public void GoTo(Vector3 at,string name)
        {
            chosenSpot=host.land?host.land.Rest(at):at;
            chosenName=name;
            Sound(kit.sounds.click);
        }
        // Takes the flag off the map, whoever has put it there: the hero, an errand or a call for help. The next thing on the list takes its place.
        public void GoNowhere()
        {
            if(chosenSpot!=null) chosenSpot=null;
            else if(Flagged) hushed.Add(cause);
            else return;
            Sound(kit.sounds.close);
        }
        // What he does not want to be led to any more, and what leads him now.
        readonly HashSet<string> hushed=new();
        string cause="";
        public bool Flagged=>Leading is not (Guide.None or Guide.Home);
        bool Wanted(string why) { cause=why; return !hushed.Contains(why); }
        bool OnFlag(Vector2 on)
        {
            return Vector2.Distance(on,OnPaper(BoundFor))<15;
        }

        // What the hero himself has chosen comes first, then what cannot wait, then the errand, then home.
        internal bool Mark59(out Vector3 at,out string name){ bool any=Whereto(out at,out name,out _); at=host.Through(at); return any; }
        internal void Pick59(Item i) { chosen=i; chosenInBag=false; drawn=0; }
        bool Whereto(out Vector3 at,out string name,out Guide lead)
        {
            at=default; name=""; lead=Guide.None;
            if(host.Hero.Stable.course>=0 && host.RiderSpot(out name) is {} gate) { at=gate; lead=Guide.Errand; return true; }
            if(chosenSpot is {} own) { at=own; name=chosenName; lead=Guide.Chosen; return true; }
            bool raid=host.Abode>=0 && host.RaidOn(host.Abode);
            if(!raid) hushed.Remove("raid");
            if(raid && Wanted("raid")) { at=host.Hearth(host.Abode).access.position; name="Напад на садибу"; lead=Guide.Alarm; return true; }
            var lost=host.Packs.Find(host.Mine);
            if(!lost) hushed.Remove("goods");
            if(lost && Wanted("goods")) { at=lost.transform.position; name="Ваші речі"; lead=Guide.Goods; return true; }
            bool march=WarGuide(out at,out name);
            if(!march) hushed.RemoveWhere(x=>x.StartsWith("war"));
            // The last days of a right come before everything that can wait.
            if(Pressing56 && TaxSpot() is {} soon && Wanted("tax")) { at=soon; name="Каса: сплатити "+Owed56; lead=Guide.Goods; return true; }
            if(march && Wanted("war"+name)) { lead=Guide.Errand; return true; }
            // A case begun by his own hand goes before the lessons, but a letter in the bag goes before the case.
            if(host.Hero.Stable.letter==0 && host.CaseSpot(out var old) is {} trace && Wanted("case"+host.Hero.Stable.cases.active+old)) { at=trace; name=old; lead=Guide.Errand; return true; }
            if(host.Hero.Stable.letter==0 && host.OwnSpot() is {} steed && Wanted("own"+host.Hero.Stable.own)) { at=steed; name="Перший кінь"; lead=Guide.Errand; return true; }
            if(host.Hero.Stable.letter==0 && host.TaleNow is {} tale && (!host.Visiting || host.Settled) && host.TaleSpot() is {} told && Wanted("tale"+host.MyTale.step)) { at=told; name=HamletServer.taleParts[tale.part].seal; lead=Guide.Errand; return true; }
            if(host.RiderSpot(out var road) is {} rider && Wanted("ride"+road)) { at=rider; name=road; lead=Guide.Errand; return true; }
            foreach(var q in host.Quests) if(q.taken && host.Whereto(q) is {} spot && Wanted(q.id)) { at=spot; name=QuestTitle(q); lead=Guide.Errand; return true; }
            if(TaxSpot() is {} till && Wanted("tax")) { at=till; name="Каса: сплатити "+Owed56; lead=Guide.Errand; return true; }
            if(HomeSpot() is {} home) { at=home; name="Додому"; lead=Guide.Home; return true; }
            return false;
        }
        Vector3? HomeSpot()
        {
            if(host.Abode>=0 && host.land && Lands.IsRoom(host.Abode)) return host.Outer(Lands.CellOf(host.Abode));
            if(host.Abode>=0 && host.land && host.land.At(host.Abode) is {} g) { return host.land.Rest(new Vector3(g.at.x,0,g.at.y)); }
            return host.Visiting?null:host.Pantry.access.position;
        }
        // One number for one place: while the navigator leads there, the card and the sign over it say the length of the road, not of the straight line.
        float Way67(Vector3 to) { float straight=Vector3.Distance(to,host.player.transform.position); return Flagged && new Vector2(BoundFor.x-to.x,BoundFor.z-to.z).sqrMagnitude<64?Distance:straight; }
        static string Metres(float d)=>d<100?Mathf.RoundToInt(d)+" м":d<1000?Mathf.RoundToInt(d/10)*10+" м":(d/1000).ToString("0.0")+" км";

        void BuildNavigator()
        {
            compass=chrome.Box("compass",true);
            var glass=Push(compass,"glass",()=>Toggle(Panel.Map),null,kit.sounds.open);
            sheet=glass.Box("glass-sheet",true);
            float size=host.land.chartSize*Zoom;
            sheet.style.width=size; sheet.style.height=size;
            sheet.style.backgroundImage=host.land.chart;
            Vector2 On(Vector3 p) { var c=host.land.OnChart(p); return new Vector2(c.x*size,(1-c.y)*size); }
            glassLine=sheet.Add(new RouteLine(()=>wayKnown && Leading!=Guide.Home?route:null,On),"");
            glassHome=glass.Icon(kit.Of("b_House") ?? kit.Of("a_Build"),"glass-home");
            flag=glass.Box("mark flag",true);
            glassMe=glass.Add(new MapArrow(),"me glass-me");
            glass.Text(Preferences.Sign(KeyAct.Map),"key glass-key");
            glass.Text("Пн","glass-north");
            var strip=compass.Box("strip",true);
            needle=strip.Box("needle",true);
            turn=needle.Add(new MapArrow(),"turn");
            var words=strip.Box("grow",true);
            bound=words.Text("","bound");
            stretch=words.Text("","stretch"); words.pickingMode=PickingMode.Position; words.RegisterCallback<ClickEvent>(e=>{ if(player.Auto) player.Halt66(null); else if(Flagged && MayGo66) player.Start66(false); });
            leave=Push(strip,"strip-close",GoNowhere,"×",kit.sounds.close);
            for(int i=0;i<12;i++) { var d=world.Box("crumb",true); d.Show(false); trail.Add(d); }
        }

        void Navigate()
        {
            if(!host.land) return;
            if(compass==null) BuildNavigator();
            // In a room he is, for the map, at its door.
            if(host.StripRipe is {} corn) { host.StripRipe=null; if(chosenSpot==null) GoTo(corn,"Ваша смуга"); }
            bool roofed=Lands.Beyond(host.player.transform.position); var man=host.Outer(host.player.transform.position);
            bool any=Whereto(out var at,out var name,out var lead); var step59=host.Through(at); at=host.Outer(step59);
            Leading=lead;
            Bound=name;
            if(any)
            {
                // A hunted herd wanders: a few steps of the goal do not start the search anew.
                if(!aimedOnce || (at-aimed).sqrMagnitude>(lead==Guide.Chosen?1:64))
                {
                    finder??=new Wayfinder(host.land.half);
                    finder.Aim(at);
                    aimed=at;
                    aimedOnce=true;
                    wayKnown=false;
                    route.Clear();
                    nextLook=0;
                }
                BoundFor=at;
                if(Time.unscaledTime>=nextLook)
                {
                    bool found=finder.Reach(man,host.land,route,out float length);
                    if(found) { wayKnown=true; wayLength=length; nextLook=Time.unscaledTime+.25f; glassLine.MarkDirtyRepaint(); }
                    // He was carried home or has strayed far: the old way means nothing until the new one is found.
                    else if(wayKnown && (route[0]-man).sqrMagnitude>64) { wayKnown=false; route.Clear(); }
                    else if(finder.Lost) { wayKnown=false; nextLook=Time.unscaledTime+1; }
                }
                float straight=new Vector2(at.x-man.x,at.z-man.z).magnitude;
                Distance=roofed || straight<12?Vector3.Distance(step59,host.player.transform.position):wayKnown?Mathf.Max(straight,wayLength):straight;
                if(lead==Guide.Chosen && (straight<There || wayKnown && route.Count>1 && straight<24 && new Vector2(route[^1].x-man.x,route[^1].z-man.z).sqrMagnitude<9))
                {
                    host.Report("Ви на місці:  "+name);
                    Sound(kit.sounds.done);
                    chosenSpot=null;
                }
            }
            else { wayKnown=false; aimedOnce=false; route.Clear(); Distance=0; }

            var strip=needle.parent;
            bool near=lead==Guide.Home && Distance<30;
            strip.Show(any && !near);
            bound.Set(name);
            stretch.Set(player.Auto?Metres(Distance)+"  •  йде сам":Flagged && Distance>25?Metres(Distance)+(Pointing.Touch?"  •  іти":"  •  ‹X› іти"):Metres(Distance));
            leave.Show(Flagged);
            strip.EnableInClassList("alarm",lead==Guide.Alarm);
            // Straight up means straight ahead of the eyes.
            var to=roofed || any && (at-man).sqrMagnitude<144?step59-host.player.transform.position:(wayKnown?Ahead(man,6):at)-man;
            var eye=player.view.transform.eulerAngles.y;
            turn.style.rotate=new Rotate(Mathf.Atan2(to.x,to.z)*Mathf.Rad2Deg-eye);

            float size=host.land.chartSize*Zoom;
            Vector2 On(Vector3 p) { var c=host.land.OnChart(p); return new Vector2(c.x*size,(1-c.y)*size); }
            var mid=On(man);
            sheet.style.left=Glass/2-mid.x;
            sheet.style.top=Glass/2-mid.y;
            glassMe.style.rotate=new Rotate(host.player.transform.eulerAngles.y);
            // What lies farther than the glass shows is seen at its rim.
            void Pin(VisualElement e,Vector3 p,bool rim)
            {
                var off=On(p)-mid;
                float most=Glass/2-13;
                if(off.magnitude>most) { if(!rim) { e.Show(false); return; } off=off.normalized*most; }
                e.Show(true);
                e.style.left=Glass/2+off.x;
                e.style.top=Glass/2+off.y;
            }
            var house=HomeSpot();
            glassHome.Show(house!=null);
            if(house is {} h && lead!=Guide.Home) Pin(glassHome,h,true);
            flag.Show(any && !near);
            if(any && !near) Pin(flag,at,true);
            if(any && near || lead==Guide.Home) Pin(glassHome,at,true);
            if(lead==Guide.Home) flag.Show(false);
            int n=0;
            void Dot(string tone,Vector3 p,bool rim)
            {
                if(n==glassMarks.Count) glassMarks.Add(compass[0].Box("mark",true));
                var m=glassMarks[n++];
                m.EnableInClassList("kin",tone=="kin"); m.EnableInClassList("others",tone=="others"); m.EnableInClassList("goods",tone=="goods"); m.EnableInClassList("raid",tone=="raid");
                Pin(m,p,rim);
            }
            foreach(var r in host.Household) Dot("kin",r.transform.position,false);
            foreach(var c in host.Company) if(c.who) Dot("others",c.who.position,true);
            foreach(var b in host.Packs) if(host.Mine(b)) Dot("goods",b.transform.position,true);
            if(host.Raiding) Dot("raid",host.Hearth(host.RaidLot).transform.position,true);
            for(int i=n;i<glassMarks.Count;i++) glassMarks[i].Show(false);
            Crumbs(man);
        }

        // The point so many metres on along the way.
        Vector3 Ahead(Vector3 man,float metres)
        {
            var at=man;
            for(int i=1;i<route.Count;i++)
            {
                float step=Vector3.Distance(at,route[i]);
                if(step>=metres) return Vector3.Lerp(at,route[i],metres/step);
                metres-=step;
                at=route[i];
            }
            return route.Count>1?route[^1]:BoundFor;
        }
        // Golden crumbs on the ground for the next thirty metres. The way home is known without them.
        void Crumbs(Vector3 man)
        {
            bool on=wayKnown && Leading is not (Guide.Home or Guide.None) && !Busy && !Placing && !host.Drawing;
            var eye=player.view.transform.position;
            // Crumbs lie on the screen, not in the world, so none may be drawn over the hero himself.
            bool body=Project(man-Vector3.up*.1f,out var feet) & Project(man+Vector3.up*2.2f,out var crown);
            float tall=Mathf.Abs(feet.y-crown.y), wide=tall*.32f+14, middle=(feet.x+crown.x)/2;
            bool OnHero(Vector2 p)=>body && Mathf.Abs(p.x-middle)<wide && p.y>Mathf.Min(feet.y,crown.y)-16 && p.y<Mathf.Max(feet.y,crown.y)+8;
            for(int i=0;i<trail.Count;i++)
            {
                float off=3.5f+i*2.2f;
                var p=on && off<wayLength?host.land.Rest(Ahead(man,off))+Vector3.up*.12f:default;
                bool seen=on && off<wayLength && Project(p,out var at) && !OnHero(at) && !Physics.Linecast(eye,p+Vector3.up*.35f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                trail[i].Show(seen);
                if(!seen) continue;
                Project(p,out at);
                trail[i].style.left=at.x;
                trail[i].style.top=at.y;
                float size=Mathf.Clamp(230/Vector3.Distance(eye,p),9,26);
                trail[i].style.width=size;
                trail[i].style.height=size*.62f;
                trail[i].style.opacity=Mathf.Lerp(1,.35f,i/(float)trail.Count);
            }
        }

        // A click on the big map. A name beside the finger is meant, not the bare field.
        void PickOnMap(Vector2 on)
        {
            var land=host.land;
            float per=land.chartSize/Paper/viewZoom;
            var spot=Under(on);
            Lands.Place best=null;
            float near=16*per;
            foreach(var p in land.places)
            {
                float d=Vector2.Distance(p.at,spot);
                if(!p.chart || d>=near) continue;
                near=d;
                best=p;
            }
            if(best!=null) GoTo(new Vector3(best.at.x,0,best.at.y),best.name);
            else GoTo(new Vector3(Mathf.Clamp(spot.x,-land.half+4,land.half-4),0,Mathf.Clamp(spot.y,-land.half+4,land.half-4)),"Ваша позначка");
        }
    }
}
