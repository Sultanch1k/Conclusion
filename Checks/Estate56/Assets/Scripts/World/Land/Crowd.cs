using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Conclusion.World
{
    // A shape that is drawn many times without an object for each of them.
    [Serializable]
    public sealed class Shape
    {
        public Mesh mesh;
        public Material[] materials=Array.Empty<Material>();
        [Tooltip("How the model lies in its file")] public Matrix4x4 lie=Matrix4x4.identity;
    }

    // One bucket of places for one shape, filled again for every picture.
    sealed class Crowd
    {
        const int Most=1000;
        Matrix4x4[] at=new Matrix4x4[256];
        public int Count { get; private set; }
        public void Clear()=>Count=0;
        public void Add(in Matrix4x4 m)
        {
            if(Count==at.Length) Array.Resize(ref at,Count*2);
            at[Count++]=m;
        }
        public void Draw(Shape shape,ShadowCastingMode shadows,in Bounds all)
        {
            if(Count==0 || !shape.mesh) return;
            for(int s=0;s<shape.materials.Length;s++)
            {
                var how=new RenderParams(shape.materials[s]){shadowCastingMode=shadows,receiveShadows=true,worldBounds=all,lightProbeUsage=LightProbeUsage.Off};
                for(int i=0;i<Count;i+=Most) Graphics.RenderMeshInstanced(how,shape.mesh,s,at,Mathf.Min(Most,Count-i),i);
            }
        }
    }
}
