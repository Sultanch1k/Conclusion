using System;
using System.Collections.Generic;
using UnityEngine;

namespace Conclusion.World
{
    // Block 64. The same game of clean blows as at the rock, now at the workshop. Whoever does not play gets his things at the usual time.
    public sealed partial class HamletServer
    {
        public WorldSite Bench=>Hero.Bench;
        // The workshop beside him that is at work.
        WorldSite BusyBench(Fighter f,float spare=0)
        {
            WorldSite best=null; float near=interactionRange+spare;
            foreach(var s in sites) if(s && s.isActiveAndEnabled && s.Shop is {Busy:true}) { float d=s.Away(f.Place,out _); if(d<near) { near=d; best=s; } }
            return best;
        }
        public WorldSite BenchNear=>Helpless || Work?null:BusyBench(Hero);
        bool Engage(Fighter f,float spare)
        {
            if(f.Work || f.Helpless || f.Airborne || f.Rides || BusyBench(f,spare) is not {} s) return false;
            f.Bench=s; f.benchFrom=f.Place; f.Rhythm.Begin(s); var to=s.transform.position-f.Place; to.y=0; if(to.sqrMagnitude>.01f) f.At.rotation=Quaternion.LookRotation(to); return true;
        }
        // One clean blow takes off as much time as the pace of the hand is worth, never more than twice the usual.
        void Forge64(Fighter f)
        {
            var b=f.Rhythm; double real=Rhythm.Span*Rhythm.Gain*b.Streak/Rhythm.Best; f.Bench.Shop.Hasten(real*gameSecondsPerSecond*Math.Min(Speed,farm.normal));
        }
        static WorldSite Target64(Fighter f)
        {
            if(f.Work) { f.Bench=null; return f.Work; }
            if(f.Bench && (f.Helpless || !f.Bench.isActiveAndEnabled || f.Bench.Shop is not {Busy:true} || (f.Place-f.benchFrom).sqrMagnitude>.8f)) f.Bench=null; return f.Bench;
        }

