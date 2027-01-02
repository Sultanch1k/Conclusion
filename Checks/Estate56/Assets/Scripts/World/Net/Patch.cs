using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Conclusion.World
{
    // A long text that changes a little goes over the wire as what has changed since the text the other side has.
    public static class Patch
    {
        readonly struct Piece { public readonly int at, size, sign; public Piece(int a,int s,int h) { at=a; size=s; sign=h; } }
        // Pieces end with a comma or an opening bracket: one value each.
        static List<Piece> Cut(string s)
        {
            var l=new List<Piece>(s.Length/8+1); int from=0; uint h=2166136261;
            for(int i=0;i<s.Length;i++)
            {
                h=(h^s[i])*16777619;
                if(s[i] is ',' or '{' or '[' || i==s.Length-1) { l.Add(new Piece(from,i+1-from,(int)h)); from=i+1; h=2166136261; }
            }
            return l;
        }
        static uint Sum(string s) { uint h=2166136261; foreach(char c in s) h=(h^c)*16777619; return h; }

        public static byte[] Make(string old,string now)
        {
            var a=Cut(old); var b=Cut(now); Dictionary<int,int> where=null;
            bool Same(int i,int j)=>i<a.Count && j<b.Count && a[i].sign==b[j].sign && a[i].size==b[j].size && string.CompareOrdinal(old,a[i].at,now,b[j].at,a[i].size)==0;
            using var s=new MemoryStream(); using var w=new BinaryWriter(s);
            w.Write(Sum(old)); w.Write(Sum(now));
            var fresh=new StringBuilder(); int copyAt=0, copy=0;
            void Flush() { if(copy==0 && fresh.Length==0) return; w.Write(copyAt); w.Write(copy); w.Write(fresh.ToString()); fresh.Clear(); copy=0; }
            int k=0;
            for(int j=0;j<b.Count;j++)
            {
                if(!Same(k,j) && !Same(k+1,j+1) && b[j].size>9)
                {
                    // Something has come in between or gone: look where the old text goes on.
                    if(where==null) { where=new(); for(int i=a.Count-1;i>=0;i--) if(a[i].size>9) where[a[i].sign]=i; }
                    if(where.TryGetValue(b[j].sign,out int at) && Same(at,j)) k=at;
                }
                if(Same(k,j))
                {
                    if(fresh.Length>0 || copy>0 && copyAt+copy!=a[k].at) Flush();
                    if(copy==0) copyAt=a[k].at;
                    copy+=a[k].size;
                }
                else fresh.Append(now,b[j].at,b[j].size);
                k++;
            }
            Flush(); w.Write(-1); w.Flush();
            return s.ToArray();
        }
        // Throws when the letter was written for another text.
        public static string Apply(string old,BinaryReader r)
        {
            if(old==null || r.ReadUInt32()!=Sum(old)) throw new InvalidDataException("A change of another text");
            uint sum=r.ReadUInt32(); var b=new StringBuilder(old.Length+64);
            for(int at;(at=r.ReadInt32())>=0;)
            {
                int n=r.ReadInt32(); if(n<0 || at+(long)n>old.Length || b.Length>8<<20) throw new InvalidDataException();
                b.Append(old,at,n); b.Append(r.ReadString());
            }
            var now=b.ToString(); return Sum(now)==sum?now:throw new InvalidDataException("A broken change");
        }
    }
}
