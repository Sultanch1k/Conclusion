using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    // The table in a tavern and the race track at a station.
    public sealed partial class GameHud
    {
        int gameStake=10, gameTab, seenThrow; float thrownAt=-9;
        static readonly int[] stakes={5,10,25,50,100,200};
        void GameButton(VisualElement row,string text,GameAct what,int n=0,bool strong=false)
        {
            var at=facing;
            Push(row,strong?"action strong":"action",()=>{ bool ok=host.Gamble(Me,what,at,n); Sound(ok?kit.sounds.coins:kit.sounds.error); drawn=0; },text);
        }
        int GameSign()
        {
            var l=host.Hero.Stable.luck; var sign=new HashCode(); sign.Add(l.game); sign.Add(l.serial); sign.Add(l.stood); sign.Add(l.last); sign.Add(l.mine.Length); sign.Add(l.theirs.Length); sign.Add(l.lost); sign.Add(gameTab); sign.Add(gameStake);
            sign.Add(host.RaceNow); sign.Add(host.Running); sign.Add(host.Races.race); sign.Add(host.Races.bets.Length); sign.Add(host.Races.last);
            foreach(var c in host.CallsAt(facing?facing.called:"")) sign.Add(c.id);
            return sign.ToHashCode();
        }
        void Stakes(VisualElement into,int most)
        {
            var row=Wrapped(into); row.Text("Ставка","note dark");
            foreach(int k in stakes) { int n=k; if(n<=most) Push(row,"chip small"+(gameStake==n?" on":""),()=>{ gameStake=n; drawn=0; },n.ToString()); }
        }
        static VisualElement Plate(VisualElement row,float w,float h)
        {
            var c=row.Box("",true); var s=c.style; s.width=w; s.height=h; s.marginRight=6; s.marginTop=4; s.marginBottom=4; s.flexShrink=0; s.backgroundColor=new Color(.99f,.98f,.94f);
            s.borderTopLeftRadius=s.borderTopRightRadius=s.borderBottomLeftRadius=s.borderBottomRightRadius=7;
            s.borderTopWidth=s.borderBottomWidth=s.borderLeftWidth=s.borderRightWidth=1.5f; s.borderTopColor=s.borderBottomColor=s.borderLeftColor=s.borderRightColor=new Color(.45f,.33f,.20f);
            return c;
        }
        // Six dots on bone, drawn, so that no letter of a font is needed.
        static readonly Vector2[][] pips={new Vector2[]{new(1,1)},new Vector2[]{new(0,0),new(2,2)},new Vector2[]{new(0,0),new(1,1),new(2,2)},new Vector2[]{new(0,0),new(2,0),new(0,2),new(2,2)},
            new Vector2[]{new(0,0),new(2,0),new(0,2),new(2,2),new(1,1)},new Vector2[]{new(0,0),new(2,0),new(0,1),new(2,1),new(0,2),new(2,2)}};
        static void Pips(VisualElement die,int v)
        {
            die.Clear();
            foreach(var p in pips[Mathf.Clamp(v,1,6)-1])
            {
                var d=die.Box("",true); var s=d.style; s.position=Position.Absolute; s.width=s.height=9; s.left=4+p.x*11.5f; s.top=4+p.y*11.5f; s.backgroundColor=new Color(.20f,.13f,.10f);
                s.borderTopLeftRadius=s.borderTopRightRadius=s.borderBottomLeftRadius=s.borderBottomRightRadius=5;
            }
        }
        // The suit is a painted sign: a diamond, a round heart, a dark square, a dark round.
        static void CardFace(VisualElement row,int card)
        {
            var c=Plate(row,46,64);
            if(card<0) { c.style.backgroundColor=new Color(.55f,.16f,.14f); return; }
            int suit=card/9; var ink=suit<2?new Color(.74f,.13f,.12f):new Color(.14f,.13f,.16f);
            var t=c.Text(GameRules.faces[card%9],"name"); t.style.color=ink; t.style.marginLeft=6; t.style.marginTop=2; t.style.fontSize=20;
            var m=c.Box("",true); var s=m.style; s.position=Position.Absolute; s.width=s.height=15; s.right=8; s.bottom=9; s.backgroundColor=ink;
            if(suit is 0 or 2) s.rotate=new Rotate(45); if(suit is 1 or 3) s.borderTopLeftRadius=s.borderTopRightRadius=s.borderBottomLeftRadius=s.borderBottomRightRadius=8;
        }

        void DrawTable(VisualElement into,Neighbour n)
        {
            var l=host.Hero.Stable.luck; var g=host.Games;
            into.Text("Гральний стіл","subtitle spaced");
            var bar=Wrapped(into); string[] tabs={"Кості","Двадцять одне","Проти гравця"};
            int calls=host.CallsAt(n.called).Count();
            for(int i=0;i<3;i++) { int k=i; Push(bar,"chip small"+(gameTab==i?" on":""),()=>{ gameTab=k; drawn=0; },tabs[i]+(i==2 && calls>0?$" ({calls})":"")); }
            var card=into.Box("section",true);
            if(l.Plays || gameTab==1 && l.game==0 && l.mine.Length>0) DrawCards(card,l);
            else if(l.game==3 && gameTab!=1) DrawDice(card,l);
            if(l.Plays) return;
            switch(gameTab)
            {
                case 0:
                    card.Text($"Два кубики проти двох. Більше очок — ставка й ще {g.dice*100:0}% зверху, нарівно — ставка ваша","note dark");
                    Stakes(card,g.house); GameButton(Wrapped(card),$"Кинути за {gameStake}",GameAct.Dice,gameStake,true); break;
                case 1:
                    card.Text("Наберіть більше за шинкаря, але не більше 21. Валет 2, дама 3, король 4, туз 11. Два тузи виграють одразу й платять у півтора раза. Шинкар зупиняється на 17","note dark");
                    Stakes(card,g.house); GameButton(Wrapped(card),$"Роздати за {gameStake}",GameAct.Deal,gameStake,true); break;
                default:
                    card.Text($"Ставки обох лежать на столі, переможець забирає банк, {g.cut*100:0}% лишається закладу","note dark");
                    Stakes(card,g.duel);
                    var row=Wrapped(card); GameButton(row,$"Викликати на кості, {gameStake}",GameAct.Call,gameStake,true); GameButton(row,$"Викликати на карти, {gameStake}",GameAct.Call,100000+gameStake);
                    foreach(var c in host.CallsAt(n.called))
                    {
                        var one=into.Box("section",true); bool mine=host.Mine(c);
                        one.Text($"{(mine?"Ваш виклик":c.name)}:  {(c.game==0?"кості":"двадцять одне")}, {c.stake} монет","name");
                        GameButton(Wrapped(one),mine?"Забрати ставку":"Прийняти виклик",mine?GameAct.Cancel:GameAct.Answer,c.id,!mine);
                    }
                    break;
            }
            into.Text(gameTab<2?$"За день закладу можна програти не більше {g.limit} монет. Сьогодні: {Mathf.Max(0,l.lost)}. Заклад завжди трохи виграє":"Грають лише ті, хто сидить за цим столом","note");
        }
        void DrawDice(VisualElement card,LuckData l)
        {
            if(seenThrow!=l.serial) { seenThrow=l.serial; thrownAt=Time.unscaledTime; }
            var row=card.Box("row fields",true); var dice=new List<(VisualElement e,int v)>();
            row.style.alignItems=Align.Center; row.Text("Ви  ","name"); foreach(int v in l.mine) dice.Add((Plate(row,43,43),v));
            row.Text("    "+l.rival+"  ","name"); foreach(int v in l.theirs) dice.Add((Plate(row,43,43),v));
            var word=card.Text("","name"); float next=0; bool still=false;
            live.Add(()=>
            {
                if(still || Time.unscaledTime<next) return;
                still=Time.unscaledTime-thrownAt>.9f; next=Time.unscaledTime+.08f;
                foreach(var (e,v) in dice) { Pips(e,still?v:UnityEngine.Random.Range(1,7)); e.style.rotate=new Rotate(still?0:UnityEngine.Random.Range(-14,14)); }
                word.Set(still?l.last:"Кубики котяться…");
            });
        }
        void DrawCards(VisualElement card,LuckData l)
        {
            card.Text($"Ваші карти: {GameRules.Count(l.mine)}","name");
            var a=card.Box("row",true); foreach(int c in l.mine) CardFace(a,c);
            card.Text(l.Plays?$"{l.rival}: карти сховано":$"{l.rival}: {GameRules.Count(l.theirs)}","name");
            var b=card.Box("row",true); foreach(int c in l.theirs) CardFace(b,c);
            if(l.Plays) for(int i=l.theirs.Length;i<2;i++) CardFace(b,-1);
            if(!l.Plays) { card.Text(l.last,"name"); return; }
            if(l.stood) { card.Text("Чекаємо на суперника","note dark"); return; }
            var row=Wrapped(card); GameButton(row,"Ще карту",GameAct.Hit,0,true); GameButton(row,"Досить",GameAct.Stand);
            card.Text($"На столі {l.stake} монет. Якщо довго думати, хід перейде","note");
        }

        // ------------------------------------------------------------ the race track
        void DrawTrack(VisualElement into)
        {
            var g=host.Games; int race=host.RaceNow; bool runs=host.Running && host.Races.race==race;
            into.Text("Іподром","subtitle spaced");
            var card=into.Box("section",true); var state=card.Text("","name");
            live.Add(()=>state.Set(host.Running?"Коні біжать! Ставки закрито":$"Ставки приймають ще {Mathf.Max(0,Mathf.CeilToInt((float)(host.RaceLeft/host.gameSecondsPerSecond)))} с"));
            card.Text($"Шість коней біжать від станції й назад. Забіг один для всіх станцій, до трьох ставок по {g.bet} монет"+(host.Races.last!=""?$".  Минулого разу перший {host.Races.last}":""),"note dark");
            if(!host.Running) Stakes(card,g.bet);
            for(int i=0;i<GameRules.horses;i++)
            {
                int n=i; var (name,line)=host.RunnerOf(race,i); int mine=host.Races.bets.Where(b=>b.race==race && b.horse==n).Sum(b=>b.coins);
                var row=card.Box("row fields",true); row.style.alignItems=Align.Center;
                var coat=row.Box("",true); coat.style.width=coat.style.height=16; coat.style.backgroundColor=line.coat; coat.style.marginRight=8; coat.style.flexShrink=0;
                var t=row.Text(name,"name"); t.style.width=130; t.style.flexShrink=0;
                if(runs)
                {
                    var fill=row.Bar(mine>0?"gold":"teal"); live.Add(()=>fill.Fill(host.RunOf(race,n,host.Races.winner,host.RaceShare)));
                }
                else { var o=row.Text($"×{host.OddsOf(race,i):0.0}","number"); o.style.width=60; if(!host.Running) GameButton(row,$"Поставити {gameStake}",GameAct.Bet,n*100000+gameStake); }
                if(mine>0) row.Text($"  ваші {mine}","note gain");
            }
            card.Text("Менше число — сильніший кінь: виграє частіше, платить менше","note");
        }

        // The same race, seen with one's own eyes on the road by the station.
        readonly List<Mount> field=new(); int fieldRace=-1; readonly List<Vector3> fieldWay=new(); float fieldLong;
        void TrackShow()
        {
            int race=host.RaceNow; bool on=ranked!=null && host.Running && host.Races.race==race && horseLook;
            if(!on || fieldRace!=race)
            {
                if(field.Count>0) { foreach(var m in field) if(m) Destroy(m.gameObject); field.Clear(); }
                fieldRace=-1; if(!on) return;
                int c=HamletServer.CourseOf(ranked); if(c<0) return;
                fieldRace=race; fieldWay.Clear(); fieldLong=0;
                foreach(var p in HorseRoads.gates[c]) { var v=new Vector3(p.x,0,p.y); if(fieldWay.Count>0) fieldLong+=Vector3.Distance(fieldWay[^1],v); fieldWay.Add(v); if(fieldLong>230) break; }
                for(int i=0;i<GameRules.horses;i++)
                {
                    var m=Instantiate(horseLook); m.shown=true; m.name="Runner "+i;
                    m.Dress(Mount.Style(Array.IndexOf(host.Horses.lines,host.RunnerOf(race,i).line),new HorseData{trim=i+1})); field.Add(m);
                }
            }
            for(int i=0;i<field.Count;i++)
            {
                float x=host.RunOf(race,i,host.Races.winner,host.RaceShare), d=(x<.5f?x*2:2-x*2)*fieldLong;
                int k=1; while(k<fieldWay.Count-1 && d>Vector3.Distance(fieldWay[k-1],fieldWay[k])) { d-=Vector3.Distance(fieldWay[k-1],fieldWay[k]); k++; }
                var way=(fieldWay[k]-fieldWay[k-1]).normalized; var side=new Vector3(way.z,0,-way.x);
                var at=host.land.Rest(fieldWay[k-1]+way*d+side*((i-2.5f)*1.5f));
                var m=field[i]; var from=m.transform.position; float dt=Mathf.Max(.001f,Time.deltaTime);
                m.runs=x>=1 || x<=0?0:Mathf.Clamp(Vector3.Distance(from,at)/dt,0,13);
                m.transform.SetPositionAndRotation(at,Quaternion.Slerp(m.transform.rotation,Quaternion.LookRotation(x<.5f?way:-way),dt*8));
            }
        }
        void TrackTags(Action<Vector3,string,string> put)
        {
            for(int i=0;i<field.Count;i++) if(field[i]) { int n=i; bool mine=host.Races.bets.Any(b=>b.race==fieldRace && b.horse==n); put(field[i].transform.position+Vector3.up*2.6f,host.RunnerOf(fieldRace,i).name,mine?"goal":"place"); }
        }
    }
}
