#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

public class Station58Tests : Wire48Base
{
    [OneTimeSetUp] public void Before() { HamletServer.Market56Wanted=true; }
    [OneTimeTearDown] public void After() { HamletServer.Market56Wanted=null; }
    void Stand(Vector3 at) { var c=host.Hero.Body; c.enabled=false; c.transform.position=at+Vector3.up*.05f; c.enabled=true; Physics.SyncTransforms(); }
    // Every country has a station, somebody always stands behind its counter, and the mark leads to him.
    [UnityTest,Timeout(300000)] public IEnumerator SomebodyServesAtEveryStationByDayAndByNight()
    {
        yield return new WaitForSeconds(1); var bad=new List<string>(); int n=0;
        // The places of the new map hold in every kind of world.
        foreach(var site in host.GetComponent<Ferry48>().sites)
        {
            if(host.Firms.places.FirstOrDefault(p=>p.id==site.id) is {} f && Vector2.Distance(f.at,site.at)>.1f) bad.Add($"{f.id} lies at {f.at} and not at {site.at}");
            if(host.Wilds.places.FirstOrDefault(p=>p.id==site.id) is {} l && Vector2.Distance(l.at,site.at)>.1f) bad.Add($"{l.id} lies at {l.at} and not at {site.at}");
        }
        foreach(var p in host.Firms.places.Where(p=>p.station))
        {
            n++; var man=host.NeighbourNamed(p.keeper); if(!man) { bad.Add(p.id+" has nobody"); continue; }
            if(!man.post58) { bad.Add(p.id+" has no counter"); continue; }
            var at=man.post58.transform.position; if(!man.post58.transform.parent.GetComponentInChildren<MeshRenderer>()) bad.Add(p.id+" has no building");
            for(int h=0;h<24;h++) { var s=man.Planned(h*3600.0+900); if(s!=man.post58 || s.act!=Doing.Stand) bad.Add($"{p.id} at {(h+8)%24}h is at {(s?s.name:"nothing")}"); }
            if(Vector3.Distance(man.transform.position,at)>1.2f) bad.Add($"{p.id} stands {Vector3.Distance(man.transform.position,at):0.0} m from his counter");
            // Before the counter, as a guest.
            var front=man.post58.transform.TransformPoint(0,0,1.75f); if(!NavMesh.SamplePosition(front,out var g,.5f,1)) { bad.Add(p.id+" nobody can come to the counter"); continue; }
            var path=new NavMeshPath(); if(!NavMesh.SamplePosition(host.SpotOf(p),out var door,2,1) || !NavMesh.CalculatePath(door.position,g.position,1,path) || path.status!=NavMeshPathStatus.PathComplete) bad.Add($"{p.id} no way in: {path.status} from {door.position:0.00} to {g.position:0.00} ends {(path.corners.Length>0?path.corners[^1]:default):0.00}");
            var s0=host.Hero.Stable; s0.lesson=2; s0.letter=0; s0.course=-1; Stand(door.position); yield return new WaitForSeconds(.4f);
            if(host.RiderSpot(out var name) is not {} mark || Vector3.Distance(mark,man.transform.position)>.3f) bad.Add($"{p.id} the mark is off: {name}");
            Stand(g.position); host.player.transform.rotation=Quaternion.LookRotation(Vector3.Scale(man.transform.position-g.position,new Vector3(1,0,1))); yield return new WaitForSeconds(1.4f);
            if(host.Nearby()!=man.transform) bad.Add($"{p.id} the hand finds {(host.Nearby()?host.Nearby().name:"nothing")} at {Vector3.Distance(g.position,man.transform.position):0.0} m");
            if(s0.lesson!=3) bad.Add($"{p.id} the lesson stays at {s0.lesson}");
            Debug.Log($"STATION58 {p.id} {p.keeper} seen {man.Seen}");
        }
        Assert.AreEqual(5,n); Assert.IsEmpty(bad,string.Join("\n",bad));
    }
    [UnityTest,Explicit,Timeout(300000)] public IEnumerator Pictures()
    {
        yield return new WaitForSeconds(2); var dir="D:/CONCLUSION/Checks/Look58/"; Directory.CreateDirectory(dir);
        var eye=new GameObject("eye").AddComponent<Camera>(); eye.fieldOfView=50; eye.farClipPlane=900; var rt=new RenderTexture(1280,720,24); eye.targetTexture=rt;
        foreach(var p in host.Firms.places.Where(p=>p.station))
        {
            var man=host.NeighbourNamed(p.keeper); var home=man.post58.transform.parent; Stand(home.TransformPoint(-2,0,-9)); yield return new WaitForSeconds(3);
            foreach(var (tag,from,to) in new[]{("front",new Vector3(-7,4.2f,-14),new Vector3(0,1.6f,0)),("in",new Vector3(-2.2f,1.75f,-4.6f),new Vector3(-3.3f,1.2f,1)),("side",new Vector3(15,7,-9),new Vector3(0,1,0))})
            {
                eye.transform.position=home.TransformPoint(from); eye.transform.LookAt(home.TransformPoint(to)); eye.Render(); RenderTexture.active=rt; var t=new Texture2D(1280,720,TextureFormat.RGB24,false); t.ReadPixels(new Rect(0,0,1280,720),0,0); File.WriteAllBytes(dir+p.side+"_"+tag+".jpg",t.EncodeToJPG(88)); Object.Destroy(t);
            }
        }
    }
}
#endif
