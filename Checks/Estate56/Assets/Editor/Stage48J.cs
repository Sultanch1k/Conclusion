using UnityEngine;
using UnityEngine.AI;
using UnityEditor.SceneManagement;
using Conclusion.World;
using System.IO;
using System.Linq;
public static class Stage48J {
 public static void FinalBuild(){Keepers();Build48D.Build();}
 public static void Keepers(){
 var scene=EditorSceneManager.OpenScene("Assets/Stage48/World48J2.unity");
 var host=Object.FindAnyObjectByType<HamletServer>();
 var graph=host.GetComponent<Street48>();
 var walks=graph.towns.Take(75).ToList();
 foreach(var shop in host.Firms.places){
 var npc=host.folk.Single(n=>n.called==shop.keeper);
 var visits=npc.day.SelectMany(s=>s.spots).Where(p=>p&&p.transform.parent&&p.transform.parent.name=="Neighbour walks").ToArray();
 var site=host.GetComponent<Ferry48>().sites.Single(s=>s.id==shop.id);
 var c=host.land.Rest(new Vector3(site.at.x,0,site.at.y)+Quaternion.Euler(0,site.turn,0)*Vector3.back*5);var path=new NavMeshPath();
 bool ok=false;
 for(int k=0;k<384;k++){
 var ray=Quaternion.Euler(0,11*k+site.turn,0)*Vector3.right;
 if(!NavMesh.SamplePosition(c+ray*5,out var a,2.3f,1)||!NavMesh.SamplePosition(c+Quaternion.Euler(0,180+((k/32)%6-3)*34,0)*ray*5,out var b,2.3f,1)||Vector3.Distance(a.position,b.position)<6||!NavMesh.CalculatePath(a.position,b.position,1,path)||path.status!=NavMeshPathStatus.PathComplete||path.corners.Zip(path.corners.Skip(1),Vector3.Distance).Sum()>24)continue;
 visits[0].transform.position=a.position;visits[1].transform.position=b.position;
 foreach(var v in visits)v.transform.forward=Vector3.ProjectOnPlane(c-v.transform.position,Vector3.up);
 walks.Add(new Street48.Town{nodes=new[]{a.position,b.position},roads=new[]{new Street48.Road{a=0,b=1,length=Vector3.Distance(a.position,b.position),via=path.corners.Skip(1).SkipLast(1).ToArray()}}});
 ok=true;break;
 }
 if(!ok)throw new IOException(shop.id);
 }
 graph.towns=walks.ToArray();
 EditorSceneManager.MarkSceneDirty(scene);
 if(!EditorSceneManager.SaveScene(scene))throw new IOException();
 Debug.Log("KEEPERS48 "+host.Firms.places.Length);
 }
 public static void Repair(){
 var scene=EditorSceneManager.OpenScene("Assets/Stage48/World48J.unity");
 var host=Object.FindAnyObjectByType<HamletServer>();
 var root=GameObject.Find("Neighbour walks").transform;
 int count=0;
 foreach(var n in host.folk){
 var a=root.GetChild(2*count).GetComponent<Standing>();
 var b=root.GetChild(2*count+1).GetComponent<Standing>();
 if(!a.name.StartsWith(n.called))throw new IOException(n.called);
 if(!n.day.Any(s=>s.spots.Contains(a))){
 var slots=n.day;
 var idx=Enumerable.Range(0,slots.Length).Where(i=>!slots[i].duty&&slots[i].spots.Any(p=>p&&p.act!=Doing.Sleep)&&slots[i].spots.All(p=>!p||p.act!=Doing.Sleep))
 .OrderByDescending(i=>Mathf.Min(i+1<slots.Length?slots[i+1].from:24,21)-Mathf.Max(6,slots[i].from)).First();
 float start=Mathf.Max(6,slots[idx].from),end=Mathf.Min(21,idx+1<slots.Length?slots[idx+1].from:24);

 float step=Mathf.Min(.8f,(end-start)/4);
 float leave=start+step+(end-start-4*step)*(count%11)/10;

 var back=slots[idx];back.from=leave+2*step;
 var list=slots.ToList();
 list.InsertRange(idx+1,new[]{new Stint{from=leave,spots=new[]{a}},new Stint{from=leave+step,spots=new[]{b}},back});
 n.day=list.ToArray();
 UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(n);
 }
 count++;
 }
 EditorSceneManager.MarkSceneDirty(scene);
 if(!EditorSceneManager.SaveScene(scene))throw new IOException();
 EditorSceneManager.OpenScene(scene.path);
 host=Object.FindAnyObjectByType<HamletServer>();
 Debug.Log("RELOADED48 "+host.folk.Count(n=>n.day.SelectMany(s=>s.spots).Count(p=>p&&p.transform.parent&&p.transform.parent.name=="Neighbour walks")==2));
 }
 public static void Build(){
 var scene=EditorSceneManager.OpenScene("Assets/Stage48/World48I.unity");
 var land=Object.FindAnyObjectByType<Lands>();
 var host=Object.FindAnyObjectByType<HamletServer>();
 var terrain=land.ground;var td=Object.Instantiate(terrain.terrainData);
 var origin=terrain.transform.position;var scale=td.heightmapScale;
 int ix=Mathf.FloorToInt((322-origin.x-40)/scale.x),iz=Mathf.FloorToInt((24-origin.z-40)/scale.z);
 int size=Mathf.CeilToInt(80/scale.x);
 var h=td.GetHeights(ix,iz,size,size);
 for(int z=0;z<size;z++)for(int x=0;x<size;x++){
 float d=Mathf.Max(Mathf.Abs(origin.x+(ix+x)*scale.x-322)-24,Mathf.Abs(origin.z+(iz+z)*scale.z-24)-22);
 h[z,x]=Mathf.Lerp((6.49f-origin.y)/td.size.y,h[z,x],Mathf.SmoothStep(0,1,d/12));
 }
 td.SetHeights(ix,iz,h);UnityEditor.AssetDatabase.CreateAsset(td,"Assets/Stage48/GroundJ.asset");
 terrain.terrainData=td;terrain.GetComponent<TerrainCollider>().terrainData=td;
 terrain.Flush();
 var surface=land.GetComponent<Unity.AI.Navigation.NavMeshSurface>();surface.RemoveData();surface.navMeshData=null;
 var trunks=new GameObject("BakeTrunks");land.GetComponentInChildren<Forest>().Plant(trunks.transform);
 Physics.SyncTransforms();surface.BuildNavMesh();Object.DestroyImmediate(trunks);
 UnityEditor.AssetDatabase.CreateAsset(surface.navMeshData,"Assets/Stage48/NavJ.asset");
 foreach(var a in Object.FindObjectsByType<NavMeshAgent>(FindObjectsInactive.Include,FindObjectsSortMode.None))
 if(NavMesh.SamplePosition(land.Rest(a.transform.position),out var hit,12,a.areaMask))a.transform.position=hit.position;
 var graph=host.GetComponent<Street48>();
 var towns=graph.towns.ToList();
 var root=new GameObject("Neighbour walks").transform;
 int count=0,local=0;
 var path=new NavMeshPath();
 var way=new System.Collections.Generic.List<Vector3>();
 foreach(var n in host.folk){
 var anchor=n.transform.position;
 var slots=n.day;
 var idx=Enumerable.Range(0,slots.Length).Where(i=>!slots[i].duty&&slots[i].spots.Any(p=>p&&p.act!=Doing.Sleep)&&slots[i].spots.All(p=>!p||p.act!=Doing.Sleep))
 .OrderByDescending(i=>Mathf.Min(i+1<slots.Length?slots[i+1].from:24,21)-Mathf.Max(6,slots[i].from)).First();
 float start=Mathf.Max(6,slots[idx].from),end=Mathf.Min(21,idx+1<slots.Length?slots[idx+1].from:24);
 anchor=land.Rest(slots[idx].spots.First(p=>p).transform.position);
 if(!NavMesh.SamplePosition(anchor,out var home,16,1))throw new IOException(n.called);
 anchor=home.position;
 bool Valid(Vector3 a,Vector3 b)=>NavMesh.CalculatePath(a,b,1,path)&&path.status==NavMeshPathStatus.PathComplete&&path.corners.Zip(path.corners.Skip(1),Vector3.Distance).Sum()<55;
 Vector3 first=anchor,last=anchor;
 var points=graph.towns.SelectMany(t=>t.nodes).Where(p=>(anchor-p).sqrMagnitude<900).OrderBy(p=>(anchor-p).sqrMagnitude).ToArray();
 foreach(var p in points) {
 if(!NavMesh.SamplePosition(p,out var a,2,1)||!Valid(anchor,a.position))continue;
 foreach(var q in points.Reverse()){
 if(!NavMesh.SamplePosition(q,out var b,2,1)||!graph.Plan(a.position,b.position,way)||!Valid(a.position,b.position)||!Valid(b.position,anchor))continue;
 first=a.position;last=b.position;break;
 }
 if(first!=last)break;
 }
 if(first==last){
 for(int i=0;i<60;i++){
 var ray=Quaternion.Euler(0,137*i+count*47,0)*Vector3.forward;
 if(!NavMesh.SamplePosition(anchor+ray*(7+i%9),out var a,3,1)||!NavMesh.SamplePosition(anchor-ray*7,out var b,3,1)||Vector3.Distance(a.position,b.position)<6||!Valid(anchor,a.position)||!Valid(b.position,anchor)||!Valid(a.position,b.position))continue;
 first=a.position;last=b.position;
 towns.Add(new Street48.Town{nodes=new[]{first,last},roads=new[]{new Street48.Road{a=0,b=1,length=Vector3.Distance(first,last),via=path.corners.Skip(1).SkipLast(1).ToArray()}}});local++;break;
 }
 }
 if(first==last||end-start<1.6f)throw new IOException($"No walk {n.called} {start} {end}");
 float step=Mathf.Min(.8f,(end-start)/4);
 float leave=start+step+(end-start-4*step)*(count%11)/10;
 Standing Spot(Vector3 p,Vector3 look,Doing act){
 var t=new GameObject(n.called+" "+act).transform;t.SetParent(root);t.position=p;t.forward=Vector3.ProjectOnPlane(look-p,Vector3.up);
 var spot=t.gameObject.AddComponent<Standing>();spot.act=act;return spot;
 }
 var back=slots[idx];back.from=leave+2*step;
 var list=slots.ToList();
 list.InsertRange(idx+1,new[]{new Stint{from=leave,spots=new[]{Spot(first,last,Doing.Stand)}},new Stint{from=leave+step,spots=new[]{Spot(last,first,n.craft.Contains("писар")?Doing.Read:Doing.Stand)}},back});
 n.day=list.ToArray();UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(n);count++;
 }
 graph.towns=towns.ToArray();
 Debug.Log($"J48 walks {count} local {local} court {host.Within(0,20.5f)} ground {land.Height(new Vector3(322,0,24))}");
 EditorSceneManager.MarkSceneDirty(scene);
 if(!EditorSceneManager.SaveScene(scene,"Assets/Stage48/World48J.unity"))throw new IOException();
 }
}


