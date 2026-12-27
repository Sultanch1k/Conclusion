using UnityEngine;

namespace Conclusion.World
{
    // A living flame: a candle or a stove. Only the room the hero is in is lit, light does not go through walls.
    public sealed class Glow : MonoBehaviour
    {
        Light flame;
        float strength, seed;
        House home;
        float ask;

        internal static void Kindle(Transform owner,float high,float range)
        {
            var g=new GameObject("Glow");
            g.transform.SetParent(owner,false);
            // Before the stove and over the candle, where the fire is seen.
            g.transform.localPosition=high>2?new Vector3(0,1.1f,-1.05f):new Vector3(0,high+.3f,-.5f);
            var l=g.AddComponent<Light>();
            l.type=LightType.Point;
            l.color=new Color(1,.70f,.38f);
            l.range=range;
            l.shadows=LightShadows.None;
            l.enabled=false;
            var glow=g.AddComponent<Glow>();
            glow.flame=l;
            glow.strength=high>2?5.5f:2.3f;
            glow.seed=owner.position.x*7+owner.position.z*3;
        }

        void Update()
        {
            if(Time.time>=ask) { ask=Time.time+.5f; home=House.Around(transform.position,.3f); }
            bool on=home && home==House.Within;
            if(flame.enabled!=on) flame.enabled=on;
            // By day the fire is only a warm spot.
            if(on) flame.intensity=strength*Mathf.Lerp(1,.45f,DayLight.Share)*(.86f+.14f*Mathf.PerlinNoise(seed,Time.time*3.1f)+.05f*Mathf.Sin(Time.time*17+seed));
        }
    }
}
