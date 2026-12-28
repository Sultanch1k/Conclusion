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
        string whose="";

        void Start()
        {
            post=System.Array.Find(host.farm.war.posts,p=>p.id==id);
            height=top;
            shown=post==null?Side.Host:host.HolderOf(post);
            Show();
        }
        void Show()
        {
            if(shown==Side.Free && flags.Length>2 && host.RealmNamed(whose=host.RealmHolding(post)) is {} r) Banners.Dye(host,flags[2].gameObject,r.color);
            for(int i=0;i<flags.Length;i++) flags[i].gameObject.SetActive(i==(int)shown);
        }
        void Update()
        {
            if(post==null) return;
            if(Time.time>=look)
            {
                look=Time.time+.25f;
                var now=host.HolderOf(post);
                if(now!=shown || now==Side.Free && whose!=host.RealmHolding(post)) { shown=now; height=bottom; Show(); }
            }
            var w=host.Campaign;
            float want=w.stage==March.Fight && w.goal==id?Mathf.Lerp(top,bottom,w.taken):top;
            height=Mathf.MoveTowards(height,want,Time.deltaTime*1.1f);
            var f=flags[(int)shown];
            Banners.Wave(f,height,post.at.x);
        }
    }
}
