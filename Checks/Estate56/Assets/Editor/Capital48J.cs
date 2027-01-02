using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.AI;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Conclusion.World;
public static class Capital48J {
 const string Dir="Assets/Stage48/";
 const string Input="D:/CONCLUSION/Checks/B48/Tools/";
 public static void Ship(){Verify();Build48D.Build();}
 public static void Verify(){
 var scene=EditorSceneManager.OpenScene(Dir+"World48J2.unity");
 var plan=JObject.Parse(File.ReadAllText(Input+"Characters/out48j/places.json"));
 var original=JObject.Parse(File.ReadAllText(Input+"World/out48/world.json"))["things"];
 var items=plan["capitals"].SelectMany(c=>c["items"]).ToArray();
 var objects=GameObject.Find("things").transform.Cast<Transform>().ToArray();
 int fixedCount=0;
 foreach(var item in items){
 var old=original[(int)item["replaces"]["index"]];
 var p=new Vector3((float)old["x"],0,(float)old["z"]);
 var g=objects.Where(t=>t.name.Replace("Proxy ","")==(string)old["name"]).OrderBy(t=>Vector3.ProjectOnPlane(t.position-p,Vector3.up).sqrMagnitude).First();
 if(g.gameObject.activeSelf){g.gameObject.SetActive(false);PrefabUtility.RecordPrefabInstancePropertyModifications(g.gameObject);fixedCount++;}
 }
 EditorSceneManager.MarkSceneDirty(scene);
 if(!EditorSceneManager.SaveScene(scene))throw new IOException();
 Debug.Log("HIDDEN48 "+fixedCount);
 }
 public static void Build(){
 var scene=EditorSceneManager.OpenScene(Dir+"World48J.unity");
 var land=Object.FindAnyObjectByType<Lands>();
 var fbx=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Capitals48.fbx");
 var meshes=fbx.GetComponentsInChildren<MeshRenderer>(true).ToDictionary(r=>r.name);
 var parent=GameObject.Find("things").transform;
 var objects=parent.Cast<Transform>().ToArray();
 var pal=JObject.Parse(File.ReadAllText(Input+"Characters/out48j/capitals48.json"));
 var plan=JObject.Parse(File.ReadAllText(Input+"Characters/out48j/places.json"));
 var original=JObject.Parse(File.ReadAllText(Input+"World/out48/world.json"))["things"];
 var items=plan["capitals"].SelectMany(c=>c["items"]).ToArray();
 Material Paint(Material src){
 string k=src.name.Split('.')[0],file=Dir+"J_"+k+".mat";
 var m=AssetDatabase.LoadAssetAtPath<Material>(file);
 if(m)return m;
 if(!ColorUtility.TryParseHtmlString("#"+(string)pal[k],out var c))throw new IOException(k);
 m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.color=c;m.enableInstancing=true;
 AssetDatabase.CreateAsset(m,file);return m;
 }
 foreach(var item in items){
 var old=original[(int)item["replaces"]["index"]];
 string name=(string)item["model"];
 var p=new Vector3((float)old["x"],0,(float)old["z"]);
 var g=objects.Where(t=>t.name.Replace("Proxy ","")==(string)old["name"]).OrderBy(t=>Vector3.ProjectOnPlane(t.position-p,Vector3.up).sqrMagnitude).First();
 if(Vector3.ProjectOnPlane(g.position-p,Vector3.up).magnitude>6)throw new IOException("missing "+item["id"]+" "+g.name+" "+g.position);
 g.gameObject.SetActive(false);PrefabUtility.RecordPrefabInstancePropertyModifications(g.gameObject);g=new GameObject(name).transform;g.SetParent(parent,false);
 var dest=new Vector3((float)item["x"],(float)item["y"],(float)item["z"]);
 g.SetPositionAndRotation(dest,Quaternion.Euler(0,(float)item["turn"],0));
 var group=g.gameObject.AddComponent<LODGroup>();var lods=new LOD[2];
 for(int j=0;j<2;j++){
 var src=meshes[name+(j==0?"":"_LOD1")];
 var child=new GameObject("Detail"+j).transform;child.SetParent(g,false);
 child.gameObject.AddComponent<MeshFilter>();var r=child.gameObject.AddComponent<MeshRenderer>();lods[j]=new LOD(j==0?.09f:.001f,new Renderer[]{r});
 var a=fbx.transform.worldToLocalMatrix*src.transform.localToWorldMatrix;
 child.localPosition=a.GetColumn(3);child.localRotation=a.rotation;child.localScale=a.lossyScale;
 var mesh=src.GetComponent<MeshFilter>().sharedMesh;
 child.GetComponent<MeshFilter>().sharedMesh=mesh;
 child.GetComponent<MeshRenderer>().sharedMaterials=src.sharedMaterials.Select(Paint).ToArray();
 if(j==0){
 var col=child.gameObject.AddComponent<BoxCollider>();col.size=mesh.bounds.size;col.center=mesh.bounds.center;
 Debug.Log($"PALACE {name} {dest} size {col.bounds.size}");
 }
 }
 group.SetLODs(lods);group.RecalculateBounds();
 }
 var surface=land.GetComponent<Unity.AI.Navigation.NavMeshSurface>();surface.RemoveData();surface.navMeshData=null;
 var trunks=new GameObject("BakeTrunks");land.GetComponentInChildren<Forest>().Plant(trunks.transform);
 Physics.SyncTransforms();surface.BuildNavMesh();Object.DestroyImmediate(trunks);
 AssetDatabase.CreateAsset(surface.navMeshData,Dir+"NavCapitalJ.asset");
 int doors=0;
 foreach(var item in items){
 var e=item["entry"];if(e==null||e.Type==JTokenType.Null)continue;
 var door=new Vector3((float)e[0],(float)e[1],(float)e[2]);
 if(NavMesh.SamplePosition(door,out var hit,1,1))doors++;else Debug.Log("BLOCKED48 "+item["id"]);
 }
 Debug.Log($"CAPITAL48 {items.Length} doors {doors}");
 EditorSceneManager.MarkSceneDirty(scene);
 if(!EditorSceneManager.SaveScene(scene,Dir+"World48J2.unity"))throw new IOException();
 WalkAudit48J.Check();
 }
}



