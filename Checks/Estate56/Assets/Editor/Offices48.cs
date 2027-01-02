using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using UnityEditor.SceneManagement;
using Conclusion.World;
using System.IO;
using System.Linq;
using System.Collections.Generic;
public static partial class Residences48 {
 static void Offices(FarmConfig farm){
 var ranks=farm.ranks.list.ToList();
 // [ПРОПОЗИЦІЯ] Existing compensation and qualifications by responsibility.
 void Add(string id,string name,string who,string home,string man,string basis){
 var template=ranks.Single(k=>k.id==basis);
 ranks.Add(new Rank{id=id,name=name,address=who,home=home,man=man,courses=template.courses.ToArray(),decree=template.decree,pay=template.pay});
 }
 Add("TsarWatch","Стрілецький десятник","пане десятнику","Streltsy","Єрмолай","Sergeant");
 Add("TsarStores","Двірський постачальник","пане постачальнику","Voivode","Борис","Steward");
 Add("TsarClerk","Приказний помічник","пане помічнику","Prikaz","Іларіон","Aide");
 Add("KhanWatch","Десятник брами","пане десятнику","Garrison","Джантемір","Sergeant");
 Add("KhanStores","Постачальник ханського двору","пане постачальнику","OrBey","Мурад","Steward");
 Add("KhanCustoms","Помічник митника","пане помічнику","Customs","Арслан","Aide");
 Add("SichWatch","Курінний десятник","пане десятнику","Kurin","Тиміш","Otaman");
 Add("SichStores","Помічник кошового з постачання","пане помічнику","Kosh","Захар","Steward");
 Add("SichForge","Розпорядник кузні","пане розпоряднику","Forge","Дем’ян","Aide");
 farm.ranks.list=ranks.ToArray();
 farm.sides.homes.Single(h=>h.id=="Kurin").office=new Office{to="куреня",bands=true,beasts=true,goods=new[]{Item.Food,Item.Arrow}};
 farm.sides.homes.Single(h=>h.id=="Forge").office=new Office{to="січового коваля",goods=new[]{Item.Coal,Item.Ingot},letters=true};
 }
 public static void Populate(){
 var scene=EditorSceneManager.OpenScene(Dir+"CourtBaseK.unity");
 var host=Object.FindAnyObjectByType<HamletServer>();
 host.farm=Object.Instantiate(host.farm);Offices(host.farm);
 var map=host.GetComponent<Street48>();var towns=map.towns.ToList();
 var root=new GameObject("Courts 48K").transform;
 var walk=GameObject.Find("Neighbour walks").transform;
 var path=new NavMeshPath();
 Vector3 Ground(Vector3 p){
 if(!NavMesh.SamplePosition(host.land.Rest(p),out var hit,6,1))throw new IOException("Off mesh "+p);return hit.position;
 }
 bool Clear(Vector3 a,Vector3 b)=>NavMesh.CalculatePath(a,b,1,path)&&path.status==NavMeshPathStatus.PathComplete;
 Standing Mark(string label,Vector3 pos,float turn,Doing act=Doing.Stand){
 var go=new GameObject(label);go.transform.SetParent(root);go.transform.SetPositionAndRotation(Ground(pos),Quaternion.Euler(0,turn,0));
 var spot=go.AddComponent<Standing>();spot.act=act;
 if(act is Doing.Sleep or Doing.Dine or Doing.Sit or Doing.Read){
 var seat=GameObject.CreatePrimitive(PrimitiveType.Cube);Object.DestroyImmediate(seat.GetComponent<Collider>());
 seat.transform.SetParent(go.transform,false);seat.transform.localPosition=Vector3.up*.21f;seat.transform.localScale=act==Doing.Sleep?new Vector3(1.9f,.42f,.8f):new Vector3(.65f,.42f,.55f);
 seat.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Dir+"J_Wood.mat")??GameObject.Find("Host_Seat").GetComponentInChildren<MeshRenderer>().sharedMaterial;
 var rest=new GameObject("Rest").transform;rest.SetParent(go.transform,false);rest.localPosition=Vector3.up*.42f;spot.rest=rest;
 }
 return spot;
 }
 int count=0;
 for(int i=0;i<5;i++){
 var direction=Quaternion.Euler(0,turns[i],0);
 var center=Ground(seats[i]);var party=host.folk.Where(n=>groups[i].Split(' ').Contains(n.home)).ToArray();
 var chief=party.Single(n=>n.called==heads[i]);
 var patrol=new Standing[8];var sentries=new Standing[2];
 for(int j=0;j<8;j++){
 var v=patrols[i];patrol[j]=Mark("Patrol "+i+" "+j,new Vector3(v[j*2],0,v[j*2+1]),turns[i]);
 if(j<2)sentries[j]=Mark("Guard "+i+" "+j,new Vector3(posts[i][2*j],0,posts[i][2*j+1]),turns[i]);
 }
 for(int j=0;j<8;j++)if(!Clear(patrol[j].transform.position,patrol[(j+1)%8].transform.position))throw new IOException("Patrol "+i+" "+j);
 var occupied=new List<Vector3>{center,sentries[0].transform.position,sentries[1].transform.position};
 Vector3 Place(float radius){
 for(int trial=0;trial<220;trial++){
 var ray=Quaternion.Euler(0,trial*137+count*17,0)*Vector3.forward;
 if(!NavMesh.SamplePosition(host.land.Rest(center+ray*(radius+trial*.065f)),out var h,1,1)||occupied.Any(x=>(h.position-x).sqrMagnitude<2.6f)||!Clear(center,h.position))continue;
 occupied.Add(h.position);return h.position;
 }
 throw new IOException("No space "+i);
 }
 int patrolIndex=0;
 foreach(var n in party){
 int guard=System.Array.IndexOf(guards[i].Split(' '),n.called);
 var desk=n==chief?Mark("Audience "+(Side)i,center,turns[i]):guard>=0&&guard<2?sentries[guard]:Mark(n.called+" court",Place(4),turns[i]);
 var other=Mark(n.called+" yard",Place(8),turns[i]+180);
 var sites=new Dictionary<Doing,Standing>();
 var visits=n.day.SelectMany(s=>s.spots).Where(v=>v&&v.transform.parent==walk).Distinct().ToArray();
 if(visits.Length!=2)throw new IOException(n.called);
 var a=Place(6);Vector3 b=default;
 for(int j=0;j<30;j++){b=Place(10);if((a-b).sqrMagnitude>36&&Clear(a,b))break;}
 if(!Clear(a,b)||(a-b).sqrMagnitude<30)throw new IOException("Walk "+n.called);
 visits[0].transform.position=a;visits[1].transform.position=b;
 towns.Add(new Street48.Town{nodes=new[]{a,b},roads=new[]{new Street48.Road{a=0,b=1,length=Vector3.Distance(a,b),via=path.corners.Skip(1).SkipLast(1).ToArray()}}});
 for(int j=0;j<n.day.Length;j++){
 var slot=n.day[j];slot.duty=false;
 for(int k=0;k<slot.spots.Length;k++){
 var old=slot.spots[k];if(!old||visits.Contains(old))continue;
 if(old.act==Doing.Sleep||old.act==Doing.Dine||old.act==Doing.Read){
 if(!sites.TryGetValue(old.act,out var place))sites[old.act]=place=Mark(n.called+" "+old.act,Place(11),turns[i],old.act);
 slot.spots[k]=place;
 }else slot.spots[k]=j%3==0&&n!=chief&&guard<0?other:desk;
 }
 n.day[j]=slot;
 }
 if(guard>=0){
 n.patrol48=patrol;n.guardIndex48=patrolIndex++;n.station48=desk;n.country48=(Side)i;
 }else if(n==chief)n.audience48=desk;
 n.transform.SetPositionAndRotation(desk.transform.position,desk.transform.rotation);
 PrefabUtility.RecordPrefabInstancePropertyModifications(n.transform);PrefabUtility.RecordPrefabInstancePropertyModifications(n);
 count++;
 }
 Debug.Log($"SEAT48 {(Side)i} {chief.called} {center} party {party.Length} guards {patrolIndex}");
 }
 map.towns=towns.ToArray();
 AssetDatabase.CreateAsset(host.farm,Dir+"ServiceK.asset");EditorUtility.SetDirty(host);EditorUtility.SetDirty(map);
 EditorSceneManager.MarkSceneDirty(scene);
 if(!EditorSceneManager.SaveScene(scene,Dir+"World48K.unity"))throw new IOException();
 Debug.Log($"OFFICES48 {count} people {host.farm.ranks.list.Length} offices");
 }
}
