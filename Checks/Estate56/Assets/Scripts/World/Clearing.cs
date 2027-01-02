using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Conclusion.World
{
    // Firs that stand between the camera and the hero keep their shadow but stop hiding the view.
    [DefaultExecutionOrder(100)]
    public sealed class Clearing : MonoBehaviour
    {
        public HamletServer host;
        public Camera view;
        public LODGroup[] trees;
        [Tooltip("Part of the crown width that counts as blocking")] public float reach=.95f;
        struct Tree { public Vector3 at; public float radius; public Renderer[] looks; public bool hidden; }
        readonly List<Tree> list=new();

        void Start()
        {
            foreach(var t in trees)
            {
                if(!t) continue;
                var looks=t.GetComponentsInChildren<Renderer>(true);
                var b=looks[0].bounds;
                list.Add(new Tree{at=t.transform.position,radius=Mathf.Max(b.extents.x,b.extents.z)*reach,looks=looks});
            }
        }

        void LateUpdate()
        {
            if(Dedicated.Headless){enabled=false;return;}
            Vector3 a=view.transform.position, b=host.player.transform.position;
            a.y=b.y=0;
            var line=b-a;
            float length=Mathf.Max(.01f,line.magnitude);
            line/=length;
            for(int i=0;i<list.Count;i++)
            {
                var t=list[i];
                var to=t.at-a;
                to.y=0;
                float along=Mathf.Clamp(Vector3.Dot(to,line),0,Mathf.Max(0,length-1));
                float gap=(to-line*along).magnitude;
                // The wider way back prevents flicker at the edge.
                bool hide=gap<t.radius+(t.hidden?.25f:0);
                if(hide==t.hidden) continue;
                t.hidden=hide;
                list[i]=t;
                foreach(var r in t.looks) r.shadowCastingMode=hide?ShadowCastingMode.ShadowsOnly:ShadowCastingMode.On;
            }
        }
    }
}
