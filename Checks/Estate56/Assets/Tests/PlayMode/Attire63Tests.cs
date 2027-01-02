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

// Rich clothes: bought once, seen by everybody, kept after a restart, and never a way to get coins.
public class Attire63Tests : Wire48Base
{
    static readonly Side[] sides={Side.Host,Side.Crown,Side.Free,Side.Tsar,Side.Khan};
    [OneTimeSetUp] public void Before()=>HamletServer.Market56Wanted=true;
    [OneTimeTearDown] public void After()=>HamletServer.Market56Wanted=null;
    void Stand(Vector3 at) { var c=host.Hero.Body; c.enabled=false; c.transform.position=host.land.Rest(at)+Vector3.up*.05f; c.enabled=true; Physics.SyncTransforms(); }
    bool Do(int op,int n) { var s=host.ServeAttire(host.Hero,op,n,out bool ok); Debug.Log($"AT63 {op} {n} {ok} {s}"); return ok; }
    void Purse(int n) { var b=host.Hero.Bag; b.Take(Item.Coin,b[Item.Coin]); if(n>0) b.Add(Item.Coin,n); }
    CharacterVisual Me=>host.player.GetComponent<VillagerPose>().visual;
    bool Worn(string part)=>Me.Find(part) is {} p && p.near.gameObject.activeSelf;

