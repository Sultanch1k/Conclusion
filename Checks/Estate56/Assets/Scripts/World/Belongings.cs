using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World
{
    [Serializable] public sealed class PackData { public string id, owner="", name=""; public Vector3 at; public Amount[] goods={}; public double until; public float wear=1, dug; }

    // What a defeated player had with him. It lies where he fell until he comes for it.
    public sealed class Belongings : MonoBehaviour
    {
        // The key of the owner is known only to the host.
        public string Owner { get; internal set; }
        public string Name { get; internal set; }
        public Stock Goods { get; internal set; }
        // Somebody has thrown it away, so anybody may take it. After a day the rain and the mice do.
        public bool Free=>string.IsNullOrEmpty(Name);
        internal double Until;
        // How much is left of the armour in it.
        internal float Wear=1;
        // Old silver in the ground: it has to be dug out first. See Hoards.
        public bool Hoard { get; internal set; }
        internal float Dug;
        internal int Deep=1;
        public bool Buried=>Hoard && Dug<Deep;
        public float Share=>Hoard?Mathf.Clamp01(Dug/Deep):1;
    }

    public sealed partial class HamletServer
    {
        [Header("Belongings left after a defeat")] public GameObject bundle;
        public readonly List<Belongings> Packs=new();
        int packed;

        Belongings PutPack(PackData d)
        {
            bool hoard=d.id.StartsWith("Hoard ");
            var g=bundle && !hoard?Instantiate(bundle,d.at,Quaternion.Euler(0,(d.at.x*37+d.at.z*53)%360,0),transform):new GameObject();
            g.transform.position=d.at;
            g.name=d.id;
            var b=g.AddComponent<Belongings>();
            b.Owner=d.owner;
            b.Name=d.name;
            b.Until=d.until;
            b.Wear=d.wear;
            b.Goods=new Stock(1<<20,farm.stack);
            Fill(b.Goods,d.goods);
            b.Hoard=hoard;
            b.Deep=Silver.dig;
            b.Dug=d.dug;
            if(hoard) Wisp.Over(b);
            Packs.Add(b);
            return b;
        }
        PackData[] CapturePacks(bool open=true)=>Array.ConvertAll(Packs.ToArray(),b=>new PackData{id=b.name,owner=open?b.Owner:"",name=b.Name,at=b.transform.position,until=open?b.Until:0,wear=b.Wear,dug=open?b.Dug:Mathf.Floor(b.Dug),goods=open || b.Free && !b.Buried?List(i=>b.Goods[i]):Array.Empty<Amount>()});
        void RestorePacks(PackData[] list)
        {
            // What lies where it lay stays the same thing, so that nothing blinks on the screens of the guests.
            foreach(var b in Packs.ToArray())
            {
                var same=Array.Find(list,d=>d.id==b.name && (d.at-b.transform.position).sqrMagnitude<1e-4f && d.owner==b.Owner && d.name==b.Name);
                if(same!=null) { Fill(b.Goods,same.goods); b.Wear=same.wear; b.Dug=same.dug; continue; }
                Packs.Remove(b);
                Destroy(b.gameObject);
            }
            foreach(var d in list)
            {
                if(!Packs.Exists(b=>b.name==d.id)) PutPack(d);
                if(d.id.StartsWith("Pack ") && int.TryParse(d.id.Substring(5),out int n)) packed=Math.Max(packed,n);
            }
        }

        // Everything moves in one step: a thing is either in the backpack or on the ground, never in both.
        internal Belongings Leave(Stock bag,string owner,string name,Vector3 at)
        {
            if(NavMesh.SamplePosition(at,out var ground,2.5f,NavMesh.AllAreas)) at=ground.position;
            var b=Packs.Find(x=>x.Owner==owner && (x.transform.position-at).sqrMagnitude<2.25f);
            for(var i=(Item)0;i<Item.Count;i++)
            {
                int n=bag[i];
                // The horse runs home by itself.
                if(n<=0 || i==Item.Horse) continue;
                if(!b) b=PutPack(new PackData{id="Pack "+(++packed),owner=owner,name=name,at=at});
                bag.MoveTo(b.Goods,i,n);
            }
            return b;
        }

        // Things a player does not want any more. They lie in front of him and belong to whoever takes them.
        public bool Drop(string sender,Item item,int n)
        {
            if(!Active || sender!=Owner || Helpless || (uint)item>=(uint)Item.Count || n<=0 || Bag[item]<n) return false;
            if(!Visiting) return PutDown(Hero,item,n);
            if(!Link.Current) return false;
            Link.Current.AskDrop(item,n);
            return true;
        }
        // Torn armour stays torn, whoever carries it next.
        static float Tear(Item item,int n,float mine,float theirs)=>item==Item.Armour && n>0?Mathf.Min(mine,theirs):theirs;
        internal bool PutDown(Fighter f,Item item,int n)
        {
            var who=f.At;
            var bag=f.Bag;
            if((uint)item>=(uint)Item.Count || n<=0 || bag[item]<n) return false;
            var at=who.position+who.forward*1.1f;
            if(Physics.Linecast(who.position+Vector3.up*.8f,at+Vector3.up*.8f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) at=who.position;
            if(NavMesh.SamplePosition(at,out var ground,1.5f,NavMesh.AllAreas)) at=ground.position;
            var b=Packs.Find(x=>x.Free && !x.Hoard && (x.transform.position-at).sqrMagnitude<2.25f);
            if(!b)
            {
                // The oldest heap gives way, so that a world never drowns in rubbish.
                var heaps=Packs.FindAll(x=>x.Free && !x.Hoard);
                if(heaps.Count>=Heaps) { heaps.Sort((x,y)=>x.Until.CompareTo(y.Until)); Clear(heaps[0]); }
                b=PutPack(new PackData{id="Pack "+(++packed),at=at});
            }
            b.Until=Seconds+DropHours*3600;
            b.Wear=Tear(item,n,f.ArmourLeft,b.Goods[Item.Armour]>0?b.Wear:1);
            bag.MoveTo(b.Goods,item,n);
            if(bag[Item.Armour]==0) f.ArmourLeft=1;
            SaveSoon();
            return true;
        }
        const int Heaps=40, DropHours=24;
        void Clear(Belongings b) { Packs.Remove(b); Destroy(b.gameObject); }
        void HeapTick()
        {
            HoardTick();
            foreach(var b in Packs.ToArray()) if(b.Free && b.Until>0 && Seconds>=b.Until) Clear(b);
        }
        // What lies in a heap, in a few words.
        public static string Contents(Belongings b)
        {
            if(b.Buried) return b.Dug>0?$"Скарб, викопано {Mathf.RoundToInt(b.Share*100)}%":"Синій вогонь над скарбом";
            string text="";
            int kinds=0;
            for(var i=(Item)0;i<Item.Count;i++)
            {
                if(b.Goods[i]==0) continue;
                if(++kinds<=2) text+=(kinds>1?", ":"")+Labels.Name(i)+(b.Goods[i]>1?" ×"+b.Goods[i]:"");
            }
            return kinds>2?text+" і ще "+(kinds-2):text;
        }

        internal string Collect(Belongings b,Fighter f)
        {
            if(b.Buried) return Dig(b,f);
            var bag=f.Bag;
            string who=f.Key;
            if(!b.Free && b.Owner!=who) return "Це речі іншого гравця: "+b.Name;
            int moved=0;
            string found=b.Free?Contents(b):null;
            for(var i=(Item)0;i<Item.Count;i++)
            {
                int n=b.Goods[i];
                while(n>0 && !bag.Fits(i,n)) n--;
                if(n<=0) continue;
                f.ArmourLeft=Tear(i,n,b.Wear,bag[Item.Armour]>0?f.ArmourLeft:i==Item.Armour?1:f.ArmourLeft);
                if(b.Goods.MoveTo(bag,i,n)) moved+=n;
            }
            if(moved==0) return "Наплічник повний";
            SaveSoon();
            if(b.Goods.Used>0) return "Решта не вмістилася. Поверніться по неї ще раз";
            Clear(b);
            // Nobody is struck down again over his own bundle before he can stand up with it.
            if(found==null) f.graceUntil=Mathf.Max(f.graceUntil,Time.time+12);
            return found!=null?"Підібрано:  "+found:"Ви повернули свої речі";
        }
        public bool Mine(Belongings b)=>!b.Free && (Visiting?b.Name==Link.PlayerName:b.Owner==Owner);
    }
}
