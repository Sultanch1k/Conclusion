using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    // The yards nobody has taken: their houses have walls, some of them can be entered, and every country builds in its own way.
    // When somebody settles there, the old things are gone and the yard is his.
    public sealed partial class Homesteads : MonoBehaviour
    {
        [Serializable] public sealed class Shell { public string name; public Vector3 center, size; }
        [Serializable] public sealed class Coat { public Side side; [Tooltip("In the order of the plain ones; empty keeps the plain one")] public Material[] coats; }
        public HamletServer host;
        public Transform things;
        [Tooltip("Walls of the buildings nobody can enter")] public Shell[] shells=Array.Empty<Shell>();
        [Tooltip("Furniture that is not in the building list")] public GameObject[] extras=Array.Empty<GameObject>();
        [Tooltip("What the models wear from the start")] public Material[] plain=Array.Empty<Material>();
        public Coat[] coats=Array.Empty<Coat>();
        [Tooltip("Shutters differ from yard to yard")] public Material shutter; public Material[] shutters=Array.Empty<Material>();
        [Tooltip("How near somebody must come before a room is furnished, m")] public float near=55;

        public static Homesteads Current { get; private set; }
        List<GameObject>[] yards;
        readonly List<(House house,Transform room,int kind,bool flip,Side side)> rooms=new();
        readonly HashSet<House> furnished=new();
        float next;
        public int Walls { get; private set; }
        public int Rooms=>rooms.Count;

        // ------------------------------------------------------------ what stands in a room
        readonly struct Piece
        {
            public readonly string what; public readonly float x,z,turn;
            public Piece(string what,float x,float z,float turn=0) { this.what=what; this.x=x; this.z=z; this.turn=turn; }
        }
        static Piece P(string what,float x,float z,float turn=0)=>new(what,x,z,turn);
        // The door is in the middle of the near wall, z=-2.56.
        static readonly (string name,Piece[] things)[] kinds={
            ("Селянська хата",new[]{P("Hearth",-2.85f,1.7f),P("Cupboard",-.88f,2.28f),P("Corner",.52f,2.3f),P("Bed",2.58f,1.92f),P("Bed",3.22f,-1.24f,90),P("Table",-2.35f,-1.25f),P("Seat",-2.35f,-.55f,180),P("Seat",-2.35f,-1.95f),P("Trunk",1.55f,-2.16f,180),P("Rug",.55f,.25f),P("Candle",-3.58f,-2.28f)}),
            ("Хата коваля",new[]{P("Hearth",-2.85f,1.7f),P("Anvil",-.35f,.75f),P("ArmsRack",-.3f,2.2f),P("RoomBench",2.2f,2.05f),P("Bed",2.55f,-1.9f),P("Trunk",3.45f,.2f,270),P("Table",-2.4f,-1.9f),P("Stool",-2.4f,-1.1f),P("Candle",-3.58f,-.6f)}),
            ("Хата гончаря",new[]{P("RoomKiln",-2.75f,1.75f),P("RoomBench",-.3f,2.05f),P("Stool",-.3f,1.1f),P("Cupboard",1.6f,2.28f),P("Cupboard",3f,2.28f),P("Cupboard",3.58f,.5f,90),P("Bed",2.55f,-1.9f),P("Sacks",-2.8f,-1.75f),P("Rug",.3f,-.2f)}),
            ("Хата броваря",new[]{P("RoomBrew",-2.6f,1.8f),P("Barrels",0,1.95f),P("Barrels",2.5f,1.95f),P("Table",2.5f,-.9f),P("Seat",2.5f,-.2f,180),P("Seat",2.5f,-1.6f),P("Bed",-2.55f,-1.9f),P("Candle",-3.58f,-.4f),P("Cupboard",3.55f,.7f,90)}),
            ("Хата знахарки",new[]{P("Hearth",-2.85f,1.7f),P("HerbRack",-.5f,2.1f),P("HerbRack",3.4f,.3f,90),P("Cupboard",1.3f,2.28f),P("Corner",2.7f,2.3f),P("Bed",2.55f,-1.9f),P("Table",-2.4f,-1.5f),P("Stool",-2.4f,-.75f),P("Vase",-3.6f,-.1f),P("Vase",-3.58f,-2.3f),P("Rug",.3f,.2f)}),
            ("Хата мисливця",new[]{P("Hearth",-2.85f,1.7f),P("ArmsRack",-.3f,2.15f),P("Rack",1.75f,2.3f),P("Pelt",.4f,-.2f),P("Pelt",2.7f,.4f,90),P("Bed",2.55f,-1.9f),P("Trunk",3.45f,1.9f,270),P("Table",-2.4f,-1.5f),P("Seat",-2.4f,-.8f,180),P("Candle",-3.58f,-2.28f)}),
            ("Хата писаря",new[]{P("ScribeTable",-2.5f,-1.1f),P("Stool",-2.5f,-.35f),P("ScribeChest",-3.35f,.5f,90),P("Hearth",-2.85f,1.75f),P("Cupboard",-.7f,2.28f),P("Cupboard",.7f,2.28f),P("Corner",1.95f,2.3f),P("Bed",3.22f,1.3f,90),P("Trunk",2.9f,-2.16f,180),P("Candle",-3.58f,-1.9f),P("Candle",3.58f,-.4f),P("Rug",.4f,.1f)}),
            ("Хата вояка",new[]{P("Bed",-2.6f,1.9f),P("Bed",2.6f,1.9f),P("Bed",3.22f,-1.24f,90),P("ArmsRack",0,2.15f),P("Drum",-.2f,.75f),P("Trunk",-3.45f,.3f,90),P("Table",-2.4f,-1.5f),P("Seat",-2.4f,-.8f,180),P("Seat",-2.4f,-2.2f),P("Candle",-3.58f,-2.28f)}),
            ("Хата гарбаря",new[]{P("TanVats",-2.6f,1.8f),P("TanFrame",-.2f,1.8f),P("RoomBench",2.3f,2.05f),P("Pelt",2.5f,.2f),P("Pelt",-.2f,-.3f,20),P("Bed",2.55f,-1.9f),P("Table",-2.4f,-1.8f),P("Stool",-2.4f,-1f),P("Candle",-3.58f,-.5f)}),
            ("Хата крамаря",new[]{P("Sacks",-2.9f,1.8f),P("Cupboard",-.9f,2.28f),P("Barrels",1.2f,1.95f),P("Pallet",3.25f,.3f),P("Sacks",2.9f,-1.85f),P("ScribeTable",-2.5f,-1.3f),P("Stool",-2.5f,-2.05f),P("Trunk",-3.45f,.2f,90),P("Rug",.3f,-.1f)}),
            ("Хата мірошника",new[]{P("Quern",-2.9f,1.7f),P("Sacks",-1.1f,1.95f),P("Sacks",.9f,1.95f),P("RoomOven",2.85f,1.75f),P("Bed",2.55f,-1.9f),P("Table",-2.4f,-1.5f),P("Seat",-2.4f,-.8f,180),P("Cupboard",3.55f,.1f,90),P("Candle",-3.58f,-2.28f)}),
            ("Татарська оселя",new[]{P("Hearth",-2.85f,1.7f),P("Rug",-.2f,1.4f),P("Rug",-.2f,-.1f),P("Rug",2.5f,-.1f),P("Pelt",2.5f,1.3f),P("Trunk",.4f,2.16f),P("Trunk",1.8f,2.16f),P("Vase",3.55f,2.3f),P("Vase",3.1f,2.33f),P("Vase",-3.6f,-.1f),P("Bed",2.55f,-1.9f),P("Stool",-2.3f,-1.1f),P("Stool",-2.9f,-1.7f),P("Candle",-3.58f,-2.28f)}),
            ("Оселя килимаря",new[]{P("Rug",-2.3f,1.8f),P("Rug",-2.3f,.2f),P("Rug",.3f,1.8f),P("Rug",.3f,.2f),P("Rug",2.6f,1f,90),P("Trunk",3.45f,-.9f,270),P("RoomBench",-2.6f,-1.9f,180),P("Stool",-2.6f,-1f),P("Vase",3.55f,2.3f),P("Bed",2.3f,-2f),P("Candle",-3.58f,1.1f)})
        };
        public static string KindName(int k)=>kinds[k].name;
        static readonly Dictionary<Side,int[]> trades=new()
        {
            [Side.Host]=new[]{0,1,4,2,10,6,3,5}, [Side.Crown]=new[]{9,3,6,1,0,8,7,2}, [Side.Tsar]=new[]{7,0,5,8,1,10,9,4},
            [Side.Khan]=new[]{11,12,8,11,9,1,12}, [Side.Free]=new[]{7,5,3,1,7,0,9,8}
        };

        // ------------------------------------------------------------ the beginning
        void Awake()
        {
            Current=this;
            var lots=host.land.lots;
            yards=new List<GameObject>[lots.Length];
            var turn=new Dictionary<Side,int>();
            int number=0;
            foreach(Transform t in things)
            {
                if(!t.gameObject.activeSelf) continue;
                int lot=host.land.LotAt(t.position);
                // The manors stand on ground that was made for them.
                if(lot>=0 && t.name!="Manor") (yards[lot]??=new()).Add(t.gameObject);
                if(Open(t)) continue;
                bool house=t.name=="House";
                if(!house && Array.Find(shells,s=>s.name==t.name) is {} shell && !t.GetComponentInChildren<Collider>()) Enclose(t,shell);
                var side=lot>=0?lots[lot].side:Nearest(t.position);
                if(!Dedicated.Headless && t.name is "Khata" or "Komora" or "House") Dress(t,side,number++);
                if(!house || !t.TryGetComponent<House>(out var h)) continue;
                turn.TryGetValue(side,out int k); turn[side]=k+1;
                var list=trades[side];
                h.Stand(House.Foreign);
                h.Called=KindName(list[k%list.Length]);
                rooms.Add((h,Solid(h.transform,kinds[list[k%list.Length]].things,k/list.Length%2==1,side),list[k%list.Length],k/list.Length%2==1,side));
            }
            Audience();
            Debug.Log($"HOMESTEADS walls {Walls} rooms {rooms.Count}");
        }
        void OnDestroy() { if(Current==this) Current=null; }
        Side Nearest(Vector3 p)
        {
            var lots=host.land.lots; int best=0; float far=float.MaxValue;
            for(int i=0;i<lots.Length;i++) { float d=(lots[i].at-new Vector2(p.x,p.z)).sqrMagnitude; if(d<far) { far=d; best=i; } }
            return lots[best].side;
        }
        void Enclose(Transform t,Shell s)
        {
            var c=t.gameObject.AddComponent<BoxCollider>();
            c.center=s.center; c.size=s.size;
            var o=t.gameObject.AddComponent<NavMeshObstacle>();
            o.shape=NavMeshObstacleShape.Box; o.center=s.center; o.size=s.size; o.carving=true; o.carvingTimeToStationary=0;
            Walls++;
        }
        void Dress(Transform t,Side side,int number)
        {
            var coat=Array.Find(coats,c=>c.side==side);
            foreach(var r in t.GetComponentsInChildren<MeshRenderer>(true))
            {
                var m=r.sharedMaterials; bool any=false;
                for(int i=0;i<m.Length;i++)
                {
                    if(m[i]==shutter && shutters.Length>0) { m[i]=shutters[(number*7+(int)side)%shutters.Length]; any=true; continue; }
                    int k=coat==null?-1:Array.IndexOf(plain,m[i]);
                    if(k>=0 && k<coat.coats.Length && coat.coats[k]) { m[i]=coat.coats[k]; any=true; }
                }
                if(any) r.sharedMaterials=m;
            }
        }

        // Things one bumps into are there for everybody, also on a server without a picture.
        Transform Solid(Transform h,IEnumerable<Piece> pieces,bool flip,Side side)
        {
            var room=new GameObject("Room").transform;
            room.SetParent(h,false);
            foreach(var p in pieces)
            {
                if(Meant(p,side) is not {} what || Size(what) is not {} box) continue;
                var g=new GameObject(what).transform;
                g.SetParent(room,false);
                g.localPosition=new Vector3(flip?-p.x:p.x,.03f,p.z);
                g.localRotation=Quaternion.Euler(0,flip?-p.turn:p.turn,0);
                if(what is "Rug" or "Pelt" or "Pallet" or "Runner" or "Banner") continue;
                var c=g.gameObject.AddComponent<BoxCollider>();
                c.center=box.center; c.size=box.size;
            }
            return room;
        }
        // No icons in a Tatar house.
        static string Meant(Piece p,Side side)=>side==Side.Khan && p.what=="Corner"?"Vase":p.what;
        Bounds? Size(string what)
        {
            if(made.TryGetValue(what,out var mine)) return new Bounds(Vector3.up*mine.y/2,mine);
            if(Array.Find(host.farm.build.list,b=>b.id==what) is {} rule) return new Bounds(Vector3.up*rule.size.y/2,rule.size);
            var g=Array.Find(extras,e=>e && e.name==what);
            if(!g) return null;
            var b=new Bounds(); bool any=false;
            foreach(var f in g.GetComponentsInChildren<MeshFilter>(true))
            {
                var l=f.sharedMesh.bounds;
                for(int k=0;k<8;k++)
                {
                    var q=g.transform.InverseTransformPoint(f.transform.TransformPoint(l.center+Vector3.Scale(l.extents,new Vector3((k&1)*2-1,(k&2)-1,(k&4)/2-1))));
                    if(any) b.Encapsulate(q); else { b=new Bounds(q,Vector3.zero); any=true; }
                }
            }
            return b;
        }
        void Furnish(House h,Transform room)
        {
            furnished.Add(h);
            if(halls.TryGetValue(h,out var hall)) Raise(h,hall);
            Fill(room); foreach(var r in rooms) if(r.house==h) { Adorn65(h,room,r.side); break; }
        }
        // What makes a hired room of one country unlike another: only what hangs and lies, nothing one bumps into.
        static readonly Dictionary<Side,Piece[]> rents59=new()
        {
            [Side.Host]=new[]{P("Rug",.2f,-.55f),P("Corner",1.15f,2.25f),P("Vase",-3.35f,.35f),P("Candle",-3.3f,-.55f),P("Cupboard",3.3f,0,270)},
            [Side.Crown]=new[]{P("Runner",.1f,-.5f),P("Banner",1.2f,2.38f),P("Cupboard",-3.35f,0,90),P("ScribeTable",3.1f,0,270),P("Candle",1.25f,-2.05f)},
            [Side.Free]=new[]{P("Pelt",.2f,-.5f),P("ArmsRack",-3.3f,0,90),P("Drum",3.2f,0),P("Banner",1.2f,2.38f),P("Candle",1.25f,-2.05f)},
            [Side.Tsar]=new[]{P("Pelt",.2f,-.5f),P("Corner",1.15f,2.25f),P("Trunk",-3.3f,0,90),P("Kegs",3.2f,0,270),P("Candle",1.25f,-2.05f)},
            [Side.Khan]=new[]{P("Rug",-.9f,-.55f,90),P("Rug",1,-.55f,90),P("Vase",-3.35f,.35f),P("Vase",1.2f,2.2f),P("Divan",3.25f,0,270),P("Candle",-3.3f,-.5f)},
        };
        internal void Rent59(Transform chamber,Side side)
        {
            if(!rents59.TryGetValue(side,out var list)) return;
            var room=Solid(chamber,list,false,side); foreach(var c in room.GetComponentsInChildren<Collider>()) c.enabled=false; Fill(room);
            var lent=room.gameObject.AddComponent<Lent62>(); lent.host=host; lent.lot=Lands.RoomAt(chamber.position); foreach(Transform p in room) if(Size(p.name) is {} s) lent.things.Add((p,s.size));
        }
        void Fill(Transform room)
        {
            foreach(Transform place in room)
            {
                if(made.ContainsKey(place.name)) { Make(place); continue; }
                var rule=Array.Find(host.farm.build.list,b=>b.id==place.name);
                var look=rule?.look?rule.look:Array.Find(extras,e=>e && e.name==place.name);
                if(!look) continue;
                var g=Instantiate(look,place);
                g.transform.localPosition=rule!=null?rule.shift:Vector3.zero;
                g.transform.localRotation=Quaternion.Euler(0,rule!=null?rule.turn:0,0);
                if(rule!=null) g.transform.localScale=look.transform.localScale*rule.scale;
                foreach(var c in g.GetComponentsInChildren<Collider>(true)) c.enabled=false;
            }
        }

        // ------------------------------------------------------------ while the game goes on
        public void Clear(int lot)
        {
            if(yards==null || (uint)lot>=(uint)yards.Length || yards[lot]==null) return;
            foreach(var g in yards[lot]) if(g) g.SetActive(false);
            yards[lot]=null;
            Physics.SyncTransforms();
        }
        // The house that stands on a free lot for the picture. Whoever buys the yard lives in it.
        internal Transform Offers(int lot)=>yards==null || (uint)lot>=(uint)yards.Length || yards[lot]==null?null:yards[lot].Find(g=>g && g.activeSelf && g.name is "Khata" or "House")?.transform;
        internal void Welcome56(Transform inn) { Open(inn); next=0; }
        internal Material Stuff56(string name)=>Stuff(name);
        void Update()
        {
            if(Time.unscaledTime<next) return;
            next=Time.unscaledTime+.5f;
            for(int i=0;i<yards.Length;i++) if(yards[i]!=null && (host.Taken(i) || host.Bare56(i))) Clear(i);
            if(Dedicated.Headless || !host.player) return;
            Rest();
            var me=host.player.transform.position;
            foreach(var r in rooms) if(r.house && !furnished.Contains(r.house) && (r.house.transform.position-me).sqrMagnitude<near*near) { Furnish(r.house,r.room); break; }
        }
    }
}
