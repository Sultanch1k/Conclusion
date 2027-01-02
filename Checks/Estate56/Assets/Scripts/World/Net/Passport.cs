using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace Conclusion.World
{
    // Who comes in is who he says. The private key never leaves the player's computer: he signs a fresh question of the server.
    // The server remembers the print of the key at the first visit, and then nobody else can come under that name.
    // In the same answer comes a key for talk, orders and codes, which only this server can open. Where people stand is not hidden.
    public static class Passport
    {
        const int Bits=2048, Rounds=20000;
        static RSACryptoServiceProvider mine;
        static RSACryptoServiceProvider Mine
        {
            get
            {
                if(mine!=null) return mine;
                var old=PlayerPrefs.GetString("player.key","");
                if(old!="")
                {
                    var r=new RSACryptoServiceProvider();
                    try { r.FromXmlString(old); return mine=r; } catch(Exception e) when(e is CryptographicException or FormatException) { Debug.LogError("The key of the player cannot be read"); }
                }
                mine=new RSACryptoServiceProvider(Bits);
                // A broken key is kept aside and not lost.
                if(old!="") PlayerPrefs.SetString("player.key.old",old);
                PlayerPrefs.SetString("player.key",mine.ToXmlString(true));
                PlayerPrefs.Save();
                return mine;
            }
        }
        internal static void Prepare() { _=Mine; }
        internal static byte[] Random(int n) { var b=new byte[n]; using var r=RandomNumberGenerator.Create(); r.GetBytes(b); return b; }
        internal static byte[] Stretch(string word,byte[] salt) { using var d=new Rfc2898DeriveBytes(word??"",salt,Rounds); return d.GetBytes(32); }
        static byte[] Word(byte[] stretched,byte[] question) { using var h=new HMACSHA256(stretched); return h.ComputeHash(question); }
        // The lock of the server and the hidden key are signed too: nobody in the middle can put his own in their place.
        static byte[] Text(byte[] question,string id,byte[] gate,byte[] hidden) { using var s=new MemoryStream(); var a=Encoding.UTF8.GetBytes("CONCLUSION entry 2\n"+id+"\n"); foreach(var b in new[]{a,question,gate,hidden}) s.Write(b,0,b.Length); return s.ToArray(); }
        // The lock of this server. New with every start of the game.
        static RSACryptoServiceProvider gateKey;
        static RSACryptoServiceProvider GateKey=>gateKey??=new RSACryptoServiceProvider(Bits);
        internal static void Gate() { GateKey.ExportParameters(false); }
        internal const int Asked=49+Bits/8;
        static bool Same(byte[] a,byte[] b) { if(a==null || b==null || a.Length!=b.Length) return false; int d=0; for(int i=0;i<a.Length;i++) d|=a[i]^b[i]; return d==0; }

        // The question: salt, a fresh number, and whether a word is needed.
        internal static void Ask(BinaryWriter w,byte[] salt,byte[] question,bool word) { w.Write(salt); w.Write(question); w.Write(word); w.Write(GateKey.ExportParameters(false).Modulus); }
        public static byte[] Reply(byte[] asked,string id,string word,out Seal seal,RSACryptoServiceProvider with=null)
        {
            with??=Mine;
            using var r=new BinaryReader(new MemoryStream(asked));
            byte[] salt=r.ReadBytes(16), question=r.ReadBytes(32); bool needs=r.ReadBoolean(); var gate=r.ReadBytes(Bits/8);
            var secret=Random(32); byte[] hidden;
            using(var lid=new RSACryptoServiceProvider()) { lid.ImportParameters(new RSAParameters{Modulus=gate,Exponent=new byte[]{1,0,1}}); hidden=lid.Encrypt(secret,true); }
            seal=new Seal(secret,false);
            using var s=new MemoryStream(); using var w=new BinaryWriter(s);
            var key=with.ExportParameters(false);
            void Part(byte[] b) { w.Write((ushort)b.Length); w.Write(b); }
            Part(key.Modulus); Part(key.Exponent);
            using(var sha=SHA256.Create()) Part(with.SignData(Text(question,id,gate,hidden),sha));
            Part(needs?Word(Stretch(word,salt),question):Array.Empty<byte>());
            Part(hidden);
            w.Flush();
            return s.ToArray();
        }
        // The print of the key, or null when the signature is wrong. "right" tells about the word.
        internal static string Check(BinaryReader r,string id,byte[] question,byte[] stretched,out bool right,out Seal seal)
        {
            right=false; seal=null;
            byte[] Part(int most) { int n=r.ReadUInt16(); if(n>most) throw new InvalidDataException("long part"); var b=r.ReadBytes(n); if(b.Length!=n) throw new EndOfStreamException(); return b; }
            byte[] n=Part(Bits/8), e=Part(4), sign=Part(Bits/8), word=Part(32), hidden=Part(Bits/8);
            if(n.Length!=Bits/8 || e.Length==0 || sign.Length!=Bits/8) return null;
            right=stretched==null || Same(word,Word(stretched,question));
            if(!right) return null;
            try
            {
                using var rsa=new RSACryptoServiceProvider();
                rsa.ImportParameters(new RSAParameters{Modulus=n,Exponent=e});
                using var sha=SHA256.Create();
                if(!rsa.VerifyData(Text(question,id,GateKey.ExportParameters(false).Modulus,hidden),sha,sign)) return null;
                var secret=GateKey.Decrypt(hidden,true); if(secret.Length!=32) return null;
                seal=new Seal(secret,true);
                var all=new byte[n.Length+e.Length]; n.CopyTo(all,0); e.CopyTo(all,n.Length);
                return Convert.ToBase64String(sha.ComputeHash(all));
            }
            catch(CryptographicException) { return null; }
        }
    }

    // Closed letters between one player and the server. An old or a changed letter is thrown away.
    public sealed class Seal
    {
        readonly byte[] lockOut, lockIn, signOut, signIn;
        long sent, got;
        public Seal(byte[] secret,bool server)
        {
            byte[] Part(string what) { using var h=new HMACSHA256(secret); return h.ComputeHash(Encoding.ASCII.GetBytes(what)); }
            byte[] a=Part("lock down"), b=Part("lock up"), c=Part("sign down"), d=Part("sign up");
            (lockOut,lockIn,signOut,signIn)=server?(a,b,c,d):(b,a,d,c);
        }
        public byte[] Close(byte[] text)
        {
            using var aes=Aes.Create(); aes.Key=lockOut; aes.IV=Passport.Random(16);
            using var s=new MemoryStream(); using var w=new BinaryWriter(s);
            w.Write(++sent); w.Write(aes.IV);
            using(var t=aes.CreateEncryptor()) w.Write(t.TransformFinalBlock(text,0,text.Length));
            w.Flush();
            using var h=new HMACSHA256(signOut); w.Write(h.ComputeHash(s.ToArray())); w.Flush();
            return s.ToArray();
        }
        public byte[] Open(byte[] all)
        {
            int n=all.Length-32; if(n<8+16+16) throw new InvalidDataException("short letter");
            using var h=new HMACSHA256(signIn); var sign=h.ComputeHash(all,0,n); int d=0; for(int i=0;i<32;i++) d|=sign[i]^all[n+i];
            long number=BitConverter.ToInt64(all,0);
            if(d!=0 || number<=got) throw new InvalidDataException("wrong letter");
            got=number;
            using var aes=Aes.Create(); aes.Key=lockIn; var iv=new byte[16]; Array.Copy(all,8,iv,0,16); aes.IV=iv;
            using var t=aes.CreateDecryptor(); return t.TransformFinalBlock(all,24,n-24);
        }
    }
}
