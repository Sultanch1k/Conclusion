#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Whom a rider meets between the lands.
public class Travel59Tests : Wire48Base
{
    [OneTimeSetUp] public void Before()=>HamletServer.Market56Wanted=true;
    [OneTimeTearDown] public void After()=>HamletServer.Market56Wanted=null;

    void Stand(Vector3 at) { var c=host.Hero.Body; c.enabled=false; c.transform.position=host.land.Rest(at)+Vector3.up*.05f; c.enabled=true; Physics.SyncTransforms(); }
    IEnumerator Ready() { yield return new WaitForSeconds(1); yield return Until(()=>host.Parties59>0,20); host.Hero.Stable.metDay=-1; }

    [UnityTest,Timeout(300000)] public IEnumerator TheRoadIsNotEmpty()
    {
        yield return Ready(); int seen=0; var kinds=new HashSet<Meet59>(); for(int i=0;i<host.Parties59;i++) if(host.PartyAt(i,out _)) { seen++; kinds.Add(HamletServer.KindOf(i)); }
        Debug.Log($"TRAVEL59 parties {host.Parties59}, seen {seen}, kinds {kinds.Count}"); Assert.GreaterOrEqual(seen,host.Parties59*.75f); Assert.AreEqual(5,kinds.Count);
        foreach(var k in kinds.OrderBy(k=>k))
        {
            int p=Enumerable.Range(0,host.Parties59).First(i=>HamletServer.KindOf(i)==k && host.PartyAt(i,out _)); host.PartyAt(p,out var at); Stand(at+new Vector3(2.5f,0,0)); yield return null; yield return null;
            host.Bag.Add(Item.Coin,40); host.Bag.Add(Item.Wood,2); host.Hero.waylay=100; host.Hero.Stable.letter=k==Meet59.Patrol?1:0; int coins=host.Bag[Item.Coin]; var near=host.Nearby(); Assert.NotNull(near,k.ToString()); Assert.NotNull(near.GetComponent<Traveller>(),k+" "+near.name);
            bool ok=host.Stabling(HamletServer.Owner,HorseAct.Meet,-1,p); Debug.Log($"TRAVEL59 {k} {ok} {host.Notice} coins {coins}->{host.Bag[Item.Coin]}"); Assert.AreEqual(k!=Meet59.Drovers,ok); if(k==Meet59.Patrol) Assert.AreEqual(0,host.Hero.waylay); host.Hero.Stable.letter=0;
            if(k==Meet59.Drovers) { Assert.True(host.StrayAt(p,out var ox)); Assert.False(host.Stabling(HamletServer.Owner,HorseAct.Meet,-1,p+100),"too far"); Stand(ox); yield return null; Assert.True(host.Stabling(HamletServer.Owner,HorseAct.Meet,-1,p+100)); Assert.AreEqual(coins+HamletServer.StrayPay,host.Bag[Item.Coin]); }
            coins=host.Bag[Item.Coin]; Assert.False(host.Stabling(HamletServer.Owner,HorseAct.Meet,-1,k==Meet59.Drovers?p+100:p),"once a day"); Assert.AreEqual(coins,host.Bag[Item.Coin]);
        }
    }

    [UnityTest,Explicit,Timeout(600000)] public IEnumerator Pictures()
    {
        yield return Ready(); Directory.CreateDirectory("D:/CONCLUSION/Checks/Look59"); var cam=new GameObject("eye").AddComponent<Camera>(); cam.depth=50; cam.fieldOfView=42; cam.farClipPlane=600;
        foreach(var k in new[]{Meet59.Chumaks,Meet59.Pedlar,Meet59.Patrol,Meet59.Drovers,Meet59.Wright})
        {
            int p=Enumerable.Range(0,host.Parties59).First(i=>HamletServer.KindOf(i)==k && host.PartyAt(i,out var q) && host.land.LotAt(q)<0); host.PartyAt(p,out var at); Stand(at+new Vector3(14,0,14)); yield return new WaitForSeconds(3); host.PartyAt(p,out var a); yield return new WaitForSeconds(1); host.PartyAt(p,out var b); var way=(b-a); way.y=0; way=way.sqrMagnitude>.01f?way.normalized:Vector3.forward; var side=Vector3.Cross(Vector3.up,way);
            var aim=b-way*4+Vector3.up*1; cam.transform.position=aim+way*9-side*10+Vector3.up*3.2f; var low=host.land.Height(cam.transform.position)+1.2f; if(cam.transform.position.y<low) cam.transform.position=new(cam.transform.position.x,low,cam.transform.position.z); cam.transform.LookAt(aim); yield return null; yield return null;
            var rt=new RenderTexture(1280,720,24); cam.targetTexture=rt; cam.Render(); RenderTexture.active=rt; var t=new Texture2D(1280,720,TextureFormat.RGB24,false); t.ReadPixels(new Rect(0,0,1280,720),0,0); t.Apply(); File.WriteAllBytes("D:/CONCLUSION/Checks/Look59/road_"+k+".png",t.EncodeToPNG()); cam.targetTexture=null; RenderTexture.active=null;
        }
    }
}
#endif
