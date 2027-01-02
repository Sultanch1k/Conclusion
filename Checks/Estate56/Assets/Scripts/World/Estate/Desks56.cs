using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    // The table of the tax collector by an inn. Here every household pays all it owes at once.
    public sealed class TaxDesk : MonoBehaviour { public Address inn; }

    public sealed partial class HamletServer
    {
        readonly List<TaxDesk> desks56=new();
        public IReadOnlyList<TaxDesk> Desks56=>desks56;
        const float DeskReach=3.2f;
        // Checked by Desk56Tests.Scout: level ground, nothing in the way, a walk from the door of the inn. The third number is the turn.
        static readonly Dictionary<string,Vector3> deskSpots=new()
        {
            ["З-01"]=new(197.0f,84.2f,178f),
            ["З-02"]=new(-195.4f,90.8f,-161f),
            ["З-03"]=new(-405.8f,41.2f,-1f),
            ["З-04"]=new(-910.9f,-151.3f,64f),
            ["З-05"]=new(302.0f,-106.3f,-63f),
            ["З-06"]=new(843.7f,-287.5f,-56f),
            ["З-07"]=new(-262.1f,741.8f,109f),
            ["З-08"]=new(-7.1f,695.1f,-41f),
            ["З-09"]=new(-74.4f,-744.3f,-131f),
            ["З-10"]=new(150.7f,-831.6f,4f),
        };
        void SetDesks()
        {
            SetPosts();
            foreach(var a in Addresses.Current.list)
            {
                if(a.deed!=Deed56.Inn || !deskSpots.TryGetValue(a.id,out var s)) continue;
                var g=new GameObject("desk "+a.id).transform; g.SetParent(Addresses.Current.transform,false);
                g.SetPositionAndRotation(land.Rest(new Vector3(s.x,0,s.y)),Quaternion.Euler(0,s.z,0));
                var box=g.gameObject.AddComponent<BoxCollider>(); box.center=new(0,.5f,0); box.size=new(1.7f,1,.75f);
                // The camera must not look through the roof.
                var roof=g.gameObject.AddComponent<BoxCollider>(); roof.center=new(0,2.4f,-.36f); roof.size=new(2.5f,.3f,2);
                var o=g.gameObject.AddComponent<NavMeshObstacle>(); o.shape=NavMeshObstacleShape.Box; o.center=new(0,.5f,-.4f); o.size=new(2.2f,1,1.7f); o.carving=true; o.carvingTimeToStationary=0;
                var d=g.gameObject.AddComponent<TaxDesk>(); d.inn=a; desks56.Add(d);
                if(!Dedicated.Headless) Dress(g,a.side);
            }
            SetStands60(); SetTables61(); SetTailors(); SetMace();
        }
        // Forward looks at the one who pays, the collector stands behind the table under a small roof.
        void Dress(Transform g,Side side)
        {
            var dark=Homesteads.Current?Homesteads.Current.Stuff56("WoodDark"):null; var wood=Homesteads.Current?Homesteads.Current.Stuff56("Wood"):null;
            // A primitive without a material of ours is pink in a build.
            var paper=Homesteads.Current?Homesteads.Current.Stuff56("Canvas") ?? wood:null;
            if(Trade68.Put("TaxDesk",g) is {} whole) Trade68.Tint(whole,side); else {
            GameObject Board(Vector3 at,Vector3 size,Material m,float tilt=0) { var q=GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(q.GetComponent<Collider>()); q.transform.SetParent(g,false); q.transform.localPosition=at; q.transform.localRotation=Quaternion.Euler(tilt,0,0); q.transform.localScale=size; if(m) q.GetComponent<Renderer>().sharedMaterial=m; return q; }
            Board(new(0,.92f,0),new(1.7f,.07f,.75f),wood); Board(new(0,.5f,.32f),new(1.6f,.78f,.05f),dark);
            for(int i=-1;i<2;i+=2) { Board(new(.78f*i,.45f,-.3f),new(.09f,.9f,.09f),dark); Board(new(1.05f*i,1.2f,.42f),new(.1f,2.4f,.1f),dark); Board(new(1.05f*i,1.1f,-1.15f),new(.1f,2.2f,.1f),dark); }
            Board(new(0,2.38f,-.36f),new(2.5f,.07f,2),wood,-7); Board(new(0,2.2f,.5f),new(1.3f,.34f,.06f),dark);
            // The chest, the book and some coins on the table.
            Board(new(-.5f,1.06f,-.05f),new(.42f,.22f,.3f),dark); Board(new(-.5f,1.19f,-.05f),new(.44f,.05f,.32f),wood); var leaf=Board(new(.12f,.975f,-.05f),new(.44f,.03f,.32f),paper);
            if(!paper) Destroy(leaf); var ink=new MaterialPropertyBlock(); ink.SetColor("_BaseColor",new Color(.93f,.88f,.74f)); leaf.GetComponent<Renderer>().SetPropertyBlock(ink);
            var gold=new MaterialPropertyBlock(); gold.SetColor("_BaseColor",new Color(.88f,.68f,.22f));
            void Coin(Vector3 at,float size,float thick,bool up) { if(!paper) return; var q=GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(q.GetComponent<Collider>()); q.transform.SetParent(g,false); q.transform.localPosition=at; if(up) q.transform.localRotation=Quaternion.Euler(90,0,0); q.transform.localScale=new(size,thick,size); q.GetComponent<Renderer>().sharedMaterial=paper; q.GetComponent<Renderer>().SetPropertyBlock(gold); }
            Coin(new(.52f,.985f,.06f),.07f,.025f,false); Coin(new(.6f,.975f,-.04f),.07f,.015f,false); Coin(new(0,2.2f,.54f),.24f,.012f,true);
            }
            // Somebody of this country sits over the book. He is a picture only and has no day of his own.
            var like=folk.FirstOrDefault(n=>n && !n.feminine && n.country48==side && n.craft is not ("гетьман" or "цар московський" or "кримський хан" or "кошовий отаман")) ?? folk.FirstOrDefault(n=>n && !n.feminine);
            if(like && like.GetComponentInChildren<Animator>(true) is {} source)
            {
                var man=Instantiate(source.gameObject,g); man.name="collector"; man.SetActive(true); man.transform.localPosition=new(0,0,-.75f); man.transform.localRotation=Quaternion.identity;
                foreach(var c in man.GetComponentsInChildren<Collider>(true)) Destroy(c); foreach(var c in man.GetComponentsInChildren<MonoBehaviour>(true)) Destroy(c);
                foreach(var r in man.GetComponentsInChildren<Renderer>(true)) r.enabled=true;
            }
        }
        static float Flat56(Vector3 a,Vector3 b)=>new Vector2(a.x-b.x,a.z-b.z).magnitude;
        internal static bool AtDesk(Vector3 p,TaxDesk d,float spare=0)=>d && Mathf.Abs(p.y-d.transform.position.y)<2 && Flat56(p,d.transform.position)<DeskReach+spare;
        bool AtDesk(Fighter f)=>desks56.Exists(d=>AtDesk(f.Place,d,Late));
        public bool ByDesk=>desks56.Exists(d=>AtDesk(player.transform.position,d));
        public TaxDesk NearestDesk { get { var p=Outer(player.transform.position); return desks56.OrderBy(d=>Flat56(p,d.transform.position)).FirstOrDefault(); } }
        // Where one stands to pay.
        public Vector3 BeforeDesk(TaxDesk d)=>land.Rest(d.transform.position+d.transform.forward*1.3f);
    }
}
