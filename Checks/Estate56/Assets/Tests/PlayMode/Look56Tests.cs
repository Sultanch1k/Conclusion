#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

// Pictures of the whole life of a yard: the door, the room, the book, the deal, the bill, the hammer, the way back.
[Explicit] public class Look56Tests : Wire48Base
{
    const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    RenderTexture rt; Camera cam; GameHud hud;
    [OneTimeSetUp] public void Before() { HamletServer.Market56Wanted=true; }
    [OneTimeTearDown] public void After() { HamletServer.Market56Wanted=null; }
    IEnumerator Shot(string name)
    {
        for(int i=0;i<25;i++) yield return null;
        var image=new Texture2D(1600,900,TextureFormat.RGB24,false); RenderTexture.active=rt; image.ReadPixels(new Rect(0,0,1600,900),0,0); image.Apply(); RenderTexture.active=null;
        Directory.CreateDirectory("D:/CONCLUSION/Checks/Look56"); File.WriteAllBytes("D:/CONCLUSION/Checks/Look56/"+name+".jpg",image.EncodeToJPG(88)); Object.Destroy(image);
    }
    void Set(string n,object v)=>typeof(GameHud).GetField(n,F).SetValue(hud,v);
    void Show(GameHud.Panel p)=>typeof(GameHud).GetMethod("Show",F,null,new[]{typeof(GameHud.Panel)},null).Invoke(hud,new object[]{p});
    void Stand(Vector3 at,float turn) { var c=host.Hero.Body; c.enabled=false; c.transform.SetPositionAndRotation(at+Vector3.up*.05f,Quaternion.Euler(0,turn,0)); c.enabled=true; Physics.SyncTransforms(); }
    bool Do(EstateAct a,string id="",int x=0,int y=0) { host.Calm56(HamletServer.Owner); bool ok=host.Realtor(a,id,x,y); if(!ok) Debug.Log($"LOOK56 {a} {id}: {host.Notice}"); return ok; }
    [UnityTest,Timeout(600000)] public IEnumerator Pictures()
    {
        yield return new WaitForSeconds(2); hud=Object.FindAnyObjectByType<GameHud>(); var doc=Object.FindAnyObjectByType<UIDocument>(); var was=doc.panelSettings.targetTexture;
        rt=new RenderTexture(1600,900,24); doc.panelSettings.targetTexture=rt; cam=Camera.main; cam.targetTexture=rt; var view=host.player.GetComponent<PlayerView>(); view.enabled=true;
        var book=host.Registry; var h=book.ByKey(HamletServer.Owner); var inn=book.DoorOf(h); var door=host.Doors56.First(d=>!d.Out && d.home==inn);
        yield return new WaitForSeconds(1); yield return Shot("01_outside");
        Stand(door.transform.position-door.transform.forward*0f,door.transform.eulerAngles.y+180); yield return new WaitForSeconds(1.5f); yield return Shot("02_door");
        Do(EstateAct.Enter,inn.id,book.Seat(h)); yield return new WaitForSeconds(2); yield return Shot("03_room");
        Stand(Lands.CellOf(book.Seat(h))+new Vector3(0,0,-1.8f),180); yield return new WaitForSeconds(1.5f); yield return Shot("04_room_door");
        Show(GameHud.Panel.Estate); yield return Shot("05_mine"); Set("bookPage",1); yield return Shot("06_book");
        Show(GameHud.Panel.Map); yield return Shot("07_map"); Show(GameHud.Panel.None); Do(EstateAct.Exit);
        host.Bag.Add(Item.Coin,8000); var yard=book.All.First(a=>a.deed==Deed56.Yard && a.side==Side.Host && !host.Taken(a.lot) && ((IEstateWorld)host).House(a));
        var g=host.land.Rest(new Vector3(yard.gate.x,0,yard.gate.y)); Stand(g,0); yield return new WaitForSeconds(2); yield return Shot("08_gate");
        hud.OpenBook(yard.id); yield return Shot("09_card"); Set("sure56",$"Підтвердити купівлю за {book.Price(yard)}?"); Set("sureAt56",Time.unscaledTime); yield return Shot("10_confirm");
        Do(EstateAct.Buy,yard.id,book.Price(yard)); Show(GameHud.Panel.None); yield return new WaitForSeconds(2); yield return Shot("11_bought"); hud.OpenBook(yard.id); yield return Shot("12_owner");
        // Eight days without a deed and without a payment.
        void Pass(double days) { for(int i=0;i<days*24;i++) book.Tick(book.D.day/24); }
        Pass(7.2); var t=book.YardOf(h); Debug.Log($"LOOK56 idle {book.Idle(t):0.00} late {book.Late(t):0.00} debt {book.Debt(t)}"); yield return new WaitForSeconds(1); Set("bookPage",0); Set("bookId",null); yield return Shot("13_bill");
        Pass(3); yield return new WaitForSeconds(1); Debug.Log("LOOK56 state "+book.StateOf(yard)+" seat "+book.Seat(h)); hud.OpenBook(yard.id); yield return Shot("14_auction"); Show(GameHud.Panel.None);
        Pass(2.5); yield return new WaitForSeconds(2); Debug.Log("LOOK56 after "+book.StateOf(yard)+" seat "+book.Seat(h)+" at "+host.player.transform.position); yield return Shot("15_back"); Set("bookPage",2); Show(GameHud.Panel.Estate); yield return Shot("16_news"); Show(GameHud.Panel.None);
        var flats=book.All.First(a=>a.deed==Deed56.Flats && a.side==Side.Host); var fd=host.Doors56.First(d=>!d.Out && d.home==flats); Stand(host.land.Rest(new Vector3(flats.gate.x,0,flats.gate.y)),flats.turn+180); yield return new WaitForSeconds(2); yield return Shot("17_flats"); hud.OpenBook(flats.id,2); yield return Shot("18_flat_card");
        Do(EstateAct.Rent,flats.id,2,book.Due(flats)); Stand(fd.transform.position,0); Do(EstateAct.Enter,flats.id,book.Seat(h)); Show(GameHud.Panel.None); yield return new WaitForSeconds(2); yield return Shot("19_flat_room");
        cam.targetTexture=null; doc.panelSettings.targetTexture=was;
    }
    [UnityTest,Timeout(600000)] public IEnumerator Desk()
    {
        yield return new WaitForSeconds(2); hud=Object.FindAnyObjectByType<GameHud>(); var doc=Object.FindAnyObjectByType<UIDocument>(); var was=doc.panelSettings.targetTexture;
        rt=new RenderTexture(1600,900,24); doc.panelSettings.targetTexture=rt; cam=Camera.main; cam.targetTexture=rt; host.player.GetComponent<PlayerView>().enabled=true;
        var book=host.Registry; host.Bag.Add(Item.Coin,8000); var yard=book.All.First(a=>a.deed==Deed56.Yard && a.side==Side.Host && !host.Taken(a.lot) && ((IEstateWorld)host).House(a));
        Stand(host.land.Rest(new Vector3(yard.gate.x,0,yard.gate.y)),0); Do(EstateAct.Buy,yard.id,book.Price(yard)); for(int i=0;i<7.2*24;i++) book.Tick(book.D.day/24); yield return new WaitForSeconds(1.5f);
        Show(GameHud.Panel.Estate); Set("bookPage",0); yield return Shot("d1_bill"); Show(GameHud.Panel.Map); yield return Shot("d2_map"); Show(GameHud.Panel.None); int n=0;
        foreach(var d in host.Desks56)
        {
            var at=host.BeforeDesk(d); Stand(at+d.transform.forward*2.2f+d.transform.right*.9f,d.transform.eulerAngles.y+180); { var look=typeof(PlayerView).GetField("yaw",F); if(look!=null) look.SetValue(host.player.GetComponent<PlayerView>(),d.transform.eulerAngles.y+180f); } yield return new WaitForSeconds(1.5f); yield return Shot("d_"+(n++).ToString("00"));
            if(n!=1) continue; Stand(at,d.transform.eulerAngles.y+180); yield return new WaitForSeconds(1); yield return Shot("d3_hint"); hud.Open(host.Nearby()); yield return Shot("d4_desk");
            Do(EstateAct.Pay,"",9999); yield return new WaitForSeconds(1); yield return Shot("d5_paid"); Assert.AreEqual(0,book.BillsOf(book.ByKey(HamletServer.Owner)).Length);
        }
        cam.targetTexture=null; doc.panelSettings.targetTexture=was;
    }

    // The land, the pay desk, the lent horse and the new story in English: nothing may stay in Ukrainian letters or run out of its place.
    [UnityTest,Timeout(900000)] public IEnumerator English()
    {
        yield return new WaitForSeconds(2); hud=Object.FindAnyObjectByType<GameHud>(); var doc=Object.FindAnyObjectByType<UIDocument>(); var was=doc.panelSettings.targetTexture; var root=doc.rootVisualElement;
        int spoke=Tongue.Language; Tongue.Language=1; Words.Forget(); Tongue.Again(root); int left=0;
        rt=new RenderTexture(1600,900,24); doc.panelSettings.targetTexture=rt; cam=Camera.main; cam.targetTexture=rt; host.player.GetComponent<PlayerView>().enabled=true; host.MyTale.begun=true;
        IEnumerator Look(string name)
        {
            yield return Shot("e_"+name);
            foreach(var e in root.Query<TextElement>().ToList())
            {
                if(string.IsNullOrWhiteSpace(e.text) || e.worldBound.width<1) continue; bool hidden=false; for(VisualElement u=e;u!=null;u=u.parent) if(u.resolvedStyle.display==DisplayStyle.None) hidden=true; if(hidden) continue;
                if(System.Text.RegularExpressions.Regex.IsMatch(e.text,"[а-яіїєґА-ЯІЇЄҐ]")) { left++; Debug.Log($"ENGLISH {name} left: {e.text.Replace("\n","/")}"); }
                if(e.resolvedStyle.whiteSpace==WhiteSpace.NoWrap && e.MeasureTextSize(e.text,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined).x>e.contentRect.width+3) Debug.Log($"ENGLISH {name} tight: {e.text}");
            }
        }
        for(int i=0;i<HamletServer.taleNew.Length;i++) { host.MyTale.step=i; host.MyTale.have=0; yield return new WaitForSeconds(.3f); yield return Look("step"+i); }
        host.MyTale.step=0; var book=host.Registry; var h=book.ByKey(HamletServer.Owner); host.Bag.Add(Item.Coin,8000);
        for(int i=0;i<3;i++) { Show(GameHud.Panel.Estate); Set("bookId",null); Set("bookPage",i); yield return Look("book"+i); } Show(GameHud.Panel.Map); yield return Look("map"); Show(GameHud.Panel.None);
        foreach(var kind in new[]{Deed56.Yard,Deed56.Flats,Deed56.Inn,Deed56.Field,Deed56.Common,Deed56.Shop,Deed56.Station}) { var a=book.All.FirstOrDefault(x=>x.deed==kind && x.side==Side.Host); if(a==null) continue; hud.OpenBook(a.id); yield return Look("card"+kind); }
        var yard=book.All.First(a=>a.deed==Deed56.Yard && a.side==Side.Host && !host.Taken(a.lot) && ((IEstateWorld)host).House(a));
        Show(GameHud.Panel.None); Stand(host.land.Rest(new Vector3(yard.gate.x,0,yard.gate.y)),0); yield return new WaitForSeconds(1); Do(EstateAct.Buy,yard.id,book.Price(yard)); yield return Look("bought"); hud.OpenBook(yard.id); yield return Look("owner"); Show(GameHud.Panel.None);
        for(int i=0;i<7.5*24;i++) book.Tick(book.D.day/24); var d=host.Desks56[0]; Stand(host.BeforeDesk(d),d.transform.eulerAngles.y+180); yield return new WaitForSeconds(1); yield return Look("hint"); hud.Open(host.Nearby()); yield return Look("desk"); Show(GameHud.Panel.None);
        for(int i=0;i<7*24;i++) book.Tick(book.D.day/24); hud.OpenBook(yard.id); yield return Look("hammer"); Set("bookPage",2); Set("bookId",null); yield return Look("news"); Show(GameHud.Panel.None);
        Debug.Log($"ENGLISH total {left}, unknown: "+string.Join(" ",Words.Missed)); Tongue.Language=spoke; Tongue.Again(root); cam.targetTexture=null; doc.panelSettings.targetTexture=was;
    }

    [UnityTest,Timeout(600000)] public IEnumerator Road()
    {
        yield return new WaitForSeconds(2); hud=Object.FindAnyObjectByType<GameHud>(); var doc=Object.FindAnyObjectByType<UIDocument>(); var was=doc.panelSettings.targetTexture; var view=host.player.GetComponent<PlayerView>();
        rt=new RenderTexture(1600,900,24); doc.panelSettings.targetTexture=rt; cam=Camera.main; cam.targetTexture=rt; view.enabled=true; var s=host.Hero.Stable; host.MyTale.begun=true;
        int Step(string k)=>System.Array.FindIndex(HamletServer.taleNew,x=>x.key==k); void To(string k) { host.MyTale.step=Step(k); host.MyTale.have=0; }
        for(int i=0;i<10;i++) { var d=host.Posts56[i]; To("nag"); Stand(d.transform.position+d.transform.forward*(i==0?1.8f:3.5f),d.transform.eulerAngles.y+180); view.yaw=d.transform.eulerAngles.y+180; yield return new WaitForSeconds(1.5f); yield return Shot("n_"+i); }
        var post=host.Posts56[0]; Stand(post.transform.position+post.transform.forward*1.8f,post.transform.eulerAngles.y+180); yield return null; view.Use(); yield return new WaitForSeconds(1.5f); yield return Shot("n2_saddle"); Assert.True(host.Hero.Rides);
        s.lesson=5; s.runs=1; s.own=0; host.Bag.Add(Item.Coin,60); var p=host.NearestStation(host.Hero.Place); var k=host.NeighbourNamed(p.keeper).transform; Stand(k.position+k.forward*1.6f,k.eulerAngles.y+180); view.yaw=k.eulerAngles.y+180; yield return new WaitForSeconds(2); view.Use(); yield return Shot("n3_station");
        int at=System.Array.IndexOf(host.Firms.places,p); Assert.True(host.Stabling(HamletServer.Owner,HorseAct.Buy,at,0)); yield return new WaitForSeconds(1.2f); yield return Shot("n4_brand"); Assert.True(host.Stabling(HamletServer.Owner,HorseAct.Register,at,0)); Show(GameHud.Panel.None);
        yield return new WaitForSeconds(2); var t=host.Desks56[0]; Stand(host.BeforeDesk(t),t.transform.eulerAngles.y+180); view.yaw=t.transform.eulerAngles.y+180; yield return new WaitForSeconds(1.5f); hud.Open(host.Nearby()); yield return Shot("n5_tax");
        Show(GameHud.Panel.Quests); yield return Shot("n6_story"); cam.targetTexture=null; doc.panelSettings.targetTexture=was;
    }
}
#endif
