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

// Pictures of every window and of every room, to look at the design as a whole.
[Explicit] public class Look52Tests : Wire48Base
{
    const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    RenderTexture rt; Camera cam;
    IEnumerator Shot(string name,int w=1280,int h=720)
    {
        for(int i=0;i<25;i++) yield return null;
        var image=new Texture2D(w,h,TextureFormat.RGB24,false); RenderTexture.active=rt; image.ReadPixels(new Rect(0,0,w,h),0,0); image.Apply(); RenderTexture.active=null;
        Directory.CreateDirectory("D:/CONCLUSION/Checks/Look52"); File.WriteAllBytes("D:/CONCLUSION/Checks/Look52/"+name+".jpg",image.EncodeToJPG(85)); Object.Destroy(image);
    }
    [UnityTest,Timeout(600000)] public IEnumerator EveryWindowAndRoom()
    {
        yield return Until(()=>host.Bag[Item.Horse]==1,5); yield return new WaitForSeconds(2);
        var hud=Object.FindAnyObjectByType<GameHud>(); var doc=hud.GetComponent<UIDocument>() ?? Object.FindAnyObjectByType<UIDocument>(); var was=doc.panelSettings.targetTexture;
        rt=new RenderTexture(1280,720,24); doc.panelSettings.targetTexture=rt; cam=Camera.main; cam.targetTexture=rt;
        var show=typeof(GameHud).GetMethod("Show",F,null,new[]{typeof(GameHud.Panel)},null);
        yield return Shot("w_None");
        foreach(var p in new[]{GameHud.Panel.Bag,GameHud.Panel.Craft,GameHud.Panel.Orders,GameHud.Panel.Market,GameHud.Panel.Quests,GameHud.Panel.Build,GameHud.Panel.Map,GameHud.Panel.Realm,GameHud.Panel.Settings,GameHud.Panel.Study,GameHud.Panel.Together})
        {
            string bad=null; try { show.Invoke(hud,new object[]{p}); } catch(System.Exception e) { bad=e.InnerException?.Message ?? e.Message; }
            if(bad!=null) Debug.Log($"LOOK52 {p}: {bad}"); else yield return Shot("w_"+p);
        }
        show.Invoke(hud,new object[]{GameHud.Panel.None}); doc.rootVisualElement.style.display=DisplayStyle.None;
        // Rooms: what stands in each, and how many are the same.
        var all=House.All.ToArray(); int k=0;
        string In(House h)=>string.Join(",",Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r=>r.enabled && h.Inside(r.bounds.center) && !r.transform.IsChildOf(h.transform)).Select(r=>{ var t=r.transform; while(t.parent && t.parent.parent && h.Inside(t.parent.position) && t.parent.GetComponentsInChildren<MeshRenderer>().Length<12) t=t.parent; return System.Text.RegularExpressions.Regex.Replace(t.name,@"[\s\-_(]*\d+\)?$",""); }).Distinct().OrderBy(x=>x));
        var kinds=all.Select(h=>(h,own:In(h),inner:string.Join(",",h.GetComponentsInChildren<MeshRenderer>().Select(r=>System.Text.RegularExpressions.Regex.Replace(r.name,@"[\s\-_(]*\d+\)?$","")).Distinct().OrderBy(x=>x).Take(40)))).ToArray();
        Debug.Log($"LOOK52 houses {all.Length}, different rooms {kinds.Select(x=>x.own).Distinct().Count()}, different shells {kinds.Select(x=>x.inner+x.h.inner).Distinct().Count()}");
        foreach(var g in kinds.GroupBy(x=>x.own).OrderByDescending(g=>g.Count())) Debug.Log($"LOOK52 x{g.Count()} whose {g.First().h.whose} at {g.First().h.transform.position} {g.First().h.transform.parent?.name}/{g.First().h.name}: {g.Key}");
        var view=host.player.GetComponent<PlayerView>(); var c=host.Hero.Body;
        foreach(var g in kinds.GroupBy(x=>x.own).OrderByDescending(g=>g.Count()).Take(12))
        {
            var h=g.First().h; c.enabled=false; c.transform.position=h.transform.position+Vector3.up*.3f; c.enabled=true; Physics.SyncTransforms(); view.enabled=true; yield return new WaitForSeconds(1.5f); yield return Shot("r_"+k++);
        }
        doc.rootVisualElement.style.display=DisplayStyle.Flex; cam.targetTexture=null; doc.panelSettings.targetTexture=was;
    }

    // Every window in English: nothing may stay in Ukrainian letters, nothing may run out of its place.
    [UnityTest,Timeout(900000)] public IEnumerator EveryWindowInEnglish()
    {
        yield return Until(()=>host.Bag[Item.Horse]==1,5); yield return new WaitForSeconds(2);
        int spoke=Tongue.Language; Tongue.Language=1; Words.Forget();
        var hud=Object.FindAnyObjectByType<GameHud>(); var doc=hud.GetComponent<UIDocument>() ?? Object.FindAnyObjectByType<UIDocument>(); var was=doc.panelSettings.targetTexture; var root=doc.rootVisualElement; Tongue.Again(root);
        rt=new RenderTexture(1600,900,24); doc.panelSettings.targetTexture=rt; cam=Camera.main; cam.targetTexture=rt;
        var show=typeof(GameHud).GetMethod("Show",F,null,new[]{typeof(GameHud.Panel)},null);
        void Set(string n,object v)=>typeof(GameHud).GetField(n,F).SetValue(hud,v);
        IEnumerator Look(string name)
        {
            yield return Shot("e_"+name,1600,900);
            foreach(var e in root.Query<TextElement>().ToList())
            {
                if(string.IsNullOrWhiteSpace(e.text) || e.resolvedStyle.display==DisplayStyle.None || e.worldBound.width<1) continue;
                bool hidden=false; for(VisualElement u=e;u!=null;u=u.parent) if(u.resolvedStyle.display==DisplayStyle.None) hidden=true; if(hidden) continue;
                if(System.Text.RegularExpressions.Regex.IsMatch(e.text,"[а-яіїєґА-ЯІЇЄҐ]")) Debug.Log($"ENGLISH {name} left: {e.text.Replace("\n","/")}");
                var size=e.MeasureTextSize(e.text,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined);
                if(e.resolvedStyle.whiteSpace==WhiteSpace.NoWrap && size.x>e.contentRect.width+3) Debug.Log($"ENGLISH {name} tight {size.x:0}>{e.contentRect.width:0}: {e.text} [{string.Join(" ",e.GetClasses())}]");
                if(e.worldBound.xMax>root.worldBound.xMax+2 || e.worldBound.xMin<root.worldBound.xMin-2) Debug.Log($"ENGLISH {name} outside: {e.text}");
            }
        }
        yield return Look("None");
        foreach(var p in new[]{GameHud.Panel.Craft,GameHud.Panel.Quests,GameHud.Panel.Map,GameHud.Panel.Realm,GameHud.Panel.Settings,GameHud.Panel.Together,GameHud.Panel.Desk,GameHud.Panel.Begin})
        {
            string bad=null; try { show.Invoke(hud,new object[]{p}); } catch(System.Exception e) { bad=e.InnerException?.Message ?? e.Message; }
            if(bad!=null) { Debug.Log($"ENGLISH {p} failed: {bad}"); continue; }
            yield return Look(p.ToString());
            // The other tabs of the window.
            var tabs=root.Query<Button>().ToList().Where(b=>b.ClassListContains("tab") || b.ClassListContains("stall") || b.ClassListContains("chip") && p is GameHud.Panel.Settings).Where(b=>b.worldBound.width>1 && !b.ClassListContains("on")).Select(b=>b.text).Where(t=>t.Length>0).Distinct().Take(9).ToArray();
            foreach(var t in tabs)
            {
                var b=root.Query<Button>().ToList().FirstOrDefault(x=>x.text==t && x.worldBound.width>1); if(b==null) continue;
                using(var e=new NavigationSubmitEvent{target=b}) b.SendEvent(e);
                yield return Look(p+"_"+System.Text.RegularExpressions.Regex.Replace(t,"[^A-Za-z]",""));
            }
        }
        Debug.Log("ENGLISH unknown: "+string.Join(" ",Words.Missed));
        show.Invoke(hud,new object[]{GameHud.Panel.None}); Tongue.Language=spoke; Tongue.Again(root); cam.targetTexture=null; doc.panelSettings.targetTexture=was;
    }

    [UnityTest,Timeout(600000)] public IEnumerator StreetsAndClosedRooms()
    {
        yield return Until(()=>host.Bag[Item.Horse]==1,5); yield return new WaitForSeconds(2);
        foreach(var h in Object.FindObjectsByType<House>(FindObjectsInactive.Include,FindObjectsSortMode.None)) Debug.Log($"LOOK52H {h.name} active {h.gameObject.activeInHierarchy} enabled {h.enabled} standing {h.standing} whose {h.whose} at {h.transform.position} parent {h.transform.parent?.name}");
        var rooms=Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(t=>t.name.StartsWith("Room ")).ToArray();
        foreach(var t in rooms) Debug.Log($"LOOK52R {t.name} active {t.gameObject.activeInHierarchy} self {t.gameObject.activeSelf} at {t.position} kids {t.childCount}: {string.Join(",",t.Cast<Transform>().Select(c=>c.name).Take(14))}");
        var hud=Object.FindAnyObjectByType<GameHud>(); var doc=hud.GetComponent<UIDocument>() ?? Object.FindAnyObjectByType<UIDocument>(); doc.rootVisualElement.style.display=DisplayStyle.None;
        rt=new RenderTexture(1280,720,24); cam=Camera.main; cam.targetTexture=rt; host.player.GetComponent<PlayerView>().enabled=false; var c=host.Hero.Body;
        int k=0;
        foreach(var id in new[]{"Hetman","Castle","Kosh","Voivode","OrBey","Smith"})
        {
            var n=host.folk.FirstOrDefault(x=>x && x.home==id); if(!n) { Debug.Log("LOOK52 nobody "+id); continue; }
            var at=n.transform.position; c.enabled=false; c.transform.position=at+Vector3.up*.3f; c.enabled=true; Physics.SyncTransforms();
            cam.transform.position=at+new Vector3(-26,15,-26); cam.transform.LookAt(at+new Vector3(6,0,6)); yield return new WaitForSeconds(3); yield return Shot("s_"+id);
            cam.transform.position=at+new Vector3(4,3.2f,-7); cam.transform.LookAt(at+Vector3.up); yield return Shot("n_"+id); k++;
        }
        foreach(var t in rooms.Take(4)) { cam.transform.position=t.position+new Vector3(0,7,-6); cam.transform.LookAt(t.position); yield return new WaitForSeconds(1); yield return Shot("q_"+t.name.Replace(" ","")); }
        cam.targetTexture=null; doc.rootVisualElement.style.display=DisplayStyle.Flex;
    }

    [UnityTest,Timeout(600000)] public IEnumerator WhatStandsOnALot()
    {
        yield return Until(()=>host.Bag[Item.Horse]==1,5); yield return new WaitForSeconds(2);
        var hud=Object.FindAnyObjectByType<GameHud>(); var doc=hud.GetComponent<UIDocument>() ?? Object.FindAnyObjectByType<UIDocument>(); doc.rootVisualElement.style.display=DisplayStyle.None;
        rt=new RenderTexture(1280,720,24); cam=Camera.main; cam.targetTexture=rt; host.player.GetComponent<PlayerView>().enabled=false;
        foreach(int i in new[]{116,117,148,40})
        {
            var l=host.land.lots[i]; var c=host.land.Rest(new Vector3(l.at.x,0,l.at.y));
            cam.transform.position=c+new Vector3(-14,20,-14); cam.transform.LookAt(c); yield return new WaitForSeconds(1.5f); yield return Shot("lot"+i+"a");
            var inside=Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(t=>t.parent && t.parent.name is "things" or "Solid scenery 48").Where(t=>l.Holds(t.position)).ToArray();
            Debug.Log($"LOOK52L {i} {l.name} half {l.half}: "+string.Join("; ",inside.Select(t=>$"{t.parent.name[0]}:{t.name}{(t.gameObject.activeInHierarchy?"":"(off)")}{(t.GetComponentInChildren<Collider>()?"*":"")}")));
            typeof(HamletServer).GetMethods(F).First(m=>m.Name=="Found" && m.GetParameters().Length==3).Invoke(host,new object[]{i,"room-"+i,"Сусід"});
            foreach(var n in new[]{"PlaceChest","MoveIn"}) typeof(HamletServer).GetMethods(F).First(m=>m.Name==n && m.GetParameters().Length>0 && m.GetParameters()[0].ParameterType==typeof(int)).Invoke(host,new object[]{i});
            yield return new WaitForSeconds(2); yield return Shot("lot"+i+"b");
        }
        cam.targetTexture=null; doc.rootVisualElement.style.display=DisplayStyle.Flex;
    }
    [UnityTest,Timeout(600000)] public IEnumerator RoomsOfTheNeighbours()
    {
        yield return Until(()=>host.Bag[Item.Horse]==1,5); yield return new WaitForSeconds(2);
        var hud=Object.FindAnyObjectByType<GameHud>(); var doc=hud.GetComponent<UIDocument>() ?? Object.FindAnyObjectByType<UIDocument>(); doc.rootVisualElement.style.display=DisplayStyle.None;
        rt=new RenderTexture(1280,720,24); cam=Camera.main; cam.targetTexture=rt; var view=host.player.GetComponent<PlayerView>(); var c=host.Hero.Body;
        foreach(var g in House.All.Where(h=>h.Called!=null && h.name!="House").GroupBy(h=>h.Called))
        {
            var h=g.First(); c.enabled=false; c.transform.position=h.transform.position+h.transform.forward*-1.2f+Vector3.up*.3f; c.enabled=true; Physics.SyncTransforms(); view.enabled=true; yield return new WaitForSeconds(2);
            foreach(var n in Object.FindObjectsByType<Animator>(FindObjectsSortMode.None)) if(h.Inside(n.transform.position,.5f)) { var up=n.transform; string w=""; while(up) { w+="/"+up.name+"["+string.Join(",",up.GetComponents<MonoBehaviour>().Select(x=>x.GetType().Name))+"]"; up=up.parent; } Debug.Log("LOOK52K guest "+h.name+w); }
            Debug.Log($"LOOK52K {g.Key} x{g.Count()} at {h.transform.position} hero {host.player.transform.position}"); yield return Shot("k_"+g.Key.Replace(" ","")); view.enabled=false; cam.transform.position=h.transform.TransformPoint(0,7.5f,-h.inner.y-5); cam.transform.LookAt(h.transform.position); House.Look(h,cam.transform.forward,1); yield return Shot("q_"+h.name.Substring(8));
        }
        view.enabled=false;
        foreach(int i in new int[0]) { var l=host.land.lots[i]; var p=host.land.Rest(new Vector3(l.at.x,0,l.at.y)); c.enabled=false; c.transform.position=p+Vector3.up; c.enabled=true; cam.transform.position=p+new Vector3(-24,15,-24); cam.transform.LookAt(p); yield return new WaitForSeconds(1.5f); yield return Shot("side"+i); }
        cam.targetTexture=null; doc.rootVisualElement.style.display=DisplayStyle.Flex;
    }
}
#endif
