using System; using System.Collections.Generic; using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.AI; using Conclusion.World; using Object=UnityEngine.Object;
// Block 44: something to do in every empty corner. Runs after WideScene and SichScene, may be run again: the camps are made anew, the men stay in the list with their numbers.
public static partial class FolkArt
{
    // The three last steps in one start of the editor.
    public static void RingScene() { WideScene(); SichScene(); CapitalScene(); FirmScene(); LairScene(); }
    public static void MapScene() { CourtScene(); RingScene(); }
    public static void LairScene()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        host=Object.FindAnyObjectByType<HamletServer>();
        var hamlet=GameObject.Find("Sloboda 1648").transform;
        if(hamlet.Find("Holdings") is {} old) Object.DestroyImmediate(old.gameObject);
        var all=new GameObject("Holdings").transform; all.SetParent(hamlet,false);
        var rules=new LairRules();
        foreach(var l in rules.places) if(!l.throne) Camp(l,all);
        // They are the last ones in the list, so making them anew moves nobody else.
        if(hamlet.Find("Rovers") is {} men) { Object.DestroyImmediate(men.gameObject); host.wild=host.wild.Where(w=>w).ToArray(); }
        {
            var pack=new GameObject("Rovers").transform; pack.SetParent(hamlet,false);
            var home=rules.places[0].at; int rank=20;
            Rover Man(string name,Side side,string look,Item weapon,Vector2 at,bool lawless,bool first,string called)
            {
                var r=Enlist<Rover>(name,side,look,weapon,at,rank++,pack); r.lawless=lawless; r.first=first; r.called=called; return r;
            }
            var robbers=new[]{("Robber_Leader",Item.Sabre),("Robber_Axe",Item.Axe),("Robber_Sabre",Item.Sabre),("Robber_Archer",Item.Bow),("Robber_Axe",Item.Axe),("Robber_Hunter",Item.Bow),("Robber_Sabre",Item.Sabre),("Robber_Axe",Item.Axe),("Robber_Hunter",Item.Bow),("Robber_Sabre",Item.Sabre)};
            for(int i=0;i<robbers.Length;i++) Man("Rover "+(i+1),Side.Free,robbers[i].Item1,robbers[i].Item2,home+new Vector2(i%5-2,i/5*1.5f+3),true,i==0,i==0?"Отаман ватаги":"Розбійник");
            foreach(var (side,id,look,chief) in new[]{(Side.Tsar,"ThroneTsar","Folk_Strelets","Folk_Strelets1"),(Side.Khan,"ThroneKhan","Folk_Garrison","Folk_Garrison1"),(Side.Free,"ThroneFree","Folk_Sich","Folk_Sich1")})
            {
                var at=rules.places.First(l=>l.id==id).at;
                for(int i=0;i<7;i++) Man(side+" throne "+(i+1),side,i==0?chief:look+(i%2+1),i==0?Item.Sabre:i%3==2?Item.Bow:i%3==1?Item.Axe:Item.Sabre,at+new Vector2(i%4-1.5f,i/4*1.5f),false,i==0,i==0?"Поборник":"Вартовий");
            }
            var c=Enlist<Carter>("Trade wagon",Side.Free,"Folk_Trader",Item.Count,rules.stops[0],15,pack); c.called="Купець";
            c.GetComponent<NavMeshAgent>().radius=.9f;
            var train=new GameObject("Train").transform; train.SetParent(c.transform,false);
            var horse=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Fauna/Resources/Horse.prefab"),train);
            PrefabUtility.UnpackPrefabInstance(horse,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
            foreach(var m in horse.GetComponentsInChildren<MonoBehaviour>()) Object.DestroyImmediate(m); foreach(var a in horse.GetComponentsInChildren<AudioSource>()) Object.DestroyImmediate(a);
            horse.transform.localPosition=new Vector3(.9f,0,-1.1f);
            var wagon=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Village/Folk/WagonCovered.prefab"),train);
            PrefabUtility.UnpackPrefabInstance(wagon,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
            foreach(var k in wagon.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(k); foreach(var k in wagon.GetComponentsInChildren<NavMeshObstacle>()) Object.DestroyImmediate(k);
            var b=wagon.GetComponentsInChildren<MeshRenderer>().Select(r=>r.bounds).Aggregate((x,y)=>{ x.Encapsulate(y); return x; });
            // The long side goes along the road.
            bool across=b.size.x>b.size.z; wagon.transform.localRotation=Quaternion.Euler(0,across?90:0,0); wagon.transform.localPosition=new Vector3(.9f,0,-2.6f-Mathf.Max(b.size.x,b.size.z)/2);
            c.cart=train; Debug.Log($"ART wagon {b.size} {string.Join(",",wagon.GetComponentsInChildren<Transform>().Select(t=>t.name))}");
        }
        EditorUtility.SetDirty(host);
        Physics.SyncTransforms();
        BuildWorld.Bake(hamlet,Object.FindAnyObjectByType<Forest>());
        // Every holding can be reached from the ring, and the ring is whole.
        bool Way(Vector2 p,Vector2 q,out float gap)
        {
            var path=new NavMeshPath(); bool ok=NavMesh.SamplePosition(Rest(p.x,p.y),out var a,3,NavMesh.AllAreas) & NavMesh.SamplePosition(Rest(q.x,q.y),out var b,3,NavMesh.AllAreas);
            gap=Vector3.Distance(b.position,Rest(q.x,q.y)); return ok && NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete;
        }
        var bends=LairRules.route.SelectMany(r=>r).ToArray();
        foreach(var l in rules.places) { var from=bends.OrderBy(p=>(p-l.at).sqrMagnitude).First(); Debug.Log($"ART hold {l.id} {Way(from,l.at,out float gap)} gap {gap:F2}"); }
        for(int i=0;i<bends.Length;i++) if(!Way(bends[i],bends[(i+1)%bends.Length],out _)) Debug.LogError($"ART broken road {bends[i]} {bends[(i+1)%bends.Length]}");
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        Debug.Log("ART lairs done wild "+host.wild.Length);
    }
    static void Camp(Lair l,Transform all)
    {
        place=new GameObject(l.id).transform; place.SetParent(all,false);
        place.SetPositionAndRotation(Rest(l.at.x,l.at.y),Quaternion.Euler(0,l.turn,0));
        GameObject On(string what,float x,float z,float yaw) { var w=place.TransformPoint(new Vector3(x,0,z)); return Put(what,w.x,w.z,l.turn+yaw); }
        var mast=On("Mast",0,0,0).transform;
        var view=mast.gameObject.AddComponent<LairView>(); view.host=host; view.id=l.id;
        view.flags=new[]{"FlagHost","FlagCrown","FlagFree"}.Select(n=>{ var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Yard+n+".prefab"),mast); g.transform.localPosition=Vector3.up*view.top; g.SetActive(false); return g.transform; }).ToArray();
        On("Campfire",-3.4f,-3.4f,0); On("LogSeat",-3.4f,-5.6f,180); On("LogSeat",-5.6f,-3.4f,270);
        On("Tent",-6.6f,-8,24); On("Tent",5.6f,-8.4f,-20);
        // What the place lives from.
        var own=l.id switch
        {
            "Bor"=>new[]{("Hive",5f,-2f),("Hive",6.4f,-.6f),("Hive",5.2f,1.2f),("Barrels",7.4f,2.8f)},
            "Steppe"=>new[]{("Sacks",5f,-2f),("Pallet",6.6f,.4f),("WagonOpen",7.6f,4f)},
            "Salt"=>new[]{("ClayPit",7f,1f),("Barrels",5f,-3f),("Sacks",5.4f,4.6f)},
            "Forest"=>new[]{("Trestle",5.4f,-1f),("Pallet",6.8f,2f),("Cheval",-7f,3.6f)},
            "Mine"=>new[]{("Anvil",5f,-1.6f),("Barrels",6.6f,.6f),("WagonOpen",7.4f,4.4f)},
            "Grave"=>new[]{("Kegs",5f,-2f),("ScribeChest",5.6f,.4f),("Cheval",-7f,3.6f)},
            "Hills"=>new[]{("TanFrame",5.2f,-1.6f),("TanFrame",6.8f,.8f),("Kegs",5.2f,3.4f)},
            _=>new[]{("Watch",6.6f,-2f),("ArmsRack",3.4f,-3.4f),("Cheval",-6f,6f),("Cheval",6f,6f)}
        };
        foreach(var (what,x,z) in own) On(what,x,z,x>0?-90:60);
    }
}
