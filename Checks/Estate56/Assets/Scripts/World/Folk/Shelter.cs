using UnityEngine;
using UnityEngine.Rendering;

namespace Conclusion.World
{
    // An open roof or a great tree. It keeps its shadow but steps out of sight while it stands between the camera and the hero.
    public sealed class Shelter : MonoBehaviour
    {
        public HamletServer host;
        public Renderer[] cover={};
        [Tooltip("The part that can hide the hero, in the space of this object")] public Bounds crown;
        const float Head=1.3f, Spare=.35f;
        public bool Aside { get; private set; }
        PlayerView hero;

        void Awake() { if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null) enabled=false; }
        void LateUpdate()
        {
            if(Dedicated.Headless){enabled=false;return;}
            if(!host || !host.player) return;
            if(!hero && !host.player.TryGetComponent(out hero) || !hero.view) return;
            Vector3 eye=hero.view.transform.position, head=hero.transform.position+Vector3.up*Head;
            bool aside=(head-transform.position).sqrMagnitude<900 && Hides(eye,head);
            if(aside==Aside) return;
            Aside=aside;
            foreach(var r in cover) if(r) r.shadowCastingMode=aside?ShadowCastingMode.ShadowsOnly:ShadowCastingMode.On;
        }
        // Once aside it stays there for one more step, so that nothing flickers at the edge.
        public bool Hides(Vector3 eye,Vector3 head)
        {
            var box=crown;
            if(Aside) box.Expand(Spare*2);
            Vector3 a=transform.InverseTransformPoint(head), way=transform.InverseTransformPoint(eye)-a;
            float far=way.magnitude;
            return box.Contains(a) || box.IntersectRay(new Ray(a,way),out float at) && at<far;
        }
    }
}
