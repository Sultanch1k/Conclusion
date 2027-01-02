using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Conclusion.World
{
    // The big buildings: seats of the rulers, town halls, temples and inns. From the street they look as before.
    // Behind the door there is a hall, and while the hero is in it the outer walls and the roof are not drawn.
    public sealed partial class Homesteads
    {
        [Tooltip("Materials of the halls, found by name")] public Material[] stuff=Array.Empty<Material>();
        sealed class Hall
        {
            // x of the door and the middle of the hall, its halves, the far and the near wall, the floor and the edge of the porch, all in the space of the building.
            public string name; public float x, half, back, front, floor, porch, high=3.5f, lintel=2.4f, top=7, turn;
            // The steps go up along the wall, and the other half of the building stays closed.
            public bool aside; public Vector3 blockAt, block;
             public string wall, dado, ground; public Side side; public Piece[] things;
        }
        readonly Dictionary<House,Hall> halls=new();
        // Things made of plain boxes.
        static readonly Dictionary<string,Vector3> made=new() { ["Throne"]=new(1.3f,2.3f,1), ["LongTable"]=new(3.6f,.84f,1.1f), ["Divan"]=new(3.8f,.55f,1.1f), ["Runner"]=new(1.5f,.02f,4.4f), ["Banner"]=new(.9f,1.9f,.06f), ["Counter"]=new(2.8f,1.02f,.6f), ["Bench"]=new(2.6f,.48f,.42f) };
        // The door is at the near wall, z below zero, as in every house.
        static readonly Dictionary<string,Hall> plans=new()
        {
            ["Crown_Seat"]=new(){name="Королівський двір",half=5.85f,back=-3.85f,front=3,floor=.6f,porch=4.5f,wall="White",dado="Crimson",ground="Floor",side=Side.Crown,things=new[]{
                P("Throne",0,2.75f),P("Runner",0,-.2f),P("Banner",-1.7f,3.3f),P("Banner",1.7f,3.3f),P("ArmsRack",-3.3f,3f),P("Cupboard",3.3f,3.1f),P("Bench",-5.3f,.6f,90),P("Bench",5.3f,.6f,270),P("ScribeTable",-4.4f,-2.5f),P("Stool",-4.4f,-1.8f),P("ScribeChest",4.6f,-2.9f,180),P("Candle",-1.3f,1.7f),P("Candle",1.3f,1.7f),P("Candle",-1.3f,-1.6f),P("Candle",1.3f,-1.6f)}},
            ["Crown_Hall"]=new(){name="Ратуша",half=6.75f,back=-3.6f,front=2.1f,floor=.3f,porch=4.4f,wall="White",dado="WoodDark",ground="Floor",side=Side.Crown,things=new[]{
                P("LongTable",0,1.2f),P("Stool",-1.2f,2.2f),P("Stool",0,2.2f),P("Stool",1.2f,2.2f),P("Banner",0,2.76f),P("Cupboard",-2.6f,2.55f),P("Cupboard",-4,2.55f),P("Cupboard",2.6f,2.55f),P("Cupboard",4,2.55f),P("ScribeTable",-5.3f,-.6f),P("Stool",-5.3f,.2f),P("ScribeTable",5.3f,-.6f),P("Stool",5.3f,.2f),P("ScribeChest",-6.2f,1.5f,90),P("ScribeChest",6.2f,1.5f,270),P("Bench",-3.1f,-2.4f),P("Bench",3.1f,-2.4f),P("Candle",-2.3f,.9f),P("Candle",2.3f,.9f)}},
            ["Host_Seat"]=new(){name="Гетьманський двір",half=5.75f,back=-3.85f,front=2.25f,floor=.95f,porch=4.9f,wall="Lime",dado="Dado",ground="Floor",side=Side.Host,things=new[]{
                P("Throne",0,2.3f),P("Runner",0,-.5f),P("Banner",-1.6f,2.96f),P("Banner",1.6f,2.96f),P("Hearth",-4.7f,2.1f),P("Corner",4.6f,2.7f),P("ArmsRack",3,2.6f),P("LongTable",-3.4f,-.7f),P("Bench",-3.4f,.3f),P("ScribeTable",4.3f,-1),P("Stool",4.3f,-.2f),P("ScribeChest",5.1f,-2.5f,270),P("Drum",-5,-2.3f),P("Candle",1.3f,1.4f),P("Candle",-1.3f,1.4f)}},
            ["Host_Hall"]=new(){name="Церква",half=6.4f,back=-2.9f,front=2.9f,floor=.4f,porch=4.8f,wall="Log",dado="WoodDark",ground="Wood",side=Side.Host,things=new[]{
                P("Corner",-3.2f,2.6f),P("Corner",-1.6f,2.6f),P("Corner",0,2.6f),P("Corner",1.6f,2.6f),P("Corner",3.2f,2.6f),P("Runner",0,-.2f),P("Candle",-2.4f,1.5f),P("Candle",-.8f,1.5f),P("Candle",.8f,1.5f),P("Candle",2.4f,1.5f),P("Banner",-4.8f,2.84f),P("Banner",4.8f,2.84f),P("Trunk",-5.4f,-2.3f,180),P("Bench",5.9f,-.4f,270),P("Bench",-5.9f,.2f,90)}},
            ["Khan_Seat"]=new(){name="Ханський двір",half=4.95f,back=-3.65f,front=2.15f,floor=.45f,porch=4.8f,wall="White",dado="Blue",ground="Floor",side=Side.Khan,things=new[]{
                P("Divan",0,2.2f),P("Divan",-4.3f,.3f,90),P("Divan",4.3f,.3f,270),P("Rug",-1.1f,.8f,90),P("Rug",1.1f,.8f,90),P("Rug",-1.1f,-1.4f,90),P("Rug",1.1f,-1.4f,90),P("Banner",-2.6f,2.84f),P("Banner",2.6f,2.84f),P("Vase",-2.4f,2.5f),P("Vase",2.4f,2.5f),P("Trunk",-4.1f,-2.4f,180),P("ScribeChest",4.1f,-2.5f,180),P("Candle",-2.4f,1.4f),P("Candle",2.4f,1.4f)}},
            ["Khan_Hall"]=new(){name="Мечеть",x=-1.2f,half=3.65f,back=-4.1f,front=1.95f,floor=.35f,porch=4.6f,wall="White",dado="Blue",ground="Floor",side=Side.Khan,things=new[]{
                P("Rug",-2.2f,1.6f),P("Rug",0,1.6f),P("Rug",2.2f,1.6f),P("Rug",-2.2f,0),P("Rug",0,0),P("Rug",2.2f,0),P("Rug",-2.2f,-1.6f),P("Rug",2.2f,-1.6f),P("Candle",-1.2f,2.7f),P("Candle",1.2f,2.7f)}},
            ["Tsar_Seat"]=new(){name="Царський двір",x=-2.25f,half=3.6f,back=-3.85f,front=2.1f,floor=.1f,porch=2.5f,wall="Log",dado="WoodDark",ground="Wood",side=Side.Tsar,things=new[]{
                P("Throne",0,2.3f),P("Runner",0,-.4f),P("Banner",-1.5f,2.86f),P("Banner",1.5f,2.86f),P("Corner",2.9f,2.6f),P("ArmsRack",-2.6f,2.2f),P("Bench",-3.1f,-.3f,90),P("Bench",3.1f,-.1f,270),P("ScribeTable",-2.3f,-2.3f),P("Trunk",2.3f,-2.5f,180),P("Candle",-1.3f,1.3f),P("Candle",1.3f,1.3f)}},
            ["Sich_Seat"]=new(){name="Кіш Запорізької Січі",half=5.75f,back=-3.05f,front=3.05f,floor=.35f,porch=4.9f,wall="Log",dado="WoodDark",ground="Wood",side=Side.Free,things=new[]{
                P("LongTable",0,.7f),P("Bench",0,1.7f),P("Banner",0,2.96f),P("Banner",-1.5f,2.96f),P("Banner",1.5f,2.96f),P("ArmsRack",-3.2f,2.6f),P("ArmsRack",3.2f,2.6f),P("Corner",5.1f,2.7f),P("Drum",-4.9f,.4f),P("ScribeTable",4.4f,-.9f),P("Stool",4.4f,-.1f),P("Trunk",-4.8f,-2.5f,180),P("Kegs",-2.9f,-2.6f,180),P("Pallet",3.2f,-2.5f),P("Candle",-2.3f,.7f),P("Candle",2.3f,.7f)}},
            ["Sich_Hall"]=new(){name="Курінь",half=6.75f,back=-3.1f,front=3.15f,floor=.2f,porch=4.7f,wall="Daub",dado="WoodDark",ground="Dust",side=Side.Free,things=new[]{
                P("Bed",-5.4f,2.5f),P("Bed",-2.9f,2.5f),P("Bed",2.9f,2.5f),P("Bed",5.4f,2.5f),P("Corner",0,2.8f),P("LongTable",-2.9f,0),P("LongTable",2.9f,0),P("Bench",-2.9f,1),P("Bench",2.9f,1),P("Bench",-2.9f,-1),P("Bench",2.9f,-1),P("Bed",-5.4f,-2.5f),P("Bed",5.4f,-2.5f),P("ArmsRack",-3,-2.75f,180),P("Trunk",3.1f,-2.65f,180),P("Drum",6.1f,0),P("Candle",-6.2f,0)}},
            ["Tsar_Hall"]=new(){name="Посольська церква",x=4.55f,half=2.45f,back=-2.8f,front=2.35f,floor=.3f,porch=2.75f,wall="White",dado="LeafGreen",ground="Floor",side=Side.Tsar,blockAt=new(-3,2.5f,-.4f),block=new(8.4f,5,6.1f),things=new[]{
                P("Corner",-1.5f,2.3f),P("Corner",0,2.3f),P("Corner",1.5f,2.3f),P("Runner",0,-.3f),P("Candle",-.9f,1.5f),P("Candle",.9f,1.5f),P("Candle",-2.1f,.6f),P("Candle",2.1f,.6f),P("Bench",-2.1f,-1.1f,90),P("Bench",2.1f,-1.1f,270)}},
            ["Inn"]=new(){name="Корчма",x=2,half=4.1f,back=-3.35f,front=3.15f,floor=.4f,porch=4.2f,wall="Log",dado="WoodDark",ground="Wood",things=new[]{
                P("Counter",-2.3f,1.3f),P("Barrels",-2.6f,2.65f),P("Kegs",0,2.85f),P("Hearth",3.05f,2.4f),P("Table",-2.5f,-1.2f),P("Seat",-2.5f,-.5f,180),P("Seat",-2.5f,-1.9f),P("Table",2.5f,-1.2f),P("Seat",2.5f,-.5f,180),P("Seat",2.5f,-1.9f),P("Rug",0,-.6f),P("Candle",3.8f,-2.9f),P("Candle",-3.8f,-2.9f),P("Pelt",3,.7f)}}
        };
        // Houses of townspeople: the door is at the side, up the steps. No two neighbours live by the same trade.
        static readonly (string name,string wall,string dado,Piece[] things)[] homes={
            ("Дім купця","Log","Crimson",new[]{P("ScribeTable",-1.5f,.9f),P("Stool",-1.5f,1.7f),P("Trunk",-2.05f,-.7f,90),P("Cupboard",-1.3f,2.35f),P("Cupboard",.4f,2.35f),P("Bed",1.45f,1.75f),P("Barrels",1.75f,-.3f,90),P("Rug",0,.1f),P("Candle",-2.2f,-1.6f),P("Sacks",1.5f,-1.9f)}),
            ("Дім лікаря","Lime","Blue",new[]{P("HerbRack",-1.4f,2.3f),P("HerbRack",.3f,2.3f),P("RoomBench",-1.9f,.3f,90),P("Stool",-1.1f,.3f),P("Bed",1.45f,1.75f),P("Bed",1.9f,-.9f,90),P("Cupboard",-1.6f,-2.35f,180),P("Vase",-2.2f,1.6f),P("Candle",.9f,.5f),P("Rug",0,-.4f)}),
            ("Дім книжника","Lime","WoodDark",new[]{P("Cupboard",-1.6f,2.35f),P("Cupboard",-.3f,2.35f),P("Cupboard",1,2.35f),P("ScribeTable",-1.5f,.4f),P("Stool",-1.5f,1.2f),P("ScribeChest",2.05f,1.2f,270),P("Bed",1.9f,-.9f,90),P("Corner",2.05f,2.3f),P("Candle",-2.2f,-.5f),P("Trunk",-1.6f,-2.2f,180),P("Rug",.1f,.5f)}),
            ("Дім золотаря","Log","WoodDark",new[]{P("Hearth",-1.6f,1.8f),P("RoomBench",.6f,2.1f),P("Stool",.6f,1.3f),P("ArmsRack",-2.1f,-.5f,90),P("Anvil",-.9f,.3f),P("Table",1.65f,-.4f),P("Seat",1.65f,.4f,180),P("Bed",1.45f,-1.9f),P("Trunk",-1.6f,-2.2f,180),P("Candle",2.2f,1.9f)}),
            ("Дім старшини","Log","Crimson",new[]{P("LongTable",-.3f,1.2f),P("Bench",-.3f,2.1f),P("Banner",-.3f,2.58f),P("ArmsRack",2,.9f,270),P("Bed",1.9f,-1.3f,90),P("Trunk",-2.05f,-.6f,90),P("Corner",-2,2.3f),P("Runner",0,-.6f),P("Candle",-2.2f,.3f),P("Drum",-1.7f,-1.9f)}),
            ("Дім ткалі","Lime","Dado",new[]{P("Rug",-1.4f,1.6f),P("Rug",.3f,1.6f),P("Rug",-1.4f,0),P("RoomBench",-1.1f,2.2f),P("Cupboard",.9f,2.35f),P("Trunk",2.05f,1.3f,270),P("Bed",1.9f,-1,90),P("Table",-1.5f,-.9f),P("Seat",-1.5f,-.2f,180),P("Candle",-2.2f,.8f),P("Vase",2.2f,2.3f)})
        };
        int townHouses;
        static Hall Town(int n)
        {
            var k=homes[n%homes.Length];
            return new Hall{name=k.name,turn=-90,x=0,half=2.42f,back=-3.33f,front=1.93f,floor=1.72f,porch=3.9f,high=2.55f,lintel=2.05f,top=5.5f,aside=true,wall=k.wall,dado=k.dado,ground="Wood",side=Side.Host,things=k.things};
        }
        Material Stuff(string n)=>Array.Find(stuff,m=>m && m.name==n);

        // The servants sleep in the back rooms, not before the throne.
        readonly HashSet<Neighbour> abed=new();
        void Rest()
        {
            foreach(var n in host.folk)
            {
                if(!n) continue;
                bool away=n.Asleep && n.At && House.Around(n.At.rest?n.At.rest.position:n.transform.position) is {} h && halls.ContainsKey(h);
                if(away==abed.Contains(n) && !(away && (n.transform.position-host.player.transform.position).sqrMagnitude<60*60)) continue;
                if(away) abed.Add(n); else abed.Remove(n);
                foreach(var r in n.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff=away;
            }
        }

        bool Open(Transform t)
        {
            if(!plans.TryGetValue(t.name,out var p)) { if(t.name!="TownHouse") return false; p=Town(townHouses++); } p=Local65(p,t);
            foreach(var c in t.GetComponentsInChildren<Collider>()) c.enabled=false;
            // Block 63. The flat roof of an inn goes under a real one, of the kind that is made in its country. It is there before the cover is counted, so that it goes with the rest when the hero is inside.
            if(t.name=="Inn" && !Dedicated.Headless && Resources.Load<GameObject>("Roofs/InnRoof_"+Nearest(t.position)) is {} roof) { var top=Instantiate(roof,t); top.name="Roof63"; top.transform.localPosition=Vector3.zero; top.transform.localRotation=Quaternion.identity; }
            var whole=t;
            if(p.turn!=0) { t=new GameObject("Side").transform; t.SetParent(whole,false); t.localRotation=Quaternion.Euler(0,p.turn,0); }
            float deep=(p.front-p.back)/2, floor=p.floor;
            // No grass comes through the boards.
            for(int i=-4;i<=4;i++) for(int k=-3;k<=3;k++)
            {
                var q=t.TransformPoint(new Vector3(p.x+p.half*i/4f,0,(p.front+p.back)/2+deep*k/3f)); q.y=0;
                floor=Mathf.Max(floor,t.InverseTransformPoint(host.land.Rest(q)).y+.08f);
            }
            var g=new GameObject("Hall of "+whole.name).transform;
            g.SetParent(t,false);
            g.localPosition=new Vector3(p.x,floor,(p.front+p.back)/2);
            g.localRotation=Quaternion.Euler(0,180,0);
            var h=g.gameObject.AddComponent<House>();
            h.inner=new Vector2(p.half,deep); h.high=p.high; h.lintel=p.lintel; h.opening=.75f; h.sunk=p.high-.2f; h.top=p.top; h.eaves=new Vector2(p.half+.25f,deep+.25f); h.eavesAt=0;
            h.walls=h.stubs=h.lamps=Array.Empty<Transform>();
            // The whole outside goes, whatever level of detail it shows.
            h.cover=whole.GetComponentsInChildren<MeshRenderer>(true).Select(r=>r.gameObject).Where(x=>x.transform!=whole && !x.transform.IsChildOf(g)).ToArray();
            h.Stand(House.Foreign);
            h.Called=p.name;
            // The floor, the porch and a slope instead of its steps.
            void Ground(string called,Vector3 at,Vector3 size,float tilt=0,float face=0)
            {
                var f=new GameObject(called).transform; f.SetParent(t,false); f.localPosition=at; f.localRotation=Quaternion.Euler(tilt,face,0);
                f.gameObject.AddComponent<BoxCollider>().size=size;
            }
            if(p.block!=Vector3.zero) Ground("Closed half",p.blockAt,p.block);
            if(p.aside)
            {
                float wide=p.porch-p.front, mid=(p.porch+p.front)/2, from=3.7f, foot=-.25f, rise=p.floor-foot, way=from-1, slant=Mathf.Atan2(rise,way);
                Ground("Floor",new Vector3(p.x,floor-.5f,(p.front+p.back)/2),new Vector3(p.half*2+.3f,1,p.front-p.back+.4f));
                Ground("Porch",new Vector3(0,floor-.1f,mid),new Vector3(2.1f,.2f,wide));
                Ground("Steps",new Vector3(1+way/2-.1f*Mathf.Sin(slant),(p.floor+foot)/2-.1f*Mathf.Cos(slant),mid),new Vector3(wide,.2f,Mathf.Sqrt(rise*rise+way*way)+.1f),slant*Mathf.Rad2Deg,90);
            }
            else
            {
                Ground("Floor",new Vector3(p.x,floor-.5f,(p.porch+p.back)/2),new Vector3(p.half*2+.3f,1,p.porch-p.back));
                float run=floor*2, long1=Mathf.Sqrt(run*run+floor*floor), turn=Mathf.Atan2(floor,run);
                Ground("Steps",new Vector3(p.x,floor/2-.1f*Mathf.Cos(turn),p.porch+run/2-.1f*Mathf.Sin(turn)),new Vector3(2.4f,.2f,long1),turn*Mathf.Rad2Deg);
            }
            halls[h]=p;
            rooms.Add((h,Solid(g,p.things,false,p.side),0,false,p.side));
            return true;
        }
        // All models take their light from a ramp, so every side of a box has one tone.
        static Mesh paleBox, litBox;
        static Mesh Plain=>paleBox?paleBox:paleBox=Toned(false);
        static Mesh Lit=>litBox?litBox:litBox=Toned(true);
        static Mesh Toned(bool glass)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            var m=Instantiate(g.GetComponent<MeshFilter>().sharedMesh); m.name="Toned box"; m.hideFlags=HideFlags.DontSave;
            g.SetActive(false); Destroy(g);
            m.uv=m.normals.Select(n=>new Vector2(.03f,glass?.05f:n.y>.5f?.94f:n.y<-.5f?.35f:.82f)).ToArray();
            return m;
        }
        static void Box(Transform at,Vector3 middle,Vector3 size,Material m)
        {
            var c=new GameObject("Box",typeof(MeshFilter),typeof(MeshRenderer));
            c.GetComponent<MeshFilter>().sharedMesh=m && m.name=="Glass"?Lit:Plain;
            c.transform.SetParent(at,false); c.transform.localPosition=middle; c.transform.localScale=size;
            if(m) c.GetComponent<MeshRenderer>().sharedMaterial=m;
        }
        // Walls one sees from inside, in the same order as in a house: front, back, left, right.
        void Raise(House h,Hall p)
        {
            var (x,z)=(h.inner.x,h.inner.y); float high=h.high, t=.12f, o=h.opening;
            Material wall=Stuff(p.wall), dado=Stuff(p.dado), wood=Stuff("WoodDark"), glass=Stuff("Glass");
            Box(h.transform,new Vector3(0,-.02f,0),new Vector3(x*2+.3f,.06f,z*2+.3f),Stuff(p.ground));
            Transform Part(string n) { var g=new GameObject(n).transform; g.SetParent(h.transform,false); return g; }
            void Strip(Transform at,Vector3 middle,Vector3 size,Vector3 into)
            {
                Box(at,new Vector3(middle.x,high/2,middle.z),new Vector3(size.x,high,size.z),wall);
                Box(at,new Vector3(middle.x,.45f,middle.z)+into*.03f,new Vector3(size.x,.9f,size.z),dado);
                Box(at,new Vector3(middle.x,high-.08f,middle.z)+into*.04f,new Vector3(size.x,.16f,size.z),wood);
            }
            void Window(Transform at,Vector3 middle,bool across)
            {
                Box(at,middle,across?new Vector3(1.05f,1.25f,.16f):new Vector3(.16f,1.25f,1.05f),wood);
                Box(at,middle,across?new Vector3(.85f,1.05f,.2f):new Vector3(.2f,1.05f,.85f),glass);
            }
            void Stub(Transform at,Vector3 middle,Vector3 size) => Box(at,new Vector3(middle.x,.12f,middle.z),new Vector3(size.x,.24f,size.z),dado);
            var walls=new[]{"Front","Back","Left","Right"}.Select(Part).ToArray();
            var stubs=new[]{"Front low","Back low","Left low","Right low"}.Select(Part).ToArray();
            float side=(x-o)/2;
            for(int s=-1;s<=1;s+=2)
            {
                var at=new Vector3((o+side)*s,0,-z); var size=new Vector3(side*2,0,t);
                Strip(walls[0],at,size,Vector3.forward); Stub(stubs[0],at,size);
                Window(walls[0],new Vector3((o+side)*s,1.9f,-z),true);
                var w=new Vector3(x*s,0,0); var long1=new Vector3(t,0,z*2);
                Strip(walls[s<0?2:3],w,long1,Vector3.right*-s); Stub(stubs[s<0?2:3],w,long1);
                Window(walls[s<0?2:3],new Vector3(x*s,1.9f,-z*.45f),false);
            }
            Box(walls[0],new Vector3(0,(h.lintel+high)/2,-z),new Vector3(o*2,high-h.lintel,t),wall);
            Strip(walls[1],new Vector3(0,0,z),new Vector3(x*2,0,t),Vector3.back); Stub(stubs[1],new Vector3(0,0,z),new Vector3(x*2,0,t));
            foreach(var s in stubs) s.gameObject.SetActive(false);
            h.walls=walls; h.stubs=stubs;
        }
        // Where a ruler receives in the open: a seat worthy of him instead of a bench in the grass. The kosh of the Sich keeps his bench.
        Side? audience59;
        void Audience()
        {
            Transform[] props=null;
            foreach(var n in host.folk)
            {
                if(!n || !n.audience48 || n.audience48.rest is not {} rest || rest.name!="Seat 56") continue;
                Side side=Side.Host; foreach(var s in new[]{Side.Host,Side.Crown,Side.Free,Side.Tsar,Side.Khan}) if(HamletServer.Ruler(s)==n.home) side=s;
                var floor=host.land.Rest(rest.position); string seat=side==Side.Free?"Bench":side==Side.Khan?"Divan":"Throne";
                // The figure sits as high as a bench is, whatever it sits on.
                rest.position=floor+rest.forward*(seat=="Divan"?.16f:0)+Vector3.up*(seat=="Throne"?.17f:seat=="Divan"?.05f:.01f); rest.name="Seat 59";
                if(Dedicated.Headless) continue;
                props??=FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Select(m=>m.transform.parent && m.transform.parent.name.StartsWith("LogSeat")?m.transform.parent:m.transform.parent && m.transform.parent.name.StartsWith("Home_Bench")?m.transform.parent:m.transform).Where(x=>x.name.StartsWith("LogSeat") || x.name.StartsWith("Home_Bench")).Distinct().ToArray();
                foreach(var r in props) if((r.position-floor).sqrMagnitude<(r.name.StartsWith("Home_Bench")?.5f:7)) r.gameObject.SetActive(false);
                // Its front looks to -z.
                var set=new GameObject("Audience "+side).transform; set.SetPositionAndRotation(floor,rest.rotation*Quaternion.Euler(0,180,0)); audience59=side;
                Transform Piece(string what,float x,float z,float turn=0,float up=0) { var g=new GameObject(what).transform; g.SetParent(set,false); g.localPosition=new(x,up,z); g.localRotation=Quaternion.Euler(0,turn,0); return g; }
                Make(Piece(seat,0,0)); var rugs=Piece("Carpets",0,0);
                if(side==Side.Khan) foreach(int s in new[]{-1,1}) { Piece("Rug",.95f*s,-1.7f,90).SetParent(rugs,true); Piece("Vase",2.3f*s,.1f).SetParent(rugs,true); } else if(side==Side.Free) Piece("Pelt",0,-1.5f).SetParent(rugs,true); else Make(Piece("Runner",0,-2.7f,0,.03f));
                // What lies on the grass lies along it.
                foreach(Transform g in set) if(g.name=="Runner") Lie(g,2.2f); foreach(Transform g in rugs) if(g.name is "Rug" or "Pelt") Lie(g,.8f);
                void Lie(Transform g,float half)
                {
                    var way=-set.forward; var a=host.land.Rest(g.position-way*half); var b=host.land.Rest(g.position+way*half); var c=host.land.Rest(g.position); float lift=Mathf.Max(0,c.y-(a.y+b.y)/2);
                    g.SetPositionAndRotation((a+b)/2+Vector3.up*(lift+.035f),Quaternion.FromToRotation(way,(b-a).normalized)*g.rotation);
                }
                Fill(rugs); audience59=null;
            }
        }
        void Make(Transform at)
        {
            var wood=Stuff("WoodDark"); var gold=Stuff("Gold"); var cloth=audience59!=null?Stuff(audience59 switch { Side.Khan=>"Blue", Side.Tsar=>"LeafGreen", Side.Host=>"Dado", _=>"Crimson" }) ?? Stuff("Crimson"):Stuff(halls.Values.FirstOrDefault(p=>at.IsChildOf(halls.First(k=>k.Value==p).Key.transform))?.side switch { Side.Khan=>"Blue", Side.Tsar=>"LeafGreen", _=>"Crimson" });
            void B(float x,float y,float z,float w,float h,float d,Material m)=>Box(at,new Vector3(x,y,z),new Vector3(w,h,d),m);
            switch(at.name)
            {
                case "Throne":
                    B(0,.08f,-.1f,1.9f,.16f,1.5f,cloth); B(0,.45f,0,1.05f,.18f,.8f,wood); B(0,.58f,-.02f,.9f,.1f,.72f,cloth);
                    for(int s=-1;s<=1;s+=2) { B(.5f*s,.5f,0,.12f,.84f,.8f,wood); B(.5f*s,.95f,-.02f,.16f,.08f,.84f,gold); B(.5f*s,2.2f,.4f,.16f,.2f,.16f,gold); }
                    B(0,1.25f,.4f,1.1f,1.8f,.1f,wood); B(0,1.3f,.34f,.8f,1.3f,.06f,cloth); B(0,2.2f,.4f,.9f,.1f,.14f,gold); break;
                case "LongTable":
                    B(0,.78f,0,3.6f,.08f,1.1f,wood); B(0,.81f,0,3.1f,.05f,1.14f,cloth);
                    for(int s=-1;s<=1;s+=2) { B(1.5f*s,.38f,0,.14f,.74f,.8f,wood); }
                    B(-.6f,.86f,.1f,.5f,.03f,.36f,Stuff("White")); B(.5f,.9f,-.1f,.12f,.16f,.12f,gold); break;
                case "Divan":
                    B(0,.16f,0,3.8f,.32f,1.1f,wood); B(0,.4f,-.04f,3.7f,.2f,1,cloth);
                    for(int s=-1;s<=1;s++) B(1.2f*s,.68f,.38f,.9f,.44f,.2f,s==0?gold:Stuff("Crimson")); break;
                case "Runner":
                    B(0,.01f,0,1.5f,.02f,4.4f,gold); B(0,.018f,0,1.3f,.02f,4.3f,cloth); break;
                case "Banner":
                    B(0,2.95f,0,1.1f,.06f,.08f,wood); B(0,2,0,.9f,1.9f,.03f,cloth); B(0,2,-.02f,.3f,.3f,.03f,gold); B(0,1.1f,-.01f,.9f,.1f,.04f,gold); break;
                case "Bench":
                    B(0,.45f,0,2.6f,.07f,.42f,Stuff("Wood")); for(int s=-1;s<=1;s+=2) B(1.05f*s,.22f,0,.1f,.42f,.36f,wood); break;
                case "Counter":
                    B(0,.5f,0,2.7f,.96f,.5f,wood); B(0,1,0,2.8f,.06f,.64f,Stuff("Wood")); B(-.8f,1.12f,0,.18f,.2f,.18f,Stuff("Clay")); B(.3f,1.12f,.05f,.18f,.2f,.18f,Stuff("Clay")); break;
            }
        }
    }
}
