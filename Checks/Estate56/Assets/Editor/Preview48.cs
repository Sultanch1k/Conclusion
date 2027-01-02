using System;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Linq;
public static class Preview48 {
 [Serializable] public class Layer {public string name,color;public float[] xyz;}
 [Serializable] public class Spot {public string id,kind,name;public float x,z,turn,size,length;}
 [Serializable] public class Data { public Layer[] layers;public Spot[] plots,places,villages,crossings;}
 static T Read<T>(string file)=>JsonUtility.FromJson<T>(File.ReadAllText(Path.Combine(Application.dataPath,"../"+file+".json")));
 const string root="Assets/Preview48/";
 static Material Paint(string key,string hex){
 var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
 ColorUtility.TryParseHtmlString("#"+hex,out var c);mat.color=c;
 AssetDatabase.CreateAsset(mat,root+key+".mat");return mat;}
 static void Box(Spot p,string label,Vector3 scale,Material mat,float y){
 var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=label;
 g.transform.SetPositionAndRotation(new Vector3(p.x,y,p.z),Quaternion.Euler(0,p.turn,0));
 g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=mat;}
 public static void Build(){
 var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
 if(!AssetDatabase.IsValidFolder("Assets/Preview48"))AssetDatabase.CreateFolder("Assets","Preview48");
 foreach(var l in Read<Data>("layers48").layers){
 var g=new GameObject(l.name);var m=new Mesh();var a=l.xyz;
 m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
 m.vertices=Enumerable.Range(0,a.Length/3).Select(i=>new Vector3(a[i*3],a[i*3+1],a[i*3+2])).ToArray();
 m.triangles=Enumerable.Range(0,a.Length/3).ToArray();m.RecalculateNormals();
 AssetDatabase.CreateAsset(m,root+l.name+".asset");g.AddComponent<MeshFilter>().sharedMesh=m;
 g.AddComponent<MeshRenderer>().sharedMaterial=Paint(l.name,l.color);
 if(l.name=="Land"){var ground=g.AddComponent<BoxCollider>();ground.size=new Vector3(2000,1,2000);ground.center=Vector3.down*.5f;}}
 var data=Read<Data>("map48");
 var yard=Paint("Yard","C7AE83");var wall=Paint("Walls","F2E2BD");var roof=Paint("Roof","81462D");
 foreach(var p in data.plots){
 Box(p,p.id,new Vector3(p.size,.1f,p.size),yard,.2f);
 Box(p,"House "+p.id,new Vector3(8,4,6),wall,2.25f);
 Box(p,"Roof "+p.id,new Vector3(9,1,7),roof,4.75f);}
 foreach(var p in data.crossings)Box(p,p.kind,new Vector3(7,.35f,p.length),roof,.4f);
 foreach(var p in data.places.Concat(data.villages))Box(p,p.name,new Vector3(12,9,12),wall,4.6f);
 var cam=new GameObject("Overview").AddComponent<Camera>();cam.orthographic=true;cam.orthographicSize=1050;
 cam.transform.SetPositionAndRotation(Vector3.up*1600,Quaternion.Euler(90,0,0));cam.farClipPlane=2500;
 var sun=new GameObject("Sun").AddComponent<Light>();sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(55,-30,0);
 RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=Color.gray;
 if(!EditorSceneManager.SaveScene(scene,root+"Map48.unity"))throw new IOException();
 AssetDatabase.SaveAssets();Debug.Log("MAP48 saved "+scene.rootCount);}
}

