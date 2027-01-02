using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    // A door that leads to rooms, or out of one.
    public sealed class RoomDoor : MonoBehaviour { public Address home; public int lot=-1; public bool Out=>lot>=0; }

    // Many households behind one door. Every room stands alone beyond the edge of the map.
    public sealed partial class HamletServer
    {
        readonly Dictionary<int,GameObject> chambers=new();
        readonly Dictionary<int,(NavMeshDataInstance ground,NavMeshLinkInstance way)> laid=new();
        readonly Dictionary<int,float> emptySince=new();
        readonly List<RoomDoor> doors56=new();
        public IReadOnlyList<RoomDoor> Doors56=>doors56;
        NavMeshData boards;
        const float Peace56=12;

        // Doors, walls and obstacles of the buildings that stand only in this kind of world. On every computer.
        bool setUp56;
        internal void SetUp()
        {
            var book=Addresses.Current; if(setUp56 || !book) return;
            setUp56=true; OpenShops();
            book.added.gameObject.SetActive(true);
            foreach(Transform t in book.added)
            {
                if(t.name=="Inn" && Homesteads.Current) { Homesteads.Current.Welcome56(t); continue; }
                if(t.GetComponentInChildren<Collider>() is {} solid && solid.enabled) continue;
                var b=Extent(t); var box=t.gameObject.AddComponent<BoxCollider>(); box.center=b.center; box.size=new Vector3(b.size.x-.9f,b.size.y,b.size.z-.9f);
                var o=t.gameObject.AddComponent<NavMeshObstacle>(); o.shape=NavMeshObstacleShape.Box; o.center=box.center; o.size=box.size; o.carving=true; o.carvingTimeToStationary=0;
            }
            foreach(var a in book.list)
            {
                if(a.deed is not (Deed56.Inn or Deed56.Flats)) continue;
                var g=new GameObject("door "+a.id).transform; g.SetParent(book.transform,false);
                var at=new Vector3(a.gate.x,0,a.gate.y); float turn=a.turn;
                g.SetPositionAndRotation(land.Rest(at),Quaternion.Euler(0,turn,0));
                // At an inn the door is at the far wall of the hall, in a house with flats it is the door to the street.
                if(a.deed==Deed56.Inn && House.All.Where(h=>h.Called=="Корчма").OrderBy(h=>(h.transform.position-at).sqrMagnitude).FirstOrDefault() is {} hall && (new Vector2(hall.transform.position.x,hall.transform.position.z)-a.at).magnitude<8)
                {
                    g.SetPositionAndRotation(hall.transform.TransformPoint(new Vector3(1.55f,0,hall.inner.y-.1f)),hall.transform.rotation*Quaternion.Euler(0,180,0));
                    if(!Dedicated.Headless) Leaf(g);
                }
                var d=g.gameObject.AddComponent<RoomDoor>(); d.home=a; doors56.Add(d);
            }
            SetDesks();
            Physics.SyncTransforms();
        }
        static Bounds Extent(Transform t)
        {
            var b=new Bounds(); bool any=false;
            foreach(var m in t.GetComponentsInChildren<MeshFilter>(true)) { if(!m.sharedMesh) continue; var s=m.sharedMesh.bounds; for(int c=0;c<8;c++) { var p=t.InverseTransformPoint(m.transform.TransformPoint(s.center+Vector3.Scale(s.extents,new Vector3((c&1)*2-1,(c&2)-1,(c&4)/2-1)))); if(any) b.Encapsulate(p); else { b=new Bounds(p,Vector3.zero); any=true; } } }
            return b;
        }
        static void Leaf(Transform g)
        {
            var wood=Homesteads.Current?Homesteads.Current.Stuff56("WoodDark"):null; var light=Homesteads.Current?Homesteads.Current.Stuff56("Wood"):null;
            void Board(Vector3 at,Vector3 size,Material m) { var q=GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(q.GetComponent<Collider>()); q.transform.SetParent(g,false); q.transform.localPosition=at; q.transform.localScale=size; if(m) q.GetComponent<Renderer>().sharedMaterial=m; }
            Board(new(0,1.03f,.02f),new(.94f,2.06f,.07f),light); Board(new(-.55f,1.1f,.04f),new(.14f,2.2f,.14f),wood); Board(new(.55f,1.1f,.04f),new(.14f,2.2f,.14f),wood); Board(new(0,2.2f,.04f),new(1.36f,.16f,.16f),wood);
            for(int i=0;i<3;i++) Board(new(0,.35f+i*.7f,.07f),new(.9f,.09f,.03f),wood); Board(new(.33f,1.02f,.1f),new(.05f,.16f,.05f),wood);
        }

        // The address whose door leads to this room.
        internal Address DoorOf(int lot)
        {
            if(Lands.IsFlat(lot)) return Addresses.Current.list.Where(a=>a.deed==Deed56.Flats).ElementAtOrDefault((lot-Lands.Flat)/Lands.Doors);
            if(Visiting) return mine56!=null && Array.Find(mine56.rooms,r=>r.lot==lot) is {} mine?Addressed(mine.door):null;
            return registry?.Keeper(lot) is {} h?registry.Of(h.inn):null;
        }
        readonly Dictionary<int,(int seen,Vector3 at)> porches=new();
        // For everything that is measured in metres a room lies where its door is.
        internal Vector3 Porch(int lot)
        {
            int seen=registry?.Revision ?? 0;
            if(porches.TryGetValue(lot,out var p) && p.seen==seen) return p.at;
            var a=DoorOf(lot); var at=a==null?Vector3.zero:land.Rest(new Vector3(a.gate.x,0,a.gate.y)); if(a!=null) porches[lot]=(seen,at); return at;
        }
        internal Vector3 Outer(Vector3 p)=>Lands.Beyond(p) && Lands.RoomAt(p) is >=0 and var lot?Porch(lot):p;
        internal float Gap(Vector3 a,Vector3 b)=>!Lands.Beyond(a) && !Lands.Beyond(b) || Lands.RoomAt(a)==Lands.RoomAt(b)?Vector3.Distance(a,b):Vector3.Distance(Outer(a),Outer(b));
        // The point is before the door, never in its wall: from behind the wall it would look just as near.
        // Where his feet must go first: to the door of the room with the thing, or out of the room he is in. The door of an inn is deep in its hall.
        internal Vector3 Through(Vector3 to)
        {
            int here=player?Lands.RoomAt(player.transform.position):-1, want=Lands.RoomAt(to); if(here==want) return to;
            if(here>=0) { foreach(var d in doors56) if(d && d.Out && d.lot==here) return d.transform.position; return to; }
            var home=DoorOf(want); foreach(var d in doors56) if(d && !d.Out && d.home==home) return d.transform.position+d.transform.forward*.9f; return Outer(to);
        }
        // Free ground before a door. Many come out of one door and nobody stands on another's head.
        int turned56;
        internal Vector3 Outside(Address a)
        {
            if(a==null) return Doorstep(Hero.Side);
            var c=land.Rest(new Vector3(a.gate.x,0,a.gate.y)); var way=Quaternion.Euler(0,a.turn,0)*Vector3.forward; var fall=c; bool any=false; int first=turned56++;
            // Away from the wall: the gate of an address lies on one of its sides.
            var off=c-new Vector3(a.at.x,c.y,a.at.y); off.y=0; if(off.sqrMagnitude>.01f) way=off.normalized;
            for(int i=0;i<160;i++)
            {
                int k=(first*7+i)%160; float r=.4f+Mathf.Sqrt(k)*.75f; var p=land.Rest(c+Quaternion.Euler(0,k*137.5f%170-85,0)*way*r);
                if(!NavMesh.SamplePosition(p,out var h,.6f,1) || Physics.CheckCapsule(h.position+Vector3.up*.55f,h.position+Vector3.up*1.6f,.34f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) continue;
                if(!any) { fall=h.position; any=true; }
                if(!Fighters.Exists(f=>!f.Gone && (f.Place-h.position).sqrMagnitude<1)) return h.position+Vector3.up*.1f;
            }
            return fall+Vector3.up*.1f;
        }

        // ------------------------------------------------------------ the room itself
        static readonly Vector3 Sill=new(0,0,-1.75f);
        internal static Vector3 EntryOf(int lot)=>Lands.CellOf(lot)+Sill;
        // Ground for the relatives and their way out of the door. It stays as long as somebody lives there.
        int Walkers=>family.Length>0 && family[0].TryGetComponent<NavMeshAgent>(out var a)?a.agentTypeID:0;
        void Lay(int lot)
        {
            if(Visiting || laid.ContainsKey(lot)) return;
            if(!boards)
            {
                var floor=new List<NavMeshBuildSource>{new(){shape=NavMeshBuildSourceShape.Box,size=new Vector3(8.4f,.2f,5.6f),transform=Matrix4x4.Translate(Vector3.down*.1f),area=0}};
                var s=NavMesh.GetSettingsByID(Walkers);
                boards=NavMeshBuilder.BuildNavMeshData(s,floor,new Bounds(Vector3.zero,new Vector3(12,6,12)),Vector3.zero,Quaternion.identity);
            }
            var c=Lands.CellOf(lot); var ground=NavMesh.AddNavMeshData(boards,c,Quaternion.identity); var way=default(NavMeshLinkInstance);
            if(DoorOf(lot) is {} a)
            {
                var gate=Porch(lot); if(NavMesh.SamplePosition(gate,out var h,3,1)) gate=h.position;
                way=NavMesh.AddLink(new NavMeshLinkData{startPosition=EntryOf(lot),endPosition=gate,width=0,costModifier=1,bidirectional=true,area=0,agentTypeID=Walkers});
                if(!NavMesh.IsLinkValid(way)) Debug.LogWarning("REALTY no way out of room "+lot);
            }
            laid[lot]=(ground,way);
        }
        void Unlay(int lot)
        {
            if(!laid.TryGetValue(lot,out var x)) return;
            laid.Remove(lot); NavMesh.RemoveLink(x.way); NavMesh.RemoveNavMeshData(x.ground);
            Close56(lot);
        }
        // Another inn: the room is the same, its door is not.
        internal void Rehang(int lot) { if(!laid.TryGetValue(lot,out var x)) return; NavMesh.RemoveLink(x.way); NavMesh.RemoveNavMeshData(x.ground); laid.Remove(lot); porches.Remove(lot); Lay(lot); Roused(lot); }

        // The first things in a room are lent by the inn.
        internal void Furnish56(int lot)
        {
            var c=Lands.CellOf(lot);
            foreach(var (id,x,z,turn) in new[]{("Chest",-3.05f,1.95f,0f),("Bed",2.65f,1.94f,0f),("Bed",2.65f,-1.94f,180f),("Bed",-2.65f,-1.94f,180f),("Table",-.15f,1.75f,0f),("Seat",-.15f,.92f,0f)})
            {
                var rule=Array.Find(farm.build.list,b=>b.id==id); if(rule==null || !rule.look || buildings.Exists(b=>b.Lot==lot && b.name.StartsWith("Inn-"+lot+"-"+id) && (b.transform.position-c-new Vector3(x,0,z)).sqrMagnitude<.1f)) continue;
                Open(Put(rule,"Inn-"+lot+"-"+id+"-"+(++built),c+new Vector3(x,0,z),turn,Seconds,Seconds,lot));
            }
            Physics.SyncTransforms();
        }
        // Walls, floor and light. They stand while somebody is inside and are gone a little later; the things and the work go on without them.
        internal void Chamber(int lot)
        {
            if(lot<0 || chambers.TryGetValue(lot,out var old) && old) return;
            var g=new GameObject("Room "+lot); g.transform.position=Lands.CellOf(lot); chambers[lot]=g;
            var floor=g.AddComponent<BoxCollider>(); floor.center=Vector3.down*.5f; floor.size=new Vector3(24,1,24);
            var rule=Array.Find(farm.build.list,x=>x.id==HouseId); var side=Lands.IsFlat(lot)?SideOf(lot):Visiting?MySide:SideOf(lot);
            var look=Building.Model(rule,g.transform,side).GetComponent<House>(); look.transform.localPosition=Vector3.zero; look.transform.localRotation=Quaternion.identity;
            look.Stand(lot); look.Called=Lands.IsFlat(lot)?land.At(lot)?.name:"Кімната в заїзді";
            // Nobody walks out into the dark: the way out is the door.
            var shut=new GameObject("Shut"); shut.transform.SetParent(g.transform,false); var bar=shut.AddComponent<BoxCollider>(); bar.center=new Vector3(0,1.2f,-look.inner.y-look.thick/2); bar.size=new Vector3(1.5f,2.6f,.25f);
            var exit=new GameObject("exit "+lot); exit.transform.SetParent(g.transform,false); exit.transform.localPosition=new Vector3(0,0,-look.inner.y+.15f); var d=exit.AddComponent<RoomDoor>(); d.lot=lot; doors56.Add(d);
            if(!Dedicated.Headless)
            {
                var dark=GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(dark.GetComponent<Collider>()); dark.transform.SetParent(g.transform,false); dark.transform.localPosition=Vector3.down*.56f; dark.transform.localScale=new Vector3(58,1,58);
                if(Homesteads.Current && Homesteads.Current.Stuff56("WoodDark") is {} m) dark.GetComponent<Renderer>().sharedMaterial=m;
                if(Homesteads.Current) Homesteads.Current.Rent59(g.transform,side);
                var lamp=new GameObject("Lamp").transform; lamp.SetParent(g.transform,false); lamp.localPosition=new Vector3(0,2.5f,.3f); Glow.Kindle(lamp,Vector3.down*.1f,8.5f,3.4f);
            }
            Physics.SyncTransforms();
        }
        void Close56(int lot)
        {
            if(!chambers.TryGetValue(lot,out var g)) return;
            chambers.Remove(lot); emptySince.Remove(lot); doors56.RemoveAll(d=>!d || d.lot==lot && d.Out); if(g) { g.SetActive(false); Destroy(g); }
        }
        public int OpenRooms=>chambers.Count;
        float roomLook; readonly HashSet<int> busy56=new(); readonly List<int> gone56=new();
        void RoomTick()
        {
            if(Time.unscaledTime<roomLook) return; roomLook=Time.unscaledTime+.5f;
            busy56.Clear();
            foreach(var f in Fighters)
            {
                if(f.Gone || !Lands.Beyond(f.Place)) continue;
                int lot=Lands.RoomAt(f.Place);
                if(lot>=0 && ((registry.RightsOn(lot,f.Key)&Leave56.Enter)!=0)) { busy56.Add(lot); continue; }
                StandUp(f); Place(f.Body,Outside(lot>=0?DoorOf(lot):registry.ByKey(f.Key) is {} h?registry.DoorOf(h):null)); Say(f,"Ваш дозвіл скінчився. Ви знову надворі");
            }
            CloseEmpty();
        }
        void CloseEmpty()
        {
            gone56.Clear();
            foreach(var lot in chambers.Keys)
            {
                if(busy56.Contains(lot)) { emptySince.Remove(lot); continue; }
                if(!emptySince.TryGetValue(lot,out float since)) emptySince[lot]=Time.unscaledTime; else if(Time.unscaledTime-since>10) gone56.Add(lot);
            }
            foreach(int lot in gone56) Close56(lot);
        }
        // On a guest's computer: only the room he is in.
        void SeeRoom()
        {
            if(Time.unscaledTime<roomLook) return; roomLook=Time.unscaledTime+.5f;
            busy56.Clear(); if(Lands.RoomAt(player.transform.position) is >=0 and var lot) busy56.Add(lot); CloseEmpty();
        }

        // ------------------------------------------------------------ through the door
        internal static bool AtDoor(Vector3 p,RoomDoor d,float spare=0)=>d && d.isActiveAndEnabled && Mathf.Abs(p.y-d.transform.position.y)<2 && Vector2.Distance(new Vector2(p.x,p.z),new Vector2(d.transform.position.x,d.transform.position.z))<(d.Out?2.1f:2.6f)+spare;
        internal string Enter56(Fighter f,RoomDoor d,int lot)
        {
            if(registry==null || !AtDoor(f.Place,d,Late)) return "Підійдіть до дверей";
            if(f.Helpless) return "Ви поранені";
            if(DoorOf(lot)!=d.home) return "Ця кімната за іншими дверима";
            if((registry.RightsOn(lot,f.Key)&Leave56.Enter)==0) return "Вас сюди не запрошували";
            if(Time.time-f.lastHarm<Peace56) return "Спершу відбийтеся від ворогів";
            if(Hunted(f)) return "За вами женуться. Спершу відірвіться";
            Quiet(f); StandUp(f); f.Dismount(); f.Drawing=false; Chamber(lot); Lay(lot);
            var at=EntryOf(lot); for(int i=0;i<6 && Fighters.Exists(o=>o!=f && !o.Gone && (o.Place-at).sqrMagnitude<.5f);i++) at=EntryOf(lot)+new Vector3((i%3-1)*.7f,0,.5f+i/3*.6f);
            Place(f.Body,at); f.At.rotation=Quaternion.identity; return lot>=Lands.Room && registry.Keeper(lot)?.key==f.Key?"Ваша кімната":land.At(lot)?.name ?? "";
        }
        bool Hunted(Fighter f)=>Array.Exists(robbers,b=>b && b.gameObject.activeSelf && b.Alive && Vector3.Distance(b.transform.position,f.Place)<14) || chases.Exists(c=>c.prey==f && !c.over);
        internal string Exit56(Fighter f,int lot)
        {
            if(registry==null || Lands.RoomAt(f.Place)!=lot || lot<0) return "Підійдіть до дверей";
            if(f.Helpless) return "Ви поранені";
            if((f.Place-(Lands.CellOf(lot)+new Vector3(0,0,-2.4f))).magnitude>2.8f) return "Підійдіть до дверей";
            Quiet(f); StandUp(f); f.Drawing=false; Place(f.Body,Outside(DoorOf(lot))); return null;
        }
        // A relative at the threshold: on through the same door.
        void PassKin()
        {
            foreach(var r in family)
            {
                var a=r.Agent; if(!a || !a.enabled || !a.isOnOffMeshLink) continue;
                var l=a.currentOffMeshLinkData; if(!Lands.Beyond(l.startPos) && !Lands.Beyond(l.endPos)) continue;
                a.CompleteOffMeshLink();
            }
        }

        // ------------------------------------------------------------ the common field
        // Six strips in every one. Whoever has begun a strip keeps it until the harvest.
        internal const int Shared=1600;
        void Common()
        {
            var rule=Array.Find(farm.build.list,b=>b.station && b.kind==SiteKind.Field); int n=0;
            foreach(var a in Addresses.Current.list.Where(a=>a.deed==Deed56.Common))
            {
                int lot=Shared+n++;
                for(int k=0;k<6;k++)
                {
                    string name="Lan-"+(lot-Shared)+"-"+k; if(buildings.Exists(b=>b.name==name)) continue;
                    var at=new Vector3(a.at.x,0,a.at.y)+Quaternion.Euler(0,a.turn,0)*new Vector3((k%3-1)*7.6f,0,(k/3-.5f)*8.6f);
                    Open(Put(rule,name,land.Rest(at),a.turn,Seconds,Seconds,lot));
                }
            }
            Physics.SyncTransforms();
        }
        // Every strip has a little flag: nobody's has none, his own is golden, somebody else's is grey, and a ripe one stands higher.
        public enum StripKind { Free, Mine, Other }
        public StripKind StripOf(WorldSite s)=>Array.Find(realty.strips,x=>x.id==s.name) is not {} x || !Visiting && x.until<=realty.clock?StripKind.Free:mine56!=null && x.who==mine56.id || mine56==null && registry?.ByKey(Myself) is {} h && h.id==x.who?StripKind.Mine:StripKind.Other;
        readonly Dictionary<WorldSite,(Transform pole,Renderer cloth,int look)> flags59=new(); float flagLook59; readonly HashSet<string> ripe59=new();
        void StripFlags()
        {
            if(!Market56 || Time.time<flagLook59) return; flagLook59=Time.time+1; var me=player?player.transform.position:Vector3.zero;
            foreach(var s in sites)
            {
                if(!s || s.Plot==null || !IsShared(s.Lot)) continue; var kind=StripOf(s); bool ripe=s.Plot.Stage is Phase.Ready or Phase.Harvesting;
                // His own corn is ripe: he hears of it wherever he is, once.
                if(kind==StripKind.Mine && ripe) { if(ripe59.Add(s.name)) { Report($"Ваша смуга на громадському лані достигла: {Labels.Name(s.Plot.Crop).ToLower()}. Дорога до неї на карті"); StripRipe=s.access.position; } } else ripe59.Remove(s.name);
                if(Application.isBatchMode) continue; bool near=(s.transform.position-me).sqrMagnitude<90*90; int look=!near || kind==StripKind.Free?-1:(int)kind*2+(ripe?1:0);
                if(!flags59.TryGetValue(s,out var f)) { if(look<0) continue; f=(Pole59(s,out var cloth),cloth,-2); }
                if(f.look!=look)
                {
                    f.look=look; f.pole.gameObject.SetActive(look>=0); if(look>=0) { var b=new MaterialPropertyBlock(); b.SetColor("_BaseColor",kind==StripKind.Mine?new Color(.93f,.72f,.20f):new Color(.52f,.54f,.58f)); f.cloth.SetPropertyBlock(b); f.cloth.transform.localPosition=new(.24f,ripe?1.62f:1.05f,0); }
                }
                flags59[s]=f;
            }
        }
        // Where the ripe strip is, until the map has taken it.
        public Vector3? StripRipe { get; set; }
        static Transform Pole59(WorldSite s,out Renderer cloth)
        {
            var wood=Resources.Load<GameObject>("Horse").GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).First(m=>m && m.name=="HorsePale");
            Renderer Part(PrimitiveType t,Transform to,Vector3 at,Vector3 size) { var g=GameObject.CreatePrimitive(t); Destroy(g.GetComponent<Collider>()); g.transform.SetParent(to,false); g.transform.localPosition=at; g.transform.localScale=size; var r=g.GetComponent<Renderer>(); r.sharedMaterial=wood; return r; }
            var pole=new GameObject("Flag").transform; pole.SetParent(s.transform,false); pole.position=s.access.position+s.transform.right*1.1f; var stick=Part(PrimitiveType.Cylinder,pole,new(0,.9f,0),new(.05f,.9f,.05f)); var b=new MaterialPropertyBlock(); b.SetColor("_BaseColor",new Color(.36f,.24f,.15f)); stick.SetPropertyBlock(b);
            cloth=Part(PrimitiveType.Cube,pole,new(.24f,1.05f,0),new(.44f,.28f,.025f)); return pole;
        }
        internal static bool IsShared(int lot)=>lot>=Shared && lot<Lands.Room;
        string Strip56(Fighter f,WorldSite s)
        {
            if(registry?.ByKey(f.Key) is not {} h) return "Спершу запишіться в заїзді";
            // Whoever has nothing to sow with takes no place from others, and corn that grows is only looked at.
            if(s.Plot.Stage==Phase.Growing) return null;
            if(s.Plot.Stage==Phase.Empty && s.Plot.Pick(f.Bag)==null && f.Bag[Item.Compost]==0) return "Спершу візьміть у скрині насіння: на смугу жита треба 5. У Микити воно теж є";
            var said=registry.Strip(h,s.name); return said.ok?null:said.text;
        }
        // The strips that the people of this lot have sown, always in the same order.
        internal IEnumerable<WorldSite> StripsOf(int lot)
        {
            if(!Market56 || realty.strips.Length==0) yield break;
            string who=Visiting?lot==MyHome?mine56?.id:null:EstateAt(lot) is {} e?registry?.ByKey(KeyOf(e))?.id:lot==Abode?registry?.ByKey(Owner)?.id:null; if(string.IsNullOrEmpty(who)) yield break;
            foreach(var x in realty.strips.Where(x=>x.who==who).OrderBy(x=>x.id,StringComparer.Ordinal)) if(Array.Find(sites,s=>s && s.Plot!=null && s.name==x.id) is {} s && s) yield return s;
        }
        // While the corn grows the strip waits for the one who has sown it, and some time after that.
        void KeepStrip(string key,Fighter f,WorldSite s,bool reaped)
        {
            if(registry?.ByKey(key) is not {} h) return;
            if(reaped) { registry.Reaped(h,s.name); if(f!=null) Toiled(f,Effort.Common,s.name); return; }
            if(Array.Find(realty.strips,x=>x.id==s.name) is {} strip) strip.until=realty.clock+Math.Max(0,(s.Plot.RipeAt-Seconds)/Math.Max(1,gameSecondsPerSecond*Speed))+registry.R.strip;
        }
    }
}
