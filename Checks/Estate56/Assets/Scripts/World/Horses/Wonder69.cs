using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    // Block 69. Bucephalus came back to the fair. Only the developers let it happen: the rules live in LegendWorld, and no player, ruler, host or saved file opens them.
    // What the server keeps of it. The keys of the riders stay in the record, the guests hear only the names.
    [Serializable] public sealed class WonderData { public string id="", first="", rider="", date=""; public double at; public int riders; public bool here; public LegendWorld.Record record; }
    public sealed class WonderPost : MonoBehaviour { public Transform stone, master; public Mount horse; }

    public sealed partial class HamletServer
    {
        internal const int WonderRide=0, WonderLeave=1; internal static readonly Vector3 yardSpot=new(206.5f,33.8f,0);
        // Real seconds of the scene and of one ride, metres of the yard. [ТЕСТ]
        internal const float scene69=34, ride69=180, yard69=7f;
        LegendWorld legends; LegendWorld Legends=>legends??=new LegendWorld(firmLand.wonder.record);
        public WonderData Wonder=>firmLand.wonder;
        public WonderPost WonderYard { get; private set; }
        Transform ground69; bool up69; float upAt; double sceneAge=>(Seconds-Wonder.at)/gameSecondsPerSecond;
        Vector3 YardMid=>land.Rest(new Vector3(yardSpot.x,0,yardSpot.y));
        public Vector3 YardGate=>land.Rest(new Vector3(yardSpot.x,0,yardSpot.y+yard69+1.5f));
        public bool RidesWonder(Fighter f)=>f.Stable.Tries && f.Stable.trial.line==HorseRules.Bucephalus.id;
        public bool WonderAct(int op)=>Stabling(Owner,HorseAct.Wonder,op,0);
        // Where the sun stands, seen from here: degrees on the compass of the world.
        public float SunHeading=>DayLight.Heading(Seconds);
        // How far the eyes of the horse are from the light: 0 straight into it, 180 at his own shadow.
        public float OffLight(Transform t)=>Mathf.Abs(Mathf.DeltaAngle(t.eulerAngles.y,SunHeading));

        void RestoreWonder()
        {
            var w=firmLand.wonder??=new WonderData(); w.id??=""; w.first??=""; w.date??=""; w.rider=""; if(Visiting) return;
            legends=new LegendWorld(w.record); w.here=LegendWorld.Released && w.id!="";
        }
        // For a guest: the same without any key.
        static void HideWonder(FirmsData d) { d.wonder.record=null; d.maces=Array.ConvertAll(d.maces,m=>new MaceMark{name=m.name,score=m.score}); }
        void WonderTick()
        {
            if(Visiting || !land || !Market56 || !LegendWorld.Released) return; var w=Wonder;
            // Once in the life of this world, at the hour that the developers wrote at the start of their server.
            if(w.id=="" && (Link.Told("-wonder") is not {} told || !DateTime.TryParse(told,System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.AdjustToUniversal|System.Globalization.DateTimeStyles.AssumeUniversal,out var hour) || DateTime.UtcNow>=hour))
            {
                w.id="Bucephalus-"+worldSeed; w.at=Seconds; w.date=DateTime.UtcNow.ToString("dd.MM.yyyy"); w.here=true; Announce("На Ярмарку алхімік підніс філософський камінь. Бруківкою біжить тінь коня, а коня ще немає"); Debug.Log("WONDER69 "+w.id); FolkRevision++; SaveSoon();
            }
            if(Legends.Rider is {} key && !Fighters.Exists(f=>!f.Gone && f.Key==key && RidesWonder(f))) { Legends.Return(key); w.rider=""; FolkRevision++; }
        }
        internal string ServeWonder(Fighter f,int op,out bool ok)
        {
            ok=false; var s=f.Stable; if(!land || !Market56 || !Wonder.here) return null;
            if(op==WonderLeave) { if(!RidesWonder(f)) return null; WonderBack(f,null); ok=true; return "Буцефал повернувся на місце"; }
            if(op!=WonderRide || Flat56(f.Place,YardMid)>yard69) return null; if(sceneAge<scene69) return "Зачекайте, диво ще триває";
            if(s.Tries || s.course>=0 || s.letter>0) return "Спершу закінчіть почате"; if(f.Bag[Item.Horse]==0) return "Буцефала дають лише тому, хто приїхав на коні. Візьміть свого або коня заїзду";
            if(!Legends.TryMount(f.Key,true,true)) return Wonder.rider!=""?$"У сідлі зараз {Wonder.rider}. Зачекайте біля мотузки":null;
            f.Dismount(); s.trial=new HorseData{line=HorseRules.Bucephalus.id,name=HorseRules.Bucephalus.name}; s.trialLeft=ride69; s.trialAt=YardMid; up69=false; upAt=Time.time+15; Wonder.rider=f.Name; FolkRevision++; ok=true;
            return Legends.CanOrderHarness(f.Key)?"Буцефал вас пам’ятає":"Він боїться власної тіні. Дайте йому на неї глянути, тоді розверніть до світла";
        }
        void WonderBack(Fighter f,string why) { f.Stable.trialLeft=0; f.Stable.trial=new HorseData(); f.Dismount(); Legends.Return(f.Key); Wonder.rider=""; FolkRevision++; if(why!=null) Say(f,why); }
        // Every moment of a ride: the horse never leaves the yard, never goes with one who fell or left the saddle.
        void WonderRun(float dt)
        {
            if(Visiting || legends?.Rider is not {} key || Fighters.Find(x=>!x.Gone && x.Key==key) is not {} f || !RidesWonder(f)) return;
            if(f.Rides) up69=true; else if(up69 || Time.time>upAt) { WonderBack(f,"Буцефал повернувся на місце"); return; }
            if(Flat56(f.Place,YardMid)>yard69+1.2f && !Legends.CanLeaveYard(key)) { WonderBack(f,"Буцефал не виходить із двору"); return; }
            f.Stable.trialLeft-=dt; if(f.Stable.trialLeft<=0) { WonderBack(f,"Час іншому вершникові. Повертайтеся будь-коли"); return; }
            if(!f.Rides || !Legends.Observe(key,f.At.eulerAngles.y,SunHeading)) return;
            bool first=Wonder.first==""; Wonder.record=Legends.Snapshot(); Wonder.riders++; f.Stable.sun=true; if(first) Wonder.first=f.Name; FolkRevision++; SaveSoon(); Debug.Log($"WONDER69 {f.Name} turned him to the light");
            Say(f,"Буцефал дивиться на світло й опускає голову. Тепер ваш кінь може носити попону із золотим сонцем"); if(first) Announce($"{f.Name}: перший вершник Буцефала у цьому світі");
        }

        // ------------------------------------------------------------ the yard, only where the wonder has happened
        int rode69=-1;
        void ShowWonder()
        {
            if(!land || !Market56 || Addresses.Current==null) return; bool here=Wonder.here; if(!here) { if(ground69) { Destroy(ground69.gameObject); ground69=null; WonderYard=null; } return; }
            if(!ground69) SetYard(); if(!Seen64) return; var y=WonderYard; bool stands=Wonder.rider=="" && sceneAge>=scene69-10;
            if(!y.horse && stands && Resources.Load<GameObject>("Horse") is {} look) { y.horse=Instantiate(look,ground69.position+Vector3.up*.03f,Quaternion.Euler(0,0,0),ground69).GetComponent<Mount>(); y.horse.shown=true; y.horse.name="Bucephalus"; y.horse.Dress(Mount.Sun69); }
            if(y.horse && y.horse.gameObject.activeSelf!=stands) y.horse.gameObject.SetActive(stands);
            if(rode69>=0 && Wonder.riders>rode69) StartCoroutine(ThreeHoofs()); rode69=Wonder.riders;
        }
        IEnumerator ThreeHoofs() { for(int i=0;i<3;i++) { if(WonderYard && Mount.Hoof69 is {} clip) AudioSource.PlayClipAtPoint(clip,WonderYard.transform.position+Vector3.up,Loudness.Get(Conclusion.World.Mix.Effects)); yield return new WaitForSeconds(.42f); } }
        void SetYard()
        {
            var g=ground69=new GameObject("yard 69").transform; g.SetParent(Addresses.Current.transform,false); g.SetPositionAndRotation(YardMid,Quaternion.Euler(0,yardSpot.z,0)); WonderYard=g.gameObject.AddComponent<WonderPost>();
            // The rope: the same fourteen posts as in the model, open towards the trader.
            const int N=14; Vector3 P(int i) { float a=-Mathf.PI/2+.20f+i*(2*Mathf.PI-.40f)/(N-1); return new(-yard69*Mathf.Cos(a),0,-yard69*Mathf.Sin(a)); }
            for(int i=0;i+1<N;i++)
            {
                var rope=new GameObject("rope "+i); rope.transform.SetParent(g,false); var a=P(i); var b=P(i+1); rope.transform.localPosition=(a+b)/2; rope.transform.localRotation=Quaternion.LookRotation(b-a); var size=new Vector3(.12f,1.1f,(b-a).magnitude); var box=rope.AddComponent<BoxCollider>(); box.center=new(0,.55f,0); box.size=size; var o=rope.AddComponent<NavMeshObstacle>(); o.shape=NavMeshObstacleShape.Box; o.center=box.center; o.size=size; o.carving=true; o.carvingTimeToStationary=0;
            }
            if(!Seen64) return; Thing69("SunYard",g,Vector3.zero,0);
            var table=new GameObject("stone").transform; table.SetParent(g,false); table.localPosition=new(3.6f,0,yard69+1.1f); table.localRotation=Quaternion.Euler(0,0,0); Thing69("StoneTable",table,Vector3.zero,0); WonderYard.stone=table;
            var who=new GameObject("alchemist").transform; who.SetParent(table,false); who.localPosition=new(0,0,-.85f); WonderYard.master=who; Figure63(who,companionLooks[1%companionLooks.Length],Attire63.Toned(Attire63.Toned(Code63(Attire63.Khalat,Attire63.Mantle,13),0,3),2,4));
            if(sceneAge<scene69) StartCoroutine(Scene69());
        }
        // The stone is lifted, a shadow runs over the paving, then there is somebody to cast it. Whoever comes later finds only the horse: playing it again makes no second one.
        IEnumerator Scene69()
        {
            var y=WonderYard; var g=ground69; var glow=new GameObject("glow").AddComponent<Light>(); glow.transform.SetParent(y.stone,false); glow.transform.localPosition=new(0,1.3f,.2f); glow.color=new Color(1,.16f,.2f); glow.range=14; glow.intensity=0;
            var shade=new GameObject("shadow").transform; shade.SetParent(g,false); shade.localPosition=new(0,.06f,0); var dark=new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Universal Render Pipeline/Lit")); dark.SetColor("_BaseColor",new Color(.05f,.04f,.06f));
            Mount ghost=null; if(Resources.Load<GameObject>("Horse") is {} look) { ghost=Instantiate(look,shade).GetComponent<Mount>(); ghost.shown=true; ghost.Dress(Mount.Sun69); ghost.transform.localPosition=Vector3.zero; ghost.enabled=false; foreach(var r in ghost.GetComponentsInChildren<Renderer>()) { r.sharedMaterials=r.sharedMaterials.Select(_=>dark).ToArray(); r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; } }
            bool cried=false;
            while(y && g && sceneAge<scene69)
            {
                float t=(float)sceneAge; glow.intensity=Mathf.SmoothStep(0,1,t/9)*(t>24?Mathf.Clamp01((scene69-t)/8):1)*(5+1.2f*Mathf.Sin(t*6)); float run=Mathf.Clamp01((t-9)/13);
                // Flat on the stones it runs its round, smaller and smaller rings, until it stands under nothing.
                shade.gameObject.SetActive(t is >9 and <24); float a=run*Mathf.PI*5, r=(1-run)*5; shade.localPosition=new(Mathf.Sin(a)*r,.06f,Mathf.Cos(a)*r); shade.localRotation=Quaternion.Euler(0,Mathf.Lerp(a*Mathf.Rad2Deg+90,0,Mathf.Clamp01((run-.85f)/.15f)),0)*Quaternion.Euler(0,0,90); shade.localScale=new(.012f,1,1); if(ghost) ghost.transform.localScale=new(.02f,1,1);
                if(y.horse) { float rise=Mathf.SmoothStep(0,1,(t-24)/3.5f); y.horse.model.localScale=new(Mathf.Lerp(.2f,1,rise),Mathf.Max(.02f,rise),1); if(!cried) { cried=true; y.horse.Cry(); } }
                yield return null;
            }
            if(y && y.horse) y.horse.model.localScale=Vector3.one; if(glow) Destroy(glow.gameObject); if(shade) Destroy(shade.gameObject); Destroy(dark);
        }
    }
}
