using System; using System.Linq; using System.Collections.Generic; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using Conclusion.World; using Object=UnityEngine.Object;
// Block 45, the owner's word: a capital is full of things, each in the colours of its own land, and the khan looks like a khan. CHECK COPY only.
// -executeMethod FolkArt.CapitalScene, after SichScene and before LairScene (which bakes the paths). May be run again: everything it makes lies under "Capitals".
public static partial class FolkArt
{
    public static void CapitalRing() { CapitalScene(); LairScene(); }
    const string Snow="F4ECDA", Teal="1F7A6A", Wine="8A2230", Leaf1="4F7A3E", Leaf2="3F6A3A", Water="6FB7C4", Rose="C2476A", Iron="4A4E55", Bronze="9A7A3E", White="EDE6D6";

    // A long shape between two points, for poles and arms that lean.
    static void Beam(Bricks b,string c,Vector3 p,Vector3 q,float w)
    {
        var old=b.at; var d=q-p;
        b.at=old*Matrix4x4.TRS((p+q)/2,Quaternion.FromToRotation(Vector3.up,d.normalized),Vector3.one); b.Box(c,0,0,0,w,d.magnitude,w); b.at=old;
    }
    static void Ball(Bricks b,string c,Vector3 p,Vector3 r,float yaw=0)
    {
        var old=b.at; b.at=old*Matrix4x4.TRS(p,Quaternion.Euler(0,yaw,0),r);
        b.Turned(c,0,0,0,10,0,(0,-1),(.6f,-.8f),(.95f,-.32f),(.95f,.32f),(.6f,.8f),(0,1)); b.at=old;
    }
    static void Tree(Bricks b,float x,float z,float h,bool slim)
    {
        On(b,x,z,x*31%90); b.Turned(LogD,0,0,0,7,0,(.16f,0),(.11f,h*.3f));
        if(slim) { b.Turned(Leaf2,0,h*.1f,0,9,0,(.1f,0),(.62f,h*.16f),(.66f,h*.4f),(.36f,h*.7f),(0,h*.92f)); }
        else for(int i=0;i<4;i++) b.Turned(i%2==0?Leaf2:"355C3C",0,h*(.16f+i*.19f),0,9,i*17,(1.55f-i*.33f,0),(0,h*.34f));
        b.Solid(0,1,0,.5f,2,.5f);
    }
    static void Pennon(Bricks b,float x,float z,float yaw,string cloth,string sign,float h=5)
    {
        On(b,x,z,yaw); b.Turned(LogD,0,0,0,7,0,(.2f,0),(.2f,.18f),(.07f,.22f),(.05f,h)); b.Turned(GoldC,0,h,0,6,0,(0,0),(.11f,.12f),(0,.4f));
        b.Box(LogD,0,h-.35f,-.08f,1.25f,.07f,.07f); b.Box(cloth,0,h-1.55f,-.1f,1.1f,2.3f,.04f); foreach(int s in new[]{-1,1}) { b.Box(GoldC,s*.52f,h-1.55f,-.12f,.06f,2.3f,.03f); b.Box(cloth,s*.3f,h-2.8f,-.1f,.34f,.4f,.04f); }
        if(sign=="cross") { b.Box(GoldC,0,h-1.45f,-.13f,.13f,1f,.03f); b.Box(GoldC,0,h-1.25f,-.13f,.6f,.13f,.03f); }
        else if(sign=="tamga") { b.Box(GoldC,0,h-1.1f,-.13f,.72f,.13f,.03f); foreach(int s in new[]{-1,0,1}) b.Box(GoldC,s*.3f,h-1.5f,-.13f,.12f,.8f,.03f); }
        else b.Box(GoldC,0,h-1.4f,-.13f,.5f,.5f,.03f,0,45);
        b.Solid(0,1,0,.3f,2,.3f);
    }
    // The sign of the steppe lords: horse tails under a golden ball.
    static void Bunchuk(Bricks b,float x,float z,string hair)
    {
        On(b,x,z,x*13%360); b.Turned(LogD,0,0,0,7,0,(.22f,0),(.2f,.2f),(.06f,.24f),(.045f,4.6f)); b.Turned(GoldC,0,4.55f,0,8,0,(0,0),(.17f,.16f),(0,.34f)); b.Turned(GoldC,0,4.25f,0,8,0,(.1f,0),(.16f,.1f),(.05f,.2f));
        for(int i=0;i<3;i++) { var d=Quaternion.Euler(0,i*120,0)*Vector3.forward*.13f; b.Turned(i==0?RedC:hair,d.x,3.05f,d.z,6,i*20,(0,0),(.13f,.35f),(.1f,.9f),(.03f,1.25f)); }
        b.Solid(0,1,0,.3f,2,.3f);
    }
    static void Rug(Bricks b,float x,float z,float yaw,float w,float d,string a,string c,string e)
    {
        On(b,x,z,yaw); b.Box(e,0,.025f,0,w,.05f,d); b.Box(a,0,.032f,0,w-.24f,.05f,d-.24f); b.Box(c,0,.038f,0,w-.6f,.05f,d-.6f); b.Box(a,0,.044f,0,w-.85f,.05f,d-.85f);
        for(int i=-1;i<2;i++) { b.Box(e,0,.05f,i*d*.24f,w*.24f,.05f,w*.24f,45); b.Box(c,0,.055f,i*d*.24f,w*.12f,.05f,w*.12f,45); }
        for(float i=-w/2+.06f;i<w/2;i+=.16f) foreach(int s in new[]{-1,1}) b.Box(Snow,i,.02f,s*(d/2+.07f),.05f,.03f,.14f);
    }
    // A low seat with cushions round a table with a tray. Local -z is open.
    static void Divan(Bricks b,float x,float z,float yaw,string cloth,string other)
    {
        Rug(b,x,z,yaw,3.9f,3.1f,other,cloth,GoldC); On(b,x,z,yaw);
        b.Box(LogD,0,.16f,1.15f,3.3f,.32f,.8f); b.Box(cloth,0,.38f,1.15f,3.2f,.14f,.76f); b.Box(LogD,0,.6f,1.56f,3.3f,.75f,.08f);
        for(int i=-2;i<=2;i++) { b.Box(i%2==0?other:Snow,i*.62f,.68f,1.42f,.52f,.42f,.17f,0,i*4); b.Box(GoldC,i*.62f,.68f,1.33f,.1f,.1f,.02f,0,45); }
        foreach(int s in new[]{-1,1}) { b.Box(LogD,s*1.65f,.5f,1.15f,.1f,.42f,.8f); b.Turned(s<0?cloth:other,s*1.2f,.05f,-.55f,10,0,(.3f,0),(.36f,.1f),(.3f,.2f),(0,.22f)); }
        b.Turned(PlankC,0,.05f,.05f,8,0,(.3f,0),(.2f,.26f),(.52f,.3f),(.52f,.36f),(0,.36f)); b.Turned(Bronze,0,.42f,.05f,12,0,(.42f,0),(.45f,.04f),(0,.04f));
        b.Turned(GoldC,-.15f,.46f,.05f,8,0,(.05f,0),(.12f,.09f),(.1f,.17f),(.04f,.24f),(.06f,.33f),(0,.37f)); foreach(int s in new[]{-1,1}) b.Turned(Snow,.12f+s*.07f,.46f,.05f+s*.13f,7,0,(.03f,0),(.05f,.07f),(0,.05f));
        for(int i=0;i<5;i++) Ball(b,i%2==0?"D9843A":RedC,new Vector3(.2f+i%2*.08f,.5f,.2f-i*.05f),Vector3.one*.05f);
        b.Solid(0,.4f,1.3f,3.4f,.8f,.6f); b.Solid(0,.25f,.05f,.9f,.5f,.9f);
    }
    static void Camel(Bricks b,float x,float z,float yaw,string saddle)
    {
        On(b,x,z,yaw); const string f="C29A66", g="A87E4E";
        Ball(b,f,new(0,.62f,0),new(.5f,.52f,1.05f)); Ball(b,g,new(0,1.12f,.42f),new(.24f,.42f,.3f)); Ball(b,g,new(0,1.1f,-.42f),new(.24f,.4f,.3f));
        foreach(int s in new[]{-1,1}) { b.Box(f,s*.36f,.15f,.62f,.2f,.28f,.75f); b.Box(f,s*.4f,.18f,-.55f,.24f,.34f,.85f); b.Box(g,s*.09f,1.99f,1.42f,.05f,.13f,.06f); b.Box(Slit,s*.13f,1.86f,1.62f,.03f,.05f,.05f); }
        Beam(b,f,new(0,.7f,.85f),new(0,.95f,1.4f),.3f); Beam(b,f,new(0,.88f,1.32f),new(0,1.8f,1.42f),.24f); Ball(b,f,new(0,1.84f,1.55f),new(.14f,.15f,.26f)); Ball(b,g,new(0,1.78f,1.8f),new(.1f,.1f,.13f)); Beam(b,g,new(0,.75f,-1),new(0,.25f,-1.22f),.07f);
        b.Box(saddle,0,1.02f,0,1.02f,.09f,.5f); foreach(int s in new[]{-1,1}) { b.Box(saddle,s*.52f,.72f,0,.06f,.65f,.62f); b.Box(GoldC,s*.555f,.55f,0,.03f,.08f,.62f); Ball(b,"8C6A44",new(s*.62f,.6f,-.05f),new(.2f,.32f,.36f)); }
        b.Solid(0,.7f,.1f,1.1f,1.4f,2.4f);
    }
    static void Flowers(Bricks b,float x,float z,float yaw,float w,string bloom,string other,int seed)
    {
        On(b,x,z,yaw); b.Box(StoneC,0,.12f,0,w,.24f,.8f); b.Box("5A4030",0,.2f,0,w-.14f,.1f,.66f); var dice=new System.Random(seed);
        for(float i=-w/2+.2f;i<w/2-.1f;i+=.26f) { float t=(float)dice.NextDouble(), h=.4f+t*.22f; Ball(b,t>.5f?Leaf1:Leaf2,new(i,.34f,(t-.5f)*.3f),new(.17f,.18f,.2f)); Ball(b,t>.35f?bloom:other,new(i+.03f,h+.02f,(t-.5f)*.4f),Vector3.one*.075f); Ball(b,bloom,new(i-.08f,h-.06f,(.5f-t)*.4f),Vector3.one*.06f); }
    }
    static void Shields(Bricks b,float x,float z,float yaw,string cloth)
    {
        On(b,x,z,yaw); foreach(int s in new[]{-1,1}) b.Box(LogD,s*1.1f,.8f,0,.1f,1.6f,.1f); b.Box(LogD,0,1.35f,0,2.4f,.08f,.1f); b.Box(LogD,0,.45f,0,2.4f,.08f,.1f);
        for(int i=-2;i<=2;i++) { Beam(b,PlankC,new(i*.42f,.05f,-.2f),new(i*.42f,2.3f,.12f),.05f); Beam(b,Iron,new(i*.42f,2.28f,.12f),new(i*.42f,2.62f,.17f),.07f); }
        foreach(int s in new[]{-1,1}) { var old=b.at; b.at=old*Matrix4x4.TRS(new(s*.55f,.9f,-.18f),Quaternion.Euler(-90,0,0),Vector3.one); b.Turned(cloth,0,0,0,12,0,(.42f,0),(.36f,.06f),(0,.1f)); b.Turned(GoldC,0,.06f,0,8,0,(.12f,0),(0,.1f)); b.at=old; }
        b.Solid(0,.8f,0,2.4f,1.6f,.5f);
    }
    // A great bell in a frame of beams under a small roof.
    static void Bell(Bricks b,float x,float z,float yaw)
    {
        On(b,x,z,yaw); foreach(int s in new[]{-1,1}) { foreach(int q in new[]{-1,1}) Beam(b,LogD,new(s*1.6f,0,q*.8f),new(s*1.45f,3.1f,0),.24f); b.Box(LogC,s*1.5f,.5f,0,.2f,.2f,1.5f); }
        b.Box(LogD,0,3.1f,0,3.6f,.28f,.3f); b.Turned(Shingle,0,3.3f,0,4,0,(2.5f,-.1f),(.3f,1.1f),(0,1.15f)); Onion(b,GoldC,0,4.3f,0,.34f);
        b.Turned(Bronze,0,.85f,0,16,0,(0,.35f),(.86f,.02f),(.95f,0),(.93f,.18f),(.72f,.62f),(.6f,1.25f),(.42f,1.62f),(0,1.72f)); b.Turned(GoldC,0,1.05f,0,16,0,(.945f,0),(.9f,.1f)); b.Turned(GoldC,0,2,0,16,0,(.66f,0),(.64f,.08f)); b.Box(Iron,0,2.8f,0,.2f,.5f,.2f);
        b.Solid(0,1.5f,0,3.4f,3,1.7f);
    }
    // A covered stair of honour, as before the chambers of the tsar.
    static void Porch(Bricks b,float x,float z,float yaw)
    {
        On(b,x,z,yaw); for(int i=0;i<5;i++) b.Box(i%2==0?StoneC:StoneD,0,.1f+i*.1f,i*.38f,2.5f,.2f+i*.2f,.4f);
        b.Box(StoneD,0,.5f,2.5f,2.7f,1,1.3f); foreach(int s in new[]{-1,1}) for(int i=0;i<2;i++) { b.Turned(i==0?White:RedC,s*1.15f,i==0?0:.9f,i*2.9f+.1f,8,0,(.2f,0),(.2f,.3f),(.12f,.4f),(.24f,1.2f),(.12f,2),(.2f,2.1f),(.2f,3f)); }
        b.Box(GoldC,0,3.75f,1.5f,2.9f,.18f,3.6f); b.Turned(RedC,0,3.85f,1.5f,4,0,(2.35f,0),(1.9f,.6f),(.9f,1.4f),(0,2)); Onion(b,GoldC,0,5.7f,1.5f,.42f); b.Solid(0,1.2f,2.4f,2.6f,2.4f,1.5f); b.Solid(0,.4f,.7f,2.6f,.8f,2);
    }
    static void Furs(Bricks b,float x,float z,float yaw)
    {
        On(b,x,z,yaw); foreach(int s in new[]{-1,1}) { Beam(b,LogD,new(s*1.4f,0,.35f),new(s*1.4f,1.9f,0),.09f); Beam(b,LogD,new(s*1.4f,0,-.35f),new(s*1.4f,1.9f,0),.09f); } b.Box(LogD,0,1.88f,0,3.1f,.08f,.08f);
        var fur=new[]{"6E4A30","A9A39A","B8743C","3E3230","D8CFC0"}; for(int i=0;i<5;i++) { float u=-1.1f+i*.55f; b.Box(fur[i],u,1.35f,-.05f,.36f,.9f,.07f,0,i%2*4-2); Beam(b,fur[i],new(u,.95f,-.05f),new(u+.04f,.55f,-.08f),.1f); }
        b.Solid(0,.9f,0,3,1.8f,.6f);
    }
    // The boat of the Host on its stocks, bundles of reed along the sides.
    static void Chaika(Bricks b,float x,float z,float yaw)
    {
        On(b,x,z,yaw); for(int i=-1;i<2;i++) { b.Box(LogD,0,.2f,i*2.4f,2.4f,.4f,.3f); foreach(int s in new[]{-1,1}) Beam(b,LogD,new(s*1.35f,0,i*2.4f),new(s*.9f,1.1f,i*2.4f),.12f); }
        float Wide(float t)=>1.15f*Mathf.Pow(Mathf.Cos(t*Mathf.PI*.47f),.55f); float Rise(float t)=>t*t*.75f;
        const int n=12; for(int i=0;i<n;i++) { float t0=-1+2f*i/n, t1=-1+2f*(i+1)/n; foreach(int s in new[]{-1,1}) for(int k=0;k<4;k++) { float g=.3f+k*.24f, y=.55f+k*.27f; Vector3 P(float t)=>new(s*Wide(t)*Mathf.Min(1,g+.12f),y+Rise(t),t*4.6f); Beam(b,k%2==0?PlankC:LogC,P(t0),P(t1),k==3?.17f:.2f); if(k==2) Beam(b,"C9B26A",P(t0)+Vector3.right*s*.2f,P(t1)+Vector3.right*s*.2f,.26f); } b.Box(LogC,0,.5f+Rise((t0+t1)/2),(t0+t1)/2*4.6f,Wide((t0+t1)/2)*1.1f,.12f,.8f); }
        for(int i=-2;i<=2;i++) b.Box(PlankC,0,1.25f,i*1.3f,1.9f,.08f,.3f); b.Turned(LogD,0,.6f,.3f,7,0,(.09f,0),(.06f,4.4f)); b.Box(PlankC,0,4.4f,.3f,2.2f,.08f,.08f); b.Turned(Snow,0,4.1f,.3f,8,0,(.05f,0),(.2f,.12f),(.2f,.3f),(.05f,.42f));
        foreach(int s in new[]{-1,1}) Beam(b,PlankC,new(s*.6f,1.35f,-1.5f),new(s*2.3f,.4f,-2.3f),.07f); b.Solid(0,.9f,0,2.5f,1.8f,8.6f);
    }
    static void Fish(Bricks b,float x,float z,float yaw)
    {
        On(b,x,z,yaw); foreach(int s in new[]{-1,1}) { Beam(b,LogD,new(s*1.6f,0,.4f),new(s*1.6f,2,0),.09f); Beam(b,LogD,new(s*1.6f,0,-.4f),new(s*1.6f,2,0),.09f); } foreach(float h in new[]{1.95f,1.35f}) { b.Box(LogC,0,h,0,3.5f,.06f,.06f); for(int i=0;i<9;i++) { float u=-1.35f+i*.34f; Ball(b,i%2==0?"A9A08C":"C2B08A",new(u,h-.27f,0),new(.045f,.2f,.09f)); b.Box("8C8472",u,h-.5f,0,.02f,.12f,.14f); } }
        b.Solid(0,.9f,0,3.4f,1.8f,.6f);
    }
    static void Kettle(Bricks b,float x,float z)
    {
        On(b,x,z,20); for(int i=0;i<3;i++) { var d=Quaternion.Euler(0,i*120,0)*Vector3.forward*.95f; Beam(b,LogD,d,new Vector3(0,2.1f,0)-d*.08f,.08f); } b.Box(Iron,0,1.6f,0,.03f,.9f,.03f);
        b.Turned(Iron,0,.55f,0,12,0,(0,0),(.36f,.08f),(.5f,.32f),(.46f,.58f),(.42f,.58f),(.4f,.46f),(0,.46f)); b.Turned("C98A3C",0,1.02f,0,10,0,(.4f,0),(0,.01f)); for(int i=0;i<8;i++) { var d=Quaternion.Euler(0,i*45,0)*Vector3.forward*.62f; Ball(b,StoneD,d+Vector3.up*.08f,new(.17f,.13f,.15f),i*30); }
        for(int i=0;i<4;i++) Beam(b,LogD,Quaternion.Euler(0,i*45,0)*Vector3.forward*.5f+Vector3.up*.08f,Quaternion.Euler(0,i*45+180,0)*Vector3.forward*.5f+Vector3.up*.14f,.11f); b.Turned("F0912E",0,.1f,0,6,0,(.26f,0),(.18f,.2f),(0,.42f)); b.Solid(0,.6f,0,1.3f,1.2f,1.3f);
    }
    // A figure of armour on a stand.
    static void Knight(Bricks b,float x,float y,float z,float yaw,Transform root)
    {
        b.at=Matrix4x4.TRS(root.TransformPoint(new(x,y,z)),root.rotation*Quaternion.Euler(0,yaw,0),Vector3.one);
        b.Box(StoneC,0,.22f,0,.8f,.44f,.8f); foreach(int s in new[]{-1,1}) { b.Turned("8E959E",s*.14f,.44f,0,8,0,(.12f,0),(.09f,.1f),(.1f,.45f),(.13f,.75f)); Ball(b,"A9B0B8",new(s*.32f,1.82f,0),new(.15f,.14f,.16f)); Beam(b,"8E959E",new(s*.36f,1.75f,0),new(s*.33f,1.25f,-.14f),.13f); b.Box(White,s*.24f,1.6f,.26f,.1f,1.3f,.07f,0,s*-14); }
        b.Turned("A9B0B8",0,1.15f,0,10,0,(.24f,0),(.21f,.15f),(.29f,.5f),(.24f,.72f),(.1f,.8f)); b.Turned("8E959E",0,1.95f,0,10,0,(.12f,0),(.17f,.12f),(.16f,.28f),(0,.4f)); b.Box(Slit,0,2.1f,-.15f,.2f,.03f,.05f); Ball(b,RedC,new(0,2.45f,.06f),new(.06f,.18f,.14f)); b.Box(GoldC,0,1.5f,-.27f,.14f,.14f,.03f,0,45);
        Beam(b,LogD,new(.42f,.44f,-.2f),new(.42f,3,-.2f),.05f); Beam(b,"A9B0B8",new(.42f,3,-.2f),new(.42f,3.35f,-.2f),.08f); b.Solid(0,1,0,.8f,2,.8f);
    }
    static void On(GameObject man,HumanBodyBones bone,string name,Vector3 off,Func<Mesh,Mesh> keep,Action<Bricks> shape)
    {
        var t=man.GetComponent<VillagerPose>().animator.GetBoneTransform(bone); if(t.Find(name) is {} was) Object.DestroyImmediate(was.gameObject);
        var g=new GameObject(name).transform; g.position=t.position+man.transform.rotation*off; g.rotation=man.transform.rotation;
        var b=new Bricks(g); shape(b); b.Finish(keep,name); foreach(Transform x in g.GetComponentsInChildren<Transform>()) x.gameObject.isStatic=false; g.SetParent(t,true);
    }

