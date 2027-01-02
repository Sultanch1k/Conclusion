using NUnit.Framework;
using Conclusion.World;
using UnityEngine;
using System.IO;
using UnityEditor.SceneManagement;
public class Boundary39Tests {
 [Test] public void AnimalPositionsAcrossMap(){
 foreach(float x in new[]{-1000f,-814.65f,0f,445.8f,999.99f,1000f}){
 using var ms=new MemoryStream();
 var p=new Look{at=new Vector3(x,27.23f,-x)};
 p.WritePlace(new BinaryWriter(ms));Assert.AreEqual(8,ms.Length);ms.Position=0;
 Assert.Less(Vector3.Distance(p.at,Look.ReadPlace(new BinaryReader(ms)).at),.03f);}}
 [Test] public void SceneReopens(){
 var s=EditorSceneManager.OpenScene("Assets/Preview48/Map48.unity",OpenSceneMode.Additive);
 try{Assert.AreEqual(920,s.rootCount);foreach(var o in s.GetRootGameObjects()){
 if(o.TryGetComponent<MeshFilter>(out var f))Assert.NotNull(f.sharedMesh,o.name);
 if(o.TryGetComponent<Renderer>(out var r))Assert.NotNull(r.sharedMaterial,o.name);}}
 finally{EditorSceneManager.CloseScene(s,true);}
 }
}
