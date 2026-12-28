using System.Collections.Generic;
using UnityEngine;

namespace Conclusion.World
{
    // The banners of the communities: one by the gate of every homestead that belongs to one, one by the well when it governs there.
    public sealed class Banners : MonoBehaviour
    {
        public HamletServer host;
        public GameObject mast, cloth;
        [Tooltip("Where the banner over the settlement stands")] public Vector2 well=new(-8.6f,73.2f);
        sealed class Pole { public Transform at, flag; public string realm=""; public int color=-1; public float height, top; }
        readonly Dictionary<string,Pole> poles=new();
        readonly List<string> gone=new();
        static readonly Dictionary<int,Material> dyes=new();
        static readonly int tint=Shader.PropertyToID("_BaseColor");
        float look;

        // One material for each colour. The cloth itself is white.
        public static void Dye(HamletServer host,GameObject flag,int color)
        {
            foreach(var r in flag.GetComponentsInChildren<Renderer>(true))
            {
                var all=r.sharedMaterials;
                for(int i=0;i<all.Length;i++)
                {
                    if(!all[i] || !all[i].name.StartsWith("Banner")) continue;
                    if(!dyes.TryGetValue(color,out var m) || !m)
                    {
                        m=new Material(all[i]){name="Banner "+color};
                        m.SetColor(tint,host.farm.realm.colors[color%host.farm.realm.colors.Length]);
                        dyes[color]=m;
                    }
                    all[i]=m;
                }
                r.sharedMaterials=all;
            }
        }
        // It turns with the wind and never hangs still.
        public static void Wave(Transform flag,float height,float phase)
        {
            float t=Time.time+phase;
            flag.localPosition=new Vector3(0,height,0);
            flag.localRotation=Quaternion.Euler(0,90+Mathf.Sin(t*.7f)*9+Mathf.Sin(t*2.3f)*3,Mathf.Sin(t*1.7f)*1.5f);
        }

        void Update()
        {
            if(!host || !mast || !cloth) return;
            if(Time.time>=look) { look=Time.time+.5f; Sort(); }
            var w=host.Campaign;
            foreach(var p in poles)
            {
                float top=p.Value.top;
                float want=w.stage==March.Fight && w.goal=="seat:"+p.Value.realm && p.Key==w.goal?Mathf.Lerp(top,1.4f,w.taken):top;
                p.Value.height=Mathf.MoveTowards(p.Value.height,want,Time.deltaTime*1.1f);
                Wave(p.Value.flag,p.Value.height,p.Value.at.position.x);
            }
        }
        void Sort()
        {
            gone.Clear();
            gone.AddRange(poles.Keys);
            foreach(var r in host.Realms)
            {
                foreach(int lot in r.lots) Hoist(lot==r.lot?"seat:"+r.id:"lot "+lot,r,host.BannerOf(lot),host.BannerTurn(lot),lot==r.lot?1:.72f);
                if(System.Array.IndexOf(r.lots,r.lot)<0) Hoist("seat:"+r.id,r,host.BannerOf(r.lot),host.BannerTurn(r.lot),1);
                if(r.village) Hoist("well",r,host.land?host.land.Rest(new Vector3(well.x,0,well.y)):new Vector3(well.x,0,well.y),180,1);
            }
            foreach(var k in gone) { Destroy(poles[k].at.gameObject); poles.Remove(k); }
        }
        void Hoist(string key,RealmNews r,Vector3 at,float turn,float size)
        {
            gone.Remove(key);
            if(!poles.TryGetValue(key,out var p))
            {
                p=new Pole{at=Instantiate(mast,at,Quaternion.Euler(0,turn,0),transform).transform,top=5,height=1.4f};
                p.at.name="Banner "+key;
                p.flag=Instantiate(cloth,p.at).transform;
                poles[key]=p;
            }
            if(p.realm!=r.id || p.color!=r.color) { p.realm=r.id; p.color=r.color; p.height=1.4f; Dye(host,p.flag.gameObject,r.color); }
            p.at.SetPositionAndRotation(at,Quaternion.Euler(0,turn,0));
            p.at.localScale=Vector3.one*size;
        }
    }
}
