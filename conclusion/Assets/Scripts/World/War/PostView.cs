using UnityEngine;

namespace Conclusion.World
{
    // The flag of a post. It shows whose the place is, comes down while it is being taken and flutters a little.
    public sealed class PostView : MonoBehaviour
    {
        public HamletServer host;
        public string id="";
        [Tooltip("In the order of the sides")] public Transform[] flags={};
        public float top=5, bottom=1.6f;
        Outpost post;
        float height, look;
        Side shown;

        void Start()
        {
            post=System.Array.Find(host.farm.war.posts,p=>p.id==id);
            height=top;
            shown=post==null?Side.Host:host.HolderOf(post);
            Show();
        }
        void Show() { for(int i=0;i<flags.Length;i++) flags[i].gameObject.SetActive(i==(int)shown); }
        void Update()
        {
            if(post==null) return;
            if(Time.time>=look)
            {
                look=Time.time+.25f;
                var now=host.HolderOf(post);
                if(now!=shown) { shown=now; height=bottom; Show(); }
            }
            var w=host.Campaign;
            float want=w.stage==March.Fight && w.goal==id?Mathf.Lerp(top,bottom,w.taken):top;
            height=Mathf.MoveTowards(height,want,Time.deltaTime*1.1f);
            var f=flags[(int)shown];
            f.localPosition=new Vector3(0,height,0);
            float t=Time.time+post.at.x;
            f.localRotation=Quaternion.Euler(0,90+Mathf.Sin(t*.7f)*9+Mathf.Sin(t*2.3f)*3,Mathf.Sin(t*1.7f)*1.5f);
        }
    }
}
