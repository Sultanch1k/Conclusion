#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// The first hour: the five rooms, the five rulers, the strip that a relative reaps.
public class Start59Tests : Wire48Base
{
    [OneTimeSetUp] public void Before()=>HamletServer.Market56Wanted=true;
    [OneTimeTearDown] public void After()=>HamletServer.Market56Wanted=null;
    static readonly Side[] sides={Side.Host,Side.Crown,Side.Free,Side.Tsar,Side.Khan};
    void Stand(Vector3 at) { var c=host.Hero.Body; c.enabled=false; c.transform.position=at; c.enabled=true; Physics.SyncTransforms(); }

    // Nobody sits in the air or stands in a bench, and there is a way to him from the gate.
    [UnityTest,Timeout(300000)] public IEnumerator TheRulersStandOnTheirFloor()
    {
        yield return new WaitForSeconds(2); int bad=0;
        foreach(var s in sides)
        {
            var n=host.folk.First(x=>x && x.home==HamletServer.Ruler(s)); var spot=n.audience48; Assert.NotNull(spot,s+" has no place to receive at"); var at=spot.transform.position; Stand(host.land.Rest(at)+new Vector3(6,1,0)); yield return new WaitForSeconds(1);
            bool floor=Physics.Raycast(at+Vector3.up*1.2f,Vector3.down,out var hit,3,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore); float gap=floor?at.y-hit.point.y:99;
            var inside=Physics.OverlapCapsule(at+Vector3.up*.5f,at+Vector3.up*1.5f,.18f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Where(c=>!c.GetComponentInParent<Neighbour>() && !c.GetComponentInParent<CharacterController>()).Select(c=>c.name).ToArray();
            Debug.Log($"START59 {s} {n.called} at {at} act {spot.act} gap {gap:F2} over {(floor?hit.collider.name:"nothing")} inside [{string.Join(",",inside)}]"); if(Mathf.Abs(gap)>.25f || inside.Length>0) bad++;
        }
        Assert.AreEqual(0,bad);
    }

    void Purse(int n) { int was=host.Bag[Item.Coin]; if(n>was) host.Bag.Add(Item.Coin,n-was); else if(n<was) host.Bag.Take(Item.Coin,was-n); }
    // Block 67: a stranger pays more for a horse, so with the coins of a home price the newcomer is led home and not to the station at hand.
    [UnityTest,Timeout(300000)] public IEnumerator TheFirstHorseIsBoughtWhereTheCoinsAreEnough()
    {
        yield return new WaitForSeconds(2); var mine=host.MySide; var s=host.Hero.Stable; s.runs=1; s.own=1; var far=host.Firms.places.First(p=>p.station && p.side!=mine); Stand(host.NeighbourNamed(far.keeper).transform.position+Vector3.right*1.5f);
        int home=host.OwnNeed(mine), dear=host.OwnNeedAt(far.side); Assert.Greater(dear,home); Assert.AreEqual(home,host.OwnNeedAt(mine)); Purse(home+1); yield return null; Assert.AreEqual(mine,host.FirstHorseAt().side);
        Purse(dear+1); Assert.AreEqual(far.side,host.FirstHorseAt().side); Debug.Log($"START67 home {home} abroad {dear}");
    }
    [UnityTest,Timeout(300000)] public IEnumerator ARelativeReapsTheStrip()
    {
        yield return new WaitForSeconds(2); var s=host.sites.First(x=>x && HamletServer.IsShared(x.Lot)); Stand(s.access.position+Vector3.up*.05f); yield return new WaitForSeconds(1.2f); int lot=host.Abode;
        Assert.False(host.FieldsOf(lot).Contains(s)); host.Bag.Add(Item.Seeds,10); host.Interact(HamletServer.Owner,s.transform); yield return Until(()=>s.Plot.Stage==Phase.Growing,25); Debug.Log($"START59 lot {lot} abode {host.Abode} strips {host.Registry.D.strips.Length}"); Assert.True(host.FieldsOf(lot).Contains(s),"the strip is theirs too");
        typeof(Plot).GetProperty("RipeAt").SetValue(s.Plot,host.Seconds); yield return Until(()=>s.Plot.Stage==Phase.Ready,5); var r=host.family.First(x=>x.Lot==lot && x.gameObject.activeSelf); int n=System.Array.IndexOf(host.FieldsOf(lot),s);
        // He is brought near: the long way on foot is not what is asked here.
        if(r.Agent.enabled) r.Agent.Warp(s.access.position+new Vector3(2,0,2)); yield return null; Assert.True(host.Command(HamletServer.Owner,r,"Reap"+n),r.Problem); yield return Until(()=>s.Plot.Stage==Phase.Empty,60); Assert.False(host.Registry.D.strips.Any(x=>x.id==s.name),"free for the next family");
    }

    [UnityTest,Explicit,Timeout(300000)] public IEnumerator Corner()
    {
        yield return new WaitForSeconds(3); int k=System.Array.IndexOf(HorseRoads.names,"Криничне"); var goal=new Vector3(609,3.5f,-361); var far=new Wayfinder(host.land.half); far.Aim(goal); var way=new List<Vector3>(); var path=new UnityEngine.AI.NavMeshPath();
        foreach(var v in new[]{new Vector3(724.93f,.26f,-395.24f),new Vector3(721.7f,.22f,-394.4f)})
        {
            bool ok=false; for(int i=0;i<4000 && !ok;i++) { ok=far.Reach(v,host.land,way,out _); if(i%60==59) yield return null; }
            bool s=UnityEngine.AI.NavMesh.SamplePosition(v,out var a,4,UnityEngine.AI.NavMesh.AllAreas); float sum=0; var mid=way[^1]; for(int i=1;i<way.Count;i++) { sum+=Vector3.Distance(way[i-1],way[i]); if(sum>40) { mid=way[i]; break; } }
            UnityEngine.AI.NavMesh.SamplePosition(mid,out var b,5,UnityEngine.AI.NavMesh.AllAreas); UnityEngine.AI.NavMesh.CalculatePath(a.position,b.position,UnityEngine.AI.NavMesh.AllAreas,path); Debug.Log($"START59 at {v} nav {s} {a.position} mid {mid} nav {b.position} {path.status} corners {string.Join(" ",path.corners.Select(x=>x.ToString("F1")))} | road {string.Join(" ",way.Take(5).Select(x=>x.ToString("F1")))}");
        }
        for(float x=712;x<=736;x+=2) { string row=""; for(float z=-404;z<=-386;z+=1) { bool g=Physics.Raycast(new Vector3(x,6,z),Vector3.down,out var h,12,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore); bool free=!Physics.CheckCapsule(h.point+Vector3.up*.6f,h.point+Vector3.up*1.6f,.34f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore); bool nav=UnityEngine.AI.NavMesh.SamplePosition(h.point,out _,.4f,UnityEngine.AI.NavMesh.AllAreas); row+=$" {h.point.y:F1}{(h.collider?h.collider.name[0]:'?')}{(free?"":"X")}{(nav?"n":"-")}"; } Debug.Log($"START59 x {x}: {row}"); }
        foreach(var c in Physics.OverlapSphere(new Vector3(723,1,-395),5,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) Debug.Log($"START59 near {c.name} of {c.transform.root.name}/{c.transform.parent?.name} {c.bounds.center} {c.bounds.size}");
    }

    [UnityTest,Explicit,Timeout(600000)] public IEnumerator Pictures()
    {
        yield return new WaitForSeconds(2); Directory.CreateDirectory("D:/CONCLUSION/Checks/Look59"); var cam=new GameObject("eye").AddComponent<Camera>(); cam.depth=50; cam.fieldOfView=68; cam.nearClipPlane=.05f;
        void Shoot(string name) { var rt=new RenderTexture(1280,720,24); cam.targetTexture=rt; cam.Render(); RenderTexture.active=rt; var t=new Texture2D(1280,720,TextureFormat.RGB24,false); t.ReadPixels(new Rect(0,0,1280,720),0,0); t.Apply(); File.WriteAllBytes("D:/CONCLUSION/Checks/Look59/"+name+".png",t.EncodeToPNG()); cam.targetTexture=null; RenderTexture.active=null; }
        foreach(var s in sides)
        {
            int lot=-1; for(int i=Lands.Flat;i<Lands.Flat+200;i+=8) if(host.land.At(i)!=null && host.SideOf(i)==s) { lot=i; break; }
            if(lot<0) { Debug.Log("START59 no flat in "+s); continue; }
            host.Chamber(lot); host.Furnish56(lot); var c=Lands.CellOf(lot); Stand(c+new Vector3(0,.1f,-1.2f)); yield return new WaitForSeconds(2); cam.transform.position=c+new Vector3(1.9f,2.05f,-2.1f); cam.transform.LookAt(c+new Vector3(-.7f,.75f,.9f)); yield return null; Shoot("room_"+s);
        }
        foreach(var s in sides)
        {
            var n=host.folk.First(x=>x && x.home==HamletServer.Ruler(s)); var at=n.audience48.transform; Stand(at.position+at.forward*2.2f+Vector3.up*.1f); yield return new WaitForSeconds(4); foreach(var r in host.player.GetComponentsInChildren<Renderer>()) r.forceRenderingOff=true; for(float e=Time.time+25;n.At!=n.audience48 && Time.time<e;) yield return null; Debug.Log($"START59 {s} seated {n.At==n.audience48} at {n.transform.position} goal {n.Goal}"); cam.transform.position=at.position+at.forward*3.6f+at.right*2.1f+Vector3.up*1.7f; cam.transform.LookAt(at.position+Vector3.up*1); yield return null; Shoot("ruler_"+s);
        }
    }
}
#endif