    [UnityTest,Timeout(300000)] public IEnumerator EveryTailorCanBeReached()
    {
        yield return new WaitForSeconds(2); Assert.AreEqual(5,host.Tailors.Count());
        foreach(var s in sides)
        {
            Assert.True(NavMesh.SamplePosition(host.Before60(s),out var a,2,NavMesh.AllAreas)); Assert.True(NavMesh.SamplePosition(host.BeforeTailor(s),out var b,1,NavMesh.AllAreas),s.ToString()); var path=new NavMeshPath(); Assert.True(NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete,s.ToString());
            Stand(host.BeforeTailor(s)); yield return null; yield return null; Assert.AreSame(host.TailorOf(s).transform,host.Nearby(),s+" hand on "+host.Nearby()?.name);
            foreach(var other in new[]{host.Before60(s),host.BeforeTable(s)}) { Stand(other); yield return null; yield return null; Assert.AreNotSame(host.TailorOf(s).transform,host.Nearby(),s+" hides another place"); }
            Assert.True(Attire63.things.Any(t=>t.group==0 && t.SoldIn(s)),"a coat in "+s); Assert.True(Attire63.things.Any(t=>t.group==1 && t.SoldIn(s)),"a hat in "+s);
        }
    }
    [UnityTest,Timeout(300000)] public IEnumerator BoughtOnceWornAndKept()
    {
        yield return new WaitForSeconds(2); var a=host.Attire; Purse(5000); Stand(host.BeforeTailor(Side.Host)+Vector3.forward*40); Assert.False(Do(0,Attire63.Kuntush),"from afar"); Stand(host.BeforeTailor(Side.Host)); yield return null;
        Assert.False(Do(0,Attire63.Feryaz),"not sewn here"); Assert.False(Do(0,99)); Assert.False(Do(0,-1)); Assert.False(Do(1,Attire63.Belt),"not his"); Assert.False(Do(0,Attire63.Kuntush|7<<8),"no such colour"); Assert.False(Do(2,0|2<<8),"nothing to dye"); Assert.AreEqual(5000,host.Hero.Bag[Item.Coin]);
        Assert.True(Do(0,Attire63.Kuntush|3<<8)); Assert.AreEqual(4100,host.Hero.Bag[Item.Coin]); Assert.AreEqual(3,Attire63.Tone(a.worn,0)); Assert.False(Do(0,Attire63.Kuntush),"twice"); Assert.True(Do(0,4)); Assert.True(Do(0,Attire63.Boots|4<<8)); Assert.True(Do(2,0|1<<8)); Assert.AreEqual(4100-250-180-30,host.Hero.Bag[Item.Coin]); Assert.False(Do(2,0|1<<8),"the same colour is not paid");
        if(SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null)
        {
            yield return new WaitForSeconds(.6f); Assert.True(Worn("Coat_Kuntush") && Worn("Kuntush_Sleeves") && Worn("Hat_Shlyk") && Worn("Hair_Short") && Worn("Head_M")); Assert.False(Worn("Coat_Sleeveless") || Worn("Zhupan") || Worn("Boots"));
            Assert.AreEqual("Rich_1",Me.Find("Coat_Kuntush").near.sharedMaterials.First(m=>m.name.StartsWith("Rich")).name); Assert.True(Me.wardrobe.Where(p=>p.near.gameObject.activeSelf).All(p=>p.near.sharedMaterials.All(m=>m)),"no bare surface");
            var pose=host.player.GetComponent<VillagerPose>(); pose.Wear(true); Assert.False(Worn("Coat_Kuntush"),"a coat under the mail is not seen"); Assert.True(Me.wardrobe.Where(p=>p.near.gameObject.activeSelf).All(p=>p.near.sharedMaterials.All(m=>m)),"mail is whole"); pose.Wear(false); Assert.True(Worn("Coat_Kuntush"));
        }
        Assert.True(Do(1,Attire63.Kuntush)); Assert.False(Attire63.Has(a.worn,Attire63.Kuntush)); Assert.True(Attire63.Has(a.owned,Attire63.Kuntush)); Stand(host.BeforeTailor(Side.Host)+Vector3.forward*40); Assert.True(Do(1,Attire63.Kuntush),"clothes are changed anywhere"); Assert.False(Do(2,0|4<<8),"but dyed only by the tailor");
        var copy=host.Hero.Stable.Copy().Sound(host.Horses); Assert.AreEqual(a.worn,copy.attire.worn); Assert.AreEqual(a.owned,copy.attire.owned); Assert.NotNull(JsonUtility.FromJson<StableData>("{}").Sound(host.Horses).attire,"an old save"); var bad=new StableData{attire=new AttireData{owned=1,worn=-1}}.Sound(host.Horses); Assert.AreEqual(1,bad.attire.worn&Attire63.All);
        if(SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null) { a.worn&=~Attire63.All; yield return new WaitForSeconds(.6f); Assert.False(Worn("Coat_Kuntush") || Worn("Hat_Shlyk")); Assert.AreEqual(host.OwnLook.parts.Length,Me.wardrobe.Count(p=>p.near.gameObject.activeSelf && p.slot!=WearSlot.Tool)); }
    }
    // Every thing with every look of a player: nothing is left without its stuff and nobody is left without a head.
    [UnityTest,Timeout(300000)] public IEnumerator EverythingFitsEverybody()
    {
        if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null) Assert.Ignore("needs a picture"); yield return new WaitForSeconds(1); var at=new GameObject("fit").transform; at.position=Vector3.down*300;
        foreach(var own in host.companionLooks) { var v=host.Figure63(at,own,0); for(int i=0;i<Attire63.things.Length;i++) for(int j=i;j<Attire63.things.Length;j+=3) { int code=Attire63.With(Attire63.With(0,i),j); v.Apply(Attire63.Look(v,own,code)); var on=v.wardrobe.Where(p=>p.near.gameObject.activeSelf).ToArray(); Assert.True(on.All(p=>p.near.sharedMaterials.All(m=>m)),$"{own.name} {i} {j} {string.Join(",",on.Where(p=>p.near.sharedMaterials.Any(m=>!m)).Select(p=>p.name))}"); Assert.True(on.Any(p=>p.slot==WearSlot.Head)); Assert.LessOrEqual(on.Count(p=>p.slot==WearSlot.Coat),1,$"{own.name} {i} {j}"); } Object.Destroy(v.gameObject); yield return null; }
    }
    static byte[] Shoot(Camera cam,int w,int h,bool clear=false)
    {
        Texture2D One(Color back) { if(clear) { cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=back; } var rt=new RenderTexture(w,h,24){antiAliasing=8}; cam.targetTexture=rt; cam.Render(); RenderTexture.active=rt; var t=new Texture2D(w,h,TextureFormat.RGBA32,false); t.ReadPixels(new Rect(0,0,w,h),0,0); t.Apply(); cam.targetTexture=null; RenderTexture.active=null; rt.Release(); return t; }
        if(!clear) return One(default).EncodeToPNG(); var b=One(Color.black).GetPixels(); var l=One(Color.white); var p=l.GetPixels(); for(int i=0;i<p.Length;i++) { float a=Mathf.Clamp01(1-(p[i].g-b[i].g)); p[i]=a<.01f?Color.clear:new Color(b[i].r/a,b[i].g/a,b[i].b/a,a); } l.SetPixels(p); l.Apply(); return l.EncodeToPNG();
    }
    [UnityTest,Explicit,Timeout(600000)] public IEnumerator Icons()
    {
        const string to="Assets/Resources/Attire/Icons/"; yield return new WaitForSeconds(1); var at=new GameObject("icons").transform; at.position=Vector3.down*300; var own=host.companionLooks[0]; var v=host.Figure63(at,own,Attire63.All); if(v.TryGetComponent<Animator>(out var an)) an.enabled=false; foreach(var l in v.GetComponentsInChildren<LODGroup>()) l.enabled=false;
        var cam=new GameObject("eye").AddComponent<Camera>(); cam.enabled=false; cam.orthographic=true; cam.nearClipPlane=.05f; cam.farClipPlane=10; var lamp=new GameObject("lamp").AddComponent<Light>(); lamp.type=LightType.Point; lamp.range=12; lamp.intensity=9; var fog=RenderSettings.fog; RenderSettings.fog=false; yield return null;
        int[] tone={0,2,3,0,0,1,2,3,0,0,0,0,0,0,0,0,0,0};
        for(int i=0;i<Attire63.things.Length;i++)
        {
            var t=Attire63.things[i]; int code=Attire63.With(0,i); if(t.tone>=0) code=Attire63.Toned(code,t.tone,tone[i]); v.Apply(Attire63.Look(v,own,code)); foreach(var r in v.GetComponentsInChildren<Renderer>(true)) r.enabled=r.name==t.part || i==0 && r.name=="Kuntush_Sleeves"; yield return null; yield return null;
            var see=v.Find(t.part).near; var mesh=new Mesh(); see.BakeMesh(mesh,true); var box=new Bounds(); bool first=true; foreach(var q in mesh.vertices) { var w=see.transform.TransformPoint(q); if(first) { box=new Bounds(w,Vector3.zero); first=false; } else box.Encapsulate(w); }
            float yaw=i==Attire63.Mantle?160:i==Attire63.Sabre?-70:20; cam.transform.rotation=Quaternion.Euler(8,yaw+180,0); cam.transform.position=box.center-cam.transform.forward*4; lamp.transform.position=box.center-cam.transform.forward*2+cam.transform.up*1.4f-cam.transform.right; float half=0; foreach(var q in mesh.vertices) { var d=see.transform.TransformPoint(q)-box.center; half=Mathf.Max(half,Mathf.Abs(Vector3.Dot(d,cam.transform.up)),Mathf.Abs(Vector3.Dot(d,cam.transform.right))); } cam.orthographicSize=half*1.06f; File.WriteAllBytes(to+t.part+".png",Shoot(cam,256,256,true));
        }
        RenderSettings.fog=fog;
    }
    [UnityTest,Explicit,Timeout(600000)] public IEnumerator Pictures()
    {
        const string to="D:/CONCLUSION/Checks/Look63/"; Directory.CreateDirectory(to); yield return new WaitForSeconds(3); var hud=Object.FindAnyObjectByType<GameHud>(FindObjectsInactive.Include); var eyes=Object.FindAnyObjectByType<PlayerView>(FindObjectsInactive.Include); eyes.enabled=true;
        var cam=new GameObject("eye").AddComponent<Camera>(); cam.enabled=false; cam.fieldOfView=36; cam.farClipPlane=400; void Take(string n,Vector3 aim,Vector3 off) { cam.transform.position=aim+off; cam.transform.LookAt(aim); File.WriteAllBytes(to+n+".png",Shoot(cam,1280,720)); }
        foreach(var s in sides) { Stand(host.BeforeTailor(s)+host.TailorOf(s).transform.forward*3); yield return new WaitForSeconds(1.2f); var t=host.TailorOf(s).transform; Take("tailor_"+s,t.position+Vector3.up*1.05f,t.forward*4.6f+t.right*1.2f+Vector3.up*.6f); Take("wide_"+s,t.position+Vector3.up*1.2f,t.forward*13+t.right*5+Vector3.up*4); }
        var at=host.BeforeTailor(Side.Host); Stand(at); int[][] sets={new[]{0,4,8,9,10,12,15},new[]{1,6,9,11,13},new[]{2,7,8,9,11,14,15},new[]{3,5,8,9,10},new[]{0,3,5,8,9,10,11,12,13,14,15}}; int q=0;
        foreach(var set in sets) { int code=set.Aggregate(0,Attire63.With); for(int k=0;k<4;k++) code=Attire63.Toned(code,k,(q+k/2)%6); host.Attire.owned=Attire63.All; host.Attire.worn=code; yield return new WaitForSeconds(.8f); var me=host.player.transform; var c=me.position+Vector3.up*1.05f; Take($"me{q}",c,me.forward*3.4f+me.right*1.1f+Vector3.up*.3f); Take($"me{q}b",c,-me.forward*3.4f+me.right*1.1f+Vector3.up*.5f); q++; }
        var doc=Object.FindAnyObjectByType<UIDocument>(); var ui=new RenderTexture(1600,900,24); doc.panelSettings.targetTexture=ui; IEnumerator Snap(string n) { yield return new WaitForSeconds(.7f); RenderTexture.active=ui; GL.Clear(true,true,new Color(.45f,.55f,.4f)); RenderTexture.active=null; for(int j=0;j<3;j++) yield return null; var image=new Texture2D(1600,900,TextureFormat.RGB24,false); RenderTexture.active=ui; image.ReadPixels(new Rect(0,0,1600,900),0,0); image.Apply(); RenderTexture.active=null; File.WriteAllBytes(to+n+".png",image.EncodeToPNG()); }
        host.Attire.owned=1<<0|1<<9; host.Attire.worn=1<<0|1<<9; Purse(1400); hud.OpenAttire(); yield return Snap("ui_open"); var f=typeof(GameHud).GetField("wearTry",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic); f.SetValue(hud,Attire63.With(Attire63.With(Attire63.With(1,4),8),9)); yield return Snap("ui_try"); Stand(at+Vector3.forward*40); yield return Snap("ui_away"); hud.Toggle(GameHud.Panel.Bag); yield return Snap("ui_bag"); hud.Toggle(GameHud.Panel.Quests); yield return Snap("ui_list"); doc.panelSettings.targetTexture=null;
    }
    [UnityTest,Explicit,Timeout(600000)] public IEnumerator Scout()
    {
        yield return new WaitForSeconds(2); var hits=new Collider[32]; var meshes=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(m=>m.bounds.size.x<40 && m.bounds.size.z<40).Select(m=>m.bounds).ToArray(); var posts=Object.FindObjectsByType<NagPost>(FindObjectsSortMode.None).Select(p=>p.transform.position).ToArray();
        foreach(var s in sides)
        {
            var shelf=host.StandOf(s).transform.position; var table=host.TableOf(s).transform.position; var gate=host.Before60(s); string best=null; float least=1e9f; var desks=host.Desks56.Select(d=>d.transform.position).Concat(posts).Concat(Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(h=>h.name.StartsWith("Hail ")).Select(h=>h.position)).Append(table).Append(shelf).ToArray();
            for(float x=-32;x<=32;x+=.75f) for(float z=-32;z<=32;z+=.75f)
            {
                var at=host.land.Rest(gate+new Vector3(x,0,z)); float away=new Vector2(x,z).magnitude; if(away<6 || desks.Any(d=>Vector3.Distance(d,at)<7)) continue;
                float slope=0; for(int a=0;a<8;a++) { var c=at+Quaternion.Euler(0,a*45,0)*Vector3.forward*1.7f; slope=Mathf.Max(slope,Mathf.Abs(host.land.Rest(c).y-at.y)); } if(slope>.2f) continue;
                int n=Physics.OverlapSphereNonAlloc(at+Vector3.up*1.5f,1.35f,hits,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore); if(Enumerable.Range(0,n).Any(i=>!(hits[i] is CharacterController) && !(hits[i] is TerrainCollider))) continue;
                var box=new Bounds(at+Vector3.up*1.3f,new Vector3(3.9f,2.2f,3.9f)); if(meshes.Any(m=>m.Intersects(box))) continue;
                var way=gate-at; way.y=0; var front=host.land.Rest(at+way.normalized*1.9f); if(!NavMesh.SamplePosition(front,out var f,.5f,NavMesh.AllAreas) || !NavMesh.SamplePosition(gate,out var g,2,NavMesh.AllAreas)) continue;
                var path=new NavMeshPath(); if(!NavMesh.CalculatePath(g.position,f.position,NavMesh.AllAreas,path) || path.status!=NavMeshPathStatus.PathComplete) continue; float walk=0; for(int i=1;i<path.corners.Length;i++) walk+=Vector3.Distance(path.corners[i-1],path.corners[i]); if(walk>away*1.6f+3) continue;
                float cost=Mathf.Abs(away-11)+slope*10; if(cost<least) { least=cost; best=string.Format(System.Globalization.CultureInfo.InvariantCulture,"[Side.{0}]=new({1:0.0}f,{2:0.0}f,{3:0}f),",s,at.x,at.z,Mathf.Atan2(way.x,way.z)*Mathf.Rad2Deg)+" away "+away.ToString("0.0"); }
            }
            Debug.Log("TAILOR63 "+(best ?? s+" NONE")); yield return null;
        }
    }
}
#endif
