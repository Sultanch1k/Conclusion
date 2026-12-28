using System;
using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    // The look of a shop, a tavern or a school: where the keeper stands, where people come up, sit or learn, and what blocks the way.
    // While it is being built the whole place is one block. When it stands, people walk between its parts.
    public sealed class Premises : MonoBehaviour
    {
        [Serializable] public struct Block { public Vector3 at, size; }
        [Tooltip("Where one speaks to the keeper")] public Transform desk;
        [Tooltip("Behind the counter, looking at the guests")] public Standing keeper;
        public Standing[] guests=Array.Empty<Standing>();
        [Tooltip("Figures on the benches of a school, as many are seen as there are pupils")] public GameObject[] pupils=Array.Empty<GameObject>();
        public Block[] blocks=Array.Empty<Block>();
        [Tooltip("Goods on the shelves, one group for each shelf in use")] public GameObject[] wares=Array.Empty<GameObject>();
        // The navmesh keeps its own half a metre from every hole, so the holes are smaller than the things: otherwise nobody fits behind a counter.
        const float Slim=.3f;
        HamletServer host;
        Building at;
        float ask;

        void Awake() { foreach(var p in pupils) if(p) p.SetActive(false); }

        internal void Open(HamletServer server,Building b)
        {
            host=server;
            at=b;
            foreach(var x in blocks)
            {
                var g=new GameObject("Block");
                g.transform.SetParent(transform,false);
                g.transform.localPosition=x.at;
                g.AddComponent<BoxCollider>().size=x.size;
                var hole=g.AddComponent<NavMeshObstacle>();
                hole.shape=NavMeshObstacleShape.Box;
                hole.size=new Vector3(Mathf.Max(.04f,x.size.x-Slim*2),x.size.y,Mathf.Max(.04f,x.size.z-Slim*2));
                hole.carving=true;
                hole.carvingTimeToStationary=0;
            }
            if(b.Site && desk) b.Site.access.position=desk.position;
        }

        void Update()
        {
            if(!host || Time.time<ask) return;
            ask=Time.time+.5f;
            var v=host.VenueAt(at);
            int seated=v!=null && v.Kept && host.OpenNow(v.Kind)?v.Data.pupils:0, full=0;
            if(v!=null) foreach(var s in v.Data.shelves) if(s.has>0) full++;
            for(int i=0;i<pupils.Length;i++) if(pupils[i] && pupils[i].activeSelf!=i<seated) pupils[i].SetActive(i<seated);
            for(int i=0;i<wares.Length;i++) if(wares[i] && wares[i].activeSelf!=i<full) wares[i].SetActive(i<full);
        }
    }
}
