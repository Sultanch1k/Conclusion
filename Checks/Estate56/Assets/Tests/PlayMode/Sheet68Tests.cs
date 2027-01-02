#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Block 68: every model of the map on sheets, each one alone, to see which are still raw. Run by hand.
public class Sheet68Tests : Wire48Base
{
    [OneTimeSetUp] public void Before() { HamletServer.Market56Wanted=true; }
    [OneTimeTearDown] public void After() { HamletServer.Market56Wanted=null; }
    // The houses that may stand in for the boxes of the trades: size in their own frame and the side seen from -z and +z. Also what the trades are made of.
    [UnityTest,Explicit,Timeout(900000)] public IEnumerator Fronts()
    {
        const string to="D:/CONCLUSION/Checks/Sheet68/"; yield return new WaitForSeconds(4); var cam=new GameObject("eye").AddComponent<Camera>(); cam.enabled=false; cam.fieldOfView=30; cam.cullingMask=1<<31; cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=new Color(.55f,.62f,.66f); cam.farClipPlane=300; var names=new[]{"Crown_House","Customs","TownHouse","Host_House","Khan_House","Sich_House","Tsar_House","Khata","Komora","Kuznia","Outpost","Manor"}; const int w=300,h=240; var sheet=new Texture2D(w*6,h*4,TextureFormat.RGB24,false); var rt=new RenderTexture(w,h,24){antiAliasing=4}; int i=0;
        foreach(var n in names)
        {
            var r=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).First(x=>x.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh && f.sharedMesh.name==n); var top=r.GetComponentInParent<LODGroup>()?r.GetComponentInParent<LODGroup>().transform:r.transform; var m=top.worldToLocalMatrix*r.transform.localToWorldMatrix; var q=r.GetComponent<MeshFilter>().sharedMesh.bounds; var b=new Bounds(m.MultiplyPoint3x4(q.center),Vector3.zero); for(int z=0;z<8;z++) b.Encapsulate(m.MultiplyPoint3x4(q.center+Vector3.Scale(q.extents,new Vector3((z&1)*2-1,(z&2)-1,(z&4)/2-1)))); Debug.Log($"FRONT {n} top {top.name} parent {top.parent?.name} scale {top.lossyScale} min {b.min:0.0} max {b.max:0.0} kids {top.childCount} comps {string.Join(",",top.GetComponentsInChildren<Component>(true).Select(c=>c.GetType().Name).Distinct())}");
            var g=new GameObject("one"){layer=31}; var at=Matrix4x4.Translate(new Vector3(0,400,0))*m; g.transform.SetPositionAndRotation(at.GetColumn(3),at.rotation); g.transform.localScale=at.lossyScale; g.AddComponent<MeshFilter>().sharedMesh=r.GetComponent<MeshFilter>().sharedMesh; g.AddComponent<MeshRenderer>().sharedMaterials=r.sharedMaterials; var mid=new Vector3(0,400,0)+b.center;
            for(int k=0;k<2;k++) { cam.transform.position=mid+new Vector3(.25f,.3f,k==0?-1:1).normalized*(b.extents.magnitude/Mathf.Sin(15*Mathf.Deg2Rad)); cam.transform.LookAt(mid); cam.targetTexture=rt; cam.Render(); RenderTexture.active=rt; sheet.ReadPixels(new Rect(0,0,w,h),(i%6)*w,(3-i/6)*h); RenderTexture.active=null; cam.targetTexture=null; i++; } Object.DestroyImmediate(g);
        }
        sheet.Apply(); File.WriteAllBytes(to+"fronts.jpg",sheet.EncodeToJPG(90));
        foreach(var p in host.Firms.places) { var place=Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).FirstOrDefault(t=>t.name==p.id && t.Find("Things")); if(!place) { Debug.Log("FRONT no "+p.id); continue; } var c=place.GetComponentsInChildren<BoxCollider>().OrderByDescending(x=>x.size.x*x.size.y*x.size.z).First(); var k=c.transform; Debug.Log($"FRONT firm {p.id} {p.side} turn {p.turn} keeper {(host.NeighbourNamed(p.keeper)?k.InverseTransformPoint(host.NeighbourNamed(p.keeper).transform.position)-c.center:default):0.0} box {c.size:0.0} at {k.TransformPoint(c.center):0.0} yaw {k.eulerAngles.y:0} centre {c.center:0.0} of {c.name}/{k.parent?.name}"); }
    }
    [UnityTest,Explicit,Timeout(900000)] public IEnumerator Sheets()
    {
        const string to="D:/CONCLUSION/Checks/Sheet68/"; Directory.CreateDirectory(to); yield return new WaitForSeconds(4);
        var all=Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Where(r=>r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh && !f.sharedMesh.name.Contains("LOD1") && !f.sharedMesh.name.Contains("_far") && r.bounds.size.magnitude is >.35f and <45).GroupBy(r=>r.GetComponent<MeshFilter>().sharedMesh.name).Select(g=>(name:g.Key,n:g.Count(),r:g.First())).OrderBy(x=>x.name).ToList();
        var cam=new GameObject("eye").AddComponent<Camera>(); cam.enabled=false; cam.fieldOfView=30; cam.cullingMask=1<<31; cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=new Color(.55f,.62f,.66f); cam.nearClipPlane=.02f; cam.farClipPlane=300; const int w=260,h=220,cols=7,rows=5; var rt=new RenderTexture(w,h,24){antiAliasing=4}; var lines=new List<string>();
        for(int page=0;page*cols*rows<all.Count;page++)
        {
            var sheet=new Texture2D(w*cols,h*rows,TextureFormat.RGB24,false);
            for(int i=0;i<cols*rows && page*cols*rows+i<all.Count;i++)
            {
                var (name,n,r)=all[page*cols*rows+i]; var g=new GameObject("one"){layer=31}; g.transform.SetPositionAndRotation(new Vector3(0,400,0),r.transform.rotation); g.transform.localScale=r.transform.lossyScale; g.AddComponent<MeshFilter>().sharedMesh=r.GetComponent<MeshFilter>().sharedMesh; var m=g.AddComponent<MeshRenderer>(); m.sharedMaterials=r.sharedMaterials; var b=m.bounds;
                cam.transform.position=b.center+new Vector3(.75f,.5f,-1).normalized*(b.extents.magnitude/Mathf.Sin(15*Mathf.Deg2Rad)); cam.transform.LookAt(b.center); cam.targetTexture=rt; cam.Render(); RenderTexture.active=rt; sheet.ReadPixels(new Rect(0,0,w,h),(i%cols)*w,(rows-1-i/cols)*h); RenderTexture.active=null; cam.targetTexture=null; Object.DestroyImmediate(g); lines.Add($"{page}:{i/cols+1}.{i%cols+1}\t{name}\t{n}\t{b.size:0.0}");
            }
            sheet.Apply(); File.WriteAllBytes(to+$"s{page:00}.jpg",sheet.EncodeToJPG(88)); Object.Destroy(sheet); yield return null;
        }
        File.WriteAllLines(to+"names.txt",lines);
    }
}
#endif
