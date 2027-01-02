using System.Linq;
using UnityEngine;

namespace Conclusion.World
{
    // The lamps of the streets burn from dusk till dawn. Only the nearest ones are real lights.
    public sealed class Lamps65 : MonoBehaviour
    {
        const int Most=6; Transform[] lamps; readonly Light[] lit=new Light[Most]; float ask;
        void Start() { lamps=transform.Cast<Transform>().Where(t=>t.name=="Lamp65").ToArray(); }
        void Update()
        {
            var cam=Camera.main; float dark=1-DayLight.Share; if(!cam || lamps.Length==0) return;
            if(Time.time>=ask)
            {
                ask=Time.time+.7f; var eye=cam.transform.position; var near=dark<.35f?System.Array.Empty<Transform>():lamps.Where(l=>(l.position-eye).sqrMagnitude<55*55).OrderBy(l=>(l.position-eye).sqrMagnitude).Take(Most).ToArray();
                for(int i=0;i<Most;i++)
                {
                    if(i>=near.Length) { if(lit[i]) lit[i].enabled=false; continue; } if(!lit[i]) { var l=lit[i]=new GameObject("light").AddComponent<Light>(); l.transform.SetParent(transform,false); l.type=LightType.Point; l.color=new Color(1,.72f,.40f); l.range=11; l.shadows=LightShadows.None; }
                    lit[i].transform.position=near[i].TransformPoint(new Vector3(0,2.3f,-.5f)); lit[i].enabled=true;
                }
            }
            for(int i=0;i<Most;i++) if(lit[i] && lit[i].enabled) lit[i].intensity=6*Mathf.Clamp01((dark-.3f)*1.8f)*(.93f+.07f*Mathf.PerlinNoise(i*3.7f,Time.time*2.3f));
        }
    }
}
