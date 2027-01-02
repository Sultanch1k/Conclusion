using UnityEngine;

namespace Conclusion.World
{
    // Wings of the mill and running water. Only a look, every computer turns its own.
    public sealed class Turning : MonoBehaviour
    {
        [Tooltip("Degrees a second around the own Z axis")] public float spin;
        [Tooltip("The surface drifts this much a second")] public Vector2 drift;
        Material own;
        Vector2 passed;
        void Start()
        {
            if(drift!=Vector2.zero && TryGetComponent<Renderer>(out var r)) own=r.material;
        }
        void Update()
        {
            if(spin!=0) transform.Rotate(0,0,spin*Time.deltaTime,Space.Self);
            if(!own) return;
            passed+=drift*Time.deltaTime;
            passed=new Vector2(passed.x%1,passed.y%1);
            own.mainTextureOffset=passed;
        }
        void OnDestroy() { if(own) Destroy(own); }
    }
}
