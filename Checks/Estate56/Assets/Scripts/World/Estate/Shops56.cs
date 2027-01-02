using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Conclusion.World
{
    // [ТЕСТ] The rest of the fifty shops: the same ten trades in every country. Names and numbers of the nine old ones and of the five stations stay as they were.
    public sealed partial class HamletServer
    {
        static readonly Firm store56=new(){id="Store",name="Крамниця",price=2000,fee=18,guests=12,need=Item.Board,daily=3,gives=Item.Nails,givesN=4,serves="Купити цвяхів",gain="4 цвяхи в господарство",breaks="Розсохся прилавок",mend=new Price[]{new(Item.Board,8),new(Item.Nails,8)}};
        internal Address AddressOf(Firm p)=>Market56 && Addresses.Current?Array.Find(Addresses.Current.list,a=>a.firm==p.id && a.deed is Deed56.Shop or Deed56.Station):null;
        public Firm FirmAt(Address a)=>a==null || a.firm==""?null:Array.Find(Firms.places,p=>p.id==a.firm);
        void OpenShops()
        {
            // The rules are a file of the project: the world works on a copy of its own.
            // What is not written in the file (holdings and shops with the places that Ferry48 gave them) does not copy itself: without this they fall back to the old map.
            var from=farm; farm=Instantiate(farm); farm.lairs=from.lairs; farm.firms=JsonUtility.FromJson<FirmRules>(JsonUtility.ToJson(from.firms));
            var list=new List<Firm>(farm.firms.places); var old=list.ToArray();
            foreach(var a in Addresses.Current.list)
            {
                if(a.deed!=Deed56.Shop || list.Exists(p=>p.id==a.firm)) continue;
                string kind=a.firm.Split('_')[0]; var like=kind=="Store"?store56:Array.Find(old,p=>p.id==kind);
                if(like==null) { Debug.LogError("REALTY no trade for "+a.id+" "+a.firm); continue; }
                var p=JsonUtility.FromJson<Firm>(JsonUtility.ToJson(like));
                p.id=a.firm; p.name=a.name; p.keeper=""; p.side=a.side; p.at=a.at; p.turn=a.turn; p.guests=Mathf.Max(1,Mathf.RoundToInt(like.guests*Rules56.trade));
                list.Add(p);
            }
            farm.firms.places=list.ToArray();
        }

        // Is there a place left for a house on this yard when this thing stands here too?
        internal bool LeavesRoom(Buildable b,Vector3 at,float turn)
        {
            int lot=Abode; if(!Market56 || b.id==HouseId || b.flat && b.kind!=SiteKind.Field || lot<0 || lot>=land.lots.Length || land.LotAt(at)!=lot || Array.Exists(family,_=>false)) return true;
            if(buildings.Exists(x=>x.Lot==lot && x.Rule.id==HouseId)) return true;
            var house=Array.Find(farm.build.list,x=>x.id==HouseId); var l=land.lots[lot]; if(house==null) return true;
            var mine=Quaternion.Euler(0,turn,0); var size=house.size; float dx=size.x/2+.4f, dz=size.z/2+.4f;
            for(int q=0;q<2;q++)
            {
                var way=Quaternion.Euler(0,l.turn+q*90,0);
                for(float x=-l.half.x;x<=l.half.x;x+=1) for(float z=-l.half.y;z<=l.half.y;z+=1)
                {
                    var c=new Vector3(l.at.x,at.y,l.at.y)+Quaternion.Euler(0,l.turn,0)*new Vector3(x,0,z); bool good=true;
                    for(int sx=-1;sx<2 && good;sx+=2) for(int sz=-1;sz<2 && good;sz+=2) good=l.Holds(c+way*new Vector3(dx*sx,0,dz*sz));
                    if(!good || Cross(c,way,dx,dz,at,mine,b.size.x/2,b.size.z/2)) continue;
                    foreach(var o in buildings) if(o.Lot==lot && o.Rule.spot!=Spot.Room && Cross(c,way,dx,dz,o.transform.position,o.transform.rotation,o.Rule.size.x/2,o.Rule.size.z/2)) { good=false; break; }
                    if(good && Vector2.Distance(new Vector2(c.x,c.z),l.gate)>dz+1) return true;
                }
            }
            return false;
        }
        // Two rectangles on the ground, by the separating sides.
        internal static bool Cross(Vector3 a,Quaternion ra,float ax,float az,Vector3 b,Quaternion rb,float bx,float bz)
        {
            var d=b-a; d.y=0; Vector3 a1=ra*Vector3.right, a2=ra*Vector3.forward, b1=rb*Vector3.right, b2=rb*Vector3.forward;
            bool Apart(Vector3 n)=>Mathf.Abs(Vector3.Dot(d,n))>ax*Mathf.Abs(Vector3.Dot(a1,n))+az*Mathf.Abs(Vector3.Dot(a2,n))+bx*Mathf.Abs(Vector3.Dot(b1,n))+bz*Mathf.Abs(Vector3.Dot(b2,n));
            return !(Apart(a1) || Apart(a2) || Apart(b1) || Apart(b2));
        }
    }
    // [ТЕСТ] An office is no property: it is never sold and never lost together with a home. Only its own duties keep it.
    public static class Office56
    {
        public enum State { Active, Deputy, Vacant }
        public static State Of(double now,double lastDuty,double day,double deputy=3,double vacant=7) { double d=Math.Max(0,now-lastDuty)/day; return d>=vacant?State.Vacant:d>=deputy?State.Deputy:State.Active; }
    }
}
