using UnityEngine;

namespace Conclusion.World
{
    // The blue fire over buried silver, the pit that grows under the pick and the chest at its bottom.
    public sealed class Wisp : MonoBehaviour
    {
        public ParticleSystem[] fires;
        public Light glow;
        public Transform earth, chest;
        public float strength=5;
        Belongings pack;
        float now=1, seen, seed;
        static GameObject look;

        internal static void Over(Belongings b)
        {
            if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            if(!look) look=Resources.Load<GameObject>("Wisp");
            if(!look) return;
            var w=Instantiate(look,b.transform.position,Quaternion.Euler(0,b.transform.position.x*37%360,0),b.transform).GetComponent<Wisp>();
            w.pack=b;
            w.seen=b.Share;
            w.seed=b.transform.position.z;
        }
        void Update()
        {
            seen=Mathf.MoveTowards(seen,pack.Share,Time.deltaTime*.25f);
            earth.gameObject.SetActive(seen>.02f);
            earth.localScale=new Vector3(.4f+.6f*seen,.25f+.75f*seen,.4f+.6f*seen);
            chest.gameObject.SetActive(seen>.55f);
            chest.localPosition=Vector3.up*Mathf.Lerp(-.55f,-.02f,Mathf.InverseLerp(.55f,1,seen));
            bool burns=pack.Buried;
            foreach(var f in fires) { var e=f.emission; if(e.enabled!=burns) e.enabled=burns; }
            now=Mathf.MoveTowards(now,burns?1:0,Time.deltaTime);
            glow.enabled=now>.01f;
            glow.intensity=strength*now*(1-.6f*DayLight.Share)*(.75f+.25f*Mathf.PerlinNoise(seed,Time.time*2.1f));
        }
    }
}
