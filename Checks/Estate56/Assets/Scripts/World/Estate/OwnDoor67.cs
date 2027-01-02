using System;
using System.Collections.Generic;
using UnityEngine;

namespace Conclusion.World
{
    // Block 67: the door of one's own room is deep in the hall of an inn and looked like any other. From the street a sign hangs over the entrance,
    // inside it moves to the very door, and a lamp burns over it.
    public sealed partial class HamletServer
    {
        public const float OwnDoorSeen=70;
        static readonly Dictionary<RoomDoor,House> hallOf67=new();
        GameObject lamp67; RoomDoor lit67;
        static House Hall67(RoomDoor d)
        {
            if(hallOf67.TryGetValue(d,out var h) && h) return h; h=null; foreach(var x in House.All) if(x && x.Called=="Корчма" && x.Inside(d.transform.position+d.transform.forward*.9f)) { h=x; break; } return hallOf67[d]=h;
        }
        // Where the sign hangs now and what it says. Nothing while he is in a room or far away.
        public (Vector3 at,string text)? OwnDoorSign()
        {
            if(!Market56 || !player || Realty?.rooms==null || Lands.RoomAt(player.transform.position)>=0) return null; var me=player.transform.position; RoomDoor mine=null; string name=null;
            foreach(var r in Realty.rooms) { if(!r.own) continue; foreach(var d in doors56) if(d && !d.Out && d.home!=null && d.home.id==r.door && (!mine || (d.transform.position-me).sqrMagnitude<(mine.transform.position-me).sqrMagnitude)) { mine=d; name=r.name; } }
            Lamp67(mine); if(!mine || (mine.transform.position-me).magnitude>OwnDoorSeen) return null;
            if(Hall67(mine) is {} hall && !hall.Inside(me)) return (hall.Doorway+Vector3.up*2.5f,"Вхід до вашої кімнати");
            return (mine.transform.position+Vector3.up*1.9f,AtDoor(me,mine)?"Двері:  "+name:"▼  "+name);
        }
        void Lamp67(RoomDoor d)
        {
            if(Dedicated.Headless || d==lit67 && (lamp67 || !d)) return; if(lamp67) Destroy(lamp67); lit67=d; if(!d) return;
            lamp67=new GameObject("lamp of the own door"); lamp67.transform.SetParent(d.transform,false); lamp67.transform.localPosition=new(.62f,1.95f,.3f); var l=lamp67.AddComponent<Light>(); l.type=LightType.Point; l.color=new Color(1,.74f,.38f); l.range=5; l.intensity=3; l.shadows=LightShadows.None;
            var ball=GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(ball.GetComponent<Collider>()); ball.transform.SetParent(lamp67.transform,false); ball.transform.localScale=new(.13f,.19f,.13f); var r=ball.GetComponent<Renderer>(); r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; if(Resources.Load<Material>("Glint67") is {} m) { r.sharedMaterial=m; var b=new MaterialPropertyBlock(); b.SetColor("_BaseColor",new Color(1,.72f,.34f,1)); r.SetPropertyBlock(b); }
        }
    }
}
