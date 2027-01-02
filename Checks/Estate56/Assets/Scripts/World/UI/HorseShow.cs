using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UIElements;

namespace Conclusion.World
{
    // What a rider sees in the world: the horses that stand for sale at a station, the gates of a race, the strip with the time.
    public sealed partial class GameHud
    {
        sealed class ForSale { public Firm at; public HorseLine line; public Mount horse; }
        readonly List<ForSale> rank=new();
        Firm ranked;
        string rankedLegend="";
        float rankLook;
        static Mount horseLook;
        readonly GameObject[] arches=new GameObject[2];
        VisualElement rideStrip; Label rideText, rideNote; VisualElement rideFill;
        static bool Blind=>SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null;

        void RideShow()
        {
            var s=host.Hero.Stable;
            if(host.Visiting) { float dt=Time.deltaTime; if(s.letter>0) s.letterLeft-=dt; if(s.course>=0) s.clock+=dt; if(s.Tries) s.trialLeft=Mathf.Max(.01f,s.trialLeft-dt); }
            if(!Blind) { RankShow(); ArchShow(s); TrackShow(); }
            StripShow(s); TaleHud();
        }

        // ------------------------------------------------------------ horses for sale, to be looked at before one pays
        void RankShow()
        {
            if(Time.time<rankLook) return;
            rankLook=Time.time+.7f;
            var man=host.player.transform.position;
            var p=host.NearestStation(man);
            float far=p==null?999:Vector3.Distance(host.SpotOf(p),man);
            var star=host.Auction is {} au?host.Horses.Of(au.line):null;
            if(ranked!=null && (p!=ranked || far>95 || rankedLegend!=(star?.id ?? ""))) { foreach(var r in rank) if(r.horse) Destroy(r.horse.gameObject); rank.Clear(); ranked=null; }
            if(ranked!=null || far>75) return;
            if(!horseLook) horseLook=Resources.Load<GameObject>("Horse")?.GetComponent<Mount>();
            if(!horseLook) return;
            ranked=p; rankedLegend=star?.id ?? "";
            // The legend of the great auction stands in front of all.
            var lines=host.Horses.lines.Where(l=>l==star || host.Stocked(l,p)).OrderBy(l=>l==star?0:1).ToArray();
            var spots=StandsOf(p,lines.Length);
            for(int i=0;i<spots.Count;i++)
            {
                var (at,yaw)=spots[i];
                var m=Instantiate(horseLook,at,Quaternion.Euler(0,yaw,0));
                m.name="For sale "+lines[i].id; m.shown=true;
                m.Dress(Mount.Style(Array.IndexOf(host.Horses.lines,lines[i])));
                rank.Add(new ForSale{at=p,line=lines[i],horse=m});
            }
        }
        // Free ground round the keeper: no wall, no fence, no other horse, and never on the door step.
        internal List<(Vector3 at,float yaw)> StandsOf(Firm p,int n)
        {
            var found=new List<(Vector3,float)>();
            var door=host.SpotOf(p); var keeper=host.NeighbourNamed(p.keeper); var man=keeper?keeper.transform.position:door;
            for(float r=5;r<=19 && found.Count<n;r+=2)
                for(int a=0;a<360 && found.Count<n;a+=(int)(150/r))
                {
                    var at=door+Quaternion.Euler(0,p.turn+a,0)*Vector3.forward*r;
                    if(!NavMesh.SamplePosition(at,out var g,1.2f,NavMesh.AllAreas) || new Vector2(g.position.x-at.x,g.position.z-at.z).sqrMagnitude>.2f) continue;
                    at=host.land?host.land.Rest(g.position):g.position;
                    if(Mathf.Abs(at.y-g.position.y)>.5f || (at-man).sqrMagnitude<9 || found.Exists(f=>(f.Item1-at).sqrMagnitude<9)) continue;
                    if(Physics.CheckSphere(at+Vector3.up*1.6f,1.25f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || House.Around(at)) continue;
                    if(Physics.Linecast(door+Vector3.up*1.6f,at+Vector3.up*1.6f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) continue;
                    found.Add((at,Quaternion.LookRotation(new Vector3(door.x-at.x,0,door.z-at.z)).eulerAngles.y+55));
                }
            return found;
        }

        // ------------------------------------------------------------ the gates
        void ArchShow(StableData s)
        {
            for(int i=0;i<2;i++)
            {
                bool on=s.course>=0 && s.gate+i<HorseRoads.gates[s.course].Length;
                if(!on) { if(arches[i]) arches[i].SetActive(false); continue; }
                if(!arches[i]) arches[i]=Arch(i==0?new Color(.95f,.72f,.15f):new Color(.85f,.85f,.80f));
                if(!arches[i]) return;
                arches[i].SetActive(true);
                int g=s.gate+i; var gates=HorseRoads.gates[s.course];
                Vector2 a=gates[Mathf.Max(0,g-1)], b=gates[Mathf.Min(gates.Length-1,g+1)], way=b-a;
                arches[i].transform.SetPositionAndRotation(host.GateSpot(s.course,g),Quaternion.LookRotation(way.sqrMagnitude<.1f?Vector3.forward:new Vector3(way.x,0,way.y)));
            }
        }
        static GameObject Arch(Color c)
        {
            if(!horseLook) horseLook=Resources.Load<GameObject>("Horse")?.GetComponent<Mount>();
            var stuff=horseLook?horseLook.GetComponentsInChildren<MeshRenderer>().SelectMany(r=>r.sharedMaterials).FirstOrDefault(m=>m && m.name=="Blanket"):null;
            if(!stuff) return null;
            var root=new GameObject("Race gate");
            void Piece(PrimitiveType t,Vector3 at,Vector3 size,Color tint)
            {
                var g=GameObject.CreatePrimitive(t); Destroy(g.GetComponent<Collider>());
                g.transform.SetParent(root.transform,false); g.transform.localPosition=at; g.transform.localScale=size;
                var r=g.GetComponent<MeshRenderer>(); r.sharedMaterial=stuff;
                var b=new MaterialPropertyBlock(); b.SetColor("_BaseColor",tint); r.SetPropertyBlock(b);
            }
            for(int k=-1;k<=1;k+=2)
            {
                Piece(PrimitiveType.Cylinder,new Vector3(4.2f*k,2.4f,0),new Vector3(.16f,2.6f,.16f),new Color(.40f,.27f,.16f));
                Piece(PrimitiveType.Cube,new Vector3(4.2f*k-.55f*k,4.2f,0),new Vector3(1.1f,.8f,.05f),c);
            }
            Piece(PrimitiveType.Cube,new Vector3(0,4.85f,0),new Vector3(8.5f,.16f,.06f),c);
            return root;
        }

        void RideTags(Action<Vector3,string,string> put)
        {
            var man=host.player.transform.position;
            foreach(var r in rank)
                if(r.horse && (r.horse.transform.position-man).sqrMagnitude<14*14)
                    put(r.horse.transform.position+Vector3.up*2.5f,r.line.Legend?$"{r.line.horse}, {r.line.name}  •  великий торг":$"{r.line.name}  •  {host.HorsePrice(r.line,r.at.side,host.MySide)}",r.line.Legend?"goal":"place");
            TrackTags(put);
            var s=host.Hero.Stable;
            if(s.course>=0) put(host.GateSpot(s.course,s.gate)+Vector3.up*5.6f,$"{s.gate+1} з {HorseRoads.gates[s.course].Length}","goal");
            else if(s.letter>0) put(host.LetterSpot(s)+Vector3.up*3,"Лист сюди","goal");
        }

        // ------------------------------------------------------------ the time
        void StripShow(StableData s)
        {
            if(rideStrip==null)
            {
                rideStrip=chrome.Box("section",true);
                var st=rideStrip.style; st.position=Position.Absolute; st.top=104; st.left=Length.Percent(50); st.translate=new Translate(Length.Percent(-50),0); st.width=340; st.alignItems=Align.Center;
                rideText=rideStrip.Text("","name"); rideFill=rideStrip.Bar("gold"); rideNote=rideStrip.Text("","note dark");
                rideFill.parent.style.width=Length.Percent(100);
            }
            bool on=!Busy && (s.course>=0 || s.letter>0 || s.Tries);
            rideStrip.Show(on);
            if(!on) return;
            if(s.course>=0)
            {
                int gates=HorseRoads.gates[s.course].Length;
                if(s.clock<0) { rideText.Set($"Старт за {Mathf.CeilToInt(-s.clock)}"); rideNote.Set(host.Hero.Rides?"Станьте перед першими воротами":"Сядьте в сідло: 7"); rideFill.Fill(0); return; }
                rideText.Set($"{HamletServer.Clock(s.clock)}   ворота {s.gate} з {gates}");
                int medal=0; while(medal<2 && s.clock>host.Par(s.course,s.rank,medal)) medal++;
                rideNote.Set($"{(medal==0?"золото":medal==1?"срібло":"бронза")} до {HamletServer.Clock(host.Par(s.course,s.rank,medal))}"); rideFill.Fill(s.gate/(float)gates);
            }
            else if(WonderRideText() is {} sun69) { rideText.Set(sun69.text); rideNote.Set(sun69.note); rideFill.Fill(s.trialLeft/HamletServer.ride69); }
            else if(s.Tries) { rideText.Set($"Пробна їзда: {s.trial.name}"); rideNote.Set(host.Hero.Rides?$"Ще {Mathf.CeilToInt(s.trialLeft)} с. ‹Shift› — галоп":"7 — сісти в сідло"); rideFill.Fill(s.trialLeft/host.Horses.trySeconds); }
            else
            {
                rideText.Set($"{HorseRoads.names[s.letter-1]}   {(s.letterLate?"спізнилися":HamletServer.Minutes(Mathf.Max(0,s.letterLeft)))}");
                rideNote.Set(host.Hero.Rides?$"Заплатять {(s.letterLate?s.letterPay/2:s.letterPay)} монет":"Лист возять верхи: 7"); rideFill.Fill(Mathf.Clamp01(s.letterLeft/240));
            }
        }
        // The line under the hero: what a rider does now, then his first steps.
        string RideGoal()
        {
            var s=host.Hero.Stable;
            if(s.course>=0) return "Проїдьте всі ворота по черзі";
            if(s.letter>0) return "Довезіть лист верхи: "+HorseRoads.names[s.letter-1];
            return host.TaleNow==null?s.lesson<5?"Вершник: "+HamletServer.ridersPath[s.lesson].text:host.OwnText():null;
        }
        string RideLater()=>host.Hero.Stable.lesson is >=5 and var n && n<HamletServer.ridersPath.Length?"Вершник: "+HamletServer.ridersPath[n].text:null;
    }
}
