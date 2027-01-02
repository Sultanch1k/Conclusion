using UnityEngine;

namespace Conclusion.World
{
    // A light out of doors: a lantern after dusk, or the fire of a forge or a kiln while somebody works at it.
    public sealed class Lamp : MonoBehaviour
    {
        public Light flame;
        public float strength=4;
        [Tooltip("The spot of the one who keeps the fire. Empty is a lantern")] public Standing master;
        public Neighbour keeper;
        [Tooltip("Burns only while something is being made at the place of work below")] public bool craft;
        public WorldSite site;
        [Tooltip("Seen only while the fire burns")] public GameObject glow;
        float seed, now;

        void Awake()
        {
            seed=transform.position.x*3+transform.position.z;
            if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null) enabled=false;
        }
        void Update()
        {
            // The coals of a forge glow on for a while after the last blow.
            float want=craft?site && site.Shop!=null && site.Shop.Busy?1:0:master?keeper && keeper.Goal==master?1:0:1-Mathf.Clamp01(DayLight.Share*2.5f);
            now=Mathf.MoveTowards(now,want,Time.deltaTime*(want>now?.8f:.15f));
            bool on=now>.02f;
            if(flame.enabled!=on) flame.enabled=on;
            if(glow && glow.activeSelf!=on) glow.SetActive(on);
            if(on) flame.intensity=strength*now*Mathf.Lerp(1,.5f,DayLight.Share)*(.84f+.16f*Mathf.PerlinNoise(seed,Time.time*2.7f));
        }
    }
}
