using System; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using Conclusion.World; using Object=UnityEngine.Object;
// Block 46: residences worthy of a ruler and the places of business by the roads. FirmScene runs after CapitalScene and before LairScene, may be run again.
public static partial class FolkArt
{
    // The Sich is drawn in its old numbers around (-322,6) and stands at (168,-222) with the gate to the west.
    static void Downriver(Transform root) { root.position=new Vector3(-154,0,-216); root.rotation=Quaternion.Euler(0,180,0); }

    static void Dye(float x,float z,Side side)
    {
        // The house in the middle gets the colours of the country: what is red brick there becomes tiles of the sea or dark wood.
        foreach(var r in place.GetComponentsInChildren<House>().OrderBy(h=>(h.transform.position-Rest(x,z)).sqrMagnitude).First().GetComponentsInChildren<MeshRenderer>(true))
        {
            var mats=r.sharedMaterials; bool any=false;
            for(int i=0;i<mats.Length;i++)
            {
                if(!mats[i] || !mats[i].HasProperty("_BaseColor")) continue;
                Color.RGBToHSV(mats[i].GetColor("_BaseColor"),out float h,out float s0,out float v0); if(s0<.35f || h>.075f && h<.93f) continue;
                string file=WideDir+side+"_"+mats[i].name+".mat"; var m=AssetDatabase.LoadAssetAtPath<Material>(file);
                if(!m) { m=new Material(mats[i]); AssetDatabase.CreateAsset(m,file); }
                ColorUtility.TryParseHtmlString(side==Side.Khan?"#2E7F92":"#6E4630",out var c); m.SetColor("_BaseColor",c*Mathf.Lerp(.8f,1.15f,v0)); EditorUtility.SetDirty(m);
                Debug.Log($"ART colour {side} {mats[i].name}"); mats[i]=m; any=true;
            }
            if(any) { r.sharedMaterials=mats; PrefabUtility.RecordPrefabInstancePropertyModifications(r); }
        }
    }

    // Two wings, corner towers and a porch around the house of a ruler. The house itself is 9 by 7, its door looks to -z.
    static void Manor(Bricks b,float x,float z,float yaw,Side side)
    {
        On(b,x,z,yaw);
        var (wall,trim,roof,cloth)=side switch { Side.Tsar=>("A2563A",Lime,Copper,"8A2230"), Side.Khan=>(Lime,"2E7F92","2F8F86","176B74"), _=>(LogC,GoldC,"7A3B2E","9E2A4B") };
        foreach(int s in new[]{-1,1})
        {
            // A wing of two floors with painted windows.
            float mx=s*7.3f;
            b.Box(StoneD,mx,.25f,.3f,5.2f,.5f,5.6f); b.Box(wall,mx,2.9f,.3f,4.8f,5.2f,5.2f); b.Box(trim,mx,3,.3f,5,.2f,5.4f); b.Box(trim,mx,5.5f,.3f,5.2f,.28f,5.6f);
            foreach(float h in new[]{1.8f,4.2f}) for(int i=-1;i<2;i+=2)
            {
                b.Box(trim,mx+i*1.15f,h,-2.34f,1.1f,1.5f,.1f); b.Box(Slit,mx+i*1.15f,h,-2.41f,.72f,1.1f,.06f); b.Box(GoldC,mx+i*1.15f,h+.85f,-2.4f,.4f,.4f,.06f,0,45);
                b.Box(trim,mx+s*2.44f,h,.3f+i*1.2f,.1f,1.5f,1.1f); b.Box(Slit,mx+s*2.5f,h,.3f+i*1.2f,.06f,1.1f,.72f);
            }
            if(side==Side.Khan)
            {
                b.Turned(trim,mx,5.6f,.3f,14,0,(2.2f,0),(2.2f,.6f)); b.Turned(roof,mx,6.2f,.3f,14,0,(2.3f,0),(2.15f,.9f),(1.5f,1.8f),(.6f,2.4f),(0,2.6f)); b.Turned(GoldC,mx,8.7f,.3f,6,0,(.12f,0),(.2f,.2f),(.05f,.5f),(0,1.1f));
                for(int i=-1;i<=1;i++) { b.Turned(Lime,mx+i*1.7f,.5f,-3.3f,8,0,(.2f,0),(.15f,.2f),(.15f,2.3f),(.25f,2.5f)); } b.Box(trim,mx,3.1f,-3,4.6f,.22f,1.2f);
            }
            else if(side==Side.Tsar) { b.Turned(RedC,mx,5.6f,.3f,4,0,(3.9f,0),(2.6f,1.6f),(.5f,3.4f),(0,3.5f)); b.Turned(Lime,mx,8.6f,.3f,8,0,(.5f,0),(.5f,1)); Onion(b,GoldC,mx,9.5f,.3f,.8f); }
            else { b.Turned(roof,mx,5.6f,.3f,4,0,(4.1f,-.1f),(2.4f,1.5f),(.3f,4.4f),(0,4.5f)); b.Box(LogD,mx,10.4f,.3f,.08f,1.4f,.08f); b.Box(cloth,mx+.55f,10.7f,.3f,1,.6f,.04f); }
            b.Solid(mx,2.8f,.3f,5,5.6f,5.5f);
            b.Box(cloth,mx,3,-2.5f,.7f,2.6f,.05f); b.Box(GoldC,mx,3.2f,-2.54f,.34f,.34f,.04f,0,45);
            // The porch: pillars at both sides of the door, nothing in the way.
            b.Turned(side==Side.Host||side==Side.Free?LogD:Lime,s*1.7f,0,-4.2f,8,0,(.34f,0),(.34f,.3f),(.2f,.4f),(.2f,2.7f),(.34f,2.9f)); b.Solid(s*1.7f,1.4f,-4.2f,.4f,2.8f,.4f);
        }
        b.Box(trim,0,3,-4,4.4f,.24f,1.5f); b.Turned(side==Side.Khan?"2F8F86":side==Side.Tsar?Copper:roof,0,3.1f,-4,4,0,(3,0),(1.4f,.6f),(0,1.7f)); b.Turned(GoldC,0,4.7f,-4,6,0,(.1f,0),(.2f,.2f),(0,.7f));
    }

