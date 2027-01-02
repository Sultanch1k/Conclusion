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
using UnityEngine.UIElements;

// The craft of the dyer: a person without a house, a horse or another player paints his first sign, and nobody is paid twice.
public class Dye61PlayTests : Wire48Base
{
    [OneTimeSetUp] public void Before()=>HamletServer.Market56Wanted=true;
    [OneTimeTearDown] public void After()=>HamletServer.Market56Wanted=null;
    void Stand(Vector3 at) { var c=host.Hero.Body; c.enabled=false; c.transform.position=host.land.Rest(at)+Vector3.up*.05f; c.enabled=true; Physics.SyncTransforms(); }

    static void Put(Visitor v,Vector3 at) { v.Body.enabled=false; v.transform.position=at+Vector3.up*.05f; v.Body.enabled=true; Physics.SyncTransforms(); }
    static int Mix(int kind) { var r=DyeBook61.Recipe(kind); return r[0]|r[1]<<3|r[2]<<6; }
    FirmsData Land=>(FirmsData)typeof(HamletServer).GetField("firmLand",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(host);
    DyeData D=>host.Hero.Stable.dyes;
    bool Do(Fighter f,int op,int n,out string said) { said=host.ServeDye(f,op,n,out bool ok); Debug.Log($"DYE61T {f.Name} op {op} {n} {ok}: {said}"); return ok; }
    bool Do(Fighter f,int op,int n=0)=>Do(f,op,n,out _);
    static void Master(Fighter f) { var d=f.Stable.dyes; d.home=4; d.step=4; d.mark=7; d.starts=2; d.pots=Enumerable.Range(0,DyeBook61.Kinds).Select(k=>new DyePot{kind=k,left=3,no=k+1,grade=2}).ToArray(); }
    static int Portions(Fighter f)=>f.Stable.dyes.pots.Sum(p=>p.left);

    // Every table stands free, can be walked up to from its shelf, and the sign beside it is drawn.
    [UnityTest,Timeout(300000)] public IEnumerator EveryTableCanBeReached()
    {
        yield return new WaitForSeconds(2); Assert.AreEqual(5,host.Tables61.Count());
        foreach(var t in host.Tables61)
        {
            var path=new NavMeshPath(); Assert.True(NavMesh.SamplePosition(host.Before60(t.side),out var a,2,NavMesh.AllAreas),t.side.ToString()); Assert.True(NavMesh.SamplePosition(host.BeforeTable(t.side),out var b,1,NavMesh.AllAreas),t.side.ToString()); Assert.True(NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete,t.side.ToString());
            Stand(host.BeforeTable(t.side)); yield return null; yield return null; Assert.AreSame(t.transform,host.Nearby(),t.side+" hand on "+host.Nearby()?.name); Stand(host.Before60(t.side)); yield return null; yield return null; Assert.AreNotSame(t.transform,host.Nearby(),t.side+" the shelf is not hidden by the table");
            Assert.NotNull(host.NeighbourNamed(HamletServer.Client61(t.side)),HamletServer.Client61(t.side));
        }
    }
    // No house, no horse, no coins and nobody else: from the order to the painted sign. Then a restart.
    [UnityTest,Timeout(300000)] public IEnumerator TheFirstSign()
    {
        yield return new WaitForSeconds(2); var f=host.Hero; int had=f.Bag[Item.Coin]; Stand(host.Before60(Side.Khan)+Vector3.forward*40); Assert.False(Do(f,HamletServer.DyeBegin)); Stand(host.BeforeTable(Side.Khan)); yield return null;
        Assert.False(Do(f,HamletServer.DyeBrew,Mix(2)),"nothing before the order"); Assert.True(Do(f,HamletServer.DyeBegin)); Assert.False(Do(f,HamletServer.DyeBegin)); Assert.True(Do(f,HamletServer.DyeLook,2)); Assert.False(Do(f,HamletServer.DyeLook,2));
        int kit=D.kit.Sum(); Assert.False(Do(f,HamletServer.DyeBrew,2|2<<3|2<<6,out var why)); StringAssert.Contains("дощ",why); Assert.AreEqual(kit,D.kit.Sum(),"a mistake costs nothing"); Assert.False(Do(f,HamletServer.DyeBrew,-1)); Assert.False(Do(f,HamletServer.DyeBrew,1<<9|Mix(2)));
        Assert.True(Do(f,HamletServer.DyeBrew,Mix(2))); Assert.False(Do(f,HamletServer.DyeBrew,Mix(1)),"one kettle"); Assert.False(Do(f,HamletServer.DyePour,3),"too early"); Assert.AreEqual(kit-3,D.kit.Sum());
        // A restart in the middle of the boiling.
        var back=JsonUtility.FromJson<StableData>(JsonUtility.ToJson(f.Stable)).Sound(host.Horses); Assert.AreEqual(2,back.dyes.brew); Assert.AreEqual(1,back.dyes.step); CollectionAssert.AreEqual(D.kit,back.dyes.kit);
        yield return new WaitForSecondsRealtime(8.2f); Assert.True(Do(f,HamletServer.DyePour,3)); Assert.False(Do(f,HamletServer.DyePour,3),"once"); Assert.AreEqual(3,D.pots.Single().left); Assert.AreEqual(2,D.step); Assert.False(Do(f,HamletServer.DyePaint,2),"first a mark"); Assert.False(Do(f,HamletServer.DyeMark,46)); Assert.True(Do(f,HamletServer.DyeMark,20));
        Assert.False(Do(f,HamletServer.DyePaint,0)); Assert.True(Do(f,HamletServer.DyePaint,2)); Assert.AreEqual(had+HamletServer.First61,f.Bag[Item.Coin]); Assert.True(Do(f,HamletServer.DyePaint,2)); Assert.AreEqual(had+HamletServer.First61,f.Bag[Item.Coin],"paid once"); Assert.AreEqual(2,D.shade); Assert.AreEqual(4,D.step);
        back=JsonUtility.FromJson<StableData>(JsonUtility.ToJson(f.Stable)).Sound(host.Horses); Assert.AreEqual(2,back.dyes.shade); Assert.AreEqual(20,back.dyes.mark); Assert.AreEqual(1,back.dyes.pots.Single().left); Assert.AreEqual(0,Land.dyeSigns.Length,"nobody else's world is changed");
        Assert.True(JsonUtility.FromJson<StableData>("{}").Sound(host.Horses).dyes.step==0,"an old save");
    }
    // One reserves coins, the other works: coins are never made, never lost and never paid twice.
    [UnityTest,Timeout(300000)] public IEnumerator OrdersArePaidOnce()
    {
        Guest("anna",side:Side.Host); yield return Until(()=>host.Visitors.Exists(v=>v.Name=="anna"),15); var v=host.Visitors.Find(x=>x.Name=="anna"); var a=v.Fighter; var me=host.Hero; Master(me); a.Bag.Add(Item.Coin,8000);
        var book=host.Registry; var yard=book.All.First(x=>x.deed==Deed56.Yard && x.side==Side.Host && !host.Taken(x.lot) && ((IEstateWorld)host).House(x)); Put(v,host.BeforeTable(Side.Host)); Stand(host.BeforeTable(Side.Host)); yield return null;
        int ask=HamletServer.Ask61(1,true,true,1,100); Assert.False(Do(a,HamletServer.DyeAsk,ask,out var w)); StringAssert.Contains("двору",w);
        Put(v,host.land.Rest(new Vector3(yard.gate.x,0,yard.gate.y))); var h=book.ByKey(v.Key); host.Calm56(v.Key); var got=host.ServeEstate(a,EstateAct.Buy,yard.id,book.Price(yard),0,"",910001); Assert.True(got.ok,got.text); Assert.NotNull(book.YardOf(h)); yield return Until(()=>a.Stable.dyes.yard==yard.lot,6); Assert.AreEqual(yard.lot,a.Stable.dyes.yard); Put(v,host.BeforeTable(Side.Host)); yield return null;
        int Dues()=>Land.dues.Sum(x=>x.coins); int All()=>a.Bag[Item.Coin]+me.Bag[Item.Coin]+Land.dyeOrders.Sum(o=>o.price)+Dues(); int all=All();
        Assert.False(Do(a,HamletServer.DyeAsk,HamletServer.Ask61(1,false,false,1,2001))); Assert.False(Do(a,HamletServer.DyeAsk,HamletServer.Ask61(-1,true,false,1,10)),"first a colour"); Assert.True(Do(a,HamletServer.DyeAsk,ask)); Assert.False(Do(a,HamletServer.DyeAsk,ask),"one at a time"); Assert.AreEqual(all,All());
        int id=Land.dyeOrders.Single().id; Assert.False(Do(a,HamletServer.DyeTake,id),"not his own"); Assert.False(Do(me,HamletServer.DyeHand,id)); Assert.True(Do(me,HamletServer.DyeTake,id)); Assert.False(Do(me,HamletServer.DyeTake,id)); Assert.False(Do(a,HamletServer.DyeDrop,id),"the work is going on");
        var pots=me.Stable.dyes.pots; me.Stable.dyes.pots=pots.Where(p=>p.kind!=DyeBook61.Gold).ToArray(); int held=Portions(me); Assert.False(Do(me,HamletServer.DyeHand,id)); Assert.AreEqual(held,Portions(me),"nothing is spent on an unfinished work"); me.Stable.dyes.pots=pots; held=Portions(me);
        Assert.True(Do(me,HamletServer.DyeHand,id)); Assert.False(Do(me,HamletServer.DyeHand,id),"once"); Assert.AreEqual(all-5,All()); Assert.AreEqual(held-3,Portions(me)); var s=host.SignAt(yard.lot); Assert.AreEqual(1,s.s); Assert.AreEqual(7,s.m); Assert.GreaterOrEqual(s.c,0); Assert.Greater(s.g,host.Hour61);
        // Cancelled, out of time, and a yard that is no longer his.
        all=All(); Assert.True(Do(a,HamletServer.DyeAsk,ask)); Assert.True(Do(a,HamletServer.DyeDrop,Land.dyeOrders[0].id)); Assert.AreEqual(0,Land.dyeOrders.Length); Assert.AreEqual(all,All());
        Assert.True(Do(a,HamletServer.DyeAsk,ask)); Assert.True(Do(me,HamletServer.DyeTake,Land.dyeOrders[0].id)); Land.dyeOrders[0].due=host.Seconds-1; yield return Until(()=>Land.dyeOrders[0].taker=="",6); Assert.AreEqual("",Land.dyeOrders[0].taker); Land.dyeOrders[0].until=host.Seconds-1; yield return Until(()=>Land.dyeOrders.Length==0,6); Assert.AreEqual(all,All());
        Assert.True(Do(a,HamletServer.DyeAsk,ask)); Assert.True(Do(me,HamletServer.DyeTake,Land.dyeOrders[0].id)); held=Portions(me); var tenure=book.YardOf(h); for(int i=0;i<60*24 && book.YardOf(h)!=null;i++) book.Tick(book.D.day/24); Assert.Null(book.YardOf(h)); Assert.False(Land.dyeOrders.Length>0 && Do(me,HamletServer.DyeHand,Land.dyeOrders[0].id)); yield return Until(()=>Land.dyeOrders.Length==0,6); Assert.AreEqual(0,Land.dyeOrders.Length); Assert.AreEqual(all,All()); Assert.AreEqual(held,Portions(me));
    }
    // The purse of the cities: the first two always, then as much as those who really play have brought, and a part for each.
    [UnityTest,Timeout(300000)] public IEnumerator ThePurseHasABottom()
    {
        Guest("anna",side:Side.Khan); yield return Until(()=>host.Visitors.Exists(v=>v.Name=="anna"),15); var v=host.Visitors.Find(x=>x.Name=="anna"); var a=v.Fighter; var me=host.Hero; Stand(host.BeforeTable(Side.Khan)); Put(v,host.BeforeTable(Side.Khan)); yield return null; Master(me); Master(a); me.Stable.dyes.starts=0;
        // An empty purse does not close the door to a beginner.
        int Coins()=>a.Bag[Item.Coin]+me.Bag[Item.Coin]; var purse=Land.dyePurse; purse.spent=99999; int had=me.Bag[Item.Coin]; Assert.True(Do(me,HamletServer.DyeCity,0)); Assert.True(Do(me,HamletServer.DyeCity,0)); Assert.AreEqual(had+20,me.Bag[Item.Coin]); Assert.False(Do(me,HamletServer.DyeCity,0,out var w)); StringAssert.Contains("коня",w);
        // Somebody who only came in adds nothing.
        Assert.AreEqual(0,purse.active.Length); foreach(var f in new[]{me,a}) f.Stable.cases.done=new[]{new CaseEnd{no=12}}; yield return Until(()=>purse.active.Length==2,6); Assert.AreEqual(2,purse.active.Length); Assert.False(Do(me,HamletServer.DyeCity,0),"empty is empty");
        // The quick one does not get the part of the slow one.
        purse.spent=2*HamletServer.PerHead61-HamletServer.Reserve61-10; Master(me); Assert.True(Do(me,HamletServer.DyeCity,0)); Assert.False(Do(me,HamletServer.DyeCity,0,out w)); StringAssert.Contains("порожня",w); Assert.True(Do(a,HamletServer.DyeCity,0)); int all=Coins();
        purse.spent=0; Master(me); Assert.True(Do(me,HamletServer.DyeCity,0)); Assert.True(Do(me,HamletServer.DyeCity,0)); Assert.False(Do(me,HamletServer.DyeCity,0,out w)); StringAssert.Contains("Завтра",w); Assert.AreEqual(all+20,Coins());
        // A guest hears neither the purse nor the keys.
        var sent=JsonUtility.FromJson<FirmsData>(JsonUtility.ToJson(Land)); typeof(HamletServer).GetMethod("HideDyes",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).Invoke(null,new object[]{sent,"x"}); Assert.AreEqual(0,sent.dyePurse.active.Length);
    }
    // The questions of SIM58 to the real rules: what one person can draw by going round the capitals, by a restart, by a new name, and at most in a day.
    [UnityTest,Timeout(300000)] public IEnumerator WhatTheCitiesCanLose()
    {
        Guest("anna",side:Side.Khan); yield return Until(()=>host.Visitors.Exists(v=>v.Name=="anna"),15); var v=host.Visitors.Find(x=>x.Name=="anna"); var me=host.Hero; var all=new[]{Side.Khan,Side.Host,Side.Crown,Side.Free,Side.Tsar};
        // The start: sold in one capital, asked for again in the other four and after the record has been read anew.
        Master(me); D.starts=0; Stand(host.BeforeTable(Side.Khan)); yield return null; int had=me.Bag[Item.Coin]; Assert.True(Do(me,HamletServer.DyeCity,0)); Assert.True(Do(me,HamletServer.DyeCity,0)); int start=me.Bag[Item.Coin]-had;
        foreach(var s in all) { Stand(host.BeforeTable(s)); yield return null; Assert.False(Do(me,HamletServer.DyeBegin),"one lesson"); for(int k=0;k<3;k++) Assert.False(Do(me,HamletServer.DyeCity,k),s.ToString()); }
        var back=JsonUtility.FromJson<StableData>(JsonUtility.ToJson(me.Stable)).Sound(host.Horses).dyes; Assert.AreEqual(2,back.starts); Assert.AreEqual(4,back.step);
        // The day: the quota goes with the person round the whole map, and with the record.
        me.Stable.cases.done=new[]{new CaseEnd{no=12}}; yield return Until(()=>Land.dyePurse.active.Length==1,6); int got=0, sold=0;
        for(int turn=0;turn<2;turn++) foreach(var s in all) { Stand(host.BeforeTable(s)); yield return null; for(int k=0;k<3;k++) { int c=me.Bag[Item.Coin]; if(Do(me,HamletServer.DyeCity,k)) { got+=me.Bag[Item.Coin]-c; sold++; } } }
        Assert.AreEqual(HamletServer.Quota61,sold); Assert.LessOrEqual(got,42); back=JsonUtility.FromJson<StableData>(JsonUtility.ToJson(me.Stable)).Sound(host.Horses).dyes; Assert.AreEqual(3,back.served); Assert.AreEqual(host.Day61,back.day); var purse=JsonUtility.FromJson<FirmsData>(JsonUtility.ToJson(Land)).dyePurse; Assert.AreEqual(got,purse.spent);
        // A new name: the lesson and two sales, and then nothing without a case or a horse.
        var n=v.Fighter; Put(v,host.BeforeTable(Side.Khan)); yield return null; Master(n); n.Stable.dyes.starts=0; int c0=n.Bag[Item.Coin]; for(int i=0;i<2;i++) Assert.True(Do(n,HamletServer.DyeCity,0)); Assert.False(Do(n,HamletServer.DyeCity,0)); Debug.Log($"ALT61 start sales {start} and {n.Bag[Item.Coin]-c0}, with the lesson {n.Bag[Item.Coin]-c0+HamletServer.First61}; one day at most seen {got}, ceiling {HamletServer.Quota61*HamletServer.Reserve61}, purse for one {HamletServer.PerHead61}");
        // A dye has no way from hand to hand: whoever takes an order paints with what he has brewed himself.
        n.Stable.dyes.pots=new DyePot[0]; for(int k=0;k<3;k++) Assert.False(Do(n,HamletServer.DyeCity,k));
    }
    // The only crossing with the cases: one more line to read, and no thing for it.
    [UnityTest,Timeout(300000)] public IEnumerator TheHiddenLine()
    {
        yield return new WaitForSeconds(2); var f=host.Hero; int no=CaseBook60.First(Side.Khan); Stand(host.Before60(Side.Khan)); yield return null; Assert.False(Do(f,HamletServer.DyeShow,1),"nothing to show"); Assert.True(host.CaseAct(HamletServer.CaseBegin,no)); var c=f.Stable.cases; c.heard=7; c.step=2;
        f.Bag.Take(Item.Coin,f.Bag[Item.Coin]); Assert.False(Do(f,HamletServer.DyeShow,1)); f.Bag.Add(Item.Coin,HamletServer.Show61); Assert.False(Do(f,HamletServer.DyeShow,0),"no developer"); Assert.True(Do(f,HamletServer.DyeShow,1)); Assert.AreEqual(0,f.Bag[Item.Coin]); Assert.AreEqual(1,c.hints); Assert.True(c.shown); Assert.False(Do(f,HamletServer.DyeShow,1));
        Assert.True(host.CaseAct(HamletServer.CaseLeave)); Assert.False(f.Stable.cases.shown); Assert.True(host.CaseAct(HamletServer.CaseBegin,no)); c=f.Stable.cases; c.heard=7; c.step=2; Master(f); Assert.True(Do(f,HamletServer.DyeShow,0)); Assert.AreEqual(2,f.Stable.dyes.Of(DyeBook61.Clear).left);
    }

    [UnityTest,Explicit,Timeout(120000)] public IEnumerator Flags()
    {
        yield return new WaitForSeconds(2); foreach(var s in new[]{Side.Khan,Side.Host,Side.Crown,Side.Tsar,Side.Free}) { var at=host.TableOf(s).transform.position; foreach(var f in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Where(f=>f.sharedMesh && f.TryGetComponent<MeshRenderer>(out var mr) && mr.enabled && mr.sharedMaterials.Any(m=>m && (m.name.StartsWith("Banner") || m.name.Contains("Crimson"))) && Vector3.Distance(mr.bounds.center,at)<45)) { string way=""; for(var p=f.transform;p;p=p.parent) way=p.name+"/"+way; Debug.Log($"FLAG61 {s} {Vector3.Distance(f.transform.position,at):0} {f.sharedMesh.name} {way} {string.Join(",",f.GetComponent<MeshRenderer>().sharedMaterials.Select(m=>m?m.name:"-"))}"); } }
    }
    [UnityTest,Explicit,Timeout(600000)] public IEnumerator Pictures()
    {
        const string to="D:/CONCLUSION/Checks/Look61/"; Directory.CreateDirectory(to); var eyes=host.player.GetComponentInChildren<PlayerView>(true) ?? Object.FindAnyObjectByType<PlayerView>(FindObjectsInactive.Include); eyes.enabled=true; var hud=Object.FindAnyObjectByType<GameHud>(FindObjectsInactive.Include); yield return new WaitForSeconds(3);
        var doc=Object.FindAnyObjectByType<UIDocument>(); var ui=new RenderTexture(1600,900,24); doc.panelSettings.targetTexture=ui; IEnumerator Snap(string n) { yield return new WaitForSeconds(.5f); RenderTexture.active=ui; GL.Clear(true,true,new Color(.45f,.55f,.4f)); RenderTexture.active=null; for(int j=0;j<3;j++) yield return null; var image=new Texture2D(1600,900,TextureFormat.RGB24,false); RenderTexture.active=ui; image.ReadPixels(new Rect(0,0,1600,900),0,0); image.Apply(); RenderTexture.active=null; File.WriteAllBytes(to+n+".png",image.EncodeToPNG()); }
        var cam=new GameObject("eye").AddComponent<Camera>(); cam.depth=50; cam.fieldOfView=45; cam.farClipPlane=500; cam.enabled=false;
        void Take(string n,Vector3 aim,Vector3 off) { cam.transform.position=aim+off; var low=host.land.Height(cam.transform.position)+.8f; if(cam.transform.position.y<low) cam.transform.position=new(cam.transform.position.x,low,cam.transform.position.z); cam.transform.LookAt(aim); var rt=new RenderTexture(1280,720,24); cam.targetTexture=rt; cam.Render(); RenderTexture.active=rt; var t=new Texture2D(1280,720,TextureFormat.RGB24,false); t.ReadPixels(new Rect(0,0,1280,720),0,0); t.Apply(); File.WriteAllBytes(to+n+".png",t.EncodeToPNG()); cam.targetTexture=null; }
        void Table(string n,Side s) { var t=host.TableOf(s).transform; Take(n,t.position+Vector3.up*1.1f,t.forward*4.8f+t.right*1.6f+Vector3.up*1.1f); }
        foreach(var s in new[]{Side.Host,Side.Crown,Side.Free,Side.Tsar,Side.Khan}) { Stand(host.BeforeTable(s)+host.TableOf(s).transform.forward*2); yield return new WaitForSeconds(1.2f); Table("table_"+s,s); }
        var f=host.Hero; Stand(host.BeforeTable(Side.Khan)); yield return null; hud.Toggle(GameHud.Panel.Quests); yield return Snap("list"); hud.OpenDyes(); yield return Snap("jars"); D.seen=255; yield return Snap("looked"); Assert.True(Do(f,HamletServer.DyeBrew,Mix(2))); yield return Snap("kettle"); yield return new WaitForSecondsRealtime(8.2f); Assert.True(Do(f,HamletServer.DyePour,3)); yield return Snap("mark"); Assert.True(Do(f,HamletServer.DyeMark,20)); yield return Snap("paint"); Assert.True(Do(f,HamletServer.DyePaint,2)); yield return new WaitForSeconds(1); Table("sign1",Side.Khan);
        Master(f); foreach(int k in new[]{DyeBook61.Ink,DyeBook61.Gold}) Assert.True(Do(f,HamletServer.DyePaint,k)); yield return new WaitForSeconds(1); Table("sign2",Side.Khan); var was=D.gold; D.gold=host.Hour61+30; yield return new WaitForSeconds(1); Table("sign3",Side.Khan); D.gold=was;
        typeof(HamletServer).GetField("tick61",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(host,1e9f);
        Land.dyeOrders=new[]{new DyeOrder{id=1,lot=3,shade=0,crest=true,gold=true,price=120,until=host.Seconds+2*72*86400,who="x",name="Оленка"},new DyeOrder{id=2,lot=5,shade=2,price=40,until=host.Seconds+1*72*86400,who="y",name="Мартин",taker="z",takerName="Ганна"}}; D.yard=7; typeof(GameHud).GetField("askGold",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(hud,true);
        var tab=typeof(GameHud).GetField("dyeTab",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic); hud.OpenDyes(); tab.SetValue(hud,1); D.made++; yield return Snap("orders"); tab.SetValue(hud,2); D.made++; yield return Snap("shelf"); D.step=1; D.kit=new[]{2,3,2,3,3,1,2,2}; D.seen=255; tab.SetValue(hud,0); foreach(int j in new[]{2,2,3}) ((List<int>)typeof(GameHud).GetField("dyeJars",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(hud)).Add(j); D.made++; yield return Snap("right"); D.step=4; hud.Toggle(GameHud.Panel.Map); yield return null; hud.Toggle(GameHud.Panel.Map); yield return null;
        // A yard with its sign by the gate, in each land.
        foreach(var s in new[]{Side.Host,Side.Khan}) { var yards=host.Registry.All.Where(x=>x.deed==Deed56.Yard && x.side==s).Take(2).ToArray(); int i=0; foreach(var y in yards) { Land.dyeSigns=Land.dyeSigns.Append(new DyeSign{l=y.lot,s=(i+(int)s)%3,c=i%4,g=i==0?host.Hour61+150:-1,m=5,q=2,a="Майстер"}).ToArray(); Assert.True(host.SignPlace(y.lot,out var at,out float turn)); Stand(at+Quaternion.Euler(0,turn,0)*Vector3.back*5); eyes.yaw=turn; eyes.pitch=8; yield return new WaitForSeconds(1.5f); var q=Quaternion.Euler(0,turn,0); if(i==0) yield return Snap("tag_"+s); Take($"yard_{s}{i++}",at+Vector3.up*1.2f,q*new Vector3(3,1.6f,-7)); } }
        doc.panelSettings.targetTexture=null;
    }

    [UnityTest,Explicit,Timeout(600000)] public IEnumerator Scout()
    {
        yield return new WaitForSeconds(2); var hits=new Collider[32]; var meshes=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(m=>m.bounds.size.x<40 && m.bounds.size.z<40).Select(m=>m.bounds).ToArray();
        foreach(var s in new[]{Side.Host,Side.Crown,Side.Free,Side.Tsar,Side.Khan})
        {
            var shelf=host.StandOf(s).transform.position; var gate=host.Before60(s); string best=null; float least=1e9f; var desks=host.Desks56.Select(d=>d.transform.position).ToArray();
            for(float x=-26;x<=26;x+=.75f) for(float z=-26;z<=26;z+=.75f)
            {
                var at=host.land.Rest(gate+new Vector3(x,0,z)); float away=new Vector2(x,z).magnitude; if(away<4.5f || Vector3.Distance(at,shelf)<5 || desks.Any(d=>Vector3.Distance(d,at)<5)) continue;
                float slope=0; for(int a=0;a<8;a++) { var c=at+Quaternion.Euler(0,a*45,0)*Vector3.forward*1.7f; slope=Mathf.Max(slope,Mathf.Abs(host.land.Rest(c).y-at.y)); } if(slope>.2f) continue;
                int n=Physics.OverlapSphereNonAlloc(at+Vector3.up*1.5f,1.3f,hits,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore); if(Enumerable.Range(0,n).Any(i=>!(hits[i] is CharacterController) && !(hits[i] is TerrainCollider))) continue;
                var box=new Bounds(at+Vector3.up*1.3f,new Vector3(4.2f,2.2f,4.2f)); if(meshes.Any(m=>m.Intersects(box))) continue;
                var way=gate-at; way.y=0; var front=host.land.Rest(at+way.normalized*1.3f); if(!NavMesh.SamplePosition(front,out var f,.5f,NavMesh.AllAreas) || !NavMesh.SamplePosition(gate,out var g,2,NavMesh.AllAreas)) continue;
                var path=new NavMeshPath(); if(!NavMesh.CalculatePath(g.position,f.position,NavMesh.AllAreas,path) || path.status!=NavMeshPathStatus.PathComplete) continue; float walk=0; for(int i=1;i<path.corners.Length;i++) walk+=Vector3.Distance(path.corners[i-1],path.corners[i]); if(walk>away*1.6f+3) continue;
                float cost=Mathf.Abs(away-8)+slope*10; if(cost<least) { least=cost; best=string.Format(System.Globalization.CultureInfo.InvariantCulture,"[Side.{0}]=new({1:0.0}f,{2:0.0}f,{3:0}f),",s,at.x,at.z,Mathf.Atan2(way.x,way.z)*Mathf.Rad2Deg)+" away "+away.ToString("0.0"); }
            }
            Debug.Log("TABLE61 "+(best ?? s+" NONE")); yield return null;
        }
    }
}
#endif
