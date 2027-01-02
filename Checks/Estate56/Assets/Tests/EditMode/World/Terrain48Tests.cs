using UnityEditor.SceneManagement;
using UnityEngine;
using NUnit.Framework;
using Conclusion.World;
using System.Linq;
public class Terrain48Tests {
 [Test] public void ReopenMappedLand(){
 var scene=EditorSceneManager.OpenScene("Assets/Stage48/Terrain48.unity",OpenSceneMode.Additive);
 try{
 var roots=scene.GetRootGameObjects();
 var l=roots.Single(o=>o.name=="Land48").GetComponent<Lands>();
 Assert.AreEqual(290,l.lots.Length);
 Assert.AreEqual(52,l.places.Length);
 Assert.NotNull(l.ground); Assert.NotNull(l.chart);
 Assert.AreEqual(2049,l.ground.terrainData.heightmapResolution);
 Assert.AreEqual(2080,l.ground.terrainData.size.x);
 Assert.NotNull(l.ground.GetComponent<TerrainCollider>().terrainData);
 Assert.NotNull(l.ground.materialTemplate.GetTexture("_Paint0"));
 Assert.NotNull(l.ground.materialTemplate.GetTexture("_Layers"));
 Assert.AreEqual(2468,roots.Single(o=>o.name=="things").transform.childCount);
 Assert.AreEqual(21,roots.Single(o=>o.name=="props").transform.childCount);
 Assert.AreEqual(10,roots.Single(o=>o.name=="bridges").transform.childCount);
 foreach(var lot in l.lots){
 var p=new Vector3(lot.at.x,0,lot.at.y);
 Assert.True(lot.Holds(p),lot.name);
 Assert.Greater(l.Height(p),-.28f,lot.name);
 }
 }finally{EditorSceneManager.CloseScene(scene,true);}
 }
}
