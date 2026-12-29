using System; using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using Conclusion.World; using Object=UnityEngine.Object;
// Block 43.1, the owner's word: the hetman holds his court at the Sich. Runs after WideScene, may be run again. Only spots and days change, no ground and no paths.
public static partial class FolkArt
{
    public static void SichScene()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        host=Object.FindAnyObjectByType<HamletServer>();
        var sich=GameObject.Find("Sloboda 1648").transform.Find(WideRoot).Find("Sich"); place=sich; spots=sich.Find("Spots");
        foreach(var n in new[]{"Hetman yard","Kosh side 2"}) if(spots.Find(n) is {} old) Object.DestroyImmediate(old.gameObject);
        at.Clear();
        foreach(var s in Object.FindObjectsByType<Standing>(FindObjectsInactive.Include,FindObjectsSortMode.None)) at[s.name]=s;
        var hall=Rest(-327.4f,16); const float yaw=270;
        Vector3 P(float x,float z)=>hall+Quaternion.Euler(0,yaw,0)*new Vector3(x,0,z);
        at["Hetman yard"]=Spot("Hetman yard",Doing.Stand,P(-.9f,-4.6f),yaw+180); at["Kosh side 2"]=Spot("Kosh side 2",Doing.Stand,P(1.9f,-1.15f),yaw+180);
        void Day(string who,params (float from,string spots)[] day)
        {
            var n=host.folk.Single(x=>x && x.called==who);
            n.day=day.Select(d=>new Stint{from=d.from,spots=d.spots.Split('|').Select(s=>at[s]).ToArray()}).ToArray();
            var now=n.day[2].spots[0].transform; n.transform.SetPositionAndRotation(now.position,now.rotation);
            EditorUtility.SetDirty(n); PrefabUtility.RecordPrefabInstancePropertyModifications(n); PrefabUtility.RecordPrefabInstancePropertyModifications(n.transform);
            Debug.Log($"ART {who} {now.name} {now.position}");
        }
        // He receives on the high seat, the ataman of the Sich stands beside him, and he sleeps in the kurin like everybody.
        Day("Богдан Хмельницький",(6,"Hetman yard"),(7.2f,"Kosh throne"),(9,"Kosh throne"),(12.8f,"Hetman yard"),(13.4f,"Kosh throne"),(16,"Hetman yard"),(16.6f,"Kosh throne"),(21.2f,"Kurin bed 2"));
        Day("Лук’ян",(6.2f,"Kosh yard"),(8,"Kosh side"),(9,"Kosh side"),(13,"Kosh table 1"),(14,"Kosh side"),(19.5f,"Kosh table 1"),(21.4f,"Kosh bed 1"));
        Day("Захар",(6.6f,"Kosh yard 2"),(8,"Kosh side 2"),(9,"Kosh side 2"),(12.6f,"Kosh table 2"),(13.6f,"Kosh side 2"),(18.4f,"Kosh work"),(20,"Kosh table 2"),(21.2f,"Kosh bed 2"));
        // In the camp the quartermaster takes over the tent, and he is the one the scribe now talks to.
        Day("Іван Чорнота",(5.7f,"Wagon 1"),(8,"Stores"),(10.4f,"Wagon 2|Cannon 2"),(11.3f,"Talk Bohdan"),(12.5f,"Chornota eats"),(13.4f,"Stores look"),(15.8f,"Hetman table"),(18.7f,"Chornota sits"),(21.6f,"Quarter bed 1"));
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        Debug.Log("ART sich done");
    }
}
