#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.TestTools;
using NUnit.Framework;
using Conclusion.World;
public class Entry48Tests:Wire48Base {
 [UnityTest] public IEnumerator SharedWorldHasSeparateSlotsAndNoPrivateData(){
  typeof(Link).GetField("seats",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(Link.Current,200);
  var worlds=new Dictionary<int,SaveData>();
  foreach(string id in new[]{"arrival-a","arrival-b","arrival-c","arrival-d"}){
   var guest=Guest(id);
   guest.CustomMessagingManager.RegisterNamedMessageHandler("world",(sender,data)=>{
    var bytes=new byte[data.Length-data.Position];
    data.ReadBytesSafe(ref bytes,bytes.Length);
    using var read=new BinaryReader(new MemoryStream(bytes));
    int slot=read.ReadUInt16();read.ReadByte();
    for(int i=0;i<3;i++)read.ReadSingle();
    using var zip=new GZipStream(new MemoryStream(read.ReadBytes(read.ReadInt32())),CompressionMode.Decompress);
    using var text=new StreamReader(zip);
    worlds.Add(slot,JsonUtility.FromJson<SaveData>(text.ReadToEnd()));
   });
  }
  yield return Until(()=>worlds.Count==4,20);
  Assert.AreEqual(4,worlds.Count);
  foreach(var d in worlds.Values){
   Assert.IsEmpty(d.guests);Assert.IsEmpty(d.store);Assert.IsEmpty(d.bag);Assert.IsEmpty(d.family);
   Assert.IsNotEmpty(d.animals);Assert.AreEqual(SaveData.Current,d.saveVersion);
  }
 }
}
#endif
