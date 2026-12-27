using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    [Serializable] public sealed class PackData { public string id, owner="", name=""; public Vector3 at; public Amount[] goods={}; }

    // What a defeated player had with him. It lies where he fell until he comes for it.
    public sealed class Belongings : MonoBehaviour
    {
        // The key of the owner is known only to the host.
        public string Owner { get; internal set; }
        public string Name { get; internal set; }
        public Stock Goods { get; internal set; }
    }

    public sealed partial class HamletServer
    {
        [Header("Belongings left after a defeat")] public GameObject bundle;
        public readonly List<Belongings> Packs=new();
        int packed;

        Belongings PutPack(PackData d)
        {
            var g=bundle?Instantiate(bundle,d.at,Quaternion.Euler(0,(d.at.x*37+d.at.z*53)%360,0),transform):new GameObject();
            g.transform.position=d.at;
            g.name=d.id;
            var b=g.AddComponent<Belongings>();
            b.Owner=d.owner;
            b.Name=d.name;
            b.Goods=new Stock(1<<20,farm.stack);
            Fill(b.Goods,d.goods);
            Packs.Add(b);
            return b;
        }
        PackData[] CapturePacks(bool open=true)=>Array.ConvertAll(Packs.ToArray(),b=>new PackData{id=b.name,owner=open?b.Owner:"",name=b.Name,at=b.transform.position,goods=open?List(i=>b.Goods[i]):Array.Empty<Amount>()});
        void RestorePacks(PackData[] list)
        {
            foreach(var b in Packs) Destroy(b.gameObject);
            Packs.Clear();
            foreach(var d in list)
            {
                PutPack(d);
                if(d.id.StartsWith("Pack ") && int.TryParse(d.id.Substring(5),out int n)) packed=Math.Max(packed,n);
            }
        }

        // Everything moves in one step: a thing is either in the backpack or on the ground, never in both.
        // [ПРОПОЗИЦІЯ] What is held or worn stays with its owner, LOGIC Р1 leaves this open.
        internal Belongings Leave(Stock bag,Item held,bool worn,string owner,string name,Vector3 at)
        {
            if(NavMesh.SamplePosition(at,out var ground,2.5f,NavMesh.AllAreas)) at=ground.position;
            var b=Packs.Find(x=>x.Owner==owner && (x.transform.position-at).sqrMagnitude<2.25f);
            for(var i=(Item)0;i<Item.Count;i++)
            {
                int n=bag[i]-(hunt.defeat.keepsHeld && (i==held && i is not Item.Food || i==Item.Armour && worn)?1:0);
                if(n<=0) continue;
                if(!b) b=PutPack(new PackData{id="Pack "+(++packed),owner=owner,name=name,at=at});
                bag.MoveTo(b.Goods,i,n);
            }
            return b;
        }

        internal string Collect(Belongings b,Stock bag,string who)
        {
            if(b.Owner!=who) return "Це речі іншого гравця: "+b.Name;
            int moved=0;
            for(var i=(Item)0;i<Item.Count;i++)
            {
                int n=b.Goods[i];
                while(n>0 && !bag.Fits(i,n)) n--;
                if(n>0 && b.Goods.MoveTo(bag,i,n)) moved+=n;
            }
            if(moved==0) return "Наплічник повний";
            SaveSoon();
            if(b.Goods.Used>0) return "Решта не вмістилася. Поверніться по неї ще раз";
            Packs.Remove(b);
            Destroy(b.gameObject);
            return "Ви повернули свої речі";
        }
        public bool Mine(Belongings b)=>Visiting?b.Name==Link.PlayerName:b.Owner==Owner;
    }
}