    public static void FirmScene()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        host=Object.FindAnyObjectByType<HamletServer>();
        var hamlet=GameObject.Find("Sloboda 1648").transform;
        if(hamlet.Find("Business") is {} old) Object.DestroyImmediate(old.gameObject);
        host.folk=host.folk.Where(n=>n).ToArray();
        var top=new GameObject("Business").transform; top.SetParent(hamlet,false);
        const string book=WideDir+"FirmMeshes.asset";
        var kept=AssetDatabase.LoadAllAssetsAtPath(book).OfType<Mesh>().ToDictionary(m=>m.name); bool first=kept.Count==0;
        Mesh Keep(Mesh m)
        {
            if(kept.TryGetValue(m.name,out var o)) { EditorUtility.CopySerialized(m,o); Object.DestroyImmediate(m); return o; }
            if(first) { AssetDatabase.CreateAsset(m,book); first=false; } else AssetDatabase.AddObjectToAsset(m,book);
            return m;
        }
        at.Clear(); seats.Clear(); var folk=new List<Neighbour>();
        var looks=new Dictionary<string,(string look,string craft)>
        {
            ["Banya"]=("Folk_GuestWife","лазниця"),["YamTsar"]=("Folk_Guest","ямщик"),["Kavyarnia"]=("Folk_Bazaar","кав’яр"),["Archery"]=("Folk_Garrison2","майстер лука"),["YamKhan"]=("Folk_Herdsman","караванник"),
            ["Fence"]=("Folk_Haiduk1","майстер шаблі"),["Barber"]=("Folk_Scribe","цирульник"),["YamCrown"]=("Folk_Trader","поштмейстер"),["Shynok"]=("Folk_TraderWife","шинкарка"),["Smoke"]=("Folk_KeeperMan","коптильник"),
            ["YamSich"]=("Folk_Sich2","перевізник"),["Bakery"]=("Folk_Brother","проскурник"),["Hunters"]=("Folk_FurrierSon","ловчий"),["YamHost"]=("Folk_Guard2","полковий візник")
        };
        foreach(var f in host.farm.firms.places)
        {
            place=new GameObject(f.id).transform; place.SetParent(top,false); spots=new GameObject("Spots").transform; spots.SetParent(place,false); new GameObject("People").transform.SetParent(place,false);
            var b=new Bricks(new GameObject("Things").transform); b.root.SetParent(place,false);
            var mid=Rest(f.at.x,f.at.y); var q=Quaternion.Euler(0,f.turn,0);
            Vector3 P(float x,float z)=>mid+q*new Vector3(x,0,z);
            GameObject Thing(string what,float x,float z,float yaw=0) { var w=P(x,z); return Put(what,w.x,w.z,f.turn+yaw); }
            void Here(float x=0,float z=0,float yaw=0) { var w=P(x,z); On(b,w.x,w.z,f.turn+yaw); }
            void Flag(float x,float z,string cloth,string sign) { var w=P(x,z); Pennon(b,w.x,w.z,f.turn,cloth,sign,4.6f); }
            // The house of the trade: w wide, d deep, its middle at z=3.
            void Hall(string wall,string trim,float w,float h,float d,string roof,bool flat=false)
            {
                Here(0,3); b.Box(StoneD,0,.2f,0,w+.3f,.4f,d+.3f); b.Box(wall,0,h/2+.2f,0,w,h,d); b.Box(trim,0,h+.2f,0,w+.4f,.24f,d+.4f);
                if(wall==LogC) for(int i=0;i<(int)(h/.45f);i++) b.Box(i%2==0?LogC:LogD,0,.5f+i*.45f,0,w+.1f,.34f,d+.1f);
                b.Box(LogD,0,1.35f,-d/2-.06f,1.4f,2.3f,.12f); b.Box(trim,0,2.6f,-d/2-.08f,1.8f,.2f,.14f);
                foreach(int s in new[]{-1,1}) { b.Box(trim,s*w*.32f,1.75f,-d/2-.06f,1.3f,1.3f,.1f); b.Box(Slit,s*w*.32f,1.75f,-d/2-.12f,.95f,.95f,.06f); b.Box(trim,s*w*.32f,1.75f,-d/2-.15f,.08f,.95f,.04f); }
                if(flat) { foreach(int s in new[]{-1,1}) b.Box(trim,s*(w/2+.05f),h+.5f,0,.25f,.6f,d+.4f); foreach(int s in new[]{-1,1}) b.Box(trim,0,h+.5f,s*(d/2+.05f),w+.4f,.6f,.25f); }
                else
                {
                    // A gable of two slopes.
                    float half=d/2+.6f, rise=half*.85f, len=Mathf.Sqrt(half*half+rise*rise); float tilt=Mathf.Atan2(rise,half)*Mathf.Rad2Deg; var was=b.at;
                    foreach(int s in new[]{-1,1}) { b.at=was*Matrix4x4.TRS(new Vector3(0,h+.3f+rise/2,s*half/2),Quaternion.Euler(s*tilt,0,0),Vector3.one); b.Box(roof,0,0,0,w+1.2f,.2f,len+.1f); }
                    b.at=was; b.Box(LogD,0,h+.35f+rise,0,w+1.3f,.2f,.25f); for(int i=0;i<5;i++) { float k=(i+.5f)/5; foreach(int s in new[]{-1,1}) b.Box(wall,s*(w/2-.1f),h+.3f+rise*k,0,.2f,rise/5+.02f,(1-k)*d); }
                }
                b.Solid(0,h/2,0,w,h+.4f,d); Here();
            }
            void Awning(string cloth,string other,float w,float z) { Here(0,z); for(int i=0;i<8;i++) b.Box(i%2==0?cloth:other,(i-3.5f)*w/8,2.55f,0,w/8,.08f,2.4f); foreach(int s in new[]{-1,1}) { b.Box(LogD,s*w/2,1.25f,-1.1f,.12f,2.5f,.12f); b.Solid(s*w/2,1.2f,-1.1f,.2f,2.4f,.2f); } Here(); }
            void Rail(float x,float z) { Here(x,z); foreach(int s in new[]{-1,1}) b.Box(LogD,s*1.5f,.6f,0,.16f,1.2f,.16f); b.Box(LogC,0,1.1f,0,3.3f,.13f,.13f); b.Box(LogC,0,.4f,-.7f,2.4f,.5f,.6f); b.Box(Water,0,.66f,-.7f,2.2f,.03f,.42f); b.Solid(0,.6f,-.3f,3.3f,1.2f,1); Here(); }
            void Chimney(float x,float z,float h,bool brick) { Here(x,z); b.Box(brick?"9A5540":StoneC,0,h/2,0,.95f,h,.95f); b.Box(StoneD,0,h,0,1.15f,.2f,1.15f); Here(); }
            void Ride(float x,float z,float yaw)
            {
                var horse=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Fauna/Resources/Horse.prefab"),place);
                PrefabUtility.UnpackPrefabInstance(horse,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
                foreach(var m in horse.GetComponentsInChildren<MonoBehaviour>()) Object.DestroyImmediate(m); foreach(var a in horse.GetComponentsInChildren<AudioSource>()) Object.DestroyImmediate(a);
                horse.name="Post horse"; horse.transform.SetPositionAndRotation(P(x,z),Quaternion.Euler(0,f.turn+yaw,0));
            }
            string own=f.side switch{Side.Tsar=>"8A2230",Side.Khan=>"2E7F92",Side.Crown=>"B3283A",_=>"9E2A4B"}, sign=f.side switch{Side.Khan=>"tamga",Side.Free or Side.Host=>"cross",_=>"star"};
            Flag(4.4f,-4.6f,own,sign);
            if(f.station)
            {
                Hall(f.side switch{Side.Khan=>Lime,Side.Crown=>StoneC,_=>LogC},f.side==Side.Khan?"2E7F92":GoldC,7.4f,3,4.2f,f.side==Side.Crown?RedC:Shingle,f.side==Side.Khan);
                Rail(-4.6f,-2.2f); Ride(-4.6f,-.6f,180); Thing(f.id is "YamTsar" or "YamHost"?"WagonOpen":"WagonCovered",5.4f,-.8f,90); Thing("Haystack",-6.4f,1.2f);
                if(f.side==Side.Khan) { var c=P(-6.2f,-5.4f); Camel(b,c.x,c.z,f.turn+60,RedC); } if(f.id=="YamSich") { var c=P(-7.4f,4.6f); Chaika(b,c.x,c.z,f.turn); }
            }
            else switch(f.id)
            {
                case "Banya":
                    Hall(LogC,Lime,8,3.2f,5,Shingle); Chimney(-2.6f,3.8f,7,false); Onion(b,Copper,2.4f,6.4f,3,.7f);
                    Here(5.6f,-.6f); b.Turned(PlankC,0,0,0,12,0,(1.35f,0),(1.5f,1)); b.Turned(LogD,0,.45f,0,12,0,(1.47f,0),(1.5f,.12f)); b.Turned(Water,0,.88f,0,12,0,(1.4f,0),(0,.01f)); b.Solid(0,.5f,0,2.7f,1,2.7f);
                    Here(-5,.4f); for(int i=0;i<3;i++) for(int j=0;j<5-i;j++) b.Turned(LogC,(j-(4-i)/2f)*.42f,.0f+i*.36f,0,7,0,(.2f,0),(.2f,.34f)); b.Solid(0,.5f,0,2.2f,1,.6f); Thing("Barrels",-3.4f,-1.2f); Thing("RoundBench",3.2f,-2.6f); break;
                case "Kavyarnia":
                    Hall(Lime,"2E7F92",7.6f,3.2f,4.6f,Copper,true); Here(0,3); b.Turned("2F8F86",0,3.6f,0,14,0,(1.8f,0),(1.7f,.7f),(1.1f,1.5f),(0,2)); b.Turned(GoldC,0,5.6f,0,6,0,(.08f,0),(.15f,.15f),(0,.8f)); Awning(RedC,Lime,7,-.6f);
                    foreach(int s in new[]{-1,1}) { var r=P(s*3,-2.8f); Rug(b,r.x,r.z,f.turn,2.2f,2.2f,s<0?Wine:Teal,GoldC,Snow); Here(s*3,-2.8f); b.Turned(LogC,0,0,0,10,0,(.35f,0),(.3f,.3f),(.6f,.36f),(.6f,.42f),(0,.42f)); b.Turned(Bronze,0,.42f,0,8,0,(.12f,0),(.15f,.12f),(.06f,.25f),(.09f,.34f)); foreach(int k in new[]{-1,1}) b.Box(k<0?RedC:BlueC,k*.85f,.16f,0,.5f,.22f,.5f); }
                    Here(5.2f,.6f); b.Turned(Bronze,0,.35f,0,10,0,(.3f,0),(.5f,.2f),(.52f,.34f),(0,.34f)); b.Turned("D9643A",0,.66f,0,8,0,(.42f,0),(0,.08f)); b.Solid(0,.4f,0,1,.8f,1); break;
                case "Archery":
                    Hall(Lime,"2E7F92",6,2.8f,3.2f,Copper,true);
                    for(int i=-1;i<2;i++) { Here(-6.4f,-1.4f+i*2.4f,270); foreach(int s in new[]{-1,1}) b.Box(LogD,s*.6f,.7f,.2f,.1f,1.4f,.1f); int n=0; foreach(var (c,r) in new[]{(Snow,.75f),(RedC,.55f),(Snow,.36f),(GoldC,.17f)}) b.Box(c,0,1.25f,-.03f*++n,r*2,r*2,.06f,0,45); b.Solid(0,.9f,.05f,1.3f,1.8f,.3f); }
                    Thing("ArmsRack",3.6f,-.6f); Awning("2E7F92",Lime,5,.2f); break;
                case "Fence":
                    Hall(Lime,GoldC,8.4f,4,5,RedC); Here(0,-1.6f); b.Box(PlankC,0,.06f,0,6.4f,.12f,3); foreach(int s in new[]{-1,1}) b.Box(GoldC,0,.13f,s*1.4f,6.4f,.02f,.1f);
                    foreach(int s in new[]{-1,1}) { var w=P(s*5,.2f); Shields(b,w.x,w.z,f.turn,"B3283A"); } Thing("ArmsRack",-5.4f,-2.6f,60); break;
                case "Barber":
                    Hall(Lime,"4A6E8A",6.4f,3,4,RedC); Awning("B3283A",Lime,5.4f,-.2f); Here(3.6f,-2.4f); for(int i=0;i<10;i++) b.Turned(i%2==0?RedC:Snow,0,i*.24f,0,8,i*20,(.13f,0),(.13f,.24f)); b.Turned(GoldC,0,2.4f,0,8,0,(.2f,0),(.22f,.2f),(0,.35f)); b.Solid(0,1.2f,0,.3f,2.4f,.3f);
                    Here(-1.8f,-2.2f); b.Box(RedC,0,.5f,0,.75f,.16f,.7f); b.Box(LogD,0,.25f,0,.6f,.5f,.55f); b.Box(RedC,0,1,.33f,.75f,.9f,.12f); b.Solid(0,.5f,0,.8f,1,.8f); break;
                case "Shynok":
                    Hall(Lime,"9E2A4B",8.6f,3.2f,5,"C9A15A"); Chimney(2.8f,3.6f,6.6f,true); Thing("Feast",-3.6f,-2.6f,90); Thing("Kegs",4.4f,-.6f); Thing("Barrels",-5.6f,1); { var w=P(5,-2.8f); Kettle(b,w.x,w.z); } break;
                case "Smoke":
                    Hall(LogC,LogD,5,3.4f,4,Shingle); Chimney(0,3.6f,7.2f,false); foreach(int s in new[]{-1,1}) { var w=P(s*4.6f,-1.2f); Fish(b,w.x,w.z,f.turn); } Thing("Barrels",3.2f,.4f); Thing("LogPile",-4.4f,2.4f,90); break;
                case "Bakery":
                    Hall(Lime,Copper,7.2f,3.2f,4.6f,Copper); Chimney(-2.4f,3.8f,6.4f,true); { var w=P(0,3); On(b,w.x,w.z,f.turn); Cross(b,0,5.4f,0); } Thing("ClayOven",-5.4f,-.4f); Thing("Sacks",3.2f,-.8f); Thing("StallFood",4.6f,-1.6f,-20); break;
                case "Hunters":
                    Hall(LogC,GoldC,7.8f,3.2f,4.6f,Shingle); { var w=P(-4.6f,-1.6f); Furs(b,w.x,w.z,f.turn); } Here(0,.62f); foreach(int s in new[]{-1,1}) { Beam(b,White,new(0,3.1f,0),new(s*.5f,3.7f,-.1f),.08f); Beam(b,White,new(s*.5f,3.7f,-.1f),new(s*.45f,4.2f,-.2f),.06f); Beam(b,White,new(s*.3f,3.45f,0),new(s*.75f,3.6f,-.2f),.05f); }
                    Rail(4.8f,-1.6f); Ride(4.8f,0,180); Thing("Campfire",-1.8f,-4.2f); break;
            }
            b.Finish(Keep,f.id); Thing("Lantern",-2.2f,-5.2f);
            var (look,craft)=looks[f.id]; var p1=P(1.1f,-1.9f); var p2=P(.2f,-3.4f);
            Spot(f.id+" a",Doing.Stand,p1,f.turn+180); Spot(f.id+" b",Doing.Stand,p2,f.turn+180);
            folk.Add(Person(f.keeper,craft,look,f.id is "Banya" or "Shynok",f.id,(5,f.id+" a"),(11,f.id+" b"),(14,f.id+" a"),(19,f.id+" b")));
        }
        host.folk=host.folk.Concat(folk).ToArray();
        EditorUtility.SetDirty(host); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        Debug.Log($"ART business {folk.Count} folk {host.folk.Length}");
    }
}
