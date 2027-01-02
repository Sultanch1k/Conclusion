using UnityEngine;
using UnityEngine.Rendering;
using System.IO;
namespace Conclusion.World {
 public sealed class Settlement48:MonoBehaviour {
  public Shape[] near,far;
  public TextAsset map;
  public int Total {get;private set;}
  public int Detailed {get;private set;}
  public int Distant {get;private set;}
  public int Cells {get;private set;}
  struct Batch {public Vector3 center;public float hide,radius;public int start,end;}
  Batch[] groups;
  Matrix4x4[] close,remote;
  int[] types;
  Crowd[] high,low;
  [System.NonSerialized] public Camera eye;
  readonly Plane[] planes=new Plane[6];
  public void Prepare(){
   if(groups!=null)return;
   using var r=new BinaryReader(new MemoryStream(map.bytes));
   Total=r.ReadInt32();groups=new Batch[r.ReadInt32()];Cells=r.ReadInt32();
   close=new Matrix4x4[Total];remote=new Matrix4x4[Total];types=new int[Total];
   high=new Crowd[near.Length];low=new Crowd[near.Length];
   for(int i=0;i<high.Length;i++){high[i]=new Crowd();low[i]=new Crowd();}
   for(int i=0;i<groups.Length;i++){
    int start=r.ReadInt32(),n=r.ReadInt32();
    groups[i]=new Batch{start=start,end=start+n,center=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle()),radius=r.ReadSingle(),hide=r.ReadSingle()};
   }
   for(int i=0;i<Total;i++){
    int k=types[i]=r.ReadInt32();
    var pose=Matrix4x4.TRS(new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle()),Quaternion.Euler(0,r.ReadSingle(),0),Vector3.one);
    close[i]=pose*near[k].lie;remote[i]=pose*far[k].lie;
   }
  }
  public void Select(Camera camera){
   Prepare();
   Detailed=Distant=0;
   GeometryUtility.CalculateFrustumPlanes(camera,planes);
   var p=camera.transform.position;
   foreach(var c in high)c.Clear();foreach(var c in low)c.Clear();
   foreach(var b in groups){
    float distance=(b.center-p).sqrMagnitude;
    float max=b.hide+b.radius;
    if(distance>max*max || !GeometryUtility.TestPlanesAABB(planes,new Bounds(b.center,Vector3.one*(b.radius*2+12))))continue;
    float detail=Mathf.Min(32,b.hide*.45f)+b.radius;
    if(distance<detail*detail){
     Detailed+=b.end-b.start;
     for(int i=b.start;i<b.end;i++)high[types[i]].Add(close[i]);
    }else{
     for(int i=b.start;i<b.end;i++)if(far[types[i]].mesh){Distant++;low[types[i]].Add(remote[i]);}
    }
   }
  }
  void LateUpdate(){
   if(Dedicated.Headless){enabled=false;return;}
   if(!eye || !eye.isActiveAndEnabled)eye=Camera.main;
   if(!eye || !eye.isActiveAndEnabled)return;
   Select(eye);
   var area=new Bounds(eye.transform.position,Vector3.one*2400);
   for(int i=0;i<near.Length;i++){
    high[i].Draw(near[i],ShadowCastingMode.On,area);
    low[i].Draw(far[i],ShadowCastingMode.Off,area);
   }
  }
 }
}

