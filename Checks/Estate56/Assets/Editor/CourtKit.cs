using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

// The royal court out of boxes, made by Codex (Checks/Capital) and used by CourtArt. Editor only: the meshes and paints become assets.
// Local metres: the front wall lies on z=0, one comes in along +z, the palace looks at the gate.
namespace Conclusion.Capital
{
    public sealed class CourtKit
    {
        public readonly Transform root;
        public Transform grille;
        public readonly List<Transform> flags = new();
        public readonly List<Light> flames = new();
        public static Material Paint(string hex, float gloss=.05f)
        {
            if (!ColorUtility.TryParseHtmlString("#"+hex,out var c)) throw new System.ArgumentException(hex);
            var shader=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline
                ? Shader.Find("Universal Render Pipeline/Lit") : Shader.Find("Standard");
            var m=new Material(shader){color=c,name="Court "+hex};
            m.SetFloat("_Glossiness",gloss);
            m.SetFloat("_Smoothness",gloss);
            return m;
        }
        const string Beam="563A32", LightWood="976047", Oak="714537", Tile="A94B34",
          Slate="384956", Cream="EBD1A1", Gold="E4AC46", Red="9F2534", Dark="302B32",
          Mortar="A6937C", Stone="C2AF91", White="F9E4BC";
        readonly Dictionary<string,Material> colors=new();
        readonly List<Renderer> standards=new();
        readonly List<Mesh> roofs=new();
        readonly Dictionary<string,List<CombineInstance>> batches=new();
        readonly Dictionary<PrimitiveType,Mesh> shapes=new();
        readonly System.Random rng=new System.Random(1648);
        float R(float min,float max)=>Lerp(min,max,(float)rng.NextDouble());
        public CourtKit(Transform parent)
        {
            root=parent;
            foreach(var p in new[]{PrimitiveType.Cube,PrimitiveType.Sphere,PrimitiveType.Cylinder}){
                var g=GameObject.CreatePrimitive(p);
                shapes[p]=g.GetComponent<MeshFilter>().sharedMesh;
                g.SetActive(false); Object.DestroyImmediate(g);
            }
        }
        public Material Mat(string c) { if(!colors.ContainsKey(c)) colors.Add(c,Paint(c)); return colors[c]; }
        void Add(string color,Mesh mesh,Vector3 centre,Vector3 dimensions, Quaternion rot)
        {
            if(!batches.TryGetValue(color,out var list)) batches.Add(color,list=new List<CombineInstance>());
            list.Add(new CombineInstance{mesh=mesh,transform=Matrix4x4.TRS(centre,rot,dimensions)});
        }
        void Box(string c,float x,float y,float z,float w,float h,float d,float roll=0,float yaw=0,float pitch=0)
          =>Add(c,shapes[PrimitiveType.Cube],new Vector3(x,y,z),new Vector3(w,h,d),Quaternion.Euler(pitch,yaw,roll));
        void Ball(string c,float x,float y,float z,float w,float h,float d)
          =>Add(c,shapes[PrimitiveType.Sphere],new Vector3(x,y,z),new Vector3(w,h,d),Quaternion.identity);
        public static Transform Piece(Transform parent,string name,Mesh mesh,Material mat,Vector3 at,Vector3 size)
        {
            var g=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            g.transform.SetParent(parent,false);g.transform.localPosition=at;g.transform.localScale=size;
            g.GetComponent<MeshFilter>().sharedMesh=mesh;
            g.GetComponent<MeshRenderer>().sharedMaterial=mat;
            return g.transform;
        }
        public Transform Cube(Transform p,string name,string color,Vector3 at,Vector3 size)
            =>Piece(p,name,shapes[PrimitiveType.Cube],Mat(color),at,size);
        void Flush()
        {
            foreach(var kv in batches){
                var mesh=new Mesh{name="Courtyard / "+kv.Key,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
                mesh.CombineMeshes(kv.Value.ToArray());
                Piece(root,mesh.name,mesh,Mat(kv.Key),Vector3.zero,Vector3.one);
            }
            batches.Clear();
            foreach(var roof in roofs)Object.DestroyImmediate(roof);
            roofs.Clear();
        }
        // Hipped tiled roofs with four flat slopes, independent ridges and fascia.
        void Hip(string color,float x,float y,float z,float w,float h,float d,float ridge)
        {
            var a=new Vector3(-w/2,0,-d/2);var b=new Vector3(w/2,0,-d/2);
            var c=new Vector3(w/2,0,d/2);var e=new Vector3(-w/2,0,d/2);
            var l=new Vector3(-ridge*.5f,h,0);var r=new Vector3(ridge*.5f,h,0);
            var m=new Mesh();m.vertices=new[]{a,l,r,b, b,r,c, c,r,l,e, e,l,a};
            roofs.Add(m);
            m.triangles=new[]{0,1,2,0,2,3,4,5,6,7,8,9,7,9,10,11,12,13};m.RecalculateNormals();
            Add(color,m,new Vector3(x,y,z),Vector3.one,Quaternion.identity);
            Box(Beam,x,y-.08f,z,w,.16f,d);
            Box(color==Slate?"526875":"C66548",x,y+h,z,ridge+.15f,.14f,.22f);
        }
        void Flag(float x,float y,float z,float width,float height,string c=Red)
        {
            Box(Gold,x,y,z,width+.32f,.08f,.1f);
            var g=new GameObject("Royal pennant").transform;g.SetParent(root,false);g.localPosition=new Vector3(x,y,z);
            standards.Add(Cube(g,"Wool",c,new Vector3(0,-height*.5f,0),new Vector3(width,height,.06f)).GetComponent<Renderer>());
            foreach(int i in new[]{-1,1}){
                Cube(g,"Braid",Gold,new Vector3((width*.5f-.06f)*i,-height*.5f,0),new Vector3(.055f,height,.08f));
                var wing=Cube(g,"Wing",White,new Vector3(width*.19f*i,-height*.38f,0),new Vector3(.35f*width,.12f*width,.09f));
                wing.localRotation=Quaternion.Euler(0,0,i*35);
            }
            var gem=Cube(g,"Crest",Gold,new Vector3(0,-height*.44f,0),new Vector3(width*.29f,width*.29f,.11f));
            gem.localRotation=Quaternion.Euler(0,0,45);
            Cube(g,"Tail",White,new Vector3(0,-height*.57f,0),new Vector3(width*.13f,.29f*width,.09f));
            flags.Add(g);
        }
        void Window(float x,float y,float z,float w=1)
        {
            Box(Beam,x,y,z,w+.2f,1.66f,.18f);
            Box("293843",x,y,z-.11f,w,1.46f,.09f);
            Box(LightWood,x,y,z-.17f,.07f,1.45f,.08f);
            Box(LightWood,x,y+.19f,z-.17f,w,.07f,.09f);
            Box(White,x,y-.86f,z-.06f,w+.42f,.14f,.38f);
        }
        void Tower(float x,float z,float w,float h,bool pennant)
        {
            Box(Stone,x,h*.5f,z,w,h,w);
            Box(Mortar,x,.56f,z,w+.25f,1.12f,w+.25f);
            Box(Cream,x,1.2f,z,w+.33f,.2f,w+.33f);
            for(int i=0;i<2;i++) {
                float side=i==0?-1:1;
                for(int j=0;j<h-2;j++)
                    Box(j%2==0?Mortar:Cream,x+side*(w*.5f-.22f),j+.48f,z-w*.5f,.66f,.93f,.15f);
                Box(Dark,x+side*w*.21f,h*.43f,z-w*.5f,.22f,1.2f,.06f);
            }
            Box(Oak,x,h-.82f,z,w+.5f,1.64f,w+.5f);
            Box(Beam,x,h-1.6f,z,w+.8f,.2f,w+.8f);
            for(int i=-2;i<=2;i++){
                float a=i*w/5;
                Box(Dark,x+a,h-.73f,z-w*.5f-.26f,.58f,.8f,.09f);
                Box(Beam,x+a,h-1.91f,z-w*.5f-.1f,.2f,.93f,.65f,0,0,-20);
                Box(Dark,x+w*.5f+.26f,h-.73f,z+a,.09f,.8f,.58f);
                Box(Dark,x-w*.5f-.26f,h-.73f,z+a,.09f,.8f,.58f);
            }
            Hip(Slate,x,h+.13f,z,w+1.5f,w*.72f,w+1.5f,.05f);
            float top=h+w*.72f;
            Box(Gold,x,top+.7f,z,.105f,1.65f,.105f);
            Ball(Gold,x,top+.3f,z,.48f,.5f,.48f);
            if(pennant)Flag(x,h-1.25f,z-w*.5f-.6f,1.5f,3.8f);
        }
        void Torch(float x,float z)
        {
            Box(Beam,x,1.43f,z,.16f,2.86f,.16f);
            Box(Dark,x,2.75f,z,.49f,.45f,.49f);
            var t=Cube(root,"Fire","FFAE34",new Vector3(x,3.14f,z),new Vector3(.29f,.72f,.28f));
            var m=Mat("FFAE34");
            m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",new Color(2,.58f,.04f));
            var l=t.gameObject.AddComponent<Light>();l.range=6;l.color=new Color(1,.51f,.18f);flames.Add(l);
        }
        void Gate()
        {
            for(int side=-1;side<=1;side+=2){
                Box(Stone,side*12,2.7f,0,19,5.4f,2.7f);
                Box(Mortar,side*12,.56f,0,19,1.1f,3);
                Box(Beam,side*12,5.45f,0,19,.24f,3.2f);
                for(int i=0;i<12;i++)
                    Box(Stone,side*(3+i*1.6f),5.99f,0,.98f,1.08f,2.8f);
                Tower(5.5f*side,0,5.15f,9.3f,true);
                for(int j=0;j<5;j++)Box(j%2==0?White:Stone,side*2.7f,.45f+j*.9f,-1.47f,.65f,.86f,.4f);
                Torch(side*2.88f,-2.16f);
                Torch(side*3.1f,3.4f);
            }
            Box(Stone,0,6.8f,0,5.4f,1.7f,2.68f);
            for(int j=0;j<17;j++){
                float a=PI*(j+.5f)/17f;
                Box(j==8?White:j%2==0?Stone:Mortar,2.72f*Cos(a),3.7f+2.72f*Sin(a),0,.54f,j==8?1.12f:.77f,3.16f,a*Rad2Deg-90);
                float y=3.7f+2.53f*Sin(a);
                Box(Stone,2.59f*Cos(a),(y+6.6f)/2,0,.5f,6.6f-y,2.65f);
            }
            Hip(Tile,0,7.77f,0,6.6f,1.9f,4.2f,3.6f);
            Flag(0,8.2f,-1.97f,1.27f,1.8f);
            grille=new GameObject("Portcullis").transform; grille.SetParent(root,false);
            for(int i=-6;i<=6;i++)
                Cube(grille,"Oak stake",Oak,new Vector3(i*.4f,3.19f,0),new Vector3(.28f,6.4f,.28f));
            for(int i=0;i<5;i++)
                Cube(grille,"Iron band",Dark,new Vector3(0,.52f+i*1.2f,0),new Vector3(5.16f,.2f,.42f));
        }
        void House(float x,float z,float w,float h,float d,string wall,string roof)
        {
            Box(wall,x,h*.5f,z,w,h,d);
            Box(Mortar,x,.35f,z,w+.18f,.7f,d+.18f);
            for(int j=0;j<=2;j++)Box(Beam,x,(h-.1f)*j/2+.1f,z,w+.2f,.19f,d+.2f);
            for(int i=-1;i<=1;i++) {
                float dx=x+i*(w*.5f-.06f);
                Box(Beam,dx,h*.5f,z,.18f,h,d+.18f);
                if(i!=0){
                    Window(x+i*w*.25f,h*.72f,z-d/2-.05f);
                    Box(Beam,dx,h*.5f,z,.18f,h,.18f);
                    for(int j=-1;j<2;j++){
                        Box(Beam,dx,h*.5f,z+j*d*.42f,.25f,h,.15f);
                        Box(Dark,dx,h*.72f,z+(j+.5f)*d*.36f,.25f,1.12f,.73f);
                        Box(LightWood,dx,h*.72f,z+(j+.5f)*d*.36f,.3f,.1f,.88f);
                    }
                    Box(Beam,dx,h*.25f,z,.22f,.16f,d*.86f,0,0,i*27);
                }
            }
            Box(Oak,x,1.27f,z-d/2-.07f,1.65f,2.54f,.25f);
            foreach(int i in new[]{-1,1}){
                Box(Oak,x+i*w*.5f,1.3f,z+1.6f,.37f,2.6f,1.48f);
                Box(LightWood,x+i*w*.5f,2.7f,z+1.6f,.6f,.19f,1.92f);
                Box(Beam,x+i*w*.5f,.12f,z,.32f,.24f,d+.22f);
            }
            Hip(roof,x,h+.19f,z,w+1.12f,2.6f,d+1.1f,Max(1,w-3));
            Box(Mortar,x+w*.24f,h+1.7f,z,.72f,4,.83f);
            Box(Stone,x+w*.24f,h+3.74f,z,.91f,.19f,1);
        }
        void Palace()
        {
            Box(Cream,0,4.55f,32,24,9.1f,6);
            Hip(Tile,0,9.24f,32,25.7f,4.5f,8,17.5f);
            Box(Stone,0,1.8f,31,24,3.6f,6);
            for(int i=-5;i<=5;i++){
                Window(i*2.18f,6.34f,28.96f);
                if(i!=0) Window(i*2.18f,1.91f,27.98f);
                Box(White,i*2.18f+1,6.45f,28.91f,.23f,4.8f,.34f);
            }
            for(int i=-1;i<=1;i+=2){
                Tower(i*11.4f,29.3f,4.35f,12.7f,true);
                Flag(i*3.25f,8.85f,28.48f,1.65f,4.2f);
                Torch(i*2.45f,25.7f);
                Box(White,i*1.94f,2.27f,27.54f,.5f,4.54f,1);
            }
            Box(Beam,0,2.2f,27.88f,3.68f,4.45f,.45f);
            for(int j=0;j<14;j++)Box(j%2==0?Oak:"7D4A34",(j-6.5f)*.236f,2.36f,27.59f,.222f,3.91f,.13f);
            for(int i=-1;i<=1;i+=2){
                Box(Beam,i*1.72f,2.32f,27.52f,.14f,4.26f,.22f);
                for(int j=0;j<3;j++){
                    Box(Dark,i*1.07f,1.12f+j*1.39f,27.48f,1.21f,.13f,.08f);
                    for(int n=0;n<3;n++) Ball(Gold,i*(.62f+n*.4f),1.12f+j*1.39f,27.41f,.081f,.081f,.081f);
                }
                Box(Dark,i*.07f,2.33f,27.46f,.09f,4.06f,.12f);
                Box(Gold,i*.36f,2.05f,27.43f,.34f,.34f,.1f,45);
                Ball(Dark,i*.36f,2.02f,27.31f,.16f,.16f,.21f);
                for(int b=0;b<5;b++){
                    float x=i*(5.6f+b*.62f);
                    Box(b%2==1?Mortar:Stone,x,.46f,27.9f,.61f,.9f,.32f);
                }
                Box(Mortar,i*6.9f,.92f,27.84f,4.9f,.17f,.6f);
            }
            Box(White,0,4.6f,27.85f,5.25f,.48f,2.7f);
            Hip(Slate,0,4.99f,27.88f,5.64f,1.4f,3,.8f);
            for(int i=0;i<5;i++) Box(i%2==1?Stone:Mortar,0,.1f*i,25.9f+.45f*i,6-.28f*i,.18f*i+.08f,1.2f);
            for(int i=-1;i<=1;i++)Box(Cream,0,9.2f+i*.29f,32,24.5f-i*.24f,.18f,6.6f);
            Tower(0,35,5,16,false);
        }
        void Tree(float x,float z,float h)
        {
            Box("4C3931",x,h*.32f,z,.4f,h*.64f,.4f);
            for(int i=0;i<6;i++){
                var a=i*PI/2.5f;float w=R(.35f,.57f)*h;
                Ball(i==5?"9FA23F":i%2==0?"678139":"788E3F",x+(i==5?0:Cos(a)*h*.18f),
                  h*(i==5?.89f:.64f),z+Sin(a)*h*.18f,w,w*1.14f,w);
            }
        }
        void Paving()
        {
            Box("877563",0,-.11f,14,20,.21f,26);
            Box("9F896C",0,-.11f,0,9,.21f,7);
            string[] paving={"AD9782","988675","A79381","A18F80","B7A58A"};
            for(int i=-8;i<56;i++){
                float z=.48f*i;
                int width=z<4?4:11;
                for(int j=-width;j<width;j++){
                    float x=.88f*(j+.27f+(i&1)*.5f);
                    Box(paving[rng.Next(paving.Length)],x,-.049f,z,.854f,.10f,.46f,0,R(-1,1));
                }
            }
            for(int k=0;k<36;k++){
                float a=k*10*Deg2Rad;
                foreach(float r in new[]{3.5f,3.84f})
                    Box(r<3.6f?"8C6350":"E4C998",Sin(a)*r,.01f,15+Cos(a)*r,.168f*r,.014f,.29f,0,k*10);
            }
            for(int s=-1;s<2;s+=2){
                Tree(s*9.9f,6.8f,7);Tree(s*10.4f,21,6);
                for(int i=0;i<85;i++){
                    var z=R(3,26); var x=s*R(9.8f,11.4f);
                    for(int j=-1;j<=1;j++)Box(i%2==0?"898F42":"B8AC56",x+j*.1f,.105f,z,.07f,R(.24f,.54f),.055f,-j*24);
                }
                for(int i=0;i<4;i++){
                    float x=s*13.9f,z=5+i*6.6f;
                    House(x,z,6.4f,R(5.3f,8.1f),6.12f,i%2==0?Cream:"CB9263",i%3==0?Slate:Tile);
                    if(i==1||i==2){
                        for(int j=-5;j<=5;j++)
                            Box((j&1)==0?White:(i==1?Red:"367572"),9.75f*s,3.12f,z+j*.44f,2.78f,.11f,.45f,s*18);
                        Box(Oak,s*9.65f,.56f,z,1.3f,1.12f,5);
                        for(int k=-6;k<=6;k++)
                            Box(k%3==0?LightWood:"81503A",s*9,.56f,z+k*.38f,.06f,1.08f,.36f);
                        Box(Beam,s*9.55f,.13f,z,1.48f,.15f,5.08f);
                        Box(LightWood,s*9.55f,1.12f,z,1.48f,.1f,5.08f);
                        foreach(int j in new[]{-1,1})Box(Beam,8.52f*s,1.4f,z+2.35f*j,.135f,2.8f,.135f);
                        for(int j=0;j<20;j++)Ball(j%3==0?"A04228":"E8B23E",s*R(9.28f,9.82f),1.2f,z+R(-2.2f,2.2f),.26f,.26f,.26f);
                    }
                }
            }
        }
        // The walls behind the houses, so that the court is closed from every side.
        void Walls()
        {
            for(int s=-1;s<=1;s+=2){
                Box(Stone,s*19.6f,2.7f,19.5f,2.7f,5.4f,39);Box(Mortar,s*19.6f,.56f,19.5f,3,1.1f,39);Box(Beam,s*19.6f,5.45f,19.5f,3.2f,.24f,39);
                for(int i=0;i<23;i++)Box(Stone,s*19.6f,5.99f,2.2f+i*1.6f,2.8f,1.08f,.98f);
                Tower(s*19.6f,0,4.4f,8,false);Tower(s*19.6f,39,4.4f,8,false);
            }
            Box(Stone,0,2.7f,39,37,5.4f,2.7f);Box(Mortar,0,.56f,39,37,1.1f,3);Box(Beam,0,5.45f,39,37,.24f,3.2f);
            for(int i=-10;i<=10;i++)Box(Stone,i*1.6f,5.99f,39,.98f,1.08f,2.8f);
        }
        public IEnumerable<Material> Paints=>colors.Values;
        public Mesh Block=>shapes[PrimitiveType.Cube];
        public void Build()
        {
            Gate();Palace();Paving();Walls();
            Flush();
        }
    }
}
