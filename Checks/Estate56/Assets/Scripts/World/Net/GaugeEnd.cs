using UnityEngine;
namespace Conclusion.World {
 [DefaultExecutionOrder(32000)] public sealed class GaugeEnd:MonoBehaviour {
  RenderTexture target;
  HamletServer world;
  Camera eye;
  float next=20;
  string folder;
  void Awake(){folder=Link.Told("-review48");}
  void LateUpdate(){
   Gauge.End();
   if(folder==null)return;
   if(!world)world=FindAnyObjectByType<HamletServer>();
   if(!world||!world.trader||!world.player)return;
   if(!eye){
    var view=world.player.GetComponent<PlayerView>().view;
    if(!view)return;
    eye=new GameObject("Crowd review").AddComponent<Camera>();eye.CopyFrom(view);
    eye.enabled=false;eye.farClipPlane=350;
    var decor=FindAnyObjectByType<Settlement48>();if(decor)decor.eye=eye;
   }
   if(!eye)return;
   if(!target)target=new RenderTexture(1280,720,24);
   eye.targetTexture=target;
   var focus=world.trader.access.position+Vector3.up;
   eye.transform.position=focus+new Vector3(0,14,-22);
   eye.transform.LookAt(focus);
   eye.Render();
   if(Time.unscaledTime<next)return;
   next=Time.unscaledTime+15;
   int inside=0;
   foreach(var m in world.Company)if(m.who){
    var p=eye.WorldToViewportPoint(m.who.position+Vector3.up);
    if(p.z>0&&p.x>0&&p.x<1&&p.y>0&&p.y<1)inside++;
   }
   var old=RenderTexture.active;RenderTexture.active=target;
   var img=new Texture2D(1280,720,TextureFormat.RGB24,false);
   img.ReadPixels(new Rect(0,0,1280,720),0,0);img.Apply();RenderTexture.active=old;
   System.IO.File.WriteAllBytes(folder+"/fair"+(int)Time.unscaledTime+".png",img.EncodeToPNG());
   Destroy(img);Debug.Log($"VIEW48 frustum {inside}/{world.Company.Count} at {focus}");
  }
  void OnDestroy(){if(target){if(eye)eye.targetTexture=null;target.Release();Destroy(target);}}
 }
}

