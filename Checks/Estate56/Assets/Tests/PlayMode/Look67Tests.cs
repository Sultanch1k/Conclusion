#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

// Pictures of block 67. Run by hand.
public class Look67Tests : Wire48Base
{
    [OneTimeSetUp] public void Before() { HamletServer.Market56Wanted=true; }
    [OneTimeTearDown] public void After() { HamletServer.Market56Wanted=null; }
    const string To="D:/CONCLUSION/Checks/Look67/";
    static void Shot(Camera cam,string name,Vector3 from,Vector3 at,int w=960,int h=540) { cam.transform.position=from; cam.transform.LookAt(at); var rt=new RenderTexture(w,h,24){antiAliasing=4}; cam.targetTexture=rt; cam.Render(); RenderTexture.active=rt; var t=new Texture2D(w,h,TextureFormat.RGB24,false); t.ReadPixels(new Rect(0,0,w,h),0,0); t.Apply(); File.WriteAllBytes(To+name+".png",t.EncodeToPNG()); cam.targetTexture=null; RenderTexture.active=null; Object.Destroy(rt); }
    void Stand(Vector3 at) { var c=host.Hero.Body; c.enabled=false; c.transform.position=at+Vector3.up*.05f; c.enabled=true; Physics.SyncTransforms(); }
    [UnityTest,Explicit,Timeout(900000)] public IEnumerator Places()
    {
        Directory.CreateDirectory(To); yield return new WaitForSeconds(3); var cam=new GameObject("eye").AddComponent<Camera>(); cam.enabled=false; cam.fieldOfView=50; cam.farClipPlane=600;
        var set=new[]{("School1",8.5f),("Khata",13f),("Tavern1",9f),("Kuznia",13f),("Shop1",7f),("StoneStore",10f),("Inn",18f),("Host_Seat",22f),("Crown_Seat",22f),("Tsar_Seat",22f),("Khan_Seat",22f),("Sich_Seat",22f)};
        foreach(var (n,far) in set)
        {
            var r=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).FirstOrDefault(x=>x.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh && f.sharedMesh.name==n && !x.GetComponentInParent<Building>()); if(!r) { Debug.Log("LOOK67 no "+n); continue; }
            var mid=r.bounds.center; Stand(host.land.Rest(mid+r.transform.forward*-far*1.3f)); yield return null; yield return null; var from=mid+(-r.transform.forward+r.transform.right*.55f).normalized*far; from.y=Mathf.Max(host.land.Height(from)+2.6f,mid.y+.4f); Shot(cam,n,from,mid); Debug.Log("LOOK67 "+n);
        }
    }
    // The fourteen houses of work and the royal court, each from the side where nothing stands between it and the eye.
    [UnityTest,Explicit,Timeout(900000)] public IEnumerator Trades()
    {
        Directory.CreateDirectory(To); yield return new WaitForSeconds(3); var cam=new GameObject("eye").AddComponent<Camera>(); cam.enabled=false; cam.fieldOfView=50; cam.farClipPlane=600;
        foreach(var h in Trade68.All) { var v=h.transform.position+h.transform.rotation*new Vector3(3,0,13); v.y=host.land.Height(v)+2.2f; Stand(host.land.Rest(h.transform.position+h.transform.forward*9)); yield return new WaitForSeconds(.3f); Shot(cam,"v_"+h.name.Replace("Trade 68 ",""),v,h.transform.position+Vector3.up*1.8f); }
        int nth=0; foreach(var g in Trade68.Stood.Where(x=>x && (x.name[0]!='T' && x.name[0]!='N' || nth<12 && x.transform.parent.name.EndsWith("2")|| nth<12 && x.transform.parent.name.EndsWith("8")))) { var c=g.GetComponentInChildren<MeshRenderer>().bounds; var v=g.transform.position+g.transform.rotation*new Vector3(.75f,0,1).normalized*(c.extents.magnitude*1.9f+1); v.y=host.land.Height(v)+1.9f; Stand(host.land.Rest(v+(v-c.center)*.3f)); yield return new WaitForSeconds(.3f); Shot(cam,"w_"+nth++,v,c.center); Debug.Log("LOOK68 thing "+g.name+" "+c.center); }
        if(Trade68.Stood.Find(x=>x && x.name=="Chaika 68") is {} ship) { Stand(host.land.Rest(ship.transform.position+ship.transform.right*-12)); yield return new WaitForSeconds(.5f); for(int i=0;i<4;i++) { var v=ship.transform.position+Quaternion.Euler(0,i*90+30,0)*Vector3.forward*11+Vector3.up*6; Shot(cam,"x_"+i,v,ship.transform.position+Vector3.up*1.5f); } }
        { var inn=Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).First(f=>f.sharedMesh && f.sharedMesh.name=="Inn").transform; var at=inn.TransformPoint(new Vector3(3.4f,2.5f,4.5f)); Stand(host.land.Rest(inn.TransformPoint(new Vector3(3.4f,0,14)))); yield return null; yield return null; Shot(cam,"v_inn1",inn.TransformPoint(new Vector3(4.4f,2,7.2f)),at); Shot(cam,"v_inn2",inn.TransformPoint(new Vector3(1,2,15)),inn.TransformPoint(new Vector3(0,2.5f,0))); }
        foreach(var h in Trade68.All) { var bc=h.GetComponentInChildren<MeshRenderer>().bounds; Debug.Log($"LOOK68 {h.name} {bc.size:0.0} near "+string.Join(", ",Physics.OverlapBox(bc.center,bc.extents*.7f,Quaternion.identity,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Where(c=>!c.transform.IsChildOf(h.transform.parent)).Select(c=>c.name+"/"+c.transform.parent?.name).Distinct())); }
        foreach(var n in new[]{"Bakery","Banya","Barber","Smoke","Hunters","Kavyarnia","Archery","Shynok","Fence","YamCrown","YamSich","YamKhan","YamHost","YamTsar","Courtyard","Sich_Seat","Crown_Seat"})
        {
            var all=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(x=>x.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh && (f.sharedMesh.name==n || f.sharedMesh.name.StartsWith(n+"_")) && !f.sharedMesh.name.Contains("LOD")).ToArray(); if(all.Length==0) { Debug.Log("LOOK67 no "+n); continue; }
            var box=all[0].bounds; foreach(var r in all) if(Vector3.Distance(r.bounds.center,all[0].bounds.center)<40) box.Encapsulate(r.bounds); float far=Mathf.Clamp(Mathf.Max(box.size.x,box.size.z)*1.15f+4,8,40); Stand(host.land.Rest(box.center+Vector3.back*far*1.4f)); yield return null; yield return null; var mid=box.center; float best=-1; var from=mid;
            for(int i=0;i<16;i++) { var d=Quaternion.Euler(0,i*22.5f+10,0)*Vector3.forward; var p=mid+d*far; p.y=host.land.Height(p)+3.2f; var to=mid-d*Mathf.Min(box.extents.x,box.extents.z); float open=Physics.SphereCast(p,.4f,(mid-p).normalized,out var hit,far)?hit.distance:far; if(Physics.CheckSphere(p,1.2f)) open-=8; if(open>best+.5f) { best=open; from=p; } }
            Shot(cam,"t_"+n,from,mid); Shot(cam,"u_"+n,mid+new Vector3(-(from-mid).x,0,-(from-mid).z)+Vector3.up*(from.y-mid.y),mid); Debug.Log("LOOK67 "+n+" "+far+" "+best);
        }
    }
    [UnityTest,Explicit,Timeout(900000)] public IEnumerator Rings()
    {
        Directory.CreateDirectory(To); yield return new WaitForSeconds(3); Stand(host.BeforeTailor(Side.Host)); host.Attire.owned=Attire63.All; int code=Attire63.With(Attire63.With(Attire63.With(1,Attire63.RingRuby),Attire63.RingDiamond),Attire63.Earring); host.Attire.worn=code; yield return new WaitForSeconds(1.5f); var me=host.player.transform; var cam=new GameObject("eye").AddComponent<Camera>(); cam.enabled=false; cam.fieldOfView=50; cam.farClipPlane=300; Glint67.GlintEye=cam; int sparks=0;
        for(int i=0;i<4;i++) { cam.transform.position=me.position+Vector3.up*1.9f+me.forward*3.5f; for(int k=0;k<400 && !Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Any(r=>r.name=="spark" && r.enabled && r.transform.lossyScale.x>.05f);k++) yield return null; if(Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Any(r=>r.name=="spark" && r.enabled)) sparks++; Shot(cam,"ring"+i,cam.transform.position,me.position+Vector3.up*1.1f); yield return new WaitForSeconds(.8f); }
        Debug.Log("LOOK67 sparks seen "+sparks); Glint67.GlintEye=null; var hud=Object.FindAnyObjectByType<GameHud>(); hud.OpenAttire(); yield return new WaitForSeconds(.5f); var glass=(Glass63)typeof(GameHud).GetField("glass",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(hud);
        foreach(var left in new[]{false,true}) { glass.ToHand(true,left); yield return new WaitForSeconds(1.2f); RenderTexture.active=glass.picture; var t=new Texture2D(640,960,TextureFormat.RGB24,false); t.ReadPixels(new Rect(0,0,640,960),0,0); t.Apply(); File.WriteAllBytes(To+"hand"+(left?"L":"R")+".png",t.EncodeToPNG()); RenderTexture.active=null; }
    }
    // The sign leads from the street into the hall and on to the door itself.
    [UnityTest,Timeout(300000)] public IEnumerator TheOwnDoorIsShown()
    {
        yield return Until(()=>host.Realty!=null && host.Realty.rooms.Any(r=>r.own),20); var room=host.Realty.rooms.First(r=>r.own); var door=host.Doors56.First(d=>!d.Out && d.home.id==room.door); var hall=House.All.First(h=>h.Called=="Корчма" && h.Inside(door.transform.position+door.transform.forward*.9f));
        Stand(host.land.Rest(hall.Doorway-hall.transform.forward*9)); yield return null; var sign=host.OwnDoorSign(); Assert.IsNotNull(sign); Assert.Less(Vector3.Distance(sign.Value.at,hall.Doorway),3.5f); StringAssert.Contains("Вхід",sign.Value.text);
        Stand(hall.transform.position); yield return null; sign=host.OwnDoorSign(); Assert.IsNotNull(sign); Assert.Less(Vector3.Distance(sign.Value.at,door.transform.position),2.5f); Debug.Log("LOOK67 sign "+sign.Value.text);
        Stand(hall.Doorway-hall.transform.forward*120); yield return null; Assert.IsNull(host.OwnDoorSign());
    }
    // The eye behind the back of a newcomer before the inn: as the game sets it, and after the turn of block 67.
    [UnityTest,Explicit,Timeout(300000)] public IEnumerator FirstSight()
    {
        Directory.CreateDirectory(To); yield return new WaitForSeconds(4); Stand(new Vector3(-408.66f,1.2f,40.23f)); var v=host.player.GetComponent<PlayerView>(); v.enabled=true; var cam=new GameObject("eye").AddComponent<Camera>(); cam.enabled=false; cam.fieldOfView=50; cam.farClipPlane=600; var was=v.view; v.view=cam; v.pitch=19;
        for(int i=0;i<2;i++) { v.yaw=0; if(i==1) v.Roomy67(); v.SendMessage("LateUpdate"); var at=cam.transform.position; var to=cam.transform.forward; Shot(cam,"first"+i,at,at+to); Debug.Log($"GHOST yaw {v.yaw} eye {at}"); yield return null; }
        v.view=was;
    }
    // What stands around the first step of a newcomer. Run by hand.
    [UnityTest,Explicit,Timeout(300000)] public IEnumerator Ghosts()
    {
        yield return new WaitForSeconds(4); var at=new Vector3(-408.66f,1.2f,40.23f); Stand(at); yield return null; yield return null; var heart=host.player.transform.position+Vector3.up*1.48f; Debug.Log("GHOST feet "+host.player.transform.position+" house "+House.Around(at));
        for(int i=0;i<16;i++) { var way=Quaternion.Euler(19,i*22.5f,0)*Vector3.back; string line=$"GHOST {i*22.5f}: "; foreach(var h in Physics.RaycastAll(heart,way,5.8f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).OrderBy(h=>h.distance)) line+=$"{h.distance:0.0} {h.collider.name}/{h.collider.transform.parent?.name}  "; var eye=heart+way*5.8f; foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if(r.enabled && r.bounds.size.magnitude<60 && r.bounds.SqrDistance(eye)<.5f) line+=$"| {r.name}/{r.transform.parent?.name} "; Debug.Log(line); }
    }
    // Every model of the map: how many stand there, how big and how coarse. Run by hand.
    [UnityTest,Explicit,Timeout(300000)] public IEnumerator Coarse()
    {
        yield return new WaitForSeconds(3); var rows=Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Where(r=>r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh).GroupBy(r=>r.GetComponent<MeshFilter>().sharedMesh).Select(g=>{ var m=g.Key; long t=0; for(int i=0;i<m.subMeshCount;i++) t+=m.GetIndexCount(i)/3; var r=g.OrderByDescending(x=>x.bounds.size.magnitude).First(); var s=r.bounds.size; float area=2*(s.x*s.y+s.y*s.z+s.x*s.z); return $"{t/Mathf.Max(.01f,area):0.0}\t{t}\t{g.Count()}\t{s.x:0.0}x{s.y:0.0}x{s.z:0.0}\t{m.name}\t{string.Join(",",r.sharedMaterials.Where(x=>x).Select(x=>x.name).Take(5))}\t{r.transform.position:0}\t{r.transform.parent?.name}"; });
        File.WriteAllLines("D:/CONCLUSION/Checks/coarse67.txt",rows.ToArray());
    }
}
#endif
