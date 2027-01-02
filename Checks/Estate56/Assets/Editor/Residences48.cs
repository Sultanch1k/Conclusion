using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using UnityEditor.SceneManagement;
using Conclusion.World;
using System.IO;
using System.Linq;
using System.Collections.Generic;
public static partial class Residences48 {
 const string Dir="Assets/Stage48/";
 static readonly Vector3[] seats={new(-99.2f,0,104.5f),new(-722.2f,0,87.8f),new(609.2f,0,-361.3f),new(24.5f,0,679.9f),new(-66.9f,0,-700.7f)};
 static readonly float[] turns={269,198,312,268,292};
 static readonly string[] groups={"Hetman Scribe Quarter Guard","Castle Reeve Stores Haiduks","Kosh Kurin Forge Drummer","Voivode Prikaz Streltsy Boyar Dyak","OrBey Customs Garrison Murza"};
 static readonly string[] heads={"Богдан Хмельницький","Павло Загорський","Лук’ян","Олексій","Іслам Ґерай"};
 static readonly string[] guards={"Данило Семен Яків Грицько","Стефан Міхал Лесько Андрій","Панько Тиміш","Єфим Єрмолай","Ґазі Джантемір"};
 static readonly float[][] posts={new[]{-98.5f,102.3f,-98.6f,106.7f},new[]{-719.9f,87.7f,-724.1f,89f},new[]{608.2f,-363.3f,611.1f,-360f},new[]{25.2f,677.8f,25.1f,682.2f},new[]{-67.1f,-703f,-65.5f,-698.9f}};
 static readonly float[][] patrols={
 new[]{-95f,91,-83,82,-86,70,-75.2f,50.2f,-95,40,-112,53,-111,70,-105.6f,80.6f},
 new[]{-748.7f,110.5f,-735.3f,88.8f,-719.5f,68.7f,-734.4f,45.5f,-759.7f,48.4f,-774.7f,61.2f,-776.7f,78.8f,-767,92.2f},
 new[]{595.7f,-302.5f,617.9f,-315.5f,623.5f,-340.9f,594,-340.7f,584.4f,-366.5f,562.1f,-354.5f,561.4f,-330,577.4f,-317},
 new[]{-14.1f,733.5f,-2.8f,712,12.5f,694.3f,-10.2f,686.1f,-22.6f,685.2f,-48.7f,679.9f,-55.5f,706.3f,-29.2f,713.1f},
 new[]{-61.9f,-727.3f,-48.6f,-733.5f,-30.5f,-751.1f,-54.7f,-759.7f,-71.3f,-780.5f,-83.8f,-758.2f,-79.8f,-742.4f,-77.6f,-727}
 };
 static Vector2 Flat(Vector3 p)=>new(p.x,p.z);
 static void Fortress(HamletServer host){
 var land=host.land;var royal=Object.FindAnyObjectByType<RoyalCourt>();
 var post=host.farm.war.posts.Single(p=>p.id=="Court");
 var center=new Vector3(-751,0,75);float best=float.MaxValue;Vector3 at=default;Quaternion rot=default;
 var streets=host.GetComponent<Street48>().towns.Take(23).SelectMany(t=>t.nodes).ToArray();
 var obstacles=GameObject.Find("things").transform.Cast<Transform>().Where(t=>t.gameObject.activeSelf&&Vector2.Distance(Flat(t.position),Flat(center))<210).ToArray();
 for(int x=-140;x<=140;x+=4)for(int z=-140;z<=140;z+=4){
 var p=center+new Vector3(x,0,z);float score=new Vector2(x,z).magnitude;
 if(score<52||score>best||land.Height(p)<2)continue;
 if(land.lots.Any(l=>Vector2.Distance(Flat(p),l.at)<50)||streets.Any(n=>Vector2.Distance(Flat(p),Flat(n))<38)||obstacles.Any(t=>Vector2.Distance(Flat(p),Flat(t.position))<40))continue;
 float low=100,high=-100;
 for(int u=-30;u<=30;u+=6)for(int v=-30;v<=30;v+=6){
 float h=land.Height(p+new Vector3(u,0,v));low=Mathf.Min(low,h);high=Mathf.Max(high,h);}
 score+=(high-low)*5;
 if(score>=best||low<1)continue;
 best=score;rot=Quaternion.LookRotation(p-center);at=p;
 }
 if(best==float.MaxValue)throw new IOException("Court plot");
 var terrain=land.ground;var td=Object.Instantiate(terrain.terrainData);
 var org=terrain.transform.position;var sc=td.heightmapScale;
 int ix=Mathf.FloorToInt((at.x-org.x-44)/sc.x),iz=Mathf.FloorToInt((at.z-org.z-44)/sc.z),size=Mathf.CeilToInt(88/sc.x);
 var heights=td.GetHeights(ix,iz,size,size);var level=land.Height(at);
 for(int z=0;z<size;z++)for(int x=0;x<size;x++){
 var local=Quaternion.Inverse(rot)*(new Vector3(org.x+(ix+x)*sc.x,0,org.z+(iz+z)*sc.z)-at);
 float d=Mathf.Max(Mathf.Abs(local.x)-23,Mathf.Abs(local.z)-24);
 heights[z,x]=Mathf.Lerp((level-org.y)/td.size.y,heights[z,x],Mathf.SmoothStep(0,1,d/7));
 }
 td.SetHeights(ix,iz,heights);AssetDatabase.CreateAsset(td,Dir+"CrownGroundK.asset");
 terrain.terrainData=td;terrain.GetComponent<TerrainCollider>().terrainData=td;terrain.Flush();
 var gate=land.Rest(at-rot*Vector3.forward*19.5f);
 royal.transform.SetPositionAndRotation(gate+Vector3.up*.03f,rot);
 var banner=land.Rest(gate-rot*Vector3.forward*host.farm.war.gateBehind);
 post.at=Flat(banner);post.turn=rot.eulerAngles.y+180;
 host.farm.war.royal=Flat(center);
 var flag=Object.FindObjectsByType<PostView>().Single(p=>p.id=="Court").transform.parent;
 flag.SetPositionAndRotation(banner,Quaternion.Euler(0,post.turn,0));
 Debug.Log($"FORT48 gate {gate} banner {banner} king {host.Within(0,20.5f)}");
 var surface=land.GetComponent<Unity.AI.Navigation.NavMeshSurface>();surface.RemoveData();surface.navMeshData=null;
 var trunks=new GameObject("BakeTrunks");land.GetComponentInChildren<Forest>().Plant(trunks.transform);
 Physics.SyncTransforms();surface.BuildNavMesh();Object.DestroyImmediate(trunks);
 AssetDatabase.CreateAsset(surface.navMeshData,Dir+"NavK.asset");
 }
 public static void Build(){
 var scene=EditorSceneManager.OpenScene(Dir+"World48J2.unity");
 var host=Object.FindAnyObjectByType<HamletServer>();
 host.farm=Object.Instantiate(host.farm);AssetDatabase.CreateAsset(host.farm,Dir+"CourtFarmK.asset");
 Fortress(host);
 EditorUtility.SetDirty(host.farm);EditorUtility.SetDirty(host);
 EditorSceneManager.MarkSceneDirty(scene);
 if(!EditorSceneManager.SaveScene(scene,Dir+"CourtBaseK.unity"))throw new IOException();
 }
}

