using System;
using UnityEngine;

namespace Conclusion.World
{
    // The country around the hamlet: how far it goes, how high the ground is and what the places are called.
    public sealed partial class Lands : MonoBehaviour
    {
        [Serializable] public sealed class Place { public string name; public Vector2 at; public float radius=20; [Tooltip("Shown on the map")] public bool chart=true; public Side side; }
        // A free clearing where one homestead fits.
        [Serializable] public sealed class Lot { public string name; public Vector2 at, half, gate, inward;
            [Tooltip("Whose land it is. His subjects settle here")] public Side side;
            // Inside the fence line, and farther than this from it.
            public float turn;
            public bool Holds(Vector3 p,float edge=0)
            {
                float dx=p.x-at.x, dz=p.z-at.y;
                if(turn==0) return Mathf.Abs(dx)<=half.x-edge && Mathf.Abs(dz)<=half.y-edge;
                float a=turn*Mathf.Deg2Rad, c=Mathf.Cos(a), s=Mathf.Sin(a);
                return Mathf.Abs(dx*c-dz*s)<=half.x-edge && Mathf.Abs(dx*s+dz*c)<=half.y-edge;
            }
        }

        [Tooltip("People walk from minus this to plus this")] public float half=200;
        public Terrain ground;
        public Place[] places=Array.Empty<Place>();
        public Lot[] lots=Array.Empty<Lot>();
        [Tooltip("The same land drawn from above, north is up")] public Texture2D chart;
        [Tooltip("Metres shown by the picture, side to side")] public float chartSize=400;

        public float Height(Vector3 p)=>ground && !Beyond(p)?ground.SampleHeight(p)+ground.transform.position.y:0;
        public Vector3 Rest(Vector3 p) { p.y=Mathf.Max(0,Height(p)); return p; }

        // The nearest place whose bounds a man has entered, or null in the open country.
        public Place At(Vector3 p)
        {
            Place best=null;
            float near=1;
            foreach(var x in places)
            {
                float d=Vector2.Distance(x.at,new Vector2(p.x,p.z))/Mathf.Max(1,x.radius);
                if(d>=near) continue;
                near=d;
                best=x;
            }
            return best;
        }
        public static string Side(Vector2 way)
        {
            string[] names={"північ","північний схід","схід","південний схід","південь","південний захід","захід","північний захід"};
            return names[Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(way.x,way.y)*Mathf.Rad2Deg,360)/45)%8];
        }
        // A spot by the name of the nearest place, or by the way to it from there.
        public string Whither(Vector3 at,bool brief=false)
        {
            var spot=new Vector2(at.x,at.z);
            Place best=null;
            float near=float.MaxValue;
            foreach(var p in places)
            {
                if(!p.chart || Array.Exists(lots,l=>l.name==p.name)) continue;
                float d=(p.at-spot).magnitude-p.radius;
                if(d>=near) continue;
                near=d;
                best=p;
            }
            if(best==null) return "";
            var off=spot-best.at;
            return brief || near<15?best.name:$"{best.name}, {Mathf.RoundToInt(off.magnitude/10)*10} м на {Side(off)}";
        }
        // The number of the lot at this point, or -1.
        public int LotAt(Vector3 p)=>Array.FindIndex(lots,l=>l.Holds(p));
        // From 0 to 1 on the picture.
        public Vector2 OnChart(Vector3 p)=>new(Mathf.Clamp01(p.x/chartSize+.5f),Mathf.Clamp01(p.z/chartSize+.5f));
    }
}
