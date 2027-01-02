using UnityEngine;

namespace Conclusion.World
{
    // The rod in the hands, its line, the float and the fish on the hook. Everybody sees the same, only the fish itself is seen by its master.
    public sealed partial class HandView
    {
        [Header("Rod: the thick and the thin end in the space of its mesh")] public Vector3 rodButt;
        public Vector3 rodTip;
        [Tooltip("Metres")] public float rodLong=2.5f;
        public Mesh bob;
        public Material[] bobMaterials;
        LineRenderer line;
        Transform floater, prize;
        readonly LineRenderer[] rings=new LineRenderer[4];
        readonly float[] ringAt=new float[4];
        int ring;
        float cast, bend, nextRing, thrown;
        bool wasOut, ducked;
        Vector3 water, shore;
        Cast seen;

        // Back to an empty hand, or to another thing.
        void HideRod()
        {
            if(!line) return;
            line.enabled=false;
            floater.gameObject.SetActive(false);
            prize.gameObject.SetActive(false);
            cast=0; wasOut=false;
        }

        void Rod()
        {
            if(!line) MakeLine();
            if(!puppet) TryGetComponent(out puppet);
            var f=pose.Fighter;
            var a=puppet?null:f?.Line;
            bool on=a!=null || puppet && puppet.Now.Has(Look.Aims) && puppet.Now.item==(byte)Item.Rod;
            var stage=a?.stage ?? Cast.Wait;
            if(on) water=a!=null?a.at:puppet.transform.position+Vector3.up*1.35f+puppet.Now.Way*(puppet.Now.pull*14);
            if(on && !wasOut) { thrown=Time.time; ducked=false; shore=pose.figure.position; }
            cast=Mathf.MoveTowards(cast,on?1:0,Time.deltaTime*(on?5:3));
            float w=Mathf.SmoothStep(0,1,cast);
            var ahead=pose.figure.forward;
            if(on || cast>0) { var to=water-pose.figure.position; to.y=0; if(to.sqrMagnitude>.1f) ahead=Vector3.Slerp(ahead,to.normalized,w); }
            // Over the shoulder and forward again.
            float flight=Mathf.Clamp01((Time.time-thrown)/.75f);
            float rise=38;
            if(on && flight<1) rise=flight<.35f?Mathf.Lerp(38,128,flight/.35f):Mathf.Lerp(128,30,Mathf.SmoothStep(0,1,(flight-.35f)/.4f));
            else if(on) rise=stage==Cast.Reel && a!=null?Mathf.Lerp(34,66,a.tension):stage==Cast.Caught?74:stage==Cast.Bite?22:30;
            bend=Mathf.Lerp(bend,rise,1-Mathf.Exp(-Time.deltaTime*(flight<1?26:9)));
            float up=Mathf.Lerp(62,bend,w)*Mathf.Deg2Rad;
            var dir=ahead*Mathf.Cos(up)+Vector3.up*Mathf.Sin(up);
            var side=Vector3.Cross(Vector3.up,ahead).normalized;
            if(a!=null && stage==Cast.Reel) dir=Quaternion.AngleAxis(Mathf.Sin(a.age*2.3f)*9*a.Burst,Vector3.up)*dir;
            var rest=Fist(right,rightArm);
            var grip=Vector3.Lerp(rest,chest.position+ahead*.27f-Vector3.up*.20f+side*.07f,w);
            if(w>0)
            {
                Reach(rightShoulder,rightArm,right,grip-dir*.02f,side-Vector3.up*.8f,w);
                Reach(leftShoulder,leftArm,left,grip+dir*.27f,-side-Vector3.up*.8f,w);
            }
            var axis=rodTip-rodButt;
            float size=rodLong/Mathf.Max(.01f,axis.magnitude);
            var m=model.transform;
            m.localScale=Vector3.one*size;
            m.rotation=Quaternion.FromToRotation(axis.normalized,dir);
            m.position=grip-dir*.18f-m.rotation*(rodButt*size);
            var tip=m.TransformPoint(rodTip);

            line.enabled=on || cast>.02f;
            bool afloat=on && (flight>=.6f);
            var bobAt=water;
            if(on)
            {
                if(flight<1) bobAt=flight<.35f?tip-Vector3.up*.35f:Vector3.Lerp(tip,water,Mathf.Clamp01((flight-.35f)/.6f))+Vector3.up*(Mathf.Sin(Mathf.Clamp01((flight-.35f)/.6f)*Mathf.PI)*.9f);
                else
                {
                    float wave=Mathf.Sin(Time.time*1.7f)*.012f, dive=0;
                    if(stage==Cast.Bite) dive=.20f+.05f*Mathf.Sin(Time.time*21);
                    else if(a!=null && a.Touched) dive=.05f+.035f*Mathf.Sin(Time.time*26);
                    if(a!=null && stage is Cast.Reel or Cast.Caught)
                    {
                        // The nearer the fish is, the shorter the line. It runs from side to side.
                        var home=shore+ahead*1.7f; home.y=water.y;
                        bobAt=Vector3.Lerp(water,home,(1-a.left)*.85f)+side*(Mathf.Sin(a.age*1.7f+a.seed)*.8f*a.Burst*a.left);
                        dive=.08f;
                    }
                    bobAt+=Vector3.up*(wave-dive);
                }
                if(stage==Cast.Caught) bobAt=Vector3.Lerp(bobAt,tip-Vector3.up*.75f,Mathf.SmoothStep(0,1,(a?.age ?? 0)*2.4f));
            }
            else bobAt=tip-Vector3.up*.6f;
            floater.gameObject.SetActive(line.enabled && stage!=Cast.Caught);
            floater.SetPositionAndRotation(bobAt,Quaternion.identity);
            bool shown=on && stage==Cast.Caught;
            prize.gameObject.SetActive(shown);
            if(shown && a!=null)
            {
                prize.localScale=Vector3.one*Mathf.Lerp(.20f,.62f,Mathf.Sqrt(a.kg/38));
                prize.SetPositionAndRotation(bobAt-Vector3.up*prize.localScale.x*.8f,Quaternion.AngleAxis(Mathf.Sin(Time.time*17)*16*Mathf.Clamp01(1.6f-a.age),ahead)*Quaternion.LookRotation(side)*Quaternion.Euler(0,0,90));
            }
            float sag=on && stage==Cast.Reel && a!=null?Mathf.Lerp(.5f,0,a.tension*1.6f):flight<1?.1f:stage==Cast.Caught?0:.35f;
            for(int i=0;i<line.positionCount;i++)
            {
                float k=i/(line.positionCount-1f);
                line.SetPosition(i,Vector3.Lerp(tip,bobAt+Vector3.up*.06f,k)-Vector3.up*(Mathf.Sin(k*Mathf.PI)*sag));
            }

            if(afloat && flight>=.94f && !ducked) { ducked=true; Splash(water,.8f); }
            if(on && a!=null && stage!=seen && stage is Cast.Bite or Cast.Reel or Cast.Caught) { Splash(bobAt,1); nextRing=Time.time+.5f; }
            if(on && a!=null && stage==Cast.Reel && Time.time>nextRing) { nextRing=Time.time+.45f; Splash(bobAt,.4f+.6f*a.Burst); }
            seen=stage;
            wasOut=on;
        }