    public static void CapitalScene()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainWorld.unity");
        host=Object.FindAnyObjectByType<HamletServer>();
        var hamlet=GameObject.Find("Sloboda 1648").transform;
        if(hamlet.Find("Capitals") is {} old) Object.DestroyImmediate(old.gameObject);
        host.folk=host.folk.Where(n=>n).ToArray(); host.sites=host.sites.Where(s=>s).ToArray();
        var top=new GameObject("Capitals").transform; top.SetParent(hamlet,false);
        const string book=WideDir+"CapitalMeshes.asset";
        var kept=AssetDatabase.LoadAllAssetsAtPath(book).OfType<Mesh>().ToDictionary(m=>m.name); bool first=kept.Count==0;
        Mesh Keep(Mesh m)
        {
            if(kept.TryGetValue(m.name,out var o)) { EditorUtility.CopySerialized(m,o); Object.DestroyImmediate(m); return o; }
            if(first) { AssetDatabase.CreateAsset(m,book); first=false; } else AssetDatabase.AddObjectToAsset(m,book);
            return m;
        }
        at.Clear(); seats.Clear(); var folk=new List<Neighbour>();
        void Begin(string name) { place=new GameObject(name).transform; place.SetParent(top,false); spots=new GameObject("Spots").transform; spots.SetParent(place,false); new GameObject("People").transform.SetParent(place,false); }
        Bricks Heap() { var b=new Bricks(new GameObject("Things").transform); b.root.SetParent(place,false); return b; }
        // Somebody who belongs to the court: two places by day, one for the evening. They keep no house of their own.
        void Courtier(string name,string craft,string look,string id,bool feminine,(Doing act,float x,float z,float yaw) a,(Doing act,float x,float z,float yaw) c)
        {
            // A talk or a book needs its other side; here they only stand.
            Doing Plain(Doing d)=>d is Doing.Talk or Doing.Read or Doing.Sit or Doing.Dine or Doing.Sleep?Doing.Stand:d;
            Spot(id+" a",Plain(a.act),new(a.x,0,a.z),a.yaw); Spot(id+" b",Plain(c.act),new(c.x,0,c.z),c.yaw);
            folk.Add(Person(name,craft,look,feminine,id,(5,id+" a"),(11.5f,id+" b"),(13,id+" a"),(18.5f,id+" b")));
        }
        // ------------------------------------------------ Putyvl: crimson and gold, spruces, a great bell, cannon at the gate
        {
            Begin("Tsar"); var b=Heap();
            On(b,0,313.5f,0); b.Box(GoldC,0,.02f,0,2.9f,.04f,25); b.Box(Wine,0,.03f,0,2.5f,.05f,25);
            for(int i=0;i<4;i++) foreach(int s in new[]{-1,1}) Pennon(b,s*3.9f,300+i*5.6f,0,i%2==0?Wine:"B62F2C",i%2==0?"cross":"star");
            Bell(b,17.5f,322,20); Porch(b,-5.4f,334.6f,0); Furs(b,-11.5f,311.6f,75); Furs(b,11.8f,311.2f,285);
            foreach(var (x,z,h) in new[]{(-29f,300f,7f),(-26f,303.5f,5.6f),(29f,300.5f,7.4f),(26f,304f,5.8f),(29f,326f,7f),(-30f,342f,7.4f),(30f,342.5f,7f),(-29.5f,314f,6.2f),(28.6f,317f,6f)}) Tree(b,x,z,h,false);
            Shields(b,24.2f,328,300,RedC); Shields(b,12.2f,299,0,RedC); Flowers(b,-4.9f,328.2f,90,2.6f,RedC,GoldC,3); Flowers(b,4.9f,328.2f,90,2.6f,RedC,GoldC,4);
            // The shrine by the road with its lights.
            On(b,-9.4f,327.6f,0); b.Box(LogD,0,.5f,0,1.1f,1,.6f); b.Box(LogC,0,1.7f,.1f,1.2f,1.5f,.3f); b.Box(GoldC,0,1.7f,-.07f,.9f,1.15f,.04f); b.Box("6B3A2A",0,1.68f,-.1f,.6f,.85f,.03f); b.Turned(GoldC,0,1.8f,-.12f,8,0,(.13f,0),(.13f,.03f),(0,.03f)); b.Turned(RedC,0,2.5f,.1f,4,0,(1,0),(.6f,.35f),(0,.95f)); Onion(b,GoldC,0,3.3f,.1f,.2f); for(int i=-2;i<=2;i++) { b.Turned(Snow,i*.2f,1,-.18f,6,0,(.03f,0),(.03f,.2f)); b.Turned("F0912E",i*.2f,1.2f,-.18f,5,0,(.02f,0),(.03f,.03f),(0,.1f)); } b.Solid(0,1,0,1.2f,2,.6f);
            b.Finish(Keep,"Tsar"); foreach(int s in new[]{-1,1}) { Put("Cannon",s*7.4f,299.6f,180); Put("Shot",s*8.9f,300.4f,0); } Put("Kegs",13.6f,303,30); Put("Feast",24.6f,322.4f,90);
            Courtier("Борис","боярин думи","Folk_Voivode","Boyar",false,(Doing.Talk,-3,327.4f,60),(Doing.Stand,15,319.5f,200)); Courtier("Іларіон","дяк посольських справ","Folk_Clerk","Dyak",false,(Doing.Talk,-1.9f,328,240),(Doing.Read,-9.4f,326,0)); Courtier("Степанида","золотошвейка","Folk_GuestWife","Gold",true,(Doing.Tend,-10.2f,311.3f,255),(Doing.Stand,-7.4f,319.4f,270));
        }
        // ------------------------------------------------ Or Qapi: marble and turquoise, water, roses, carpets, horse tails, camels
        {
            Begin("Khan"); var b=Heap();
            On(b,22,-319.4f,0); b.Turned(StoneC,0,0,0,8,0,(2.2f,0),(2.2f,.14f),(1.9f,.14f)); b.Turned(White,0,.1f,0,8,0,(1.75f,0),(1.85f,.5f),(1.6f,.5f),(1.55f,.3f)); b.Turned(Water,0,.42f,0,8,0,(1.6f,0),(0,.01f)); b.Turned(White,0,.3f,0,10,0,(.3f,0),(.18f,.5f),(.2f,.75f),(.85f,.98f),(.88f,1.06f),(.75f,1.04f)); b.Turned(Water,0,1.33f,0,10,0,(.76f,0),(0,.01f)); b.Turned(White,0,1.3f,0,8,0,(.12f,0),(.08f,.4f),(.36f,.56f),(.38f,.62f),(0,.6f)); b.Turned(GoldC,0,1.9f,0,6,0,(0,0),(.1f,.12f),(0,.32f));
            for(int i=0;i<8;i++) { var d=Quaternion.Euler(0,i*45+22.5f,0)*Vector3.forward; Beam(b,Water,d*.84f+Vector3.up*1.33f,d*1.25f+Vector3.up*.44f,.04f); var q=Quaternion.Euler(0,i*45,0)*Vector3.forward*1.72f; b.Box(BlueC,q.x,.4f,q.z,.26f,.26f,.26f,i*45,45); } b.Solid(0,.5f,0,3.2f,1,3.2f); b.Solid(0,.5f,0,3.2f,1,3.2f,45);
            Rug(b,22,-325,0,2.6f,4.6f,RedC,Teal,GoldC);
            Divan(b,15.6f,-327.6f,180,Teal,RedC); Divan(b,28.6f,-327.6f,180,Wine,BlueC);
            foreach(int s in new[]{-1,1}) { Bunchuk(b,22+s*3.7f,-327.4f,Snow); Bunchuk(b,22+s*3.9f,-324.4f,"3A302C"); Pennon(b,22+s*4.2f,-300.6f,180,Teal,"tamga",5.4f); Pennon(b,22+s*4.6f,-314,180,"2E7F92","tamga",4.8f); Tree(b,22+s*6.6f,-303.4f,6.6f,true); Tree(b,22+s*6.2f,-308.4f,5.8f,true); Tree(b,22+s*10.4f,-333.4f,6.4f,true); Flowers(b,22+s*3.4f,-319.4f,90,3,Rose,Snow,20+s); Flowers(b,22+s*5.4f,-305.8f,90,2.6f,Rose,"E8A0B4",30+s); }
            // The bazaar: rugs on the ground and on lines, brass, spice.
            Rug(b,10.6f,-318.6f,90,1.5f,2.5f,Wine,GoldC,Snow); Rug(b,33.4f,-315.8f,80,1.5f,2.5f,BlueC,RedC,Snow); Rug(b,33.6f,-319.4f,96,1.4f,2.3f,"B5652E",Teal,Snow);
            On(b,36,-319,270); foreach(int s in new[]{-1,1}) b.Box(LogD,s*2,1.15f,0,.1f,2.3f,.1f); b.Box(LogD,0,2.25f,0,4.2f,.08f,.08f); for(int i=0;i<3;i++) { float u=-1.3f+i*1.3f; string a=new[]{RedC,Teal,"B5652E"}[i]; b.Box(a,u,1.35f,-.05f,1.1f,1.7f,.05f); foreach(int s in new[]{-1,1}) b.Box(GoldC,u+s*.46f,1.35f,-.08f,.06f,1.7f,.02f); for(int k=0;k<3;k++) b.Box(k%2==0?Snow:GoldC,u,.9f+k*.46f,-.08f,.28f,.28f,.03f,0,45); } b.Solid(0,1.1f,0,4.2f,2.2f,.3f);
            On(b,10.4f,-314.4f,90); b.Box(PlankC,0,.35f,0,2.2f,.7f,.8f); for(int i=0;i<4;i++) { float u=-.78f+i*.52f; b.Turned("C9B27A",u,.7f,0,8,0,(.2f,0),(.24f,.2f),(.2f,.22f)); b.Turned(new[]{"D9843A","A33B32","E0B23C","6B7C3F"}[i],u,.9f,0,8,0,(.2f,0),(0,.22f)); } b.Solid(0,.4f,0,2.2f,.9f,.8f);
            for(int i=0;i<5;i++) { On(b,33+i%3*.5f,-312.6f+i/3*.5f,0); b.Turned(i%2==0?Bronze:GoldC,0,0,0,9,0,(.12f,0),(.2f,.16f),(.17f,.32f),(.07f,.42f),(.1f,.56f),(0,.56f)); }
            Camel(b,-6.4f,-326.5f,70,RedC); Camel(b,-6.8f,-330.4f,100,Teal); Camel(b,50.5f,-331.4f,250,RedC); Shields(b,33.6f,-301.6f,0,Teal); Shields(b,10.4f,-301.6f,0,RedC);
            foreach(var (x,z) in new[]{(-7.5f,-301.5f),(51.5f,-301.5f),(52f,-325f)}) Tree(b,x,z,6.8f,true);
            b.Finish(Keep,"Khan"); Put("Kegs",47.5f,-303,40);
            Transform Seat2(string n,float x,float z,float yaw) { var t=new GameObject(n).transform; t.SetParent(spots,false); t.SetPositionAndRotation(Rest(x,z),Quaternion.Euler(0,yaw,0)); return t; }
            // Lords on the divans. They get up only for the evening walk to the water.
            void Lord(string name,string craft,string look,string id,float x,float z,float ex) { Spot(id+" a",Doing.Sit,new(x,0,z+.72f),0,Seat2(id+" seat",x,z,0)); Spot(id+" b",Doing.Stand,new(ex,0,-316.6f),180); folk.Add(Person(name,craft,look,false,id,(5,id+" a"),(12,id+" b"),(13.5f,id+" a"),(19,id+" b"),(21,id+" a"))); }
            Wear("Folk_Murza","Folk_OrBey",("ClothA","7A2E4A"),("ClothB","E9D7A0"),("Trim","E4C46A")); Wear("Folk_Murza2","Folk_Garrison1",("ClothA","C98A3C"),("ClothB","2F5580"),("Trim","E9D7A0"));
            Lord("Тугай-бей","перекопський мурза","Folk_Murza","Murza",15.6f,-328.78f,20.2f); Lord("Мурад","ханський скарбник","Folk_Murza2","Murza 2",28.6f,-328.78f,23.8f);
            Courtier("Гюльнар","садівниця хана","Folk_BazaarWife","Roses",true,(Doing.Tend,24.6f,-306,90),(Doing.Tend,19.7f,-306,270));
        }
        // ------------------------------------------------ the Sich: raspberry banners, a boat on the stocks, a kettle, drums, cannon
        {
            Begin("Host"); var b=Heap(); const string rasp="9E2A4B";
            Chaika(b,-306,-8.6f,14); Fish(b,-314.6f,-13,0); Fish(b,-318.8f,-13.4f,8); Kettle(b,-311.6f,-3.4f); Rug(b,-322.4f,16,270,2.4f,3,rasp,"2F4F8A",GoldC);
            foreach(var (x,z,c) in new[]{(-323.6f,11.6f,rasp),(-323.6f,20.2f,"2F4F8A"),(-302.4f,1.6f,rasp),(-302.4f,12,"2F4F8A")}) Pennon(b,x,z,90,c,c==rasp?"cross":"star",5.2f);
            /* the west gate looks at the road */ Bunchuk(b,-325.4f,12.6f,Snow); Bunchuk(b,-325.4f,19.4f,"3A302C"); Shields(b,-309,24.4f,0,rasp); Shields(b,-329.6f,1.6f,90,"2F4F8A");
            // Logs round the fire, a pillar of the council, oars and nets.
            for(int i=0;i<3;i++) { float a=60+i*85; var d=Quaternion.Euler(0,a,0)*Vector3.forward*2.3f; On(b,-311.6f+d.x,-3.4f+d.z,a); b.Box(LogC,0,.22f,0,1.7f,.36f,.4f); b.Solid(0,.2f,0,1.7f,.4f,.4f); }
            On(b,-319,9.2f,0); b.Turned(LogC,0,0,0,8,0,(.3f,0),(.26f,.3f),(.2f,.4f),(.18f,3.4f),(.3f,3.5f),(.3f,3.7f)); Cross(b,0,3.7f,0); b.Box(rasp,0,2.7f,-.22f,.5f,.8f,.03f); b.Solid(0,1.5f,0,.5f,3,.5f);
            for(int i=0;i<6;i++) { On(b,-301.8f,-4.2f+i*.24f,90); Beam(b,PlankC,new(0,.1f,0),new(0,2.7f,.5f),.05f); b.Box(PlankC,0,2.6f,.49f,.16f,.6f,.04f); }
            foreach(var (x,z) in new[]{(-343.5f,7f),(-342.8f,3.4f),(-303.6f,25.6f)}) Tree(b,x,z,5.6f,false);
            b.Finish(Keep,"Host"); foreach(float z in new[]{15.4f,18.8f,22.2f}) Put("Cannon",-303,z,90); Put("Shot",-305.6f,17,0); Put("Kegs",-306,21.6f,0); Put("Drum",-322.6f,10.2f,0); Put("Feast",-311,15.4f,90);
            Courtier("Дем’ян","довбиш","Folk_Sich2","Drummer",false,(Doing.Tend,-322.6f,8.9f,0),(Doing.Talk,-314,1.8f,90)); Courtier("Омелян","корабел","Folk_SichSmith","Boat",false,(Doing.Forge,-308.4f,-7.6f,100),(Doing.Tend,-303.6f,-6.4f,280)); Courtier("Федір","січовий кухар","Folk_Osavul","Cook",false,(Doing.Tend,-311.6f,-2.2f,180),(Doing.Tend,-314.6f,-12,180));
            Downriver(place);
        }
        // ------------------------------------------------ Warsaw: armour, white and red, clipped green, the king on his column before the gate
        {
            Begin("Crown"); var b=Heap(); var court=hamlet.Find("Royal court");
            foreach(int s in new[]{-1,1}) for(int i=0;i<3;i++) Knight(b,s*8.1f,0,10+i*6,s*90,court);
            Vector3 In(float x,float z)=>court.TransformPoint(new(x,0,z));
            foreach(int s in new[]{-1,1}) { for(int i=0;i<2;i++) { var p=In(s*7.9f,13+i*6); Tree(b,p.x,p.z,3.2f,true); } foreach(float z in new[]{-4.5f,-8.5f}) { var p=In(s*5.4f,z); Pennon(b,p.x,p.z,court.eulerAngles.y,z<-6?White:"B3283A","star",5.6f); } var f=In(s*7.6f,-6.6f); Flowers(b,f.x,f.z,court.eulerAngles.y,3.4f,"B3283A",White,50+s); }
            var c=In(-10.5f,-11.5f); On(b,c.x,c.z,court.eulerAngles.y); b.Box(StoneD,0,.25f,0,3,.5f,3); b.Box(StoneC,0,.75f,0,2.3f,.6f,2.3f); b.Box(White,0,1.7f,0,1.4f,1.4f,1.4f); b.Turned("A8786A",0,2.4f,0,12,0,(.55f,0),(.46f,.2f),(.4f,5.6f),(.58f,5.9f)); b.Box(White,0,8.45f,0,1.2f,.3f,1.2f);
            b.Turned(Bronze,0,8.6f,0,9,0,(.36f,0),(.3f,.7f),(.34f,1.15f),(.13f,1.35f)); Ball(b,Bronze,new(0,10.12f,0),new(.15f,.19f,.16f)); b.Turned(GoldC,0,10.22f,0,8,0,(.15f,0),(.19f,.14f)); Beam(b,Bronze,new(.3f,9.65f,0),new(.62f,9.9f,-.1f),.12f); Beam(b,GoldC,new(.62f,9,-.1f),new(.62f,11.1f,-.1f),.06f); b.Box(GoldC,.62f,10.8f,-.1f,.4f,.07f,.06f); Beam(b,Bronze,new(-.3f,9.65f,0),new(-.45f,9.1f,-.15f),.12f); b.Solid(0,1.2f,0,3,2.4f,3);
            b.Finish(Keep,"Crown");
        }
        host.folk=host.folk.Concat(folk).ToArray();
        // ------------------------------------------------ the khan himself: a white turban with a plume, a robe with a collar of fur, a curved sabre
        var robe=Wear("Folk_Khan","Folk_King",("ClothA","176B74"),("ClothB",Snow),("Trim","E4C46A"),("Accent",RedC),("Hair","2E2622"));
        robe.parts=new[]{"Head_M","Beard_Full","Moustache_Long","Zhupan","Sash_Wide","Hands_M","Shirt_M","Sharovary","Boots"}; EditorUtility.SetDirty(robe);
        var khan=host.folk.Single(n=>n.called=="Іслам Ґерай").gameObject; var pose=khan.GetComponent<VillagerPose>();
        var head=pose.animator.GetBoneTransform(HumanBodyBones.Head); if(head.Find("Cap_Khan") is {} hat) Object.DestroyImmediate(hat.gameObject);
        On(khan,HumanBodyBones.Head,"Turban",Vector3.up*.2f,Keep,k=>
        {
            k.Turned(Snow,0,-.05f,0,18,0,(.15f,-.02f),(.225f,.01f),(.262f,.07f),(.25f,.14f),(.18f,.2f)); for(int i=0;i<7;i++) { float a=i*51.4f; var p=Quaternion.Euler(0,a,0)*Vector3.forward; var q=Quaternion.Euler(0,a+62,0)*Vector3.forward; Beam(k,"DCCFB2",p*.232f+Vector3.up*-.02f,q*.215f+Vector3.up*.12f,.034f); }
            k.Turned("176B74",0,.13f,0,12,0,(.18f,0),(.15f,.1f),(.07f,.18f),(0,.2f)); k.Turned(GoldC,0,.31f,0,6,0,(0,0),(.03f,.03f),(0,.09f));
            k.Box(GoldC,0,.05f,.262f,.1f,.1f,.03f,0,45); k.Box(RedC,0,.05f,.28f,.05f,.05f,.02f,0,45); for(int i=-1;i<=1;i++) { Beam(k,White,new(i*.012f,.1f,.262f),new(i*.055f,.36f,.23f),.026f); Ball(k,i==0?RedC:White,new(i*.066f,.42f,.215f),new(.035f,.09f,.02f)); }
        });
        if(pose.animator.GetBoneTransform(HumanBodyBones.Neck).Find("Fur collar") is {} collar) Object.DestroyImmediate(collar.gameObject);
        On(khan,HumanBodyBones.Hips,"Khan sabre",new(-.23f,.02f,.02f),Keep,k=>{ Vector3 p=new(0,.06f,.13f); for(int i=0;i<6;i++) { var q=p+Quaternion.Euler(12+i*9,0,0)*new Vector3(0,-.055f,-.115f); Beam(k,i%2==0?"176B74":GoldC,p,q,i%2==0?.042f:.05f); p=q; } Beam(k,GoldC,new(0,.02f,.12f),new(0,.12f,.15f),.025f); Beam(k,Slit,new(0,.07f,.14f),new(0,.16f,.24f),.032f); Ball(k,GoldC,new(0,.17f,.25f),Vector3.one*.025f); });
        pose.visual.Apply(robe); foreach(var x in khan.GetComponentsInChildren<Component>(true)) { EditorUtility.SetDirty(x); PrefabUtility.RecordPrefabInstancePropertyModifications(x); }
        EditorUtility.SetDirty(khan); EditorUtility.SetDirty(host);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        Debug.Log($"ART capitals folk {host.folk.Length} things {top.GetComponentsInChildren<MeshRenderer>().Length} seats {spots.name}");
    }
}