        // ------------------------------------------------------------ what is seen: fire, smoke and chips
        sealed class ShopLife { public Light fire; public ParticleSystem smoke, flame; public Vector3 top, mouth; public float next, nextFlame, seed; }
        readonly Dictionary<WorldSite,ShopLife> lively=new(); float livelyAt; ParticleSystem chips, sparks; static Material chipStuff, sparkStuff, smokeStuff;
        static ParticleSystem Small(string name,Transform on,Material stuff,float weight,int most)
        {
            var g=new GameObject(name); g.transform.SetParent(on,false); g.SetActive(false); var p=g.AddComponent<ParticleSystem>(); var m=p.main; m.loop=true; m.playOnAwake=true; m.gravityModifier=weight; m.simulationSpace=ParticleSystemSimulationSpace.World; m.maxParticles=most;
            var e=p.emission; e.enabled=false; var s=p.shape; s.enabled=false; var r=g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial=stuff; r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; return p;
        }
        // It comes, grows and goes: how large and how dense from the first moment to the last.
        static void Fade(ParticleSystem p,Color from,Color to,float grow)
        {
            var c=p.colorOverLifetime; c.enabled=true; var h=new Gradient(); h.SetKeys(new[]{new GradientColorKey(from,0),new GradientColorKey(to,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(from.a,.18f),new GradientAlphaKey(0,1)}); c.color=h; var z=p.sizeOverLifetime; z.enabled=true; z.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,grow<1?1:1/grow,1,grow<1?grow:1)); p.gameObject.SetActive(true);
        }
        static bool Seen64=>!Dedicated.Headless && SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null;
        static bool Stuffs() { if(!chipStuff) { chipStuff=Resources.Load<Material>("Work/Chip"); sparkStuff=Resources.Load<Material>("Work/Spark"); smokeStuff=Resources.Load<Material>("Work/Smoke"); } return chipStuff && sparkStuff && smokeStuff; }
        static bool Fiery(SiteKind k)=>k is SiteKind.Oven or SiteKind.Forge or SiteKind.Kiln or SiteKind.Brew;
        // Chips of wood, splinters of stone or sparks of iron, the more of them the longer the chain.
        public void Chips(int streak)
        {
            var s=Work?Work:Bench; if(!s || !Seen64 || !Stuffs()) return; var t=player.transform; var way=s.transform.position-t.position; way.y=0; float far=way.magnitude; way=far>.1f?way/far:t.forward;
            if(!Work && s.kind==SiteKind.Forge)
            {
                if(!sparks) { sparks=Small("sparks",transform,sparkStuff,.9f,160); var r=sparks.GetComponent<ParticleSystemRenderer>(); r.renderMode=ParticleSystemRenderMode.Stretch; r.velocityScale=.035f; r.lengthScale=1; Fade(sparks,new Color(1,.78f,.35f,1),new Color(1,.28f,.06f,1),.5f); }
                var at=t.position+way*Mathf.Clamp(far-.1f,.6f,1.1f)+Vector3.up*.95f; for(int i=0;i<12+streak*4;i++) { var v=UnityEngine.Random.insideUnitSphere*2.6f; v.y=Mathf.Abs(v.y)*1.1f+.5f; sparks.Emit(new ParticleSystem.EmitParams{position=at,velocity=v,startLifetime=UnityEngine.Random.Range(.25f,.65f),startSize=UnityEngine.Random.Range(.02f,.045f)},1); } return;
            }
            if(!chips) { chips=Small("chips",transform,chipStuff,1.2f,120); var r=chips.GetComponent<ParticleSystemRenderer>(); r.renderMode=ParticleSystemRenderMode.Mesh; var cube=GameObject.CreatePrimitive(PrimitiveType.Cube); r.mesh=cube.GetComponent<MeshFilter>().sharedMesh; Destroy(cube); chips.gameObject.SetActive(true); }
            var tint=new MaterialPropertyBlock(); tint.SetColor("_BaseColor",Work && Rocky(s)?new Color(.62f,.60f,.56f):s.Plot!=null?new Color(.87f,.72f,.35f):!Work && s.kind==SiteKind.Oven?new Color(.95f,.9f,.8f):new Color(.72f,.50f,.28f)); chips.GetComponent<ParticleSystemRenderer>().SetPropertyBlock(tint);
            bool low=s.Plot!=null; var spot=t.position+way*(low?.6f:.75f)+Vector3.up*(low?.35f:1.02f); for(int i=0;i<5+streak;i++) chips.Emit(new ParticleSystem.EmitParams{position=spot+UnityEngine.Random.insideUnitSphere*.08f,velocity=UnityEngine.Random.insideUnitSphere*1.5f-way*.6f+Vector3.up*UnityEngine.Random.Range(.6f,1.9f),startLifetime=UnityEngine.Random.Range(.35f,.8f),startSize3D=new Vector3(UnityEngine.Random.Range(.02f,.05f),UnityEngine.Random.Range(.006f,.014f),UnityEngine.Random.Range(.012f,.03f)),rotation3D=UnityEngine.Random.insideUnitSphere*180},1);
        }
        void ShowShops()
        {
            if(!Seen64 || !player || sites==null) return;
            if(Time.time>=livelyAt) { livelyAt=Time.time+.5f; foreach(var s in sites) if(s && s.isActiveAndEnabled && Fiery(s.kind) && s.Shop is {Busy:true} && !lively.ContainsKey(s) && (s.transform.position-player.transform.position).sqrMagnitude<1600 && Stuffs()) lively[s]=Kindle64(s); }
            WorldSite gone=null; float hour=(float)(Seconds/3600%24), day=hour is >7 and <19?.4f:1;
            foreach(var (s,l) in lively)
            {
                bool on=s && s.isActiveAndEnabled && s.Shop is {Busy:true}; if(!on) { l.fire.intensity=Mathf.MoveTowards(l.fire.intensity,0,Time.deltaTime*3); if(l.fire.intensity<=0) { Destroy(l.fire.gameObject,3); gone=s; } continue; }
                l.fire.intensity=(s.kind==SiteKind.Oven?1.5f:2.4f)*day*(.85f+.15f*Mathf.PerlinNoise(l.seed,Time.time*3.1f)+.06f*Mathf.Sin(Time.time*17+l.seed));
                if(l.smoke && Time.time>=l.next) { l.next=Time.time+.22f; l.smoke.Emit(new ParticleSystem.EmitParams{position=l.top+UnityEngine.Random.insideUnitSphere*.05f,velocity=new Vector3(UnityEngine.Random.Range(.05f,.3f),UnityEngine.Random.Range(.6f,.95f),UnityEngine.Random.Range(-.1f,.1f)),startLifetime=UnityEngine.Random.Range(2.4f,3.6f),startSize=UnityEngine.Random.Range(.7f,1.15f),rotation=UnityEngine.Random.Range(0,360f)},1); }
                if(l.flame && Time.time>=l.nextFlame) { l.nextFlame=Time.time+.05f; l.flame.Emit(new ParticleSystem.EmitParams{position=l.mouth+UnityEngine.Random.insideUnitSphere*.11f,velocity=Vector3.up*UnityEngine.Random.Range(.25f,.6f),startLifetime=UnityEngine.Random.Range(.3f,.6f),startSize=UnityEngine.Random.Range(.14f,.28f)},1); }
            }
            if(gone is not null) lively.Remove(gone);
        }
        ShopLife Kindle64(WorldSite s)
        {
            var box=new Bounds(s.transform.position,Vector3.zero); foreach(var r in s.GetComponentsInChildren<MeshRenderer>()) if(r.enabled) box.Encapsulate(r.bounds); var g=new GameObject("fire64").transform; g.SetParent(transform,false); var to=(s.access?s.access.position:player.transform.position)-box.center; to.y=0; to=to.normalized; float deep=Mathf.Min(box.extents.x,box.extents.z); g.position=new Vector3(box.center.x,box.min.y+.85f,box.center.z)+to*(deep+.25f);
            var l=g.gameObject.AddComponent<Light>(); l.type=LightType.Point; l.color=new Color(1,.58f,.26f); l.range=4; l.shadows=LightShadows.None; l.intensity=0; var life=new ShopLife{fire=l,seed=s.transform.position.x*7,top=new(box.center.x,box.max.y-.05f,box.center.z)};
            // Under a roof the smoke goes up the chimney. A bare anvil has none.
            if(!s.Inner && box.size.y>1.4f) { life.smoke=Small("smoke64",g,smokeStuff,-.015f,60); Fade(life.smoke,new Color(.66f,.65f,.64f,.62f),new Color(.86f,.86f,.86f,.4f),2.6f); }
            if(s.kind==SiteKind.Oven) { life.mouth=box.center+to*(deep*.72f); life.mouth.y=box.min.y+box.size.y*.40f; life.flame=Small("flame64",g,sparkStuff,0,40); Fade(life.flame,new Color(1,.72f,.25f,.9f),new Color(1,.25f,.05f,.8f),.3f); }
            return life;
        }
    }
}
