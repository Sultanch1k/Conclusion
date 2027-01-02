#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.TestTools;
using NUnit.Framework;
using Conclusion.World;
public class Visual48Tests:Wire48Base {
 [UnityTest] public IEnumerator RecordViews(){
  if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)Assert.Ignore("Needs graphics");
  var cam=new GameObject("Review48").AddComponent<Camera>();
  cam.farClipPlane=350;
  var rt=cam.targetTexture=new RenderTexture(960,540,24);
  var image=new Texture2D(960,540,TextureFormat.RGB24,false);
  var boat=host.GetComponent<Ferry48>();
  var bath=host.Firms.places.First(f=>f.id=="Banya");
  var door=host.SpotOf(bath);
  var center=host.land.Rest(new Vector3(bath.at.x,0,bath.at.y));
  var facing=(door-center).normalized;
  var decor=Object.FindAnyObjectByType<Settlement48>();decor.eye=cam;
  var square=host.land.Rest(new Vector3(-81.65f,0,69.99f));
  var seats=new[]{"Crown_Seat","Host_Seat","Tsar_Seat","Khan_Seat","Sich_Seat"};
  for(int i=0;i<(GameObject.Find(seats[0])?12:5);i++){
   var focus=i==0?center+Vector3.up:boat.banks[0];
   cam.transform.position=i==0?focus+facing*14+Vector3.up*6:focus+new Vector3(12,11,-19);
   if(i>=2){focus=square;cam.transform.position=focus+(i==2?new Vector3(-11,5,-7):new Vector3(45,34,-52));}
   if(i==4){focus=new Vector3(322,8,24);cam.transform.position=new Vector3(354,6,-13);}
   if(i>=5 && i<10){
    var seat=GameObject.Find(seats[i-5]).transform;
    focus=seat.position+Vector3.up*3;
    cam.transform.position=focus+seat.forward*18-seat.right*6+Vector3.up*5;
    Assert.AreEqual(2,seat.GetComponent<LODGroup>().lodCount);
    Assert.IsNotNull(seat.GetComponentInChildren<BoxCollider>());
   }
   if(i>=10){
    var who=host.folk.First(n=>n.home=="Hetman");
    focus=(i==10?host.Crowned.transform.position:who.transform.position)+Vector3.up;
    var eye=i==10?host.Within(0,10):focus+who.transform.forward*9;
    var body=host.player;body.enabled=false;body.transform.position=eye+Vector3.up*.15f;body.enabled=true;
    cam.transform.position=eye+Vector3.up*4;
   }
   cam.transform.LookAt(focus);
   for(int j=0;j<12;j++)yield return null;
   Assert.AreEqual(15032,decor.Total);Assert.AreEqual(260,decor.Cells);
   Debug.Log($"DECOR VIEW {i} near {decor.Detailed} far {decor.Distant}");
   if(i==2)Assert.Greater(decor.Detailed,0);if(i==3)Assert.Greater(decor.Distant,0);
   var prior=RenderTexture.active;RenderTexture.active=rt;
   image.ReadPixels(new Rect(0,0,960,540),0,0);image.Apply();RenderTexture.active=prior;
   File.WriteAllBytes("D:/CONCLUSION/Checks/K48view-"+i+".png",image.EncodeToPNG());
  }
  cam.targetTexture=null;rt.Release();Object.Destroy(cam.gameObject);Object.Destroy(image);Object.Destroy(rt);
 }
}
#endif
