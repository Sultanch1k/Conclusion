using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using UnityEditor.SceneManagement;
using Conclusion.World;
using System.IO;
using System.Linq;
public static class Court48K {
 public static void Audit(){
 var scene=EditorSceneManager.OpenScene("Assets/Stage48/World48J2.unity");
 var host=Object.FindAnyObjectByType<HamletServer>();
 var royal=Object.FindAnyObjectByType<RoyalCourt>();
 using var f=new StreamWriter("D:/CONCLUSION/Checks/K48.txt");
 void Dump(Transform t){string q="";while(t){q+=t.name+" "+t.position+" / ";t=t.parent;}f.WriteLine(q);}
 Dump(royal.transform);Dump(royal.grille);Dump(royal.bars.transform);
 foreach(var p in Object.FindObjectsByType<PostView>())if(p.id=="Court")Dump(p.transform);
 foreach(var t in GameObject.Find("things").transform.Cast<Transform>().Where(g=>g.name.EndsWith("_Seat")||g.name.EndsWith("_Hall")))f.WriteLine($"{t.name} {t.position} {t.forward}");
 foreach(var n in host.folk){
 f.WriteLine(n.home+" "+n.called+" "+string.Join(" ",n.day.Select(s=>s.spots.FirstOrDefault()?.name+(s.duty?"!":""))));
 }
 foreach(var t in Object.FindObjectsByType<Transform>().Where(t=>t.name.Contains("Court")||t.name.Contains("King")))Dump(t);
 }
}
