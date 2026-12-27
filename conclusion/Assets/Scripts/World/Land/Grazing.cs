using System;
using UnityEngine;

namespace Conclusion.World
{
    // The numbers are ours.
    [Serializable] public sealed class HerdRules
    {
        [Tooltip("A herd stays on one glade for so long, game hours")] public float stayFrom=2, stayTo=5;
        [Tooltip("After a fright it keeps away for so long, game hours")] public float shunHours=4;
        [Tooltip("A new animal comes for the one that was killed, game hours after the carcass is gone")] public float returnHours=24;
        [Tooltip("Newcomers arrive where no player sees them, metres")] public float unseen=60;
        [Tooltip("One frightened animal takes along the others this near, metres")] public float alarm=28;
        [Tooltip("Relatives hunt this far from their store, metres")] public float reach=110;
    }

    // Animals that belong together and the glades they go round.
    [Serializable] public sealed class Herd
    {
        [Tooltip("The same number as on the animals")] public int id;
        public Vector2[] glades=Array.Empty<Vector2>();
        internal int at=-1;
        internal double until;
        internal Vector3 Place=>new(glades[at].x,0,glades[at].y);
    }

    // The herds go from glade to glade, flee from hunters together and grow again out of sight. The glades come with the scene.
    public sealed partial class HamletServer
    {
        [Tooltip("Herds that move about. Animals of other groups keep to one place")] public Herd[] herds=Array.Empty<Herd>();
        // Its own dice, so that the walk of a herd never changes a shot.
        readonly System.Random roam=new(1652);
        float grazed;

        internal Herd HerdOf(Prey p)=>p.herd==0?null:Array.Find(herds,h=>h.id==p.herd && h.glades.Length>0);
        double Stay()=>(hunt.herds.stayFrom+roam.NextDouble()*(hunt.herds.stayTo-hunt.herds.stayFrom))*3600;

        void HerdTick()
        {
            if(Time.time<grazed) return;
            grazed=Time.time+1;
            foreach(var h in herds)
            {
                if(h.glades.Length==0) continue;
                if(h.at<0) { Gather(h); continue; }
                if(Seconds<h.until) continue;
                h.until=Seconds+Stay();
                // Another glade that no other herd grazes now, if there is one.
                for(int i=0, next=roam.Next(h.glades.Length);i<h.glades.Length;i++, next=(next+1)%h.glades.Length)
                    if(next!=h.at && !Array.Exists(herds,o=>o!=h && o.at>=0 && o.glades.Length>0 && Vector2.Distance(o.glades[o.at],h.glades[next])<22)) { Lead(h,next); break; }
            }
        }

        // After a start and after a loaded game a herd belongs to the glade nearest to its first animal.
        void Gather(Herd h)
        {
            var one=Array.Find(wild,p=>p.herd==h.id && p.Alive);
            int best=0;
            if(one) for(int i=1;i<h.glades.Length;i++) if(Off(h.glades[i],one)<Off(h.glades[best],one)) best=i;
            h.until=Seconds+Stay();
            Lead(h,best);
            static float Off(Vector2 a,Prey p)=>Vector2.Distance(a,new Vector2(p.transform.position.x,p.transform.position.z));
        }

        void Lead(Herd h,int glade)
        {
            h.at=glade;
            int i=0;
            foreach(var p in wild) if(p.herd==h.id) p.Settle(h.Place+Quaternion.Euler(0,i++*120+h.id*40,0)*Vector3.forward*2.4f);
        }

        // One of a timid herd runs from somebody: the herd leaves for the glade that lies away from him, the ones near by run at once.
        internal void Scare(Prey p,Vector3 from,Fighter by)
        {
            if(HerdOf(p) is not {} h) return;
            Vector2 here=new(p.transform.position.x,p.transform.position.z), him=new(from.x,from.z);
            int best=0;
            float most=float.NegativeInfinity;
            for(int i=0;i<h.glades.Length;i++)
            {
                float worth=Mathf.Min(90,Vector2.Distance(h.glades[i],him))+40*Vector2.Dot((h.glades[i]-here).normalized,(here-him).normalized)+(i==h.at?6:0);
                if(worth<=most) continue;
                most=worth;
                best=i;
            }
            h.until=Math.Max(h.until,Seconds+hunt.herds.shunHours*3600);
            if(best!=h.at) Lead(h,best);
            foreach(var o in wild)
                if(o!=p && o.herd==h.id && o.Alive && o.gameObject.activeSelf && o.Mood is Mood.Calm or Mood.Alert && o.Kind.shy && Vector3.Distance(o.transform.position,p.transform.position)<hunt.herds.alarm)
                    o.Flee(from,by);
        }

        // Where one of them has died the others do not stay long.
        void Mourn(Prey p)
        {
            if(HerdOf(p) is {} h) h.until=Math.Min(h.until,Seconds+600);
        }

        // A new animal comes only where nobody can see it appear.
        internal bool Unseen(Prey p,Vector3 at)
        {
            float far=p.herd==0?12:hunt.herds.unseen;
            return Fighters.TrueForAll(f=>f.Gone || Vector2.Distance(new Vector2(f.Place.x,f.Place.z),new Vector2(at.x,at.z))>far);
        }
    }
}
