#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
// The first inn of every country from the street, as a newcomer sees it, and what its roof is made of.
[Explicit] public sealed class Inn62Look : Wire48Base
{
    [OneTimeSetUp] public void Before() { HamletServer.Market56Wanted=true; }
    [OneTimeTearDown] public void After() { HamletServer.Market56Wanted=null; }
    [UnityTest,Timeout(300000)] public IEnumerator Street()
    {
        yield return new WaitForSeconds(2); var rt=new RenderTexture(1600,900,24); var cam=new GameObject("eye").AddComponent<Camera>(); cam.targetTexture=rt; cam.fieldOfView=60;
        foreach(var s in new[]{Side.Khan,Side.Host,Side.Crown,Side.Free,Side.Tsar})
        {
            var a=host.Registry.FirstInn(s); var g=host.land.Rest(new Vector3(a.gate.x,0,a.gate.y)); var at=host.land.Rest(new Vector3(a.at.x,0,a.at.y)); var off=g-at; off.y=0; off=off.normalized; if(off==Vector3.zero) off=Vector3.back;
            var c=host.Hero.Body; c.enabled=false; c.transform.SetPositionAndRotation(g+off*2+Vector3.up*.1f,Quaternion.LookRotation(-off)); c.enabled=true; Physics.SyncTransforms();
            cam.transform.position=g+off*9+Vector3.up*3.2f; cam.transform.LookAt(at+Vector3.up*2.6f); yield return new WaitForSeconds(3);
            var inn=host.GetComponentsInChildren<Transform>().Concat(Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)).Where(x=>x.name=="Inn").OrderBy(x=>(x.position-at).sqrMagnitude).First();
            Debug.Log($"INN62 {s} {a.id} at {inn.position}\n"+string.Join("\n",inn.GetComponentsInChildren<MeshRenderer>(true).Select(r=>"INNR "+r.name+" on "+r.enabled+r.gameObject.activeInHierarchy+" mesh "+r.GetComponent<MeshFilter>()?.sharedMesh?.name+" v"+r.GetComponent<MeshFilter>()?.sharedMesh?.vertexCount+" "+string.Join(",",r.sharedMaterials.Select(m=>m.name)))));
            var hall=House.All.First(h=>h.transform.IsChildOf(inn)); var top=inn.Find("Roof63"); Assert.NotNull(top,s+" has a roof"); Assert.True(top.GetComponentsInChildren<Renderer>().Any(r=>r.gameObject.activeInHierarchy),"seen from the street");
            c.enabled=false; c.transform.position=hall.transform.position+Vector3.up*.1f; c.enabled=true; Physics.SyncTransforms(); yield return new WaitForSeconds(.6f); House.Look(House.Around(host.player.transform.position),Vector3.forward,1); Assert.AreEqual(hall,House.Within,s+" inside"); Assert.False(top.GetComponentsInChildren<Renderer>(true).Any(r=>r.gameObject.activeInHierarchy),s+": the roof steps aside"); c.enabled=false; c.transform.position=g+off*2+Vector3.up*.1f; c.enabled=true; Physics.SyncTransforms(); yield return new WaitForSeconds(.6f); House.Look(House.Around(host.player.transform.position),Vector3.forward,1);
            for(int i=0;i<10;i++) yield return null; var t=new Texture2D(1600,900,TextureFormat.RGB24,false); RenderTexture.active=rt; t.ReadPixels(new Rect(0,0,1600,900),0,0); t.Apply(); RenderTexture.active=null; Directory.CreateDirectory("D:/CONCLUSION/Checks/Look62"); File.WriteAllBytes("D:/CONCLUSION/Checks/Look62/inn_"+s+".png",t.EncodeToPNG());
        }
    }
}
#endif
