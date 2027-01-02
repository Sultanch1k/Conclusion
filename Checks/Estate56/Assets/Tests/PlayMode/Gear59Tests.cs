#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// What a horse wears and carries, and how it goes through water.
public class Gear59Tests : Wire48Base
{
    [OneTimeSetUp] public void Before() { HamletServer.Market56Wanted=true; }
    [OneTimeTearDown] public void After() { HamletServer.Market56Wanted=null; }
    void Stand(Fighter f,Vector3 at) { var c=f.Body; c.enabled=false; c.transform.position=at+Vector3.up*.05f; c.enabled=true; Physics.SyncTransforms(); }
    bool Do(Fighter f,HorseAct a,int at,int n,out string said) { said=host.ServeHorse(f,(byte)a,at,n,out bool ok); Debug.Log($"GEAR59 {a} {n} {ok}: {said}"); return ok; }
    HorseData Give(Fighter f,string line) { var h=new HorseData{line=line,name="Вітер",brand=1,number=77,bought=host.FolkDays,paid=host.FolkDays}; System.Array.Resize(ref f.Stable.horses,f.Stable.horses.Length+1); f.Stable.horses[^1]=h; (f==host.Hero?host.Bag:f.Bag).Add(Item.Horse,1); f.Stable.given=true; return h; }
    static void Shot(Vector3 eye,Vector3 at,string file,float view=40)
    {
        System.IO.Directory.CreateDirectory("../Look59"); var c=new GameObject("eye").AddComponent<Camera>(); c.CopyFrom(Camera.main); c.fieldOfView=view; c.transform.position=eye; c.transform.LookAt(at);
        var rt=new RenderTexture(1600,800,24); c.targetTexture=rt; c.Render(); RenderTexture.active=rt; var p=new Texture2D(1600,800); p.ReadPixels(new Rect(0,0,1600,800),0,0); p.Apply(); System.IO.File.WriteAllBytes($"../Look59/{file}.png",p.EncodeToPNG()); RenderTexture.active=null; Object.Destroy(c.gameObject);
    }

    [UnityTest] public IEnumerator BagsAreAStoreWithOnePlaceForEveryThing()
    {
        yield return new WaitForSeconds(1.5f); var f=host.Hero; int at=System.Array.FindIndex(host.Firms.places,p=>p.station && p.side==Side.Host); var k=host.NeighbourNamed(host.Firms.places[at].keeper).transform; Stand(f,k.position+k.forward*1.5f);
        var h=Give(f,"Village"); int i=System.Array.IndexOf(f.Stable.horses,h); f.Stable.horses=new[]{h}.Concat(f.Stable.horses.Where(x=>x!=h)).ToArray(); i=0; host.Bag.Add(Item.Coin,30000); host.Bag.Add(Item.Wood,30);
        int wood=host.Bag[Item.Wood]; Assert.False(Do(f,HorseAct.Pack,-1,HamletServer.PackCode(i,Item.Wood,true,10),out _),"no bags yet");
        Assert.True(Do(f,HorseAct.Tune,at,i*Gear59.Step+3,out _)); Assert.False(Do(f,HorseAct.Tune,at,i*Gear59.Step+3,out _),"twice");
        Assert.True(Do(f,HorseAct.Pack,-1,HamletServer.PackCode(i,Item.Wood,true,10),out _)); Assert.AreEqual(wood-10,host.Bag[Item.Wood]); Assert.AreEqual(10,host.CargoOf(h)[Item.Wood]);
        // Neither money nor another horse goes in, nor more than there is, nor a broken number.
        Assert.False(Do(f,HorseAct.Pack,-1,HamletServer.PackCode(i,Item.Coin,true,10),out _)); Assert.False(Do(f,HorseAct.Pack,-1,HamletServer.PackCode(i,Item.Horse,true,1),out _));
        Assert.False(Do(f,HorseAct.Pack,-1,-5,out _)); Assert.False(Do(f,HorseAct.Pack,-1,int.MaxValue,out _));
        Assert.True(Do(f,HorseAct.Pack,-1,HamletServer.PackCode(i,Item.Wood,true,900),out _)); Assert.AreEqual(wood,host.Bag[Item.Wood]+host.CargoOf(h)[Item.Wood]);
        // Full bags are not sold, and the file keeps them.
        Assert.False(Do(f,HorseAct.Sell,at,i,out var no)); StringAssert.Contains("сакви",no); Assert.False(Do(f,HorseAct.Offer,at,i*HorseRules.Asks+50,out _));
        var back=JsonUtility.FromJson<StableData>(JsonUtility.ToJson(f.Stable)).Sound(host.Horses); CollectionAssert.AreEqual(h.cargo,back.horses[i].cargo);
        // Full bags are felt. Somebody far from a horse that is not under his saddle does not reach them.
        Assert.Greater(host.Laden(h),0); Give(f,"Town").bags=true; Stand(f,host.land.Rest(k.position+new Vector3(70,0,0))); int far=f.Stable.horses.Length-1; Assert.False(Do(f,HorseAct.Pack,-1,HamletServer.PackCode(far,Item.Wood,true,1),out _));
        // The horse is taken away: the load comes to the master, nothing twice.
        int all=host.Bag[Item.Wood]+host.CargoOf(h)[Item.Wood]; int store=host.StoreOf(host.HomeLot)?[Item.Wood] ?? 0; host.Unload(f,h); Assert.AreEqual(all+store,host.Bag[Item.Wood]+(host.StoreOf(host.HomeLot)?[Item.Wood] ?? 0)); Assert.AreEqual(0,h.cargo.Length);
        // Every thing of the shelf can be put on, is seen in the style, and fits the wire.
        f.Stable.horses=new[]{h}; Stand(f,k.position+k.forward*1.5f); uint was=Mount.Style(0,h);
        for(int g=1;g<=Gear59.all.Length;g++) { if(Gear59.all[g-1].has(h)) continue; Assert.True(Do(f,HorseAct.Tune,at,g,out _),Gear59.all[g-1].name); uint now=Mount.Style(0,h); Assert.AreNotEqual(was,now,Gear59.all[g-1].name); was=now; }
        using var m=new System.IO.MemoryStream(); var w=new System.IO.BinaryWriter(m); new Look{item=(byte)Item.Horse,mount=was}.Write(w); m.Position=0; Assert.AreEqual(was,Look.Read(new System.IO.BinaryReader(m)).mount);
    }

