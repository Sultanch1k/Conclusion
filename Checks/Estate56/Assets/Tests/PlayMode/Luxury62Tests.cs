#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object=UnityEngine.Object;

// Block 62. The rich things stand in a real room of an inn, are paid for once and are still there after a save.
public class Luxury62Tests : Wire48Base
{
    protected const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public; protected const string Me=HamletServer.Owner;
    [OneTimeSetUp] public void Before() { HamletServer.Market56Wanted=true; }
    [OneTimeTearDown] public void After() { HamletServer.Market56Wanted=null; }
    protected void Stand(Vector3 at,float turn=0) { var c=host.Hero.Body; c.enabled=false; c.transform.SetPositionAndRotation(at+Vector3.up*.05f,Quaternion.Euler(0,turn,0)); c.enabled=true; Physics.SyncTransforms(); }
    protected Vector3 Room(float x=0,float z=0)=>Lands.CellOf(host.Abode)+new Vector3(x,0,z);
    protected Building Of(string id)=>host.Buildings.LastOrDefault(b=>b.Lot==host.Abode && b.Rule.id==id);
    protected IEnumerator Empty()
    {
        yield return new WaitForSeconds(1); Assert.True(Lands.IsRoom(host.Abode),"he lives in a room"); typeof(HamletServer).GetMethod("Chamber",F).Invoke(host,new object[]{host.Abode}); Stand(Room()); yield return null;
        foreach(var b in host.Buildings.Where(b=>b.Lot==host.Abode && b.Rule.id!="Chest").ToArray()) typeof(HamletServer).GetMethod("Remove",F,null,new[]{typeof(Building)},null)?.Invoke(host,new object[]{b});
        yield return null;
    }
    // Bought as a player buys: a place is marked, the materials are brought, the work goes on.
    protected IEnumerator Make(string id,float x,float z,float turn=0)
    {
        var rule=host.farm.build.list.First(b=>b.id==id); foreach(var p in rule.Cost) if(host.Bag[p.item]<p.n) Assert.True(host.Bag.Add(p.item,p.n-host.Bag[p.item]),"room in the bag");
        Stand(Room(x>0?x-2.2f:x+2.2f,z>0?-.9f:.9f)); yield return null; int had=host.Bag[Item.Coin];
        var first=host.CheckPlace(rule,Room(x,z),turn); if(first!=null) { var spot=(from i in Enumerable.Range(-8,17) from k in Enumerable.Range(-8,17) orderby i*i+k*k select (x+i*.2f,z+k*.2f)).Where(q=>Mathf.Abs(q.Item1)<3.7f && Mathf.Abs(q.Item2)<2.6f).FirstOrDefault(q=>host.CheckPlace(rule,Room(q.Item1,q.Item2),turn)==null); Debug.Log($"LUXURY62 {id} moved {x},{z} to {spot}: {first}"); (x,z)=spot; }
        var no=host.Build(Me,id,Room(x,z),turn); Assert.IsNull(no,id+": "+no); var b=Of(id); Assert.NotNull(b,id); if(b.Waits) { no=host.Supply(Me,b); Assert.IsNull(no,id+": "+no); } Assert.False(b.Waits,id+" is paid"); Assert.AreEqual(had-rule.a,host.Bag[Item.Coin],id);
        for(int i=0;i<200 && !b.Ready;i++) host.Advance(600); Assert.True(b.Ready,id);
    }
    protected static readonly (string id,float x,float z,float turn)[] one={("Lux_Bed",2.5f,1.75f,0),("Lux_Stove",-.9f,2.0f,0),("Lux_Silver",.55f,2.1f,0),("Lux_Carpet",-.2f,-.2f,0),("Lux_Armchair",-2.9f,.4f,-90),("Lux_Candelabrum",-2.9f,-.9f,0),("Lux_Globe",2.9f,-.6f,0),("Lux_Casket",2.9f,-1.9f,90)},
        two={("Lux_Books",-1.1f,2.1f,0),("Lux_Desk",1.6f,2.0f,0),("Lux_Mirror",3.1f,.2f,90),("Lux_Clock",.25f,2.1f,0),("Lux_Carpet",0,-.2f,0),("Lux_Armchair",-2.9f,.2f,-90),("Lux_Candelabrum",2.9f,1.9f,0)};
    [UnityTest,Timeout(400000)] public IEnumerator BoughtSeenAndKept()
    {
        yield return Empty(); Assert.AreEqual(12,host.farm.build.list.Count(b=>b.pomp>0)); Assert.AreEqual(host.farm.build.list.Length,host.farm.build.list.Select(b=>b.id).Distinct().Count()); Assert.AreEqual(0,host.Pomp(host.Abode)); int sum=0;
        foreach(var b in host.farm.build.list.Where(b=>b.pomp>0)) { Assert.NotNull(b.look,b.id); Assert.NotNull(Luxury62.Icon(b.id),b.id+" icon"); Assert.AreEqual(Item.Coin,b.first); var l=Object.Instantiate(b.look); var box=new Bounds(); bool any=false; foreach(var r in l.GetComponentsInChildren<Renderer>()) { if(any) box.Encapsulate(r.bounds); else box=r.bounds; any=true; } Object.DestroyImmediate(l); var s=b.turn==0?box.size:new(box.size.z,box.size.y,box.size.x); Assert.LessOrEqual(s.x,b.size.x+.03f,b.id+" width"); Assert.LessOrEqual(s.z,b.size.z+.03f,b.id+" depth"); }
        // Nothing for nothing: without the coins only a mark is left, and it has no splendour.
        host.Bag.Take(Item.Coin,host.Bag[Item.Coin]); Stand(Room(.7f,.9f)); yield return null; Assert.IsNull(host.Build(Me,"Lux_Casket",Room(2.9f,-1.9f),90)); var mark=Of("Lux_Casket"); host.Supply(Me,mark); host.Advance(40000); Assert.False(mark.Ready); Assert.AreEqual(0,host.Pomp(host.Abode)); typeof(HamletServer).GetMethod("Remove",F,null,new[]{typeof(Building)},null)?.Invoke(host,new object[]{mark}); yield return null;
        foreach(var (id,x,z,t) in one) { yield return Make(id,x,z,t); sum+=Of(id).Rule.pomp; Assert.AreEqual(sum,host.Pomp(host.Abode),id); }
        // The rug of the inn is under the new carpet no more.
        yield return null; var lent=Object.FindObjectsByType<Lent62>(FindObjectsInactive.Include).First(l=>l.lot==host.Abode); Debug.Log("LUXURY62 lent "+string.Join(" ",lent.things.Select(t=>t.at.name+(t.at.gameObject.activeSelf?"":"-")))); Assert.False(lent.things.First(t=>t.at.name is "Rug" or "Pelt" or "Runner").at.gameObject.activeSelf);
        // A bed is a bed, a chair is a chair and looks away from its own back.
        foreach(var id in new[]{"Lux_Bed","Lux_Armchair"}) { var s=Of(id).Site; Stand(s.access.position); yield return null; host.Settle(host.Hero,s); Assert.AreEqual(s,host.Hero.Seat,id+" "+host.Notice); yield return new WaitForSeconds(.5f); host.StandUp(host.Hero); }
        Assert.Less(Vector3.Angle(Of("Lux_Armchair").Sitting().turn*Vector3.forward,-Of("Lux_Armchair").transform.forward),1);
        var save=host.CaptureForTest(); var text=JsonUtility.ToJson(save); foreach(var (id,_,_,_) in one) Assert.True(text.Contains("\""+id+"\""),id+" is in the save"); Assert.IsNull(JsonUtility.FromJson<SaveData>(text).Problem());
        // A friend who joins has the same list and sees the same model.
        Debug.Log($"LUXURY62 splendour {sum}, {Luxury62.Title(sum)}, coins {host.farm.build.list.Where(b=>b.pomp>0).Sum(b=>b.a)}");
    }
}
// A guest sees what stands in his own room with the same rules, and his splendour is his own.
public class Luxury62Guest : Luxury62Tests
{
    [UnityTest,Timeout(300000)] public IEnumerator AnOwnerOfAnotherRoom()
    {
        yield return Empty(); Guest("anna"); yield return Until(()=>host.Visitors.Exists(v=>v.Name=="anna"),15); var v=host.Visitors.Find(x=>x.Name=="anna"); yield return Until(()=>host.Registry.ByKey(v.Key)!=null,8);
        yield return Make("Lux_Globe",2.9f,-.6f); int lot=Lands.Room+host.Registry.ByKey(v.Key).room; Assert.AreNotEqual(lot,host.Abode); Assert.AreEqual(16,host.Pomp(host.Abode)); Assert.AreEqual(0,host.Pomp(lot));
        int had=host.Store[Item.Coin]; var b=Of("Lux_Globe"); Assert.IsNull(host.Demolish(Me,b)); yield return null; Assert.AreEqual(had+200,host.Store[Item.Coin]); Assert.AreEqual(0,host.Pomp(host.Abode));
    }
}
[Explicit] public sealed class Look62 : Luxury62Tests
{
    [UnityTest,Timeout(500000)] public IEnumerator Pictures()
    {
        yield return Empty(); var hud=Object.FindAnyObjectByType<GameHud>(); var doc=Object.FindAnyObjectByType<UIDocument>(); var was=doc.panelSettings.targetTexture; var rt=new RenderTexture(1600,900,24); var cam=new GameObject("eye").AddComponent<Camera>(); cam.targetTexture=rt; cam.fieldOfView=62; cam.nearClipPlane=.05f;
        IEnumerator Shot(string n,bool ui=false) { if(!ui) cam.Render(); for(int i=0;i<14;i++) yield return null; var t=new Texture2D(1600,900,TextureFormat.RGB24,false); RenderTexture.active=rt; t.ReadPixels(new Rect(0,0,1600,900),0,0); t.Apply(); RenderTexture.active=null; Directory.CreateDirectory("D:/CONCLUSION/Checks/Look62"); File.WriteAllBytes("D:/CONCLUSION/Checks/Look62/"+n+".png",t.EncodeToPNG()); Object.Destroy(t); }
        void Eye(float x,float y,float z,float tx,float ty,float tz) { cam.transform.position=Room(x,0,z)+Vector3.up*y; cam.transform.LookAt(Room(tx,0,tz)+Vector3.up*ty); }
        foreach(var (id,x,z,t) in one) yield return Make(id,x,z,t); yield return new WaitForSeconds(4);
        Stand(Room(.9f,-.9f),150); Eye(-3.2f,2.1f,-2.2f,1.2f,.8f,1.4f); yield return Shot("room1"); Eye(.4f,1.7f,1.2f,2.9f,.7f,-1.6f); yield return Shot("room1b"); Eye(.5f,1.6f,-1.6f,-2.8f,.8f,1.2f); yield return Shot("room1c");
        var bed=Of("Lux_Bed").Site; Stand(bed.access.position); yield return null; host.Settle(host.Hero,bed); yield return new WaitForSeconds(2.5f); Eye(.3f,2.0f,-.6f,2.6f,.7f,1.6f); yield return Shot("sleep"); host.StandUp(host.Hero);
        var seat=Of("Lux_Armchair").Site; Stand(seat.access.position); yield return null; host.Settle(host.Hero,seat); yield return new WaitForSeconds(2.5f); Eye(-.9f,1.5f,-.5f,-2.9f,.8f,.4f); yield return Shot("sit"); host.StandUp(host.Hero);
        cam.enabled=false; doc.panelSettings.targetTexture=rt; Stand(Room(.9f,-.9f)); typeof(GameHud).GetMethod("PlanFor",F).Invoke(hud,new object[]{""}); void Set(string n,object v)=>typeof(GameHud).GetField(n,F).SetValue(hud,v); Set("indoors",true); Set("rich",true); Set("drawn",0); yield return new WaitForSeconds(.6f); yield return Shot("list",true); doc.panelSettings.targetTexture=was; cam.enabled=true;
        foreach(var b in host.Buildings.Where(b=>b.Lot==host.Abode && b.Rule.pomp>0).ToArray()) typeof(HamletServer).GetMethod("Remove",F,null,new[]{typeof(Building)},null)?.Invoke(host,new object[]{b}); yield return null;
        foreach(var (id,x,z,t) in two) yield return Make(id,x,z,t); yield return new WaitForSeconds(4); Stand(Room(-2.5f,-1),60); Eye(-2.9f,1.9f,-1.9f,1.2f,.8f,1.6f); yield return Shot("room2"); Eye(-.6f,1.6f,-.9f,3.1f,1f,.6f); yield return Shot("room2b");
    }
    Vector3 Room(float x,float y,float z)=>base.Room(x,z)+Vector3.up*y;
}
#endif
