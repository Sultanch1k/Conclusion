using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
public class Map48ImportTests {
 [Serializable] public class Spot { public float x,z,turn,size; public float[] gate; public string id; }
 [Serializable] public class Plan { public int half; public Spot[] plots,places,villages,crossings; }
 [Test] public void OpenHands48WorldSpace() {
 var m=JsonUtility.FromJson<Plan>(File.ReadAllText(Path.Combine(Application.dataPath,"../map48.json")));
 Assert.AreEqual(1000,m.half);
 Assert.AreEqual(290,m.plots.Length); Assert.AreEqual(25,m.places.Length);
 Assert.AreEqual(8,m.villages.Length); Assert.AreEqual(10,m.crossings.Length);
 foreach(var group in new[]{m.plots,m.places,m.villages,m.crossings})
 foreach(var p in group) Assert.LessOrEqual(Mathf.Max(Mathf.Abs(p.x),Mathf.Abs(p.z)),m.half,p.id);
 foreach(var p in m.plots) {
 var gate=new Vector3(p.x,0,p.z)+Quaternion.Euler(0,p.turn,0)*Vector3.forward*p.size/2;
 Assert.Less(Vector3.Distance(gate,new Vector3(p.gate[0],0,p.gate[1])),0.05f,p.id);
 }
 Assert.AreEqual(815,m.places[Array.FindIndex(m.places,p=>p.id=="chorny")].z);
 }
}
