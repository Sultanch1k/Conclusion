using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    // What everybody sees at the court of the king: the grille, the banners, the fires, and the ground that glows before the great blow.
    public sealed class RoyalCourt : MonoBehaviour
    {
        public HamletServer host;
        public Transform grille;
        public BoxCollider bars;
        public NavMeshObstacle block;
        public Transform[] pennants={};
        public Light[] fires={};
        [Tooltip("A flat ring one metre wide")] public Transform warning;
        public AudioSource source;
        public AudioClip gate;
        Vector3 rest;
        float open=1, near;
        bool shut, first=true;

        void Awake() { rest=grille.localPosition; warning.gameObject.SetActive(false); }
        void Update()
        {
            var w=host.Campaign;
            bool closed=w.goal==HamletServer.Court && w.side!=Side.Crown && host.HolderOf(host.Goal)==Side.Crown && (w.stage==March.Way || w.stage==March.Fight && w.court<=1);
            if(closed!=shut || first)
            {
                if(!first && gate) source.PlayOneShot(gate,Loudness.Get(Mix.Effects));
                shut=closed; first=false;
                bars.enabled=block.enabled=closed;
            }
            open=Mathf.MoveTowards(open,shut?0:1,Time.deltaTime/(shut?1.2f:2.6f));
            grille.localPosition=rest+Vector3.up*(Mathf.SmoothStep(0,1,open)*6.3f);
            bool sweep=w.sweep && host.Crowned && host.Crowned.gameObject.activeSelf;
            if(warning.gameObject.activeSelf!=sweep) { warning.gameObject.SetActive(sweep); near=0; }
            if(sweep)
            {
                near=Mathf.Min(1,near+Time.deltaTime/host.farm.war.sweepWarn);
                warning.position=host.Crowned.transform.position+Vector3.up*.09f;
                warning.localScale=Vector3.one*(host.farm.war.sweepReach*Mathf.Lerp(.35f,1,near));
            }
            if(!host.player || (host.player.transform.position-transform.position).sqrMagnitude>130*130) return;
            for(int i=0;i<pennants.Length;i++) pennants[i].localRotation=Quaternion.Euler(4+3*Mathf.Sin(Time.time*2+i),0,2*Mathf.Sin(Time.time+i));
            for(int i=0;i<fires.Length;i++)
            {
                float k=1+.2f*Mathf.Sin(Time.time*13+i)+.1f*Mathf.Sin(Time.time*24);
                fires[i].intensity=2.2f*k;
                fires[i].transform.localScale=new Vector3(.3f,.7f*k,.3f);
            }
        }
    }
}