        void MakeLine()
        {
            line=Thread("Fishing line",10,.008f);
            GameObject Thing(string name,Mesh mesh,Material[] paint,float size)
            {
                var g=new GameObject(name);
                g.transform.SetParent(transform,false);
                g.AddComponent<MeshFilter>().sharedMesh=mesh;
                g.AddComponent<MeshRenderer>().sharedMaterials=paint ?? new Material[0];
                g.transform.localScale=Vector3.one*size;
                g.SetActive(false);
                return g;
            }
            floater=Thing("Float",bob,bobMaterials,.085f).transform;
            var fish=System.Array.Find(items,i=>i.item==Item.Fish && i.mesh);
            prize=Thing("Catch",fish.mesh,fish.materials,.3f).transform;
            for(int i=0;i<rings.Length;i++)
            {
                rings[i]=Thread("Ring",25,.03f);
                rings[i].loop=true;
                ringAt[i]=-10;
                rings[i].gameObject.AddComponent<Ripple>();
            }
        }
        LineRenderer Thread(string name,int points,float wide)
        {
            var l=new GameObject(name).AddComponent<LineRenderer>();
            l.transform.SetParent(transform,false);
            l.sharedMaterial=cord;
            l.positionCount=points;
            l.widthMultiplier=wide;
            l.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            l.enabled=false;
            return l;
        }
        void Splash(Vector3 at,float loud)
        {
            at.y=water.y+.02f;
            rings[ring].GetComponent<Ripple>().Go(at,.35f+.5f*loud);
            ring=(ring+1)%rings.Length;
            var set=VillagerSound.Kit?VillagerSound.Kit.splash:null;
            if(set!=null && set.Length>0) AudioSource.PlayClipAtPoint(set[Random.Range(0,set.Length)],at,.7f*loud*Loudness.Get(Mix.Effects));
        }
    }

    // One ring on the water. It widens, grows thin and is gone.
    sealed class Ripple : MonoBehaviour
    {
        LineRenderer line;
        Vector3 at;
        float age=9, wide;
        internal void Go(Vector3 at,float wide) { line??=GetComponent<LineRenderer>(); this.at=at; this.wide=wide; age=0; line.enabled=true; Draw(); }
        void LateUpdate()
        {
            if(!line || !line.enabled) return;
            age+=Time.deltaTime;
            if(age>1.1f) { line.enabled=false; return; }
            Draw();
        }
        void Draw()
        {
            float r=.08f+wide*(1-Mathf.Exp(-age*2.6f));
            line.widthMultiplier=.035f*(1-age/1.15f);
            for(int i=0;i<line.positionCount;i++) { float a=i*Mathf.PI*2/line.positionCount; line.SetPosition(i,at+new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r)); }
        }
    }
}
