using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Linq;
using Conclusion.World;
public static class Finish48K {
 public static void Build(){
 var scene=EditorSceneManager.OpenScene("Assets/Stage48/World48K.unity");
 var host=Object.FindAnyObjectByType<HamletServer>();
 host.farm.war.muster[0]=new Vector2(-95,91);
 host.farm.war.muster[1]=new Vector2(-735.3f,88.8f);
 
 EditorUtility.SetDirty(host.farm);AssetDatabase.SaveAssets();
 var root=GameObject.Find("Courts 48K").transform;
 int sleepers=0;
 var wood=AssetDatabase.LoadAssetAtPath<Material>("Assets/Stage48/J_WoodDark.mat");
 foreach(var n in host.folk){
 var places=n.day.SelectMany(s=>s.spots).Where(v=>v&&v.transform.parent==root&&v.rest).Distinct();
 foreach(var v in places){
 var part=v.transform.Find("Cube");if(!part)continue;
 if(v.act==Doing.Sleep){
 var side=host.farm.sides.homes.FirstOrDefault(h=>h.id==n.home)?.side??Side.Host;
 var seat=GameObject.Find((side==Side.Free?"Sich":side.ToString())+"_Seat").transform;
 var entry=seat.position+seat.forward*7;
 if(!NavMesh.SamplePosition(host.land.Rest(entry),out var pos,5,1))throw new IOException(n.called);
 v.transform.position=pos.position;
 // Characters go inside the opaque house for the night. The interaction point stays outside.
 v.rest.position=seat.position+Vector3.up*.6f;
 part.gameObject.SetActive(false);sleepers++;
 }else{
 part.localScale=new Vector3(.8f,.09f,.48f);part.localPosition=Vector3.up*.39f;
 for(int k=0;k<2;k++){
 var leg=GameObject.CreatePrimitive(PrimitiveType.Cube);Object.DestroyImmediate(leg.GetComponent<Collider>());
 leg.transform.SetParent(v.transform,false);leg.transform.localPosition=new Vector3(k==0?-.3f:.3f,.18f,0);leg.transform.localScale=new Vector3(.095f,.36f,.42f);
 leg.GetComponent<Renderer>().sharedMaterial=wood;
 }
 }
 }
 }
 Debug.Log("LODGING48 "+sleepers);
 EditorSceneManager.MarkSceneDirty(scene);
 if(!EditorSceneManager.SaveScene(scene))throw new IOException();
 Build48D.Build();
 }
}

