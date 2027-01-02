using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    // Block 69. The mace of Illia Muromets at the fair: lift it with the legs, the back and the shoulders, catch the balance, strike the anvil.
    // No coins and no strength come of it, only a name that the square has heard, and a belt. Everything here is a [ТЕСТ].
    public sealed class MaceStand : MonoBehaviour { public Transform rest, mace; public Vector3 Before=>transform.position+transform.forward*1.28f; }
    // Who, his name, his best blow. The key never leaves the server.
    [Serializable] public sealed class MaceMark { public string who="", name=""; public int score; }

    public sealed class MaceRun
    {
        // The name of the step, seconds for one way of the mark, half of the golden part.
        public static readonly (string say,float span,float half)[] steps={("Ноги: присядьте й підніміть вагу",1.5f,.135f),("Спина: випростайтеся",1.3f,.115f),("Плечі: закиньте над головою",1.15f,.105f),("Упіймайте рівновагу",.95f,.105f),("Ще раз, не дайте їй хитнутися",.85f,.09f),("Бийте!",.75f,.075f)};
        public const int Blow=5, Rings=90; public const float Pause=1.7f;
        public int step, taps, score=-1, last=-1; public float since, struck=-9, moved; internal Vector3 from;
        public float Age=>Time.time-since;
        public int Way=>Mathf.FloorToInt(Age/steps[step].span);
        public float Place { get { float k=Mathf.Max(0,Age)/steps[step].span; int n=Mathf.FloorToInt(k); k-=n; return (n&1)==0?k:1-k; } }
        public float Half=>steps[step].half;
        // The same on every computer: it is counted from the number of the blow.
        public float Middle(int way)
        {
            if(step==Blow) return .87f;
            unchecked { uint h=(uint)((17+taps)*73856093^way*19349663); h^=h>>13; h*=0x5bd1e995; h^=h>>15; float k=Mathf.Lerp(.34f,.86f,h%1000/999f); return (way&1)==0?k:1-k; }
        }
        // What one click makes. Returns the strength of a blow, or -1 while the mace is only on its way up.
        internal int Tap(int way,float place,float spare)
        {
            float far=Mathf.Abs(place-Middle(way)); bool good=far<=Half+spare; int got=-1; moved=Time.time;
            if(step==Blow) { got=good?100-Mathf.RoundToInt(10*Mathf.Clamp01(far/Half)):Mathf.RoundToInt(84*(1-Mathf.Clamp01((far-Half)/(1-Half)))); score=got; struck=Time.time; step=0; since=Time.time+Pause; }
            // The weight slips down by one step, out of balance it falls back on the chest. One may try again at once.
            else { step=good?step+1:step>=3?2:Mathf.Max(0,step-1); since=Time.time; }
            taps++; last=-1; return got;
        }
    }

    public sealed partial class HamletServer
    {
        internal const int MaceTake=0, MaceHit=1, MaceDrop=2, MaceDare=3, MaceAgree=4; const float mace69=3.2f, square69=45;
        internal static readonly Vector3 maceSpot=new(213.5f,57.5f,180);
        public MaceStand Mace { get; private set; }
        public MaceMark[] MaceBoard=>firmLand.maces;
        public bool MaceAct(int op,int n=0)=>Stabling(Owner,HorseAct.Mace,op,n);
        public bool ByMace=>Mace && Flat56(player.transform.position,Mace.transform.position)<mace69;
        Fighter MaceBearer=>Fighters.Find(f=>f.Mace!=null && !f.Gone);
        // Who stands close enough to be called out, for the one at this computer.
        public IEnumerable<(string name,int slot)> Rivals69=>Company.Where(c=>c.who && Mace && Flat56(c.who.position,Mace.transform.position)<12).Select(c=>(c.name,c.slot));

        sealed class Duel69 { public Fighter a,b; public bool yes; public int sa=-1, sb=-1; public float until; }
        Duel69 duel69; readonly Dictionary<string,float> dared=new();
        int Slot69(Fighter f)=>f==Hero?0:Visitors.FirstOrDefault(v=>v.Fighter==f)?.Slot ?? 0;
        void Show69(Fighter f) { if(Link.Current) { var m=f.Mace; Link.Current.TellMace(Slot69(f),m?.step ?? 255,m?.taps ?? 0,m?.score ?? -1); } }

        internal string ServeMace(Fighter f,int op,int n,out bool ok)
        {
            ok=false; if(!Market56 || !land || !Mace || n<0) return null; bool near=Flat56(f.Place,Mace.transform.position)<mace69+Late; var m=f.Mace;
            switch(op)
            {
                case MaceTake:
                {
                    if(m!=null) { ok=true; return null; } if(!near) return "Підійдіть до ковадла"; if(f.Work || f.Airborne || f.Seat) return "Спершу закінчіть почате";
                    if(MaceBearer is {} other) return $"Булаву тримає {other.Name}. Зачекайте своєї черги";
                    f.Dismount(); TakeUp(f); Show69(f); ok=true; return null;
                }
                case MaceHit:
                {
                    if(m==null) return null; int way=n/1001; float place=n%1001/1000f;
                    // His click comes a little late, but not from another time.
                    if(m.Age<-.3f || way<=m.last || Mathf.Abs(way-m.Way)>1) { Show69(f); return null; }
                    int got=m.Tap(way,place,f==Hero?0:.01f); Show69(f); ok=true; return got<0?null:Struck(f,got);
                }
                case MaceDrop: if(m==null) return null; PutDown(f); ok=true; return null;
                case MaceDare:
                {
                    var b=n==0?Hero:Visitors.Find(v=>v.Slot==n)?.Fighter; if(!near || b==null || b==f || b.Gone || Flat56(b.Place,Mace.transform.position)>14) return "Він уже відійшов від ковадла";
                    if(duel69!=null) return "Тут уже міряються силою. Зачекайте"; if(dared.TryGetValue(f.Key,out float t) && Time.time<t) return "Дайте людині подумати";
                    dared[f.Key]=Time.time+40; duel69=new Duel69{a=f,b=b,until=Time.time+40}; b.Stable.dare=f.Name; Say(b,$"{f.Name} кличе помірятися силою. Якщо згодні, підійдіть до ковадла: ‹E›"); ok=true; return $"Ви покликали: {b.Name}";
                }
                case MaceAgree:
                {
                    if(duel69 is not {yes:false} d || d.b!=f || !near) return null; d.yes=true; d.until=Time.time+150; f.Stable.dare=""; ok=true; Say(d.a,$"{f.Name} приймає виклик. Рахується ваш перший удар по ковадлу"); return $"Згода. Рахується ваш перший удар. Суперник: {d.a.Name}";
                }
            }
            return null;
        }
        void TakeUp(Fighter f)
        {
            f.Mace=new MaceRun{since=Time.time+.5f,moved=Time.time,from=land.Rest(Mace.Before)}; Place(f.Body,f.Mace.from+Vector3.up*.04f); var to=Mace.transform.position-f.Mace.from; to.y=0; f.At.rotation=Quaternion.LookRotation(to);
        }
        void PutDown(Fighter f) { f.Mace=null; Show69(f); }
        // The button of whoever holds it here. The guest counts for himself and is set right by the host.
        bool MaceTap()
        {
            var m=Hero.Mace; if(m==null) return false; int way=m.Way; if(m.Age<0 || way<=m.last) return true; int n=way*1001+Mathf.RoundToInt(m.Place*1000);
            if(Visiting) { MaceAct(MaceHit,n); int got=m.Tap(way,n%1001/1000f,0); if(got>=0) Clang69.Hit(Mace,got); } else MaceAct(MaceHit,n); return true;
        }
        string Struck(Fighter f,int got)
        {
            var s=f.Stable; bool rings=got>=MaceRun.Rings, first=rings && s.mace<MaceRun.Rings; int top=firmLand.maces.Length>0?firmLand.maces.Max(x=>x.score):0; s.mace=Mathf.Max(s.mace,got); s.blows++;
            var mark=Array.Find(firmLand.maces,x=>x.who==f.Key); if(mark==null) firmLand.maces=firmLand.maces.Append(mark=new MaceMark{who=f.Key}).ToArray(); mark.name=f.Name; if(got>mark.score) { mark.score=got; firmLand.maces=firmLand.maces.OrderByDescending(x=>x.score).Take(10).ToArray(); FolkRevision++; }
            SaveSoon(); if(!Visiting) Clang69.Hit(Mace,got); Debug.Log($"MACE69 {f.Name} strikes {got}");
            if(duel69 is {yes:true} d && (d.a==f && d.sa<0 || d.b==f && d.sb<0))
            {
                if(d.a==f) d.sa=got; else d.sb=got;
                if(d.sa>=0 && d.sb>=0) { Square69(d.sa==d.sb?$"{d.a.Name} і {d.b.Name} б’ють однаково: {d.sa}. Нічия":$"{(d.sa>d.sb?d.a:d.b).Name} перемагає біля ковадла: {Mathf.Max(d.sa,d.sb)} проти {Mathf.Min(d.sa,d.sb)}"); duel69=null; }
            }
            if(first)
            {
                var a=s.attire; if(!Attire63.Has(a.owned,Attire63.BeltStrong)) { a.owned|=1<<Attire63.Bit(Attire63.BeltStrong); a.worn=Attire63.With(a.worn,Attire63.BeltStrong); Seen63(f); }
                Square69($"Ковадло заспівало на всю площу: {f.Name}, сила удару {got}",f); return $"Удар {got} зі 100. Площа вас почула! Пояс силача тепер ваш";
            }
            if(got>top && got>=MaceRun.Rings) Square69($"Новий найсильніший удар біля булави: {f.Name}, {got}",f);
            return rings?$"Чистий удар: {got} зі 100":$"Сила удару {got} зі 100. Площа чує удари від {MaceRun.Rings}";
        }
        void Square69(string text,Fighter but=null) { foreach(var o in Fighters) if(!o.Gone && o!=but && Flat56(o.Place,Mace.transform.position)<square69) Say(o,text); }
        void MaceTick()
        {
            if(!Mace) return;
            if(Visiting) { if(Hero.Mace is {} my && (Helpless || (Hero.Place-my.from).sqrMagnitude>.8f)) { Hero.Mace=null; MaceAct(MaceDrop); } return; }
            foreach(var f in Fighters)
            {
                if(f.Mace is not {} m) continue; bool queue=Fighters.Exists(o=>o!=f && !o.Gone && Flat56(o.Place,Mace.transform.position)<5);
                if(f.Gone || f.Helpless || f.Rides || (Vector3.Scale(f.Place-m.from,new(1,0,1))).sqrMagnitude>.8f+(f==Hero?0:.6f) || Time.time-m.moved>(queue?12:40)) PutDown(f);
            }
            if(duel69 is {} d && (Time.time>d.until || d.a.Gone || d.b.Gone))
            {
                // Silence is an answer too, and nobody hears about it.
                d.b.Stable.dare=""; if(d.yes) foreach(var o in new[]{d.a,d.b}) if(!o.Gone) Say(o,"Поєдинок біля булави не відбувся"); duel69=null;
            }
        }

        // ------------------------------------------------------------ what the others see
        sealed class Seen69 { public int slot; public MaceRun run; } Seen69 seen69; Hold69 hold69;
        internal void HearMace(int who,int mine,int step,int taps,int score)
        {
            bool gone=step>MaceRun.Blow;
            if(who==mine)
            {
                if(gone) { Hero.Mace=null; return; } if(Hero.Mace==null) { if(!Mace) return; TakeUp(Hero); return; }
                var m=Hero.Mace; if(m.taps!=taps && Time.time-m.moved>1) { m.taps=taps; m.step=step; m.since=Time.time; m.last=-1; } return;
            }
            if(gone) { if(seen69?.slot==who) seen69=null; return; }
            if(seen69?.slot!=who) seen69=new Seen69{slot=who,run=new MaceRun{since=Time.time}}; var r=seen69.run; if(taps>r.taps && step==0 && r.step==MaceRun.Blow) { r.struck=Time.time; r.since=Time.time+MaceRun.Pause; if(Mace) Clang69.Hit(Mace,score); } else r.since=Time.time; r.step=step; r.taps=taps; r.score=score;
        }
        void ShowMace()
        {
            if(!Mace || !Seen64) return; Transform who=null; MaceRun run=null;
            if(Hero.Mace!=null) { who=player.transform; run=Hero.Mace; }
            else if(Visiting) { if(seen69!=null) { who=Company.FirstOrDefault(c=>c.slot==seen69.slot).who; run=seen69.run; } }
            else if(MaceBearer is {} f) { who=f.At; run=f.Mace; }
            if(Mace.rest && Mace.rest.gameObject.activeSelf!=!who) Mace.rest.gameObject.SetActive(!who);
            if(hold69 && hold69.who!=who) { Destroy(hold69.gameObject); hold69=null; }
            if(who && !hold69 && who.GetComponent<VillagerPose>() is {} pose && Resources.Load<GameObject>("Legend69/Mace") is {} look) { hold69=Instantiate(look).AddComponent<Hold69>(); hold69.name="Mace in hands"; hold69.who=who; hold69.pose=pose; hold69.stand=Mace; }
            if(hold69) hold69.run=run;
        }
        static GameObject Thing69(string id,Transform on,Vector3 at,float turn) { if(!Seen64 || Resources.Load<GameObject>("Legend69/"+id) is not {} look) return null; var g=Instantiate(look,on); g.name=id; g.transform.SetLocalPositionAndRotation(at,Quaternion.Euler(0,turn,0)); return g; }
        void SetMace()
        {
            var g=new GameObject("mace 69").transform; g.SetParent(Addresses.Current.transform,false); g.SetPositionAndRotation(land.Rest(new Vector3(maceSpot.x,0,maceSpot.y)),Quaternion.Euler(0,maceSpot.z,0));
            var box=g.gameObject.AddComponent<BoxCollider>(); box.center=new(0,.41f,0); box.size=new(.95f,.82f,.9f); var fork=g.gameObject.AddComponent<BoxCollider>(); fork.center=new(0,.6f,-1.02f); fork.size=new(.7f,1.2f,.25f);
            var o=g.gameObject.AddComponent<NavMeshObstacle>(); o.shape=NavMeshObstacleShape.Box; o.center=new(0,.6f,0); o.size=new(1.3f,1.2f,2.4f); o.carving=true; o.carvingTimeToStationary=0;
            Mace=g.gameObject.AddComponent<MaceStand>(); Thing69("MaceAnvil",g,Vector3.zero,0);
            if(Thing69("Mace",g,Vector3.zero,0) is {} m) { Mace.rest=m.transform; m.transform.localPosition=new(0,.80f,-1.02f); }
        }
    }

    // The mace in the hands: where it is at every step, and the hands go after it.
    [DefaultExecutionOrder(70)]
    public sealed class Hold69 : MonoBehaviour
    {
        internal Transform who; internal VillagerPose pose; internal MaceRun run; internal MaceStand stand; Transform[] b; Vector3 at, up=Vector3.up; float bend, crouch; bool begun; Quaternion spine, bent;
        // Where the grip is in the space of the one who holds it, where the head looks, how far he bows, how deep he sits.
        static readonly (Vector3 at,Vector3 up,float bend,float sit)[] poses={(new(0,.62f,.46f),new(0,-.62f,.78f),38,.20f),(new(.05f,.80f,.30f),new(-.82f,.10f,.25f),16,.10f),(new(.10f,1.22f,.30f),new(-.35f,.80f,.15f),-3,0),(new(0,1.84f,.12f),new(0,1,.02f),-4,0),(new(0,1.87f,.10f),new(0,1,0),-5,0),(new(0,1.82f,-.06f),new(0,.62f,-.78f),-12,0)};
        static readonly Vector3 hitAt=new(0,.96f,.52f);
        void LateUpdate()
        {
            if(!who || !pose || !pose.animator || run==null) return;
            if(b==null) { Transform B(HumanBodyBones i)=>pose.animator.GetBoneTransform(i); b=new[]{B(HumanBodyBones.LeftUpperArm),B(HumanBodyBones.LeftLowerArm),B(HumanBodyBones.LeftHand),B(HumanBodyBones.RightUpperArm),B(HumanBodyBones.RightLowerArm),B(HumanBodyBones.RightHand),B(HumanBodyBones.Spine),B(HumanBodyBones.Hips),B(HumanBodyBones.LeftUpperLeg),B(HumanBodyBones.LeftLowerLeg),B(HumanBodyBones.LeftFoot),B(HumanBodyBones.RightUpperLeg),B(HumanBodyBones.RightLowerLeg),B(HumanBodyBones.RightFoot)}; }
            var f=pose.figure; var p=poses[run.step]; float quick=7, t=Time.time-run.struck;
            if(t<.16f) { p=(Vector3.Lerp(poses[5].at,hitAt,t/.16f),Vector3.Slerp(poses[5].up,new(0,.06f,1),t/.16f),Mathf.Lerp(-12,26,t/.16f),.08f); quick=60; }
            else if(t<.95f) { float back=Mathf.Sin(Mathf.Clamp01((t-.16f)/.5f)*Mathf.PI)*.16f*run.score/100f; p=(hitAt+Vector3.up*back,new(0,.06f+back*1.6f,1),26-back*40,.08f); quick=30; }
            else if(run.step is 3 or 4) { float off=(run.Place-run.Middle(Mathf.Max(0,run.Way)))*(run.step==3?.62f:.5f); p.up=new(off,1,.05f*Mathf.Sin(Time.time*5)); p.at.x+=off*.18f; quick=12; }
            else if(run.step<3 && run.Age>0) p.at.y+=.025f*Mathf.Sin(Time.time*9)*(run.Place>.5f?1:.4f);
            float k=begun?1-Mathf.Exp(-quick*Time.deltaTime):1; begun=true; at=Vector3.Lerp(at,p.at,k); up=Vector3.Slerp(up,p.up.normalized,k); bend=Mathf.Lerp(bend,p.bend,k); crouch=Mathf.Lerp(crouch,p.sit,k);
            // He sits down into it: the feet stay, the hips go lower.
            float size=f.lossyScale.y; if(crouch>.01f) { var l=b[10].position; var r=b[13].position; f.position+=Vector3.down*(crouch*size); HandView.Reach(b[8],b[9],b[10],l,f.forward,1); HandView.Reach(b[11],b[12],b[13],r,f.forward,1); }
            if(b[6].localRotation==bent) b[6].localRotation=spine; else spine=b[6].localRotation; b[6].rotation=Quaternion.AngleAxis(bend,f.right)*b[6].rotation; bent=b[6].localRotation;
            var way=f.TransformDirection(up); transform.position=f.TransformPoint(at)+Vector3.up*(crouch*size); transform.rotation=Quaternion.FromToRotation(Vector3.up,way); transform.localScale=Vector3.one*size;
            // One hand at the end of the grip, the other under the first hoop.
            HandView.Reach(b[3],b[4],b[5],transform.TransformPoint(new(0,.02f,0)),f.right*.7f-f.up,1); HandView.Reach(b[0],b[1],b[2],transform.TransformPoint(new(0,-.24f,0)),-f.right*.7f-f.up,1);
        }
    }

    // The voice of the anvil: a dull knock of a weak blow, a bell of a clean one. Made here, there is nothing to load.
    public static class Clang69
    {
        static readonly Dictionary<int,AudioClip> voices=new(); static AudioSource from; static ParticleSystem sparks; static Light flash;
        static AudioClip Voice(int grade)
        {
            if(voices.TryGetValue(grade,out var c) && c) return c; const int rate=22050; float whole=grade==2?3.4f:grade==1?1.3f:.35f; var d=new float[(int)(rate*whole)]; var dice=new System.Random(7);
            var tones=grade==2?new[]{(392f,1.1f,.5f),(788,1.5f,.42f),(1178,2.1f,.30f),(1583,2.9f,.22f),(2367,4.4f,.16f),(3311,7f,.10f)}:grade==1?new[]{(523f,4f,.4f),(1319,6f,.35f),(2210,9f,.2f)}:new[]{(118f,14f,.8f),(246,22f,.35f)};
            for(int i=0;i<d.Length;i++) { float t=i/(float)rate, v=0; foreach(var (hz,die,loud) in tones) v+=loud*Mathf.Exp(-t*die)*Mathf.Sin(t*hz*Mathf.PI*2); v+=((float)dice.NextDouble()*2-1)*Mathf.Exp(-t*70)*.55f; d[i]=Mathf.Clamp(v*.55f,-1,1)*Mathf.Clamp01((d.Length-i)/900f); }
            c=AudioClip.Create("Anvil "+grade,d.Length,1,rate,false); c.SetData(d,0); return voices[grade]=c;
        }
        internal static int Heard { get; private set; }
        internal static void Hit(MaceStand at,int score)
        {
            Heard++; if(!at || Dedicated.Headless || SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null) return; at.StartCoroutine(Later(at,score));
        }
        static System.Collections.IEnumerator Later(MaceStand at,int score)
        {
            yield return new WaitForSeconds(.15f); int grade=score>=MaceRun.Rings?2:score>=55?1:0;
            if(!from) { from=new GameObject("anvil voice").AddComponent<AudioSource>(); from.transform.SetParent(at.transform,false); from.transform.localPosition=Vector3.up; from.spatialBlend=1; from.dopplerLevel=0; from.rolloffMode=AudioRolloffMode.Linear; from.minDistance=6; }
            from.maxDistance=grade==2?130:45; from.PlayOneShot(Voice(grade),Loudness.Get(Mix.Effects)*(.45f+.55f*score/100f)); if(grade==0) yield break;
            if(!sparks) { sparks=HamletServer.Sparks69(at.transform); flash=new GameObject("anvil light").AddComponent<Light>(); flash.transform.SetParent(at.transform,false); flash.transform.localPosition=new(0,1.3f,0); flash.color=new Color(1,.72f,.35f); flash.range=9; flash.intensity=0; }
            if(sparks) for(int i=0;i<(grade==2?90:26);i++) { var v=UnityEngine.Random.insideUnitSphere*(grade==2?4.6f:2.6f); v.y=Mathf.Abs(v.y)*1.2f+.8f; sparks.Emit(new ParticleSystem.EmitParams{position=at.transform.position+Vector3.up*.84f,velocity=v,startLifetime=UnityEngine.Random.Range(.3f,.9f),startSize=UnityEngine.Random.Range(.02f,.05f),startColor=Color.white},1); }
            for(float t=0;t<.45f;t+=Time.deltaTime) { flash.intensity=(grade==2?5:1.6f)*(1-t/.45f); yield return null; } flash.intensity=0;
        }
    }
    public sealed partial class HamletServer
    {
        internal static ParticleSystem Sparks69(Transform on)
        {
            if(!Stuffs()) return null; var p=Small("anvil sparks",on,sparkStuff,.9f,240); var r=p.GetComponent<ParticleSystemRenderer>(); r.renderMode=ParticleSystemRenderMode.Stretch; r.velocityScale=.035f; r.lengthScale=1; Fade(p,new Color(1,.78f,.35f,1),new Color(1,.28f,.06f,1),.5f); p.gameObject.SetActive(true); return p;
        }
    }
}
