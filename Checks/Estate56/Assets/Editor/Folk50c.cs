using UnityEngine;
using UnityEditor.SceneManagement;
using System.Linq;
using System.IO;
using Conclusion.World;
// Pictures of the places the people of the old map have moved to.
public static class Folk50c {
 public static void Look(){
  EditorSceneManager.OpenScene("Assets/Stage48/World48K.unity");
  var host=Object.FindAnyObjectByType<HamletServer>();var land=host.land;
  var cam=new GameObject("c").AddComponent<Camera>();cam.farClipPlane=900;cam.fieldOfView=55;var rt=new RenderTexture(900,560,24);cam.targetTexture=rt;
  foreach(var g in GameObject.FindGameObjectsWithTag("MainCamera"))g.SetActive(false);
  var sheet=new Texture2D(1800,1680,TextureFormat.RGB24,false);int n=0;
  void Shot(Vector3 from,Vector3 to){cam.transform.position=from;cam.transform.LookAt(to);cam.Render();RenderTexture.active=rt;sheet.ReadPixels(new Rect(0,0,900,560),(n%2)*900,(2-n/2)*560);n++;}
  void Man(string who,float back=11,float up=5){var m=host.folk.First(x=>x&&x.called==who);var v=m.day.SelectMany(s=>s.spots).First(x=>x&&x.act is not (Doing.Sleep or Doing.Stand));m.transform.SetPositionAndRotation(v.transform.position,v.transform.rotation);var p=v.transform.position;Shot(p-v.transform.forward*-back*.6f+v.transform.right*back+Vector3.up*up,p+Vector3.up);}
  Man("Гордій");Man("Лаврін");Man("Мартин");Man("Арслан");
  Shot(host.office.transform.position+new Vector3(9,5,9),host.office.transform.position+Vector3.up);
  var bor=host.GetComponent<Ferry48>().sites.First(s=>s.id=="Hills");var q=land.Rest(new Vector3(bor.at.x,0,bor.at.y));Shot(q+new Vector3(16,8,16),q+Vector3.up);
  sheet.Apply();File.WriteAllBytes("D:/CONCLUSION/Checks/C50/homes.png",sheet.EncodeToPNG());
  var c2=new[]{new Vector3(152,0,32),new Vector3(20,0,320),new Vector3(20,0,-320),new Vector3(158,0,-235)};cam.orthographic=true;cam.orthographicSize=95;rt=new RenderTexture(700,700,24);cam.targetTexture=rt;sheet=new Texture2D(1400,1400,TextureFormat.RGB24,false);
  for(int i=0;i<4;i++){cam.transform.SetPositionAndRotation(c2[i]+Vector3.up*200,Quaternion.Euler(90,0,0));cam.Render();RenderTexture.active=rt;sheet.ReadPixels(new Rect(0,0,700,700),(i%2)*700,(i/2)*700);}
  sheet.Apply();File.WriteAllBytes("D:/CONCLUSION/Checks/C50/tops.png",sheet.EncodeToPNG());Debug.Log("LOOK50");
 }
}
