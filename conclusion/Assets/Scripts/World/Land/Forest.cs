using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Conclusion.World
{
    // Thousands of trees and stones from one file. Trunks are solid everywhere, also on a server without a picture.
    [DefaultExecutionOrder(200)]
    public sealed class Forest : MonoBehaviour
    {
        [Serializable]
        public sealed class Kind
        {
            public string name;
            public Shape near, far;
            [Tooltip("Metres where the simple shape takes over and where nothing is drawn any more")] public float simple=20, gone=190;
            [Tooltip("Half width of the solid part, 0 for none")] public float trunk;
            public float tall=3;
            [Tooltip("Half width of the crown. It stops hiding the hero")] public float crown;
        }
        public HamletServer host;
        public Camera view;
        public TextAsset plan;
        public Kind[] kinds=Array.Empty<Kind>();
        [Tooltip("Shadows fall this far from the camera")] public float shade=42;
        const float Cell=20;

        internal struct Tree { public byte kind; public Vector3 at; public float size, turn; }
        Tree[] trees=Array.Empty<Tree>();
        Matrix4x4[] near, far;
        int[] first;
        int wide;
        float side;
        Crowd[,] crowds;
        readonly HashSet<int> hidden=new();
        readonly Plane[] sight=new Plane[6];
        public int Count=>trees.Length;
        public int Drawn { get; private set; }

        internal static Tree[] Read(byte[] file,out float side,out int size,out byte[] sorts)
        {
            using var r=new BinaryReader(new MemoryStream(file));
            if(new string(r.ReadChars(4))!="WOOD") throw new InvalidDataException();
            int n=(int)r.ReadUInt32();
            size=(int)r.ReadUInt32();
            side=r.ReadSingle();
            var list=new Tree[n];
            for(int i=0;i<n;i++) list[i]=new Tree{kind=r.ReadByte(),at=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle()),size=r.ReadSingle(),turn=r.ReadSingle()};
            sorts=r.ReadBytes(size*size);
            return list;
        }

        int CellOf(Vector3 p)=>Mathf.Clamp((int)((p.x+side/2)/Cell),0,wide-1)+wide*Mathf.Clamp((int)((p.z+side/2)/Cell),0,wide-1);

        void Awake()
        {
            trees=Read(plan.bytes,out side,out _,out _);
            wide=Mathf.CeilToInt(side/Cell);
            Array.Sort(trees,(a,b)=>CellOf(a.at).CompareTo(CellOf(b.at)));
            first=new int[wide*wide+1];
            foreach(var t in trees) first[CellOf(t.at)+1]++;
            for(int i=0;i<wide*wide;i++) first[i+1]+=first[i];
            Plant(transform);
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null) { enabled=false; return; }
            near=new Matrix4x4[trees.Length];
            far=new Matrix4x4[trees.Length];
            for(int i=0;i<trees.Length;i++)
            {
                var k=kinds[trees[i].kind];
                var place=Matrix4x4.TRS(trees[i].at,Quaternion.Euler(0,trees[i].turn,0),Vector3.one*trees[i].size);
                near[i]=place*k.near.lie;
                far[i]=place*k.far.lie;
            }
            crowds=new Crowd[kinds.Length,4];
            for(int i=0;i<kinds.Length;i++) for(int j=0;j<4;j++) crowds[i,j]=new Crowd();
        }

        // One object for every part of the land carries all trunks that stand there.
        public void Plant(Transform parent)
        {
            if(trees.Length==0) trees=Read(plan.bytes,out side,out _,out _);
            wide=Mathf.CeilToInt(side/Cell);
            var parts=new Dictionary<int,GameObject>();
            foreach(var t in trees)
            {
                var k=kinds[t.kind];
                if(k.trunk<=0) continue;
                int c=CellOf(t.at);
                if(!parts.TryGetValue(c,out var g))
                {
                    parts[c]=g=new GameObject("Trunks"){isStatic=true};
                    g.transform.SetParent(parent,false);
                }
                float r=k.trunk*t.size, h=Mathf.Max(k.tall*t.size,r*2);
                if(k.tall<k.trunk*2)
                {
                    var ball=g.AddComponent<SphereCollider>();
                    ball.radius=r;
                    ball.center=t.at+Vector3.up*(k.tall*t.size-r);
                    continue;
                }
                var trunk=g.AddComponent<CapsuleCollider>();
                trunk.radius=r;
                trunk.height=h+r;
                trunk.center=t.at+Vector3.up*(h-r)/2;
            }
        }

        void LateUpdate()
        {
            if(!view || !view.isActiveAndEnabled) return;
            foreach(var c in crowds) c.Clear();
            var eye=view.transform.position;
            GeometryUtility.CalculateFrustumPlanes(view,sight);
            Open(eye);
            float most=0;
            foreach(var k in kinds) most=Mathf.Max(most,k.gone);
            int x0=Mathf.Max(0,(int)((eye.x-most+side/2)/Cell)), x1=Mathf.Min(wide-1,(int)((eye.x+most+side/2)/Cell));
            int z0=Mathf.Max(0,(int)((eye.z-most+side/2)/Cell)), z1=Mathf.Min(wide-1,(int)((eye.z+most+side/2)/Cell));
            for(int z=z0;z<=z1;z++) for(int x=x0;x<=x1;x++)
            {
                int c=x+z*wide;
                if(first[c]==first[c+1]) continue;
                var middle=new Vector3((x+.5f)*Cell-side/2,10,(z+.5f)*Cell-side/2);
                float gap=Vector2.Distance(new Vector2(middle.x,middle.z),new Vector2(eye.x,eye.z))-Cell*.72f;
                if(gap>most) continue;
                // What stands beside the picture may still throw a shadow into it.
                if(gap>shade*.75f && !GeometryUtility.TestPlanesAABB(sight,new Bounds(middle,new Vector3(Cell+6,40,Cell+6)))) continue;
                for(int i=first[c];i<first[c+1];i++)
                {
                    int kind=trees[i].kind;
                    var k=kinds[kind];
                    float d=(trees[i].at-eye).sqrMagnitude;
                    if(d>k.gone*k.gone) continue;
                    if(hidden.Contains(i)) crowds[kind,3].Add(far[i]);
                    else if(d<k.simple*k.simple) crowds[kind,0].Add(near[i]);
                    else crowds[kind,d<shade*shade?1:2].Add(far[i]);
                }
            }
            var all=new Bounds(eye,Vector3.one*most*2.2f);
            Drawn=0;
            for(int i=0;i<kinds.Length;i++)
            {
                crowds[i,0].Draw(kinds[i].near,ShadowCastingMode.On,all);
                crowds[i,1].Draw(kinds[i].far,ShadowCastingMode.On,all);
                crowds[i,2].Draw(kinds[i].far,ShadowCastingMode.Off,all);
                crowds[i,3].Draw(kinds[i].far,ShadowCastingMode.ShadowsOnly,all);
                for(int j=0;j<4;j++) Drawn+=crowds[i,j].Count;
            }
        }

        // Crowns between the camera and the hero keep their shadow but stop hiding the view.
        void Open(Vector3 a)
        {
            if(!host || !host.player) { hidden.Clear(); return; }
            var b=host.player.transform.position;
            a.y=b.y=0;
            var line=b-a;
            float length=Mathf.Max(.01f,line.magnitude);
            line/=length;
            hidden.RemoveWhere(i=>!Blocks(i,.25f));
            int x0=Mathf.Max(0,(int)((Mathf.Min(a.x,b.x)-5+side/2)/Cell)), x1=Mathf.Min(wide-1,(int)((Mathf.Max(a.x,b.x)+5+side/2)/Cell));
            int z0=Mathf.Max(0,(int)((Mathf.Min(a.z,b.z)-5+side/2)/Cell)), z1=Mathf.Min(wide-1,(int)((Mathf.Max(a.z,b.z)+5+side/2)/Cell));
            for(int z=z0;z<=z1;z++) for(int x=x0;x<=x1;x++)
                for(int i=first[x+z*wide];i<first[x+z*wide+1];i++) if(Blocks(i,0)) hidden.Add(i);
            bool Blocks(int i,float more)
            {
                float r=kinds[trees[i].kind].crown*trees[i].size;
                if(r<=0) return false;
                var to=trees[i].at-a;
                to.y=0;
                float on=Mathf.Clamp(Vector3.Dot(to,line),0,Mathf.Max(0,length-1));
                return (to-line*on).magnitude<r+more;
            }
        }
    }
}
