using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Conclusion.World
{
    public enum Deed56 : byte { Yard, Flats, Inn, Shop, Station, Field, Common }
    // What an address is for ever. What a player builds there never changes it.
    public enum Grade : byte { Cottage, Farmstead, TownHouse, Mansion, Flat, Room, Trade, Post, Acre, Common }

    // One address of the map. The id, the place and the grade never change, whoever rules the land and whoever owns it.
    [Serializable] public sealed class Address
    {
        public string id="", name="", model="", firm="";
        public Deed56 deed; public Grade grade;
        // The country of the land when the world begins. Who rules it now is asked at the time of every payment.
        public Side side;
        // The number of the lot, or -1 when it is not a lot.
        public int lot=-1;
        public Vector2 at, half, gate; public float turn;
        // The building was missing on the approved map and stands only in the market world.
        public bool added;
    }

    // All addresses of the map: 290 yards, 25 houses with 8 flats, 10 inns, 50 shops, 5 stations, and 110 pieces of land beside them.
    public sealed class Addresses : MonoBehaviour
    {
        public Address[] list=Array.Empty<Address>();
        [Tooltip("Buildings that stand only in a world with the market")] public Transform added;
        public static Addresses Current { get; private set; }
        void Awake() { Current=this; index=null; if(added) added.gameObject.SetActive(false); }
        void OnDestroy() { if(Current==this) Current=null; }
        Dictionary<string,Address> index;
        public Address Of(string id)
        {
            index??=list.ToDictionary(a=>a.id);
            return id!=null && index.TryGetValue(id,out var a)?a:null;
        }
    }

    // Lots that are not yards. A room is a lot too, so the chest, the beds, the family and the work of a household need no second set of rules.
    public sealed partial class Lands
    {
        public const int Flat=1000, Acre=1400, Room=2000, Doors=8;
        // Rooms stand on a grid of their own beyond the edge of the map, so far apart that nobody hears or touches his neighbour.
        const float Away=1400, Step=60; const int Row=32;
        // Wider than the room, so that a thing by the wall is still on the lot. The walls themselves keep it inside.
        public static readonly Vector2 RoomHalf=new(4.3f,3.3f);
        readonly Dictionary<int,Lot> made=new();

        public static bool IsRoom(int lot)=>lot>=Flat && lot<Acre || lot>=Room;
        public static bool IsFlat(int lot)=>lot>=Flat && lot<Acre;
        public static bool IsInnRoom(int lot)=>lot>=Room;
        public static Vector3 CellOf(int lot) { int n=lot>=Room?400+lot-Room:lot-Flat; return new Vector3(Away+n%Row*Step,0,-900+n/Row*Step); }
        // The room under this point, or -1.
        public static int RoomAt(Vector3 p)
        {
            if(p.x<Away-Step/2) return -1;
            int x=Mathf.RoundToInt((p.x-Away)/Step), z=Mathf.RoundToInt((p.z+900)/Step);
            if((uint)x>=Row || z<0) return -1;
            int n=z*Row+x;
            return n>=400?Room+n-400:n<200?Flat+n:-1;
        }
        public static bool Beyond(Vector3 p)=>p.x>=Away-Step/2;
        public bool Has(int lot)=>At(lot)!=null;
        // Null when there is no such lot.
        public Lot At(int lot)
        {
            if(lot<0) return null;
            if(lot<lots.Length) return lots[lot];
            if(made.TryGetValue(lot,out var l)) return l;
            if(!Addresses.Current) return null;
            var all=Addresses.Current.list;
            if(IsRoom(lot))
            {
                var c=CellOf(lot);
                // The side of an inn room is not known from its number: the registry tells it.
                var house=IsFlat(lot)?Array.FindAll(all,a=>a.deed==Deed56.Flats).ElementAtOrDefault((lot-Flat)/Doors):null;
                if(IsFlat(lot) && house==null) return null;
                l=new Lot{name=house!=null?$"{house.name}, квартира {(lot-Flat)%Doors+1}":"Кімната в заїзді",at=new Vector2(c.x,c.z),half=RoomHalf,gate=new Vector2(c.x,c.z-RoomHalf.y),inward=Vector2.up,side=house?.side ?? World.Side.Host};
            }
            else
            {
                var a=Array.FindAll(all,x=>x.deed==Deed56.Field).ElementAtOrDefault(lot-Acre);
                if(a==null) return null;
                l=new Lot{name=a.name,at=a.at,half=a.half,gate=a.gate,inward=(a.at-a.gate).normalized,side=a.side,turn=a.turn};
            }
            return made[lot]=l;
        }
    }
}
