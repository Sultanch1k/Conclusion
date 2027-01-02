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

// Block 69: the mace at the fair and the horse that only the developers may wake.
public class Legend69Tests : Wire48Base
{
    [OneTimeSetUp] public void Before()=>HamletServer.Market56Wanted=true;
    [OneTimeTearDown] public void After()=>HamletServer.Market56Wanted=null;
    const string To="D:/CONCLUSION/Checks/Look69/";
    static void Shot(Camera cam,string name,Vector3 from,Vector3 at,int w=960,int h=540) { cam.transform.position=from; cam.transform.LookAt(at); var rt=new RenderTexture(w,h,24){antiAliasing=4}; cam.targetTexture=rt; cam.Render(); RenderTexture.active=rt; var t=new Texture2D(w,h,TextureFormat.RGB24,false); t.ReadPixels(new Rect(0,0,w,h),0,0); t.Apply(); File.WriteAllBytes(To+name+".png",t.EncodeToPNG()); cam.targetTexture=null; RenderTexture.active=null; Object.Destroy(rt); }
    void Stand(Vector3 at) { var c=host.Hero.Body; c.enabled=false; c.transform.position=host.land.Rest(at)+Vector3.up*.05f; c.enabled=true; Physics.SyncTransforms(); }

    [UnityTest,Explicit,Timeout(600000)] public IEnumerator Scout()
    {
        Directory.CreateDirectory(To); yield return new WaitForSeconds(2); var mid=host.trader.transform.position; Stand(host.trader.access.position); yield return new WaitForSeconds(1); Debug.Log($"SCOUT69 trader {mid:0.0} access {host.trader.access.position:0.0} tailor {host.TailorOf(Side.Host).transform.position:0.0}");
        foreach(var f in Object.FindObjectsByType<Fairground>(FindObjectsInactive.Include,FindObjectsSortMode.None)) { Debug.Log($"SCOUT69 fair {f.transform.position:0.0} "+string.Join(" ",f.things.Where(t=>t).Select(t=>$"{t.name}{t.transform.position:0}"))); foreach(var t in f.things) if(t) t.SetActive(true); }
        Physics.SyncTransforms(); var found=new List<(float far,Vector3 at,float free)>();
        for(float x=-75;x<=75;x+=1.5f) for(float z=-75;z<=75;z+=1.5f)
        {
            var p=host.land.Rest(mid+new Vector3(x,0,z)); float free=0;
            foreach(float r in new[]{1f,2,3,4,5,6,7,8,9,10}) { bool ok=true; for(int i=0;i<16 && ok;i++) { var q=host.land.Rest(p+Quaternion.Euler(0,i*22.5f,0)*Vector3.forward*r); ok=Mathf.Abs(q.y-p.y)<.09f*r+.05f && NavMesh.SamplePosition(q,out var h,.45f,NavMesh.AllAreas) && !Physics.CheckCapsule(q+Vector3.up*.6f,q+Vector3.up*2,.45f); } if(!ok) break; free=r; }
            if(free>=3) found.Add((new Vector2(x,z).magnitude,p,free));
        }
        foreach(var g in new[]{3f,4,5,6,7,8,9,10}) Debug.Log($"SCOUT69 free {g}: "+string.Join("  ",found.Where(f=>f.free==g).OrderBy(f=>f.far).Take(14).Select(f=>$"({f.at.x:0.0},{f.at.y:0.0},{f.at.z:0.0})~{f.far:0}")));
        var cam=new GameObject("eye").AddComponent<Camera>(); cam.enabled=false; cam.fieldOfView=50; cam.farClipPlane=600; cam.transform.up=Vector3.forward; Shot(cam,"map",mid+Vector3.up*120+Vector3.back*.1f,mid,1400,1400);
    }
    const System.Reflection.BindingFlags F=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
    FirmsData Land=>(FirmsData)typeof(HamletServer).GetField("firmLand",F).GetValue(host);
    // A steady hand: waits for the golden part and clicks there. Aside is how far from the middle, in halves of the part.
    IEnumerator Click(float aside=0) { var m=host.Hero.Mace; int had=m.taps; for(float end=Time.time+12;m==host.Hero.Mace && m.taps==had && Time.time<end;) { if(m.Age>0 && m.Way>m.last && Mathf.Abs(m.Place-Mathf.Clamp01(m.Middle(m.Way)+aside*m.Half))<.03f) host.Tap(HamletServer.Owner); else yield return null; } }