    // Shallow water slows, deep water carries: the horse swims with its rider and comes out on the other side.
    [UnityTest,Timeout(300000)] public IEnumerator AHorseSwims()
    {
        yield return new WaitForSeconds(1.5f); var f=host.Hero; var h=Give(f,"Cossack"); f.Stable.horses=new[]{h}; var land=host.land; float deepest=0; Vector3 pool=default; int wet=0, deep=0;
        for(float x=-land.half+20;x<land.half-20;x+=4) for(float z=-land.half+20;z<land.half-20;z+=4) { float d=HamletServer.Level59-land.Height(new Vector3(x,0,z)); if(d>0) wet++; if(d>HamletServer.Draft) deep++; if(d>deepest) { deepest=d; pool=new Vector3(x,0,z); } }
        Debug.Log($"WATER59 deepest {deepest:0.00} at {pool}, wet {wet}, to swim {deep} of {(land.half*2-40)*(land.half*2-40)/16:0}");
        Assert.Greater(deep,20,"there is deep water");
        // The nearest bank to the pool, one way and the other.
        Vector3 way=Vector3.zero; float shortest=999; for(int a=0;a<360;a+=10) { var d=Quaternion.Euler(0,a,0)*Vector3.forward; float s=0; while(s<200 && land.Height(pool+d*s)<HamletServer.Level59+.1f) s+=1; if(s<shortest) { shortest=s; way=d; } }
        var bank=pool+way*(shortest+6); Stand(f,land.Rest(bank)); foreach(var c in Physics.OverlapCapsule(land.Rest(bank)+Vector3.up*.6f,land.Rest(bank)-way*9+Vector3.up*1.2f,.5f)) Debug.Log($"WATER59 in the way: {c.name} of {c.transform.parent?.name}, {c.GetType().Name} {c.bounds}"); host.Equip(HamletServer.Owner,Item.Horse); yield return null; Assert.True(f.Rides); float low=99; bool swam=false; float was=Time.time; int shots=0; Debug.Log($"WATER59 bank {shortest} m away at {bank}");
        for(float t=0;t<90 && Vector3.Distance(new Vector3(f.Place.x,0,f.Place.z),pool)>3;t+=Time.deltaTime) { host.MoveIntent(HamletServer.Owner,-way,true); var p=f.Place; low=Mathf.Min(low,p.y); if(p.y<HamletServer.Level59-1.1f && host.DepthAt(p)>HamletServer.Draft) { swam=true; if(shots==0 && t>1) { shots++; yield return new WaitForSeconds(.1f); } } yield return null; }
        float took=Time.time-was; Debug.Log($"WATER59 in {took:0.0} s, lowest {low:0.00}, rides {f.Rides}, at {f.Place}"); Assert.True(swam); Assert.Greater(low,HamletServer.Level59-HamletServer.Draft-.35f,"nobody goes under"); Assert.True(f.Rides);
        for(int i=0;i<25;i++) { host.MoveIntent(HamletServer.Owner,-way,true); yield return null; }
        var side=Vector3.Cross(Vector3.up,way); Shot(f.Place+side*6+Vector3.up*2.6f,f.Place+Vector3.up*1.2f,"swim"); Shot(f.Place+way*6.5f+Vector3.up*3+side*2,f.Place+Vector3.up*1.2f,"swim2");
        for(float t=0;t<90 && f.Place.y<HamletServer.Level59+.15f;t+=Time.deltaTime) { host.MoveIntent(HamletServer.Owner,way,true); yield return null; }
        Assert.Greater(f.Place.y,HamletServer.Level59,"and it comes out again"); Assert.Greater(h.water,.95f);
    }

