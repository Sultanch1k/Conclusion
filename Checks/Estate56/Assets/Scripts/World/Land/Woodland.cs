using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    // Any tree, boulder or berry bush of the big forest can be worked. A place of work appears where somebody needs it
    // and goes away when it is whole and nobody is there, so thousands of trees cost nothing.
    public sealed partial class HamletServer
    {
        const string Tag="Wild ";
        const float Arm=1.4f, Forgotten=20;
        readonly Dictionary<int,WorldSite> wilds=new();
        readonly List<int> idle=new();
        Forest woods;
        public Forest Woods => woods?woods:woods=FindAnyObjectByType<Forest>();

        // A place of work by its name, also one that nobody has touched yet.
        public WorldSite SiteNamed(string name)
        {
            if(string.IsNullOrEmpty(name)) return null;
            if(!name.StartsWith(Tag,StringComparison.Ordinal)) return Array.Find(sites,s=>s.name==name);
            return int.TryParse(name.Substring(Tag.Length),NumberStyles.None,CultureInfo.InvariantCulture,out int id)?Wild(id):null;
        }
        public WorldSite Wild(int id)
        {
            if(wilds.TryGetValue(id,out var s) && s) { s.Asked=Time.unscaledTime; return s; }
            var kind=Woods?Woods.Of(id):null;
            if(kind==null || kind.units<=0) return null;
            s=new GameObject(Tag+id).AddComponent<WorldSite>();
            s.transform.SetParent(Woods.transform,false);
            s.transform.position=Woods.Place(id);
            s.Belong(id,kind.gives,kind.units,Woods.Girth(id),Spent);
            s.access.position=StandBy(id,player.transform.position,out var stand)?stand:s.transform.position;
            s.Asked=Time.unscaledTime;
            return wilds[id]=s;
        }
        // Where a man stands who comes from there.
        bool StandBy(int id,Vector3 from,out Vector3 stand)
        {
            var at=Woods.Place(id);
            var way=Vector3.Scale(from-at,new Vector3(1,0,1)).normalized;
            float far=Woods.Girth(id)+.6f;
            for(int i=0;i<4;i++)
            {
                stand=at+Quaternion.Euler(0,i*90,0)*(way==Vector3.zero?Vector3.back:way)*far;
                if(NavMesh.SamplePosition(stand,out var hit,.7f,NavMesh.AllAreas) && Vector3.Distance(hit.position,at)<far+1) { stand=hit.position; return true; }
            }
            stand=at;
            return false;
        }
        bool Claim(int id,Vector3 stand)
        {
            var s=Wild(id);
            if(s) s.access.position=stand;
            return s;
        }

        void Spent(WorldSite s) => Woods.Cut(s.Wild,s.Rest(Seconds+Woods.Of(s.Wild).hours*3600),Seconds,Worker(s.transform.position));
        // Whoever stands beside the tree, to let it fall the other way.
        Vector3? Worker(Vector3 at)
        {
            Vector3? best=null;
            float near=3.2f;
            void Consider(Transform t)
            {
                if(!t || !t.gameObject.activeInHierarchy) return;
                float d=Vector3.Distance(t.position,at);
                if(d>=near) return;
                near=d;
                best=t.position;
            }
            Consider(player.transform);
            foreach(var r in family) if(r) Consider(r.transform);
            foreach(var c in Company) Consider(c.who);
            return best;
        }

        // Once a game minute on the server.
        bool Regrow()
        {
            if(!Woods) return false;
            bool any=false;
            foreach(var (id,s) in wilds)
            {
                // A tree does not come back around somebody.
                double rest=Woods.Of(id).hours*3600;
                // Looking around every stump is dear, so only where the time has come.
                if(!s.Due(Seconds,rest) || s.units<=0 && Worker(s.transform.position)!=null || !s.Mend(Seconds,rest)) continue;
                Woods.Heal(id);
                any=true;
            }
            Woods.Age(Seconds);
            Tidy();
            return any;
        }
        void Tidy()
        {
            idle.Clear();
            foreach(var (id,s) in wilds) if(!s || s.Whole && s.Occupant==null && s!=Work && Time.unscaledTime-s.Asked>Forgotten) idle.Add(id);
            foreach(int id in idle)
            {
                if(wilds[id]) Destroy(wilds[id].gameObject);
                wilds.Remove(id);
            }
            if(Visiting && Woods) Woods.Age(Seconds);
        }

        // For the disk everything that is not whole, for the guests only what is begun: the rest goes as a short list of numbers.
        SiteData[] CaptureSites(bool all)
        {
            var list=new List<SiteData>();
            foreach(var s in sites) if(s.Product!=Item.Count) list.Add(s.Capture());
            foreach(var s in wilds.Values) if(s && !s.Whole && (all || s.units>0)) list.Add(s.Capture());
            return list.ToArray();
        }
        void RestoreSites(SiteData[] list)
        {
            foreach(var d in list)
            {
                var s=SiteNamed(d.id);
                if(!s || s.Product==Item.Count) continue;
                s.Restore(d);
                if(s.Wild>=0 && d.units<=0) Woods.Cut(s.Wild,d.restoreAt>0?d.restoreAt:s.Rest(Seconds+Woods.Of(s.Wild).hours*3600),Seconds);
            }
        }
        bool sawWoods;
        void SeeWoods(Land l)
        {
            RestoreSites(l.sites);
            if(!Woods) return;
            var gone=new HashSet<int>();
            for(int i=0;i+1<l.cut.Length;i+=2)
            {
                int id=l.cut[i];
                if(Woods.Of(id) is not { units: >0 }) continue;
                gone.Add(id);
                if(!Woods.Gone(id)) Woods.Cut(id,l.cut[i+1]*3600.0,Seconds,sawWoods?Worker(Woods.Place(id)):null);
            }
            sawWoods=true;
            var old=Woods.Cuts();
            for(int i=0;i<old.Length;i+=2) if(!gone.Contains(old[i])) Woods.Heal(old[i]);
            // What the letter does not mention is whole or gone.
            idle.Clear();
            foreach(var (id,s) in wilds) if(!s || s!=Work && !s.Whole && !Array.Exists(l.sites,x=>x.id==s.name)) idle.Add(id);
            foreach(int id in idle) { if(wilds[id]) Destroy(wilds[id].gameObject); wilds.Remove(id); }
        }
    }
}
