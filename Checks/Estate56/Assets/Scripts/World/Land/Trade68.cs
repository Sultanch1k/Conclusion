using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    [Serializable] public struct Thing68 { public string kind; public Vector3 at; public float yaw; }
    [Serializable] public sealed class Things68 { public Thing68[] list={}; }

    // Block 68: the fourteen trades and post stations stood in houses put together from plain boxes. Each gets a real house of the map, in the manner of its country.
    // The scene stays as it is: the boxes are left out of the models (Trade68Art), the things around the house stay, and nothing of the trade itself changes.
    public static class Trade68
    {
        public struct Plan { public string house; public float size, wall; public bool chimney; public float drop; }
        // Which house, how big, how far its front wall is from its middle; whether the old chimney stays and how far it comes down.
        public static readonly Dictionary<string,Plan> Plans=new()
        {
            ["Banya"]=new(){house="Komora",size=.95f,wall=2.5f,chimney=true,drop=2.2f}, ["YamTsar"]=new(){house="Tsar_House",size=1,wall=2.9f},
            ["Kavyarnia"]=new(){house="Khan_House",size=.95f,wall=3}, ["Archery"]=new(){house="Komora",size=.9f,wall=2.5f}, ["YamKhan"]=new(){house="Khata",size=.95f,wall=2.5f},
            ["Fence"]=new(){house="TownHouse",size=1,wall=3.1f}, ["Barber"]=new(){house="Crown_House",size=.85f,wall=3.1f}, ["YamCrown"]=new(){house="Customs",size=1,wall=2.1f},
            ["Shynok"]=new(){house="Khata",size=1,wall=2.5f}, ["Smoke"]=new(){house="Kuznia",size=.8f,wall=2.5f}, ["YamSich"]=new(){house="Khata",size=.85f,wall=2.5f},
            ["Bakery"]=new(){house="Host_House",size=.95f,wall=2.5f}, ["Hunters"]=new(){house="Outpost",size=1.15f,wall=2f}, ["YamHost"]=new(){house="Kuznia",size=.95f,wall=2.5f}
        };
        public static readonly List<GameObject> All=new();
        public static BoxCollider HallOf(Transform things)=>things.GetComponentsInChildren<BoxCollider>(true).Where(c=>c.name=="Solid").OrderByDescending(c=>c.size.x*c.size.y*c.size.z).FirstOrDefault();
        internal static void Raise(HamletServer host)
        {
            All.Clear(); if(!Dedicated.Headless) { Wreath(); Raw(host); Horses(); }
            var faces=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Where(r=>r.GetComponentInParent<LODGroup>()).ToArray();
            foreach(var things in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(t=>t.name=="Things" && t.parent && Plans.ContainsKey(t.parent.name)).ToArray())
            {
                var plan=Plans[things.parent.name]; var hall=HallOf(things); if(!hall || hall.size.x<4) continue; var frame=hall.transform; var mid=frame.TransformPoint(hall.center);
                // The nearest house of that kind wears the colours of this country.
                var like=faces.Where(r=>r && r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh && f.sharedMesh.name==plan.house && !r.GetComponentInParent<Building>()).OrderBy(r=>(r.transform.position-mid).sqrMagnitude).FirstOrDefault(); if(!like) { Debug.LogWarning("No house for "+things.parent.name); continue; }
                var model=like.GetComponentInParent<LODGroup>(); var g=new GameObject("Trade 68 "+things.parent.name); float ground=mid.y-hall.size.y/2-.2f; var at=frame.TransformPoint(hall.center+new Vector3(0,0,-hall.size.z/2+plan.wall*plan.size)); at.y=ground; g.transform.SetPositionAndRotation(at,Quaternion.Euler(0,frame.eulerAngles.y+180,0));
                var lods=model.GetLODs(); var mine=new List<LOD>(); Bounds box=default; bool first=true;
                foreach(var l in lods)
                {
                    var list=new List<Renderer>(); foreach(var r in l.renderers) { if(!r || !r.TryGetComponent<MeshFilter>(out var f) || !f.sharedMesh) continue; var c=new GameObject(f.sharedMesh.name); c.transform.SetParent(g.transform,false); var m=model.transform.worldToLocalMatrix*r.transform.localToWorldMatrix; c.transform.localPosition=m.GetColumn(3); c.transform.localRotation=m.rotation; c.transform.localScale=m.lossyScale; c.AddComponent<MeshFilter>().sharedMesh=f.sharedMesh; var face=c.AddComponent<MeshRenderer>(); face.sharedMaterials=r.sharedMaterials; list.Add(face); if(first) { var b=f.sharedMesh.bounds; box=new Bounds(m.MultiplyPoint3x4(b.center),Vector3.zero); for(int i=0;i<8;i++) box.Encapsulate(m.MultiplyPoint3x4(b.center+Vector3.Scale(b.extents,new Vector3((i&1)*2-1,(i&2)-1,(i&4)/2-1)))); first=false; } }
                    mine.Add(new LOD(l.screenRelativeTransitionHeight,list.ToArray()));
                }
                g.transform.localScale=Vector3.one*plan.size; var group=g.AddComponent<LODGroup>(); group.SetLODs(mine.ToArray()); group.RecalculateBounds(); g.transform.SetParent(things.parent,true); All.Add(g);
                // Walls of its own, unless Walls67 knows the model. The box of the old house goes.
                hall.enabled=false; if(hall.TryGetComponent<NavMeshObstacle>(out var old)) old.enabled=false;
                if(!g.GetComponentsInChildren<MeshRenderer>().Any(r=>Walls67.Meant(r,out _))) { var walls=new GameObject(Walls67.Mark); walls.transform.SetParent(g.transform,false); var b=walls.AddComponent<BoxCollider>(); b.center=new Vector3(box.center.x,box.size.y*.35f,0); b.size=new Vector3(box.size.x-1.5f,box.size.y*.7f+1,plan.wall*2); var o=walls.AddComponent<NavMeshObstacle>(); o.shape=NavMeshObstacleShape.Box; o.center=b.center; o.size=b.size; o.carving=true; o.carveOnlyStationary=true; }
            }
        }
        // The green ball by the window of every inn is a wreath with a ribbon now (Inn68Art).
        static void Wreath()
        {
            var made=Resources.LoadAll<Mesh>("Inn68"); foreach(var m in made) if(m.name=="Inn68") m.name="Inn"; if(made.Length==0) return;
            foreach(var f in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None)) if(f.sharedMesh && (f.sharedMesh.name is "Inn" or "Inn_LOD1") && f.TryGetComponent<MeshRenderer>(out var face)) { var m=Array.Find(made,x=>x.name==f.sharedMesh.name); if(!m || m.subMeshCount!=face.sharedMaterials.Length+1) continue; if(!cloth) { cloth=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Ribbon 68"}; cloth.SetColor("_BaseColor",new Color(.62f,.09f,.08f)); cloth.SetFloat("_Smoothness",.15f); } face.sharedMaterials=face.sharedMaterials.Append(cloth).ToArray(); f.sharedMesh=m; }
        }
        static Material cloth;
        // The camel, the furs, the barber's chair and the boats were boxes as well.
        static void Raw(HamletServer host)
        {
            var made=new Dictionary<string,Mesh>(); foreach(var m in Resources.LoadAll<Mesh>("Trade68")) made[m.name]=m; foreach(var f in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None)) if(f.sharedMesh && made.TryGetValue(f.sharedMesh.name,out var m)) f.sharedMesh=m;
            var text=Resources.Load<TextAsset>("Trade68.json"); if(text) foreach(var t in JsonUtility.FromJson<Things68>(text.text).list) if(Resources.Load<GameObject>("Raw68/"+t.kind) is {} g) { var at=t.at; at.y=host.land.Height(at)-.02f; var o=UnityEngine.Object.Instantiate(g,at,Quaternion.Euler(0,t.yaw,0)); o.name=t.kind+" 68"; Stood.Add(o); }
        }
        public static readonly List<GameObject> Stood=new();
        // A whole thing of this block in the frame of another, null where there is no art.
        public static GameObject Put(string kind,Transform to) { var g=Resources.Load<GameObject>("Raw68/"+kind); if(!g) return null; var o=UnityEngine.Object.Instantiate(g,to,false); o.name=kind+" 68"; Stood.Add(o); return o; }
        // The cloth of the table is of the colour of the country.
        public static void Tint(GameObject o,Side side)
        {
            ColorUtility.TryParseHtmlString(side switch { Side.Crown=>"#A33B32", Side.Free=>"#34568C", Side.Tsar=>"#3C6A48", Side.Khan=>"#22757F", _=>"#8E2A4B" },out var c); var b=new MaterialPropertyBlock(); b.SetColor("_BaseColor",c);
            foreach(var r in o.GetComponentsInChildren<MeshRenderer>()) { var all=r.sharedMaterials; for(int i=0;i<all.Length;i++) if(all[i] && all[i].name=="Cloth") r.SetPropertyBlock(b,i); }
        }
        // The horses of the post stations wore every saddle, blanket and armour there is at once.
        static void Horses()
        {
            var look=Resources.Load<GameObject>("Horse"); if(!look) return; int n=0;
            foreach(var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Where(t=>t.name=="Post horse").OrderBy(t=>t.position.x).ToArray()) { var m=UnityEngine.Object.Instantiate(look,t.position,t.rotation,t.parent).GetComponent<Mount>(); m.name="Post horse 68"; m.shown=true; m.Dress((uint)(1+n++%3)); t.gameObject.SetActive(false); }
        }
    }
}