    // A rider who found himself in a stall of a station comes out of it by himself, in every country.
    [UnityTest,Timeout(300000)] public IEnumerator EveryStationLetsARiderOut()
    {
        yield return new WaitForSeconds(1.5f); var f=host.Hero; f.Stable.horses=new[]{Give(f,"Cossack")}; string bad=""; var root=GameObject.Find("Stations 58").transform; Assert.AreEqual(5,root.childCount);
        foreach(Transform s in root) foreach(var spot in new[]{new Vector3(5.1f,.1f,1),new Vector3(3.1f,.1f,1),new Vector3(.9f,.1f,1),new Vector3(-1.2f,.1f,1),new Vector3(5.6f,.1f,1)})
        {
            if(f.Rides) f.Dismount(); Stand(f,s.TransformPoint(spot)); f.Body.transform.rotation=s.rotation; yield return null; if(!f.Rides) host.Equip(HamletServer.Owner,Item.Horse); yield return null; bool rode=f.Rides;
            var goal=s.TransformPoint(new Vector3(0,0,-9)); var path=new UnityEngine.AI.NavMeshPath(); Vector3[] way=null; int n=1; float look=0,t=0,went=0; var last=f.Place;
            for(;t<14;t+=Time.deltaTime)
            {
                var d=goal-f.Place; d.y=0; if(d.magnitude<2.5f) break; if(t>=look) { look=t+1.5f; way=null; n=1; if(UnityEngine.AI.NavMesh.SamplePosition(f.Place,out var a,4,-1) && UnityEngine.AI.NavMesh.SamplePosition(goal,out var b,5,-1) && UnityEngine.AI.NavMesh.CalculatePath(a.position,b.position,-1,path) && path.corners.Length>1) way=path.corners; }
                while(way!=null && n<way.Length-1 && Vector2.Distance(new(f.Place.x,f.Place.z),new(way[n].x,way[n].z))<1) n++;
                d=(way==null?goal:way[n])-f.Place; d.y=0; host.MoveIntent(HamletServer.Owner,d.normalized,true); went+=(f.Place-last).magnitude; last=f.Place; yield return null;
            }
            string line=$"{s.name} {spot} rode {rode}, {t:0.0} s, {went:0} m, at {s.InverseTransformPoint(f.Place)}, way {(way==null?"none":string.Join(" ",way.Select(w=>s.InverseTransformPoint(w).ToString("0.0"))))}"; Debug.Log("OUT59 "+line); if(t>=14) bad+=line+"\n";
        }
        Assert.AreEqual("",bad);
    }

