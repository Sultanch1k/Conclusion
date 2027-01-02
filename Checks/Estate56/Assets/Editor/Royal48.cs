using UnityEngine;
using UnityEditor;
using UnityEngine.AI;
using UnityEditor.SceneManagement;
using System.IO;
using System.Linq;
using Conclusion.World;
public static class Royal48 {
 public static void Build(){
 var scene=EditorSceneManager.OpenScene("Assets/Stage48/World48K.unity");
 var host=Object.FindAnyObjectByType<HamletServer>();
 int i=0;
 foreach(var t in Object.FindObjectsByType<Trooper>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(t=>t.royal||t is King)){
 bool king=t is King;
 var pos=king?host.Within(0,20.5f):host.Within((i%2==0?-1:1)*(2.6f+i/2*2.2f),21-i/2*.9f);
 if(!NavMesh.SamplePosition(pos,out var m,4,1))throw new IOException(t.name);
 t.transform.SetPositionAndRotation(m.position,Quaternion.LookRotation(Vector3.ProjectOnPlane(host.Within(0,0)-pos,Vector3.up)));
 PrefabUtility.RecordPrefabInstancePropertyModifications(t.transform);
 if(!king)i++;
 }
 var root=new GameObject("Estate guard points").transform;
 var watch=new Standing[4+2*host.land.lots.Length];
 System.Array.Copy(host.watch,watch,4);
 for(int j=0;j<host.land.lots.Length;j++){
 var l=host.land.lots[j];
 for(int k=0;k<2;k++){
 var p=l.gate-l.inward*1.6f+new Vector2(-l.inward.y,l.inward.x)*(k==0?-1.4f:1.4f);
 if(!NavMesh.SamplePosition(host.land.Rest(new Vector3(p.x,0,p.y)),out var hit,4,1))throw new IOException(l.name);
 var point=new GameObject("Post "+j+"."+k).AddComponent<Standing>();
 point.transform.SetParent(root);point.transform.position=hit.position;point.transform.forward=new Vector3(-l.inward.x,0,-l.inward.y);
 watch[4+2*j+k]=point;
 }}
 host.watch=watch;EditorUtility.SetDirty(host);PrefabUtility.RecordPrefabInstancePropertyModifications(host);
 EditorSceneManager.MarkSceneDirty(scene);
 if(!EditorSceneManager.SaveScene(scene))throw new IOException();
 Debug.Log($"ROYAL48 king + {i}, watch {watch.Length}");
 WalkAudit48K.Check();
 }
}
