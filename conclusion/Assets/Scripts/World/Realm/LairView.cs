using UnityEngine;

namespace Conclusion.World
{
    // The mast of a holding: bare while a band sits there, afterwards with the colours of the one who holds it.
    public sealed class LairView : MonoBehaviour
    {
        public HamletServer host;
        public string id="";
        [Tooltip("The Host, the Crown, everybody else")] public Transform[] flags={};
        public float top=5, bottom=1.6f;
        Lair lair;
        float height, look;
        int shown=-2;

        void Start() { lair=System.Array.Find(host.farm.lairs.places,l=>l.id==id); height=top; }
        void Update()
        {
            if(lair==null) return;
            if(Time.time>=look)
            {
                look=Time.time+.4f;
                int now=host.HolderOf(lair) is {} d?Mathf.Min((int)d.flag,2):-1;
                if(now!=shown) { if(shown!=-2) height=bottom; shown=now; for(int i=0;i<flags.Length;i++) flags[i].gameObject.SetActive(i==now); }
            }
            if(shown<0) return;
            height=Mathf.MoveTowards(height,top,Time.deltaTime*1.1f);
            Banners.Wave(flags[shown],height,lair.at.x);
        }
    }
}
