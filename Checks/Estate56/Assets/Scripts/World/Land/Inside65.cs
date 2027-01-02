using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Conclusion.World
{
    // Block 65: rooms of the five countries. What hangs on the walls, stands on the tables and warms the house is their own.
    public sealed partial class Homesteads
    {
        // Everybody sits in his inn as people sit there. The counter, the fire and the way to the hired rooms at the far wall stay where they were.
        static readonly Dictionary<Side,(string wall,string dado,string ground,Piece[] things)> inns65=new()
        {
            [Side.Crown]=("White","Crimson","Floor",new[]{P("Counter",-2.3f,1.5f),P("Barrels",-2.6f,2.65f),P("Kegs",0,2.85f),P("Hearth",3.05f,2.4f),P("LongTable",-2.6f,-1.2f,90),P("Bench",-3.55f,-1.2f,90),P("Bench",-1.65f,-1.2f,90),P("Table",2.5f,-1.5f),P("Seat",2.5f,-.8f,180),P("Seat",2.5f,-2.2f),P("Cupboard",3.8f,.5f,90),P("Runner",0,-.9f),P("Candle",3.8f,-2.9f),P("Candle",-3.8f,.9f)}),
            [Side.Free]=("Daub","WoodDark","Dust",new[]{P("Counter",-2.3f,1.3f),P("Barrels",-2.6f,2.65f),P("Kegs",0,2.85f),P("Hearth",3.05f,2.4f),P("LongTable",2.6f,-1.3f,90),P("Bench",1.65f,-1.3f,90),P("Bench",3.55f,-1.3f,90),P("Drum",-3.3f,-2.4f),P("Kegs",-3.3f,-.6f,90),P("Stool",-2.3f,-.9f),P("Stool",-2.4f,-1.8f),P("Pelt",-1.9f,-1.3f),P("Candle",3.8f,.9f)}),
            [Side.Tsar]=("Log","LeafGreen","Wood",new[]{P("Counter",-2.3f,1.5f),P("Barrels",-2.6f,2.65f),P("Kegs",0,2.85f),P("Hearth",3.05f,2.4f),P("LongTable",-2.6f,-1.2f,90),P("Bench",-3.55f,-1.2f,90),P("Bench",-1.65f,-1.2f,90),P("LongTable",2.6f,-1.4f,90),P("Bench",1.65f,-1.4f,90),P("Bench",3.55f,-1.4f,90),P("Candle",3.8f,.9f),P("Candle",-3.8f,.9f)}),
            [Side.Khan]=("White","Blue","Floor",new[]{P("Counter",-2.3f,1.5f),P("Cupboard",-3.1f,2.95f),P("Cupboard",-1.7f,2.95f),P("Vase",0,2.9f),P("Hearth",3.05f,2.4f),P("Divan",-3.45f,-1.2f,90),P("Divan",3.45f,-1.2f,270),P("Rug",-1.9f,-1.9f),P("Rug",-1.9f,-.5f),P("Rug",1.9f,-1.9f),P("Rug",1.9f,-.5f),P("Table",-2.1f,-1.2f,90),P("Table",2.1f,-1.2f,90),P("Vase",3.8f,.9f),P("Candle",-3.8f,.95f)}),
        };
        // The plan of this very building: two inns are two halls, and a house of townspeople belongs to the country it stands in.
        Hall Local65(Hall p,Transform t)
        {
            bool inn=t.name=="Inn"; if(!inn && t.name!="TownHouse") return p; var side=Nearest(t.position); var own=inn && inns65.TryGetValue(side,out var k)?k:(p.wall,p.dado,p.ground,p.things);
            return new Hall{name=p.name,x=p.x,half=p.half,back=p.back,front=p.front,floor=p.floor,porch=p.porch,high=p.high,lintel=p.lintel,top=p.top,turn=p.turn,aside=p.aside,blockAt=p.blockAt,block=p.block,wall=own.Item1,dado=own.Item2,ground=own.Item3,things=own.Item4,side=side};
        }

        static GameObject Ware65(Side side,char what)=>Resources.Load<GameObject>($"Arch/In_{side}_{what}");
        static GameObject Hang65(GameObject look,Transform at,Vector3 local,float turn)
        {
            var g=Instantiate(look,at); g.name=look.name; g.transform.localPosition=local; g.transform.localRotation=Quaternion.Euler(0,turn,0); return g;
        }
        // A stove of tiles in the west and the north, the white one elsewhere. It is as big as the common one.
        static readonly bool[] tiled65={false,true,false,true,false};
        void Adorn65(House h,Transform room,Side side)
        {
            bool sacred=h.Called is "Церква" or "Мечеть" or "Посольська церква";
            foreach(Transform p in room)
            {
                if(p.name=="Hearth" && tiled65[(int)side] && Ware65(side,'S') is {} stove) { foreach(Transform old in p) old.gameObject.SetActive(false); Hang65(stove,p,Vector3.zero,0); }
                if(!sacred && p.name=="LongTable" && h.Called!="Ратуша" && Ware65(side,'T') is {} laid) foreach(int s in new[]{-1,1}) Hang65(laid,p,new Vector3(1.1f*s,.835f,0),s<0?0:180);
            }
            if(sacred || h.walls.Length<4) return; int first=Mathf.Abs(Mathf.RoundToInt(h.transform.position.x+h.transform.position.z))%2; bool hall=halls.ContainsKey(h); float x=h.inner.x, z=h.inner.y, skin=hall?.07f:0;
            // Along the back wall, then the two at the sides, as they are seen from the room.
            for(int w=1;w<4;w++)
            {
                float half=w==1?x:z; var busy=new List<(float at,float half)>(); if(w>1) busy.Add((hall?-z*.45f:0,hall?.55f:.9f));
                foreach(Transform p in room) { if(Size(p.name) is not {} box || box.size.y<1.15f && p.name!="Banner") continue; var at=p.localPosition; var q=p.localRotation*box.size; float wide=Mathf.Abs(w==1?q.x:q.z)/2, deep=Mathf.Abs(w==1?q.z:q.x)/2; if((w==1?z-at.z:w==2?at.x+x:x-at.x)<deep+.6f) busy.Add((w==1?at.x:at.z,wide)); }
                // The way to the rooms for hire.
                if(h.Called=="Корчма" && w==1) busy.Add((1.55f,.7f));
                int most=hall && half>4?3:1; for(int n=0;n<most;n++)
                {
                    float best=float.NaN; for(float a=-half+.8f;a<=half-.8f;a+=.2f) if(!busy.Any(b=>Mathf.Abs(b.at-a)<b.half+.72f) && (float.IsNaN(best) || Mathf.Abs(a)<Mathf.Abs(best))) best=a; if(float.IsNaN(best)) break; busy.Add((best,.8f));
                    if(Ware65(side,(first+n+w)%2==0?'A':'B') is not {} thing) break; var g=Hang65(thing,h.transform,w==1?new(best,0,z-skin):new((x-skin)*(w==2?-1:1),0,best),w==1?0:w==2?-90:90); g.transform.SetParent(h.walls[w],true);
                }
            }
        }
    }
}
