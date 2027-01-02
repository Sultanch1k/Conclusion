using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Conclusion.World
{
    // What a person looks like at one moment. The host reads it off the figure, a guest puts it on.
    public struct Look
    {
        public const byte Down=1, Rest=2, Swings=4, Aims=8, Armoured=16;
        public static readonly string[] Tools={null,"Tool_Axe","Tool_Pick","Tool_Sickle"};
        public Vector3 at;
        public float turn, speed, hop, pull, yaw, pitch;
        // The horse under a rider. On the wire it takes the places of the tool and the gesture, which a rider has not, and two bytes more.
        public uint mount;
        public byte motion, tool, item, flags, shots, hurts;
        public bool Has(byte flag)=>(flags&flag)!=0;
        // A missing snapshot can hide the entire pause between two punches.
        // Reserve the high three bits for the server's strike number modulo eight.
        public int StrikeNumber
        {
            get=>flags>>5;
            set=>flags=(byte)((flags&31)|((value&7)<<5));
        }
        public bool StartsStrike(bool wasStriking,int previous)
            =>Has(Swings) && (!wasStriking || StrikeNumber!=previous);
        public Vector3 Way
        {
            get => Quaternion.Euler(pitch,yaw,0)*Vector3.forward;
            set
            {
                if(value.sqrMagnitude<1e-6f) return;
                var e=Quaternion.LookRotation(value).eulerAngles;
                pitch=e.x>180?e.x-360:e.x;
                yaw=e.y;
            }
        }

        static byte Share(float v)=>(byte)Mathf.RoundToInt(Mathf.Clamp01(v)*255);
        static ushort Angle(float v)=>(ushort)(Mathf.RoundToInt(Mathf.Repeat(v,360)/360*65536)&0xffff);
        internal static void Put(BinaryWriter w,Vector3 v) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
        internal static Vector3 Point(BinaryReader r)=>new(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        public void Write(BinaryWriter w)
        {
            Put(w,at);
            w.Write(Angle(turn)); w.Write(Share(speed/24)); w.Write(Share(hop)); w.Write(Share(pull)); w.Write(Angle(yaw)); w.Write((sbyte)Mathf.Clamp(pitch,-90,90));
            bool rides=item==(byte)Item.Horse;
            w.Write(rides?(byte)(mount>>24):motion); w.Write(rides?(byte)(mount>>16):tool); w.Write((ushort)mount); w.Write(item); w.Write(flags); w.Write(shots); w.Write(hurts);
        }
        public static Look Read(BinaryReader r)
        {
            var l=new Look{at=Point(r),turn=r.ReadUInt16()*360f/65536,speed=r.ReadByte()*24f/255,hop=r.ReadByte()/255f,pull=r.ReadByte()/255f,yaw=r.ReadUInt16()*360f/65536,pitch=r.ReadSByte()};
            l.motion=r.ReadByte(); l.tool=r.ReadByte(); uint low=r.ReadUInt16(); l.item=r.ReadByte(); l.flags=r.ReadByte(); l.shots=r.ReadByte(); l.hurts=r.ReadByte();
            if(l.item==(byte)Item.Horse) { l.mount=(uint)l.motion<<24 | (uint)l.tool<<16 | low; l.motion=l.tool=0; }
            if(l.motion>(byte)VillagerPose.Motion.Read || l.tool>=Tools.Length || l.item>(byte)Item.Count) throw new InvalidDataException();
            return l;
        }
        // An animal has only a place and a turn. Use a fixed-width position.
        public const int Small=8;
        // Cover both edges of the 2 km map with room beyond the shore.
        const float Fine=30;
        public void WritePlace(BinaryWriter w)
        {
            foreach(float v in new[]{at.x,at.y,at.z}) w.Write((short)Mathf.Clamp(Mathf.RoundToInt(v*Fine),short.MinValue,short.MaxValue));
            w.Write(Angle(turn));
        }
        public static Look ReadPlace(BinaryReader r)=>new(){at=new Vector3(r.ReadInt16()/Fine,r.ReadInt16()/Fine,r.ReadInt16()/Fine),turn=r.ReadUInt16()*360f/65536};
        // Places glide, everything else belongs to the nearer moment. A long step is a jump to a new place.
        public static Look Between(in Look a,in Look b,float k)
        {
            var l=k<.5f?a:b;
            if((a.at-b.at).sqrMagnitude>16) return l;
            l.at=Vector3.Lerp(a.at,b.at,k);
            l.turn=Mathf.LerpAngle(a.turn,b.turn,k);
            l.yaw=Mathf.LerpAngle(a.yaw,b.yaw,k);
            l.pitch=Mathf.Lerp(a.pitch,b.pitch,k);
            l.speed=Mathf.Lerp(a.speed,b.speed,k);
            l.hop=Mathf.Lerp(a.hop,b.hop,k);
            return l;
        }
    }

    // The part of an animal or a robber that its own pose does not know.
    public struct Beast
    {
        public Mood mood;
        public float health, pace;
        public byte hits, blows, howls, loot, arrows;
        public const int Size=9;
        public void Write(BinaryWriter w) { w.Write((byte)mood); w.Write((ushort)Mathf.Clamp(Mathf.CeilToInt(health*10),0,65535)); w.Write((byte)Mathf.Clamp(Mathf.RoundToInt(pace*20),0,255)); w.Write(hits); w.Write(blows); w.Write(howls); w.Write(loot); w.Write(arrows); }
        public static Beast Read(BinaryReader r)
        {
            var b=new Beast{mood=(Mood)r.ReadByte(),health=r.ReadUInt16()/10f,pace=r.ReadByte()/20f,hits=r.ReadByte(),blows=r.ReadByte(),howls=r.ReadByte(),loot=r.ReadByte(),arrows=r.ReadByte()};
            return b.mood<=Mood.Dead?b:throw new InvalidDataException();
        }
    }

    // A person or an animal that lives on another computer. Shows the past a little, so that movement stays even.
    public sealed class Puppet : MonoBehaviour
    {
        struct Frame { public double t; public Look look; public Beast beast; public bool gone; }
        readonly List<Frame> frames=new();
        public Look Now { get; private set; }
        public Transform Bed { get; internal set; }
        public int Waiting=>frames.Count;

        public void Push(double t,in Look look,in Beast beast=default,bool gone=false)
        {
            if(frames.Count>0 && t<=frames[^1].t) return;
            if(frames.Count>40) frames.RemoveAt(0);
            frames.Add(new Frame{t=t,look=look,beast=beast,gone=gone});
        }

        // Moved by hand, without letters from the server.
        internal void Show(in Look l) { Now=l; transform.SetPositionAndRotation(l.at,Quaternion.Euler(0,l.turn,0)); }
        public void Step(double t)
        {
            while(frames.Count>1 && frames[1].t<=t) frames.RemoveAt(0);
            if(frames.Count==0) return;
            var a=frames[0];
            var b=frames.Count>1?frames[1]:a;
            float k=b.t>a.t?Mathf.Clamp01((float)((t-a.t)/(b.t-a.t))):0;
            var near=k<.5f?a:b;
            if(gameObject.activeSelf==near.gone) gameObject.SetActive(!near.gone);
            if(near.gone) return;
            Now=a.gone || b.gone?near.look:Look.Between(a.look,b.look,k);
            transform.SetPositionAndRotation(Now.at,Quaternion.Euler(0,Now.turn,0));
            if(TryGetComponent<Prey>(out var prey)) prey.Mimic(near.beast);
        }
    }
}
