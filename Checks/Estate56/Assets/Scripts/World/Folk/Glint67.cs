using System.Collections.Generic;
using UnityEngine;

namespace Conclusion.World
{
    // Block 67: a stone on a hand or in an ear is a few pixels. A spark that runs over it now and then tells everybody that it is there.
    public sealed class Glint67 : MonoBehaviour
    {
        Transform bone; Vector3 spot; Color tone; MeshRenderer star; float size, from, next; SkinnedMeshRenderer like; static Mesh shape; static Material paint; static MaterialPropertyBlock block;
        static readonly Dictionary<string,(Color tone,float size)> kinds=new() { ["Ring_Ruby"]=(new(1,.55f,.50f),.085f), ["Ring_Diamond"]=(new(.80f,.95f,1),.12f), ["Earring_Ruby"]=(new(1,.58f,.50f),.075f), ["Brooch_Diamond"]=(new(.82f,.95f,1),.13f), ["Chain_Gold"]=(new(1,.86f,.50f),.09f) };
        public static void Hang(SkinnedMeshRenderer r,string part)
        {
            if(!kinds.TryGetValue(part,out var k) || !r.sharedMesh) return; var m=r.sharedMesh; var box=m.subMeshCount>1?m.GetSubMesh(1).bounds:m.bounds; var binds=m.bindposes; int best=-1; float least=float.MaxValue;
            // The bone it sits on: the one the stone is nearest to in the rest pose.
            for(int i=0;i<binds.Length && i<r.bones.Length;i++) { if(!r.bones[i]) continue; bool meant=part.StartsWith("Ring_")?r.bones[i].name.EndsWith("Hand"):part.StartsWith("Earring")?r.bones[i].name=="Head":r.bones[i].name.EndsWith("Chest"); if(!meant) continue; float d=binds[i].MultiplyPoint3x4(box.center).sqrMagnitude; if(d<least) { least=d; best=i; } }
            if(best<0) return; var g=r.gameObject.AddComponent<Glint67>(); g.like=r; g.bone=r.bones[best]; g.spot=binds[best].MultiplyPoint3x4(box.center); g.tone=k.tone; g.size=k.size; g.next=Time.time+Random.value*2;
        }
        static void Ready()
        {
            if(paint) return; paint=Resources.Load<Material>("Glint67"); const int N=8; var v=new Vector3[N+1]; var c=new Color[N+1]; var t=new int[N*6]; c[0]=Color.white; for(int i=0;i<N;i++) { float a=i*Mathf.PI/4, l=i%2==1?.075f:i%4==0?.5f:.34f; v[i+1]=new(Mathf.Sin(a)*l,Mathf.Cos(a)*l); c[i+1]=i%2==1?new(1,1,1,.6f):new(1,1,1,0); int j=(i+1)%N; t[i*3]=0; t[i*3+1]=i+1; t[i*3+2]=j+1; t[N*3+i*3]=0; t[N*3+i*3+1]=j+1; t[N*3+i*3+2]=i+1; } shape=new Mesh{name="glint",vertices=v,colors=c,triangles=t}; shape.RecalculateBounds(); block=new();
        }
        void LateUpdate()
        {
            if(Time.time<next || !bone) { if(star && star.enabled) star.enabled=false; return; } var eye=GlintEye?GlintEye:Camera.main; if(!eye || !like.isVisible) { next=Time.time+.5f; return; }
            if(!star) { Ready(); if(!paint) { enabled=false; return; } var g=new GameObject("spark"); g.layer=gameObject.layer; g.transform.SetParent(transform.parent,false); g.AddComponent<MeshFilter>().sharedMesh=shape; star=g.AddComponent<MeshRenderer>(); star.sharedMaterial=paint; star.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; }
            if(!star.enabled || from<=0) from=Time.time; float t=(Time.time-from)/.75f; if(t>=1) { star.enabled=false; from=0; next=Time.time+1.3f+Random.value*2.2f; return; }
            var at=bone.TransformPoint(spot); var way=eye.transform.position-at; float far=way.magnitude; if(far>32) { star.enabled=false; next=Time.time+1; return; } star.enabled=true; float grow=Mathf.Sin(t*Mathf.PI)*size*Mathf.Clamp(far/3.2f,.8f,2.6f); star.transform.SetPositionAndRotation(at+way/far*.03f,eye.transform.rotation*Quaternion.Euler(0,0,t*50-25)); var up=star.transform.parent.lossyScale; star.transform.localScale=new Vector3(grow/up.x,grow/up.y,grow/up.z); block.SetColor("_BaseColor",new Color(tone.r,tone.g,tone.b,Mathf.Sin(t*Mathf.PI))); star.SetPropertyBlock(block);
        }
        // The glass of the tailor has an eye of its own.
        public static Camera GlintEye;
        void OnDisable() { if(star) star.enabled=false; }
        void OnDestroy() { if(star) Destroy(star.gameObject); }
    }
}
