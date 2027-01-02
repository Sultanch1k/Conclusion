using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    [Serializable] public sealed class Plan65 { public int lots; public Piece65[] list={}; }
    [Serializable] public struct Piece65 { public string id; public Vector3 at; public float turn, size; }

    // Block 65: what stands between the houses of the capitals. The same list on every computer, so that nobody walks through a wall of somebody else.
    // The scene itself stays as it is.
    public static class Town65
    {
        public static bool Off;
        public static Transform Root { get; private set; }
        internal static void Raise(HamletServer host)
        {
            Root=null; var text=Resources.Load<TextAsset>("Arch/plan"); if(Off || !text || !host.land) return; var plan=JsonUtility.FromJson<Plan65>(text.text); if(plan.lots!=host.land.lots.Length) return;
            Root=new GameObject("Town65").transform; var seats=new List<WorldSite>(); var kit=new Dictionary<string,GameObject>();
            foreach(var p in plan.list)
            {
                if(!kit.TryGetValue(p.id,out var look)) kit[p.id]=look=Resources.Load<GameObject>("Arch/"+p.id); if(!look) continue;
                var g=UnityEngine.Object.Instantiate(look,host.land.Rest(p.at),Quaternion.Euler(0,p.turn,0),Root); g.name=p.id; g.transform.localScale=Vector3.one*p.size; Stand(g,p.id); if(p.id=="Seat65") seats.Add(Rest(g.transform,seats.Count));
            }
            host.sites=Array.FindAll(host.sites,s=>s && !s.name.StartsWith(Bench)); int had=host.sites.Length; Array.Resize(ref host.sites,had+seats.Count); seats.CopyTo(host.sites,had); if(!Dedicated.Headless) Root.gameObject.AddComponent<Lamps65>();
        }
        // Anybody may sit down here. The number of the lot belongs to nobody, so that no family takes the bench for its own.
        const string Bench="Street seat ";
        static WorldSite Rest(Transform seat,int n)
        {
            var g=new GameObject(Bench+n); g.transform.SetParent(seat,false); g.transform.localRotation=Quaternion.Euler(0,180,0); var s=g.AddComponent<WorldSite>(); s.kind=SiteKind.Seat; s.Lot=-9; s.access=new GameObject("Approach").transform; s.access.SetParent(g.transform,false); s.access.localPosition=Vector3.forward*.75f; return s;
        }
        // Solid for people, horses and the eye of the camera, and a hole in the ground that people can walk on.
        static void Stand(GameObject g,string id)
        {
            void Box(Vector3 mid,Vector3 size) { var b=g.AddComponent<BoxCollider>(); b.center=mid; b.size=size; }
            void Carve(Vector3 mid,Vector3 size) { var o=g.AddComponent<NavMeshObstacle>(); o.shape=NavMeshObstacleShape.Box; o.center=mid; o.size=size; o.carving=true; o.carveOnlyStationary=true; }
            void Round(float r,float h) { var c=g.AddComponent<CapsuleCollider>(); c.radius=r; c.height=h; c.center=Vector3.up*h/2; }
            if(id.StartsWith("Garden_"))
            {
                const float X=2.5f, Z=1.7f, H=1; Box(new(0,H/2,Z),new(2*X,H,.2f)); Box(new(-X,H/2,0),new(.2f,H,2*Z)); Box(new(X,H/2,0),new(.2f,H,2*Z)); float w=X-.55f; Box(new(-X+w/2,H/2,-Z),new(w,H,.2f)); Box(new(X-w/2,H/2,-Z),new(w,H,.2f)); Carve(new(0,.5f,0),new(2*X+.3f,1.4f,2*Z+.3f)); return;
            }
            if(id.StartsWith("Arch_")) { float r=id=="Arch_Host"?1.85f:id=="Arch_Crown"?1.7f:2.1f; Box(Vector3.up*1.6f,new(r*2,3.2f,r*2)); Carve(Vector3.up,new(r*2+.3f,2.5f,r*2+.3f)); return; }
            if(id=="Seat65") { Box(new(0,.35f,0),new(1.7f,.7f,.4f)); Carve(Vector3.up*.4f,new(1.7f,1,.45f)); return; }
            Round(id=="Lamp65"?.09f:.2f,2.2f); Carve(Vector3.up*.6f,new(.4f,1.4f,.4f));
        }
    }
}