    [UnityTest,Timeout(300000)] public IEnumerator TheMaceGoesUpStepByStep()
    {
        yield return new WaitForSeconds(2); var s=host.Hero.Stable; Assert.NotNull(host.Mace); Assert.False(host.MaceAct(HamletServer.MaceTake),"from afar"); Assert.True(NavMesh.SamplePosition(host.Mace.Before,out var foot,.5f,NavMesh.AllAreas)); var path=new NavMeshPath(); Assert.True(NavMesh.CalculatePath(host.trader.access.position,foot.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete);
        Stand(host.Mace.Before+Vector3.right*.5f); yield return null; yield return null; Assert.AreSame(host.Mace.transform,host.Nearby(),"hand on "+host.Nearby()?.name); int coins=host.Bag[Item.Coin]; Assert.True(host.MaceAct(HamletServer.MaceTake)); var m=host.Hero.Mace; Assert.NotNull(m);
        yield return Click(); Assert.AreEqual(1,m.step); yield return Click(3); Assert.AreEqual(0,m.step,"a miss lets the weight down"); for(int i=0;i<4;i++) yield return Click(); Assert.AreEqual(4,m.step); yield return Click(4); Assert.AreEqual(2,m.step,"out of balance"); for(int i=0;i<3;i++) yield return Click(); Assert.AreEqual(MaceRun.Blow,m.step);
        yield return Click(-5); Assert.AreEqual(0,m.step); Assert.Less(m.score,MaceRun.Rings); Assert.AreEqual(1,s.blows); Assert.False(Attire63.Has(s.attire.owned,Attire63.BeltStrong)); yield return new WaitForSeconds(1.8f); Assert.AreSame(m,host.Hero.Mace,"he may try again at once");
        for(int i=0;i<6;i++) yield return Click(); Assert.GreaterOrEqual(m.score,MaceRun.Rings); Assert.AreEqual(m.score,s.mace); Assert.True(Attire63.Has(s.attire.worn,Attire63.BeltStrong)); Assert.AreEqual(1,host.MaceBoard.Length); Assert.AreEqual(coins,host.Bag[Item.Coin],"no coins for it");
        var copy=s.Copy().Sound(host.Horses); Assert.AreEqual(s.mace,copy.mace); Assert.AreEqual(s.attire.worn,copy.attire.worn); Stand(host.Mace.Before+Vector3.right*3); yield return null; yield return null; Assert.IsNull(host.Hero.Mace,"whoever walks away lets it go"); Assert.False(Attire63.things[Attire63.BeltStrong].SoldIn(Side.Host));
    }
    [UnityTest,Timeout(300000)] public IEnumerator ACallIsAnsweredOnlyByConsent()
    {
        yield return new WaitForSeconds(2); Guest("anna",side:Side.Host); yield return Until(()=>host.Visitors.Exists(v=>v.Name=="anna"),15); var v=host.Visitors.Find(x=>x.Name=="anna"); var a=v.Fighter; Stand(host.Mace.Before); v.Body.enabled=false; v.transform.position=host.Mace.Before+Vector3.right*1.6f; v.Body.enabled=true; Physics.SyncTransforms(); yield return null;
        bool Anna(int op,int n=0) { var said=host.ServeMace(a,op,n,out bool ok); Debug.Log("AT69 anna "+op+" "+ok+" "+said); return ok; }
        Assert.False(Anna(HamletServer.MaceAgree),"nobody called"); Assert.True(host.MaceAct(HamletServer.MaceDare,v.Slot)); Assert.AreNotEqual("",a.Stable.dare); Assert.False(host.MaceAct(HamletServer.MaceDare,v.Slot),"no nagging"); Assert.True(Anna(HamletServer.MaceAgree)); Assert.AreEqual("",a.Stable.dare); Assert.False(Anna(HamletServer.MaceAgree),"twice");
        Assert.True(host.MaceAct(HamletServer.MaceTake)); Assert.False(Anna(HamletServer.MaceTake),"one mace in the world"); for(int i=0;i<6;i++) yield return Click(); int mine=host.Hero.Mace.score; Assert.True(host.MaceAct(HamletServer.MaceDrop)); Assert.True(Anna(HamletServer.MaceTake)); var m=a.Mace; yield return new WaitForSeconds(.6f);
        Assert.False(Anna(HamletServer.MaceHit,50*1001+500),"a click from another time"); for(int i=0;i<5;i++) { Assert.True(Anna(HamletServer.MaceHit,m.Way*1001+Mathf.RoundToInt(m.Middle(m.Way)*1000))); yield return null; } Assert.AreEqual(MaceRun.Blow,m.step); Assert.True(Anna(HamletServer.MaceHit,m.Way*1001+100)); Assert.Less(m.score,mine); Assert.AreEqual(2,host.MaceBoard.Length);
        var told=(FirmsData)typeof(HamletServer).GetMethod("FirmsFor",F).Invoke(host,new object[]{a.Key}); Assert.True(told.maces.All(x=>x.who==""),"no keys for the guests"); Assert.IsTrue(string.IsNullOrEmpty(told.wonder.record?.firstRider));
    }
    // Neither a save nor a request opens the wonder in a build for players.
    [UnityTest,Timeout(300000)] public IEnumerator ThePlayersBuildKeepsTheWonderShut()
    {
        yield return new WaitForSeconds(2); if(LegendWorld.Released) Assert.Ignore("a build of the developers"); var land=JsonUtility.FromJson<FirmsData>(JsonUtility.ToJson(Land)); land.wonder=new WonderData{id="forged",here=true,first="x",riders=3,record=new LegendWorld.Record{firstRider=HamletServer.Owner,champion=HamletServer.Owner,tournament=5,qualified=new[]{HamletServer.Owner}}};
        typeof(HamletServer).GetMethod("RestoreFirms",F).Invoke(host,new object[]{land}); yield return null; yield return null; Assert.False(host.Wonder.here); Assert.IsNull(host.WonderYard); Stand(new Vector3(HamletServer.yardSpot.x,0,HamletServer.yardSpot.y)); host.Bag.Add(Item.Horse,1); Assert.False(host.WonderAct(HamletServer.WonderRide)); Assert.False(host.Hero.Stable.Tries);
        Assert.False(host.Horses.lines.Any(l=>l.id==HorseRules.Bucephalus.id)); Assert.AreEqual(8,HamletServer.relics.Length); Assert.AreEqual(8,host.Horses.lines.Max(l=>l.tier)); var thief=new StableData{horses=new[]{new HorseData{line=HorseRules.Bucephalus.id,name="Буцефал"}}}.Sound(host.Horses); Assert.AreEqual(0,thief.horses.Length,"nobody keeps him in a stall");
        Assert.NotNull(JsonUtility.FromJson<FirmsData>("{}").wonder);
    }
    // Only with the two symbols of the developers' server.
    [UnityTest,Explicit,Timeout(300000)] public IEnumerator TheShadowAndTheLight()
    {
        if(!LegendWorld.Released) Assert.Ignore("needs the symbols of the event server"); yield return Until(()=>host.Wonder.here,8); Assert.True(host.Wonder.here); string id=host.Wonder.id; Land.wonder.at-=HamletServer.scene69*host.gameSecondsPerSecond; yield return null; yield return null; Assert.NotNull(host.WonderYard); var mid=host.WonderYard.transform.position; Stand(mid+Vector3.forward*2); yield return null; yield return null; Assert.AreSame(host.WonderYard.transform,host.Nearby());
        host.Bag.Take(Item.Horse,host.Bag[Item.Horse]); Assert.False(host.WonderAct(0),"without a horse of his own"); host.Bag.Add(Item.Horse,1); host.Hero.Stable.gifted=false; var l=new HorseData{line="Village",name="Сивко",brand=1}; host.Hero.Stable.horses=new[]{l}; Assert.True(host.WonderAct(0)); Assert.True(host.Equip(HamletServer.Owner,Item.Horse)); yield return null; yield return null; Assert.True(host.Hero.Rides);
        void Turn(float off) { host.player.transform.rotation=Quaternion.Euler(0,host.SunHeading+off,0); } Turn(0); yield return null; yield return null; Assert.False(host.Hero.Stable.sun,"light without the shadow before it"); Turn(180); yield return null; yield return null; Assert.False(host.Hero.Stable.sun); Turn(90); yield return null; Turn(5); yield return null; yield return null; Assert.True(host.Hero.Stable.sun); Assert.AreEqual(1,host.Wonder.riders); Assert.AreNotEqual("",host.Wonder.first);
        Stand(mid+Vector3.forward*12); yield return null; yield return null; Assert.False(host.Hero.Stable.Tries,"he never leaves the yard"); Assert.AreEqual("",host.Wonder.rider); var land=JsonUtility.FromJson<FirmsData>(JsonUtility.ToJson(Land)); typeof(HamletServer).GetMethod("RestoreFirms",F).Invoke(host,new object[]{land}); Assert.AreEqual(id,host.Wonder.id); Assert.AreEqual(1,host.Wonder.riders); yield return new WaitForSeconds(2); Assert.AreEqual(1,Object.FindObjectsByType<WonderPost>(FindObjectsSortMode.None).Length);
    }
    [UnityTest,Explicit,Timeout(600000)] public IEnumerator Pictures()
    {
        Directory.CreateDirectory(To); yield return new WaitForSeconds(3); var cam=new GameObject("eye").AddComponent<Camera>(); cam.enabled=false; cam.fieldOfView=45; cam.farClipPlane=500; var at=host.Mace.transform; Stand(host.Mace.Before+at.right*5); yield return new WaitForSeconds(1); Shot(cam,"m_stand",at.position+at.forward*3.4f+at.right*2+Vector3.up*1.9f,at.position+Vector3.up*.7f);
        host.player.GetComponent<VillagerPose>().animator.cullingMode=AnimatorCullingMode.AlwaysAnimate; foreach(var r in host.player.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.updateWhenOffscreen=true;
        Stand(host.Mace.Before); host.MaceAct(HamletServer.MaceTake); var m=host.Hero.Mace; var eye=at.position+at.forward*1f+at.right*4.2f+Vector3.up*1.7f; for(int i=0;i<6;i++) { m.step=i; m.since=Time.time; yield return new WaitForSeconds(.8f); m.moved=Time.time; { var a=host.player.GetComponent<VillagerPose>().animator; Debug.Log($"LOOK69 {i} hand {a.GetBoneTransform(HumanBodyBones.RightHand).position:0.00} mace {Object.FindAnyObjectByType<Hold69>().transform.position:0.00} hips {a.GetBoneTransform(HumanBodyBones.Hips).position:0.00} way {m.Age:0.0} bodies {string.Join(",",host.player.GetComponentsInChildren<SkinnedMeshRenderer>().Select(r=>r.name+":"+r.rootBone?.root.name+":"+r.bones.Contains(a.GetBoneTransform(HumanBodyBones.RightHand))).Take(4))}"); } Shot(cam,"m_"+i,eye,at.position+at.forward*.8f+Vector3.up*1.1f); }
        m.score=97; m.struck=Time.time; m.step=0; m.since=Time.time+1.7f; yield return new WaitForSeconds(.2f); Shot(cam,"m_hit",eye,at.position+at.forward*.8f+Vector3.up*1.1f); host.MaceAct(HamletServer.MaceDrop); int all=0; foreach(int i in new[]{0,Attire63.BeltStrong,Attire63.Bracers,Attire63.Boots}) all=Attire63.With(all,i); host.Attire.owned=all; host.Attire.worn=all; yield return new WaitForSeconds(1); var me=host.player.transform; Shot(cam,"belt",me.position+me.forward*-0f+Quaternion.Euler(0,me.eulerAngles.y+20,0)*Vector3.forward*2.4f+Vector3.up*1.5f,me.position+Vector3.up*1.05f); host.Attire.worn=0;
        // The yard as the guests of an event server see it. Nothing here passes the rules: the record is only drawn.
        var w=Land.wonder; w.here=true; w.date="02.01.2027"; w.at=host.Seconds; var seen=new Vector3(HamletServer.yardSpot.x,0,HamletServer.yardSpot.y); Stand(seen+Vector3.forward*11); double began=host.Seconds; foreach(int t in new[]{6,15,21,26,32}) { w.at=host.Seconds-t*host.gameSecondsPerSecond; yield return null; yield return null; yield return null; var mid=host.WonderYard.transform.position; Shot(cam,"y_"+t,mid+new Vector3(-5.5f,4.2f,12.5f),mid+Vector3.up*.8f); }
        w.at=host.Seconds-60*host.gameSecondsPerSecond; yield return new WaitForSeconds(2); { var mid=host.WonderYard.transform.position; Shot(cam,"y_side",mid+new Vector3(4.2f,1.7f,1.2f),mid+Vector3.up*1.1f); Shot(cam,"y_front",mid+new Vector3(-1.9f,1.9f,4.6f),mid+Vector3.up*1.2f); Shot(cam,"y_stone",mid+new Vector3(5.8f,1.9f,11.2f),mid+new Vector3(3.6f,1,7.6f)); }
        var s=host.Hero.Stable; s.trial=new HorseData{line=HorseRules.Bucephalus.id,name="Буцефал"}; s.trialLeft=100; s.trialAt=host.WonderYard.transform.position; w.rider="x"; host.Bag.Add(Item.Horse,1); Stand(host.WonderYard.transform.position); host.Equip(HamletServer.Owner,Item.Horse); host.player.transform.rotation=Quaternion.Euler(0,host.SunHeading+180,0); for(int i=0;i<4;i++) { yield return new WaitForSeconds(i==0?.3f:.45f); s.trialLeft=100; var p=host.player.transform; Shot(cam,"r_"+i,p.position+p.right*5+p.forward*1.2f+Vector3.up*1.9f,p.position+Vector3.up*1.3f); } Debug.Log($"LOOK69 sun {host.SunHeading:0} light {Object.FindAnyObjectByType<DayLight>().sun.transform.eulerAngles.y:0}");
    }
}
#endif
