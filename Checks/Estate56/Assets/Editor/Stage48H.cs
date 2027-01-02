using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Conclusion.World;
using System.Collections.Generic;
public static class Stage48H{
 const string Dir="Assets/Stage48/",src="D:/CONCLUSION/Checks/B48/Tools/World/out48g/";
 public static void Build(){
  var scene=EditorSceneManager.OpenScene(Dir+"World48F.unity");
  var component=new GameObject("Settlement detail 48G").AddComponent<Settlement48>();
  var model=JObject.Parse(File.ReadAllText(src+"models.json"));
  var data=JObject.Parse(File.ReadAllText(src+"decor.json"));
  var names=model.Properties().Select(p=>p.Name).ToArray();
  var village=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Village48.fbx");
  var palette=JObject.Parse(File.ReadAllText(Dir+"village48.json"));
  var cache=new Dictionary<Material,Material>();
  Material Paint(Material source,bool modern){
   if(cache.TryGetValue(source,out var previous))return previous;
   string key=source.name.Split('.')[0];
   if(!modern && source.enableInstancing)return source;
   var path=Dir+"H_"+(modern?"new":"old")+key+"_"+AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(source))+".mat";
   var m=AssetDatabase.LoadAssetAtPath<Material>(path);
   if(!m){
    m=modern?new Material(Shader.Find("Universal Render Pipeline/Lit")):new Material(source);
    if(modern){
     if(!ColorUtility.TryParseHtmlString("#"+(string)palette[key],out var c))throw new IOException("Palette "+key);
     m.color=c;
    }
    m.enableInstancing=true;AssetDatabase.CreateAsset(m,path);
   }
   return cache[source]=m;
  }
  Shape Load(string id,int level){
   bool fresh=(string)model[id]["fbx"]=="Village48";
   var root=fresh?village:AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Village/"+id+".prefab")??AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Village/Folk/"+id+".prefab");
   if(!root)throw new IOException("Missing "+id);
   Renderer r=null;
   if(fresh)r=root.GetComponentsInChildren<MeshRenderer>(true).SingleOrDefault(x=>x.name==(level==0?id:(string)model[id]["far"]));
   else{
    var lod=root.GetComponentInChildren<LODGroup>(true);
    if(lod && lod.lodCount>level)r=lod.GetLODs()[level].renderers.Single();
   }
   if(id=="Cart"){if(level==1)return new Shape();r=root.GetComponentsInChildren<MeshRenderer>(true).Single(x=>x.name=="Cart");}
   if(!r)throw new IOException("Missing LOD "+id+" "+level);
   var mesh=r.GetComponent<MeshFilter>().sharedMesh;
   var materials=r.sharedMaterials.Select(m=>Paint(m,fresh)).ToArray();
   if(materials.Length!=mesh.subMeshCount || !materials.All(m=>m.enableInstancing))throw new IOException("Materials "+id);
   return new Shape{mesh=mesh,materials=materials,lie=root.transform.worldToLocalMatrix*r.transform.localToWorldMatrix};
  }
  component.near=names.Select(n=>Load(n,0)).ToArray();
  component.far=names.Select(n=>Load(n,1)).ToArray();
  var land=Object.FindAnyObjectByType<Lands>();
  var items=(JArray)data["items"];
  float delta=0;
  foreach(var item in items){
   var pos=land.Rest(new Vector3((float)item["x"],0,(float)item["z"]));
   delta=Mathf.Max(delta,Mathf.Abs(pos.y-(float)item["y"]));
   item["y"]=pos.y;
  }
  Debug.Log($"DECOR height correction {delta}");var groups=(JArray)data["groups"];
  int cells=groups.Select(g=>(string)g["cell"]).Distinct().Count();
  string file=Dir+"Settlements48.bytes";
  using(var w=new BinaryWriter(File.Create(file))){
   w.Write(items.Count);w.Write(groups.Count);w.Write(cells);
   int pos=0;
   foreach(var g in groups){
    int i=(int)g["first"],n=(int)g["count"];
    if(i!=pos||n<=0||i+n>items.Count)throw new IOException("group "+i);
    pos+=n;w.Write(i);w.Write(n);w.Write((float)g["x"]);w.Write((float)items[i]["y"]);w.Write((float)g["z"]);w.Write((float)g["radius"]);w.Write((float)g["hide"]);
   }
   if(pos!=items.Count)throw new IOException("coverage");
   foreach(var item in items){
    int k=System.Array.IndexOf(names,(string)item["model"]);if(k<0)throw new IOException("model");
    w.Write(k);foreach(string key in new[]{"x","y","z","turn"})w.Write((float)item[key]);
   }
  }
  AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceSynchronousImport);
  component.map=AssetDatabase.LoadAssetAtPath<TextAsset>(file);
  if(!component.map)throw new IOException(file);
  component.Prepare();
  Debug.Log($"DECOR48 {component.Total} objects {groups.Count} groups {component.Cells} cells {names.Length} pairs");
  EditorSceneManager.MarkSceneDirty(scene);
  if(!EditorSceneManager.SaveScene(scene,Dir+"World48H.unity"))throw new IOException("save");
 }
}