    // From every station there is a way to every place a letter goes to.
    [UnityTest,Timeout(300000)] public IEnumerator LettersCanBeReached()
    {
        yield return new WaitForSeconds(1.5f); string bad=""; var far=new Wayfinder(host.land.half); var way=new System.Collections.Generic.List<Vector3>();
        foreach(var p in host.Firms.places.Where(x=>x.station))
        {
            int at=HamletServer.CourseOf(p); far.Aim(host.NeighbourNamed(p.keeper).transform.position);
            for(int k=0;k<HorseRoads.spots.Length;k++)
            {
                if(HorseRoads.metres[at][k]>3000 || HorseRoads.metres[at][k]<250) continue; var to=host.land.Rest(new Vector3(HorseRoads.spots[k].x,0,HorseRoads.spots[k].y)); bool ok=false; float metres=0; for(int i=0;i<2500 && !ok;i++) { ok=far.Reach(to,host.land,way,out metres); if(i%60==59) yield return null; }
                Debug.Log($"FAR59 {p.id} to {HorseRoads.names[k]} {ok} {metres:0} m, the letter says {HorseRoads.metres[at][k]}"); if(!ok || metres>HorseRoads.metres[at][k]*1.5f+60) bad+=$"{p.id} to {HorseRoads.names[k]} {ok} {metres:0} of {HorseRoads.metres[at][k]}\n";
            }
        }
        Assert.AreEqual("",bad);
    }

    [UnityTest,Explicit,Timeout(300000)] public IEnumerator Pictures()
    {
        yield return new WaitForSeconds(1.5f); var look=Resources.Load<GameObject>("Horse").GetComponent<Mount>(); var rules=host.Horses; var at=new Vector3(0,400,0); var floor=GameObject.CreatePrimitive(PrimitiveType.Cube); floor.transform.position=at-Vector3.up*.5f; floor.transform.localScale=new Vector3(60,1,60); floor.GetComponent<Renderer>().sharedMaterial=look.GetComponentsInChildren<MeshRenderer>(true).SelectMany(r=>r.sharedMaterials).First(m=>m.name=="HorsePale");
        var b=new MaterialPropertyBlock(); b.SetColor("_BaseColor",new Color(.52f,.60f,.38f)); floor.GetComponent<Renderer>().SetPropertyBlock(b);
        Mount Put(string id,float x,float z,HorseData h=null,float yaw=90) { var m=Object.Instantiate(look,at+new Vector3(x,0,z),Quaternion.Euler(0,yaw,0)); m.shown=true; m.Dress(Mount.Style(System.Array.FindIndex(rules.lines,l=>l.id==id),h)); return m; }
        void Clear() { foreach(var m in Object.FindObjectsByType<Mount>()) if(m.transform.position.y>300) Object.DestroyImmediate(m.gameObject); }
        var ids=rules.lines.Select(l=>l.id).ToArray();
        for(int page=0;page*8<ids.Length;page++) { int n=0; foreach(var id in ids.Skip(page*8).Take(8)) { Put(id,(n%4-1.5f)*3.3f,n/4*-3.4f); n++; } yield return new WaitForSeconds(.3f); Shot(at+new Vector3(0,4.6f,-14),at+new Vector3(0,.8f,-1.6f),"lines"+page,38); Clear(); yield return null; }
        var sets=new[]{("Village",new HorseData{bags=true}),("Cossack",new HorseData{bags=true,saddle=1,bridle=true,stirrup=true,trim=1,crest=1}),("Reiter",new HorseData{saddle=2,armour=1,plume=1,bridle=true,stirrup=true,crest=2}),("Royal",new HorseData{saddle=2,armour=2,plume=2,gilt=true,trim=6,bridle=true,stirrup=true,crest=2}),
            ("Khan",new HorseData{saddle=2,gilt=true,trim=3,mane=3,plume=1,bridle=true,crest=5}),("Tsar",new HorseData{saddle=2,cape=true,trim=7,crest=4,plume=2,bridle=true}),("Khmel",new HorseData{saddle=2,cape=true,trim=1,mane=3,crest=1,plume=2,bridle=true}),("Onyx",new HorseData{saddle=2,gilt=true,trim=5,mane=3,plume=2,bridle=true,stirrup=true})};
        int q=0; foreach(var (id,h) in sets) { Put(id,(q%4-1.5f)*3.3f,q/4*-3.4f,h); q++; } yield return new WaitForSeconds(.3f); Shot(at+new Vector3(0,4.6f,-14),at+new Vector3(0,.8f,-1.6f),"gear",38); Clear();
        q=0; foreach(var (id,h) in sets.Skip(3).Take(4)) Put(id,(q++-1.5f)*2.2f,0,h,205); yield return new WaitForSeconds(.3f); Shot(at+new Vector3(0,2.6f,-8.5f),at+new Vector3(0,1.2f,0),"front",40); Clear();
    }
}
#endif
