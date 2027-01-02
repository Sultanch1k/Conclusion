using System;
using System.IO;
using Unity.Netcode;
using UnityEngine;

namespace Conclusion.World
{
    // Letters about property. What is behind a door is told only to those who may be there.
    public sealed partial class Link
    {
        byte[] hostLook56; int hostLookAt=-1;
        byte[] HostLook()
        {
            if(hostLookAt==Time.frameCount) return hostLook56;
            hostLookAt=Time.frameCount; hostLook56??=new byte[Person]; EncodeInto(hostLook56,host.player.GetComponent<VillagerPose>().Seen); return hostLook56;
        }
        readonly byte[] veil56=new byte[Person];
        // Somebody in another room is for everybody else only a mark at the door of that house, deep under the ground.
        byte[] Veiled(Vector3 at,int room,byte[] look)
        {
            if(!Lands.Beyond(at) || Lands.RoomAt(at)==room) return look;
            Buffer.BlockCopy(look,0,veil56,0,Person); var p=host.Outer(at)+Vector3.down*60;
            BitConverter.TryWriteBytes(veil56.AsSpan(0),p.x); BitConverter.TryWriteBytes(veil56.AsSpan(4),p.y); BitConverter.TryWriteBytes(veil56.AsSpan(8),p.z);
            for(int i=12;i<Person;i++) veil56[i]=0; var none=new Look{at=p,item=(byte)Item.Count}; EncodeInto(veil56,none);
            return veil56;
        }
        int roomsAt=-1, roomsTold;
        void TellRoom(Member m)
        {
            if(!host.Market56) return;
            int key=host.RoomKey(m.who); int works=host.BuildRevision; if(key==m.insideKey && works==m.insideWorks && Time.unscaledTime<m.insideNext) return;
            // Nobody has gone through a door: such letters wait for their turn, or all rooms are told about in one frame.
            if(roomsAt!=Time.frameCount) { roomsAt=Time.frameCount; roomsTold=0; }
            if(key==m.insideKey && roomsTold>=4) return;
            roomsTold++; using var _=Gauge.At("n.room");
            m.insideWorks=works; m.insideKey=key; m.insideNext=Time.unscaledTime+(Crowded?4:2);
            var now=JsonUtility.ToJson(host.RoomLandFor(m.who)); if(now==m.inside) return;
            m.inside=now; Send("room",m.client,w=>Pack(w,now));
        }
        void TellRealty(Member m)
        {
            if(!host.Market56 || Time.unscaledTime<m.mineNext) return;
            m.mineNext=Time.unscaledTime+(Crowded?3:1);
            if(host.Book56(m.book56) is {} book) { m.book56=book.ver; var text=JsonUtility.ToJson(book); Send("realty",m.client,w=>Pack(w,text)); }
            var page=host.Mine56(m.who.Fighter); if(page==null) return;
            double clock=page.clock; page.clock=0; var now=JsonUtility.ToJson(page);
            // The clock alone is no news: every computer counts the seconds itself, once a minute it is set right.
            if(now==m.mine56 && m.mineAt==(int)(clock/60)) return;
            m.mine56=now; m.mineAt=(int)(clock/60); page.clock=clock; var full=JsonUtility.ToJson(page); Send("mine56",m.client,w=>Pack(w,full));
        }
        internal void AskEstate(EstateAct what,string id,int a,int b,string text,long nonce) => Beg(w=>{ w.Write((byte)Ask.Estate); w.Write((byte)what); w.Write(id ?? ""); w.Write(a); w.Write(b); w.Write(text ?? ""); w.Write(nonce); });

        RoomLand lateRoom; readonly System.Collections.Generic.List<Book56> lateBooks=new(); Mine56 lateMine;
        void SeeInside(ulong _,FastBufferReader data) { if(stage==Stage.Visiting) Open(data,r=>{ var l=JsonUtility.FromJson<RoomLand>(Unpack(r)); if(host && host.Visiting) host.See(l); else lateRoom=l; }); }
        void SeeBook(ulong _,FastBufferReader data) { if(stage==Stage.Visiting) Open(data,r=>{ var l=JsonUtility.FromJson<Book56>(Unpack(r)); if(host && host.Visiting) host.See(l); else lateBooks.Add(l); }); }
        void SeeMine(ulong _,FastBufferReader data) { if(stage==Stage.Visiting) Open(data,r=>{ var l=JsonUtility.FromJson<Mine56>(Unpack(r)); if(host && host.Visiting) host.See(l); else lateMine=l; }); }
        void CatchUp56()
        {
            if(lateRoom!=null) host.See(lateRoom); lateRoom=null;
            foreach(var b in lateBooks) host.See(b); lateBooks.Clear();
            if(lateMine!=null) host.See(lateMine); lateMine=null;
        }
    }
}
