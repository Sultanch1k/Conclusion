#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

// The plan of a thing and the hands at a workshop.
public class Work64Tests : Wire48Base
{
    [OneTimeSetUp] public void Before()=>HamletServer.Market56Wanted=true;
    [OneTimeTearDown] public void After()=>HamletServer.Market56Wanted=null;
    void Stand(Vector3 at) { var c=host.Hero.Body; c.enabled=false; c.transform.position=host.land.Rest(at)+Vector3.up*.05f; c.enabled=true; Physics.SyncTransforms(); }
    int Of(Item i,SiteKind k)=>System.Array.FindIndex(host.farm.recipes,r=>r.product==i && r.station==k);
    List<Step64> Steps(int goal,Dictionary<Item,int> has,params SiteKind[] owns)=>Plan64.Steps(host.farm.recipes,goal,1,i=>has.TryGetValue(i,out int n)?n:0,k=>k==SiteKind.Hands || owns.Contains(k),host.Raw64);

    [UnityTest] public IEnumerator ThePlanGoesFromTheFirstPiece()
    {
        yield return null; var all=Steps(Of(Item.SteelAxe,SiteKind.Forge),new()); Debug.Log("PLAN64 "+string.Join(" > ",all.Select(s=>$"{s.what} {(s.what==Step64.What.Build?s.station.ToString():s.item.ToString())} {s.have}/{s.need}")));
        Assert.AreEqual(Step64.What.Make,all[^1].what); Assert.AreEqual(Item.SteelAxe,all[^1].item); Assert.AreEqual(1,all.Count(s=>s.what==Step64.What.Build && s.station==SiteKind.Forge)); int At(System.Predicate<Step64> p)=>all.FindIndex(p);
        Assert.Less(At(s=>s.item==Item.Ore && s.what==Step64.What.Gather),At(s=>s.item==Item.Ingot)); Assert.Less(At(s=>s.item==Item.Ingot),At(s=>s.item==Item.Steel)); Assert.Less(At(s=>s.item==Item.Steel),At(s=>s.item==Item.SteelAxe)); Assert.AreEqual(4,all.First(s=>s.item==Item.Ingot).need); Assert.AreEqual(4,all.First(s=>s.item==Item.Ore).need);
        var rich=Steps(Of(Item.SteelAxe,SiteKind.Forge),new(){[Item.Steel]=2,[Item.Board]=1},SiteKind.Forge); Assert.AreEqual(Step64.What.Make,Plan64.Next(rich).what); Assert.AreEqual(Item.SteelAxe,Plan64.Next(rich).item);
        // Every recipe ends, whatever it is made of.
        for(int i=0;i<host.farm.recipes.Length;i++) { var s=Steps(i,new()); Assert.Less(s.Count,20,host.farm.recipes[i].product.ToString()); Assert.NotNull(Plan64.Next(s)); foreach(var x in s.Where(x=>x.what==Step64.What.Gather)) Assert.AreNotEqual("",Labels.From(x.item),x.item.ToString()); }
        foreach(var raw in new[]{Item.Wood,Item.Stone,Item.Ore,Item.Coal,Item.Clay}) { Assert.NotNull(host.Source64(raw),raw.ToString()); Debug.Log($"SOURCE64 {raw} {Vector3.Distance(host.Source64(raw).Value,host.player.transform.position):0} m"); }
    }
    WorldSite Shop(SiteKind k) { foreach(var s in host.sites) if(s.kind==k && s.isActiveAndEnabled && host.Ours(s.Lot)) return s; return null; }
    [UnityTest,Timeout(300000)] public IEnumerator CleanBlowsHurryTheWork()
    {
        yield return new WaitForSeconds(1); var site=host.sites.FirstOrDefault(s=>WorldSite.Makes(s.kind) && s.isActiveAndEnabled); foreach(var x in host.sites.Where(s=>WorldSite.Makes(s.kind))) Debug.Log($"SHOP64 {x.name} {x.kind} lot {x.Lot} ours {host.Ours(x.Lot)}"); Assert.NotNull(site);
        var c=host.Hero.Body; c.enabled=false; c.transform.position=site.access.position+Vector3.up*.05f; c.enabled=true; Physics.SyncTransforms(); yield return null; var bag=new Stock(200,200,false); int n=System.Array.FindIndex(host.farm.recipes,r=>r.station==site.kind && r.hours>=.5f); var rule=host.farm.recipes[n]; foreach(var p in FarmConfig.CostOf(rule)) bag.Add(p.item,p.n*9);
        Assert.False(host.Tap(HamletServer.Owner) && host.Bench,"nothing is in work"); Assert.Greater(site.Shop.Order(bag,rule,host.Seconds,.05f,1),0); double end=site.Shop.Finish; Assert.True(host.Tap(HamletServer.Owner)); Assert.AreSame(site,host.Bench); Assert.AreEqual(end,site.Shop.Finish,"only the hands are put to it");
        int good=0; for(float until=Time.time+16;good<5 && Time.time<until;) { var b=host.Rhythm; if(b!=null && Rhythm.Way(b.Age)>0 && Mathf.Abs(Rhythm.Place(b.Age)-b.Middle(Rhythm.Way(b.Age)))<b.Half*.6f) { int had=b.Hits; host.Tap(HamletServer.Owner); if(b.Hits>had) good++; } yield return null; }
        Assert.AreEqual(5,good); Assert.Less(site.Shop.Finish,end-1); double most=5*Rhythm.Span*host.gameSecondsPerSecond*host.farm.normal; Assert.LessOrEqual(end-site.Shop.Finish,most+1e-6); double after=site.Shop.Finish; yield return new WaitForSeconds(1); Assert.AreEqual(after,site.Shop.Finish,1e-6,"a clock goes alone");
        c.enabled=false; c.transform.position+=site.transform.right*3; c.enabled=true; Physics.SyncTransforms(); yield return null; yield return null; Assert.Null(host.Bench?host.Bench:null,"he has gone away"); site.Shop.LastOne();
    }
    [UnityTest,Timeout(300000)] public IEnumerator AGuestLendsHisHandsToo()
    {
        yield return new WaitForSeconds(1); Guest("anna",side:Side.Host); yield return Until(()=>host.Visitors.Exists(v=>v.Name=="anna"),15); var a=host.Visitors.Find(v=>v.Name=="anna"); var site=host.sites.First(s=>s.kind==SiteKind.Bench && s.isActiveAndEnabled); var body=a.GetComponent<CharacterController>(); if(body) body.enabled=false; a.transform.position=site.access.position+Vector3.up*.05f; if(body) body.enabled=true; Physics.SyncTransforms();
        var bag=new Stock(200,200,false); int n=System.Array.FindIndex(host.farm.recipes,r=>r.station==site.kind && r.hours>=.5f); var rule=host.farm.recipes[n]; foreach(var p in FarmConfig.CostOf(rule)) bag.Add(p.item,p.n*9); site.Shop.Order(bag,rule,host.Seconds,.05f,1); double end=site.Shop.Finish; host.ServeTap(a,-1,0); Assert.AreSame(site,a.Fighter.Bench); yield return new WaitForSeconds(Rhythm.Span*1.2f);
        var b=a.Fighter.Rhythm; int way=Rhythm.Way(b.Age); host.ServeTap(a,way,b.Middle(way)); Assert.AreEqual(1,b.Hits); double one=site.Shop.Finish; Assert.Less(one,end); host.ServeTap(a,way,b.Middle(way)); host.ServeTap(a,way+5,b.Middle(way+5)); host.ServeTap(a,way-1,.5f); Assert.AreEqual(one,site.Shop.Finish,1e-6,"one blow for one way of the mark"); site.Shop.LastOne();
    }
    [UnityTest,Explicit,Timeout(600000)] public IEnumerator Pictures()
    {
        const string to="D:/CONCLUSION/Checks/Look64/"; Directory.CreateDirectory(to); yield return new WaitForSeconds(3); var cam=new GameObject("eye").AddComponent<Camera>(); cam.enabled=false; cam.fieldOfView=36; cam.farClipPlane=400; void Take(string n,Vector3 aim,Vector3 off) { cam.transform.position=aim+off; cam.transform.LookAt(aim); var rt=new RenderTexture(1280,720,24){antiAliasing=8}; cam.targetTexture=rt; cam.Render(); RenderTexture.active=rt; var t=new Texture2D(1280,720,TextureFormat.RGB24,false); t.ReadPixels(new Rect(0,0,1280,720),0,0); t.Apply(); File.WriteAllBytes(to+n+".png",t.EncodeToPNG()); cam.targetTexture=null; RenderTexture.active=null; }
        var hud=Object.FindAnyObjectByType<GameHud>(FindObjectsInactive.Include); var eyes=Object.FindAnyObjectByType<PlayerView>(FindObjectsInactive.Include); eyes.enabled=true; var c=host.Hero.Body;
        foreach(var kind in new[]{SiteKind.Forge,SiteKind.Oven,SiteKind.Bench})
        {
            var s=host.sites.First(x=>x.kind==kind && x.isActiveAndEnabled); c.enabled=false; c.transform.position=s.access.position+Vector3.up*.05f; c.enabled=true; Physics.SyncTransforms(); yield return new WaitForSeconds(1); var bag=new Stock(200,200,false); var rule=host.farm.recipes.First(r=>r.station==kind && r.hours>=.5f); foreach(var p in FarmConfig.CostOf(rule)) bag.Add(p.item,p.n*9); s.Shop.Order(bag,rule,host.Seconds,.01f,1); yield return new WaitForSeconds(1); host.Tap(HamletServer.Owner);
            for(float until=Time.time+9;host.Rhythm!=null && host.Rhythm.Streak<4 && Time.time<until;) { var b=host.Rhythm; if(Rhythm.Way(b.Age)>0 && Mathf.Abs(Rhythm.Place(b.Age)-b.Middle(Rhythm.Way(b.Age)))<b.Half*.6f) host.Tap(HamletServer.Owner); yield return null; }
            host.Chips(6); yield return new WaitForSeconds(.12f); var me=host.player.transform; var mid=(me.position+s.transform.position)/2+Vector3.up*.9f; Take("w_"+kind+"_a",mid,me.right*3.4f-me.forward*1.6f+Vector3.up*1.1f); Take("w_"+kind+"_b",mid,-me.right*3.4f-me.forward*2f+Vector3.up*1.3f); Take("w_"+kind+"_c",mid+Vector3.up,-me.right*2.5f-me.forward*6.5f+Vector3.up*1f); s.Shop.LastOne(); yield return null;
        }
        var doc=Object.FindAnyObjectByType<UIDocument>(); var ui=new RenderTexture(1600,900,24); var was=doc.panelSettings.targetTexture; doc.panelSettings.targetTexture=ui;
        IEnumerator Snap(string n) { yield return new WaitForSeconds(1.4f); RenderTexture.active=ui; GL.Clear(true,true,new Color(.45f,.55f,.4f)); RenderTexture.active=null; for(int j=0;j<3;j++) yield return null; RenderTexture.active=ui; var t=new Texture2D(1600,900,TextureFormat.RGB24,false); t.ReadPixels(new Rect(0,0,1600,900),0,0); t.Apply(); File.WriteAllBytes(to+n+".png",t.EncodeToPNG()); RenderTexture.active=null; }
        hud.Wish64(Of(Item.SteelAxe,SiteKind.Forge)); yield return Snap("ui_plan"); typeof(GameHud).GetMethod("Show",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public,null,new[]{typeof(GameHud).GetNestedType("Panel",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public)},null)?.Invoke(hud,new[]{System.Enum.Parse(typeof(GameHud).GetNestedType("Panel",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public),"Craft")}); yield return Snap("ui_craft"); doc.panelSettings.targetTexture=was;
    }
}
#endif
