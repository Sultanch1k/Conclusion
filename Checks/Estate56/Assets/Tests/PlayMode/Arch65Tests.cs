#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// How the five capitals look from the street and from a roof.
public class Arch65Tests : Wire48Base
{
    [OneTimeSetUp] public void Before()=>HamletServer.Market56Wanted=true;
    [OneTimeTearDown] public void After()=>HamletServer.Market56Wanted=null;
    static void Shot(Camera cam,string to,Vector3 from,Vector3 at) { cam.transform.position=from; cam.transform.LookAt(at); var rt=new RenderTexture(1280,720,24){antiAliasing=8}; cam.targetTexture=rt; cam.Render(); RenderTexture.active=rt; var t=new Texture2D(1280,720,TextureFormat.RGB24,false); t.ReadPixels(new Rect(0,0,1280,720),0,0); t.Apply(); File.WriteAllBytes(to,t.EncodeToPNG()); cam.targetTexture=null; RenderTexture.active=null; Object.Destroy(rt); }
    [UnityTest,Explicit,Timeout(600000)] public IEnumerator Sheet()
    {
        const string to="D:/CONCLUSION/Checks/Look65/"; yield return new WaitForSeconds(3); var cam=new GameObject("eye").AddComponent<Camera>(); cam.enabled=false; cam.fieldOfView=40; cam.farClipPlane=700; var at=host.land.Rest(host.BeforeTailor(Side.Crown)+new Vector3(-90,0,90)); var c=host.Hero.Body; c.enabled=false; c.transform.position=at+Vector3.back*8; c.enabled=true;
        foreach(var x in Resources.LoadAll<GameObject>("Arch")) { var g=Object.Instantiate(x,at,Quaternion.identity); var b=g.GetComponentInChildren<MeshRenderer>().bounds; float h=Mathf.Max(b.size.y*1.25f,b.size.x*.8f,1.6f); yield return null; Shot(cam,to+"p_"+x.name+".png",at+new Vector3(h*.55f,h*.75f,h*1.35f),at+Vector3.up*b.size.y*.47f); Object.DestroyImmediate(g); }
    }
    // Where everything stands. Run by hand after a change of the map: it writes Resources/Arch/plan.json.
    [UnityTest,Explicit,Timeout(600000)] public IEnumerator Plan()
    {
        if(Town65.Root) Object.DestroyImmediate(Town65.Root.gameObject); yield return new WaitForSeconds(2); var land=host.land; var ground=land.ground; var data=ground.terrainData; Debug.Log("PLAN65 layers "+string.Join(",",data.terrainLayers.Select(l=>l.name))+" res "+data.alphamapResolution+" size "+data.size);
        var earth=ground.materialTemplate; var where=earth.GetVector("_Land"); Color[][] maps=new Color[2][]; int res=0; for(int k=0;k<2;k++) { var src=earth.GetTexture("_Paint"+k); res=src.width; var rt=RenderTexture.GetTemporary(res,res,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB); Graphics.Blit(src,rt); RenderTexture.active=rt; var tex=new Texture2D(res,res,TextureFormat.RGBA32,false); tex.ReadPixels(new Rect(0,0,res,res),0,0); tex.Apply(); maps[k]=tex.GetPixels(); RenderTexture.active=null; RenderTexture.ReleaseTemporary(rt); }
        float Layer(Vector3 p,int l) { int x=Mathf.Clamp((int)((p.x-where.x)/where.z*res),0,res-1), y=Mathf.Clamp((int)((p.z-where.y)/where.z*res),0,res-1); return maps[l/4][y*res+x][l%4]; } var sum=new float[8]; foreach(Side s in System.Enum.GetValues(typeof(Side))) { Debug.Log($"PLAN65 paint {s} "+string.Join(" ",Enumerable.Range(0,8).Select(l=>$"{Layer(host.BeforeTailor(s),l):0.00}"))); for(int l=0;l<8;l++) sum[l]+=Layer(host.BeforeTailor(s),l); } int dirtA=System.Array.IndexOf(sum,sum.Max()); float Dirt(Vector3 p)=>Layer(p,dirtA); Debug.Log("PLAN65 dirt is "+dirtA+" of "+res);
        var solid=Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r=>r.enabled && r is MeshRenderer or SkinnedMeshRenderer && r.bounds.size.x<45 && r.bounds.size.z<45 && !r.transform.IsChildOf(host.player.transform)).Select(r=>r.bounds).ToList(); var posts=Object.FindObjectsByType<NagPost>(FindObjectsSortMode.None).Select(p=>p.transform.position).ToList(); posts.AddRange(host.sites.Where(s=>s && s.access).Select(s=>s.access.position)); posts.AddRange(Addresses.Current.list.Select(a=>new Vector3(a.gate.x,0,a.gate.y)));
        var hits=new Collider[64]; var list=new List<Piece65>(); var taken=new List<(Vector3 at,float r)>(); float Flat(Vector3 a,Vector3 b)=>new Vector2(a.x-b.x,a.z-b.z).magnitude;
        bool Clear(Vector3 p,float r,float door)
        {
            p=land.Rest(p); if(p.y<HamletServer.Level59+.3f || taken.Any(t=>Flat(t.at,p)<t.r+r) || posts.Any(q=>Flat(q,p)<r+door) || land.lots.Any(l=>!Lands.Beyond(new Vector3(l.at.x,0,l.at.y)) && l.Holds(p,r+.6f))) return false; if(Addresses.Current.list.Any(a=>Mathf.Abs(a.at.x-p.x)<Mathf.Max(a.half.x,a.half.y)+r+.5f && Mathf.Abs(a.at.y-p.z)<Mathf.Max(a.half.x,a.half.y)+r+.5f)) return false;
            foreach(var b in solid) { float x=Mathf.Max(0,Mathf.Abs(b.center.x-p.x)-b.extents.x), z=Mathf.Max(0,Mathf.Abs(b.center.z-p.z)-b.extents.z); if(x*x+z*z<(r+.3f)*(r+.3f)) return false; }
            int n=Physics.OverlapCapsuleNonAlloc(p+Vector3.up*.3f,p+Vector3.up*3,r+.3f,hits); for(int i=0;i<n;i++) if(!(hits[i] is TerrainCollider) && hits[i].transform.root!=host.player.transform.root) return false; if(host.Woods && host.Woods.Near(p,r+1.2f)>=0) return false; return UnityEngine.AI.NavMesh.SamplePosition(p,out _,1.2f,UnityEngine.AI.NavMesh.AllAreas);
        }
        void Put(string id,Vector3 p,float turn,float r,float size=1) { p=land.Rest(p); list.Add(new Piece65{id=id,at=new Vector3(Mathf.Round(p.x*100)/100,Mathf.Round(p.y*100)/100,Mathf.Round(p.z*100)/100),turn=Mathf.Round(turn),size=Mathf.Round(size*100)/100}); taken.Add((p,r)); }
        var dice=new System.Random(65); float Roll(float a,float b)=>a+(b-a)*(float)dice.NextDouble(); string[] trees={"Apple65","Linden65","Apple65","Birch65","Cypress65"};
        foreach(Side s in System.Enum.GetValues(typeof(Side)))
        {
            var mid=host.BeforeTailor(s); int start=list.Count; Vector3 best=default; float room=0; for(float x=-46;x<=46;x+=1.5f) for(float z=-46;z<=46;z+=1.5f) { var p=mid+new Vector3(x,0,z); if(Dirt(p)<.6f || Dirt(p+Vector3.right*3)<.5f || Dirt(p+Vector3.left*3)<.5f || Dirt(p+Vector3.forward*3)<.5f || Dirt(p+Vector3.back*3)<.5f) continue; float r=3.2f; if(!Clear(p,r,1.5f)) continue; while(r<8 && Clear(p,r+.6f,1.5f)) r+=.6f; r-=new Vector2(x,z).magnitude*.03f; if(r>room) { room=r; best=p; } } Debug.Log($"PLAN65 {s} square {best} room {room:0.0} from the tailor {Flat(best,mid):0}"); if(room<=0) continue;
            float face=Quaternion.LookRotation(mid-best).eulerAngles.y; Put("Arch_"+s,best,Mathf.Round(face/90)*90,2.6f); int seats=0; for(int i=0;i<8 && seats<4;i++) { float a=i*90+45+(i>3?45:0); var p=best+Quaternion.Euler(0,a,0)*Vector3.forward*4.6f; if(Clear(p,.95f,.8f)) { Put("Seat65",p,a,1); seats++; } }
            // Along the edge of the roads: a lamp on the road side, a tree behind it on the grass.
            int lamps=0, green=0; var spots=new List<(Vector3 p,Vector3 off)>(); for(float x=-105;x<=105;x+=1.5f) for(float z=-105;z<=105;z+=1.5f) { var p=best+new Vector3(x,0,z); if(new Vector2(x,z).magnitude>105) continue; float d=Dirt(p); if(d<.15f || d>.55f) continue; var g=new Vector3(Dirt(p+Vector3.right*2)-Dirt(p+Vector3.left*2),0,Dirt(p+Vector3.forward*2)-Dirt(p+Vector3.back*2)); if(g.magnitude>.35f) spots.Add((p,-g.normalized)); }
            foreach(var (p,off) in spots.OrderBy(q=>Flat(q.p,best)+Roll(0,6))) { if(lamps<16 && !list.Skip(start).Any(t=>t.id=="Lamp65" && Flat(t.at,p)<15)) { var q=p+off*.5f; if(Clear(q,.35f,1.6f)) { Put("Lamp65",q,Quaternion.LookRotation(off).eulerAngles.y,.6f); lamps++; } } if(green<22 && !list.Skip(start).Any(t=>t.id==trees[(int)s] && Flat(t.at,p)<11)) { var q=p+off*3.4f; if(Dirt(q)<.1f && Clear(q,1.5f,2.2f)) { Put(trees[(int)s],q,Roll(0,360),1.7f,Roll(.85f,1.2f)); green++; } } }
            // Gardens by the houses that belong to nobody of the players.
            int beds=0; var homes=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r=>r.bounds.size.y>4 && r.bounds.size.x is >6 and <24 && r.bounds.size.z is >6 and <24 && Flat(r.bounds.center,best)<110).Select(r=>r.bounds).OrderBy(b=>Flat(b.center,best)).ToArray();
            foreach(var h in homes) { if(beds>=14) break; for(int i=0;i<12;i++) { float a=i*30+Roll(0,20); var d=Quaternion.Euler(0,a,0)*Vector3.forward; var p=h.center+d*(Mathf.Max(h.extents.x,h.extents.z)+4.4f); if(list.Skip(start).Any(t=>t.id.StartsWith("Garden") && Flat(t.at,p)<13) || Dirt(p)>.02f || Dirt(p+d*3)>.1f || Dirt(p-d*3)>.1f || !Clear(p,3.1f,2)) continue; Put("Garden_"+s,p,Quaternion.LookRotation(d).eulerAngles.y,3.3f); beds++; break; } }
            Debug.Log($"PLAN65 {s} seats {seats} lamps {lamps} trees {green} gardens {beds}");
        }
        File.WriteAllText("Assets/Resources/Arch/plan.json",JsonUtility.ToJson(new Plan65{lots=land.lots.Length,list=list.ToArray()})); UnityEditor.AssetDatabase.ImportAsset("Assets/Resources/Arch/plan.json");
    }
    void Stand(Vector3 at) { var c=host.Hero.Body; c.enabled=false; c.transform.position=at+Vector3.up*.05f; c.enabled=true; Physics.SyncTransforms(); }
    static void Take65(Transform bench,Vector3 heart) { if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null) return; Directory.CreateDirectory("D:/CONCLUSION/Checks/Look65"); var cam=new GameObject("eye").AddComponent<Camera>(); cam.enabled=false; cam.fieldOfView=45; Shot(cam,"D:/CONCLUSION/Checks/Look65/sit.png",bench.position+bench.forward*2.6f+bench.right*2+Vector3.up*1.6f,bench.position+Vector3.up*.7f); Object.Destroy(cam.gameObject); }
    // Whoever could walk somewhere before, still can.
    [UnityTest,Timeout(300000)] public IEnumerator NothingStandsInTheWay()
    {
        Assert.NotNull(Town65.Root); Assert.Greater(Town65.Root.childCount,250); yield return new WaitForSeconds(4); var spots=Object.FindObjectsByType<NagPost>(FindObjectsSortMode.None).Select(p=>p.transform.position).Concat(Addresses.Current.list.Select(a=>new Vector3(a.gate.x,0,a.gate.y))).Concat(System.Enum.GetValues(typeof(Side)).Cast<Side>().Select(s=>host.BeforeTailor(s))).Concat(Object.FindObjectsByType<Neighbour>(FindObjectsSortMode.None).Select(h=>h.transform.position)).Select(host.land.Rest).ToArray();
        bool[] Ways() { var path=new UnityEngine.AI.NavMeshPath(); return spots.Select(p=>{ Transform near=null; foreach(Transform x in Town65.Root) if(x.name.StartsWith("Arch_") && (!near || (x.position-p).sqrMagnitude<(near.position-p).sqrMagnitude)) near=x; if((near.position-p).magnitude>140) return false; if(!UnityEngine.AI.NavMesh.SamplePosition(p,out var a,3,UnityEngine.AI.NavMesh.AllAreas) || !UnityEngine.AI.NavMesh.SamplePosition(near.position+Vector3.forward*6,out var b,4,UnityEngine.AI.NavMesh.AllAreas)) return false; return UnityEngine.AI.NavMesh.CalculatePath(a.position,b.position,UnityEngine.AI.NavMesh.AllAreas,path) && path.status==UnityEngine.AI.NavMeshPathStatus.PathComplete; }).ToArray(); }
        var with=Ways(); foreach(var o in Town65.Root.GetComponentsInChildren<UnityEngine.AI.NavMeshObstacle>()) o.enabled=false; yield return new WaitForSeconds(3); var without=Ways(); int lost=0; for(int i=0;i<spots.Length;i++) if(without[i] && !with[i]) { lost++; Debug.Log("ARCH65 lost the way to "+spots[i]); } Debug.Log($"ARCH65 ways {with.Count(w=>w)} of {without.Count(w=>w)}, places {spots.Length}"); Assert.AreEqual(0,lost); Assert.Greater(with.Count(w=>w),60);
        // A bench is for sitting: face to the square, and up again.
        var bench=host.sites.First(s=>s.name=="Street seat 0"); Stand(bench.access.position); yield return null; yield return null; Assert.AreEqual(20,host.sites.Count(s=>s.name.StartsWith("Street seat"))); host.Interact(HamletServer.Owner,bench.transform); Assert.AreSame(bench,host.Hero.Seat); yield return new WaitForSeconds(1); var heart=Town65.Root.Cast<Transform>().Where(x=>x.name.StartsWith("Arch_")).OrderBy(x=>(x.position-bench.transform.position).sqrMagnitude).First(); Assert.Greater(Vector3.Dot(bench.transform.forward,(heart.position-bench.transform.position).normalized),.9f); Take65(bench.transform,heart.position); host.Interact(HamletServer.Owner,bench.transform); Assert.False(host.Hero.Seat);
        foreach(Transform x in Town65.Root) Assert.Less(Mathf.Abs(x.position.y-host.land.Height(x.position)),.1f,x.name);
    }
    // Five countries, five inns; the way from the street to the hired rooms is free in each of them, and nothing on a wall can be bumped into.
    [UnityTest,Timeout(300000)] public IEnumerator EveryCountryHasItsOwnInn()
    {
        yield return new WaitForSeconds(2); var inns=House.All.Where(x=>x.Called=="Корчма").ToArray(); Assert.GreaterOrEqual(inns.Length,5); var faces=new HashSet<string>(); var c=host.Hero.Body; var busy=new Collider[32]; foreach(var n in host.folk) if(n) foreach(var k in n.GetComponentsInChildren<Collider>()) k.enabled=false;
        foreach(var x in inns)
        {
            faces.Add(string.Join(" ",x.transform.Find("Room").Cast<Transform>().Select(p=>p.name+p.localPosition.ToString("0.0"))));
            c.enabled=false; c.transform.position=x.transform.TransformPoint(new Vector3(0,.1f,-x.inner.y+.7f)); c.enabled=true; Physics.SyncTransforms();
            foreach(var way in new[]{new Vector3(.35f,0,0),new Vector3(1.4f,0,x.inner.y-.9f)}) for(int i=0;i<200;i++) { var to=x.transform.TransformPoint(way)-c.transform.position; to.y=0; if(to.magnitude<.15f) break; c.Move((to.normalized*4+Vector3.down*6)*.02f); if(i%50==0) yield return null; }
            var l=x.transform.InverseTransformPoint(c.transform.position); Assert.Less(new Vector2(l.x-1.4f,l.z-x.inner.y+.9f).magnitude,.5f,$"way to the rooms in {x.transform.position}: {l}");
            yield return Until(()=>x.GetComponentsInChildren<Transform>(true).Any(t=>t.name.StartsWith("In_")),12); Assert.True(x.GetComponentsInChildren<Transform>(true).Any(t=>t.name.StartsWith("In_")),"walls of "+x.transform.position); Assert.False(x.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("In_")).Any(t=>t.GetComponentInChildren<Collider>()));
        }
        Assert.AreEqual(5,faces.Count);
    }
    [UnityTest,Explicit,Timeout(600000)] public IEnumerator Rooms()
    {
        yield return new WaitForSeconds(2); var h=Homesteads.Current; Directory.CreateDirectory("D:/CONCLUSION/Checks/Look65"); var cam=new GameObject("eye").AddComponent<Camera>(); cam.enabled=false; cam.fieldOfView=58; var near=typeof(Homesteads).GetMethod("Nearest",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
        foreach(Side s in System.Enum.GetValues(typeof(Side)))
        {
            var mine=House.All.Where(x=>x.Called!=null && (Side)near.Invoke(h,new object[]{x.transform.position})==s).ToArray(); var show=mine.Where(x=>x.name.EndsWith("Inn")).Take(1).Concat(mine.Where(x=>x.name.EndsWith("_Seat")).Take(1)).Concat(mine.Where(x=>x.name=="House").GroupBy(x=>x.Called).Select(g=>g.First()).Take(2)).ToArray();
            for(int i=0;i<show.Length;i++) { var x=show[i]; var c=host.Hero.Body; c.enabled=false; c.transform.position=x.transform.TransformPoint(new Vector3(0,.1f,-x.inner.y+1)); c.enabled=true; Physics.SyncTransforms(); yield return new WaitForSeconds(6); for(int k=0;k<30;k++) { House.Look(x,x.transform.forward,.1f); yield return null; } var from=x.transform.TransformPoint(new Vector3(-.4f,x.inner.y<2.7f?4.2f:4.9f,-x.inner.y-2.6f)); Shot(cam,$"D:/CONCLUSION/Checks/Look65/in_{s}_{i}.png",from,x.transform.TransformPoint(new Vector3(0,.9f,.3f))); Debug.Log($"ARCH65 in {s} {i} {x.Called} {x.name}");  Assert.False(Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None).Any(r=>!r.forceRenderingOff && x.name.EndsWith("_Seat") && r.GetComponentInParent<Neighbour>() is {} n && n.Asleep && (r.bounds.center-x.transform.position).magnitude<3.5f),"somebody sleeps before the throne"); }
        }
        foreach(var x in House.All) { } House.Look(null,Vector3.forward,1); Object.Destroy(cam.gameObject);
    }
    [UnityTest,Explicit,Timeout(600000)] public IEnumerator Streets()
    {
        const string to="D:/CONCLUSION/Checks/Look65/"; Directory.CreateDirectory(to); yield return new WaitForSeconds(3); var cam=new GameObject("eye").AddComponent<Camera>(); cam.enabled=false; cam.fieldOfView=52; cam.farClipPlane=700;
        void Take(string n,Vector3 from,Vector3 at) { cam.transform.position=from; cam.transform.LookAt(at); var rt=new RenderTexture(1280,720,24){antiAliasing=8}; cam.targetTexture=rt; cam.Render(); RenderTexture.active=rt; var t=new Texture2D(1280,720,TextureFormat.RGB24,false); t.ReadPixels(new Rect(0,0,1280,720),0,0); t.Apply(); File.WriteAllBytes(to+n+".png",t.EncodeToPNG()); cam.targetTexture=null; RenderTexture.active=null; Object.Destroy(rt); }
        foreach(Side s in System.Enum.GetValues(typeof(Side)))
        {
            var heart=Town65.Root.Find("Arch_"+s).position; var c=host.Hero.Body; c.enabled=false; c.transform.position=host.land.Rest(heart+Vector3.back*7)+Vector3.up*.05f; c.enabled=true; Physics.SyncTransforms(); yield return new WaitForSeconds(1.5f); Take(s+"_top",heart+new Vector3(-62,48,-62),heart);
            if(s==Side.Khan || s==Side.Crown) { var clock=typeof(HamletServer).GetProperty("Seconds"); double was=host.Seconds; clock.SetValue(host,System.Math.Floor(was/86400)*86400+14*3600+30*60); cam.gameObject.tag="MainCamera"; var old=Camera.allCameras; cam.transform.position=heart+Vector3.back*14+Vector3.up*3; cam.enabled=true; foreach(var o in old) o.gameObject.tag="Untagged"; yield return new WaitForSeconds(2.5f); cam.enabled=false; Take(s+"_night",heart+new Vector3(-9,3.2f,-15),heart+Vector3.up*2.5f); foreach(var o in old) o.gameObject.tag="MainCamera"; cam.gameObject.tag="Untagged"; Debug.Log("ARCH65 hour "+host.Hour); clock.SetValue(host,was); yield return new WaitForSeconds(2); }
            for(int i=0;i<2;i++) { var d=Quaternion.Euler(0,i*150+35,0)*Vector3.forward; var p=heart+d*17; p.y=host.land.Rest(p).y+2.4f; Take($"{s}_st{i}",p,heart+Vector3.up*3.4f); } var bed=Town65.Root.Cast<Transform>().Where(x=>x.name=="Garden_"+s).OrderBy(x=>(x.position-heart).sqrMagnitude).First(); var q=bed.position+bed.forward*9+bed.right*4; q.y=host.land.Rest(q).y+2.6f; Take(s+"_bed",q,bed.position+Vector3.up*1.5f);
        }
    }
}
#endif
