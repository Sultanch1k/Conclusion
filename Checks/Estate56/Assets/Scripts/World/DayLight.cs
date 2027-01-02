using UnityEngine;

namespace Conclusion.World
{
    // View of the host clock: sun path, dusk, moonlight and the matching nature bed.
    public sealed class DayLight : MonoBehaviour
    {
        public HamletServer host;
        public Light sun;
        public AudioSource day, night;
        public float sunrise=5.5f, sunset=20.5f;
        Color sunColor, sky, equator, ground, fog;
        float intensity, noon, yaw;
        Material dome;

        void Start()
        {
            sunColor=sun.color; intensity=sun.intensity;
            noon=sun.transform.eulerAngles.x; yaw=sun.transform.eulerAngles.y; rise=sunrise; set=sunset; north=yaw;
            sky=RenderSettings.ambientSkyColor; equator=RenderSettings.ambientEquatorColor; ground=RenderSettings.ambientGroundColor;
            fog=RenderSettings.fogColor;
            if(RenderSettings.skybox) RenderSettings.skybox=dome=new Material(RenderSettings.skybox);
        }

        void OnDestroy() { if(dome) Destroy(dome); }

        // Where the light comes from, degrees on the compass of the world. The moon stands still, so it helps at night too.
        static float rise=5.5f, set=20.5f, north=-30;
        public static float Now { get; private set; }
        public static float Heading(double seconds) { float h=(float)((seconds/3600+8)%24); return Mathf.Repeat((h<rise || h>set || Mathf.SmoothStep(0,1,Mathf.Min(h-rise+1,set+1-h)/2)<.02f?north+150:north+Mathf.Lerp(-55,55,Mathf.InverseLerp(rise,set,h)))+180,360); }
        public static float Share { get; private set; }=1;
        // 0 at night, 1 in full day, with a two hour dawn and dusk.
        public float Daylight(float hour) => Mathf.SmoothStep(0,1,Mathf.Min(hour-sunrise+1,sunset+1-hour)/2);

        void LateUpdate()
        {
            float hour=(float)((host.Seconds/3600+8)%24);
            float light=Share=Daylight(hour); Now=Heading(host.Seconds);
            float t=Mathf.InverseLerp(sunrise,sunset,hour);
            float height=Mathf.Sin(t*Mathf.PI);
            float gold=(1-Mathf.SmoothStep(0,1,height*1.9f))*light;
            bool moon=light<.02f || hour<sunrise || hour>sunset;
            if(moon)
            {
                sun.transform.rotation=Quaternion.Euler(48,yaw+150,0);
                sun.color=new Color(.62f,.74f,1);
                sun.intensity=.42f*(1-Mathf.Clamp01(light*2));
            }
            else
            {
                sun.transform.rotation=Quaternion.Euler(Mathf.Lerp(7,noon,Mathf.Clamp01(height*1.15f)),yaw+Mathf.Lerp(-55,55,t),0);
                sun.color=Color.Lerp(sunColor,new Color(1,.62f,.34f),gold);
                sun.intensity=intensity*Mathf.Clamp01(light*2-1);
            }
            var dusk=new Color(.38f,.45f,.66f);
            Color Tint(Color c)=>Color.Lerp(c*dusk*.95f,Color.Lerp(c,c*new Color(1.05f,.86f,.72f),gold),light);
            RenderSettings.ambientSkyColor=Tint(sky);
            RenderSettings.ambientEquatorColor=Tint(equator);
            RenderSettings.ambientGroundColor=Tint(ground);
            RenderSettings.fogColor=Color.Lerp(new Color(.13f,.19f,.30f),Color.Lerp(fog,new Color(.93f,.72f,.55f),gold*.7f),light);
            if(dome) { dome.SetFloat("_Day",light); dome.SetFloat("_Gold",gold); }
            float nature=Loudness.Get(Mix.Nature);
            day.volume=nature*light;
            night.volume=nature*(1-light);
        }
    }
}
